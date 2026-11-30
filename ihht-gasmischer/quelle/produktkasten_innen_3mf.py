"""Produktkasten V1-Innenteile (29.11.2026): Zusammenbau, Kollisionsprüfung, Druckplatten, 3D-Ansicht.

Maße und Teile: ihht/kasten.py. Im Zusammenbau stecken die echten Ventil-Teile (ihht/qv2.py, M8-Kern) und von der
Development-Wand die OCS-Steckhalter Hi / Lo / Mix samt OCS-Dummies und die Pi-/Pico-Träger samt Dummies, auf den
Zwischenboden gelegt (Raster 10 wie an der Wand, Schrauben treffen Rasterlöcher).

<venv>/bin/python produktkasten_innen_3mf.py
  -> ../druck/produktkasten_innen_1_deckel.3mf, _2_zwischenboden.3mf, _3_boecke_konsolen.3mf, _4_blenden.3mf,
     _5_deckel_blenden_konsolen.3mf (eine Platte für die 300-g-Restspule)
  -> ../ansicht/produktkasten.html (Zusammenbau zum Drehen)
"""
import json, os, sys
import numpy as np
import trimesh
from ihht import kasten as K, qv2, netz
from ihht.bambu import write_3mf
from ihht.wand import WT as WAND_T, GX, GZ

HERE = os.path.dirname(os.path.abspath(__file__))
DRUCK = os.path.join(HERE, '..', 'druck')
BED = 256.0

# ---------------- Kastenteile ----------------
teile = {}                                     # name -> (label, mesh, farbe, gedruckt, gruppe)
def add(name, label, m, col, printed=True, gruppe=None):
    teile[name] = (label, m, col, printed, gruppe or name)

add('wanne', 'Wanne V1 (gedruckt)', K.wanne(), K.BEIGE, gruppe='wanne')
add('deckel', 'Deckel', K.deckel(), K.BEIGE)
add('zwischenboden', 'Zwischenboden (Raster 10)', K.zwischenboden(), K.HELL)
for s, n in ((-1, 'L'), (1, 'R')):
    add('bock' + n, 'QV-Bock %s' % ('links (hi)' if s < 0 else 'rechts (lo)'), K.bock(s), K.HELL)
for i, m in enumerate(K.konsolen()):
    add('konsole%d' % i, 'Konsole %d (%s)' % (i + 1, K.KONSOLEN[i][0]), m, K.HELL)
for name, aussen, m in K.blenden():
    add('blende_' + name.split()[0].lower() + '_' + name.split()[-1].strip('()').lower(), 'Blende %s (außen %s)' % (name, aussen), m, K.GRUEN)

# ---------------- Ventile (echte Teile) ----------------
for s, n in ((-1, 'L'), (1, 'R')):
    for p in qv2.teile('qv%s_' % n, s * K.QX, K.QZ, printed=False):
        m = netz.build(p)
        m.apply_translation([0, K.WY, 0])
        add(p.name, 'QV %s: %s' % (n, p.label), m, tuple(p.col[:3]), False, gruppe='qv' + n)

# ---------------- Development-Wand-Teile auf dem Zwischenboden ----------------
from teile import wand_ocshalter, wand_dummies, wand_traeger
dev = {p.name: p for p in wand_ocshalter.bauen() + wand_dummies.bauen() + wand_traeger.bauen()}
R_VORN = [[1, 0, 0], [0, 0, 1], [0, -1, 0]]          # Wandvorderseite (Halter, -Y) -> nach oben
R_HINTEN = [[-1, 0, 0], [0, 0, 1], [0, 1, 0]]        # Wandrückseite (Träger, +Y) -> nach oben
GRUPPEN = [  # (Gruppe, Teile, Drehung, Höhe der Wandfläche, Ziel: x-Kante links, y-Mitte)
    ('pi', ['dwTraegerPi', 'dwPi'], R_HINTEN, -WAND_T, -112.0, 34.0),
    ('pico', ['dwTraegerPico', 'dwPico'], R_HINTEN, -WAND_T, 'pi', -36.0),
    ('ocsHi', ['dwOCSHalterHi', 'dwOCSHi'], R_VORN, 0.0, None, 0.0),
    ('ocsMix', ['dwOCSHalterMix', 'dwOCSMix'], R_VORN, 0.0, None, 0.0),
    ('ocsLo', ['dwOCSHalterLo', 'dwOCSLo'], R_VORN, 0.0, None, 0.0),
]
x_cursor, lagen, boxen = None, {}, {}
for g, namen, R, dz, x_links, y_mitte in GRUPPEN:
    ms = [K.transform(netz.build(dev[n]), R, [0, 0, 0]) for n in namen]
    lo = np.min([m.bounds[0] for m in ms], axis=0)
    hi = np.max([m.bounds[1] for m in ms], axis=0)
    if x_links == 'pi':
        ox = 10.0 * np.round((boxen['pi'][0][0] - lo[0]) / 10.0)      # linke Kante wie der Pi
    else:
        xl = x_links if x_links is not None else x_cursor + 4.0
        ox = 10.0 * np.ceil((xl - lo[0]) / 10.0)                    # Raster: x um ganze 10 verschieben
    oy = 10.0 * np.round((y_mitte - (lo[1] + hi[1]) / 2 + 21.0) / 10.0) - 21.0   # Wand-Z 26+10k -> Boden-Y 5+10k
    oz = K.ZT + dz
    lagen[g] = (ox, oy, oz)
    boxen[g] = (lo + [ox, oy, oz], hi + [ox, oy, oz])
    x_cursor = max(x_cursor or -1e9, ox + hi[0])
    for n, m in zip(namen, ms):
        m.apply_translation([ox, oy, oz])
        p = dev[n]
        add('dev_' + n, 'Dev-Wand: %s' % p.label, m, tuple(p.col[:3]), p.printed, gruppe=g)
for g, (lo, hi) in boxen.items():
    print('  %-6s x %6.1f .. %6.1f  y %6.1f .. %6.1f  z %6.1f .. %6.1f' % (g, lo[0], hi[0], lo[1], hi[1], lo[2], hi[2]))

# Raster-Probe: Halter- und Trägerschrauben müssen auf Rasterlöcher des Zwischenbodens fallen
ZB_LOCH = set(K.zb_loecher())
def raster(x, y):
    return min(np.hypot(x - a, y - b) for a, b in ZB_LOCH)
from ihht.wand import OH, TR_MOUNT, TR_POS
for g, key in (('ocsHi', 'Hi'), ('ocsMix', 'Mix'), ('ocsLo', 'Lo')):
    ox, oy, _ = lagen[g]
    for x, z in OH[key]['schrauben']:
        d = raster(x + ox, z + oy)
        print('  Schraube %-3s (%6.1f, %6.1f) -> Rasterabstand %.2f' % (key, x + ox, z + oy, d))
        assert d < 0.01, 'Halterschraube trifft kein Rasterloch'
for g, key in (('pi', 'Pi'), ('pico', 'Pico')):
    ox, oy, _ = lagen[g]
    cx, cz = TR_POS[key]
    for x, z in TR_MOUNT:
        d = raster(-(cx + x) + ox, cz + z + oy)
        print('  Schraube %-4s (%6.1f, %6.1f) -> Rasterabstand %.2f' % (key, -(cx + x) + ox, cz + z + oy, d))
        assert d < 0.01, 'Trägerschraube trifft kein Rasterloch (%s)' % key

# ---------------- Prüfung ----------------
fehler = []
for n, (label, m, col, pr, g) in teile.items():
    if not m.is_watertight:
        fehler.append('%s: Netz offen' % n)
    if g not in ('wanne',) and not n.startswith('deckel'):
        b = m.bounds
        if b[0][0] < -K.IX - 0.01 and not n.startswith('blende') or b[1][0] > K.IX + 0.01 and not n.startswith('blende'):
            fehler.append('%s: ragt seitlich aus dem Innenraum (%.1f .. %.1f)' % (n, b[0][0], b[1][0]))
        if not n.startswith('blende') and (b[0][1] < -K.IY - 0.01 or b[1][1] > K.IY + 0.01):
            fehler.append('%s: ragt vorn/hinten aus dem Innenraum (%.1f .. %.1f)' % (n, b[0][1], b[1][1]))
        if n.startswith('dev_') and (b[0][0] < -K.ZB_HX or b[1][0] > K.ZB_HX or b[0][1] < -K.ZB_HY or b[1][1] > K.ZB_HY):
            fehler.append('%s: steht über den Zwischenboden hinaus' % n)
        if b[1][2] > K.H - 0.01:
            fehler.append('%s: höher als die Wanne (%.1f)' % (n, b[1][2]))

ERLAUBT = {frozenset(p) for p in [('dev_dwOCSHalterHi', 'dev_dwOCSHi'), ('dev_dwOCSHalterMix', 'dev_dwOCSMix'),
                                  ('dev_dwOCSHalterLo', 'dev_dwOCSLo'), ('dev_dwTraegerPi', 'dev_dwPi'),
                                  ('dev_dwTraegerPico', 'dev_dwPico')]}
namen = list(teile)
kont = 0
for i, a in enumerate(namen):
    for b in namen[i + 1:]:
        ga, gb = teile[a][4], teile[b][4]
        if ga == gb or frozenset((a, b)) in ERLAUBT:
            continue
        ma, mb = teile[a][1], teile[b][1]
        lo = np.maximum(ma.bounds[0], mb.bounds[0]); hi = np.minimum(ma.bounds[1], mb.bounds[1])
        if np.any(hi - lo <= 0.01):
            continue
        kont += 1
        v = trimesh.boolean.intersection([ma, mb], engine='manifold').volume
        if v > 0.5:
            fehler.append('Kollision %s <-> %s: %.1f mm³' % (a, b, v))
print('Kollisionsprüfung: %d Paare mit überlappender Hülle geprüft' % kont)
for f in fehler:
    print('  FEHLER', f)

# ---------------- Druckplatten ----------------
def flach(m):
    m = m.copy(); m.apply_translation(-np.array([(m.bounds[0][0] + m.bounds[1][0]) / 2, (m.bounds[0][1] + m.bounds[1][1]) / 2, m.bounds[0][2]])); return m

def proc(waende, infill, boden, deckel, brim, stuetzen=False):
    d = dict(layer_height='0.2', wall_loops=str(waende), sparse_infill_density='%d%%' % infill, bottom_shell_layers=str(boden),
             top_shell_layers=str(deckel), brim_type='outer_only' if brim else 'no_brim', brim_width=str(brim), enable_support='1' if stuetzen else '0')
    if stuetzen:
        d.update(support_type='tree(auto)', support_on_build_plate_only='0')
    return d

dk = flach(K.transform(teile['deckel'][1], [[1, 0, 0], [0, -1, 0], [0, 0, -1]], [0, 0, 0]))    # Oberseite aufs Bett
zb = flach(teile['zwischenboden'][1])
R_BOCK = [[1, 0, 0], [0, 0, 1], [0, -1, 0]]                                                    # Rückseite aufs Bett
bl, br = flach(K.transform(teile['bockL'][1], R_BOCK, [0, 0, 0])), flach(K.transform(teile['bockR'][1], R_BOCK, [0, 0, 0]))
kon = flach(K.transform(K.konsole_lokal(), [[1, 0, 0], [0, 0, -1], [0, 1, 0]], [0, 0, 0]))       # auf der Seite liegend
blenden = [(n, flach(m)) for n, (lab, m, c, p, g) in teile.items() if n.startswith('blende')]  # stehend, Tüllen waagerecht

def quer(m):                                                                                    # 90° um Z
    return flach(K.transform(m, [[0, -1, 0], [1, 0, 0], [0, 0, 1]], [0, 0, 0]))

DECKEL_OV = dict(wall_loops='4', sparse_infill_density='15%', bottom_shell_layers='6', top_shell_layers='6', enable_support='0', brim_width='3')
KONSOLE_OV = dict(sparse_infill_density='30%', enable_support='0')
PLATTEN = {
    'produktkasten_innen_1_deckel.3mf': ([('Deckel', dk, 128.0, 128.0)], proc(4, 15, 6, 6, 5)),
    'produktkasten_innen_2_zwischenboden.3mf': ([('Zwischenboden', zb, 128.0, 128.0)], proc(4, 15, 8, 8, 5)),
    'produktkasten_innen_3_boecke_konsolen.3mf': ([('QV-Bock links', bl, 70.0, 75.0), ('QV-Bock rechts', br, 186.0, 75.0)]
                                                  + [('Konsole %d' % (i + 1), kon.copy(), 40.0 + 35.0 * i, 205.0) for i in range(6)],
                                                  proc(5, 30, 5, 5, 3)),
    'produktkasten_innen_4_blenden.3mf': ([('Blende ' + n[7:], m, 50.0 + 52.0 * (i % 4), 80.0 + 90.0 * (i // 4)) for i, (n, m) in enumerate(blenden)],
                                          proc(5, 40, 4, 5, 3, stuetzen=True)),
    # 30.11.: Restspule 300 g -> alles, was nicht an NEMA-Maßen / Schlauchführung hängt, auf eine Platte.
    # Platte = Blenden-Einstellungen (5 Wände, 40 %, Baumstützen); Deckel und Konsolen per Objekt überschrieben.
    # Deckel hinten (Brim 3), Blenden quer davor (Tüllen in Y), Konsolen vorn in einer Reihe; vorn links 18 x 28 frei.
    'produktkasten_innen_5_deckel_blenden_konsolen.3mf': (
        [('Deckel', dk, 128.0, 169.5, DECKEL_OV)]
        + [('Blende ' + n[7:], quer(m), 40.0 + 44.0 * i, 53.5) for i, (n, m) in enumerate(blenden)]
        + [('Konsole %d' % (i + 1), quer(kon), 35.0 + 27.0 * i, 12.0, KONSOLE_OV) for i in range(6)],
        proc(5, 40, 4, 5, 3, stuetzen=True)),
}
def _abstand(PRINT):                                                                             # Teile auf dem Bett ≥ 2 mm auseinander
    r = [(n, x - m.extents[0] / 2, x + m.extents[0] / 2, y - m.extents[1] / 2, y + m.extents[1] / 2) for n, m, x, y, *_ in PRINT]
    for i in range(len(r)):
        for j in range(i + 1, len(r)):
            a, b = r[i], r[j]
            assert a[2] + 2 <= b[1] or b[2] + 2 <= a[1] or a[4] + 2 <= b[3] or b[4] + 2 <= a[3], a[0] + ' / ' + b[0] + ' zu eng'
for datei, (PRINT, pr) in PLATTEN.items():
    for name, m, x, y, *_ in PRINT:
        e = m.extents
        x0, x1, y0, y1 = x - e[0] / 2, x + e[0] / 2, y - e[1] / 2, y + e[1] / 2
        print('  %-14s %5.1f x %5.1f x %5.1f  Bett x %5.1f..%5.1f  y %5.1f..%5.1f  %5.1f cm³' % (name, *e, x0, x1, y0, y1, m.volume / 1000))
        assert m.is_watertight and abs(m.bounds[0][2]) < 1e-6, name
        assert x0 >= 0 and y0 >= 0 and x1 <= BED and y1 <= BED, name + ': passt nicht aufs Bett'
    _abstand(PRINT)
    write_3mf(PRINT, os.path.join(DRUCK, datei), pr)

# ---------------- 3D-Ansicht ----------------
modelle = []
for n, (label, m, col, pr, g) in teile.items():
    modelle.append({'name': n, 'label': label, 'col': [round(c, 3) for c in col], 'dummy': not pr or n == 'wanne',
                    'v': np.round(m.vertices, 1).ravel().tolist(), 'f': m.faces.ravel().tolist()})
tpl = open(os.path.join(HERE, 'produktkasten_ansicht.tpl.html')).read()
html = tpl.replace('/*MODELS*/[]', json.dumps(modelle, separators=(',', ':')))
out = os.path.join(HERE, '..', 'ansicht', 'produktkasten.html')
open(out, 'w').write(html)
print('Ansicht', out, '%.1f MB' % (os.path.getsize(out) / 1e6))
sys.exit(1 if fehler else 0)
