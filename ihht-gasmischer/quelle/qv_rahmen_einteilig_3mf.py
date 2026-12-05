"""QV-Rahmen einteilig (Bodenplatte + 2 Ambosse, qv2/gen_rahmen_einteilig.py): Prüfung und Druckplatte für 2 QVs (hi + lo).

Drucklage C aus review_zusammenfassen.md: Seite x = -44,5 aufs Bett, Achse der Welle waagerecht, Schichten in der Kraftebene.
Ohne Stützen, ohne Brim, mit Abschiebeblock. Beide Teile vorn nebeneinander, lange Seite (83,3) in X, hinten Y <= 195.

~/.cache/ihht_venv/bin/python qv_rahmen_einteilig_3mf.py [--kasten] [--slicen] -> ../druck/qv_rahmen_einteilig.3mf
  --kasten  zusätzlich Überschneidungen im Kastenmodell V3 fable (beide QVs, Fuß innen und außen)
"""
import os, re, subprocess, sys, tempfile
import numpy as np, trimesh
from ihht import netz, qv2
from ihht.bambu import write_3mf

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'qv2'))
import gen_rahmen_einteilig as E1

HERE = os.path.dirname(os.path.abspath(__file__))
ERSETZT = ('Platte', 'AmbossO', 'AmbossU')
schnitt = lambda a, b: trimesh.boolean.intersection([a, b], engine='manifold').volume


def einbau(dx=0.0, dz=0.0, gedreht=False):
    """Netz in Builder-Koordinaten (wie qv2.teile). gedreht: 180° um die Wellenachse (Fuß auf der anderen Seite)."""
    m = netz.build(qv2._teil(E1.rahmen1, 'rahmen1', qv2.ORANGE, True, 0.0, 0.0))
    if gedreht:
        m.apply_transform(np.diag([-1.0, 1.0, -1.0, 1.0]))
    m.apply_translation([dx, 0, dz])
    return m


m = einbau()
assert m.is_watertight and len(m.split(only_watertight=False)) == 1, 'Netz nicht wasserdicht / nicht einteilig'
alt = {t.name: netz.build(t) for t in qv2.teile('')}
v_alt = sum(alt[n].volume for n in ERSETZT)
print('Rahmen einteilig: wasserdicht, 1 Körper, %.1f cm³ (alt Platte + 2 Ambosse %.1f cm³), %.1f x %.1f x %.1f' % (m.volume / 1000, v_alt / 1000, *m.extents))
print('--- Ventil: Überschneidungen (> 0,5 mm³), in Klammern der alte Stand der 3 Teile ---')
for n, t in alt.items():
    if n in ERSETZT:
        continue
    v, v0 = schnitt(m, t), sum(schnitt(alt[a], t) for a in ERSETZT)
    if v > 0.5 or v0 > 0.5:
        print('  %-15s %8.1f mm³ (alt %.1f)' % (n, v, v0))
# Montage: Welle und Lager von vorn, Schlauch von vorn zwischen die Ambosse
frei = trimesh.creation.box(extents=[2 * E1.RV.X_RIB, 2 * E1.YA - 0.02, 60]); frei.apply_transform(np.array([[1, 0, 0, 0], [0, 0, 1, -30 - E1.PT], [0, -1, 0, 0], [0, 0, 0, 1.0]]))
kanal = schnitt(m, frei) - 2 * (2 * E1.RV.X_RIB) * (E1.R_WURZEL ** 2 * (1 - np.pi / 4))
print('Lagerbahn |x| < %.1f zwischen den Ambossflächen ab Platte nach vorn: %.1f mm³ Material außer der Wurzelrundung (0 = Welle, Lager, Hülse von vorn frei)' % (E1.RV.X_RIB, kanal))

if '--kasten' in sys.argv:
    from teile import produktkasten_v3_fable as F
    teile = {p.name: netz.build(p) for p in F.bauen()}
    for seite in ('L', 'R'):
        ref = teile['p2QV%sPlatte' % seite]
        own = netz.build(qv2._teil(E1.RV.platte, 'x', qv2.ORANGE, True, 0.0, 0.0))
        off = ref.bounds[0] - own.bounds[0]
        for gedreht in (False, True):
            k = einbau(gedreht=gedreht); k.apply_translation(off)
            fuss_x = k.bounds[0][0] if not gedreht else k.bounds[1][0]
            print('--- Kasten QV %s, Fuß bei X %.1f ---' % (seite, off[0] + (44.5 if gedreht else -44.5)))
            n_k = 0
            for n, t in teile.items():
                if n in ['p2QV%s%s' % (seite, e) for e in ERSETZT]:
                    continue
                if (k.bounds[0] > t.bounds[1]).any() or (t.bounds[0] > k.bounds[1]).any():
                    continue
                v = schnitt(k, t)
                v0 = sum(schnitt(teile['p2QV%s%s' % (seite, e)], t) for e in ERSETZT)
                if v > 0.5 or v0 > 0.5:
                    n_k += 1; print('  %-18s %8.1f mm³ (alt %.1f)' % (n, v, v0))
            if not n_k:
                print('  keine')

# ---------------- Druckplatte ----------------
T = np.array([[0, 0, 1, 0], [0, -1, 0, 0], [1, 0, 0, 0], [0, 0, 0, 1.0]])      # Builder (X, Y, Z) -> Druck (Z, -Y, X) = Ventil (y, z + 6, x): Drehung, det +1
assert abs(np.linalg.det(T[:3, :3]) - 1) < 1e-9
d = einbau(); d.apply_transform(T)
d.apply_translation(-(d.bounds[0] + d.bounds[1]) / 2 * [1, 1, 0] - [0, 0, d.bounds[0][2]])
assert d.is_watertight and d.volume > 0
sx, sy, sz = d.extents
schicht = trimesh.creation.box(extents=[300, 300, 0.2]); schicht.apply_translation([0, 0, 0.1])
erste = schnitt(d, schicht) / 0.2
print('Drucklage: %.1f x %.1f, Höhe %.1f, Aufstandsfläche %.0f mm²' % (sx, sy, sz, erste))
X0, Y0, LUECKE = 38.0, 8.0, 12.0                                                # hinter der gesperrten Ecke vorn links (x < 18, y < 28)
PRINT = [('QV-Rahmen einteilig hi', d, X0 + sx / 2, Y0 + sy / 2), ('QV-Rahmen einteilig lo', d.copy(), X0 + sx + LUECKE + sx / 2, Y0 + sy / 2)]
assert Y0 + sy <= 195 and X0 + 2 * sx + LUECKE <= 250
out = os.path.join(HERE, '..', 'druck', 'qv_rahmen_einteilig.3mf')
write_3mf(PRINT, out, proc=dict(layer_height='0.2', wall_loops='4', sparse_infill_density='40%', enable_support='0',
                                wall_generator='arachne'), abschieben=True)
if '--slicen' in sys.argv:
    tmp = tempfile.mkdtemp(prefix='qvslice_')
    r = subprocess.run(['/Applications/BambuStudio.app/Contents/MacOS/BambuStudio', '--slice', '0', '--outputdir', tmp, os.path.abspath(out)],
                       capture_output=True, text=True, timeout=600)
    g = os.path.join(tmp, 'plate_1.gcode')
    if not os.path.exists(g):
        print('SLICEN FEHLGESCHLAGEN (%s): %s' % (r.returncode, (r.stdout + r.stderr)[-400:]))
    else:
        txt = open(g, errors='ignore').read()
        zeit = re.search(r'total estimated time: ([^\n;]+)', txt[:40000]); gramm = re.search(r'total filament weight \[g\] : ([\d.,]+)', txt[:40000])
        print('GESLICT: Zeit %s, %s g, Abschieben: %s, G-Code %s' % (zeit.group(1).strip() if zeit else '?', gramm.group(1) if gramm else '?',
              'ja' if 'dauerdruck' in txt[-6000:] and 'übersprungen' not in txt[-6000:].lower() else 'prüfen', g))
