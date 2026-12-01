"""Reduzierer Schlauch 8/14 auf 6/12, so kurz wie möglich (Alex 01.12.): am Quetschventil zwischen dickem Schlauch und
OCS-Flowmeter (OCS -> kurzes Stück 6/12 -> Reduzierer -> 8/14).
6er-Tülle = Tülle des T-Stücks v3.4 (development_wand): Kern Ø 7, 3 Sägezahn-Wellen Ø 7,5, Spitze Ø 6,2, Bohrung Ø 5, 9,2 lang.
8er-Tülle = dieselbe Form um 2 größer: Kern Ø 9, Wellen Ø 9,5, Spitze Ø 8,2, Bohrung Ø 6,5.
Kein Bund dazwischen, nur ein 45°-Kegel (1 mm): Die Schlauchenden stoßen fast aneinander, das Teil steckt komplett in den Schläuchen.
Druck: 8er-Spitze unten, 6er-Spitze oben, ohne Stützen (alle Überhänge <= 45°), mit Brim.
<venv>/bin/python reduzierer_8_6_3mf.py  ->  ../druck/reduzierer_8_6.3mf"""
import os
import trimesh
from ihht.bambu import write_3mf

HERE = os.path.dirname(os.path.abspath(__file__))
L = 9.2                                         # Tüllenlänge ab Wurzel (wie T-Stück)


def tuelle(rc, rw, rt):
    """(r, a) von der Wurzel (a = 0) zur Spitze (a = L): Wellen mit Stufe zur Wurzel, Rampe zur Spitze."""
    return [(rc, 0.0), (rc, 1.5), (rw, 1.5), (rc, 3.5), (rc, 4.5), (rw, 4.5), (rc, 6.5), (rc, 7.5), (rw, 7.5), (rc, 8.4), (rt, L)]


T8 = tuelle(4.5, 4.75, 4.1)
T6 = tuelle(3.5, 3.75, 3.1)
ZK = L + (4.5 - 3.5)                             # Kegel 45° von Kern 9 auf Kern 7 -> Wurzel der 6er-Tülle
ZT = ZK + L                                      # Gesamthöhe

aussen = [(0.0, 0.0)] + [(r, L - a) for r, a in reversed(T8)] + [(r, ZK + a) for r, a in T6] + [(0.0, ZT)]
R8, R6 = 3.25, 2.5                               # Bohrungen Ø 6,5 / Ø 5,0
zi = 8.2                                         # Innenkegel 45° von 6,5 auf 5,0
innen = [(0.0, -1.0), (R8, -1.0), (R8, zi), (R6, zi + R8 - R6), (R6, ZT + 1.0), (0.0, ZT + 1.0)]


def dreh(pts):
    pts = [q for i, q in enumerate(pts) if i == 0 or abs(q[0] - pts[i - 1][0]) + abs(q[1] - pts[i - 1][1]) > 1e-9]
    m = trimesh.creation.revolve(pts, sections=128)
    if m.volume < 0: m.invert()
    return m


m = trimesh.boolean.difference([dreh(aussen), dreh(innen)], engine='manifold')
ok = m.is_watertight and len(m.split(only_watertight=False)) == 1
wand = min(4.1 - R8, 3.1 - R6, 3.5 - R6)
print('Reduzierer: Höhe %.1f, größter Ø %.1f, wasserdicht %s, Volumen %.2f cm3, dünnste Wand %.2f'
      % (m.extents[2], m.extents[0], m.is_watertight, m.volume / 1000, wand))
ok &= wand >= 0.6
out = os.path.join(HERE, '..', 'druck', 'reduzierer_8_6.3mf')
m2 = m.copy()
write_3mf([('Reduzierer 8-6 A', m, 120.0, 128.0), ('Reduzierer 8-6 B', m2, 136.0, 128.0)], out,
          proc=dict(layer_height='0.12', wall_loops='4', sparse_infill_density='100%', brim_type='outer_only', brim_width='4', enable_support='0'))
print('3MF', out, 'PRÜFUNG', 'OK' if ok else 'FEHLER')
raise SystemExit(0 if ok else 1)
