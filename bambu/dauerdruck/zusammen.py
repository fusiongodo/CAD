#!/usr/bin/env python3
"""Mehrere Druckplatten (Bambu-Projekt-3MF, je eine Platte) zu EINER Platte zusammenlegen.

Bambu-CLI kann das nicht (nimmt nur eine 3MF an erster Stelle). Deshalb hier selbst:
- Objekte aller Platten in eine 3MF (Objekt-IDs neu nummeriert, Teil-Dateien mit Präfix q<i>_).
- Projekteinstellungen der ersten Platte gelten; weicht eine andere Platte bei Druckeinstellungen ab (Support,
  Wände, Füllung, Schichthöhe …), bekommen ihre Objekte diese Werte als Objekteinstellung. So druckt jedes Teil
  wie auf seiner eigenen Platte.
- Material oder Bett-Typ verschieden → Abbruch (eine Platte = ein Filament).
- Anordnung: Regalpacken oder MaxRects (auch um 90° gedreht), je nachdem, was hinten weniger belegt. Hinten ist bei Y_MAX Schluss: dahinter muss der Druckkopf zum Abschieben absenken
  (dauerdruck: y_start_max − kopf_vorn − 5). Passt es nicht, Abbruch mit Liste.

  python3 zusammen.py ziel.3mf a.3mf b.3mf …
"""
import json
import random
import re
import sys
import zipfile

X_MIN, X_MAX = 12, 244     # nutzbare Breite (dauerdruck x_min/x_max mit etwas Rand)
Y_MIN, Y_MAX = 10, 195     # vorn Rand, hinten Grenze fürs Abschieben
ABSTAND = 6                # mm zwischen Teilen (Brim kommt je Teil dazu)
BAUM_RAND = 4              # mm je Teil mit Baumstützen: Äste fußen bis ~10 mm neben dem Teil
SPERRE = (18, 28)          # P1S bed_exclude_area vorn links (0..18 x 0..28): Reihen dort starten dahinter/daneben

# Druckeinstellungen, die Bambu auch je Objekt kann: weichen sie ab, wandern sie ins Objekt
OBJ_KEYS = ['layer_height', 'enable_support', 'support_type', 'support_style', 'support_threshold_angle',
            'support_on_build_plate_only', 'support_top_z_distance', 'support_bottom_z_distance',
            'support_interface_top_layers', 'support_interface_bottom_layers', 'support_base_pattern_spacing',
            'tree_support_branch_distance', 'tree_support_branch_angle', 'tree_support_wall_count',
            'sparse_infill_density', 'sparse_infill_pattern', 'wall_loops', 'top_shell_layers',
            'bottom_shell_layers', 'top_shell_thickness', 'bottom_shell_thickness', 'wall_generator',
            'seam_position', 'brim_type', 'brim_width', 'reduce_crossing_wall', 'ironing_type',
            'outer_wall_speed', 'inner_wall_speed', 'sparse_infill_speed', 'internal_solid_infill_speed',
            'top_surface_speed', 'gap_infill_speed']
GLEICH_KEYS = ['filament_type', 'curr_bed_type', 'nozzle_diameter', 'printer_model']


def _erst(v):
    return v[0] if isinstance(v, list) and v else v


def _matrix(t):
    v = [float(x) for x in t.split()]
    return v if len(v) == 12 else [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0]


def _anwenden(m, x, y, z):
    # 3MF: Zeilenvektor · M  →  x' = x·m0 + y·m3 + z·m6 + tx
    return (x * m[0] + y * m[3] + z * m[6] + m[9], x * m[1] + y * m[4] + z * m[7] + m[10])


def _mal(a, b):
    """Erst a, dann b (beide 3MF-Affin, 12 Werte)."""
    r = [0.0] * 12
    for i in range(3):
        for j in range(3):
            r[i * 3 + j] = sum(a[i * 3 + k] * b[k * 3 + j] for k in range(3))
    for j in range(3):
        r[9 + j] = sum(a[9 + k] * b[k * 3 + j] for k in range(3)) + b[9 + j]
    return r


def _fmt(m):
    return ' '.join(('%.9g' % v) for v in m)


VERTEX = re.compile(r'<vertex x="([-\d.eE+]+)" y="([-\d.eE+]+)" z="([-\d.eE+]+)"')


def _meshes(text):
    """object id -> Liste (x,y,z) der Ecken in einer Teil-Datei."""
    out = {}
    for m in re.finditer(r'<object id="(\d+)"(.*?)</object>', text, re.S):
        out[m.group(1)] = [(float(a), float(b), float(c)) for a, b, c in VERTEX.findall(m.group(2))]
    return out


class Platte:
    def __init__(self, pfad, nr):
        self.pfad, self.nr = pfad, nr
        self.z = zipfile.ZipFile(pfad)
        namen = self.z.namelist()
        self.model = self.z.read('3D/3dmodel.model').decode()
        self.ms = self.z.read('Metadata/model_settings.config').decode()
        self.ps = json.loads(self.z.read('Metadata/project_settings.config'))
        self.lcr = self.z.read('Metadata/layer_config_ranges.xml').decode() \
            if 'Metadata/layer_config_ranges.xml' in namen else ''
        if self.ms.count('<plate>') != 1:
            raise SystemExit('%s: genau eine Platte erwartet' % pfad)
        self.teil_dateien = sorted(set(re.findall(r'p:path="(/3D/Objects/[^"]+)"', self.model)))
        self.objekte = []   # je Hüllobjekt: id, uuid, Komponenten, Item-Transform
        res = re.search(r'<resources>(.*)</resources>', self.model, re.S).group(1)
        items = {m.group(1): m.group(0) for m in re.finditer(r'<item objectid="(\d+)"[^>]*/>', self.model)}
        for m in re.finditer(r'<object id="(\d+)"[^>]*>(.*?)</object>', res, re.S):
            oid = m.group(1)
            if oid not in items:
                continue
            komps = re.findall(r'<component p:path="([^"]+)" objectid="(\d+)"[^>]*?transform="([^"]*)"', m.group(2))
            it = items[oid]
            self.objekte.append({'id': oid, 'komps': komps,
                                 'transform': _matrix(re.search(r'transform="([^"]*)"', it).group(1)),
                                 'printable': re.search(r'printable="(\d)"', it).group(1) if 'printable=' in it else '1'})
        if not self.objekte:
            raise SystemExit('%s: keine Objekte gefunden' % pfad)
        self._grundriss()

    def obj_settings(self, oid):
        m = re.search(r'(  <object id="%s">.*?\n  </object>\n)' % oid, self.ms, re.S)
        return m.group(1) if m else '  <object id="%s">\n  </object>\n' % oid

    def _grundriss(self):
        """Grundriss (x0,y0,x1,y1) jedes Objekts, nur echte Teile (keine Modifier/Blocker), Drehung des Items."""
        meshes = {}
        for f in self.teil_dateien:
            meshes[f] = _meshes(self.z.read(f.lstrip('/')).decode())
        for o in self.objekte:
            subtypen = re.findall(r'<part id="\d+" subtype="([^"]+)"', self.obj_settings(o['id']))
            rot = o['transform'][:9] + [0, 0, 0]
            xs, ys = [], []
            for i, (pfad, kid, kt) in enumerate(o['komps']):
                if i < len(subtypen) and subtypen[i] != 'normal_part':
                    continue
                m = _mal(_matrix(kt), rot)
                for (x, y, z) in meshes[pfad].get(kid, []):
                    px, py = _anwenden(m, x, y, z)
                    xs.append(px)
                    ys.append(py)
            if not xs:
                raise SystemExit('%s: Objekt %s ohne Geometrie' % (self.pfad, o['id']))
            o['name'] = (re.search(r'<metadata key="name" value="([^"]*)"', self.obj_settings(o['id'])) or [0, '?'])[1]
            # Brim und Baumstützen gehören zum Grundriss: sonst überlappen sie mit dem Nachbarteil und Bambu bricht
            # mit „gcode path conflicts found between …“ ab (exit 155)
            kopf = self.obj_settings(o['id']).split('<part ')[0]
            wert = lambda k: (re.search(r'<metadata key="%s" value="([^"]*)"' % k, kopf) or [0, _erst(self.ps.get(k))])[1]
            rand = 0.0
            if str(wert('brim_type') or 'no_brim') not in ('no_brim', 'inner_only'):
                rand = float(wert('brim_width') or 0) + float(wert('brim_object_gap') or 0)
            if str(wert('enable_support')) == '1' and str(wert('support_type') or '').startswith('tree'):
                rand += BAUM_RAND
            o['rand'] = rand
            o['lokal'] = (min(xs) - rand, min(ys) - rand, max(xs) + rand, max(ys) + rand)   # ohne Verschiebung


DREH90 = [0, 1, 0, -1, 0, 0, 0, 0, 1, 0, 0, 0]   # +90° um Z (3MF-Zeilenvektor): (x, y) → (−y, x)


def _gedreht(l):
    x0, y0, x1, y1 = l
    return (-y1, x0, -y0, x1)


def _regal(objekte):
    """Regalpacken von vorn: tiefe Teile zuerst, links nach rechts, neue Reihe dahinter, ohne Drehen."""
    folge = sorted(objekte, key=lambda o: -(o['lokal'][3] - o['lokal'][1]))

    def start(y):
        return SPERRE[0] + ABSTAND if y < SPERRE[1] + ABSTAND else X_MIN
    x, y, reihe_tiefe = start(Y_MIN), Y_MIN, 0
    plan = {}
    for o in folge:
        b = o['lokal'][2] - o['lokal'][0]
        t = o['lokal'][3] - o['lokal'][1]
        if b > X_MAX - X_MIN:
            return None
        if x + b > X_MAX:
            y = y + reihe_tiefe + ABSTAND
            x, reihe_tiefe = start(y), 0
        plan[id(o)] = (x, y, False)
        x += b + ABSTAND
        reihe_tiefe = max(reihe_tiefe, t)
    return plan


def _maxrects(objekte, schluessel):
    """MaxRects, Teile mit Abstand aufgebläht, auch um 90° gedreht, jedes so weit vorn wie möglich (dann links).
    Die Sperrfläche vorn links ist vorab belegt."""
    B, T = X_MAX - X_MIN + ABSTAND, 1000.0
    frei = [(0.0, 0.0, B, T)]
    def belegen(r):
        nonlocal frei
        rx0, ry0, rx1, ry1 = r
        neu = []
        for (fx0, fy0, fx1, fy1) in frei:
            if rx0 >= fx1 or rx1 <= fx0 or ry0 >= fy1 or ry1 <= fy0:
                neu.append((fx0, fy0, fx1, fy1))
                continue
            if rx0 > fx0: neu.append((fx0, fy0, rx0, fy1))
            if rx1 < fx1: neu.append((rx1, fy0, fx1, fy1))
            if ry0 > fy0: neu.append((fx0, fy0, fx1, ry0))
            if ry1 < fy1: neu.append((fx0, ry1, fx1, fy1))
        frei = [a for a in neu if not any(a is not b and b[0] <= a[0] and b[1] <= a[1] and b[2] >= a[2] and b[3] >= a[3]
                                          for b in neu)]
        frei = list(dict.fromkeys(frei))
    belegen((0.0, 0.0, SPERRE[0] + ABSTAND - X_MIN, SPERRE[1] + ABSTAND - Y_MIN))
    plan = {}
    for o in sorted(objekte, key=schluessel):
        best = None
        for dreh in (False, True):
            l = _gedreht(o['lokal']) if dreh else o['lokal']
            b, t = l[2] - l[0] + ABSTAND, l[3] - l[1] + ABSTAND
            for (fx0, fy0, fx1, fy1) in frei:
                if fx1 - fx0 >= b - 1e-6 and fy1 - fy0 >= t - 1e-6:
                    k = (fy0 + t, fx0)
                    if best is None or k < best[0]:
                        best = (k, fx0, fy0, b, t, dreh)
        if best is None:
            return None
        _, x, y, b, t, dreh = best
        belegen((x, y, x + b, y + t))
        plan[id(o)] = (X_MIN + x, Y_MIN + y, dreh)
    return plan


def anordnen(objekte):
    """Probiert Regalpacken und MaxRects (mehrere Reihenfolgen, mit 90°-Drehung); nimmt die Anordnung, die hinten am
    wenigsten belegt. Setzt o['pos'], o['box'], o['dreh']."""
    def tiefe(o, plan):
        x, y, d = plan[id(o)]
        l = _gedreht(o['lokal']) if d else o['lokal']
        return y + l[3] - l[1]
    flaeche = lambda o: (o['lokal'][2] - o['lokal'][0]) * (o['lokal'][3] - o['lokal'][1])
    seite = lambda o: max(o['lokal'][2] - o['lokal'][0], o['lokal'][3] - o['lokal'][1])
    kandidaten = [_regal(objekte)] + [_maxrects(objekte, s) for s in
                                      (lambda o: -flaeche(o), lambda o: -seite(o),
                                       lambda o: -(o['lokal'][3] - o['lokal'][1]), lambda o: -(o['lokal'][2] - o['lokal'][0]))]
    zufall = random.Random(0)                       # fester Seed: gleiche Platten → gleiche Anordnung
    for _ in range(300):
        rang = {id(o): zufall.random() for o in objekte}
        kandidaten.append(_maxrects(objekte, lambda o: rang[id(o)]))
    kandidaten = [k for k in kandidaten if k]
    if not kandidaten:
        raise SystemExit('Passt nicht auf eine Platte: ein Teil ist breiter als %d mm.' % (X_MAX - X_MIN))
    plan = min(kandidaten, key=lambda k: max(tiefe(o, k) for o in objekte))
    for o in objekte:
        x, y, dreh = plan[id(o)]
        l = _gedreht(o['lokal']) if dreh else o['lokal']
        o['dreh'] = dreh
        o['pos'] = (x - l[0], y - l[1])
        o['box'] = (x, y, x + l[2] - l[0], y + l[3] - l[1])
    hinten = max(o['box'][3] - o.get('rand', 0) for o in objekte)   # Teil selbst, ohne Brim-/Stützenrand
    if hinten > Y_MAX:
        raise SystemExit('Passt nicht auf eine Platte (vorn bis Y %d, damit der Kopf zum Abschieben dahinter kommt): '
                         'belegt bis Y %.0f. Eine Druckplatte weniger anhaken.' % (Y_MAX, hinten))
    return hinten


def zusammenfuehren(ziel, quellen):
    """Gibt eine Meldungsliste zurück."""
    if len(quellen) < 2:
        raise SystemExit('Mindestens zwei Platten nötig')
    platten = [Platte(q, i) for i, q in enumerate(quellen)]
    basis = platten[0]
    for p in platten[1:]:
        for k in GLEICH_KEYS:
            if _erst(p.ps.get(k)) != _erst(basis.ps.get(k)):
                raise SystemExit('Nicht zusammen druckbar: %s ist %s, %s ist %s (%s)'
                                 % (basis.pfad.split('/')[-1], _erst(basis.ps.get(k)), p.pfad.split('/')[-1],
                                    _erst(p.ps.get(k)), k))
    alle = [o for p in platten for o in p.objekte]
    hinten = anordnen(alle)

    meldungen = []
    nid = 1
    res, build, ms_obj, ms_inst, assemble, rels, lcr, cut = [], [], [], [], [], [], [], []
    dateien = {}   # neuer Pfad -> Inhalt
    for p in platten:
        # Abweichende Druckeinstellungen dieser Platte → je Objekt
        extra = {}
        for k in OBJ_KEYS:
            v, bv = p.ps.get(k), basis.ps.get(k)
            if v is not None and not isinstance(v, list) and v != bv:
                extra[k] = v
        if extra and p is not basis:
            meldungen.append('%s: eigene Einstellungen übernommen (%s)'
                             % (p.pfad.split('/')[-1], ', '.join('%s=%s' % kv for kv in sorted(extra.items()))))
        # Teil-Dateien: IDs der Meshes neu
        mesh_map = {}
        for f in p.teil_dateien:
            text = p.z.read(f.lstrip('/')).decode()
            for oid in re.findall(r'<object id="(\d+)"', text):
                mesh_map[(f, oid)] = None
        for o in p.objekte:
            for (f, kid, kt) in o['komps']:
                if mesh_map.get((f, kid)) is None:
                    mesh_map[(f, kid)] = nid
                    nid += 1
        for k in [k for k, v in mesh_map.items() if v is None]:
            mesh_map[k] = nid
            nid += 1
        for f in p.teil_dateien:
            neu = '/3D/Objects/q%d_%s' % (p.nr, f.split('/')[-1])
            text = p.z.read(f.lstrip('/')).decode()
            text = re.sub(r'<object id="(\d+)"', lambda m: '<object id="%d"' % mesh_map[(f, m.group(1))], text)
            dateien[neu.lstrip('/')] = text
            rels.append(neu)
        for o in p.objekte:
            wid = nid
            nid += 1
            t = list(o['transform'])
            if o.get('dreh'):
                t = _mal(t[:9] + [0, 0, 0], DREH90)[:11] + [t[11]]   # Höhe (Z-Verschiebung) behalten
            t[9], t[10] = o['pos']
            komps = ''.join('    <component p:path="/3D/Objects/q%d_%s" objectid="%d" transform="%s"/>\n'
                            % (p.nr, f.split('/')[-1], mesh_map[(f, kid)], kt) for (f, kid, kt) in o['komps'])
            res.append('  <object id="%d" type="model">\n   <components>\n%s   </components>\n  </object>\n' % (wid, komps))
            build.append('  <item objectid="%d" transform="%s" printable="%s"/>\n' % (wid, _fmt(t), o['printable']))
            s = p.obj_settings(o['id'])
            s = s.replace('<object id="%s">' % o['id'], '<object id="%d">' % wid, 1)
            zus = ''.join('    <metadata key="%s" value="%s"/>\n' % (k, v) for k, v in sorted(extra.items())
                          if '<metadata key="%s"' % k not in s.split('<part ')[0])
            if zus:
                s = re.sub(r'(<metadata key="extruder"[^>]*/>\n)', lambda m: m.group(1) + zus, s, count=1) \
                    if 'key="extruder"' in s else s.replace('>\n', '>\n' + zus, 1)
            ms_obj.append(s)
            ms_inst.append('    <model_instance>\n      <metadata key="object_id" value="%d"/>\n'
                           '      <metadata key="instance_id" value="0"/>\n'
                           '      <metadata key="identify_id" value="%d"/>\n    </model_instance>\n' % (wid, 1000 + wid))
            assemble.append('   <assemble_item object_id="%d" instance_id="0" transform="%s" offset="0 0 0" />\n'
                            % (wid, _fmt(t)))
            cut.append(' <object id="%d">\n  <cut_id id="0" check_sum="1" connectors_cnt="0"/>\n </object>\n' % len(cut + [0]))
            if p.lcr:
                m = re.search(r'(<object id="%s">.*?</object>)' % o['id'], p.lcr, re.S)
                if m:
                    lcr.append(m.group(1).replace('<object id="%s">' % o['id'], '<object id="%d">' % wid, 1))

    kopf = basis.model.split('<resources>')[0]
    model = kopf + '<resources>\n' + ''.join(res) + ' </resources>\n <build>\n' + ''.join(build) + ' </build>\n</model>\n'
    plate = re.search(r'  <plate>.*?</plate>\n', basis.ms, re.S).group(0)
    plate = re.sub(r'    <model_instance>.*?</model_instance>\n', '', plate, flags=re.S)
    plate = plate.replace('  </plate>', ''.join(ms_inst) + '  </plate>')
    ms = '<?xml version="1.0" encoding="UTF-8"?>\n<config>\n' + ''.join(ms_obj) + plate + \
         '  <assemble>\n' + ''.join(assemble) + '  </assemble>\n</config>\n'
    rels_xml = '<?xml version="1.0" encoding="UTF-8"?>\n<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">\n' + \
        ''.join(' <Relationship Target="%s" Id="rel-%d" Type="http://schemas.microsoft.com/3dmanufacturing/2013/01/3dmodel"/>\n'
                % (r, i + 1) for i, r in enumerate(rels)) + '</Relationships>\n'
    weg = {'3D/3dmodel.model', '3D/_rels/3dmodel.model.rels', 'Metadata/model_settings.config',
           'Metadata/cut_information.xml', 'Metadata/layer_config_ranges.xml'}
    with zipfile.ZipFile(ziel, 'w', zipfile.ZIP_DEFLATED) as zout:
        for it in basis.z.infolist():
            n = it.filename
            # Vorschaubilder der Basisplatte weglassen: sonst übernimmt der Slicer sie und rendert nicht neu
            if n in weg or n.startswith('3D/Objects/') or (n.startswith('Metadata/') and n.endswith('.png')):
                continue
            zout.writestr(it, basis.z.read(n))
        zout.writestr('3D/3dmodel.model', model)
        zout.writestr('3D/_rels/3dmodel.model.rels', rels_xml)
        zout.writestr('Metadata/model_settings.config', ms)
        zout.writestr('Metadata/cut_information.xml', '<?xml version="1.0" encoding="utf-8"?>\n<objects>\n' + ''.join(cut) + '</objects>\n')
        if lcr:
            zout.writestr('Metadata/layer_config_ranges.xml', '<?xml version="1.0" encoding="utf-8"?>\n<objects>\n' + '\n'.join(lcr) + '\n</objects>\n')
        for n, text in dateien.items():
            zout.writestr(n, text)
    meldungen.insert(0, '%d Objekte aus %d Platten, belegt vorn bis Y %.0f' % (len(alle), len(platten), hinten))
    return meldungen


def herausloesen(quelle, ziel, platte_nr=None):
    """Aus einer 3MF mit mehreren Platteneinträgen (Projekt oder geslicte .gcode.3mf mit Geometrie) eine Projekt-3MF
    mit genau dieser einen Platte machen (KONZEPT_ZUSTAND 16.8): nur ihre Objekte, kein G-Code, keine Slice-Infos,
    keine Vorschaubilder. platte_nr: bei geslicten Dateien die mit Metadata/plate_<n>.gcode, sonst die einzige belegte.
    Gibt die Plattennummer zurück. SystemExit mit Grund, wenn es nicht geht."""
    z = zipfile.ZipFile(quelle)
    namen = z.namelist()
    if '3D/3dmodel.model' not in namen or 'Metadata/model_settings.config' not in namen:
        raise SystemExit('nur fertiger Druckcode, kein Projekt')
    model = z.read('3D/3dmodel.model').decode()
    ms = z.read('Metadata/model_settings.config').decode()
    platten = {}
    for m in re.finditer(r'  <plate>.*?</plate>\n', ms, re.S):
        nr = int(re.search(r'key="plater_id" value="(\d+)"', m.group(0)).group(1))
        platten[nr] = (m.group(0), re.findall(r'key="object_id" value="(\d+)"', m.group(0)))
    if platte_nr is None:
        g = [int(x) for x in re.findall(r'Metadata/plate_(\d+)\.gcode$', '\n'.join(namen), re.M)]
        belegt = [n for n, (_, o) in platten.items() if o]
        platte_nr = g[0] if len(g) == 1 else (belegt[0] if len(belegt) == 1 else None)
        if platte_nr is None:
            raise SystemExit('mehrere belegte Platten, keine angegeben')
    if platte_nr not in platten or not platten[platte_nr][1]:
        raise SystemExit('Platte %s ist leer' % platte_nr)
    plate, objs = platten[platte_nr]
    objs = set(objs)
    for oid in objs:
        block = re.search(r'  <object id="%s">.*?\n  </object>\n' % oid, ms, re.S)
        if not block:
            raise SystemExit('Objekt %s ohne Einstellungen' % oid)
        if any(e not in ('0', '1') for e in re.findall(r'key="extruder" value="(\d+)"', block.group(0))):
            raise SystemExit('mehrere Filamente')
    # Modell: nur Objekte/Items dieser Platte, nur ihre Teil-Dateien
    model = re.sub(r'  <item objectid="(\d+)"[^>]*/>\n?',
                   lambda m: m.group(0) if m.group(1) in objs else '', model)
    model = re.sub(r'  <object id="(\d+)"[^>]*>.*?</object>\n?',
                   lambda m: m.group(0) if m.group(1) in objs else '', model, flags=re.S)
    dateien = set(p.lstrip('/') for p in re.findall(r'p:path="(/3D/Objects/[^"]+)"', model))
    if not dateien or any(d not in namen for d in dateien):
        raise SystemExit('Netze der Teile fehlen in der Datei')
    plate = re.sub(r'key="plater_id" value="\d+"', 'key="plater_id" value="1"', plate)
    plate = re.sub(r'    <metadata key="(thumbnail_file|thumbnail_no_light_file|top_file|pick_file|pattern_bbox_file|'
                   r'gcode_file)" value="[^"]*"/>\n', '', plate)
    obj_bloecke = ''.join(m.group(0) for m in re.finditer(r'  <object id="(\d+)">.*?\n  </object>\n', ms, re.S)
                          if m.group(1) in objs)
    assemble = ''.join(m.group(0) for m in re.finditer(r'   <assemble_item object_id="(\d+)"[^>]*/>\n', ms)
                       if m.group(1) in objs)
    ms_neu = '<?xml version="1.0" encoding="UTF-8"?>\n<config>\n' + obj_bloecke + plate + \
        '  <assemble>\n' + assemble + '  </assemble>\n</config>\n'
    rels = '<?xml version="1.0" encoding="UTF-8"?>\n<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">\n' + \
        ''.join(' <Relationship Target="/%s" Id="rel-%d" Type="http://schemas.microsoft.com/3dmanufacturing/2013/01/3dmodel"/>\n'
                % (d, i + 1) for i, d in enumerate(sorted(dateien))) + '</Relationships>\n'
    with zipfile.ZipFile(ziel, 'w', zipfile.ZIP_DEFLATED) as zout:
        for it in z.infolist():
            n = it.filename
            if (n in ('3D/3dmodel.model', '3D/_rels/3dmodel.model.rels', 'Metadata/model_settings.config',
                      'Metadata/slice_info.config', 'Metadata/cut_information.xml', 'Metadata/filament_sequence.json')
                    or (n.startswith('3D/Objects/') and n not in dateien)
                    or re.match(r'Metadata/(plate_\d+\.(gcode|gcode\.md5|json)|.*\.png)$', n)
                    or n.startswith('Auxiliaries/')):
                continue
            zout.writestr(it, z.read(n))
        zout.writestr('3D/3dmodel.model', model)
        zout.writestr('3D/_rels/3dmodel.model.rels', rels)
        zout.writestr('Metadata/model_settings.config', ms_neu)
    return platte_nr


def pruefen(pfad):
    """Für die Warteschlange (16.1): passt diese Ein-Platten-Projekt-3MF allein vor die Abschiebe-Grenze?
    Gibt {material, bett, duese, grund} zurück (grund leer = zusammenlegbar)."""
    p = Platte(pfad, 0)
    info = {'material': str(_erst(p.ps.get('filament_type')) or ''), 'bett': str(p.ps.get('curr_bed_type') or ''),
            'duese': str(_erst(p.ps.get('nozzle_diameter')) or ''), 'grund': ''}
    try:
        anordnen(p.objekte)
    except SystemExit:
        info['grund'] = 'zu groß für eine gemeinsame Platte'
    return info


if __name__ == '__main__':
    if len(sys.argv) < 4:
        sys.exit(__doc__)
    for z in zusammenfuehren(sys.argv[1], sys.argv[2:]):
        print(z)
