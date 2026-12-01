"""Produktkasten V2: Innenteile auf einer Platte (01.12.2026), Platte für etwa 2 h auf dem zweiten Drucker.

Riegel unten L/R in Einbaulage (Fuß aufs Bett; Taschen über den Bodendomen werden runde Brücken Ø 9,2),
Riegel oben L/R flach liegend. Keine Stützen. Quelle: teile/produktkasten_v2.py.

<venv>/bin/python produktkasten_v2_innen_3mf.py [Teil,Teil,...] -> ../druck/produktkasten_v2_innen_riegel.3mf
"""
import os, sys
import numpy as np
from ihht import netz
from ihht.bambu import write_3mf
from teile import produktkasten_v2 as V

HERE = os.path.dirname(os.path.abspath(__file__))
PROC = dict(layer_height='0.2', wall_loops='3', sparse_infill_density='15%', enable_support='0',
            brim_type='outer_only', brim_width='3')
FLACH_Y = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]])    # Y-Fläche aufs Bett
# (Teil, Drehung, Mitte x, Mitte y auf dem 256er Bett)
LAGE = [('p2RiegelUL', None, 128.0, 84.0), ('p2RiegelUR', None, 128.0, 172.0),
        ('p2RiegelOL', FLACH_Y, 128.0, 26.0), ('p2RiegelOR', FLACH_Y, 128.0, 230.0)]
nur = sys.argv[1].split(',') if len(sys.argv) > 1 else None

P = {p.name: p for p in V.teile()}
druck = []
for name, R, x, y in LAGE:
    if nur and name not in nur:
        continue
    m = netz.build(P[name])
    assert m.is_watertight and len(m.split(only_watertight=False)) == 1, name
    if R is not None:
        T = np.eye(4); T[:3, :3] = R
        m.apply_transform(T)
    m.apply_translation(-(m.bounds[0] + m.bounds[1]) / 2 * [1, 1, 0] - [0, 0, m.bounds[0][2]])
    druck.append((P[name].label, m, x, y))
    print('%-11s %5.1f x %5.1f x %5.1f  %4.0f cm³' % (name, *m.extents, m.volume / 1000))
out = os.path.join(HERE, '..', 'druck', 'produktkasten_v2_innen_riegel.3mf')
write_3mf(druck, out, proc=PROC)
