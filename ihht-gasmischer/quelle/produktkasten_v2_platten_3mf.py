"""Produktkasten V2: restliche Druckplatten fürs Chassis (01.12.2026).

  deckel_links   Rahmen links, Oberseite aufs Bett. Mulde-Boden (21 über dem Bett) braucht Stützen: nur vom Bett aus,
                 Bäume halb so dicht (Abstand 10), Kontaktschicht halb so dicht, 0,3 Abstand (Alex 01.12.).
  deckel_rechts  Rahmen rechts (Oberseite aufs Bett) + Display-Klappe (Außenseite aufs Bett), ohne Stützen.
  traeger        OCS-Träger in Einbaulage; nur die 2 Arme (26 frei auf Z 48) bekommen Stützen vom Bett.

<venv>/bin/python produktkasten_v2_platten_3mf.py [platte,...] -> ../druck/produktkasten_v2_<platte>.3mf
"""
import os, sys
import numpy as np
from ihht import netz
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
# Platte -> [(Teil, Drehung, Mitte x, Mitte y)], Prozess. Ecke vorn links (x < 18, y < 28) ist beim P1S gesperrt.
PLATTEN = {
    'deckel_links': ([('p2RahmenL', OBEN_AUFS_BETT, 128.0, 140.0)], dict(PROC, **STUETZE)),
    'deckel_rechts': ([('p2RahmenR', OBEN_AUFS_BETT, 56.0, 140.0), ('p2KlappeAuf', DREH_Z @ Y_AUFS_BETT, 178.5, 140.0)], PROC),
    'traeger': ([('p2Traeger', None, 128.0, 128.0)], dict(PROC, **STUETZE)),
}
wahl = sys.argv[1].split(',') if len(sys.argv) > 1 else list(PLATTEN)

P = {p.name: p for p in V.teile()}
for platte in wahl:
    lage, proc = PLATTEN[platte]
    druck = []
    for name, R, x, y in lage:
        m = netz.build(P[name])
        assert m.is_watertight and len(m.split(only_watertight=False)) == 1, name
        if R is not None:
            T = np.eye(4); T[:3, :3] = R
            m.apply_transform(T)
        m.apply_translation(-(m.bounds[0] + m.bounds[1]) / 2 * [1, 1, 0] - [0, 0, m.bounds[0][2]])
        lo, hi = np.array([x, y]) - m.extents[:2] / 2, np.array([x, y]) + m.extents[:2] / 2
        assert lo.min() >= 3 and hi.max() <= 253, (name, lo, hi)
        druck.append((P[name].label.replace(' (offen 90°)', ''), m, x, y))
        print('%-14s %-12s %5.1f x %5.1f x %5.1f  %4.0f cm³' % (platte, name, *m.extents, m.volume / 1000))
    write_3mf(druck, os.path.join(HERE, '..', 'druck', 'produktkasten_v2_%s.3mf' % platte), proc=proc)
