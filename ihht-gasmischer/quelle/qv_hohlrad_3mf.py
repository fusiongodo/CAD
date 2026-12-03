"""2 x Hohlrad OHNE Griff-Kragen (Alex 03.12.: Kragen mit Steckschlitzen für den Steckgriff wird nicht gebraucht).
Geometrie wie qv_hohlrad_griff_v2.3mf, nur mit QV_GRIFF=0 (qv2/gen_getriebe.py): kein Kragen, keine Fase darunter,
keine Schlitze. Verzahnung, Zweiflach-Tasche, Hals und radiale M3 unverändert.
<venv>/bin/python qv_hohlrad_3mf.py  ->  ../druck/qv_hohlrad_ohne_griff.3mf (ohne Stützen)."""
import math
import os
os.environ['QV_GRIFF'] = '0'                    # vor dem Import von qv2 setzen
import trimesh  # noqa: E402
from ihht import qv2  # noqa: E402
from ihht.netz import build as netz  # noqa: E402
from ihht.bambu import write_3mf  # noqa: E402

G = qv2.G
assert not G.GRIFF, 'QV_GRIFF wurde nicht übernommen'
HERE = os.path.dirname(os.path.abspath(__file__))
m = netz(qv2._teil(G.hohlrad, G.hohlrad.name, qv2.ORANGE, True, 0.0, 0.0))
k = len(m.split(only_watertight=False))
print('Hohlrad ohne Kragen: wasserdicht %s, Körper %d, %.1f x %.1f x %.1f' % (m.is_watertight, k, *m.extents))
ok = m.is_watertight and k == 1

m.apply_transform(trimesh.transformations.rotation_matrix(math.pi / 2, [1, 0, 0]))   # Scheibe (zur Wand) aufs Bett, wie v2
c = m.bounds.mean(axis=0)
m.apply_translation([-c[0], -c[1], -m.bounds[0][2]])
print('Drucklage %.1f x %.1f x %.1f' % tuple(m.extents))
out = os.path.join(HERE, '..', 'druck', 'qv_hohlrad_ohne_griff.3mf')
write_3mf([('Hohlrad a', m, 80.0, 128.0), ('Hohlrad b', m.copy(), 176.0, 128.0)], out,
          proc=dict(layer_height='0.2', wall_loops='4', sparse_infill_density='40%', brim_type='no_brim', enable_support='0'))
print('3MF', out, 'PRÜFUNG', 'OK' if ok else 'FEHLER')
raise SystemExit(0 if ok else 1)
