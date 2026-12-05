"""Produktkasten V3 (fable), Run 3: Druckplatten für die neuen Teile (P1S, Bett 256). Die V2-Wannen bleiben, keine Wannen-Platte.

Jede 3MF trägt den Abschiebeblock (ihht/bambu.py write_3mf, abschieben=True). Teile vorn auf der Platte (erste Schicht
unter Y 195, sonst überspringt das Makro das Abschieben), lange Seite in X. Lage je Teil: Fuß/Flansch/Platte aufs Bett.

  halter   Böcke, Halter, Pi-Träger (umgedreht) + 4 Hülsen: ohne Stützen. Klemmen federn -> PETG.
  traeger  OCS-Träger in Einbaulage, 252 lang, ohne Brim, ohne Stützen.
  riegel   Riegel unten L + oben L/R allein (ohne Stützen), seit die Blenden-Platte Support druckte (02.12.).
  blende_patient  nur die korrigierte Patient-Blende (03.12.), Stützen nur vom Bett.
  blenden  3 Blenden (Innenseite aufs Bett, Stützen nur vom Bett); Riegel seit 02.12. auf eigener Platte.

~/.cache/ihht_venv/bin/python produktkasten_v3_fable_3mf.py [platte,...] [--slicen] -> ../druck/produktkasten_v3_fable_<platte>.3mf
"""
import json, os, re, subprocess, sys, tempfile
import numpy as np
from ihht import netz
from ihht.bambu import write_3mf
from teile import produktkasten_v3_fable as F

HERE = os.path.dirname(os.path.abspath(__file__))
KLEIN = dict(layer_height='0.2', wall_loops='3', sparse_infill_density='25%', enable_support='0', brim_type='no_brim')
PROC = dict(layer_height='0.2', wall_loops='4', sparse_infill_density='15%', enable_support='0', brim_type='outer_only', brim_width='3')
STUETZE = dict(enable_support='1', support_type='tree(auto)', support_on_build_plate_only='1', tree_support_branch_distance='10',
               support_top_z_distance='0.3', support_bottom_z_distance='0.3', support_interface_spacing='0.5', support_threshold_angle='30')
ANSCHLUSS = dict(PROC, **STUETZE, wall_loops='5', sparse_infill_density='40%')
OHNE = dict(enable_support='0')
PY_UNTEN = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)     # +Y-Fläche aufs Bett
MY_UNTEN = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)     # -Y-Fläche aufs Bett
UM = np.diag([1.0, -1.0, -1.0])                                    # umgedreht (Oberseite aufs Bett)
Y_MAX = 195.0                                                      # Grenze fürs Abschieben (erste Schicht)
# Platte -> ([(Teil, Drehung, Objekt-Einstellungen)], Prozess). Anordnung automatisch in Reihen von vorn.
PLATTEN = {
    'halter': ([('p3PiTraeger', UM, {}), ('p3BockUnten', None, {}), ('p3BockOben', PY_UNTEN, {}), ('p3BockWhiao', UM, {}),
                ('p3BockWhiau', None, {}), ('p3HalterYlo', PY_UNTEN, {}), ('p3HalterWlovorn', PY_UNTEN, {}),
                ('p3HalterRedlo', PY_UNTEN, {}), ('p3HalterTmix', MY_UNTEN, {})] + [('p3PiHuelse%d' % i, None, {}) for i in (1, 2, 3, 4)], KLEIN),
    'traeger': ([('p3Traeger', None, {})], dict(PROC, brim_type='no_brim')),
    # 02.12.: Blenden-Platte druckte überall Support (abgebrochen) -> Riegel allein, ohne Stützen
    'riegel': ([('p3RiegelUL', None, {}), ('p3RiegelOL', PY_UNTEN, {}), ('p3RiegelOR', PY_UNTEN, {})], dict(PROC, brim_type='no_brim')),
    # 03.12.: Patient-Blende korrigiert (Zapfen 29,0, frei an der Ecksäule, Winkeltülle versetzt), allein nachdrucken
    'blende_patient': ([('p3BlendePatient', PY_UNTEN, {})], ANSCHLUSS),
    # 05.12.: Pi-Träger + 4 Hülsen als ein Teil. Umgedreht: Dome aufs Bett, Platte 3 darüber -> Stützen nur vom Bett
    'pi_komplett': ([('p3PiTraegerKomplett', UM, {})], dict(KLEIN, **STUETZE)),
    # 05.12.: Riegel oben L + R + Bock oben als ein Balken (220 lang), Rückseite aufs Bett, ohne Stützen
    'riegel_oben': ([('p3RiegelOben', PY_UNTEN, {})], dict(PROC, brim_type='no_brim')),
    'blenden': ([('p3BlendeEingang', MY_UNTEN, {}), ('p3BlendeAblass', MY_UNTEN, {}), ('p3BlendePatient', PY_UNTEN, {})], ANSCHLUSS),
}
args = [a for a in sys.argv[1:] if not a.startswith('--')]
wahl = args[0].split(',') if args else list(PLATTEN)
P = {p.name: p for p in F.neu() + F.alt()}
for platte in wahl:
    lage, proc = PLATTEN[platte]
    druck = []
    x, y, reihe = 22.0, 6.0, 0.0
    for name, R, ov in lage:
        m = netz.build(P[name])
        assert m.is_watertight and len(m.split(only_watertight=False)) == 1, name
        if R is not None:
            T = np.eye(4); T[:3, :3] = R
            m.apply_transform(T)
        m.apply_translation(-(m.bounds[0] + m.bounds[1]) / 2 * [1, 1, 0] - [0, 0, m.bounds[0][2]])
        rand = 0.0 if dict(proc, **ov).get('brim_type') == 'no_brim' else float(proc['brim_width'])
        bx, by = m.extents[0] + 2 * rand, m.extents[1] + 2 * rand
        if bx > 230:
            x, y = (256 - bx) / 2, max(y, 30.0)              # langes Teil mittig, hinter der gesperrten Ecke vorn links (x < 18, y < 28)
        elif x + bx > 252:
            x, y, reihe = 22.0, y + reihe + 4.0, 0.0
        assert y + by <= Y_MAX and x + bx <= 255, (platte, name, x, y, bx, by)
        druck.append((P[name].label, m, x + bx / 2, y + by / 2, ov))
        print('%-8s %-18s %5.1f x %5.1f x %5.1f  %5.1f cm³  Mitte %5.1f / %5.1f' % (platte, name, *m.extents, m.volume / 1000, x + bx / 2, y + by / 2))
        x, reihe = x + bx + 4.0, max(reihe, by)
    out = os.path.join(HERE, '..', 'druck', 'produktkasten_v3_fable_%s.3mf' % platte)
    write_3mf(druck, out, proc=proc, abschieben=True)
    if '--slicen' in sys.argv:
        d = tempfile.mkdtemp(prefix='v3slice_')
        r = subprocess.run(['/Applications/BambuStudio.app/Contents/MacOS/BambuStudio', '--slice', '0', '--outputdir', d, os.path.abspath(out)],
                           capture_output=True, text=True, timeout=600)
        g = os.path.join(d, 'plate_1.gcode')
        if not os.path.exists(g):
            print('  SLICEN FEHLGESCHLAGEN (%s): %s' % (r.returncode, (r.stdout + r.stderr)[-300:])); continue
        kopf = open(g, errors='ignore').read(40000)
        ende = open(g, errors='ignore').read()[-6000:]
        zeit = re.search(r'total estimated time: ([^\n;]+)', kopf)
        gramm = re.search(r'total filament weight \[g\] : ([\d.,]+)', kopf)
        print('  GESLICT %s: Zeit %s, %s g, Abschieben: %s' % (platte, zeit.group(1).strip() if zeit else '?', gramm.group(1) if gramm else '?',
              'ja' if 'dauerdruck' in ende and 'übersprungen' not in ende.lower() else 'prüfen'))
