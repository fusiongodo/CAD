"""Dauerdruck auf dem P1S: drucken, abkühlen, Teil vom Bett schieben, per Kamera prüfen, nächster Druck.

    python3 dauerdruck.py vorbereiten <datei.3mf | datei.gcode.3mf> [-o ziel.gcode.3mf]   (offline)
    python3 dauerdruck.py drucken <datei.gcode.3mf>      hochladen + starten (vorher vorbereiten)
    python3 dauerdruck.py status
    python3 dauerdruck.py bild [-o bild.jpg]            Kamerabild holen
    python3 dauerdruck.py referenz                      Bett LEER: Bett auf Fotohöhe, Referenzbild speichern
    python3 dauerdruck.py pruefe                        aktuelles Bild gegen Referenz: leer / belegt
    python3 dauerdruck.py schieben [--hoehe 60]         Abschieben noch einmal per G-Code-Zeilen
    python3 dauerdruck.py lauf <datei> [<datei> ...]     alles nacheinander, mit Prüfung

Verbindung (LAN-only + Developer Mode am Drucker) steht in config.json neben diesem Skript
(Vorlage: config.beispiel.json). Für vorbereiten braucht es keine Verbindung.
Ohne Zusatzpakete, außer pruefe/referenz/lauf: Pillow + numpy.
"""
import argparse
import ftplib
import io
import json
import math
import os
import re
import socket
import ssl
import struct
import subprocess
import sys
import tempfile
import time
import zipfile
import hashlib

HIER = os.path.dirname(os.path.abspath(__file__))
BAMBU = '/Applications/BambuStudio.app/Contents/MacOS/BambuStudio'
MARKE = '; ===== dauerdruck'
MARKE_START = MARKE + ': abkühlen'
MARKE_ENDE = MARKE + ' ende'

# Standardwerte, in config.json überschreibbar
STANDARD = {
    'kuehlen_min': 12,        # Mindest-Wartezeit nach Druckende mit allen Lüftern
    'min_hoehe_abbruch': 10,  # nach Abbruch erst ab dieser Resthöhe abräumen (02.12.: flache Reste gingen 3x nicht runter)
    'min_hoehe': 5,           # flacher wird nicht geschoben: nur die Düsenspitze träfe die Kante (Hotend-Last, rutscht drüber)
    'kuehl_abstand': 10,      # beim Kühlen: Düse so viel mm über dem Teil (Bett hoch, damit die Lüfter wirken)
    'kuehl_temp': 28,         # danach warten, bis das Bett so kalt ist (°C); großflächige Teile ziehen sonst die Platte mit
    'kurz_unter_flaeche': 4000,  # Haftfläche erste Schicht (mm²) darunter: kurz kühlen, nicht auf kuehl_temp warten.
                              # Geschoben wird am Fuß (1,5 mm), also zählt die Haftfläche, nicht die Höhe.
                              # 02.12.: Träger 2864 mm² ging gut; mitgezogen/gesträubt haben Teile mit 17000–29000 mm²
    'kurz_kuehlen_min': 5,
    'schiebe_z': 1.5,         # Düsenhöhe beim Schieben über dem Bett (mm)
    'schiebe_f': 1200,        # Schiebegeschwindigkeit (mm/min): 20 mm/s, vorher 67 mm/s (Alex: zu schnell)
    'schiebe_strom': 0.7,     # Motorstrom X/Y beim Schieben (A, Standard 1.2): sitzt ein Teil zu fest, verlieren die
                              # Motoren Schritte statt mit voller Kraft auf Düse/Hotend zu drücken (Rutschkupplung)
    'spur_abstand': 20,       # Abstand der Schiebespuren in X (mm)
    'rand_x': 5,              # Spuren so weit links/rechts über das Teil hinaus (mm)
    'kopf_vorn': 40,          # so weit ragt der Druckkopf vor die Düse (mm): Abstand hinter dem Teil beim Absenken
    'y_start_max': 240,       # weiter hinten nie absenken (Haltestifte der Platte hinten)
    'y_ende': 0,              # Schieben bis Düse bei Y = 0 (vordere Bettkante)
    'x_min': 10, 'x_max': 246,
    'foto_z': 120,            # Bettposition für Foto und Referenz (mm unter der Düse)
    'foto_stufen': [40, 80, 120],  # Druckwart: Prüffoto bei der kleinsten Stufe >= Teilhöhe + 10 (Bett oben = ganze Platte im Bild)
    'bereiche': {'40': [0.03, 0.58, 0.97, 1.0], '80': [0.08, 0.72, 0.95, 1.0]},  # Prüfbereich je Stufe (120: 'bereich')
    'farb_schwelle': 0.35,    # Farbtonänderung, ab der ein Pixel als verändert gilt
    'hell_ab': 0.04,          # Helligkeitsanteil, der allein „belegt“ bedeutet (Licht ändert Helligkeit, kaum Farbe)
    'park_x': 65, 'park_y': 265,  # Druckkopf hinten links über dem Abfallschacht (wie Bambus Endskript)
    'schwelle': 30,           # Grauwert-Differenz, ab der ein Pixel als verändert gilt
    'belegt_ab': 0.01,        # Anteil veränderter Pixel, ab dem das Bett als belegt gilt
    'bereich': [0, 0, 1, 1],  # Prüfbereich im Bild (Anteile x0, y0, x1, y1): auf das Bett beschränken
    'anfangslinie_ersetzen': True,
}


def lade_config(brauche_verbindung=True):
    cfg = dict(STANDARD)
    p = os.path.join(HIER, 'config.json')
    if os.path.exists(p):
        cfg.update(json.load(open(p)))
    if brauche_verbindung:
        fehlt = [k for k in ('ip', 'seriennummer', 'access_code') if not cfg.get(k)]
        if fehlt:
            raise SystemExit('config.json fehlt oder unvollständig (%s). Vorlage: config.beispiel.json' % ', '.join(fehlt))
    return cfg


# ---------------------------------------------------------------- G-Code

def spuren(x0, x1, cfg):
    """X-Positionen der Schiebespuren über [x0, x1], Mitte zuerst, dann abwechselnd nach außen."""
    x0 = max(x0 - cfg['rand_x'], cfg['x_min'])
    x1 = min(x1 + cfg['rand_x'], cfg['x_max'])
    n = max(1, math.ceil((x1 - x0) / cfg['spur_abstand']) + 1)
    xs = [x0 + (x1 - x0) * i / (n - 1) for i in range(n)] if n > 1 else [(x0 + x1) / 2]
    mitte = (x0 + x1) / 2
    return sorted(xs, key=lambda x: abs(x - mitte))


def schiebe_gcode(box, hoehe, cfg, kuehlen=True):
    """Abkühlen + Abschieben + Parken. box = (xmin, ymin, xmax, ymax) des Teils, hoehe = höchste Schicht (mm)."""
    xmin, ymin, xmax, ymax = box
    z_frei = min(hoehe + 5, 250)
    y_start = ymax + cfg['kopf_vorn'] + 5
    if y_start > cfg['y_start_max']:
        raise SystemExit('Teil liegt zu weit hinten (Y bis %.0f): Druckkopf kommt nicht dahinter. '
                         'In Bambu Studio nach vorn schieben (Y-Ende höchstens %.0f).'
                         % (ymax, cfg['y_start_max'] - cfg['kopf_vorn'] - 5))
    z, f = cfg['schiebe_z'], cfg['schiebe_f']
    if not 1.0 <= z <= 5.0:   # Sicherung: Düse nie näher als 1 mm ans Bett (Z ist vorher immer referenziert)
        raise SystemExit('schiebe_z %.2f außerhalb 1–5 mm' % z)
    g = [MARKE + ': abkühlen + abschieben (CAD/bambu/dauerdruck) =====',
         'M400',
         'M17 X1.2 Y1.2 Z0.75 ; Motorstrom wieder auf Standard (Endskript hat ihn gesenkt)',
         'M104 S0', 'M140 S0',
         'G90']
    if kuehlen and cfg['kuehlen_min'] > 0:
        # Bett zum Kühlen hoch (Alex 02.12.): Endskript senkt es auf Teilhöhe + 100 mm, dort erreicht kein Lüfter
        # die Platte. Düse über die Teilmitte, Bett bis Teilhöhe + kuehl_abstand: Bauteillüfter bläst aufs Teil,
        # Hilfslüfter quer übers Bett. Erst X/Y (Bett ist noch tief), dann Z.
        g += ['G1 X%.1f Y%.1f F12000 ; Düse über die Teilmitte' % ((xmin + xmax) / 2, (box[1] + ymax) / 2),
              'G1 Z%.1f F900 ; Bett zum Kühlen hoch: Düse %d mm über dem Teil'
              % (min(hoehe + cfg.get('kuehl_abstand', 10), 250), cfg.get('kuehl_abstand', 10))]
        g += ['M106 P1 S255 ; Bauteillüfter', 'M106 P2 S255 ; Hilfslüfter', 'M106 P3 S255 ; Kammerlüfter']
        g += ['M400 S60'] * int(cfg['kuehlen_min'])
        if cfg.get('kuehl_temp'):
            g += ['M190 S%d ; warten, bis das Bett so kalt ist (sonst nimmt das Teil die Platte mit)' % cfg['kuehl_temp'],
                  'M140 S0']
        g += ['M106 P1 S0', 'M106 P2 S0', 'M106 P3 S0']
    g.append('G1 Z%.1f F900 ; Düse %.0f mm über dem Teil' % (z_frei, z_frei - hoehe))
    strom = cfg.get('schiebe_strom', 0.7)
    for x in spuren(xmin, xmax, cfg):
        g += ['G1 X%.1f Y%.1f F12000 ; hinter das Teil' % (x, y_start),
              'G1 Z%.2f F900 ; Bett hoch bis Schiebehöhe' % z,
              'M400',
              'M17 X%.2f Y%.2f ; wenig Strom: sitzt das Teil fest, rutschen die Motoren durch' % (strom, strom),
              'G1 Y%.1f F%d ; langsam nach vorn schieben' % (cfg['y_ende'], f),
              'M400',
              'M17 X1.2 Y1.2 Z0.75 ; Strom wieder normal',
              'G1 Z%.1f F900' % z_frei,
              'G28 X ; X/Y neu referenzieren (falls beim Schieben Schritte verloren gingen)',
              'G90']
    g += ['G1 X%.1f Y%.1f F12000 ; parken' % (cfg['park_x'], cfg['park_y']),
          'G1 Z%.1f F900 ; Fotohöhe' % cfg['foto_z'],
          'M400',
          'M17 X0.8 Y0.8 Z0.5 ; Motorstrom wieder senken wie im Endskript',
          MARKE + ' ende =====', '']
    return '\n'.join(g)


def anfangslinie_ersetzen(gcode):
    """Die Anfangslinie vorn auf dem Bett bliebe nach dem Abschieben liegen (0,2 mm flach).
    Ersatz: Düse über dem Abfallschacht hinten links füllen und am Abstreifer säubern."""
    start = gcode.find('; EXECUTABLE_BLOCK_START')  # davor steht dieselbe Zeile im Konfigurationsblock
    m = re.compile(r'^;===== nozzle load line', re.M).search(gcode, max(start, 0))
    if start < 0 or not m:
        return gcode, False
    a = m.start()
    e = gcode.find('\nM400\n', a)
    if e < 0:
        return gcode, False
    block = gcode[a:e]
    m109 = re.search(r'^M109 S\d+.*$', block, re.M)
    if not m109:
        return gcode, False
    neu = '\n'.join([
        ';===== nozzle load line =============================== (ersetzt durch dauerdruck)',
        'M975 S1', 'G90', 'M83', 'T1000',
        'G1 X60 Y245 F18000 ; zum Abfallschacht statt vorn aufs Bett',
        'G1 Y265 F3000',
        m109.group(0),
        'G1 E8 F300 ; Düse füllen, fällt in den Schacht',
        'G1 X100 F5000 ; abstreifen',
        'G1 X70 F15000',
        'G1 X100 F5000',
    ])
    return gcode[:a] + neu + gcode[e:], True


def haftflaeche(gcode):
    """Haftfläche der ersten Schicht (mm²) = extrudiertes Volumen / Schichthöhe (1,75-mm-Filament)."""
    teile = gcode.split('; Z_HEIGHT:', 2)
    if len(teile) < 3:
        return None
    lh = float(teile[1].split('\n', 1)[0])
    e = sum(float(m.group(1)) for m in re.finditer(r'^G[123] [^;\n]*E([\d.]+)', teile[1], re.M))
    return e * math.pi * 0.875 ** 2 / lh


def fortschritt_einfuegen(gcode):
    """Fortschritt (M73 P/R) im Abschiebeblock nachführen. Ohne das steht die Druckeranzeige ab der letzten Schicht fest
    (02.12. Träger: „86 %, 15 min“ bis zum Ende, obwohl längst geschoben). Je Kühlminute 1 min, je Spur ~0,75 min."""
    ende = gcode.rfind('; EXECUTABLE_BLOCK_END')
    a = gcode.rfind(MARKE_START, 0, ende)
    b = gcode.find(MARKE_ENDE, a)
    if a < 0 or b < 0:
        return gcode
    vor = re.findall(r'^M73 P(\d+) R(\d+)', gcode[:a], re.M)
    p0 = int(vor[-1][0]) if vor else 90
    zeilen = gcode[a:b].split('\n')
    gewicht = lambda z: 1.0 if z.startswith('M400 S60') else 0.75 if z.startswith('G28 X') else 0
    gesamt = sum(gewicht(z) for z in zeilen) or 1
    aus, bisher = [], 0.0
    for z in zeilen:
        aus.append(z)
        w = gewicht(z)
        if w:
            bisher += w
            aus.append('M73 P%d R%d' % (min(99, p0 + (99 - p0) * bisher / gesamt), math.ceil(gesamt - bisher)))
    return gcode[:a] + '\n'.join(aus) + gcode[b:]


def ohne_brim(quelle, ordner):
    """Kopie der Projekt-3MF ohne Brim (Projekt- und Objekteinstellungen). Brim vergrößert die Haftfläche: das Teil
    hält fester als die Magnetplatte, beim Schieben rutscht dann die Platte statt des Teils (02.12.).
    Gibt (pfad, alter_brim_typ) zurück; ohne Brim: (quelle, None)."""
    zin = zipfile.ZipFile(quelle)
    try:
        ps = json.loads(zin.read('Metadata/project_settings.config'))
    except (KeyError, ValueError):
        raise SystemExit('3MF ohne Projekteinstellungen: in Bambu Studio als Projekt speichern, dann ohne Brim geslict')
    ms = zin.read('Metadata/model_settings.config').decode() if 'Metadata/model_settings.config' in zin.namelist() else ''
    obj = re.findall(r'<metadata key="brim_type" value="([^"]*)"', ms)
    alt = ps.get('brim_type', 'no_brim')
    # Alex 04.12.: KEIN Brim, nirgends. Auch die automatische Verbreiterung der ersten Support-Lage
    # (raft_first_layer_expansion -1 = auto) ist ein Brim unter jedem Support: der FarmLoop-Heber löst ihn nicht.
    ps['brim_type'] = 'no_brim'
    ps['brim_width'] = '0'
    ps['raft_first_layer_expansion'] = '0'
    ps.update(raft_layers='0', prime_tower_brim_width='0', skirt_loops='0', draft_shield='disabled')
    ms = re.sub(r'<metadata key="raft_layers" value="[^"]*"', '<metadata key="raft_layers" value="0"', ms)
    ms = re.sub(r'<metadata key="brim_type" value="[^"]*"', '<metadata key="brim_type" value="no_brim"', ms)
    ms = re.sub(r'<metadata key="brim_width" value="[^"]*"', '<metadata key="brim_width" value="0"', ms)
    ms = re.sub(r'<metadata key="raft_first_layer_expansion" value="[^"]*"',
                '<metadata key="raft_first_layer_expansion" value="0"', ms)
    ziel = os.path.join(ordner, os.path.basename(quelle))
    with zipfile.ZipFile(ziel, 'w', zipfile.ZIP_DEFLATED) as zout:
        for n in zin.namelist():
            if n == 'Metadata/project_settings.config':
                zout.writestr(n, json.dumps(ps, indent=4))
            elif n == 'Metadata/model_settings.config':
                zout.writestr(n, ms)
            else:
                zout.writestr(zin.getinfo(n), zin.read(n))
    war = alt if alt != 'no_brim' else next((o for o in obj if o != 'no_brim'), None)
    return ziel, war


PROFILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'profile')


def materialien():
    """Materialien, für die ein Filament-Profil (bambu/profile/filament_<MAT>.json) da ist."""
    try:      # fehlt der Ordner (z. B. Sparse-Checkout im Druckwart), nur kein Umstellen, nie ein Absturz
        return sorted(f[9:-5] for f in os.listdir(PROFILE) if f.startswith('filament_') and f.endswith('.json'))
    except OSError:
        return []


def material_wechseln(pfad, mat):
    """Filament einer Projekt-3MF umstellen (Alex 04.12.: Material im Druckwart wechseln, dann neu slicen).
    Alle Filament-Slots bekommen das Profil aus bambu/profile/filament_<MAT>.json (Temperaturen, Lüfter, Fluss …);
    Brim bleibt aus. Schreibt die Datei atomar neu. Gibt das alte Material zurück."""
    mat = (mat or '').strip().upper()
    prof = os.path.join(PROFILE, 'filament_%s.json' % mat)
    if not os.path.exists(prof):
        raise SystemExit('Kein Filament-Profil für %s (da: %s)' % (mat, ', '.join(materialien())))
    if pfad.endswith('.gcode.3mf'):
        raise SystemExit('Fertig geslicte Datei: Material lässt sich nur in der Projekt-3MF umstellen')
    fil = json.load(open(prof))['filament']
    zin = zipfile.ZipFile(pfad)
    try:
        ps = json.loads(zin.read('Metadata/project_settings.config'))
    except (KeyError, ValueError):
        raise SystemExit('3MF ohne Projekteinstellungen: Material lässt sich nicht umstellen')
    alt = ' / '.join(dict.fromkeys(ps.get('filament_type') or []))
    nf = len(ps.get('filament_type') or [1])
    for k, v in fil.items():
        if k not in ps or k in ('filament_colour', 'filament_multi_colour'):     # Farbe bleibt
            continue
        cur = ps[k]
        if isinstance(cur, list) and isinstance(v, list) and len(cur) % nf == 0 and len(cur) // nf == len(v):
            ps[k] = v * nf
        elif not isinstance(cur, list):
            ps[k] = v
    diff = list(ps.get('different_settings_to_system') or [])
    for i in range(1, min(len(diff), nf + 1)):
        diff[i] = ''                 # unverändertes Systemprofil
    if diff:
        ps['different_settings_to_system'] = diff
    ps.update(brim_type='no_brim', brim_width='0', raft_first_layer_expansion='0')
    tmp = pfad + '.tmp'
    with zipfile.ZipFile(tmp, 'w', zipfile.ZIP_DEFLATED) as zout:
        for n in zin.namelist():
            if n == 'Metadata/project_settings.config':
                zout.writestr(n, json.dumps(ps, indent=4))
            elif re.fullmatch(r'Metadata/plate_\d+\.(gcode|gcode\.md5)', n):
                continue             # alter G-Code passt nicht mehr zum Material
            else:
                zout.writestr(zin.getinfo(n), zin.read(n))
    zin.close()
    os.replace(tmp, pfad)
    return alt


def _zahl(v):
    """Zahl aus dem Config-Dump; nicht lesbar zählt als Fund (lieber sperren als Brim drucken)."""
    try:
        return float(str(v).strip().rstrip('%') or 0)
    except ValueError:
        return 1.0


def brim_pruefen(pfad):
    """Brim-Kontrolle jeder Druckdatei (Alex 04.12.: nie wieder Brim). Gibt '' zurück oder den Fund:
    Brim-/Skirt-Bahnen, Brim in den Einstellungen (global/je Objekt), verbreiterte erste Stütz-Lage, Raft,
    Brim am Prime-Tower. Texte ohne das Wort „Support“ (sonst hielte job_info es für die Support-Sperre)."""
    try:
        z = zipfile.ZipFile(pfad)
        namen = z.namelist()
        funde, stuetzen = [], False
        if not any(re.fullmatch(r'Metadata/plate_\d+\.gcode', n) for n in namen):
            return 'kein G-Code in der Datei (erst vorbereiten)'
        for n in namen:
            if re.fullmatch(r'Metadata/plate_\d+\.gcode', n):
                g = z.read(n).decode(errors='ignore')
                if re.search(r'^; FEATURE: (Brim|Skirt)', g, re.M | re.I):
                    funde.append('Brim-Bahnen')
                stuetzen = stuetzen or bool(re.search(r'^; FEATURE: Support', g, re.M))
                wert = lambda k: (re.search(r'^; %s = (.*)$' % k, g, re.M) or [None, None])[1]
                bt = wert('brim_type')
                if bt is not None and bt.strip() != 'no_brim':
                    funde.append('brim_type = %s' % bt.strip())
                v = wert('raft_first_layer_expansion')
                if stuetzen and v is not None and _zahl(v) != 0:
                    funde.append('erste Stütz-Lage verbreitert (raft_first_layer_expansion = %s)' % v.strip())
                v = wert('raft_layers')
                if v is not None and _zahl(v) != 0:
                    funde.append('Raft (raft_layers = %s)' % v.strip())
                v = wert('prime_tower_brim_width')
                if re.search(r'^; FEATURE: Prime tower', g, re.M | re.I) and v is not None and _zahl(v) != 0:
                    funde.append('Brim am Prime-Tower')
                for k in ('tree_support_brim_width', 'tree_support_auto_brim'):     # Orca
                    v = wert(k)
                    if stuetzen and v is not None and _zahl(v) != 0:
                        funde.append('%s = %s' % (k, v.strip()))
        if 'Metadata/model_settings.config' in namen:
            ms = z.read('Metadata/model_settings.config').decode(errors='ignore')
            if any(v != 'no_brim' for v in re.findall(r'<metadata key="brim_type" value="([^"]*)"', ms)):
                funde.append('Brim an einem Objekt')
            if stuetzen and any(_zahl(v) != 0 for v in
                                re.findall(r'<metadata key="raft_first_layer_expansion" value="([^"]*)"', ms)):
                funde.append('Stütz-Verbreiterung an einem Objekt')
            if any(_zahl(v) != 0 for v in re.findall(r'<metadata key="raft_layers" value="([^"]*)"', ms)):
                funde.append('Raft an einem Objekt')
    except (zipfile.BadZipFile, OSError, ValueError, KeyError) as e:
        return 'Datei nicht lesbar (%s)' % e.__class__.__name__
    return ', '.join(dict.fromkeys(funde))


def vorbereiten(quelle, ziel, cfg):
    """3MF slicen (falls nötig), Anfangslinie ersetzen, Abschiebeblock anhängen. Gibt (ziel, box, hoehe) zurück."""
    brim_weg = None
    if quelle.endswith('.gcode.3mf'):
        sliced = quelle
    else:
        d = tempfile.mkdtemp(prefix='dauerdruck_')
        sliced = os.path.join(d, 'sliced.gcode.3mf')
        quelle_slicen = quelle
        quelle_slicen, brim_weg = ohne_brim(os.path.abspath(quelle), tempfile.mkdtemp(prefix='dauerdruck_brim_'))
        r = subprocess.run([BAMBU, '--slice', '0', '--outputdir', d, '--export-3mf', 'sliced.gcode.3mf', os.path.abspath(quelle_slicen)],
                           capture_output=True, text=True)
        if not os.path.exists(sliced):
            aus = (r.stdout + r.stderr).splitlines()
            kern = [re.sub(r'^(\s*\[[^\]]*\])+\s*', '', z).strip() for z in aus if re.search(r"error|doesn't|invalid|failed", z, re.I)
                    and 'run found error' not in z]
            raise SystemExit('Slicen fehlgeschlagen: ' + ' | '.join(kern[-3:] or aus[-3:]))
    zin = zipfile.ZipFile(sliced)
    platten = sorted(n for n in zin.namelist() if re.fullmatch(r'Metadata/plate_\d+\.gcode', n))
    if len(platten) != 1:
        raise SystemExit('Genau eine Platte erwartet, gefunden: %s' % platten)
    grund = brim_pruefen(sliced)
    if grund:
        raise SystemExit('Brim im G-Code (%s). Fertig geslicte Datei: Projekt-3MF nehmen, dann wird ohne Brim geslict.'
                         % grund)
    gname = platten[0]
    gcode = zin.read(gname).decode()
    aus_profil = MARKE in gcode   # Abschiebeblock steckt schon im Endskript (Slicer-Profil „P1S Abschieben“)
    if aus_profil and 'nozzle load line =============================== (ersetzt durch dauerdruck)' in gcode:
        raise SystemExit('Datei ist schon vorbereitet.')
    info = json.loads(zin.read(gname.replace('.gcode', '.json')))
    box = tuple(info['bbox_all'])
    m = re.search(r'^; max_z_height: ([\d.]+)', gcode, re.M)
    hoehe = float(m.group(1))
    if hoehe < cfg.get('min_hoehe', 5):
        raise SystemExit('Zu flach zum Abschieben (%.1f mm < %.0f mm): nur die Düsenspitze träfe die Kante.'
                         % (hoehe, cfg.get('min_hoehe', 5)))

    meldungen = []
    if brim_weg:
        meldungen.append('Brim abgeschaltet (war %s): weniger Haftung, Teil statt Platte rutscht' % brim_weg)
    flaeche = haftflaeche(gcode)
    if flaeche is not None and flaeche < cfg.get('kurz_unter_flaeche', 0):
        cfg = dict(cfg, kuehlen_min=cfg['kurz_kuehlen_min'], kuehl_temp=0)
        meldungen.append('Haftfläche %.0f mm² < %d: nur %d min kühlen, nicht auf kaltes Bett warten'
                         % (flaeche, cfg['kurz_unter_flaeche'], cfg['kuehlen_min']))
    elif flaeche is not None:
        meldungen.append('Haftfläche %.0f mm²: %d min kühlen + warten bis Bett %d °C'
                         % (flaeche, cfg['kuehlen_min'], cfg['kuehl_temp']))
    if cfg['anfangslinie_ersetzen']:
        gcode, ok = anfangslinie_ersetzen(gcode)
        meldungen.append('Anfangslinie ersetzt' if ok else 'WARNUNG: Anfangslinie nicht gefunden, bleibt auf dem Bett')
    if aus_profil:
        # Block aus dem Profil/Projekt durch den aktuellen ersetzen: eine Quelle für Kühlen, Tempo, Strom, Homen
        a = re.search(r'^; ===== dauerdruck: abkühlen.*$', gcode, re.M)
        b = re.search(r'^; ===== dauerdruck ende =====\n?', gcode[a.end():] if a else '', re.M)
        if not (a and b):
            raise SystemExit('Abschiebeblock aus dem Profil nicht abgegrenzt gefunden')
        gcode = gcode[:a.start()] + schiebe_gcode(box, hoehe, cfg) + gcode[a.end() + b.end():]
        meldungen.append('Abschiebeblock aus dem Slicer-Profil durch den aktuellen ersetzt')
    else:
        block = schiebe_gcode(box, hoehe, cfg)
        stelle = gcode.rfind('; EXECUTABLE_BLOCK_END')
        if stelle < 0:
            raise SystemExit('; EXECUTABLE_BLOCK_END nicht gefunden')
        gcode = gcode[:stelle] + block + gcode[stelle:]

    gcode = fortschritt_einfuegen(gcode)
    ziel = ziel or re.sub(r'(\.gcode)?\.3mf$', '', quelle) + '.dauer.gcode.3mf'
    roh = gcode.encode()
    with zipfile.ZipFile(ziel, 'w', zipfile.ZIP_DEFLATED) as zout:
        for it in zin.infolist():
            if it.filename == gname:
                zout.writestr(it, roh)
            elif it.filename == gname + '.md5':
                zout.writestr(it, hashlib.md5(roh).hexdigest().upper())
            else:
                zout.writestr(it, zin.read(it.filename))
    # Bambu Studio öffnet eine .gcode.3mf mit Modell als Projekt und slict beim Drucken neu, dann fehlt der
    # Abschiebeblock. Zum Drucken aus Bambu Studio deshalb die reine .gcode nehmen (öffnet nur als Vorschau).
    reine = re.sub(r'\.gcode\.3mf$', '', ziel) + '.gcode'
    with open(reine, 'wb') as f:
        f.write(roh)
    meldungen.append('Für Bambu Studio: %s (reine G-Code-Datei, nicht die .3mf)' % reine)
    meldungen.append('TÜR OFFEN LASSEN: Das Teil wird nach dem Druck vom Bett geschoben.')
    meldungen.append('Teil X %.0f–%.0f, Y %.0f–%.0f, Höhe %.1f mm, %d Schiebespuren'
                     % (box[0], box[2], box[1], box[3], hoehe, len(spuren(box[0], box[2], cfg))))
    return ziel, box, hoehe, meldungen


def druckinfo(pfad):
    """Dauer (s), Gramm und Material einer geslicten .gcode.3mf aus slice_info.config."""
    z = zipfile.ZipFile(pfad)
    s = z.read('Metadata/slice_info.config').decode()
    m = lambda k: (re.search(r'key="%s" value="([^"]*)"' % k, s) or [None, None])[1]
    mats = sorted(set(re.findall(r'<filament [^>]*?type="([^"]+)"', s)))
    return {'sekunden': int(float(m('prediction') or 0)), 'gramm': float(m('weight') or 0),
            'material': ','.join(mats)}


# ---------------------------------------------------------------- Verbindung

def tls():
    ctx = ssl.create_default_context()
    ctx.check_hostname = False
    ctx.verify_mode = ssl.CERT_NONE  # Drucker hat ein selbst signiertes Zertifikat
    return ctx


def _exakt(sock, n):
    d = b''
    while len(d) < n:
        c = sock.recv(n - len(d))
        if not c:
            raise ConnectionError('Verbindung vom Drucker geschlossen')
        d += c
    return d


def _mstr(s):
    b = s.encode()
    return struct.pack('>H', len(b)) + b


class Mqtt:
    """Minimaler MQTT-3.1.1-Client (TLS, QoS 0) für Bambus LAN-Schnittstelle."""

    def __init__(self, cfg):
        self.serial = cfg['seriennummer']
        roh = socket.create_connection((cfg['ip'], 8883), timeout=15)
        self.sock = tls().wrap_socket(roh)
        self._send(0x10, _mstr('MQTT') + bytes([4, 0xC2]) + struct.pack('>H', 60)
                   + _mstr('dauerdruck-%d' % os.getpid()) + _mstr('bblp') + _mstr(cfg['access_code']))
        typ, body = self._lesen(15)
        if typ != 0x20 or body[1] != 0:
            raise SystemExit('MQTT-Anmeldung abgelehnt (Access-Code? LAN-only + Developer Mode an?)')
        self._send(0x82, struct.pack('>H', 1) + _mstr('device/%s/report' % self.serial) + b'\x00')
        self.status = {}
        self.ping = time.time()
        self.senden({'pushing': {'sequence_id': '0', 'command': 'pushall'}})

    def _send(self, kopf, body):
        n, laenge = len(body), b''
        while True:
            b, n = n % 128, n // 128
            laenge += bytes([b | (0x80 if n else 0)])
            if not n:
                break
        self.sock.sendall(bytes([kopf]) + laenge + body)

    def _lesen(self, timeout):
        self.sock.settimeout(timeout)
        kopf = _exakt(self.sock, 1)[0]   # nur hier darf die Wartezeit ablaufen
        self.sock.settimeout(15)
        n, f = 0, 1
        while True:
            b = _exakt(self.sock, 1)[0]
            n += (b & 127) * f
            f *= 128
            if not b & 128:
                break
        return kopf & 0xF0, _exakt(self.sock, n)

    def senden(self, obj):
        self._send(0x30, _mstr('device/%s/request' % self.serial) + json.dumps(obj).encode())

    def warten(self, sekunden):
        """Berichte lesen und in self.status sammeln (P1S schickt nur geänderte Felder)."""
        ende = time.time() + sekunden
        while time.time() < ende:
            if time.time() - self.ping > 30:
                self._send(0xC0, b'')
                self.ping = time.time()
            try:
                typ, body = self._lesen(max(0.2, min(5, ende - time.time())))
            except (socket.timeout, TimeoutError):
                continue
            if typ == 0x30:
                tl = struct.unpack('>H', body[:2])[0]
                try:
                    msg = json.loads(body[2 + tl:])
                except ValueError:
                    continue
                if isinstance(msg.get('print'), dict):
                    self.status.update(msg['print'])

    def zustand(self):
        return self.status.get('gcode_state', '?')

    def gcode(self, zeilen):
        self.senden({'print': {'sequence_id': '0', 'command': 'gcode_line', 'param': zeilen.strip() + '\n'}})

    def licht(self, an=True):
        self.senden({'system': {'sequence_id': '0', 'command': 'ledctrl', 'led_node': 'chamber_light',
                                'led_mode': 'on' if an else 'off', 'led_on_time': 500, 'led_off_time': 500,
                                'loop_times': 0, 'interval_time': 0}})

    def starten(self, name):
        self.senden({'print': {'sequence_id': '0', 'command': 'project_file', 'param': 'Metadata/plate_1.gcode',
                               'url': 'file:///sdcard/' + name, 'subtask_name': name.replace('.gcode.3mf', ''),
                               'bed_type': 'auto', 'timelapse': False, 'bed_leveling': True, 'flow_cali': False,
                               'vibration_cali': False, 'layer_inspect': False, 'use_ams': False,
                               'ams_mapping': '', 'profile_id': '0', 'project_id': '0', 'subtask_id': '0',
                               'task_id': '0'}})


class FtpsImplizit(ftplib.FTP_TLS):
    """FTPS mit implizitem TLS (Port 990) wie beim P1S; Datenkanal mit TLS-Sitzung des Steuerkanals."""

    def __init__(self, *a, **k):
        super().__init__(*a, **k)
        self._sock = None

    @property
    def sock(self):
        return self._sock

    @sock.setter
    def sock(self, wert):
        if wert is not None and not isinstance(wert, ssl.SSLSocket):
            wert = self.context.wrap_socket(wert)
        self._sock = wert

    def ntransfercmd(self, cmd, rest=None):
        conn, size = ftplib.FTP.ntransfercmd(self, cmd, rest)
        if self._prot_p:
            conn = self.context.wrap_socket(conn, session=self.sock.session)
        return conn, size

    def hochladen(self, name, f):
        # ohne TLS-unwrap am Ende: darauf antwortet der Drucker nicht und storbinary hängt
        self.voidcmd('TYPE I')
        with self.transfercmd('STOR ' + name) as conn:
            while True:
                b = f.read(65536)
                if not b:
                    break
                conn.sendall(b)
        return self.voidresp()


def nur_schieben_datei(ziel, gcode):
    """Druckdatei, die nur `gcode` ausführt (Abschieben außerhalb eines Drucks). Hülle: die am 01.12. erfolgreich
    gedruckte f20_y2.nur-schieben (vorlage_nur_schieben.gcode.3mf), Ausführungsblock ersetzt, MD5 neu.
    Lange Befehlsfolgen per MQTT gcode_line nimmt der P1S nicht zuverlässig an (02.12.: Abräumen lief nicht)."""
    import hashlib
    vorlage = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'vorlage_nur_schieben.gcode.3mf')
    zin = zipfile.ZipFile(vorlage)
    alt = zin.read('Metadata/plate_1.gcode').decode()
    a = alt.index('; EXECUTABLE_BLOCK_START')
    b = alt.index('; EXECUTABLE_BLOCK_END')
    neu = (alt[:a] + '; EXECUTABLE_BLOCK_START\n' + gcode.strip() + '\n' + alt[b:]).encode()
    with zipfile.ZipFile(ziel, 'w', zipfile.ZIP_DEFLATED) as zout:
        for it in zin.infolist():
            if it.filename == 'Metadata/plate_1.gcode':
                zout.writestr(it, neu)
            elif it.filename == 'Metadata/plate_1.gcode.md5':
                zout.writestr(it, hashlib.md5(neu).hexdigest().upper())
            else:
                zout.writestr(it, zin.read(it.filename))
    return ziel


def hochladen(pfad, cfg):
    name = os.path.basename(pfad)
    ftp = FtpsImplizit(context=tls())
    ftp.connect(cfg['ip'], 990, timeout=30)
    ftp.login('bblp', cfg['access_code'])
    ftp.prot_p()
    with open(pfad, 'rb') as f:
        ftp.hochladen(name, f)
    ftp.quit()
    return name


def kamerabild(cfg, bilder=2):
    """JPEG von der Kammerkamera (Port 6000). Nimmt das 2. Bild, das 1. kann alt sein."""
    roh = socket.create_connection((cfg['ip'], 6000), timeout=20)
    s = tls().wrap_socket(roh)
    s.sendall(struct.pack('<IIII', 0x40, 0x3000, 0, 0)
              + b'bblp'.ljust(32, b'\0') + cfg['access_code'].encode().ljust(32, b'\0'))
    bild = None
    for _ in range(bilder):
        n = struct.unpack('<I', _exakt(s, 16)[:4])[0]
        daten = _exakt(s, n)
        if daten[:2] == b'\xff\xd8' and daten[-2:] == b'\xff\xd9':
            bild = daten
    s.close()
    if not bild:
        raise SystemExit('Kein gültiges Kamerabild empfangen')
    return bild


# ---------------------------------------------------------------- Bettprüfung

def _grau(jpeg):
    from PIL import Image, ImageFilter
    import numpy as np
    im = Image.open(io.BytesIO(jpeg)).convert('L').resize((160, 90)).filter(ImageFilter.GaussianBlur(1))
    return np.asarray(im, dtype=float)


def _rgb(daten):
    from PIL import Image
    import numpy as np
    return np.asarray(Image.open(io.BytesIO(daten)).convert('RGB').resize((640, 360), Image.BOX), dtype=float)


def _weich(x, r):
    from PIL import Image, ImageFilter
    import numpy as np
    return np.asarray(Image.fromarray(np.clip(x, 0, 255).astype('uint8')).filter(ImageFilter.GaussianBlur(r)), dtype=float)


def _oeffnen(maske):
    """Einzelne Pixel (Rauschen, Körnung der Platte) entfernen, Flächen behalten."""
    from PIL import Image, ImageFilter
    import numpy as np
    m = Image.fromarray(maske.astype('uint8') * 255).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.MaxFilter(3))
    return np.asarray(m) > 127


def vergleich(jpeg, cfg, ref=None, bereich=None):
    """Kennzahl „verändert“ im Prüfbereich gegenüber dem Referenzbild + Differenzbild (PNG).
    Lichtfest (02.12.: Abendsonne + Spiegelung auf der Platte gaben bei leerem Bett 5 % → Fehlalarm):
    - Farbe: Pixel, deren Farbton sich ändert (helligkeitsunabhängig, nach Weißabgleich). Farbige Reste fallen klar auf.
    - Helligkeit: Beleuchtung lokal angeglichen (grob geglättetes Verhältnis), dann Differenz > schwelle.
    Beide entrauscht. Kennzahl = max(Farbanteil, Helligkeitsanteil · belegt_ab / hell_ab), belegt ab belegt_ab."""
    import numpy as np
    from PIL import Image
    ref = ref or os.path.join(HIER, 'referenz.jpg')
    if not os.path.exists(ref):
        raise SystemExit('Kein Referenzbild. Bett leer machen, dann: dauerdruck.py referenz')
    a, r = _rgb(jpeg), _rgb(open(ref, 'rb').read())
    a = a * (r.reshape(-1, 3).mean(0) / np.maximum(a.reshape(-1, 3).mean(0), 1))   # Weißabgleich + Helligkeit
    ag, rg = a.mean(-1), r.mean(-1)
    ton = np.abs(a / (ag[..., None] + 8) - r / (rg[..., None] + 8)).max(-1)
    farbe = _oeffnen((ton > cfg.get('farb_schwelle', 0.35)) & (np.maximum(ag, rg) > 40))
    q = _weich(rg, 10) / np.maximum(_weich(ag, 10), 1)
    d = np.abs(ag * q - rg)
    hell = _oeffnen((d > cfg['schwelle']) & ~((rg > 235) | (ag > 235)))
    x0, y0, x1, y1 = bereich or cfg['bereich']
    h, w = d.shape
    ys, xs = slice(int(y0 * h), int(y1 * h)), slice(int(x0 * w), int(x1 * w))
    f_farbe, f_hell = float(farbe[ys, xs].mean()), float(hell[ys, xs].mean())
    anteil = max(f_farbe, f_hell * cfg['belegt_ab'] / cfg.get('hell_ab', 0.04))
    bild = np.repeat(ag[..., None] * 0.6, 3, -1)
    bild[hell] = [255, 220, 0]
    bild[farbe] = [255, 0, 0]
    bild[int(y0 * h), xs] = bild[min(int(y1 * h), h - 1), xs] = [0, 255, 0]
    bild[ys, int(x0 * w)] = bild[ys, min(int(x1 * w), w - 1)] = [0, 255, 0]
    buf = io.BytesIO()
    Image.fromarray(bild.clip(0, 255).astype('uint8')).save(buf, 'PNG')
    vergleich.letzte = {'farbe': round(f_farbe, 4), 'hell': round(f_hell, 4)}
    return anteil, buf.getvalue()


def protokoll(art, jpeg, anteil, belegt, diff, datei='', ordner=None):
    """Jedes Prüfbild mit Ergebnis aufheben: damit lassen sich Schwelle und Bereich später einstellen."""
    d = ordner or os.path.join(HIER, 'bilder')
    os.makedirs(d, exist_ok=True)
    t = time.strftime('%Y-%m-%d_%H%M%S')
    open(os.path.join(d, t + '.jpg'), 'wb').write(jpeg)
    if diff:
        open(os.path.join(d, t + '_diff.png'), 'wb').write(diff)
    neu = not os.path.exists(os.path.join(d, 'protokoll.csv'))
    with open(os.path.join(d, 'protokoll.csv'), 'a') as f:
        if neu:
            f.write('zeit;art;datei;anteil;belegt\n')
        f.write('%s;%s;%s;%.4f;%s\n' % (t, art, datei, anteil, 'ja' if belegt else 'nein'))


def pruefen(m, cfg, art='pruefe', datei=''):
    m.licht(True)
    time.sleep(3)
    jpeg = kamerabild(cfg)
    anteil, diff = vergleich(jpeg, cfg)
    belegt = anteil > cfg['belegt_ab']
    protokoll(art, jpeg, anteil, belegt, diff, datei)
    return belegt, anteil


def melden(text):
    print(text, flush=True)
    if sys.platform == 'darwin':
        subprocess.run(['osascript', '-e', 'display notification %s with title "Dauerdruck"' % json.dumps(text)])


# ---------------------------------------------------------------- Abläufe

def zustand_datei():
    return os.path.join(HIER, 'zustand.json')


def warte_auf_ende(m, timeout_start=600):
    """Erst warten, bis der neue Druck läuft, dann bis er fertig ist. Gibt FINISH/FAILED zurück."""
    t0 = time.time()
    while m.zustand() not in ('PREPARE', 'RUNNING', 'SLICING'):
        m.warten(5)
        if time.time() - t0 > timeout_start:
            raise SystemExit('Druck startet nicht (Zustand %s). SD-Karte drin?' % m.zustand())
    pause_gemeldet = False
    while True:
        m.warten(20)
        z = m.zustand()
        if z in ('FINISH', 'FAILED', 'IDLE'):
            return z
        if z == 'PAUSE' and not pause_gemeldet:
            melden('Drucker pausiert (Fehler %s)' % m.status.get('print_error'))
            pause_gemeldet = True
        if z != 'PAUSE':
            pause_gemeldet = False
        print('  %s %s %% Schicht %s/%s, noch %s min' % (z, m.status.get('mc_percent'), m.status.get('layer_num'),
              m.status.get('total_layer_num'), m.status.get('mc_remaining_time')), flush=True)


def nachschieben(m, cfg, hoehe):
    box = (cfg['x_min'], 0, cfg['x_max'], cfg['y_start_max'] - cfg['kopf_vorn'] - 5)
    block = schiebe_gcode(box, hoehe, cfg, kuehlen=False)
    m.gcode('G28 X ; XY neu referenzieren\n' + block.replace(MARKE, ';'))
    n = len(spuren(box[0], box[2], cfg))
    dauer = 30 + n * (2 * (hoehe + 5) / 15 + 10)  # grob: Z-Fahrten mit 15 mm/s + Schieben
    print('Nachschieben: %d Spuren, warte %d s' % (n, dauer), flush=True)
    m.warten(dauer)


def lauf(dateien, cfg):
    m = Mqtt(cfg)
    m.warten(3)
    if m.zustand() in ('RUNNING', 'PREPARE', 'PAUSE'):
        raise SystemExit('Drucker ist beschäftigt (%s)' % m.zustand())
    for i, quelle in enumerate(dateien, 1):
        ziel, box, hoehe, meld = vorbereiten(quelle, None, cfg)
        for z in meld:
            print('  ' + z)
        print('[%d/%d] %s: hochladen und starten' % (i, len(dateien), os.path.basename(ziel)), flush=True)
        name = hochladen(ziel, cfg)
        m.starten(name)
        json.dump({'datei': name, 'hoehe': hoehe}, open(zustand_datei(), 'w'))
        z = warte_auf_ende(m)
        if z != 'FINISH':
            melden('%s: Druck endet mit %s, Lauf gestoppt' % (name, z))
            return 1
        belegt, anteil = pruefen(m, cfg, 'nach_druck', name)
        if belegt:
            print('  Bett belegt (%.1f %%), schiebe nach' % (anteil * 100), flush=True)
            nachschieben(m, cfg, hoehe)
            belegt, anteil = pruefen(m, cfg, 'nach_nachschieben', name)
        if belegt:
            melden('%s: Bett nach Nachschieben noch belegt (%.1f %%). Bitte abräumen, dann weiter mit den übrigen Dateien.'
                   % (name, anteil * 100))
            return 2
        print('  Bett leer (%.1f %%)' % (anteil * 100), flush=True)
    melden('Alle %d Drucke fertig' % len(dateien))
    return 0


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='befehl', required=True)
    p = sub.add_parser('vorbereiten'); p.add_argument('datei'); p.add_argument('-o', '--ziel')
    p = sub.add_parser('drucken'); p.add_argument('datei')
    sub.add_parser('status')
    p = sub.add_parser('bild'); p.add_argument('-o', '--ziel', default='p1s.jpg')
    sub.add_parser('referenz')
    sub.add_parser('pruefe')
    p = sub.add_parser('schieben'); p.add_argument('--hoehe', type=float)
    p = sub.add_parser('lauf'); p.add_argument('dateien', nargs='+')
    a = ap.parse_args()

    if a.befehl == 'vorbereiten':
        ziel, _, _, meld = vorbereiten(a.datei, a.ziel, lade_config(False))
        for z in meld:
            print(z)
        print('->', ziel)
        return 0
    cfg = lade_config()
    if a.befehl == 'drucken':
        if not a.datei.endswith('.gcode.3mf'):
            raise SystemExit('Erst vorbereiten (oder lauf nehmen)')
        g = brim_pruefen(a.datei)
        if g:
            raise SystemExit('Nicht gedruckt, Brim (%s): Projekt-3MF neu vorbereiten' % g)
        m = Mqtt(cfg)
        name = hochladen(a.datei, cfg)
        m.starten(name)
        m.warten(5)
        print('gestartet: %s (Zustand %s)' % (name, m.zustand()))
    elif a.befehl == 'status':
        m = Mqtt(cfg)
        m.warten(4)
        s = m.status
        print(json.dumps({k: s.get(k) for k in ('gcode_state', 'mc_percent', 'mc_remaining_time', 'layer_num',
                                                'total_layer_num', 'subtask_name', 'bed_temper', 'nozzle_temper',
                                                'print_error')}, ensure_ascii=False, indent=1))
    elif a.befehl == 'bild':
        open(a.ziel, 'wb').write(kamerabild(cfg))
        print('->', a.ziel)
    elif a.befehl == 'referenz':
        m = Mqtt(cfg)
        m.gcode('G28\nG90\nG1 X%.1f Y%.1f F12000\nG1 Z%.1f F900\nM400'
                % (cfg['park_x'], cfg['park_y'], cfg['foto_z']))
        print('Referenzfahrt + Bett auf Fotohöhe, warte 90 s ...', flush=True)
        m.warten(90)
        m.licht(True)
        time.sleep(3)
        jpeg = kamerabild(cfg)
        open(os.path.join(HIER, 'referenz.jpg'), 'wb').write(jpeg)
        protokoll('referenz', jpeg, 0, False, None)
        print('-> referenz.jpg')
    elif a.befehl == 'pruefe':
        m = Mqtt(cfg)
        belegt, anteil = pruefen(m, cfg)
        print('%s (%.2f %% verändert, Grenze %.2f %%)' % ('BELEGT' if belegt else 'leer', anteil * 100,
                                                         cfg['belegt_ab'] * 100))
        return 2 if belegt else 0
    elif a.befehl == 'schieben':
        hoehe = a.hoehe
        if hoehe is None and os.path.exists(zustand_datei()):
            hoehe = json.load(open(zustand_datei()))['hoehe']
        if hoehe is None:
            raise SystemExit('--hoehe angeben (höchstes Teil in mm)')
        nachschieben(Mqtt(cfg), cfg, hoehe)
    elif a.befehl == 'lauf':
        return lauf(a.dateien, cfg)
    return 0


if __name__ == '__main__':
    sys.exit(main() or 0)
