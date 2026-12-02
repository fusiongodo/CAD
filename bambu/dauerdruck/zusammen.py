#!/usr/bin/env python3
"""Mehrere Druckplatten (Bambu-Projekt-3MF, je eine Platte) zu EINER Platte zusammenlegen.

Bambu-CLI kann das nicht (nimmt nur eine 3MF an erster Stelle). Deshalb hier selbst:
- Objekte aller Platten in eine 3MF (Objekt-IDs neu nummeriert, Teil-Dateien mit Präfix q<i>_).
- Projekteinstellungen der ersten Platte gelten; weicht eine andere Platte bei Druckeinstellungen ab (Support,
  Wände, Füllung, Schichthöhe …), bekommen ihre Objekte diese Werte als Objekteinstellung. So druckt jedes Teil
  wie auf seiner eigenen Platte.
- Material oder Bett-Typ verschieden → Abbruch (eine Platte = ein Filament).
- Anordnung: jedes Objekt behält seine Drehung, wird nach Tiefe sortiert in Reihen von vorn nach hinten gelegt
  (Regalpacken). Hinten ist bei Y_MAX Schluss: dahinter muss der Druckkopf zum Abschieben absenken
  (dauerdruck: y_start_max − kopf_vorn − 5). Passt es nicht, Abbruch mit Liste.

  python3 zusammen.py ziel.3mf a.3mf b.3mf …
"""
import json
import re
import sys
import zipfile

X_MIN, X_MAX = 12, 244     # nutzbare Breite (dauerdruck x_min/x_max mit etwas Rand)
Y_MIN, Y_MAX = 10, 195     # vorn Rand, hinten Grenze fürs Abschieben
ABSTAND = 6                # mm zwischen Teilen (ohne Brim)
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
            o['lokal'] = (min(xs), min(ys), max(xs), max(ys))   # ohne Verschiebung
            o['name'] = (re.search(r'<metadata key="name" value="([^"]*)"', self.obj_settings(o['id'])) or [0, '?'])[1]


def anordnen(objekte):
    """Regalpacken von vorn: tiefe Teile zuerst, links nach rechts, neue Reihe dahinter. Setzt o['pos']."""
    folge = sorted(objekte, key=lambda o: -(o['lokal'][3] - o['lokal'][1]))
    def start(y):
        return SPERRE[0] + ABSTAND if y < SPERRE[1] + ABSTAND else X_MIN
    x, y, reihe_tiefe = start(Y_MIN), Y_MIN, 0
    zu_gross = []
    for o in folge:
        b = o['lokal'][2] - o['lokal'][0]
        t = o['lokal'][3] - o['lokal'][1]
        if b > X_MAX - X_MIN:
            zu_gross.append(o['name'])
            continue
        if x + b > X_MAX:
            y = y + reihe_tiefe + ABSTAND
            x, reihe_tiefe = start(y), 0
        o['pos'] = (x - o['lokal'][0], y - o['lokal'][1])
        o['box'] = (x, y, x + b, y + t)
        x += b + ABSTAND
        reihe_tiefe = max(reihe_tiefe, t)
    hinten = max((o['box'][3] for o in objekte if 'box' in o), default=0)
    if zu_gross or hinten > Y_MAX:
        raise SystemExit('Passt nicht auf eine Platte (vorn bis Y %d, damit der Kopf zum Abschieben dahinter kommt): '
                         'belegt bis Y %.0f%s. Eine Druckplatte weniger anhaken.'
                         % (Y_MAX, hinten, ('; zu breit: ' + ', '.join(zu_gross)) if zu_gross else ''))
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
            if n in weg or n.startswith('3D/Objects/'):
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


if __name__ == '__main__':
    if len(sys.argv) < 4:
        sys.exit(__doc__)
    for z in zusammenfuehren(sys.argv[1], sys.argv[2:]):
        print(z)
