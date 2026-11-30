# Produktkasten (kompakte Bauweise): Maße und Netze aller Kastenteile. Doku: ../produktkasten.md
#
# Koordinaten: X quer, Y Tiefe (vorn = -Y, Patientenseite), Z oben; Mitte der Bodenunterseite = 0.
# V1 (29.11.2026): Wanne 246 x 165 x 155 mit M3-Lochraster (Boden 10, Wände 20), Anschlussfenstern, Ecksäulen.
# V1-Innenteile (29.11.2026): passen in die gedruckte V1-Wanne, nichts an der Wanne ändern.
#   Unten 2 Quetschventile (M8-Kern, ihht/qv2.py) auf je einem QV-Bock mit derselben Aufnahme wie die Development-Wand
#   (Ausschnitt für Hohlrad + Pfosten, 4 x M3 x 20 von hinten in die Ambosse). Achse quer zur Front (Y), Motor hinten,
#   Ambosse und Schläuche vorn. Bock auf dem Bodenraster (Fuß vorn, 2 Rippen, M3 x 8 von unten).
#   Darüber ein Zwischenboden mit M3-Lochraster 10 auf 6 Konsolen (Wandraster Z 100). Raster des Zwischenbodens = Raster
#   der Development-Wand -> OCS-Steckhalter Hi / Lo / Mix und Pi-/Pico-Träger von der Wand passen unverändert.
#   Blenden 50 x 50 für die 5 Fenster: innen Tülle nach Schlauchparameter (ihht/schlauch.py: 8/14 'qv14' oder 6/12 'qv'),
#   außen je nach Anschluss O2, CPAP 22 oder 8/14.
#   Deckel 2,4 mit Zentrierkragen in der Fase, 4 x M3 in die Ecksäulen.
import numpy as np
try:
    import trimesh
    from shapely.geometry import box as sbox, Point
    from shapely.ops import unary_union
except ImportError:                      # build.py im System-Python braucht nur die Maße (teile/produktkasten.py)
    trimesh = sbox = Point = unary_union = None

ENG = 'manifold'

# ======================= Wanne (V1, gedruckt 29.11.) =======================
AX, AY, H = 123.0, 82.5, 155.0          # halbe Außenbreite, halbe Außentiefe, Höhe: 246 x 165 x 155
R_AUSSEN = 8.0
T = 2.4                                 # Wand
TB = 2.4                                # Boden
FASE = 6.0                              # 45°-Fase oben innen
IX, IY = AX - T, AY - T                 # Innenmaß halb: 241,2 x 160,2
POST_R, POST_IN = 6.5, 4.0
POST = [(sx * (IX - POST_IN), sy * (IY - POST_IN)) for sx in (-1, 1) for sy in (-1, 1)]
DECKEL_D, DECKEL_T = 2.6, 16.0
M3, M3_SELF = 3.4, 2.6
BODEN_X = [5.0 + 10.0 * k for k in range(-12, 12)]      # ±5 .. ±115
BODEN_Y = [5.0 + 10.0 * k for k in range(-8, 8)]        # ±5 .. ±75
WAND_X = [5.0 + 20.0 * k for k in range(-6, 6)]         # ±5 .. ±105 (vorn, hinten)
WAND_Y = [5.0 + 20.0 * k for k in range(-4, 4)]         # ±5 .. ±65 (Seiten)
WAND_Z = [20.0 + 20.0 * k for k in range(7)]            # 20 .. 140
FENSTER, FENSTER_R, BLENDE_LOCH, SPERR = 30.0, 3.0, 20.0, 27.0
ANSCHLUSS = [  # (Wand, Name, x, z, Art, Außenanschluss der Blende)
    ('hinten', 'Ablass hi', -85.0, 100.0, 'fenster', 'qv14'),
    ('hinten', 'Eingang hi (O2)', -30.0, 60.0, 'fenster', 'o2'),
    ('hinten', 'Eingang lo (CPAP)', 30.0, 60.0, 'fenster', 'cpap_pi'),
    ('hinten', 'Ablass lo', 85.0, 100.0, 'fenster', 'qv14'),
    ('hinten', '12 V', 0.0, 120.0, 'rund12', None),
    ('vorn', 'Ausgang Patient', 85.0, 120.0, 'fenster', 'cpap_pi'),
]

# ======================= Innenteile =======================
QX, QZ, WY = 65.0, 62.0, -20.0          # QV-Achsen bei X ±65 / Z 62; Vorderseite Bock = Rückseite QV-Rahmenplatte bei Y -20
BOCK_HX, BOCK_T = 50.0, 6.0             # Bock 100 breit, 6 dick (wie die Development-Wand, gleiche M3 x 20)
BOCK_Z1 = QZ + 42.0                     # Oberkante 104 (Rahmenplatte bis QZ + 41,7)
FUSS_T, FUSS_L = 5.0, 42.0              # Fuß vorn auf dem Boden
FUSS_LOCH = [(dx, WY - dy) for dx in (-40.0, -20.0, 0.0, 20.0, 40.0) for dy in (5.0, 25.0)]   # auf dem Bodenraster
RIPPE = (45.5, BOCK_HX, 40.0, 55.0)     # |dx| von .. bis, Länge auf dem Fuß, Höhe an der Platte
QV_CUT_R, QV_CUT_PF, QV_CUT_ECKE = 37.5, (40.0, 15.0), 5.5      # wie ihht/wand.py: Hohlrad Ø 73 + 1, Pfosten ±40 / ±15
QV_SCHRAUBEN = [(sx * 26.0, sy * 33.5) for sx in (-1, 1) for sy in (-1, 1)]

ZD, ZB_T = 106.0, 3.0                   # Zwischenboden Unterseite / Dicke (Oberseite 109)
ZT = ZD + ZB_T
ZB_HX, ZB_HY, ZB_R = IX - FASE - 0.6, IY - FASE - 0.6, 2.0      # passt durch die Öffnung oben (0,6 Luft)
ZB_RASTER_X = [5.0 + 10.0 * k for k in range(-11, 11)]           # ±5 .. ±105
ZB_RASTER_Y = [5.0 + 10.0 * k for k in range(-7, 7)]             # ±5 .. ±65
ZB_SCHLAUCH = (0.0, WY - 22.0, 25.0, 12.0, 8.0)                  # Durchlass Mitte vorn (x, y, halbe Länge, halbe Breite, r)
ZB_KERBEN = [(-85.0, 11.0, 58.0), (85.0, 11.0, 58.0)]             # über den Ablass-Tüllen hinten (Schlauch 8/14 bis Z 108): x, halbe Breite, ab y

KON_U, KON_V, KON_ST, KON_H = 14.5, 10.0, 7.0, 21.5   # Konsole: Tiefe ab Innenwand, halbe Breite, Auflage dick, Höhe
KON_WAND_Z, KON_DECK_U = 100.0, 10.5                   # Wandschraube auf Rasterzeile Z 100, Bodenschraube 10,5 ab Wand
KONSOLEN = [('rechts', 45.0), ('rechts', -45.0), ('links', 45.0), ('links', -45.0), ('vorn', 5.0), ('hinten', 5.0)]

BL_A, BL_T, BL_R, BL_STECK, BL_STECK_T = 50.0, 4.0, 4.0, 29.4, 2.2   # Blende 50 x 50 x 4, Zapfen 29,4 x 2,2 ins Fenster
DK_T, DK_KRAGEN, DK_KRAGEN_T, DK_LUFT = 2.4, 4.0, 2.0, 0.4          # Deckel, Zentrierkragen in der Fase

BEIGE = (0.87, 0.81, 0.69)
HELL = (0.78, 0.80, 0.82)
GRUEN = (0.35, 0.62, 0.45)


# ======================= Hilfen =======================
def rrect(hx, hy, r, cx=0.0, cy=0.0):
    return sbox(cx - hx + r, cy - hy + r, cx + hx - r, cy + hy - r).buffer(r, resolution=24)


def extr(poly, z0, z1):
    if poly.geom_type == 'MultiPolygon':
        return trimesh.util.concatenate([extr(p, z0, z1) for p in poly.geoms])   # getrennte Stücke
    m = trimesh.creation.extrude_polygon(poly, z1 - z0)
    m.apply_translation([0, 0, z0])
    return m


def _fix(m):
    if m.volume < 0:
        m.invert()
    return m


def prism_y(poly_xz, y0, y1):
    """Polygon in (x, z), extrudiert entlang Y."""
    m = trimesh.creation.extrude_polygon(poly_xz, y1 - y0)
    v = m.vertices.copy()
    m.vertices = np.column_stack([v[:, 0], y0 + v[:, 2], v[:, 1]])
    return _fix(m)


def prism_x(poly_yz, x0, x1):
    """Polygon in (y, z), extrudiert entlang X."""
    m = trimesh.creation.extrude_polygon(poly_yz, x1 - x0)
    v = m.vertices.copy()
    m.vertices = np.column_stack([x0 + v[:, 2], v[:, 0], v[:, 1]])
    return _fix(m)


def ring(poly, z):
    xy = np.array(poly.exterior.coords)[:-1]
    return np.column_stack([xy, np.full(len(xy), z)])


def cyl(d, p0, p1, sections=32):
    return trimesh.creation.cylinder(radius=d / 2, segment=[p0, p1], sections=sections)


def box(x0, x1, y0, y1, z0, z1):
    m = trimesh.creation.box(extents=[x1 - x0, y1 - y0, z1 - z0])
    m.apply_translation([(x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2])
    return m


def U(ms):
    return trimesh.boolean.union(ms, engine=ENG)


def D(a, ms):
    return trimesh.boolean.difference([a] + list(ms), engine=ENG)


def transform(m, R, t):
    """R 3x3 (Zeilen), t Verschiebung; Spiegelungen drehen die Flächen zurück."""
    m = m.copy()
    M = np.eye(4)
    M[:3, :3] = np.array(R, float)
    M[:3, 3] = t
    m.apply_transform(M)
    return _fix(m)


# ======================= Wanne =======================
def wand_achse(wand, u, z, d, tief=1.0):
    if wand in ('vorn', 'hinten'):
        s = -1 if wand == 'vorn' else 1
        return cyl(d, [u, s * (AY + tief), z], [u, s * (IY - tief), z])
    s = -1 if wand == 'links' else 1
    return cyl(d, [s * (AX + tief), u, z], [s * (IX - tief), u, z])


def fenster(wand, u, z):
    s = -1 if wand == 'vorn' else 1
    p = rrect(FENSTER / 2, FENSTER / 2, FENSTER_R)
    m = trimesh.creation.extrude_polygon(p, 2 * T + 2)
    v = m.vertices.copy()
    y0 = IY - 1 if s > 0 else -(AY + 1)
    m.vertices = np.column_stack([u + v[:, 0], y0 + v[:, 2], z + v[:, 1]])
    return _fix(m)


def wanne():
    innen = rrect(IX, IY, R_AUSSEN - T)
    oben_x = rrect(IX - FASE - 1, IY - FASE - 1, 0.5)
    aussen = extr(rrect(AX, AY, R_AUSSEN), 0, H)
    raum = extr(innen, TB, H - FASE + 0.01)
    fase = trimesh.convex.convex_hull(np.vstack([ring(innen, H - FASE), ring(oben_x, H + 1.0)]))   # 45°
    koerper = D(aussen, [raum, fase])
    saeulen = trimesh.boolean.intersection([U([cyl(2 * POST_R, [x, y, TB - 0.5], [x, y, H]) for x, y in POST]), aussen], engine=ENG)
    koerper = U([koerper, saeulen])
    loch = [cyl(DECKEL_D, [x, y, H - DECKEL_T], [x, y, H + 1]) for x, y in POST]
    nah = lambda x, y, r: any(np.hypot(x - px, y - py) < r for px, py in POST)
    loch += [cyl(M3, [x, y, -1], [x, y, TB + 1]) for x in BODEN_X for y in BODEN_Y if not nah(x, y, POST_R + 2.5)]
    sperr = {w: [] for w in ('vorn', 'hinten')}
    for wand, name, u, z, art, _ in ANSCHLUSS:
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
    return D(koerper, loch)


# ======================= QV-Bock =======================
def bock(s):
    """QV-Bock für das Ventil bei X = s * QX (Lage im Kasten)."""
    c = s * QX
    platte = box(c - BOCK_HX, c + BOCK_HX, WY, WY + BOCK_T, TB, BOCK_Z1)
    fuss = box(c - BOCK_HX, c + BOCK_HX, WY - FUSS_L, WY + 0.01, TB, TB + FUSS_T)
    r0, r1, rl, rh = RIPPE
    tri = [(WY + 0.01, TB + FUSS_T - 0.01), (WY - rl, TB + FUSS_T - 0.01), (WY + 0.01, TB + FUSS_T + rh)]
    from shapely.geometry import Polygon
    rippen = [prism_x(Polygon(tri), c + sx * r0 if sx > 0 else c - r1, c + r1 if sx > 0 else c - r0) for sx in (-1, 1)]
    feld = unary_union([Point(c, QZ).buffer(QV_CUT_R, resolution=48),
                        sbox(c - QV_CUT_PF[0], QZ - QV_CUT_PF[1], c + QV_CUT_PF[0], QZ + QV_CUT_PF[1]).buffer(QV_CUT_ECKE, resolution=16)])
    cut = [prism_y(feld, WY - 1, WY + BOCK_T + 1)]
    cut += [cyl(M3, [c + x, WY - 1, QZ + z], [c + x, WY + BOCK_T + 1, QZ + z]) for x, z in QV_SCHRAUBEN]
    cut += [cyl(M3_SELF, [c + x, y, TB - 1], [c + x, y, TB + FUSS_T + 1]) for x, y in FUSS_LOCH]
    return D(U([platte, fuss] + rippen), cut)


# ======================= Zwischenboden =======================
KON_DECK = []                            # (x, y) der Bodenschrauben, wird unten gefüllt


def _kon_lage(wand, v):
    """R, t für Konsolen-Lokalkoordinaten (u ab Innenwand nach innen, v entlang der Wand, z)."""
    if wand == 'rechts':
        return [[-1, 0, 0], [0, -1, 0], [0, 0, 1]], [IX, v, 0]         # Drehung 180° um Z: u -> -x
    if wand == 'links':
        return [[1, 0, 0], [0, 1, 0], [0, 0, 1]], [-IX, v, 0]
    if wand == 'vorn':
        return [[0, -1, 0], [1, 0, 0], [0, 0, 1]], [v, -IY, 0]          # Drehung 90°: u -> +y
    return [[0, 1, 0], [-1, 0, 0], [0, 0, 1]], [v, IY, 0]               # hinten: u -> -y


def _kon_punkt(wand, v, u):
    R, t = _kon_lage(wand, v)
    p = np.array(R, float) @ np.array([u, 0.0, 0.0]) + np.array(t, float)
    return float(p[0]), float(p[1])


for _w, _v in KONSOLEN:
    KON_DECK.append(_kon_punkt(_w, _v, KON_DECK_U))


def konsole_lokal():
    from shapely.geometry import Polygon
    prof = Polygon([(0, ZD - KON_H), (0, ZD), (KON_U, ZD), (KON_U, ZD - KON_ST)])   # (u, z), Unterseite 45°
    m = trimesh.creation.extrude_polygon(prof, 2 * KON_V)
    v = m.vertices.copy()
    m.vertices = np.column_stack([v[:, 0], v[:, 2] - KON_V, v[:, 1]])   # (u, w, z)
    m = _fix(m)
    cut = [cyl(M3_SELF, [-0.5, 0, KON_WAND_Z], [7.0, 0, KON_WAND_Z]),
           cyl(M3_SELF, [KON_DECK_U, 0, ZD - 9.0], [KON_DECK_U, 0, ZD + 0.5])]
    return D(m, cut)


def konsolen():
    k = konsole_lokal()
    return [transform(k, *_kon_lage(w, v)) for w, v in KONSOLEN]


def _kerben():
    return unary_union([sbox(x - w, y0, x + w, IY + 5) for x, w, y0 in ZB_KERBEN])


def zb_loecher():
    """Rasterlöcher des Zwischenbodens, die es wirklich gibt (ohne Durchlass, Kerben, Säulen, Konsolenschrauben)."""
    x0, y0, hx, hy, r = ZB_SCHLAUCH
    weg = unary_union([rrect(hx, hy, r, x0, y0), _kerben()]).buffer(3.0)
    return [(x, y) for x in ZB_RASTER_X for y in ZB_RASTER_Y
            if not weg.contains(Point(x, y))
            and all(np.hypot(x - px, y - py) > POST_R + 3.5 for px, py in POST)
            and all(np.hypot(x - kx, y - ky) > 4.5 for kx, ky in KON_DECK)]


def zwischenboden():
    from shapely.geometry import Polygon
    umriss = rrect(ZB_HX, ZB_HY, ZB_R).difference(unary_union([Point(x, y).buffer(POST_R + 0.7, resolution=24) for x, y in POST]))
    x0, y0, hx, hy, r = ZB_SCHLAUCH
    durchlass = rrect(hx, hy, r, x0, y0)
    umriss = umriss.difference(durchlass).difference(_kerben())
    m = extr(umriss, ZD, ZT)
    cut = [cyl(M3, [x, y, ZD - 1], [x, y, ZT + 1], 20) for x, y in zb_loecher() + KON_DECK]
    return D(m, cut)


# ======================= Blenden =======================
def blende_lokal(aussen, innen=None):
    """Blende in Lokalkoordinaten: Fenstermitte = Ursprung, Platte außen y -BL_T .. 0, Zapfen y 0 .. BL_STECK_T (ins
    Fenster), Innentülle nach +y, außen Anschluss nach -y. innen: Anschlusstyp; None = Schlauchparameter
    (ihht/schlauch.py, 'qv14' bei 8/14, 'qv' bei 6/12); False = keine Innentülle."""
    from .anschluesse import anschluss
    from .netz import mk
    if innen is None:
        from .schlauch import variante
        innen = variante()['typ']
    platte = prism_y(rrect(BL_A / 2, BL_A / 2, BL_R), -BL_T, 0.0)
    zapfen = prism_y(rrect(BL_STECK / 2, BL_STECK / 2, FENSTER_R - 0.3), -0.01, BL_STECK_T)
    ta = anschluss(aussen)
    koerper = [platte, zapfen] + [mk(o) for o in ta.koerper(0.0, 0.0, -BL_T, -1)]
    ba = ta.bohr if hasattr(ta, 'bohr') else 2 * ta.r_innen
    cut = [cyl(ba, [0, -BL_T - ta.laenge - 1, 0], [0, -BL_T + 1.0, 0], 48)]
    if innen:
        ti = anschluss(innen)
        koerper += [mk(o) for o in ti.koerper(0.0, 0.0, BL_STECK_T, 1)]
        bi = ti.bohr if hasattr(ti, 'bohr') else 2 * ti.r_innen
        gross = ba > bi                      # CPAP: weite Bohrung endet an der Plattenaußenseite, Platte bleibt voll
        cut = [cyl(bi, [0, -BL_T - (0.5 if gross else -0.5), 0], [0, BL_STECK_T + ti.laenge + 1, 0], 48),
               cyl(ba, [0, -BL_T - ta.laenge - 1, 0], [0, -BL_T + (0.0 if gross else 1.0), 0], 48)]
    cut += [cyl(M3, [x, -BL_T - 1, z], [x, 1, z], 24) for x in (-BLENDE_LOCH, BLENDE_LOCH) for z in (-BLENDE_LOCH, BLENDE_LOCH)]
    return D(U(koerper), cut)


def blende_lage(wand, u, z):
    if wand == 'hinten':                     # außen = +Y: Drehung 180° um Z
        return [[-1, 0, 0], [0, -1, 0], [0, 0, 1]], [u, AY, z]
    return [[1, 0, 0], [0, 1, 0], [0, 0, 1]], [u, -AY, z]


def blenden():
    out = []
    for wand, name, u, z, art, aussen in ANSCHLUSS:
        if art == 'fenster':
            out.append((name, aussen, transform(blende_lokal(aussen), *blende_lage(wand, u, z))))
    return out


# ======================= Deckel =======================
def deckel():
    platte = extr(rrect(AX, AY, R_AUSSEN), H, H + DK_T)
    po = rrect(IX - FASE - DK_LUFT, IY - FASE - DK_LUFT, 1.0)
    pi = rrect(IX - FASE - DK_LUFT - DK_KRAGEN_T, IY - FASE - DK_LUFT - DK_KRAGEN_T, 1.0)
    kragen = po.difference(pi).difference(unary_union([Point(x, y).buffer(POST_R + 0.6, resolution=24) for x, y in POST]))
    m = U([platte, extr(kragen, H - DK_KRAGEN, H + 0.01)])
    return D(m, [cyl(M3, [x, y, H - 1], [x, y, H + DK_T + 1]) for x, y in POST])
