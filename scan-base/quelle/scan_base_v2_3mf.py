"""Scan-Base v2 (light): Netze bauen, pruefen (dicht, ein Koerper, Passungen im Zusammenbau), Bambu-3MF + Viewer-Daten schreiben.
python3 scan_base_v2_3mf.py  ->  ../druck/scan_base_v2.3mf, ../druck/scan_base_v2_*.stl, ../ansicht/models_v2.js"""
import base64, json, os, sys
import cadquery as cq, trimesh
import scan_base_v2 as S

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, '..', '..', 'ihht-gasmischer', 'quelle'))
from ihht.bambu import write_3mf  # noqa: E402

DRUCK = os.path.join(HERE, '..', 'druck'); ANS = os.path.join(HERE, '..', 'ansicht')
os.makedirs(DRUCK, exist_ok=True); os.makedirs(ANS, exist_ok=True)


def mesh(w):
    p = '/tmp/_sb.stl'
    cq.exporters.export(w, p, tolerance=0.02, angularTolerance=0.1)
    return trimesh.load(p)


M = {k: mesh(f()) for k, f in S.PARTS.items()}
ok = True
for n, m in M.items():
    b = m.bounds; k = len(m.split(only_watertight=False))
    print('%-8s %7.1f cm3  dicht %-5s Koerper %d  %5.1f x %5.1f x %5.1f' % (n, m.volume / 1000, m.is_watertight, k, *m.extents))
    ok &= m.is_watertight and k == 1


def moved(m, dx=0, dy=0, dz=0):
    m = m.copy(); m.apply_translation([dx, dy, dz]); return m


def iv(a, b):
    return trimesh.boolean.intersection([a, b], engine='manifold').volume


ZH = S.Z3 + S.POST_H                     # Kopf sitzt auf Saeulenoberkante
for kopf in ('kopf_a', 'kopf_b'):
    v = iv(M['base'], moved(M[kopf], dz=ZH)); print('base x %s: %.3f mm3' % (kopf, v)); ok &= v < 0.01
# Keilklemme: Dummy-Teil (Dicke t) an fester Backe, Keil eingeschoben bis Kontakt
for t in (0.5, 4.0, 7.8):
    y_tip = (t - (S.WALL_X0 - S.FACE_X - S.KEIL_SPITZE)) / S.TAN
    yc = min(y_tip + 5.5, 9.5)                       # Teil liegt im eingegriffenen Bereich des Keils
    teil = trimesh.creation.box(extents=[t - 0.02, 9, 10]); teil.apply_translation([S.FACE_X + t / 2, yc, S.HEAD_T + 5.01])
    k = moved(M['keil'], S.FACE_X + t + 0.01, y_tip + 0.03, S.HEAD_T + 0.01)
    v1, v2, v3 = iv(k, M['kopf_a']), iv(k, teil), iv(teil, M['kopf_a'])
    eing = 15 - y_tip
    print('Keil t=%.1f mm: Spitze y=%.1f, Eingriff %.1f mm, Ueberschneidung Keil/Kopf %.3f Keil/Teil %.3f Teil/Kopf %.3f' % (t, y_tip, eing, v1, v2, v3))
    ok &= max(v1, v2, v3) < 0.05 and eing >= 9.5
v = iv(moved(M['klammer'], dz=S.HEAD_T), M['kopf_b']); print('klammer x kopf_b: %.3f mm3' % v); ok &= v < 0.01
print('PRUEFUNG', 'OK' if ok else 'FEHLER')
if not ok:
    sys.exit(1)

for n, m in M.items():
    m.export(os.path.join(DRUCK, 'scan_base_v2_%s.stl' % n))


def lay(m):
    m = m.copy(); c = m.bounds.mean(axis=0); m.apply_translation([-c[0], -c[1], -m.bounds[0][2]]); return m


PRINT = [('Base', lay(M['base']), 85.0, 128.0),
         ('Kopf A Keilklemme', lay(M['kopf_a']), 160.0, 205.0),
         ('Keil 1', lay(M['keil']), 150.0, 150.0), ('Keil 2', lay(M['keil']), 170.0, 150.0),
         ('Kopf B Platte', lay(M['kopf_b']), 215.0, 205.0),
         ('Klammer', lay(M['klammer']), 200.0, 85.0)]
for n, m, x, y in PRINT:
    b = m.bounds
    print('%-18s x %6.1f..%6.1f  y %6.1f..%6.1f  h %5.1f' % (n, x + b[0][0], x + b[1][0], y + b[0][1], y + b[1][1], b[1][2]))
write_3mf(PRINT, os.path.join(DRUCK, 'scan_base_v2.3mf'),
          proc=dict(layer_height='0.2', wall_loops='2', top_shell_layers='4', bottom_shell_layers='3', sparse_infill_density='10%', sparse_infill_pattern='gyroid',
                    enable_support='0', brim_type='no_brim', brim_width='0'))

# Viewer: Zusammenbau (Kopf A mit Keil und Musterteil 3 mm, Kopf B daneben gezeigt)
t = 3.0; y_tip = (t - (S.WALL_X0 - S.FACE_X - S.KEIL_SPITZE)) / S.TAN
teil = trimesh.creation.box(extents=[t, 9, 12]); teil.apply_translation([S.FACE_X + t / 2, min(y_tip + 5.5, 9.5), S.HEAD_T + 6])
SCENE = {'base': M['base'], 'kopf_a': moved(M['kopf_a'], dz=ZH), 'keil': moved(M['keil'], S.FACE_X + t, y_tip, ZH + S.HEAD_T),
         'teil': moved(teil, dz=ZH), 'kopf_b': moved(M['kopf_b'], 75, 0, 0), 'klammer': moved(M['klammer'], 75, 0, S.HEAD_T)}
data = {k: base64.b64encode(trimesh.exchange.stl.export_stl(m)).decode() for k, m in SCENE.items()}
open(os.path.join(ANS, 'models_v2.js'), 'w').write('window.MODELS=' + json.dumps(data) + ';\n')
print('Viewer-Daten', os.path.getsize(os.path.join(ANS, 'models_v2.js')))
