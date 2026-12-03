#!/usr/bin/env python3
"""Haftungstest (Backlog „Haftung und Abschieben“, Alex 03.12.2026): Ab welchem Motorstrom rutscht die Magnetplatte
mit, und bei welcher Betttemperatur löst sich ein Teil mit begrenztem Schub?

  python3 haftungstest.py teil                      → testteil.gcode.3mf (Haftplatte 80×80×2 + Schiebewand 15 hoch)
  python3 haftungstest.py drucken oben              → Testteil hochladen und drucken (ohne Abschieben)
  python3 haftungstest.py stufe oben --strom 0.4 --bett 55 [--weg 10]
        → eigener Kurz-Job: X/Y/Z referenzieren (Z hinten), Bett auf Temperatur, EIN Schub mittig mit Motorstrom
          --strom (A, Standard 1.2), höchstens --weg mm nach vorn (0 = nur referenzieren, heizen, Foto); Vergleich mit dem Foto der vorigen Stufe, Zeile in ergebnisse.csv
  python3 haftungstest.py foto oben [name]          → Kamerafoto (Licht an) nach bilder/

Den Drucker vorher im Druckwart auf „Pause“ stellen, sonst startet er den nächsten Queue-Job."""
import argparse
import csv
import json
import os
import sys
import tempfile
import time

HIER = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HIER, '..'))
import dauerdruck as dd  # noqa: E402

DW_CFG = os.path.expanduser('~/druckwart-lauf/data/config.json')
BILDER = os.path.join(HIER, 'bilder')
CSV = os.path.join(HIER, 'ergebnisse.csv')

# Testteil auf dem Bett (mm): Haftplatte + Schiebewand an der Hinterkante
X0, X1, Y0, Y1 = 88.0, 168.0, 30.0, 110.0
BODEN, WAND_T, WAND_H = 2.0, 6.0, 15.0


def cfg_fuer(name):
    cfg = dd.lade_config(False)
    for d in json.load(open(DW_CFG))['drucker']:
        if d['name'] == name or d['id'] == name:
            cfg.update({k: d[k] for k in ('ip', 'seriennummer', 'access_code')})
            return cfg
    raise SystemExit('Drucker %s nicht in %s' % (name, DW_CFG))


def teil():
    sys.path.insert(0, os.path.join(HIER, '..', '..', '..', 'ihht-gasmischer', 'quelle'))
    import trimesh
    import subprocess
    from ihht.bambu import write_3mf
    b, t = X1 - X0, Y1 - Y0
    platte = trimesh.creation.box([b, t, BODEN], trimesh.transformations.translation_matrix([0, 0, BODEN / 2]))
    wand = trimesh.creation.box([b, WAND_T, WAND_H],
                                trimesh.transformations.translation_matrix([0, t / 2 - WAND_T / 2, WAND_H / 2]))
    m = trimesh.boolean.union([platte, wand], engine='manifold')
    m.apply_translation([-m.bounds[0][0] - b / 2, -m.bounds[0][1] - t / 2, -m.bounds[0][2]])
    out = os.path.join(HIER, 'testteil.3mf')
    write_3mf([('Haftplatte 80x80 mit Schiebewand', m, (X0 + X1) / 2, (Y0 + Y1) / 2)], out, abschieben=False,
              proc=dict(layer_height='0.2', wall_loops='3', sparse_infill_density='15%', brim_type='no_brim',
                        enable_support='0'))
    d = tempfile.mkdtemp()
    subprocess.run([dd.BAMBU, '--slice', '0', '--outputdir', d, '--export-3mf', 'testteil.gcode.3mf', out],
                   capture_output=True, timeout=600)
    s = os.path.join(d, 'testteil.gcode.3mf')
    if not os.path.exists(s):
        raise SystemExit('Slicen fehlgeschlagen')
    ziel = os.path.join(HIER, 'testteil.gcode.3mf')
    os.replace(s, ziel)
    info = dd.druckinfo(ziel)
    print('->', ziel, '%d min, %.1f g, Haftfläche %d mm²' % (info['sekunden'] // 60, info['gramm'], b * t))


def warte_fertig(m, max_s):
    gesehen, ende = False, time.time() + max_s
    while time.time() < ende:
        m.warten(5)
        gs = m.zustand()
        if gs in ('RUNNING', 'PREPARE'):
            gesehen = True
        elif gesehen and gs in ('FINISH', 'FAILED', 'IDLE'):
            return gs
        elif not gesehen and time.time() > ende - max_s + 180:
            return 'NICHT GESTARTET (%s)' % gs
    return 'ZEIT ABGELAUFEN (%s)' % m.zustand()


def foto(cfg, m, name):
    os.makedirs(BILDER, exist_ok=True)
    m.licht(True)
    m.warten(4)
    jpeg = dd.kamerabild(cfg)
    p = os.path.join(BILDER, time.strftime('%m%d-%H%M%S-') + name + '.jpg')
    open(p, 'wb').write(jpeg)
    return p


def stufe_gcode(strom, bett, weg, cfg):
    xm = (X0 + X1) / 2
    y_start = Y1 + cfg['kopf_vorn'] + 5
    z, z_frei = cfg['schiebe_z'], WAND_H + 5
    g = ['M106 P1 S0', 'M106 P2 S0', 'M106 P3 S0', 'M17 X1.2 Y1.2 Z0.75', 'M104 S0', 'G90',
         'G28 X ; X und Y referenzieren',
         'G1 X135 Y253 F12000 ; hinten über die Stahlkante, weg vom Teil',
         'G28 Z P0 T300 ; Z referenzieren wie im Startskript',
         'G1 Z%.1f F900' % z_frei,
         'M140 S%d' % bett,
         'M190 S%d ; Bett auf Prüftemperatur (warten, auch beim Abkühlen)' % bett,
         ]
    if weg > 0:
        g += ['G1 X%.1f Y%.1f F12000 ; hinter das Teil' % (xm, y_start),
              'G1 Z%.2f F900 ; Bett hoch bis Schiebehöhe' % z,
              'M400',
              'M17 X%.2f Y%.2f ; Prüfstrom' % (strom, strom),
              'G1 Y%.1f F%d ; schieben, höchstens %.0f mm über die Wand hinaus' % (Y1 - weg, cfg['schiebe_f'], weg),
              'M400',
              'M17 X1.2 Y1.2 Z0.75',
              'G1 Z%.1f F900' % z_frei,
              'G28 X ; neu referenzieren (Schrittverlust beim Blockieren)',
              'G90']
    g += [
         'G1 X%.1f Y%.1f F12000 ; parken' % (cfg['park_x'], cfg['park_y']),
         'G1 Z40 F900 ; Fotohöhe: Bett oben, ganze Platte im Bild',
         'M400',
         'M17 X0.8 Y0.8 Z0.5']
    return '\n'.join(g)


def stufe(name, strom, bett, weg):
    if not 0.1 <= strom <= 1.2 or not 15 <= bett <= 65 or not 0 <= weg <= 30:
        raise SystemExit('Werte außerhalb der Sicherungsgrenzen (Strom 0,1–1,2 A, Bett 15–65 °C, Weg ≤ 30 mm)')
    cfg = cfg_fuer(name)
    m = dd.Mqtt(cfg)
    m.warten(3)
    if m.zustand() not in ('IDLE', 'FINISH', 'FAILED'):
        raise SystemExit('Drucker ist nicht frei: %s' % m.zustand())
    # Vergleich mit dem Nachher-Foto der vorigen Stufe (gleiche Bettposition: geparkt, Fotohöhe)
    letzte = os.path.join(BILDER, 'letzte_%s.txt' % name)
    vorher = open(letzte).read().strip() if os.path.exists(letzte) else foto(cfg, m, 'vorher-%.2fA-%dC' % (strom, bett))
    d = tempfile.mkdtemp()
    # eigener Name je Stufe: bei gleichem Namen führte der P1S die neue Datei nicht aus (03.12., 22 s „FINISH“)
    name_d = 'ht-%s.gcode.3mf' % time.strftime('%H%M%S')
    datei = os.path.join(d, name_d)
    dd.nur_schieben_datei(datei, stufe_gcode(strom, bett, weg, cfg))
    dd.hochladen(datei, cfg)
    m.starten(name_d)
    t0 = time.time()
    gs = warte_fertig(m, 3600)
    st = m.status
    nachher = foto(cfg, m, 'nachher-%.2fA-%dC' % (strom, bett))
    open(letzte, 'w').write(nachher)
    anteil = None
    try:
        anteil, diff = dd.vergleich(open(nachher, 'rb').read(), cfg, ref=vorher)
        open(nachher.replace('.jpg', '-diff.png'), 'wb').write(diff)
    except SystemExit as e:
        print('Vergleich:', e)
    neu = not os.path.exists(CSV)
    with open(CSV, 'a', newline='') as f:
        w = csv.writer(f, delimiter=';')
        if neu:
            w.writerow(['zeit', 'drucker', 'strom_A', 'bett_soll_C', 'bett_ist_C', 'weg_mm', 'ende', 'dauer_s',
                        'veraendert_prozent', 'vorher', 'nachher', 'beobachtung'])
        w.writerow([time.strftime('%Y-%m-%d %H:%M'), name, strom, bett, st.get('bed_temper'), weg, gs,
                    int(time.time() - t0), '' if anteil is None else round(anteil * 100, 2),
                    os.path.basename(vorher), os.path.basename(nachher), ''])
    print('Stufe %.2f A / %d °C: %s nach %d s, Bett %s °C, verändert %s %%\n  vorher %s\n  nachher %s'
          % (strom, bett, gs, time.time() - t0, st.get('bed_temper'),
             '?' if anteil is None else '%.2f' % (anteil * 100), vorher, nachher))


def drucken(name):
    cfg = cfg_fuer(name)
    datei = os.path.join(HIER, 'testteil.gcode.3mf')
    m = dd.Mqtt(cfg)
    m.warten(3)
    if m.zustand() not in ('IDLE', 'FINISH', 'FAILED'):
        raise SystemExit('Drucker ist nicht frei: %s' % m.zustand())
    dd.hochladen(datei, cfg)
    m.starten(os.path.basename(datei))
    print('Testteil gestartet auf', name, '→', warte_fertig(m, 4 * 3600))


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest='befehl', required=True)
    sub.add_parser('teil')
    p = sub.add_parser('drucken'); p.add_argument('drucker')
    p = sub.add_parser('stufe'); p.add_argument('drucker'); p.add_argument('--strom', type=float, required=True)
    p.add_argument('--bett', type=int, required=True); p.add_argument('--weg', type=float, default=10)
    p = sub.add_parser('foto'); p.add_argument('drucker'); p.add_argument('name', nargs='?', default='foto')
    a = ap.parse_args()
    if a.befehl == 'teil':
        teil()
    elif a.befehl == 'drucken':
        drucken(a.drucker)
    elif a.befehl == 'stufe':
        stufe(a.drucker, a.strom, a.bett, a.weg)
    elif a.befehl == 'foto':
        cfg = cfg_fuer(a.drucker)
        m = dd.Mqtt(cfg)
        print(foto(cfg, m, a.name))


if __name__ == '__main__':
    main()
