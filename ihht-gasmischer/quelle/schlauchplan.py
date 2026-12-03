"""Schlauchplan Produktkasten V2 mit Bürkle-PP-Verbindern (01.12.2026), Fassung 2: automatischer Router.

Methode (bewusst einfach, keine Netze/Booleschen Operationen):
1. Maßtabelle: alle Hindernisse als achsparallele Quader (einmal aus V2 abgeschrieben, nichts importiert).
2. Knoten (Bürkle Y/Winkel/Reduzierer) mit festen Anschlüssen; Topologie als Tabelle VERBINDUNGEN.
3. Router je Verbindung: 3D-Raster (4 mm), A* mit 18 Richtungen (Achsen + 45° in den Achsebenen), Kosten = Länge +
   Strafe je Richtungswechsel, Mindestlauf zwischen Knicken (für R = 2 x Außen-Ø). Quader um r + 1 aufgeblasen,
   bereits verlegte Schläuche und Bürkle-Körper sind Hindernisse.
4. Pfad -> Eckpunkte -> echte Kreisbögen R = 2 x Außen-Ø. Prüfung analytisch auf der ausgerundeten Kurve.
5. Ausgabe: ../ansicht/schlauchplan_3d.html (three.js, Schläuche als TubeGeometry).

Regel (Alex 01.12.): beide QVs gleich, keine Kreuzung. Hier: oberer Strang = Zufuhr zu den OCS, unterer = Ablass
(unten passen beide Ablässe schräg über die Riegel nach hinten, oben ist Platz für die Bögen nach vorn).

python3 schlauchplan.py      (ein Lauf < 30 s)
"""
import heapq, json, math, os, time
from collections import Counter
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
HTML3D = os.path.join(HERE, '..', 'ansicht', 'schlauchplan_3d.html')
LUFT = 1.0
G = 3.0                      # Rasterweite Router (3: Zellen liegen auf X -7,6 / 7,4 = Riegel-/Getriebe-Lücke)

# ============================ MASSTABELLE (x0, x1, y0, y1, z0, z1) ============================
WANNE = (-148.6, 148.6, -151.2, 56.0, 2.4, 128.6)        # innen; -Y vorn, Z oben
Q = {
    'QV_L_Motor':    (-81.2, -38.8, -14.0, 50.0, 4.9, 57.2),
    'QV_L_Getriebe': (-105.0, -15.0, -31.0, 10.0, 13.5, 103.6),
    'QV_L_Nehmer':   (-95.5, -24.5, -72.6, -31.0, 20.4, 103.6),
    'QV_R_Motor':    (38.8, 81.2, -14.0, 50.0, 4.9, 57.2),
    'QV_R_Getriebe': (15.0, 105.0, -31.0, 10.0, 13.5, 103.6),
    'QV_R_Nehmer':   (24.5, 95.5, -72.6, -31.0, 20.4, 103.6),
    'Riegel_OL':     (-110.0, -10.0, -20.0, -14.0, 84.0, 106.0),
    'Riegel_OR':     (10.0, 110.0, -20.0, -14.0, 84.0, 106.0),
    'Riegel_UL':     (-110.0, -10.0, -20.0, -14.0, 2.4, 40.0),
    'Riegel_UR':     (10.0, 110.0, -20.0, -14.0, 2.4, 40.0),
    'RiegelFuss_L':  (-110.0, -10.0, -62.0, -14.0, 2.4, 10.0),
    'RiegelFuss_R':  (10.0, 110.0, -62.0, -14.0, 2.4, 10.0),
    'Pi':            (55.0, 140.0, -45.0, 11.0, 106.0, 126.0),     # V2: hochkant rechts X 123,6..143,6 -> flach oben über QV lo
    'Pico':          (-143.6, -131.6, -46.0, 44.0, 10.0, 74.0),
    'Wandler5V':     (125.6, 146.6, -140.0, -101.0, 5.0, 113.0),
    'Wago':          (40.0, 72.0, -150.2, -129.4, 2.4, 19.1),
    'DC_Buchse':     (-110.5, -92.5, 26.0, 56.0, 5.0, 23.0),
    'Display':       (-132.9, 35.6, -134.1, -12.1, 113.4, 128.0),
    'DisplayStecker': (33.0, 48.0, -76.1, -25.6, 111.2, 123.2),
    'Scharnier1':    (-112.4, -82.4, -146.6, -126.6, 108.0, 128.0),
    'Scharnier2':    (-12.4, 17.6, -146.6, -126.6, 108.0, 128.0),
    'OCS_hi':        (-126.0, -5.5, -115.0, -79.5, 8.0, 32.4),
    'OCS_lo 180° gedreht (Pfeil -X)': (43.0, 122.1, -112.9, -80.2, 8.0, 32.8),     # V2: X 3..82,1 (40 nach rechts, 0,7 nach vorn); Sensor 180° gedreht eingebaut, Einlass rechts
    'OCS_mix 180° gedreht (Pfeil -X)': (-105.0, 15.5, -151.2, -115.7, 8.0, 34.5),   # Sensor 180° gedreht eingebaut: Einlass rechts, Auslass links
    'Traeger':       (-128.0, 124.0, -80.2, -67.5, 2.4, 50.0),      # V2: bis Z 56 (Sammler-Arme entfallen)
    'Blende_EinHi':  (-146.0, -96.0, 53.0, 56.0, 23.0, 73.0),
    'Blende_EinLo':  (98.0, 148.0, 53.0, 56.0, 30.0, 80.0),
    'Blende_Abl':    (-25.0, 25.0, 53.0, 56.0, 50.0, 100.0),
    'Blende_Pat':    (-143.0, -93.0, -151.2, -148.2, 5.0, 55.0),
    'Saum_hinten':   (-148.6, 148.6, 48.0, 56.0, 119.6, 128.6),
    'Saum_vorn':     (-148.6, 148.6, -151.2, -143.2, 119.6, 128.6),
    'Saum_links':    (-148.6, -140.6, -151.2, 56.0, 119.6, 128.6),
    'Saum_rechts':   (140.6, 148.6, -151.2, 56.0, 119.6, 128.6),
}
AUSSEN = {'Atemfilter': (-148.0, -88.0, -244.2, -154.2, 0.0, 60.0)}
# Bewusste Ausnahme vom Bogenradius 2 x Außen-Ø (Alex entscheidet): lo-Y-Arm unten liegt nur 38 mm vor der QV-Achse,
# R 28 geht geometrisch nicht (mit Winkel am Arm/am QV und gedrehtem Y durchgerechnet). Kleinster machbarer Radius: R 20.
R_AUSNAHME = {'QV lo unten (Ablass)': 20.0}
VERSCHIEBUNG = [
    ('Tülle Eingang hi', 'X -109 / Z 48', 'X -121 / Z 62', 'gerade in den Y-Stamm'),
    ('Eingang lo', 'Winkeltülle hinten links X -89', 'eigene Blende hinten rechts X 118,5 / Z 62', 'keine Querleitung'),
    ('Pi', 'hochkant an der rechten Wand (X 123,6..143,6, Z 10..80)', 'flach oben über QV lo (X 55..140, Y -45..11, Z 106..126)', 'rechte Gasse frei für lo-Bogen R 28'),
    ('Y-Stück hi + Tülle Eingang hi', 'Z 62', 'Z 52,2 (Y bleibt 17,5)', 'oberer Arm trifft QV-Eintritt mit einem Bogen; nach hinten geht nicht (Stamm + Steckmaße bis zur Rückwand)'),
    ('Träger Oberkante', 'Z 56', 'Z 50', 'Sammler entfällt'),
    ('Ablass-Tülle lo', 'X 7,5', 'X 7,0', 'Abstand Getriebe'),
    ('Patient-Winkeltülle', 'X -118 / Y -142', 'X -136 / Y -141', 'U-Bogen vom OCS-mix-Auslass braucht 2 x R 24 Abstand'),
    ('OCS lo', 'X 3..82,1', 'X 43..122,1 (Y 0,7 nach vorn), Träger rechts bis X 124', 'Zufuhr lo über 2 Winkel + Reduzierer waagerecht von oben in die rechte OCS-lo-Tülle'),
    ('OCS lo Einbaulage', 'Pfeil +X', 'Sensor 180° gedreht, Pfeil -X, Anschlüsse an derselben Stelle', 'Einlass rechts (X 103), Auslass links (X 64,5)'),
    ('OCS mix Einbaulage + Mix-T', 'Pfeil +X, T über X -85,8 (45° gedreht)', 'Sensor 180° gedreht, Pfeil -X; T über X -3,8, Durchgang entlang X', 'Patient kurz links, hi/lo-Leitungen kreuzen die Patientenleitung nicht mehr'),
    ('Y-Stück lo + Eingang lo', 'X 118,5 / Z 62', 'X 124,5 / Z 54,9', 'oberer Arm trifft QV-Eintritt mit einem Bogen R 28 (Pi ist weg)'),
]

SCHL = {6: dict(r=6.0, R=24.0, name='6x12', col='#2f6fd0'), 8: dict(r=7.0, R=28.0, name='8x14', col='#e07b1a')}
STECK = {6: 14.0, 8: 16.0}
BU = {'8706-0007': dict(L=54.0, b=38.0, h=7.7, d=6), '8706-0008': dict(L=63.0, b=44.0, h=8.8, d=8),
      '8707-0006': dict(L=28.0, b=28.0, h=6.8, d=6), '8707-0008': dict(L=34.0, b=34.0, h=8.8, d=8),
      '189904080810': dict(L=40.0, b=16.0, h=10.0, d=8),
      '8705-0006': dict(L=40.0, b=20.0, h=6.8, d=6)}          # T-Verbinder PP ID 5-7: L = Durchgang, b = Mitte -> Abgangspitze, GESCHÄTZT           # Reduzierer esska, Maße GESCHÄTZT
TY, ZO, ZU = -42.0, 86.5, 37.5


def u(v):
    v = np.asarray(v, float)
    return v / np.linalg.norm(v)


# ============================ Knoten und Anschlüsse ============================
PO, KAPSELN, BUERKLE = {}, [], []


def port(name, w, d, steck, gr):
    PO[name] = dict(name=name, w=np.asarray(w, float), d=u(d), steck=float(steck), gr=gr)


def y_stueck(name, nr, nabe, s, e):
    t = BU[nr]
    a = math.radians(30)
    arm = (t['b'] - t['h']) / 2 / math.sin(a)
    stamm = t['L'] - arm * math.cos(a) - t['h'] / 2 * math.sin(a)
    s, e, N = u(s), u(e), np.asarray(nabe, float)
    st = STECK[t['d']]
    for k, d, L in (('stamm', s, stamm), ('arm1', -s * math.cos(a) + e * math.sin(a), arm), ('arm2', -s * math.cos(a) - e * math.sin(a), arm)):
        KAPSELN.append((name, N, N + d * L, t['h'] / 2))
        port(name + '.' + k, N + d * (L - st), d, st, t['d'])
    BUERKLE.append((nr, name))


def winkel(name, nr, nabe, da, db):
    t = BU[nr]
    arm, N, st = t['L'] - t['h'] / 2, np.asarray(nabe, float), STECK[t['d']]
    for k, d in (('a', u(da)), ('b', u(db))):
        KAPSELN.append((name, N, N + d * arm, t['h'] / 2))
        port(name + '.' + k, N + d * (arm - st), d, st, t['d'])
    n = np.cross(u(da), u(db))
    KAPSELN.append((name, N - n * t['h'] / 2, N + n * t['h'] / 2, 1.35 * t['h'] / 2))
    BUERKLE.append((nr, name))


def t_stueck(name, nr, nabe, durch, abgang):
    t = BU[nr]
    N, d1, d2, st = np.asarray(nabe, float), u(durch), u(abgang), STECK[t['d']]
    for k, d, L in (('durch1', d1, t['L'] / 2), ('durch2', -d1, t['L'] / 2), ('abgang', d2, t['b'])):
        KAPSELN.append((name, N, N + d * L, t['h'] / 2))
        port(name + '.' + k, N + d * (L - st), d, st, t['d'])
    KAPSELN.append((name, N, N, 1.35 * t['h'] / 2))
    BUERKLE.append((nr, name))


def reduzierer(name, mitte, achse_gross):
    M, a = np.asarray(mitte, float), u(achse_gross)
    KAPSELN.append((name, M - a * 20, M + a * 20, 5.0))
    KAPSELN.append((name, M - a * 2.5, M + a * 2.5, 8.0))
    port(name + '.gross', M + a * 3.5, a, 16.5, 8)
    port(name + '.klein', M - a * 3.5, -a, 16.5, 6)
    BUERKLE.append(('189904080810', name))


# Wand- und OCS-Tüllen (Wurzel, Richtung nach außen = in den Schlauch, Steckmaß)
port('ein_hi', (-121.0, 56.8, 52.15), (0, -1, 0), 12.0, 6)
port('ein_lo', (124.5, 56.8, 54.9), (0, -1, 0), 14.0, 8)
port('abl_hi', (-7.5, 56.8, 75.0), (0, -1, 0), 12.0, 6)
port('abl_lo', (7.0, 56.8, 75.0), (0, -1, 0), 14.0, 8)
port('patient', (-136.0, -141.0, 42.0), (0, 0, 1), 12.0, 6)
port('ocs_hi_ein', (-24.8, -101.5, 32.4), (0, 0, 1), 7.5, 6)
port('ocs_hi_aus', (-106.8, -101.5, 32.4), (0, 0, 1), 7.5, 6)
port('ocs_lo_aus', (64.5, -102.2, 32.8), (0, 0, 1), 5.4, 6)    # Sensor 180° gedreht: Auslass links
port('ocs_lo_ein', (103.0, -102.2, 32.8), (0, 0, 1), 5.4, 6)   # Einlass rechts, Flusspfeil -X
port('ocs_mix_aus', (-85.8, -129.2, 34.5), (0, 0, 1), 7.5, 6)   # Sensor 180° gedreht: Auslass links (kurz zum Patienten)
port('ocs_mix_ein', (-3.8, -129.2, 34.5), (0, 0, 1), 7.5, 6)    # Einlass rechts, T darüber
# QV-Durchgang: Schlauch läuft gerade auf Y -42 durch den Nehmer (X ±24,5 .. ±95,5); außen 6 gerade Vorlauf
for s, n, gr in ((-1, 'hi', 6), (1, 'lo', 8)):
    for z, h in ((ZO, 'o'), (ZU, 'u')):
        port('qv_%s_%s_aussen' % (n, h), (s * 95.5, TY, z), (s, 0, 0), 0.0, gr)

# Eingangs-Y (Lage von Alex bestätigt)
y_stueck('Y_hi', '8706-0007', (-121.0, 17.5, 52.15), (0, 1, 0), (0, 0, 1))
y_stueck('Y_lo', '8706-0008', (124.5, 12.5, 54.9), (0, 1, 0), (0, 0, 1))
# Winkel an den QV-Innenenden. Oben = Zufuhr (Schenkel nach vorn), unten = Ablass (Schenkel 45° nach hinten oben)
H45 = (0, 0.7071, 0.7071)
winkel('W_hi_oben', '8707-0006', (-7.6, TY, ZO), (-1, 0, 0), (0, -1, 0))
winkel('W_lo_oben', '8707-0008', (7.4, TY, ZO), (1, 0, 0), (0, -1, 0))
winkel('W_hi_unten', '8707-0006', (-7.6, TY, ZU), (-1, 0, 0), H45)
winkel('W_lo_unten', '8707-0008', (7.0, TY, ZU), (1, 0, 0), H45)
# Reduzierer 8->6 senkrecht über OCS lo Einlass (kurzes 6x12-Stück dazwischen)
winkel('W_lo_vorn', '8707-0008', (7.4, -102.2, ZO), (0, 1, 0), (1, 0, 0))   # zweiter 8-mm-Winkel: nach rechts
reduzierer('Red_lo', (58.0, -102.2, ZO), (-1, 0, 0))   # waagerecht, kleine Seite nach rechts zum OCS lo
# Mix-T: hi von links, lo von rechts, Abgang senkrecht in OCS mix
t_stueck('T_mix', '8705-0006', (-3.8, -129.2, 63.0), (1, 0, 0), (0, 0, -1))   # T über OCS-mix-Einlass (rechts, Sensor 180° gedreht), Durchgang entlang X, Abgang nach unten

# ============================ TOPOLOGIE: (Name, Port A, Port B, Schlauch, Art) ============================
# Art: 'gerade' = festes gerades Stück, 'qv' = gerade durch den Nehmer, 'route' = automatischer Router
VERBINDUNGEN = [
    ('Eingang hi', 'ein_hi', 'Y_hi.stamm', 6, 'gerade'),
    ('Eingang lo', 'ein_lo', 'Y_lo.stamm', 8, 'gerade'),
    ('QV hi oben Durchgang', 'qv_hi_o_aussen', 'W_hi_oben.a', 6, 'qv'),
    ('QV hi unten Durchgang', 'qv_hi_u_aussen', 'W_hi_unten.a', 6, 'qv'),
    ('QV lo oben Durchgang', 'qv_lo_o_aussen', 'W_lo_oben.a', 8, 'qv'),
    ('QV lo unten Durchgang', 'qv_lo_u_aussen', 'W_lo_unten.a', 8, 'qv'),
    ('Zufuhr lo 8x14 a', 'W_lo_oben.b', 'W_lo_vorn.a', 8, 'gerade'),
    ('Zufuhr lo 8x14 b', 'W_lo_vorn.b', 'Red_lo.gross', 8, 'gerade'),
    ('Mix T -> OCS mix', 'T_mix.abgang', 'ocs_mix_ein', 6, 'gerade'),
    ('QV hi oben (Zufuhr)', 'Y_hi.arm1', 'qv_hi_o_aussen', 6, 'route'),
    ('QV hi unten (Ablass)', 'Y_hi.arm2', 'qv_hi_u_aussen', 6, 'route'),
    ('QV lo oben (Zufuhr)', 'Y_lo.arm1', 'qv_lo_o_aussen', 8, 'route'),
    ('QV lo unten (Ablass)', 'Y_lo.arm2', 'qv_lo_u_aussen', 8, 'route'),
    ('Ablass hi', 'W_hi_unten.b', 'abl_hi', 6, 'route'),
    ('Ablass lo', 'W_lo_unten.b', 'abl_lo', 8, 'route'),
    ('Zufuhr lo 6x12', 'Red_lo.klein', 'ocs_lo_ein', 6, 'route'),
    ('OCS lo -> Mix', 'ocs_lo_aus', 'T_mix.durch1', 6, 'route'),
    ('Patient', 'ocs_mix_aus', 'patient', 6, 'route'),
    ('OCS hi -> Mix', 'ocs_hi_aus', 'T_mix.durch2', 6, 'route'),
    ('Zufuhr hi', 'W_hi_oben.b', 'ocs_hi_ein', 6, 'route'),
]

# ============================ Raster ============================
LO = np.array(WANNE[0::2])
SHAPE = tuple(int(n) for n in np.floor((np.array(WANNE[1::2]) - LO) / G) + 1)
AX = [LO[i] + G * np.arange(SHAPE[i]) for i in range(3)]


def zelle(p):
    return tuple(int(np.clip(round((p[i] - LO[i]) / G), 0, SHAPE[i] - 1)) for i in range(3))


def mitte(c):
    return LO + G * np.asarray(c, float)


def statisch(r):
    """Belegt: Wanne (Rand r+1) und Quader aufgeblasen um r+1."""
    a = r + LUFT - 0.5                                 # 0,5 Rastertoleranz, die Prüfung danach ist exakt
    X, Y, Z = np.meshgrid(*AX, indexing='ij')
    m = (X < WANNE[0] + a) | (X > WANNE[1] - a) | (Y < WANNE[2] + a) | (Y > WANNE[3] - a) | (Z < WANNE[4] + a) | (Z > WANNE[5] - a)
    for b in Q.values():
        sl = []
        for i in range(3):
            i0 = int(np.ceil((b[2 * i] - a - LO[i]) / G))
            i1 = int(np.floor((b[2 * i + 1] + a - LO[i]) / G))
            sl.append(slice(max(i0, 0), max(min(i1 + 1, SHAPE[i]), 0)))
        m[tuple(sl)] = True
    return m


def kugeln(m, pts, rad):
    for p in pts:
        c0 = [max(int(np.floor((p[i] - rad - LO[i]) / G)), 0) for i in range(3)]
        c1 = [min(int(np.ceil((p[i] + rad - LO[i]) / G)) + 1, SHAPE[i]) for i in range(3)]
        if any(c0[i] >= c1[i] for i in range(3)):
            continue
        sub = np.meshgrid(*[AX[i][c0[i]:c1[i]] for i in range(3)], indexing='ij')
        d2 = sum((sub[i] - p[i]) ** 2 for i in range(3))
        m[c0[0]:c1[0], c0[1]:c1[1], c0[2]:c1[2]] |= d2 < rad * rad


def abtasten(p0, p1, step=2.0):
    n = max(2, int(np.linalg.norm(p1 - p0) / step) + 1)
    return p0 + (p1 - p0) * np.linspace(0, 1, n)[:, None]


DIRS = [np.array(v) for v in
        [(1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)] +
        [(a, b, 0) for a in (1, -1) for b in (1, -1)] + [(a, 0, b) for a in (1, -1) for b in (1, -1)] +
        [(0, a, b) for a in (1, -1) for b in (1, -1)]]
DLEN = [G * float(np.linalg.norm(v)) for v in DIRS]
DU = [u(v) for v in DIRS]
WINK = [[round(math.degrees(math.acos(np.clip(DU[i] @ DU[j], -1, 1)))) for j in range(18)] for i in range(18)]


def naechste_richtung(d):
    return int(np.argmax([DU[i] @ d for i in range(18)]))


def astar(frei, s_cell, s_dir, e_cell, e_dir, R, max_pops=500000):
    """A* über (Zelle, Richtung, Lauf). Knick bis 90°, Lauf seit letztem Knick >= 2 R tan(Winkel/2)."""
    def tw(w):
        return R * math.tan(math.radians(w) / 2)
    STRAFE = lambda w: 0.0 if w == 0 else 15.0 + w * 0.5
    cap = int(2 * tw(90)) + 1
    e_pt = np.array(e_cell, float)
    h = lambda c: G * math.sqrt((c[0] - e_pt[0]) ** 2 + (c[1] - e_pt[1]) ** 2 + (c[2] - e_pt[2]) ** 2)
    best, prev, pq = {}, {}, []
    for dd in range(18):
        w0 = WINK[s_dir][dd]
        if w0 <= 45:
            st0 = (s_cell, dd, 0, w0)
            best[st0] = STRAFE(w0)
            pq.append((h(s_cell) + STRAFE(w0), STRAFE(w0), st0))
    heapq.heapify(pq)
    pops = 0
    S0, S1, S2 = SHAPE
    while pq:
        f, g, st = heapq.heappop(pq)
        if best.get(st, 1e18) < g - 1e-9:
            continue
        pops += 1
        if pops > max_pops:
            return None, pops
        c, d, run, pw = st
        if c == e_cell:
            w = WINK[d][e_dir]
            if w <= 45 and run >= 0.5 * (tw(pw) + tw(w)) - 0.01:
                path = [st]
                while path[-1] in prev:
                    path.append(prev[path[-1]])
                return [(p[0], p[1]) for p in path[::-1]], pops
        Wd = WINK[d]
        for nd in range(18):
            w = Wd[nd]
            if w > 90 or (w and run < 0.5 * (tw(pw) + tw(w)) - 0.01):
                continue
            v = DIRS[nd]
            nc = (c[0] + int(v[0]), c[1] + int(v[1]), c[2] + int(v[2]))
            if not (0 <= nc[0] < S0 and 0 <= nc[1] < S1 and 0 <= nc[2] < S2) or not frei[nc]:
                continue
            nrun = min((0 if w else run) + DLEN[nd], cap)
            ng = g + DLEN[nd] + STRAFE(w)
            ns = (nc, nd, int(nrun), w if w else pw)
            if ng < best.get(ns, 1e18) - 1e-9:
                best[ns] = ng
                prev[ns] = st
                heapq.heappush(pq, (ng + h(nc), ng, ns))
    return None, pops


def vereinfachen(pts):
    out = [pts[0]]
    for i in range(1, len(pts) - 1):
        if np.linalg.norm(pts[i] - out[-1]) < 1e-9:
            continue
        a, b = u(pts[i] - out[-1]), u(pts[i + 1] - pts[i]) if np.linalg.norm(pts[i + 1] - pts[i]) > 1e-9 else None
        if b is None or a @ b > 0.9999:
            continue
        out.append(pts[i])
    out.append(pts[-1])
    return np.array(out)


def ausrunden(pts, R):
    """Ecken mit Kreisbogen R. Zu kurze Segmente: Radius verkleinert, Segment gemeldet."""
    pts = vereinfachen(np.asarray(pts, float))
    n = len(pts)
    t, th = np.zeros(n), np.zeros(n)
    for i in range(1, n - 1):
        a, b = u(pts[i] - pts[i - 1]), u(pts[i + 1] - pts[i])
        th[i] = math.acos(np.clip(a @ b, -1, 1))
        t[i] = R * math.tan(th[i] / 2)
    L = np.linalg.norm(np.diff(pts, axis=0), axis=1)
    kurz = [i for i in range(n - 1) if t[i] + t[i + 1] > L[i] + 0.05]
    kurve = [pts[0]]
    for i in range(1, n - 1):
        if th[i] < 1e-4:
            continue
        a, b = u(pts[i] - pts[i - 1]), u(pts[i + 1] - pts[i])
        f1 = L[i - 1] / (t[i - 1] + t[i]) if t[i - 1] + t[i] > L[i - 1] else 1.0
        f2 = L[i] / (t[i] + t[i + 1]) if t[i] + t[i + 1] > L[i] else 1.0
        ti = t[i] * min(f1, f2)
        r = ti / math.tan(th[i] / 2)
        T1, T2 = pts[i] - a * ti, pts[i] + b * ti
        C = pts[i] + u(b - a) * (r / math.cos(th[i] / 2))
        v1, v2 = T1 - C, T2 - C
        om = math.acos(np.clip(u(v1) @ u(v2), -1, 1))
        for s in np.linspace(0, 1, max(3, int(math.degrees(th[i]) / 6))):
            kurve.append(T1 if om < 1e-6 else C + (math.sin((1 - s) * om) * v1 + math.sin(s * om) * v2) / math.sin(om))
    kurve.append(pts[-1])
    return np.array(kurve), pts, kurz


def sicht(p, q, frei):
    for x in abtasten(p, q, 1.0):
        if not frei[zelle(x)]:
            return False
    return True


def glaetten(mp, frei):
    """Sichtlinien-Glättung: von jedem Eckpunkt zum entferntesten frei sichtbaren Punkt springen."""
    mp = [np.asarray(p, float) for p in mp]
    out, i = [mp[0]], 0
    while i < len(mp) - 1:
        j = len(mp) - 1
        while j > i + 1 and not sicht(mp[i], mp[j], frei):
            j -= 1
        out.append(mp[j])
        i = j
    return out


def anker(mp, P, ende=False):
    """Rasterpunkte des geraden Laufs an einer Tülle auf deren Achse legen; nur den entferntesten behalten."""
    mp = list(mp[::-1]) if ende else list(mp)
    k = 1
    while k < len(mp) - 1:
        v = mp[k] - P['w']
        t = v @ P['d']
        if t <= 0 or np.linalg.norm(v - t * P['d']) > 0.75 * G:
            break
        k += 1
    if k > 1:
        far = P['w'] + P['d'] * ((mp[k - 1] - P['w']) @ P['d'])
        mp = [mp[0], far] + mp[k:]
    return mp[::-1] if ende else mp


def direktweg(A, B, frei, R):
    """Schneiden sich die Tüllenachsen von A und B: ein einziger Bogen. Gültig, wenn Sichtlinie frei und Bogen passt."""
    p, d, q, e = A['w'], A['d'], B['w'], B['d']
    n = np.cross(d, e)
    if np.linalg.norm(n) < 1e-6:
        return None
    w = q - p
    s = np.dot(np.cross(w, e), n) / np.dot(n, n)
    t = np.dot(np.cross(w, d), n) / np.dot(n, n)
    c1, c2 = p + d * s, q + e * t
    if s <= 0 or t <= 0 or np.linalg.norm(c1 - c2) > 1.5:
        return None
    pts = np.array([p, (c1 + c2) / 2, q])
    if ausrunden(pts, R)[2] and not (s >= A['steck'] + R * math.tan(math.acos(np.clip(-d @ e, -1, 1)) / 2) - 0.6):
        return None
    if not (sicht(p + d * A['steck'], pts[1], frei) and sicht(pts[1], q + e * B['steck'], frei)):
        return None
    return pts


def zweiknick(A, B, frei, R, schritt=2.0, bis=180.0):
    """Zwei Bögen: je ein Punkt auf der Tüllenachse von A und B, dazwischen gerade. Kürzeste gültige Lösung."""
    best = None
    for sa in np.arange(A['steck'], bis, schritt):
        P = A['w'] + A['d'] * sa
        for sb in np.arange(B['steck'], bis, schritt):
            Qp = B['w'] + B['d'] * sb
            L = sa + sb + np.linalg.norm(Qp - P)
            if best is not None and L >= best[0]:
                continue
            pts = np.array([A['w'], P, Qp, B['w']])
            if np.linalg.norm(Qp - P) < 1.0 or ausrunden(pts, R)[2]:
                continue
            if not (sicht(A['w'] + A['d'] * A['steck'], P, frei) and sicht(P, Qp, frei) and sicht(Qp, B['w'] + B['d'] * B['steck'], frei)):
                continue
            best = (L, pts)
    return None if best is None else best[1]


def _kurz(pts, R):
    pts = vereinfachen(pts)
    return len(ausrunden(pts, R)[2]), pts


def _endrichtung_ok(pts, A, B):
    p = vereinfachen(pts)
    return u(p[1] - p[0]) @ A['d'] > 0.9998 and u(p[-2] - p[-1]) @ B['d'] > 0.9998


def reparieren(pts, frei, R, A, B):
    """Ecken entfernen, solange das weniger zu kurze Segmente ergibt (Sichtlinie frei, Tüllenrichtung bleibt)."""
    pts = vereinfachen(pts)
    n_k, _ = _kurz(pts, R)
    besser = True
    while besser and n_k:
        besser = False
        for i in range(2, len(pts) - 2):
            q = np.delete(pts, i, axis=0)
            if not sicht(q[i - 1], q[i], frei) or not _endrichtung_ok(q, A, B):
                continue
            k, q = _kurz(q, R)
            if k < n_k or (k == n_k and len(q) < len(pts) - 1):
                pts, n_k, besser = q, k, True
                break
    return pts


# ============================ Verlegen ============================
def verlegen():
    t0 = time.time()
    stat = {r: statisch(SCHL[r]['r']) for r in (6, 8)}
    rohr_maske = []                                   # (Ports, {r: Maske}) je verlegtem Schlauch
    bu_maske = {}                                     # je Bürkle-Teil eigene Maske (eigenes Teil zählt nicht)
    for kn, k0, k1, kr in KAPSELN:
        for r in (6, 8):
            m = bu_maske.setdefault((kn, r), np.zeros(SHAPE, bool))
            kugeln(m, abtasten(k0, k1, 1.5), kr + SCHL[r]['r'] + LUFT)
    ergebnis, fehler = [], []
    for name, a, b, gr, art in VERBINDUNGEN:
        A, B, g = PO[a], PO[b], dict(SCHL[gr])
        if name in R_AUSNAHME:
            g['R'] = R_AUSNAHME[name]
        if A['gr'] != gr or B['gr'] != gr:
            fehler.append(('Größe', name, 'Anschluss passt nicht (%s / %s)' % (a, b), A['w']))
        if art in ('gerade', 'qv'):
            ecken = np.array([A['w'], B['w']])
        else:
            mA = 0.0 if DU[naechste_richtung(A['d'])] @ A['d'] > 0.9999 else 6.0   # schräge Tülle: Vorlauf für den Knick
            mB = 0.0 if DU[naechste_richtung(B['d'])] @ B['d'] > 0.9999 else 6.0
            sA, sB = A['w'] + A['d'] * (A['steck'] + mA), B['w'] + B['d'] * (B['steck'] + mB)
            eigen = {a.split('.')[0], b.split('.')[0]}
            hind = stat[gr].copy()
            for ports_, mm in rohr_maske:                # Schläuche am selben Anschluss blockieren nicht
                if not ports_ & {a.split('.')[0], b.split('.')[0]}:
                    hind |= mm[gr]
            for (kn, r), m in bu_maske.items():
                if r == gr and kn not in eigen:
                    hind = hind | m
            frei = ~hind
            cs, ce = zelle(sA), zelle(sB)
            for P_, s_ in ((A, sA), (B, sB)):         # Tüllenachse bis 8 hinter den Startpunkt freistellen
                for p in abtasten(P_['w'], s_ + P_['d'] * 8, 1.0):
                    frei[zelle(p)] = True
            direkt = direktweg(A, B, frei, g['R'])
            if direkt is None:
                direkt = zweiknick(A, B, frei, g['R'])
            if direkt is not None:
                ergebnis.append(dict(name=name, gr=gr, kurve=ausrunden(direkt, g['R'])[0], ecken=direkt, L=0.0, a=a, b=b, art=art))
                ergebnis[-1]['L'] = float(np.sum(np.linalg.norm(np.diff(ergebnis[-1]['kurve'], axis=0), axis=1)))
                mm = {}
                for r in (6, 8):
                    mm[r] = np.zeros(SHAPE, bool)
                    kugeln(mm[r], dicht(ergebnis[-1]['kurve'], 2.0), g['r'] + SCHL[r]['r'] + LUFT)
                rohr_maske.append(({a.split('.')[0], b.split('.')[0]}, mm))
                print('  %-26s direkt %5.0f mm' % (name, ergebnis[-1]['L']), flush=True)
                continue
            pfad, pops = astar(frei, cs, naechste_richtung(A['d']), ce, naechste_richtung(-B['d']), g['R'])
            if pfad is None:
                fehler.append(('Router', name, 'kein Weg gefunden (%d Schritte)' % pops, sA))
                ecken = np.array([A['w'], sA, sB, B['w']])
            else:
                mp = [mitte(c) for c, _ in pfad]
                mp[0], mp[-1] = sA, sB
                mp = anker(anker(mp, A), B, ende=True)
                innen = glaetten(mp[1:-1], frei) if len(mp) > 3 else mp[1:-1]
                ecken = reparieren(np.array([A['w'], mp[0]] + list(innen) + [mp[-1], B['w']]), frei, g['R'], A, B)
        kurve, ecken, kurz = ausrunden(ecken, g['R'])
        if art == 'route':
            if not _endrichtung_ok(ecken, A, B):
                fehler.append(('Tülle', name, 'Schlauch läuft schräg auf eine Tülle/den QV', ecken[-1]))
            for i in kurz:
                fehler.append(('Bogen', name, 'Segment %d zu kurz für R %g' % (i + 1, g['R']), (ecken[i] + ecken[i + 1]) / 2))
        else:
            d = u(B['w'] - A['w'])
            if abs(d @ A['d']) < 0.999 or abs(d @ B['d']) < 0.999:
                fehler.append(('Gerade', name, 'Tüllen fluchten nicht', A['w']))
            if np.linalg.norm(B['w'] - A['w']) < A['steck'] + B['steck'] - 0.5 and art == 'gerade':
                fehler.append(('Gerade', name, 'Stück kürzer als beide Steckmaße', A['w']))
        L = float(np.sum(np.linalg.norm(np.diff(kurve, axis=0), axis=1)))
        ergebnis.append(dict(name=name, gr=gr, kurve=kurve, ecken=ecken, L=L, a=a, b=b, art=art))
        mm = {}
        for r in (6, 8):
            mm.setdefault(r, np.zeros(SHAPE, bool))
            kugeln(mm[r], dicht(kurve, 2.0), g['r'] + SCHL[r]['r'] + LUFT)
        rohr_maske.append(({a.split('.')[0], b.split('.')[0]}, mm))
        print('  %-26s %-6s %5.0f mm  (%.1f s)' % (name, art, L, time.time() - t0), flush=True)
    return ergebnis, fehler


# ============================ Prüfung (analytisch auf der ausgerundeten Kurve) ============================
def pkt_box(X, b):
    lo, hi = np.array(b[0::2]), np.array(b[1::2])
    return np.linalg.norm(np.maximum(0, np.maximum(lo - X, X - hi)), axis=1)


def pkt_seg(X, p0, p1):
    d = p1 - p0
    t = np.clip(((X - p0) @ d) / max(d @ d, 1e-12), 0, 1)
    return np.linalg.norm(X - (p0 + t[:, None] * d), axis=1)


def dicht(k, step=1.0):
    return np.vstack([abtasten(k[i], k[i + 1], step) for i in range(len(k) - 1)])


def pruefen(erg):
    fehler = []
    for s in erg:
        r = SCHL[s['gr']]['r']
        X = dicht(s['kurve'])
        A_, B_ = PO[s['a']], PO[s['b']]
        weg = (np.linalg.norm(X - A_['w'], axis=1) > A_['steck'] + 2) & (np.linalg.norm(X - B_['w'], axis=1) > B_['steck'] + 2)
        X = X[weg] if weg.any() else X[:1] * 0 + 1e6
        ign = ('QV_L_Nehmer', 'QV_R_Nehmer') if s['art'] == 'qv' or s['a'].startswith('qv_') or s['b'].startswith('qv_') else ()
        for qn, b in Q.items():
            if qn in ign:
                continue
            d = pkt_box(X, b)
            i = int(np.argmin(d))
            if d[i] < r + LUFT - 0.3:
                fehler.append(('Kollision', s['name'], '%s (Mitte %.1f, nötig %.1f)' % (qn, d[i], r + LUFT), X[i]))
        eigen = {s['a'].split('.')[0], s['b'].split('.')[0]}
        for kn, k0, k1, kr in KAPSELN:
            if kn in eigen:
                continue
            d = pkt_seg(X, k0, k1)
            i = int(np.argmin(d))
            if d[i] < r + kr + LUFT - 0.3:
                fehler.append(('Kollision', s['name'], 'Bürkle %s (%.1f < %.1f)' % (kn, d[i], r + kr + LUFT), X[i]))
    for i, s1 in enumerate(erg):
        X1 = dicht(s1['kurve'], 1.5)
        for s2 in erg[i + 1:]:
            if {s1['a'].split('.')[0], s1['b'].split('.')[0]} & {s2['a'].split('.')[0], s2['b'].split('.')[0]}:
                continue
            X2 = dicht(s2['kurve'], 1.5)
            d2 = ((X1[:, None, :] - X2[None, :, :]) ** 2).sum(-1)
            k = np.unravel_index(np.argmin(d2), d2.shape)
            d = math.sqrt(d2[k])
            need = SCHL[s1['gr']]['r'] + SCHL[s2['gr']]['r'] + LUFT
            if d < need - 0.3:
                fehler.append(('Kollision', s1['name'], 'Schlauch %s (%.1f < %.1f)' % (s2['name'], d, need), (X1[k[0]] + X2[k[1]]) / 2))
    return fehler


# ============================ 3D-Ansicht ============================
def html3d(erg, fehler):
    farbe = lambda n: ('#d9a25f' if n.startswith('QV') else '#8cc48c' if n.startswith('OCS') else '#9a9a9a' if n.startswith('Blende')
                       else '#e8e8e8' if n.startswith(('Saum', 'Display', 'Scharnier')) else '#c9a0dc' if n.startswith(('Pi', 'Pico', 'Wandler', 'Wago', 'DC'))
                       else '#b8c4d6')
    bu_farbe = lambda n: '#d62728' if n.startswith(('Y_', 'T_')) else '#9467bd' if n.startswith('Red') else '#17becf'
    D = dict(
        wanne=WANNE,
        quader=[dict(n=n, b=b, c=farbe(n), o=0.10 if n.startswith(('Saum', 'Display', 'Scharnier')) else 0.25) for n, b in Q.items()]
               + [dict(n=n, b=b, c='#999999', o=0.15) for n, b in AUSSEN.items()],
        kapseln=[dict(n=n, p0=list(map(float, a)), p1=list(map(float, b)), r=float(r), c=bu_farbe(n)) for n, a, b, r in KAPSELN],
        schlaeuche=[dict(n=s['name'], pts=np.round(dicht(s['kurve'], 2.0), 2).tolist(), r=SCHL[s['gr']]['r'], c=SCHL[s['gr']]['col'],
                         g=SCHL[s['gr']]['name'], L=round(s['L'])) for s in erg],
        fehler=[dict(i=k + 1, t='%s – %s: %s' % (f[0], f[1], f[2]), p=list(map(float, f[3]))) for k, f in enumerate(fehler)],
        stueck=dict(Counter(nr for nr, _ in BUERKLE)),
        L6=round(sum(s['L'] for s in erg if s['gr'] == 6)), L8=round(sum(s['L'] for s in erg if s['gr'] == 8)),
    )
    html = r"""<!doctype html><html><head><meta charset="utf-8"><title>Schlauchplan 3D</title>
<style>body{margin:0;overflow:hidden;font-family:Helvetica,Arial,sans-serif;background:#f4f4f2}
#info{position:absolute;top:8px;left:8px;background:rgba(255,255,255,.92);padding:8px 10px;border-radius:6px;font-size:12px;max-width:460px;max-height:92vh;overflow:auto}
#info b{font-size:14px}.sw{display:inline-block;width:22px;height:10px;margin-right:6px;vertical-align:middle}
.lab{position:absolute;font-size:10px;color:#333;pointer-events:none;white-space:nowrap;text-shadow:0 0 3px #fff}
.err{color:#c00;font-weight:bold}</style></head><body>
<div id="info"><b>Schlauchplan Produktkasten V2 (Bürkle, Router)</b><br>Ziehen = drehen, Rad = zoomen, Rechtsziehen = schieben. -Y = vorn, Z = oben.<br>
QV oben = Zufuhr zu den OCS, QV unten = Ablass (beide Ventile gleich).<br>
<span class="sw" style="background:#2f6fd0"></span>6x12 &nbsp; <span class="sw" style="background:#e07b1a"></span>8x14 &nbsp;
<span class="sw" style="background:#d62728"></span>Y &nbsp; <span class="sw" style="background:#17becf"></span>Winkel &nbsp; <span class="sw" style="background:#9467bd"></span>Reduzierer<br>
<span class="sw" style="background:#d9a25f"></span>QV &nbsp; <span class="sw" style="background:#8cc48c"></span>OCS &nbsp; <span class="sw" style="background:#c9a0dc"></span>Elektronik &nbsp; <span class="sw" style="background:red"></span>Fehler<br>
<label><input type="checkbox" id="cbL" checked> Namen</label> <label><input type="checkbox" id="cbS"> Schlauchnamen</label> <label><input type="checkbox" id="cbQ" checked> Quader</label>
<div id="liste"></div></div>
<script src="https://cdn.jsdelivr.net/npm/three@0.128.0/build/three.min.js"></script>
<script src="https://cdn.jsdelivr.net/npm/three@0.128.0/examples/js/controls/OrbitControls.js"></script>
<script>
const D = __DATA__;
const scene = new THREE.Scene(); scene.background = new THREE.Color(0xf4f4f2);
const cam = new THREE.PerspectiveCamera(40, innerWidth / innerHeight, 1, 5000); cam.up.set(0, 0, 1); cam.position.set(260, -480, 330);
const ren = new THREE.WebGLRenderer({antialias: true}); ren.setSize(innerWidth, innerHeight); ren.setPixelRatio(devicePixelRatio); document.body.appendChild(ren.domElement);
const ctl = new THREE.OrbitControls(cam, ren.domElement); ctl.target.set(0, -48, 65); ctl.update();
scene.add(new THREE.AmbientLight(0xffffff, .6)); const dl = new THREE.DirectionalLight(0xffffff, .65); dl.position.set(200, -300, 400); scene.add(dl);
const dl2 = new THREE.DirectionalLight(0xffffff, .3); dl2.position.set(-200, 300, 100); scene.add(dl2);
const labels = [], qgrp = new THREE.Group(); scene.add(qgrp);
function label(txt, p, cls) { const e = document.createElement('div'); e.className = 'lab' + (cls ? ' ' + cls : ''); e.textContent = txt; document.body.appendChild(e); labels.push({e, p: new THREE.Vector3(...p)}); return e; }
function box(b, c, o, grp) { const g = new THREE.BoxGeometry(b[1]-b[0], b[3]-b[2], b[5]-b[4]); const m = new THREE.Mesh(g, new THREE.MeshLambertMaterial({color: c, transparent: true, opacity: o, depthWrite: false}));
  m.position.set((b[0]+b[1])/2, (b[2]+b[3])/2, (b[4]+b[5])/2); grp.add(m);
  const e = new THREE.LineSegments(new THREE.EdgesGeometry(g), new THREE.LineBasicMaterial({color: 0x777777, transparent: true, opacity: .45})); e.position.copy(m.position); grp.add(e); }
{ const w = D.wanne, g = new THREE.BoxGeometry(w[1]-w[0], w[3]-w[2], w[5]-w[4]); const e = new THREE.LineSegments(new THREE.EdgesGeometry(g), new THREE.LineBasicMaterial({color: 0x000000}));
  e.position.set((w[0]+w[1])/2, (w[2]+w[3])/2, (w[4]+w[5])/2); scene.add(e); label('VORN (-Y)', [0, w[2]-12, 0]); }
const qlabs = [], slabs = [];
for (const q of D.quader) { box(q.b, q.c, q.o, qgrp); if (!/^(Saum|Riegel|Scharnier)/.test(q.n)) qlabs.push(label(q.n, [(q.b[0]+q.b[1])/2, (q.b[2]+q.b[3])/2, q.b[5]])); }
function zyl(p0, p1, r, c) { const a = new THREE.Vector3(...p0), b = new THREE.Vector3(...p1), L = a.distanceTo(b); if (L < 1e-6) return;
  const mat = new THREE.MeshLambertMaterial({color: c}); const m = new THREE.Mesh(new THREE.CylinderGeometry(r, r, L, 20), mat);
  m.position.copy(a.clone().add(b).multiplyScalar(.5)); m.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.clone().sub(a).normalize()); scene.add(m);
  for (const p of [a, b]) { const s = new THREE.Mesh(new THREE.SphereGeometry(r, 16, 12), mat); s.position.copy(p); scene.add(s); } }
for (const k of D.kapseln) zyl(k.p0, k.p1, k.r, k.c);
const bl = {}; for (const k of D.kapseln) { if (!bl[k.n]) { bl[k.n] = 1; qlabs.push(label(k.n, k.p0)); } }
for (const s of D.schlaeuche) { const pts = s.pts.map(p => new THREE.Vector3(...p));
  const path = new THREE.CurvePath(); for (let i = 0; i + 1 < pts.length; i++) path.add(new THREE.LineCurve3(pts[i], pts[i+1]));
  const geo = new THREE.TubeGeometry(path, Math.max(8, pts.length * 2), s.r, 20, false);
  scene.add(new THREE.Mesh(geo, new THREE.MeshPhongMaterial({color: s.c, transparent: true, opacity: .85, shininess: 40})));
  const m = s.pts[Math.floor(s.pts.length / 2)]; const e = label(s.n + ' (' + s.g + ', ' + s.L + ' mm)', m); e.style.display = 'none'; slabs.push(e); }
let html = '<br><b>Fehler: ' + D.fehler.length + '</b><br>';
for (const f of D.fehler) { const s = new THREE.Mesh(new THREE.SphereGeometry(4, 16, 12), new THREE.MeshBasicMaterial({color: 0xff0000})); s.position.set(...f.p); scene.add(s);
  label(String(f.i), [f.p[0], f.p[1], f.p[2] + 6], 'err'); html += '<span class="err">' + f.i + '</span> ' + f.t + '<br>'; }
html += '<br><b>Bürkle</b><br>' + Object.entries(D.stueck).map(([k, v]) => v + ' x ' + k).join('<br>') + '<br>Schlauch 6x12: ' + D.L6 + ' mm, 8x14: ' + D.L8 + ' mm';
document.getElementById('liste').innerHTML = html;
document.getElementById('cbL').onchange = e => qlabs.forEach(l => l.style.display = e.target.checked ? '' : 'none');
document.getElementById('cbS').onchange = e => slabs.forEach(l => l.style.display = e.target.checked ? '' : 'none');
document.getElementById('cbQ').onchange = e => qgrp.visible = e.target.checked;
addEventListener('resize', () => { cam.aspect = innerWidth / innerHeight; cam.updateProjectionMatrix(); ren.setSize(innerWidth, innerHeight); });
(function loop() { requestAnimationFrame(loop); ctl.update(); ren.render(scene, cam);
  for (const l of labels) { const v = l.p.clone().project(cam); if (v.z > 1) { l.e.style.visibility = 'hidden'; continue; }
    l.e.style.visibility = ''; l.e.style.left = ((v.x + 1) / 2 * innerWidth) + 'px'; l.e.style.top = ((1 - v.y) / 2 * innerHeight) + 'px'; } })();
</script></body></html>"""
    open(HTML3D, 'w').write(html.replace('__DATA__', json.dumps(D)))


if __name__ == '__main__':
    t0 = time.time()
    erg, f_route = verlegen()
    fehler = f_route + pruefen(erg)
    print()
    for n, f in enumerate(fehler):
        print('%2d %-9s %-26s %s' % ((n + 1,) + f[:3]))
    print('\n%d Fehler, %.1f s' % (len(fehler), time.time() - t0))
    print('Schlauch 6x12: %.0f mm, 8x14: %.0f mm' % (sum(s['L'] for s in erg if s['gr'] == 6), sum(s['L'] for s in erg if s['gr'] == 8)))
    print('Bürkle:', dict(Counter(nr for nr, _ in BUERKLE)))
    html3d(erg, fehler)
    print(HTML3D)
