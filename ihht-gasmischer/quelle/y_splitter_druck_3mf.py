"""Gedruckte Y-Splitter als Übergang, bis die Bürkle-Y (8706-0007 hi, 8706-0008 lo) da sind (Alex 03.12.).
Außenmaße wie das Bürkle-Modell in ihht/buerkle.py (Arme 60° auseinander, Armlängen aus masse(), Nabe Ø 1,35 h, h hoch),
damit die Fable-V3-Halter (Klemmen auf Arm-Ø h) passen. Die letzten 9,2 mm jedes Arms sind die erprobte Tülle:
  6/12 (hi): T-Stück v3.4: Kern Ø 7, Wellen Ø 7,5, Spitze Ø 6,2, Bohrung Ø 5 (Alex 02.12.: passt).
  8/14 (lo): Reduzierer 8/6: Kern Ø 9, Wellen Ø 9,5, Spitze Ø 8,2, Bohrung Ø 6,5.
Druck liegend, Flachstelle 0,45 unter dem Wellenscheitel (wie T-Stück), ohne Stützen.
<venv>/bin/python y_splitter_druck_3mf.py  ->  ../druck/y_splitter_druck.3mf"""
import math
import os
import numpy as np
import trimesh
from ihht.bambu import write_3mf
from ihht.buerkle import TYPEN, masse, Y_WINKEL

HERE = os.path.dirname(os.path.abspath(__file__))
L = 9.2                                          # Tüllenlänge ab Wurzel


def tuelle(rc, rw, rt):
    return [(rc, 0.0), (rc, 1.5), (rw, 1.5), (rc, 3.5), (rc, 4.5), (rw, 4.5), (rc, 6.5), (rc, 7.5), (rw, 7.5), (rc, 8.4), (rt, L)]


SORTEN = {  # Bürkle-Nr: (Tüllenprofil, Bohrung r, Name)
    '8706-0007': (tuelle(3.5, 3.75, 3.1), 2.5, 'Y-Splitter hi 6-12'),
    '8706-0008': (tuelle(4.5, 4.75, 4.1), 3.25, 'Y-Splitter lo 8-14'),
}


def dreh(pts):
    pts = [q for i, q in enumerate(pts) if i == 0 or abs(q[0] - pts[i - 1][0]) + abs(q[1] - pts[i - 1][1]) > 1e-9]
    m = trimesh.creation.revolve(pts, sections=96)
    if m.volume < 0:
        m.invert()
    return m


def ausrichten(m, d, start):
    """Mesh mit Achse +Z auf Richtung d (in XY) drehen, Fußpunkt nach start."""
    T = trimesh.geometry.align_vectors([0, 0, 1], [d[0], d[1], 0.0])
    m = m.copy()
    m.apply_transform(T)
    m.apply_translation([start[0], start[1], 0.0])
    return m


def zyl(r, a, b):
    return trimesh.creation.cylinder(radius=r, segment=[a, b], sections=96)


def y_teil(nr):
    prof, rb, name = SORTEN[nr]
    ms = masse(nr)
    h, rn = ms['h'], ms['r_nabe']
    a = math.radians(Y_WINKEL)
    arme = [((1.0, 0.0), ms['stamm']), ((-math.cos(a), math.sin(a)), ms['arm']), ((-math.cos(a), -math.sin(a)), ms['arm'])]
    teile = [zyl(rn, [0, 0, -h / 2], [0, 0, h / 2])]
    bohr = []
    for d, laenge in arme:
        d = np.array(d)
        w = laenge - L
        teile.append(zyl(h / 2, [0, 0, 0], [d[0] * w, d[1] * w, 0]))
        teile.append(ausrichten(dreh([(0.0, 0.0)] + prof + [(0.0, L)]), d, d * w))
        bohr.append(zyl(rb, [0, 0, 0], [d[0] * (laenge + 1), d[1] * (laenge + 1), 0]))
    m = trimesh.boolean.union(teile, engine='manifold')
    m = trimesh.boolean.difference([m] + bohr, engine='manifold')
    flach = prof[2][0] - 0.45                     # Wellenscheitel - 0,45
    m = trimesh.boolean.difference([m, trimesh.creation.box(extents=[200, 200, 20], transform=trimesh.transformations.translation_matrix([0, 0, -flach - 10]))], engine='manifold')
    m = max(m.split(only_watertight=False), key=lambda b: abs(b.volume))   # Splitter ohne Volumen aus dem Schnitt weg
    m.apply_translation([0, 0, -m.bounds[0][2]])
    wand = min(prof[-1][0], prof[0][0]) - rb
    ok = m.is_watertight and len(m.split(only_watertight=False)) == 1 and wand >= 0.6 and rb < flach
    print('%s (%s): %.1f x %.1f x %.1f, wasserdicht %s, dünnste Wand %.2f, Boden %.2f, %s'
          % (name, nr, *m.extents, m.is_watertight, wand, flach - rb, 'OK' if ok else 'FEHLER'))
    return name, m, ok


if __name__ == '__main__':
    hi, mhi, ok1 = y_teil('8706-0007')
    lo, mlo, ok2 = y_teil('8706-0008')
    out = os.path.join(HERE, '..', 'druck', 'y_splitter_druck.3mf')
    write_3mf([(hi, mhi, 100.0, 128.0), (lo, mlo, 160.0, 128.0)], out,
              proc=dict(layer_height='0.2', wall_loops='5', sparse_infill_density='50%', brim_type='no_brim', enable_support='0'))
    print('3MF', out, 'PRÜFUNG', 'OK' if ok1 and ok2 else 'FEHLER')
    raise SystemExit(0 if ok1 and ok2 else 1)
