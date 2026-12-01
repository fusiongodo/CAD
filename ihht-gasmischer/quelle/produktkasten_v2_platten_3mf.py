"""Produktkasten V2: restliche Druckplatten fürs Chassis (01.12.2026).

  deckel_links   Rahmen links ohne Mulde (seit 01.12. abends), Oberseite aufs Bett. Stützen nur unter der Lasche über
                 der Naht (2,4 über dem Bett, unter dem gedruckten Rahmen rechts): nur vom Bett aus, Bäume halb so dicht
                 (Abstand 10), Kontaktschicht halb so dicht, 0,3 Abstand.
  mulde          Display-Mulde, Boden aufs Bett, ohne Stützen (Ohren mit 45° darunter) + Klötzchen der vorderen
                 Mittelschraube. Alex 01.12.: Rahmen mit Mulde kopfüber hätte den Mulden-Boden auf großer Stützfläche.
  tag            Rahmen rechts (Oberseite aufs Bett, ohne Stützen) + OCS-Träger (Einbaulage, um Z gedreht; nur die 2 Arme
                 bekommen Stützen vom Bett) + offene Kleinteile aus der Queue mit ihren eigenen Einstellungen:
                 Steckhalter Hi v3.6, Adapter CPAP-CPAP, Adapter CPAP-Tülle 7.
  klappe         Display-Klappe (Außenseite aufs Bett) + 2 Getriebeplatten mit 2 mm Motor-Distanz eingebaut
                 (Rückseite aufs Bett, ersetzen die Distanzplatten, Alex 01.12.), ohne Stützen.
  anschluesse    Anschlüsse 8/14: Sammler, 3 Blenden (Eingang, Ablass, Patient), 2 Splitter, 2 Ablass- und 2 Zufuhr-Winkel,
                 alle mit Kanälen, je in der Lage aus DRUCK_OBEN (Kanaldächer oben). Stützen nur vom Bett.
  getriebe_einzeln  1 Getriebeplatte allein vorn auf dem Bett, Testteil für das automatische Abschieben (Dauerdruck).

<venv>/bin/python produktkasten_v2_platten_3mf.py [platte,...] -> ../druck/produktkasten_v2_<platte>.3mf
"""
import os, re, sys, zipfile
import numpy as np
import trimesh
from ihht import netz, qv2
from ihht.bambu import write_3mf
from teile import produktkasten_v2 as V

HERE = os.path.dirname(os.path.abspath(__file__))
PROC = dict(layer_height='0.2', wall_loops='4', sparse_infill_density='15%', enable_support='0',
            brim_type='outer_only', brim_width='5')
STUETZE = dict(enable_support='1', support_type='tree(auto)', support_on_build_plate_only='1',
               tree_support_branch_distance='10', support_top_z_distance='0.3', support_bottom_z_distance='0.3',
               support_interface_spacing='0.5', support_threshold_angle='30')
OBEN_AUFS_BETT = np.diag([1.0, -1.0, -1.0])
Y_AUFS_BETT = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)
DREH_Z = np.array([[0, -1, 0], [1, 0, 0], [0, 0, 1]], float)
# Kleinteile: Netz in Drucklage aus ihrer eigenen 3MF (Quelle jeweils quelle/<name>_3mf.py), Einstellungen wie dort
OCS_HI = dict(wall_loops='5', sparse_infill_density='50%', sparse_infill_pattern='gyroid', top_shell_layers='5',
              bottom_shell_layers='4', enable_support='1', support_type='tree(auto)', support_on_build_plate_only='0')
ADAPTER = dict(wall_loops='4', sparse_infill_density='40%', brim_type='no_brim')
GETRIEBE = dict(wall_loops='4', sparse_infill_density='40%', brim_type='no_brim')
RUECKSEITE_AUFS_BETT = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)   # Getriebeplatte: Motorseite unten
# Anschlüsse: dicht (5 Wände, 40 %), Stützen nur vom Bett (Flansch der Blenden, Unterseite liegender Tüllen); in den
# Kanälen keine, weil sie nur vom Bett wachsen dürfen und die Kanaldächer 45° haben
ANSCHLUSS = dict(PROC, **STUETZE, wall_loops='5', sparse_infill_density='40%', brim_width='3')
# Platte -> [(Teil oder 'datei.3mf#i', Drehung, Mitte x, Mitte y, Objekt-Einstellungen)], Prozess der Platte.
# Ecke vorn links (x < 18, y < 28) ist beim P1S gesperrt.
PLATTEN = {
    'deckel_links': ([('p2RahmenL', OBEN_AUFS_BETT, 128.0, 140.0, {})], dict(PROC, **STUETZE)),
    'mulde': ([('p2Mulde', None, 128.0, 116.0, {}), ('p2MuldeKlotz', None, 128.0, 20.0, {})], PROC),
    'tag': ([('p2RahmenR', OBEN_AUFS_BETT, 66.0, 140.0, {}),
             ('p2Traeger', DREH_Z, 150.7, 140.0, STUETZE),
             ('development_wand_hi.3mf#0', DREH_Z, 210.0, 145.0, OCS_HI),
             ('cpap_cpap_adapter.3mf#0', None, 200.0, 216.0, ADAPTER),
             ('cpap_o2_adapter.3mf#0', None, 232.0, 216.0, ADAPTER)], PROC),
    'klappe': ([('p2KlappeAuf', Y_AUFS_BETT, 128.0, 181.0, {}),
                ('qv2:Getriebeplatte#a', RUECKSEITE_AUFS_BETT, 65.0, 64.0, GETRIEBE),
                ('qv2:Getriebeplatte#b', RUECKSEITE_AUFS_BETT, 165.0, 64.0, GETRIEBE)], PROC),
    # Anschlüsse 8/14 (Alex 01.12.): Formstücke mit Kanälen, Lage = DRUCK_OBEN in teile/produktkasten_v2.py (Kanaldach oben)
    'anschluesse': ([('p2Sammler', OBEN_AUFS_BETT, 128.0, 27.0, {}),
                     ('p2BlendeEingangV8x14', Y_AUFS_BETT, 40.0, 82.0, {}),
                     ('p2BlendeAblassV8x14', Y_AUFS_BETT, 100.0, 82.0, {}),
                     ('p2BlendePatient', RUECKSEITE_AUFS_BETT, 160.0, 82.0, {}),
                     ('p2WZufuhrHiV8x14', None, 222.0, 68.0, {}),
                     ('p2WZufuhrLoV8x14', None, 222.0, 104.0, {}),
                     ('p2SplitterHiV8x14', Y_AUFS_BETT, 32.0, 160.0, {}),
                     ('p2SplitterLoV8x14', Y_AUFS_BETT, 75.0, 160.0, {}),
                     ('p2WAblassHiV8x14', Y_AUFS_BETT, 118.0, 145.0, {}),
                     ('p2WAblassLoV8x14', Y_AUFS_BETT, 118.0, 178.0, {})], ANSCHLUSS),
    # Testteil Dauerdruck (Abschieben): vorn, lange Seite in X, hinteres Ende Y 94 (Grenze 195)
    'getriebe_einzeln': ([('qv2:Getriebeplatte#a', RUECKSEITE_AUFS_BETT, 128.0, 60.0, GETRIEBE)], PROC),
}
TITEL = {'qv2:Getriebeplatte#a': 'QV Getriebeplatte a (Motor-Distanz 2)', 'qv2:Getriebeplatte#b': 'QV Getriebeplatte b (Motor-Distanz 2)',
         'development_wand_hi.3mf#0': 'OCS-Steckhalter Hi v3.6', 'cpap_cpap_adapter.3mf#0': 'Adapter CPAP auf CPAP',
         'cpap_o2_adapter.3mf#0': 'Adapter CPAP auf Tuelle 7'}


def aus_3mf(quelle):
    datei, i = quelle.split('#')
    t = zipfile.ZipFile(os.path.join(HERE, '..', 'druck', datei)).read('3D/Objects/part_%s.model' % i).decode()
    v = np.array(re.findall(r'<vertex x="([-\d.e]+)" y="([-\d.e]+)" z="([-\d.e]+)"', t), float)
    f = np.array(re.findall(r'<triangle v1="(\d+)" v2="(\d+)" v3="(\d+)"', t), int)
    return trimesh.Trimesh(v, f, process=False)
wahl = sys.argv[1].split(',') if len(sys.argv) > 1 else list(PLATTEN)

P = {p.name: p for p in V.teile()}
for platte in wahl:
    lage, proc = PLATTEN[platte]
    druck = []
    belegt = []
    for name, R, x, y, ov in lage:
        if name.startswith('qv2:'):
            m = netz.build({q.name: q for q in qv2.teile('g_')}['g_' + name[4:].split('#')[0]])
        else:
            m = aus_3mf(name) if '#' in name else netz.build(P[name])
        assert m.is_watertight and len(m.split(only_watertight=False)) == 1, name
        if R is not None:
            T = np.eye(4); T[:3, :3] = R
            m.apply_transform(T)
        m.apply_translation(-(m.bounds[0] + m.bounds[1]) / 2 * [1, 1, 0] - [0, 0, m.bounds[0][2]])
        lo, hi = np.array([x, y]) - m.extents[:2] / 2, np.array([x, y]) + m.extents[:2] / 2
        rand = 0.0 if dict(proc, **ov).get('brim_type') == 'no_brim' else float(proc['brim_width'])
        lo, hi = lo - rand, hi + rand
        assert lo.min() >= 1 and hi.max() <= 255 and not (lo[0] < 18 and lo[1] < 28), (name, lo, hi)
        for a, b, n in belegt:
            assert hi[0] + 1 <= a[0] or b[0] + 1 <= lo[0] or hi[1] + 1 <= a[1] or b[1] + 1 <= lo[1], (name, n)
        belegt.append((lo, hi, name))
        druck.append((TITEL.get(name) or P[name].label.replace(' (offen 90°)', ''), m, x, y, ov))
        print('%-14s %-12s %5.1f x %5.1f x %5.1f  %4.0f cm³' % (platte, name, *m.extents, m.volume / 1000))
    write_3mf(druck, os.path.join(HERE, '..', 'druck', 'produktkasten_v2_%s.3mf' % platte), proc=proc)
