"""Produktkasten v1 (29.11.2026): Außenwanne des kompakten IHHT-Kastens, erst nur das äußere Teil.

Vorlage: ihht-pi CAD/produktkasten-skizzen/produkt_kasten_3d.html (zwei Etagen). Innen dieselben Bauteile wie die
Development-Wand: 2 Quetschventile mit M8-Kern (je 90 x 121 x 99 inkl. NEMA-Dummy, ihht/qv2.py), OCS hi / lo / Mix,
T-Stück, Raspberry Pi, SKR Pico, Netzteil. Leitungen innen 8 x 14.
Unten die beiden QV aufrecht nebeneinander (Achse quer, Motor nach hinten), darüber ein Zwischenboden (Innenteil, später)
mit OCS, Pi und Pico. Dafür 155 hoch statt 140 aus der Skizze (QV 99 + Montage + Boden + obere Etage).

Die Wanne legt nichts fest, was erst die Innenteile klären:
- Boden: M3-Lochraster 10 mm (Ø 3,4 durch), Schrauben von unten, Kasten steht auf Gummifüßen (≥ 4 mm).
- Wände: M3-Lochraster 20 mm (Ø 3,4 durch) für Winkel, Zwischenboden, Halter; dient auch als Lüftung.
- Anschlüsse: Fenster 30 x 30 mit 4 x Ø 3,4 im Quadrat 40 für aufgeschraubte Blenden (Blende 50 x 50, später je nach
  Anschluss: Durchführung 8 x 14, CPAP 22, O2-Tülle). 12 V als Rundloch Ø 12 (Einbaubuchse).
- 4 Ecksäulen Ø 13 über die volle Höhe mit Ø 2,6 x 16 von oben für die Deckelschrauben (M3 selbstschneidend).
- Oben innen eine 45°-Fase 6 breit: steift den Rand aus, Auflage für den Deckel, druckt ohne Stützen.
Druck: offen nach oben, 0,2, 6 Wände (Wand 2,4 voll), Boden 13 Schichten voll, Brim 5 (246 + 10 = 256), keine Stützen.

<venv>/bin/python produktkasten_3mf.py -> ../druck/produktkasten_v1.3mf
"""
import os
import numpy as np
import trimesh
from shapely.geometry import box as sbox
from ihht.bambu import write_3mf

HERE = os.path.dirname(os.path.abspath(__file__))

# ---------------- Maße (X quer, Y Tiefe, vorn = -Y, Z oben; Mitte der Bodenunterseite = 0) ----------------
AX, AY, H = 123.0, 82.5, 155.0          # halbe Außenbreite, halbe Außentiefe, Höhe: 246 x 165 x 155
R_AUSSEN = 8.0                          # senkrechte Außenkanten
T = 2.4                                 # Wand
TB = 2.4                                # Boden
FASE = 6.0                              # 45°-Fase oben innen
IX, IY = AX - T, AY - T                 # Innenmaß halb: 241,2 x 160,2
POST_R, POST_IN = 6.5, 4.0              # Ecksäule: Radius, Mitte 4 von beiden Innenwänden
POST = [(sx * (IX - POST_IN), sy * (IY - POST_IN)) for sx in (-1, 1) for sy in (-1, 1)]
DECKEL_D, DECKEL_T = 2.6, 16.0          # Deckelschraube M3 selbstschneidend
M3 = 3.4
BODEN_X = [5.0 + 10.0 * k for k in range(-12, 12)]      # ±5 .. ±115
BODEN_Y = [5.0 + 10.0 * k for k in range(-8, 8)]        # ±5 .. ±75
WAND_X = [5.0 + 20.0 * k for k in range(-6, 6)]         # ±5 .. ±105 (vorn, hinten)
WAND_Y = [5.0 + 20.0 * k for k in range(-4, 4)]         # ±5 .. ±65 (Seiten)
WAND_Z = [20.0 + 20.0 * k for k in range(7)]            # 20 .. 140
FENSTER, FENSTER_R, BLENDE_LOCH, SPERR = 30.0, 3.0, 20.0, 27.0
# Anschlüsse (Skizze): hinten Eingänge, Ablässe, 12 V; vorn Ausgang Patient. hi links (-X) wie an der Development-Wand.
ANSCHLUSS = [  # (Wand, Name, x, z, Art)
    ('hinten', 'Ablass hi', -85.0, 100.0, 'fenster'),
    ('hinten', 'Eingang hi (O2)', -30.0, 60.0, 'fenster'),
    ('hinten', 'Eingang lo (CPAP)', 30.0, 60.0, 'fenster'),
    ('hinten', 'Ablass lo', 85.0, 100.0, 'fenster'),
    ('hinten', '12 V', 0.0, 120.0, 'rund12'),
    ('vorn', 'Ausgang Patient', 85.0, 120.0, 'fenster'),
]


def rrect(hx, hy, r):
    return sbox(-hx + r, -hy + r, hx - r, hy - r).buffer(r, resolution=24)


def extr(poly, z0, z1):
    m = trimesh.creation.extrude_polygon(poly, z1 - z0)
    m.apply_translation([0, 0, z0])
    return m


def ring(poly, z):
    xy = np.array(poly.exterior.coords)[:-1]
    return np.column_stack([xy, np.full(len(xy), z)])


def cyl(d, p0, p1):
    return trimesh.creation.cylinder(radius=d / 2, segment=[p0, p1], sections=32)


def wand_achse(wand, u, z, d, tief=1.0):
    """Zylinder quer durch eine Wand. u = Lage entlang der Wand (x vorn/hinten, y Seiten)."""
    if wand in ('vorn', 'hinten'):
        s = -1 if wand == 'vorn' else 1
        return cyl(d, [u, s * (AY + tief), z], [u, s * (IY - tief), z])
    s = -1 if wand == 'links' else 1
    return cyl(d, [s * (AX + tief), u, z], [s * (IX - tief), u, z])


def fenster(wand, u, z):
    s = -1 if wand == 'vorn' else 1
    p = rrect(FENSTER / 2, FENSTER / 2, FENSTER_R)                          # in (u, z)
    m = trimesh.creation.extrude_polygon(p, 2 * T + 2)                      # Höhe entlang w
    v = m.vertices.copy()
    y0 = IY - 1 if s > 0 else -(AY + 1)
    m.vertices = np.column_stack([u + v[:, 0], y0 + v[:, 2], z + v[:, 1]])
    if m.volume < 0:
        m.invert()
    return m


# ---------------- Körper ----------------
innen = rrect(IX, IY, R_AUSSEN - T)
oben_x = rrect(IX - FASE - 1, IY - FASE - 1, 0.5)
aussen = extr(rrect(AX, AY, R_AUSSEN), 0, H)
raum = extr(innen, TB, H - FASE + 0.01)
fase = trimesh.convex.convex_hull(np.vstack([ring(innen, H - FASE), ring(oben_x, H + 1.0)]))   # 45°: 1 tiefer = 1 enger
koerper = trimesh.boolean.difference([aussen, raum, fase], engine='manifold')
saeulen = trimesh.boolean.intersection([trimesh.boolean.union([cyl(2 * POST_R, [x, y, TB - 0.5], [x, y, H]) for x, y in POST], engine='manifold'),
                                        aussen], engine='manifold')
koerper = trimesh.boolean.union([koerper, saeulen], engine='manifold')

# ---------------- Löcher ----------------
loch = []
loch += [cyl(DECKEL_D, [x, y, H - DECKEL_T], [x, y, H + 1]) for x, y in POST]
nah_saeule = lambda x, y, r: any(np.hypot(x - px, y - py) < r for px, py in POST)
loch += [cyl(M3, [x, y, -1], [x, y, TB + 1]) for x in BODEN_X for y in BODEN_Y if not nah_saeule(x, y, POST_R + 2.5)]

sperr = {w: [] for w in ('vorn', 'hinten')}
for wand, name, u, z, art in ANSCHLUSS:
    if art == 'fenster':
        loch.append(fenster(wand, u, z))
        loch += [wand_achse(wand, u + du, z + dz, M3) for du in (-BLENDE_LOCH, BLENDE_LOCH) for dz in (-BLENDE_LOCH, BLENDE_LOCH)]
        sperr[wand].append((u, z, SPERR))
    else:
        loch.append(wand_achse(wand, u, z, 12.0))
        sperr[wand].append((u, z, 12.0))
for wand in ('vorn', 'hinten'):
    for x in WAND_X:
        for z in WAND_Z:
            if not any(abs(x - u) <= s and abs(z - w) <= s for u, w, s in sperr[wand]):
                loch.append(wand_achse(wand, x, z, M3))
for wand in ('links', 'rechts'):
    loch += [wand_achse(wand, y, z, M3) for y in WAND_Y for z in WAND_Z]

kasten = trimesh.boolean.difference([koerper] + loch, engine='manifold')

# ---------------- Prüfung ----------------
assert kasten.is_watertight, 'Netz offen'
assert len(kasten.split(only_watertight=False)) == 1, 'mehr als ein Körper'
ext = kasten.extents
assert ext[0] <= 246.01 and ext[1] <= 165.01 and ext[2] <= H + 0.01, ext
print('Kasten %.1f x %.1f x %.1f, Volumen %.0f cm³ (~%.0f g PLA), %d Löcher'
      % (*ext, kasten.volume / 1000, kasten.volume / 1000 * 1.24, len(loch)))

out = os.path.join(HERE, '..', 'druck', 'produktkasten_v1.3mf')
write_3mf([('Produktkasten v1', kasten, 128.0, 128.0)], out,
          proc=dict(layer_height='0.2', wall_loops='6', sparse_infill_density='15%', bottom_shell_layers='13',
                    top_shell_layers='5', brim_type='outer_only', brim_width='5', enable_support='0'))
