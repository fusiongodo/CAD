# Produktkasten V2 "Tandem flach" (01.12.2026) als Builder-Teile -> Onshape-Feature "Produktkasten V2" (produktkasten_v2.fs).
#   Alex' Favorit aus der Layout-Studie: 303,2 x 213,2 x 131 (Wand 3,0; Tiefe : Höhe ≈ φ). Nutzer steht vor der langen Seite (-Y = vorn).
#   V0 (teile/produktkasten.py) bleibt unverändert; Maße, Riegel, QVs, Formstücke und OCS-Dummies werden von dort gelesen.
#
#   - QVs wie V0 (X ±60, Achse Y, Koordinaten gleich), aber direkt vor der Rückwand (Motor bis Y 48, Wand innen Y 56).
#   - Anschlüsse hinten: Eingänge hi + lo in einer Doppelblende links unten (X -101,5, Z 48), DC-Buchse darunter. hi fast gerade
#     durch die linke Gasse, lo hoch und quer hinter den QVs (Y 44, Z 117) und rechts senkrecht runter in die Gasse. Ablass
#     hi + lo gerade durch den Mittelkanal (X ±7,5, Z 75) in eine Doppelblende. Vorn bleibt ein Streifen 78 tief.
#   - Vorn die OCS hochkant (Tüllen oben): Mix an der Frontwand, hi + lo auf einem Träger dahinter. Ein Sammler am Träger
#     ersetzt T-Stück und Schläuche: drei Tüllen nach unten, senkrecht über hi-Auslass, lo-Auslass und Mix-Einlass.
#   - Zufuhr-Winkel mit Reduzierung (OCS-Seite immer 6/12): Steigleitung über die Tüllenebene, schräg nach vorn, senkrecht
#     in den OCS-Einlass. Patient: Mix-Auslass hoch, über die OCS nach links, runter in die Winkeltülle der CPAP-Blende
#     vorn links unten.
#   - Display-Klappe vorn links (lange Seite an der Vorderkante), Pi rechts und Pico links stehend an den Seitenwänden,
#     Step-down vorn rechts, DC-Buchse hinten links unten unter den Eingängen.
#   - Bambu P1S (256): Wanne in 2 Hälften (Naht X 0, Lasche der linken Hälfte überlappt 9), Rahmen in 2 Teilen (Naht X 60).
#   Ansicht und Prüfung (beide Schlauchvarianten): produktkasten_v2_schlauch.py. Doku: produktkasten_v2.md.
# Nur numpy (läuft auch im System-Python von build.py).
import math
import numpy as np
from ihht.geo import Part, B, C, Cx, Cy, Cz, G, drehen, grenzen
from ihht import kasten as K, schlauch as S, qv2, display as DSP
from ihht.anschluesse import anschluss
from ihht.wand import OCS_HI, OCS_LO, OCS_MIX, OH
from teile import produktkasten as V0

rr, in_rr, xy, xz, yz = V0.rr, V0.in_rr, V0.xy, V0.xz, V0.yz


def rohr(name, label, mitte, od, col):
    """Wie V0, aber jeder Zylinder als eigene Stufe: Onshape vereinigt dann schrittweise. Die lo-Querleitung (49 Zylinder,
    3D-Bögen) scheitert als Ganzes mit BOOLEAN_INVALID, schrittweise ergibt sie einen sauberen Körper."""
    p = V0.rohr(name, label, mitte, od, col)
    p.stages = [['add', [o]] for k, ops in p.stages for o in ops]
    return p
I3 = ((1, 0, 0), (0, 1, 0), (0, 0, 1))
BLAU_S, ORANGE_S = V0.BLAU_S, V0.ORANGE_S
FREI = (0.75, 0.85, 0.95)

# ======================= Gehäuse =======================
# Innenraum fest (wie bis 02.12. bei Wand 2,4). Wand 3,0 seit 02.12. (2x so steif), nach außen dicker: 303,2 x 213,2.
IX, IY, R_I = 148.6, 103.6, 5.6            # halbe Innenbreite / -tiefe, Innenradius
T, TB = 3.0, 2.4                           # Wand, Boden
AX, AY, R_A = IX + T, IY + T, R_I + T      # außen
Y_HI = 56.0                                # Rückwand innen (QV-Motor bis 48, Kabel 8)
Y_HA = Y_HI + T
Y_VI = Y_HI - 2 * IY                       # Frontwand innen -151,2
Y_VA = Y_VI - T
YM = (Y_HA + Y_VA) / 2
H = 128.6                                  # Wanne; Rahmen 2,4 darauf -> 131
SAUM_T, SAUM_H, SAUM_LUFT = 2.4, 8.0, 0.2  # Innensaum am Rahmen: Wandoberkanten liegen innen an
MITTE_X = -30.0                            # Mittelschraube je lange Seite (waagerecht von außen, M3 x 12 selbstschneidend):
MITTE_Z = dict(vorn=104.0, hinten=122.0)   # vorn in einen Klotz unter der Mulde, hinten in einen Klotz am Saum
POST_R, POST_IN = 6.5, 4.0
POST = [(sx * (IX - POST_IN), YM + sy * (IY - POST_IN)) for sx in (-1, 1) for sy in (-1, 1)]
NAHT_B = 9.0                               # Lasche der linken Wannenhälfte über X 0 .. 9 (Boden, Front, Rückwand)
NAHT_LUFT = 0.3                                       # Luft rechts um die Laschen der linken Hälfte
NAHT_RIPPEN = True                         # 02.12. Versuch: Rippenpaar an Front- und Rückwand über der Naht (False = Stand 71900d5)
RIPPE_T, RIPPE_R = 8.0, 4.0                # Rippentiefe ab Lasche, Dicke der rechten Rippe (X 9..13)
RIPPE_Z = dict(vorn=100.0, hinten=52.0)    # hinten nur bis zur Ablass-Blende
RIPPE_BOLZEN = dict(vorn=(40.0, 78.0), hinten=(33.0,))   # M3 quer (X) von rechts in Einschmelzmutter der linken Rippe
NAHT_SCHRAUBEN = dict(boden=(-128.0 if NAHT_RIPPEN else -140.0, -100.0, -60.0, -20.0, 20.0), vorn=(20.0, 60.0, 95.0), hinten=(20.0, 45.0))
RAHMEN_NAHT = 60.0
# Boden geschlossen (02.12.): kein Lochraster. Riegel unten, OCS-Träger und Bodennaht sitzen auf Domen mit Einschmelzmutter
# (von oben eingesetzt, Sackloch), die Füße haben Taschen über den Domen (richten aus) und werden von oben verschraubt.
# Wandrippen (02.12.): senkrecht, 3 dick, 8 tief, ohne Support. Lage aus einer Kollisionssuche über alle Teile (beide
# Varianten, Klappe zu/auf, Freiräume, Wandbohrungen): (Wand, Lage entlang der Wand, z unten, z oben). Beginnt eine Rippe
# über einem Hindernis, hat sie unten eine 45°-Schräge. Oben enden alle unter dem Rahmensaum (Z 119,6).
RIPPE_D, RIPPE_TIEF = 3.0, 8.0
WANDRIPPEN = [('vorn', -91.1, None, 77.8), ('vorn', -46.1, 37.9, 106.7), ('vorn', 56.4, 20.1, 119.6), ('vorn', 98.9, None, 119.6),
              ('hinten', -98.6, 24.0, 119.6), ('hinten', -66.1, 58.2, 119.6), ('hinten', -36.1, None, 115.6),
              ('hinten', 33.9, None, 119.6), ('hinten', 66.4, 58.2, 119.6), ('hinten', 98.9, None, 119.6),
              ('links', -101.2, None, 119.6), ('links', -51.2, None, 119.6), ('rechts', -91.2, None, 119.6), ('rechts', -51.2, None, 119.6)]
DOM_D, DOM_H, DOM_TASCHE = 8.6, 3.0, 0.6      # Dom Ø x Höhe auf dem Boden, Tasche im Fuß Ø + 0,6 / Höhe + 0,2
INS_D, INS_T = 4.0, 4.0                       # Einschmelzmutter M3 x 4 (kurz): Bohrung Ø 4,0, Tiefe 4 -> Boden darunter 1,4
FUSS_PLUS = 1.0                               # Riegelfuß 5 -> 6, über der Tasche bleiben 2,8
TR_FUSS_T = 6.0                               # Trägerfuß 4 -> 6
TR_DOM = [(x, -72.0) for x in (-105.0, -55.0, 25.0, 65.0)]
RIEGEL_DOM = [(s * S.QX + dx, S.WY - dy) for s in (-1, 1) for dx in (-35.0, -15.0, 15.0, 35.0) for dy in (5.0, 25.0)]

# ======================= Anschlüsse =======================
BL_Y_HI = Y_HA - K.BL_STECK_T              # Zapfen-Innenseite hinten (Tüllenwurzel)
BL_Y_VO = Y_VA + K.BL_STECK_T
EIN_X, EIN_Z, ABL_X, ABL_Z = S.X_GASSE, S.Z_GASSE, S.X_KANAL, S.Z_KANAL
PAT_X, PAT_Z = -118.0, 30.0                # CPAP-Ausgang vorn links unten (Blende 50 bleibt in der Fläche)
PAT_WY, PAT_WZ = -142.0, 42.0              # Winkeltülle nach oben: Achse Y, Wurzel Z
# Eingänge hi + lo (02.12.): eine Doppelblende hinten links unten, DC-Buchse direkt darunter. hi sitzt außen auf der
# Gassenachse (gerade nach vorn), lo innen daneben mit Winkeltülle nach oben -> Querleitung hinter den QVs über den Motoren.
EIN_U, EIN_BZ = -101.5, 48.0               # Blendenmitte X, Z
HI_X, LO_X = EIN_U - 7.5, EIN_U + 12.5     # Abstand 20 (CPAP-Muffe Ø ~30 neben O2-Schlauch). hi -109: Tüllenwurzel (r 7,3)
                                           # im Wandfenster (±15), danach versetzt auf die Gasse -112,5. lo -89: NEMA ab -81,2
LO_WY, LO_WZ = 40.0, EIN_BZ + 8.0          # Winkeltülle lo nach oben: Achse Y, Wurzel Z (Querleitung Y 33..47, Rahmenklotz ab 47,8)
Z_QUER = 117.0                             # Querleitung lo auf Y 40: über Ablass-Blende (bis Z 100), rechts senkrecht runter (2 R 28)
PORTS = [('hinten', 'Eingang hi + lo', EIN_U, EIN_BZ), ('hinten', 'Ablass hi + lo', 0.0, ABL_Z),
         ('vorn', 'Ausgang Patient', PAT_X, PAT_Z)]
DC = (EIN_U, 14.0)                         # DC-Buchse hinten links ganz unten, unter den Eingängen

# ======================= Innenleben vorn =======================
Y_TR = -79.5                               # Träger für OCS hi + lo: Vorderseite
OCS_Z = 8.0                                # Unterkante der hochkant stehenden OCS (über Nahtlasche + Muttern)
Y_ZU = -56.0                               # Steigleitung hinter dem Ablass-Winkel (Y ≥ -49)
Z_OBEN = 84.0                              # Lage der Steig- und Patientenleitung
SA_Y, SA_Z0, SA_Z1, SA_H = -115.3, 56.0, 66.0, 6.0          # Sammler: Achse Y, Unter-/Oberkante, halbe Breite
SA_ZK, SA_DACH, SA_AUSWEICH = 61.4, 3.6, 6.3              # Kanal: Achse Z, Dach (gekappt), Ausweichen um die Träger-M3
TR_ARME = (-60.0, 45.0)                    # Arme des Trägers unter dem Sammler

# ======================= Display-Klappe (wie V0, Maße auf V2 umgerechnet) =======================
KL_T = 3.0
KL_O = H + K.DK_T                          # 131
KL_U = KL_O - KL_T
SCH_D, SCH_B, SCH_L, SCH_S = V0.SCH_D, V0.SCH_B, V0.SCH_L, V0.SCH_S
SCH_X, PAD, SPALT, MW = V0.SCH_X, V0.PAD, V0.SPALT, V0.MW
AXY = Y_VI + (K.IY - abs(V0.AXY))          # Achse 9,6 hinter der Frontwand (wie V0)
AXZ = KL_U - PAD - SCH_S / 2
RN = KL_O - AXZ
KL_X0 = -134.0                             # links: Ecksäule vorn links bis -138,1
DX, DY = KL_X0 + 86.6, AXY + (V0.DY - V0.AXY)
KL_X1, KL_Y1 = DX + 97.0, DY + 62.5
M_Y0 = Y_VI + 0.4


def _display_z():
    pv = KL_U - DSP.STACK_T
    return pv, pv - DSP.PCB_T, pv - DSP.PCB_T - DSP.BAUTEIL_T


def _mulde_z():
    _, ph, _ = _display_z()
    unten = ph - DSP.BUCHSE_TIEF - max(b[3] for b in DSP.BUCHSEN) / 2
    return unten - 1.5 - 2.0, unten - 1.5


AUF = ((1, 0, 0), (0, 0, -1), (0, 1, 0))
AUF_T = (0.0, AXY + AXZ, AXZ - AXY)


def _auf(p, zustand):
    if zustand == 'zu':
        p.zustand = 'zu'
        return p
    q = drehen(p, AUF, AUF_T, p.name + 'Auf', p.label + ' (offen 90°)')
    q.zustand = 'auf'
    return q


# ======================= Elektronik, Strom =======================
BOLZEN_H, BOLZEN_D = V0.BOLZEN_H, V0.BOLZEN_D
PLATINE = V0.PLATINE                       # B x T x H
PLATZ = {'Pi': (1, -1.0, 45.0), 'Pico': (-1, -1.0, 42.0)}     # Seitenwand (+1 rechts), Mitte Y, Mitte Z
STEPDOWN_L, STEPDOWN_W, STEPDOWN_H = 53.0, 39.0, 21.0           # stehend: Länge in Z, Breite in Y, Höhe in X
SD = (IX - 2.0 - STEPDOWN_H, -140.0, 20.0)                      # x0, y0, z0 (USB oben, Klemmen unten)
SD_FREI = (40.0, 15.0)
WAGO_M, WAGO_FREI = V0.WAGO_M, V0.WAGO_FREI
WAGO = [(40.0, Y_VI + 1.0), (58.0, Y_VI + 1.0)]                # x0, y0 (Einführseite nach +Y)
DC_LOCH, DC_BUND, DC_KOERPER, DC_MUTTER = V0.DC_LOCH, V0.DC_BUND, V0.DC_KOERPER, V0.DC_MUTTER
DC_FREI_INNEN, DC_FREI_AUSSEN = V0.DC_FREI_INNEN, V0.DC_FREI_AUSSEN


# ======================= Hilfen =======================
def aussen_kappen(z0, z1):
    """Schnitte außerhalb der Außenkontur (303,2 x 213,2, R 8,6)."""
    A, R, y0, y1 = AX, R_A, Y_VA, Y_HA
    ops = [B(A, A + 5, y0 - 5, y1 + 5, z0, z1), B(-A - 5, -A, y0 - 5, y1 + 5, z0, z1),
           B(-A - 5, A + 5, y1, y1 + 5, z0, z1), B(-A - 5, A + 5, y0 - 5, y0, z0, z1)]
    for sx in (-1, 1):
        for sy, yy in ((-1, y0), (1, y1)):
            cx, cy = sx * (A - R), yy - sy * R
            arc = [(cx + sx * R * math.cos(math.radians(90.0 * i / 8)), cy + sy * R * math.sin(math.radians(90.0 * i / 8))) for i in range(9)]
            ops.append(xy([(sx * A, yy)] + arc, z0, z1))
    return ops


def wand_y(wand, x, z, d, tief=1.0, lasche=0.0):
    """Bohrung durch Front- oder Rückwand (lasche: zusätzlich durch die innen anliegende Nahtlasche)."""
    if wand == 'vorn':
        return Cy(x, Y_VA - tief, Y_VI + lasche + tief, z, d)
    return Cy(x, Y_HI - lasche - tief, Y_HA + tief, z, d)


def _gruppe(p, g):
    p.gruppe = g
    return p


def _kopie(p, name, label=None):
    return drehen(p, I3, (0.0, 0.0, 0.0), name, label)


# ======================= OCS =======================
R_FRONT_3F = ((0, 0, -1), (0, -1, 0), (-1, 0, 0))   # Flansch an der Frontwand, 3F 3.0 (Tüllen -x): X = -z, Y = -y, Z = -x
R_TRAEGER_3F = ((0, 0, 1), (0, 1, 0), (-1, 0, 0))   # Flansch am Träger (Blick nach -Y): X = z, Y = y, Z = -x
R_TRAEGER_LO = ((0, 0, -1), (0, 1, 0), (1, 0, 0))   # lo 3FRL 2.0 (Tüllen +x): X = -z, Y = y, Z = x


def ocs_setzen(key, ocs, R, x_links, y_wand):
    """OCS-Gruppe (Halter + Dummy) hochkant, Tüllen oben. y_wand: Y der Flansch-Anlage. Liefert Teile, Tüllen
    [(Spitze, Wurzel, Richtung)] in der Reihenfolge Einlass, Auslass und die Halterschrauben (x, y, z)."""
    Rn = np.array(R, float)
    lo = np.min([grenzen(drehen(V0.DEV[n], R, (0, 0, 0), 'tmp'))[0] for n in ('dwOCSHalter' + key, 'dwOCS' + key)], axis=0)
    t = (x_links - lo[0], y_wand, OCS_Z - lo[2])
    teile = [drehen(V0.DEV[n], R, t, 'p2' + n[2:], 'OCS %s: %s' % (key, V0.DEV[n].label)) for n in ('dwOCSHalter' + key, 'dwOCS' + key)]
    seite = 1.0 if ocs['tx'][1] > ocs['tx'][0] else -1.0
    rich = Rn @ np.array([seite, 0.0, 0.0])
    assert rich[2] > 0.99, 'OCS %s: Tüllen nicht oben' % key
    tl = [(Rn @ np.array([ocs['tx'][1], ocs['ty'], z]) + t, Rn @ np.array([ocs['tx'][0], ocs['ty'], z]) + t, rich) for z in ocs['tz']]
    sch = [tuple(Rn @ np.array([x, 0.0, z]) + np.array(t)) for x, z in OH[key]['schrauben']]
    return teile, tl, sch


LAGE, OCS_TEILE, OCS_SCHRAUBEN = {}, [], {}
for _key, _ocs, _R, _x, _y, _n in (('Mix', OCS_MIX, R_FRONT_3F, -105.0, Y_VI, 'mix'),
                                   ('Hi', OCS_HI, R_TRAEGER_3F, -126.0, Y_TR, 'hi'),
                                   ('Lo', OCS_LO, R_TRAEGER_LO, 3.0, Y_TR, 'lo')):
    _t, _tl, OCS_SCHRAUBEN[_key] = ocs_setzen(_key, _ocs, _R, _x, _y)
    LAGE[_n + '_ein'], LAGE[_n + '_aus'] = _tl
    OCS_TEILE += _t
OCS_WURZEL_Z = max(float(v[1][2]) for v in LAGE.values())


def traeger():
    """Träger für OCS hi + lo: Platte 3 dick hinter den OCS, Fuß nach hinten auf 4 Bodendomen (M3 von oben),
    2 Rippen, 2 Arme nach vorn unter den Sammler (Druck: Fuß aufs Bett)."""
    x0, x1 = -128.0, 84.0
    p = Part('p2Traeger', 'OCS-Träger hi + lo mit Armen für den Sammler (neu)', K.HELL)
    p.add(B(x0, x1, Y_TR, Y_TR + 3.0, TB, SA_Z0),
          B(x0, x1, Y_TR + 2.99, Y_TR + 12.0, TB, TB + TR_FUSS_T),
          *[yz([(Y_TR + 2.99, TB + 3.99), (Y_TR + 12.0, TB + 3.99), (Y_TR + 2.99, 30.0)], x - 2.0, x + 2.0) for x in (-90.0, -40.0, 40.0)],
          *[B(x - 5.0, x + 5.0, SA_Y - SA_H, Y_TR + 0.01, SA_Z0 - 6.0, SA_Z0) for x in TR_ARME])
    cut = [B(-3.5, NAHT_B + 0.5, Y_TR - 1.0, Y_TR + 13.0, TB - 1, TB + T + 0.4)]          # Nahtlasche der Wanne
    cut += [Cz(x, y, TB - 1, TB + DOM_H + 0.2, DOM_D + DOM_TASCHE) for x, y in TR_DOM]            # Tasche über dem Dom
    cut += [Cz(x, y, TB - 1, TB + TR_FUSS_T + 1, K.M3) for x, y in TR_DOM]                         # M3 von oben
    for key in ('Hi', 'Lo'):
        cut += [Cy(x, Y_TR - 1, Y_TR + 4, z, K.M3) for x, _, z in OCS_SCHRAUBEN[key]]
    cut += [Cz(x, SA_Y, SA_Z0 - 7, SA_Z0 + 1, K.M3_SELF) for x in TR_ARME]
    p.cut(*cut)
    return p


# ======================= Kanäle in den Formstücken (01.12.2026, Schlauch 8/14 festgelegt) =======================
# Jedes Formstück hat eine feste Drucklage (DRUCK_OBEN: Modellrichtung, die beim Druck nach oben zeigt). Kanäle, die in
# Drucklage waagerecht liegen, bekommen ein Tropfendach (45°) Richtung Druck-Oben, damit innen keine Stütze entsteht.
# In den Tüllen bleibt die Bohrung rund (Tüllenwand zu dünn für das Dach). Wand im Körper ≥ 1,6.
DRUCK_OBEN = dict(Splitter=(0, 1, 0), WAblass=(0, 1, 0), WZufuhr=(0, 0, 1), Sammler=(0, 0, -1),
                  BlendeEingang=(0, 1, 0), BlendeAblass=(0, 1, 0), BlendePatient=(0, -1, 0))


def bohr(typ):
    a = anschluss(typ)
    return a.bohr if hasattr(a, 'bohr') else 2 * a.r_innen


def tropfen(p0, p1, d, oben, h=None):
    """Kanal p0 -> p1 (in Drucklage waagerecht) mit Tropfendach Richtung oben. h: Dach bei h über der Achse flach kappen."""
    p0, p1, o = np.array(p0, float), np.array(p1, float), np.array(oben, float)
    L = float(np.linalg.norm(p1 - p0))
    n = (p1 - p0) / L
    assert abs(float(n @ o)) < 1e-9, 'Tropfenkanal muss quer zu oben liegen'
    r = d / 2
    s2, t = r / 2 ** 0.5, r * 2 ** 0.5
    pts = [(0, 0), (s2, s2), (0, t), (-s2, s2)] if h is None or h >= t else [(0, 0), (s2, s2), (t - h, h), (h - t, h), (-s2, s2)]
    return [C(tuple(p0), tuple(p1), d), G(tuple(p0), tuple(np.cross(o, n)), tuple(o), pts, L)]


def knoten(p, d, oben):
    """Knick zwischen zwei waagerechten Kanälen: Zylinder nach unten, 45°-Kegel nach oben (füllt die Außenecke)."""
    p, o, r = np.array(p, float), np.array(oben, float), d / 2
    return [C(tuple(p - o * r), tuple(p), d), ('cone', tuple(p), tuple(p + o * (r - 0.3)), r, 0.3)]


def zug(P, d, oben, h=None):
    """Kanal entlang eines Linienzugs (alle Stücke in Drucklage waagerecht), Knoten an den Knicken."""
    ops = []
    for a, b in zip(P[:-1], P[1:]):
        ops += tropfen(a, b, d, oben, h)
    for q in P[1:-1]:
        ops += knoten(q, d, oben)
    return ops


def kanaele_formstueck(p, art, s, v):
    """Kanäle für Splitter, Ablass- und Zufuhr-Winkel (Außenform und Tüllen unverändert)."""
    d, h, bl, ty = bohr(v['typ']), v['od'] / 2, v['bl'], S.TY
    o = DRUCK_OBEN[art]
    if art == 'Splitter':
        xg, xa = s * S.X_GASSE, s * S.XA
        cut = tropfen((xg, ty, S.ZU), (xg, ty, S.ZO), d, o)
        for z in (S.ZO, S.ZU):
            cut += tropfen((xg, ty, z), (xa + s * 1.5, ty, z), d, o) + [Cx(xa + s * 1.5, xa - s * (bl + 1), ty, z, d)]
        cut.append(Cy(xg, ty, ty + h + bl + 1, S.Z_GASSE, d))
    elif art == 'WAblass':
        xk, xi = s * S.X_KANAL, s * S.XI
        cut = tropfen((xk, ty, S.Z_KANAL), (xk, ty, S.ZO), d, o)
        cut += tropfen((xk, ty, S.ZO), (xi - s * 1.5, ty, S.ZO), d, o) + [Cx(xi - s * 1.5, xi + s * (bl + 1), ty, S.ZO, d)]
        cut.append(Cy(xk, ty, ty + h + bl + 1, S.Z_KANAL, d))
    else:                                                    # WZufuhr: QV-Seite nach Variante, Steigleitung 6/12
        xk, xi, ob = s * S.X_KANAL, s * S.XI, S.OBEN
        cut = tropfen((xk, ty, S.ZU), (xi - s * 1.5, ty, S.ZU), d, o) + [Cx(xi - s * 1.5, xi + s * (bl + 1), ty, S.ZU, d)]
        cut += tropfen((xk, ty, S.ZU), (xk, Y_ZU, S.ZU), d, o)
        cut.append(Cz(xk, Y_ZU, S.ZU, S.ZU + 7.0 + ob['bl'] + 1, bohr(ob['typ'])))
    p.cut(*cut)
    return p


def sammler():
    """Ersetzt das T-Stück: Balken in Y -115,3 zwischen den OCS-Reihen, Stummel zu den 3 Anschlüssen, Tüllen 6/12 nach
    unten senkrecht über hi-Auslass, lo-Auslass und Mix-Einlass (gerade Schläuche). Liegt auf den Trägerarmen."""
    o = S.OBEN
    pts = [LAGE['hi_aus'][1], LAGE['lo_aus'][1], LAGE['mix_ein'][1]]
    xs = [float(q[0]) for q in pts]
    p = Part('p2Sammler', 'Sammler hi + lo -> Mix (ersetzt T-Stück, 6/12)', S.FORM)
    p.add(B(min(xs) - SA_H, max(xs) + SA_H, SA_Y - SA_H, SA_Y + SA_H, SA_Z0, SA_Z1))
    for q in pts:
        x, y = float(q[0]), float(q[1])
        p.add(B(x - SA_H, x + SA_H, min(y, SA_Y) - SA_H, max(y, SA_Y) + SA_H, SA_Z0, SA_Z1),
              S.tuelle((x, y, SA_Z0), (0, 0, -1), o['bl'], o['bd']))
    # Kanal (01.12.): Achse Z SA_ZK, Tropfendach nach unten (Druck: Oberseite aufs Bett), weicht den M3 der Trägerarme
    # nach vorn aus (Ausbuchtung vorn am Balken, Schraubenlage bleibt, Träger ist gedruckt)
    d, o, z = bohr(o['typ']), DRUCK_OBEN['Sammler'], SA_ZK
    yj = SA_Y - SA_AUSWEICH
    for x in TR_ARME:
        p.add(B(x - 14.0, x + 14.0, yj - d / 2 - 1.9, SA_Y - SA_H + 0.01, SA_Z0, SA_Z1))
    (xh, yh, _), (xl, yl, _), (xm, ym, _) = [tuple(float(c) for c in q) for q in pts]
    zugP = [(xh, yh, z), (xh, SA_Y, z)]
    for x in sorted(TR_ARME):
        zugP += [(x - 10.0, SA_Y, z), (x - 4.0, yj, z), (x + 4.0, yj, z), (x + 10.0, SA_Y, z)]
    zugP += [(xl, SA_Y, z), (xl, yl, z)]
    assert all(a[0] <= b[0] for a, b in zip(zugP[1:-2], zugP[2:-1])) and zugP[1][0] < xm < zugP[2][0]
    cut = zug(zugP, d, o, SA_DACH) + tropfen((xm, SA_Y, z), (xm, ym, z), d, o, SA_DACH) + knoten((xm, SA_Y, z), d, o)
    cut += [Cz(float(q[0]), float(q[1]), SA_Z0 - S.OBEN['bl'] - 1, z, d) for q in pts]
    p.cut(*cut, *[Cz(x, SA_Y, SA_Z0 - 1, SA_Z1 + 1, K.M3) for x in TR_ARME])
    return p


# ======================= Wanne =======================
def _blende_fenster(wand, u, z, lasche=0.0):
    y0 = Y_HI - lasche - 1 if wand == 'hinten' else Y_VA - 1
    ops = [xz(rr(K.FENSTER / 2, K.FENSTER / 2, K.FENSTER_R, u, z), y0, y0 + 2 * T + 2 + lasche)]
    ops += [wand_y(wand, u + du, z + dz, K.M3, lasche=lasche) for du in (-K.BLENDE_LOCH, K.BLENDE_LOCH) for dz in (-K.BLENDE_LOCH, K.BLENDE_LOCH)]
    return ops


def _platine_bolzen():
    out = []
    for g, (s, cy, cz) in PLATZ.items():
        for dy in (-29.0, 29.0):
            for dz in (-24.5, 24.5):
                out.append((s, cy + dy, cz + dz))
    return out


def _wandrippen():
    ops, t = [], RIPPE_TIEF + 0.5
    for wand, c, z0, z1 in WANDRIPPEN:
        z0 = TB - 0.5 if z0 is None else z0
        schraeg = z0 > TB
        w = {'vorn': Y_VI - 0.5, 'hinten': Y_HI + 0.5, 'links': -IX - 0.5, 'rechts': IX + 0.5}[wand]
        i = w + (t if wand in ('vorn', 'links') else -t)
        prof = [(w, z0), (w, z1), (i, z1), (i, z0 + t if schraeg else z0)]
        if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(prof, prof[1:] + prof[:1])) < 0:
            prof = prof[::-1]                                  # gegen den Uhrzeigersinn wie die übrigen Profile
        if wand in ('vorn', 'hinten'):
            ops.append(yz(prof, c - RIPPE_D / 2, c + RIPPE_D / 2))
        else:
            ops.append(xz(prof, c - RIPPE_D / 2, c + RIPPE_D / 2))
    return ops


def _wanne_voll():
    """Wanne in einem Stück (wird für den Druck an X 0 geteilt)."""
    p = Part('tmp', 'tmp', K.BEIGE)
    p.add(xy(rr(AX, AY, R_A, 0.0, YM), 0, H))
    p.cut(xy(rr(IX, IY, R_A - T, 0.0, YM), TB, H + 1))
    p.add(*[Cz(x, y, TB - 0.5, TB + DOM_H, DOM_D) for x, y in RIEGEL_DOM + TR_DOM + [(NAHT_B / 2, y) for y in NAHT_SCHRAUBEN['boden']]],
          *[Cz(x, y, TB - 0.5, H, 2 * POST_R) for x, y in POST],
          *[Cx(s * (IX + 0.5), s * (IX - BOLZEN_H), y, z, BOLZEN_D) for s, y, z in _platine_bolzen()])
    # Step-down: 2 Füße an den Enden, 2 Führungsleisten für die Platinenkanten
    x0, y0, z0 = SD
    p.add(*[B(x0 - 1.0, IX + 0.5, y, y + 4.0, TB - 0.5, z0) for y in (y0 - 2.5, y0 + STEPDOWN_W - 1.5)],
          *[B(x0 - 1.0, IX + 0.5, y, y + 2.5, z0 - 0.01, z0 + 25.0) for y in (y0 - 2.5, y0 + STEPDOWN_W)])
    p.add(*_wandrippen())
    # WAGO: Rahmen 1,2 hoch je Klemme
    for gx, gy in WAGO:
        bw, bd, _ = WAGO_M
        p.add(B(gx - 1.2, gx + bw + 1.2, gy, gy + bd + 1.2, TB - 0.5, TB + 3.0))
        p.cut(B(gx, gx + bw, gy - 1, gy + bd, TB, TB + 4.0))
    p.cut(*aussen_kappen(-1, H + 1))
    loch = [Cz(x, y, H - K.DECKEL_T, H + 1, K.DECKEL_D) for x, y in POST]
    loch += [Cx(s * (IX - BOLZEN_H - 1), s * (IX - 1.0), y, z, 2.2) for s, y, z in _platine_bolzen()]
    loch += [Cz(x, y, TB + DOM_H - INS_T, TB + DOM_H + 1, INS_D) for x, y in RIEGEL_DOM + TR_DOM]     # Boden bleibt geschlossen
    for wand, name, u, z in PORTS:
        loch += _blende_fenster(wand, u, z, NAHT_B if abs(u) < 20 else 0.0)
    loch.append(Cy(DC[0], Y_HI - 1, Y_HA + 1, DC[1], DC_LOCH))
    loch += [wand_y('vorn', MITTE_X, MITTE_Z['vorn'], K.M3), wand_y('hinten', MITTE_X, MITTE_Z['hinten'], K.M3)]
    for key in ('Mix',):
        loch += [wand_y('vorn', x, z, K.M3) for x, _, z in OCS_SCHRAUBEN[key]]
    p.cut(*loch)
    return p


def wanne_haelften():
    """Linke Hälfte X ≤ 0 mit Lasche 9 über die Naht (Boden innen, Front und Rückwand innen), rechte Hälfte X ≥ 0.
    Naht: M3 x 10 + Mutter (Boden von unten, Wände von außen)."""
    voll = _wanne_voll()
    gross = lambda x0, x1: B(x0, x1, Y_VA - 10, Y_HA + 10, -10, H + 10)
    L = Part('p2WanneL', 'Wanne links (Druck 1 von 2, Lasche über die Naht)', K.BEIGE)
    L.stages = [[k, list(ops)] for k, ops in voll.stages]
    L.cut(gross(0.0, AX + 20))
    L.add(B(-3.0, NAHT_B, Y_VI, Y_HI, TB - 0.5, TB + T),                 # 3 ins eigene Material, sonst eigener Körper
          B(-0.01, NAHT_B, Y_VI - 0.5, Y_VI + T, TB, 100.0),             # hängt über die Bodenlasche (Mix-Halter bei X -1)
          B(-3.0, NAHT_B, Y_HI - T, Y_HI + 0.5, TB, 52.0))
    R_ = Part('p2WanneR', 'Wanne rechts (Druck 2 von 2)', K.BEIGE)
    R_.stages = [[k, list(ops)] for k, ops in voll.stages]
    R_.cut(gross(-AX - 20, 0.0))
    xn = NAHT_B / 2
    if NAHT_RIPPEN:
        # Rippenpaar je Wand: links auf der Lasche (X 0..9), rechts daneben an der Wand (X 9..13), quer verschraubt.
        # Die Wandschrauben der Naht greifen von außen in Einschmelzmuttern in der linken Rippe.
        rip_l, rip_r, l_cut, r_cut = [], [], [], []
        for wand, yw, sy in (('vorn', Y_VI, 1), ('hinten', Y_HI, -1)):
            yl = yw + sy * T                                   # Lasche innen
            ye = yl + sy * RIPPE_T                             # Rippe innen
            zt = RIPPE_Z[wand]
            rip_l.append(B(-0.01, NAHT_B, min(yl - sy * 0.5, ye), max(yl - sy * 0.5, ye), TB, zt))
            rip_r.append(B(NAHT_B, NAHT_B + RIPPE_R, min(yw - sy * 0.01, ye), max(yw - sy * 0.01, ye), TB - 0.5, zt))
            ym = (yl + ye) / 2
            for z in RIPPE_BOLZEN[wand]:
                l_cut.append(Cx(NAHT_B - INS_T - 0.5, NAHT_B + 0.01, ym, z, INS_D))
                r_cut.append(Cx(NAHT_B - 0.01, NAHT_B + RIPPE_R + 1, ym, z, K.M3))
            for z in NAHT_SCHRAUBEN[wand]:
                l_cut.append(Cy(xn, min(yl - sy * 0.01, yl + sy * (INS_T + 0.5)), max(yl - sy * 0.01, yl + sy * (INS_T + 0.5)), z, INS_D))
        L.add(*rip_l)
        R_.add(*rip_r)
        L.cut(*l_cut)
        R_.cut(*r_cut)
    # Boden: Dome in der rechten Hälfte (Einschmelzmutter), Lasche links mit Aufdickung, Tasche und Durchgang (von oben)
    L.add(*[Cz(xn, y, TB + T - 0.01, TB + DOM_H + 2.8, DOM_D + 2.0) for y in NAHT_SCHRAUBEN['boden']])
    L.cut(*[Cz(xn, y, TB - 1, TB + DOM_H + 0.2, DOM_D + DOM_TASCHE) for y in NAHT_SCHRAUBEN['boden']],
          *[Cz(xn, y, TB - 1, TB + DOM_H + 4, K.M3) for y in NAHT_SCHRAUBEN['boden']])
    # Die Laschen links liegen 0,5 tiefer bzw. weiter außen als die Innenflächen rechts (Boden Z 1,9, Wände 0,5 in die
    # Wand). Links ist so gedruckt (01.12.), darum rechts Aussparungen mit NAHT_LUFT; die Bodendome bleiben stehen.
    lu, xa = NAHT_LUFT, NAHT_B + NAHT_LUFT
    R_.cut(B(-1.0, xa, Y_VI - 0.5 - lu, Y_HI + 0.5 + lu, TB - 0.5 - lu, TB + 0.01),
           B(-1.0, xa, Y_VI - 0.5 - lu, Y_VI + 0.01, TB - 0.01, 100.0 + lu),
           B(-1.0, xa, Y_HI - 0.01, Y_HI + 0.5 + lu, TB - 0.01, 52.0 + lu))
    R_.add(*[Cz(xn, y, TB - 1.0, TB + 0.02, DOM_D) for y in NAHT_SCHRAUBEN['boden']])
    R_.cut(*[Cz(xn, y, TB + DOM_H - INS_T, TB + DOM_H + 1, INS_D) for y in NAHT_SCHRAUBEN['boden']])
    naht =[wand_y('vorn', xn, z, K.M3, lasche=T) for z in NAHT_SCHRAUBEN['vorn']]
    naht += [wand_y('hinten', xn, z, K.M3, lasche=T) for z in NAHT_SCHRAUBEN['hinten']]
    naht += _blende_fenster('hinten', 0.0, ABL_Z, T)
    for q in (L, R_):
        q.cut(*naht)
    return [L, R_]


# ======================= Rahmen, Klappe, Display =======================
# Display-Mulde als eigenes Teil (01.12., Alex: Rahmen mit Mulde kopfüber = Mulden-Boden 21 über dem Bett auf großer
# Stützfläche). Rahmen links flach (Oberseite aufs Bett), Mulde mit dem Boden aufs Bett, beide ohne Stützen. Die Mulde
# hängt mit 6 Ohren (45°-Fase darunter) an Domen unter der Rahmenplatte: M3 x 8 von unten in Einschmelzmuttern M3 x 4.
# Der Klotz der vorderen Mittelschraube liegt unter dem Mulden-Boden und ist ein eigenes Klötzchen (2 x M3 x 10
# selbstschneidend von oben durch den Boden).
MU_O = H - 0.2                              # Oberkante Muldenwände (0,2 Luft zur Rahmenplatte)
MU_DOM_U = H - 7.0                          # Unterkante der Dome unter der Platte = Oberkante der Ohren
MU_OHR_T, MU_OHR_A, MU_OHR_B = 3.0, 8.4, 10.0   # Ohr: Dicke, Ausladung ab Wand, Breite
MU_DOM_D, MU_DOM_C = 7.6, 4.6               # Dom Ø, Mitte ab Wand-Außenfläche
MU_OHREN = [('links', -135.0), ('links', -40.0), ('rechts', -135.0), ('rechts', -40.0), ('hinten', -100.0), ('hinten', 0.0)]
MU_KLOTZ = (-40.0, -20.0)                   # X-Bereich des Mittelklotzes vorn, Schrauben bei X -36 / -24
MU_KLOTZ_S = (-36.0, -24.0)


def _mulde_masse():
    return KL_X0 - SPALT, KL_X1 + SPALT, KL_Y1 + SPALT


def _ohren():
    """(Wandpunkt außen, Richtung nach außen) je Ohr."""
    x0, x1, y1 = _mulde_masse()
    out = []
    for wand, u in MU_OHREN:
        if wand == 'links':
            out.append(((x0 - MW, u), (-1.0, 0.0)))
        elif wand == 'rechts':
            out.append(((x1 + MW, u), (1.0, 0.0)))
        else:
            out.append(((u, y1 + MW), (0.0, 1.0)))
    return out


def _keil(wurzel, o, a, z_unten, z_oben, breite):
    """Leiste an einer senkrechten Wand: ragt a nach o heraus (z_unten..z_oben), darunter 45° zur Wand (druckt stehend)."""
    ex, ey = (o[0], o[1], 0.0), (0.0, 0.0, 1.0)
    n = (o[1], -o[0], 0.0)
    org = (wurzel[0] - n[0] * breite / 2, wurzel[1] - n[1] * breite / 2, 0.0)
    return G(org, ex, ey, [(-0.5, z_unten - a - 0.5), (a, z_unten), (a, z_oben), (-0.5, z_oben)], breite)


def _rahmen_voll():
    """Deckel-Rahmen ohne Mulde: Platte, Innensaum, Öffnung für die Klappe, Mittelschraube hinten (Dome: rahmen_teile)."""
    x0, x1, y1 = _mulde_masse()
    p = Part('tmp', 'tmp', K.BEIGE)
    p.add(xy(rr(AX, AY, R_A, 0.0, YM), H, KL_O),
          xy(rr(IX - SAUM_LUFT, IY - SAUM_LUFT, R_I - SAUM_LUFT, 0.0, YM), H - SAUM_H, H + 0.01))
    p.cut(xy(rr(IX - SAUM_LUFT - SAUM_T, IY - SAUM_LUFT - SAUM_T, 1.0, 0.0, YM), H - SAUM_H - 1, H),
          *[Cz(x, y, H - SAUM_H - 1, H, 2 * (POST_R + 0.6)) for x, y in POST])
    p.cut(xy(rr((x1 - x0) / 2, (y1 - (AXY - RN - 0.8)) / 2, 3.0, (x0 + x1) / 2, (y1 + AXY - RN - 0.8) / 2), H - 0.5, KL_O + 1),
          B(x0 - MW - 0.3, x1 + MW + 0.3, Y_VA + 1.0, AXY, H - SAUM_H - 1, H + 0.01),     # Saum vorn frei für Klappe und Muldenwände
          B(DX - 20, DX + 20, y1 - 1, y1 + 9, KL_O - 1.5, KL_O + 1),
          *[Cz(x, y, H - 1, KL_O + 1, K.M3) for x, y in POST])
    # Mittelschraube hinten: Klotz am Saum (Druck kopfüber -> steht nach oben). Vorn: eigenes Klötzchen (mulde_teile)
    zh = MITTE_Z['hinten']
    p.add(B(MITTE_X - 5, MITTE_X + 5, Y_HI - SAUM_LUFT - 8.0, Y_HI - SAUM_LUFT, zh - 5.4, H + 0.01))
    p.cut(Cy(MITTE_X, Y_HI - SAUM_LUFT - 7.0, Y_HI + 1, zh, K.M3_SELF))
    return p


def mulde_teile():
    """Display-Mulde (Boden aufs Bett, ohne Stützen) und Klötzchen der vorderen Mittelschraube."""
    b0, b1 = _mulde_z()
    x0, x1, y1 = _mulde_masse()
    m = Part('p2Mulde', 'Display-Mulde (an die Rahmenplatte geschraubt, 6 x M3 x 8 von unten)', K.BEIGE)
    m.add(B(x0 - MW, x1 + MW, M_Y0, y1 + MW, b0, b1),
          B(x0 - MW, x0, M_Y0, y1 + MW, b0, MU_O), B(x1, x1 + MW, M_Y0, y1 + MW, b0, MU_O),
          B(x0 - MW, x1 + MW, y1, y1 + MW, b0, MU_O),
          *[B(DX + o - SCH_B / 2 - 1, DX + o + SCH_B / 2 + 1, M_Y0, AXY - SCH_S / 2, b0, AXZ - RN - 0.5) for o in SCH_X])
    for o in (-20.0, 20.0):                                    # Auflagen der Klappe hinten, mit 45° darunter
        m.add(_keil((DX + o, y1 + 0.01), (0.0, -1.0), y1 + 0.01 - (KL_Y1 - 4), KL_U - 3, KL_U, 24.0))
    for w, o in _ohren():
        m.add(_keil(w, o, MU_OHR_A, MU_DOM_U - MU_OHR_T, MU_DOM_U, MU_OHR_B))
    loch = [(w[0] + o[0] * MU_DOM_C, w[1] + o[1] * MU_DOM_C) for w, o in _ohren()]
    m.cut(B(DX + 70, x1 - 1, M_Y0 + 1, AXY + 14, b0 - 1, b1 + 1),
          *[B(DX + o - SCH_B / 2 - 0.5, DX + o + SCH_B / 2 + 0.5, AXY - SCH_S / 2 - 0.3, AXY + SCH_S / 2 + 0.3, b0 - 1, b1 + 1) for o in SCH_X],
          *[Cy(DX + o + dx, M_Y0 - 1, AXY, AXZ - SCH_L / 2 - 2, 2.6) for o in SCH_X for dx in (-8, 8)],
          *[Cz(x, y, b0 - 1, MU_DOM_U + 1, K.M3) for x, y in loch],
          *[Cz(x, y, b0 - 1, MU_DOM_U - MU_OHR_T, 6.5) for x, y in loch],          # Platz für den Schraubenkopf
          *[Cz(x, M_Y0 + 4.0, b0 - 1, b1 + 1, K.M3) for x in MU_KLOTZ_S])
    zv = MITTE_Z['vorn']
    k = Part('p2MuldeKlotz', 'Klötzchen Mittelschraube vorn (unter die Mulde, 2 x M3 x 10 von oben)', K.BEIGE)
    k.add(B(MU_KLOTZ[0], MU_KLOTZ[1], M_Y0, M_Y0 + 8.0, zv - 3.35, b0))
    k.cut(Cy(MITTE_X, M_Y0 - 1, M_Y0 + 7.0, zv, K.M3_SELF),
          *[Cz(x, M_Y0 + 4.0, b0 - 6.0, b0 + 1, K.M3_SELF) for x in MU_KLOTZ_S])
    return [m, k]


def rahmen_teile():
    """Deckel-Rahmen in 2 Teilen (Mulde siehe mulde_teile): links bis X 60 mit Lasche 12 unter dem rechten Teil
    (3 x M3 x 8 selbstschneidend), rechts flach. Beide an die Ecksäulen (M3 x 16). Druck: Oberseite aufs Bett."""
    voll = _rahmen_voll()
    gross = lambda x0, x1: B(x0, x1, Y_VA - 10, Y_HA + 10, H - 40, KL_O + 10)
    ys = (-120.0, -50.0, 20.0)
    L = Part('p2RahmenL', 'Deckel-Rahmen links (Mulde eigenes Teil, Druck 1 von 2)', K.BEIGE)
    L.stages = [[k, list(ops)] for k, ops in voll.stages]
    L.cut(gross(RAHMEN_NAHT, AX + 20))
    L.add(B(RAHMEN_NAHT - 3.0, RAHMEN_NAHT + 12.0, Y_VI + 0.6, Y_HI - 0.6, H - 3.0, H),
          B(RAHMEN_NAHT - 3.0, RAHMEN_NAHT, Y_VI + 0.6, Y_HI - 0.6, H - 0.01, H + 1.0))       # mit der Platte verbunden
    L.cut(*[Cz(RAHMEN_NAHT + 6.0, y, H - 3.5, H + 0.01, K.M3_SELF) for y in ys])
    dome = [(w[0] + o[0] * MU_DOM_C, w[1] + o[1] * MU_DOM_C) for w, o in _ohren()]     # nur links (rechts gedruckt)
    L.add(*[Cz(x, y, MU_DOM_U, H + 0.01, MU_DOM_D) for x, y in dome])
    L.cut(*[Cz(x, y, MU_DOM_U - 0.01, MU_DOM_U + INS_T + 1.5, INS_D) for x, y in dome])
    R_ = Part('p2RahmenR', 'Deckel-Rahmen rechts (Druck 2 von 2)', K.BEIGE)
    R_.stages = [[k, list(ops)] for k, ops in voll.stages]
    R_.cut(gross(-AX - 20, RAHMEN_NAHT), B(RAHMEN_NAHT - 1, RAHMEN_NAHT + 12.3, Y_VA - 1, Y_HA + 1, H - 5, H))
    R_.cut(*[Cz(RAHMEN_NAHT + 6.0, y, H - 1, KL_O + 1, K.M3) for y in ys])
    return [L, R_]


def klappe():
    pv, _, _ = _display_z()
    p = Part('p2Klappe', 'Display-Klappe (Druckteil, Waveshare 7HP-CAPQLED)', (0.93, 0.90, 0.84))
    p.add(xy(rr((KL_X1 - KL_X0) / 2, (KL_Y1 - AXY) / 2, 3.0, (KL_X0 + KL_X1) / 2, (KL_Y1 + AXY) / 2), KL_U, KL_O),
          C((KL_X0 + 3, AXY, AXZ), (KL_X1 - 3, AXY, AXZ), 2 * RN))
    p.cut(B(KL_X0 - 1, KL_X1 + 1, AXY - RN - 1, AXY + RN + 1, AXZ - RN - 1, KL_U))
    g, w, hz = 0.4, 1.2, DSP.STACK_T - 1.5
    bx, by = DSP.B_GLAS / 2 + g, DSP.H_GLAS / 2 + g
    p.add(B(DX - bx + 12, DX + bx - 12, DY + by, DY + by + w, KL_U - hz, KL_U + 0.01),
          B(DX - bx + 12, DX + bx - 12, DY - by - w, DY - by, KL_U - hz, KL_U + 0.01),
          B(DX - bx - w, DX - bx, DY - by + 12, DY + by - 12, KL_U - hz, KL_U + 0.01),
          B(DX + bx, DX + bx + w, DY - by + 12, DY + by - 12, KL_U - hz, KL_U + 0.01),
          *[Cz(DX + sx * DSP.LOCH_X / 2, DY + sy * DSP.LOCH_Y / 2, pv, KL_U + 0.01, DSP.LASCHE_D) for sx in (-1, 1) for sy in (-1, 1)],
          *[B(DX + o - SCH_B / 2, DX + o + SCH_B / 2, AXY + SCH_D / 2 + 0.5, AXY + SCH_L + 1, AXZ + SCH_S / 2, KL_U + 0.01) for o in SCH_X])
    p.cut(xy(rr(DSP.B_AKTIV / 2 + 1.0, DSP.H_AKTIV / 2 + 1.0, 1.0, DX, DY), KL_U - 1, KL_O + 1),
          *[Cz(DX + sx * DSP.LOCH_X / 2, DY + sy * DSP.LOCH_Y / 2, pv - 1, KL_O - 0.8, 2.2) for sx in (-1, 1) for sy in (-1, 1)],
          *[Cz(DX + o + dx, AXY + SCH_L / 2 + 4, AXZ, KL_U - 0.6, 4.0) for o in SCH_X for dx in (-8, 8)])
    return p


def scharniere():
    out = []
    for i, o in enumerate(SCH_X):
        x0, x1 = DX + o - SCH_B / 2, DX + o + SCH_B / 2
        p = Part('p2Scharnier%d' % (i + 1), 'Reibscharnier %d (Platzhalter, Konstantmoment, gekauft)' % (i + 1), (0.55, 0.57, 0.6), printed=False)
        p.add(C((x0, AXY, AXZ), (x1, AXY, AXZ), SCH_D),
              B(x0, x1, AXY - SCH_S / 2, AXY + SCH_S / 2, AXZ - SCH_L, AXZ),
              B(x0, x1, AXY, AXY + SCH_L, AXZ - SCH_S / 2, AXZ + SCH_S / 2))
        out.append(p)
    return out


def display_teile():
    pv, ph, pb = _display_z()
    d = Part('p2Display', 'Waveshare 7HP-CAPQLED (Dummy, Dicke angenommen)', (0.12, 0.12, 0.14), printed=False)
    d.add(B(DX - DSP.B_GLAS / 2, DX + DSP.B_GLAS / 2, DY - DSP.H_GLAS / 2, DY + DSP.H_GLAS / 2, pv, KL_U),
          B(DX - DSP.B_PCB / 2, DX + DSP.B_PCB / 2, DY - DSP.H_PCB / 2, DY + DSP.H_PCB / 2, ph, pv + 0.01),
          B(DX - DSP.B_PCB / 2 + 6, DX + DSP.B_PCB / 2 - 4, DY - DSP.H_PCB / 2 + 4, DY + DSP.H_PCB / 2 - 4, pb, ph + 0.01),
          B(DX - DSP.B_PCB / 2 - DSP.TASTEN_RAND, DX - DSP.B_PCB / 2 + 0.01, DY - 30, DY + 30, ph - 4, ph + 0.01))
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = DX + sx * DSP.LOCH_X / 2, DY + sy * DSP.LOCH_Y / 2
            d.add(Cz(x, y, ph, pv, DSP.LASCHE_D), B(x - DSP.LASCHE_D / 2, x + DSP.LASCHE_D / 2, min(y, DY + sy * (DSP.H_PCB / 2 - 1)),
                                                     max(y, DY + sy * (DSP.H_PCB / 2 - 1)), ph, pv))
    d.cut(*[Cz(DX + sx * DSP.LOCH_X / 2, DY + sy * DSP.LOCH_Y / 2, ph - 1, pv + 1, DSP.LOCH_D) for sx in (-1, 1) for sy in (-1, 1)])
    st = Part('p2DisplayStecker', 'Display-Stecker HDMI / Touch-USB / Power-USB, 90° gewinkelt nach vorn', (0.3, 0.3, 0.3), printed=False)
    x0 = DX + DSP.B_PCB / 2 - 2.0
    for name, ab, by_, hz_, lx in DSP.BUCHSEN:
        y, z = DY + DSP.H_PCB / 2 - ab, ph - DSP.BUCHSE_TIEF
        st.add(B(x0, x0 + lx, y - by_ / 2, y + by_ / 2, z - hz_ / 2, z + hz_ / 2))
    return [d, st]


def klappe_teile(zustand):
    return [_auf(q, zustand) for q in [klappe()] + scharniere() + display_teile()]


# ======================= Elektronik, Strom =======================
def elektronik():
    """Pi (rechts) und Pico (links) stehend auf 5 mm Bolzen an den Seitenwänden, Bauteile nach innen (Dummies)."""
    out = []
    for g, (s, cy, cz) in PLATZ.items():
        w, h, d = PLATINE[g]
        xb = s * (IX - BOLZEN_H)
        out.append(Part('p2' + g, '%s stehend an der Seitenwand (Dummy %g x %g x %g)' % ('Raspberry Pi' if g == 'Pi' else 'BTT SKR Pico', w, h, d),
                        (0.35, 0.62, 0.45), printed=False).add(B(min(xb, xb - s * d), max(xb, xb - s * d), cy - w / 2, cy + w / 2, cz - h / 2, cz + h / 2)))
    return out


def strom():
    """Step-down stehend vorn rechts (USB oben), DC-Buchse hinten links unten, 2 WAGO vorn, je mit Freiraum."""
    x0, y0, z0 = SD
    w = Part('p2Wandler5V', 'Step-down 12 V -> 5 V stehend (%g x %g x %g)' % (STEPDOWN_L, STEPDOWN_W, STEPDOWN_H), (0.2, 0.4, 0.2), printed=False)
    w.add(B(x0, x0 + STEPDOWN_H, y0, y0 + STEPDOWN_W, z0, z0 + STEPDOWN_L))
    wf = Part('p2Wandler5VFrei', 'Freiraum Step-down (USB oben 40, Klemmen unten 15)', FREI, printed=False)
    wf.add(B(x0, x0 + STEPDOWN_H, y0, y0 + STEPDOWN_W, z0 + STEPDOWN_L - 0.01, z0 + STEPDOWN_L + SD_FREI[0]),
           B(x0 + 2, x0 + STEPDOWN_H - 2, y0 + 7, y0 + STEPDOWN_W - 7, z0 - SD_FREI[1], z0 + 0.01))
    bx, bz = DC
    j = Part('p2Buchse12V', 'DC-Buchse 12 V (Bund Ø 11 außen, Körper Ø 8 x 20, Mutter Ø 12; Schätzung)', (0.15, 0.15, 0.15), printed=False)
    j.add(Cy(bx, Y_HA, Y_HA + DC_BUND[1], bz, DC_BUND[0]), Cy(bx, Y_HI - DC_KOERPER[1], Y_HA + 0.01, bz, DC_KOERPER[0]),
          Cy(bx, Y_HI - DC_MUTTER[1], Y_HI - 0.05, bz, DC_MUTTER[0]))
    jf = Part('p2Buchse12VFrei', 'Freiraum DC-Buchse (innen Ø 18 x 30, außen Stecker Ø 14 x 45)', FREI, printed=False)
    jf.add(Cy(bx, Y_HI - DC_FREI_INNEN[1], Y_HI - DC_MUTTER[1] + 0.01, bz, DC_FREI_INNEN[0]),
           Cy(bx, Y_HA + DC_BUND[1] - 0.01, Y_HA + DC_BUND[1] + DC_FREI_AUSSEN[1], bz, DC_FREI_AUSSEN[0]))
    out = [w, wf, j, jf]
    for i, (gx, gy) in enumerate(WAGO):
        bw, bd, bh = WAGO_M
        g = Part('p2Wago%d' % (i + 1), 'WAGO 2273 (%g x %g x %g)' % WAGO_M, (0.9, 0.55, 0.2), printed=False)
        g.add(B(gx, gx + bw, gy, gy + bd, TB, TB + bh))
        gf = Part('p2Wago%dFrei' % (i + 1), 'Freiraum WAGO (Einführseite 15)', FREI, printed=False)
        gf.add(B(gx, gx + bw, gy + bd - 0.01, gy + bd + WAGO_FREI, TB + 3.0, TB + bh))
        out += [g, gf]
    return out


# ======================= QVs, Riegel, Formstücke =======================
def riegel_unten(s):
    """Wie V0, Fuß 1 dicker, mit Taschen über den Bodendomen, M3 von oben (vor dem QV montieren)."""
    c, n = s * S.QX, 'L' if s < 0 else 'R'
    p = _kopie(V0.riegel(s, False), 'p2RiegelU%s' % n, 'Riegel unten %s (Fuß auf 8 Bodendomen, M3 von oben)' % n)
    p.add(B(c - K.BOCK_HX, c + K.BOCK_HX, S.WY - K.FUSS_L, S.WY + 0.01, TB + K.FUSS_T - 0.01, TB + K.FUSS_T + FUSS_PLUS))
    pk = [(x, y) for x, y in RIEGEL_DOM if abs(x - c) < 60]
    p.cut(*[Cz(x, y, TB - 1, TB + DOM_H + 0.2, DOM_D + DOM_TASCHE) for x, y in pk],
          *[Cz(x, y, TB - 1, TB + K.FUSS_T + FUSS_PLUS + 1, K.M3) for x, y in pk])
    return p


def riegel_oben(s):
    """Wie V0 (Z 84 .. 106), aber ohne Flansch und Bodenschrauben: hält über die 2 oberen Amboss-Schrauben am QV."""
    c, n = s * S.QX, 'L' if s < 0 else 'R'
    z0, z1 = V0.RIEGEL_O, K.ZD
    p = Part('p2RiegelO%s' % n, 'Riegel oben %s (am QV verschraubt)' % n, K.HELL)
    p.add(B(c - K.BOCK_HX, c + K.BOCK_HX, S.WY, S.WY + K.BOCK_T, z0, z1))
    e = K.QV_CUT_ECKE
    p.cut(Cy(c, S.WY - 1, S.WY + K.BOCK_T + 1, S.QZ, 2 * K.QV_CUT_R),
          xz(rr(K.QV_CUT_PF[0] + e, K.QV_CUT_PF[1] + e, e, c, S.QZ), S.WY - 1, S.WY + K.BOCK_T + 1),
          *[Cy(c + x, S.WY - 1, S.WY + K.BOCK_T + 1, S.QZ + z, K.M3) for x, z in K.QV_SCHRAUBEN if z0 < S.QZ + z < z1])
    return p


def winkel_zufuhr(s, v):
    """Zufuhr-Winkel mit Reduzierung: QV-Seite nach Variante, Steigleitung immer 6/12 (Auslass Z ZU + 7 in beiden)."""
    h, n, o = v['od'] / 2, 'hi' if s < 0 else 'lo', S.OBEN
    z1 = S.ZU + 7.0
    p = Part('p2WZufuhr%s%s' % (n.capitalize(), S._tag(v)), 'Zufuhr-Winkel %s mit Reduzierung %s -> 6/12' % (n, v['name']), S.FORM)
    p.add(S.kasten_box((s * 0.5, Y_ZU - o['od'] / 2, S.ZU - h), (s * S.XI, S.TY + h, z1)),
          S.tuelle((s * S.XI, S.TY, S.ZU), (s, 0, 0), v['bl'], v['bd']),
          S.tuelle((s * S.X_KANAL, Y_ZU, z1), (0, 0, 1), o['bl'], o['bd']))
    kanaele_formstueck(p, 'WZufuhr', s, v)
    return p, (s * S.X_KANAL, Y_ZU, z1)


def formstuecke(v):
    out = []
    for s in (-1, 1):
        sp, ab = S.splitter(s, v)[0], S.winkel_ablass(s, v)[0]
        out += [kanaele_formstueck(_kopie(sp, 'p2' + sp.name[2:]), 'Splitter', s, v),
                kanaele_formstueck(_kopie(ab, 'p2' + ab.name[2:]), 'WAblass', s, v), winkel_zufuhr(s, v)[0]]
    return out


def _ohne_griff(q):
    """Hohlrad ohne Steckgriff-Kragen (Alex 02.12.: Griff war nur fürs Development). Filtert aus den Operationen des
    gemeinsamen Generators den Kragen (Ø 75,2), seine 45°-Fase, die Innenbohrung (Ø 68,8) und die Schlitze (Ø 6,2)."""
    from ihht.qv2 import G
    weg = lambda k, o: ((k == 'add' and o[0] == 'cyl' and abs(o[3] - 2 * G.KR_RA) < 1e-6) or
                        (k == 'add' and o[0] == 'cone' and abs(o[3] - G.KR_RA) < 1e-6) or
                        (k == 'cut' and o[0] == 'cyl' and (abs(o[3] - 2 * G.KR_RI) < 1e-6 or abs(o[3] - G.GR_D) < 1e-6)))
    q.stages = [[k, [o for o in ops if not weg(k, o)]] for k, ops in q.stages]
    q.stages = [st for st in q.stages if st[1]]
    q.label = 'QV-Getriebe Hohlrad 65 Zaehne innen, Modul 1 (radial M3x8, ohne Steckgriff-Kragen)'
    return q


def qv_teile():
    out = []
    for s, n in ((-1, 'L'), (1, 'R')):
        for q in qv2.teile('qv%s_' % n, s * S.QX, S.QZ, printed=False):
            if q.name.endswith('Hohlrad'):
                q = _ohne_griff(q)
            out.append(_gruppe(drehen(q, I3, (0, S.WY, 0), 'p2QV%s%s' % (n, q.name.split('_', 1)[1]), 'QV %s: %s' % (n, q.label)), 'qv' + n))
        out.append(_gruppe(riegel_unten(s), 'riegelU' + n))
        out.append(_gruppe(riegel_oben(s), 'riegelO' + n))
    return out


# ======================= Blenden =======================
def _blende(name, label, wand, u, z, aussen, innen, xs=(0.0,)):
    """Wie V0, mehrere Tüllen nebeneinander möglich (xs, lokal). aussen / innen je Tülle als Liste oder für alle gleich.
    innen False: keine Innentülle (Winkel kommt dazu)."""
    p = Part(name, label, K.GRUEN)
    p.add(xz(rr(K.BL_A / 2, K.BL_A / 2, K.BL_R), -K.BL_T, 0.0), xz(rr(K.BL_STECK / 2, K.BL_STECK / 2, K.FENSTER_R - 0.3), -0.01, K.BL_STECK_T))
    je = lambda w: list(w) if isinstance(w, (list, tuple)) else [w] * len(xs)
    cut = []
    for x, aussen, innen in zip(xs, je(aussen), je(innen)):
        ta = anschluss(aussen)
        ba = ta.bohr if hasattr(ta, 'bohr') else 2 * ta.r_innen
        p.add(*ta.koerper(x, 0.0, -K.BL_T, -1))
        if innen:
            ti = anschluss(innen)
            p.add(*ti.koerper(x, 0.0, K.BL_STECK_T, 1))
            bi = ti.bohr if hasattr(ti, 'bohr') else 2 * ti.r_innen
            gross = ba > bi
            cut += [Cy(x, -K.BL_T - (0.5 if gross else -0.5), K.BL_STECK_T + ti.laenge + 1, 0, bi),
                    Cy(x, -K.BL_T - ta.laenge - 1, -K.BL_T + (0.0 if gross else 1.0), 0, ba)]
        else:
            cut.append(Cy(x, -K.BL_T - ta.laenge - 1, -K.BL_T + 1.0, 0, ba))
    cut += [Cy(x, -K.BL_T - 1, 1, zz, K.M3) for x in (-K.BLENDE_LOCH, K.BLENDE_LOCH) for zz in (-K.BLENDE_LOCH, K.BLENDE_LOCH)]
    p.cut(*cut)
    if wand == 'hinten':
        return drehen(p, ((-1, 0, 0), (0, -1, 0), (0, 0, 1)), (u, Y_HA, z), name)
    return drehen(p, I3, (u, Y_VA, z), name)


def blenden(v):
    """Blenden einer Variante (Eingänge, Doppel-Ablass); Patient (immer 6/12) mit var None."""
    out = []
    for wand, name, u, z in PORTS:
        tag = S._tag(v)
        if name.startswith('Eingang'):
            # hinten gespiegelt: lokal x = u - X global
            p = _blende('p2BlendeEingang%s' % tag, 'Doppelblende Eingang hi (O2) + lo (CPAP 22), innen %s, lo als Winkeltülle nach oben' % v['name'],
                        wand, u, z, ('o2', 'cpap_pi'), (v['typ'], False), xs=(u - HI_X, u - LO_X))
            h = v['od'] / 2
            fx = EIN_U + K.FENSTER / 2 - 0.5                     # Steg zur Blende nur im Wandfenster
            p.add(S.kasten_box((LO_X - h, LO_WY - h, z - h), (LO_X + h, Y_HI - 0.3, LO_WZ)),
                  S.kasten_box((LO_X - h, Y_HI - 1.0, z - h), (fx, BL_Y_HI + 0.01, LO_WZ)),
                  S.tuelle((LO_X, LO_WY, LO_WZ), (0, 0, 1), v['bl'], v['bd']))
            # Kanäle (01.12.): lo durch Zapfen und Steg als Langloch (in Drucklage senkrecht, liegt im Wandfenster neben
            # der hi-Bohrung), dann Tropfenkanal waagerecht zur Winkeltülle. hi: Stufe 7,5 -> 5,2 als 45°-Kegel.
            d, o, xs = bohr(v['typ']), DRUCK_OBEN['BlendeEingang'], LO_X - 2.5
            ym = Y_HA + K.BL_T - 0.5
            p.cut(B(xs - 2.5, xs + 2.5, LO_WY, ym, EIN_BZ - 2.25, EIN_BZ + 2.25),
                  *[Cy(xs, LO_WY, ym, EIN_BZ + dz, 5.0) for dz in (-2.25, 2.25)],
                  *tropfen((LO_X, LO_WY, EIN_BZ - 2.25), (LO_X, LO_WY, LO_WZ - 2.0), d, o),
                  Cz(LO_X, LO_WY, LO_WZ - 2.0, LO_WZ + v['bl'] + 1, d),
                  ('cone', (HI_X, Y_HA + 3.5, EIN_BZ), (HI_X, Y_HA + 3.5 + (bohr(v['typ']) - bohr('o2')) / 2, EIN_BZ),
                   bohr(v['typ']) / 2, bohr('o2') / 2))
            p.var = v['name']
        elif name.startswith('Ablass'):
            p = _blende('p2BlendeAblass%s' % tag, 'Doppelblende Ablass hi + lo (innen %s, außen 8/14)' % v['name'], wand, u, z,
                        'qv14', v['typ'], xs=(-ABL_X, ABL_X))
            p.var = v['name']
        else:
            o = S.OBEN
            p = _blende('p2BlendePatient', 'Blende Ausgang Patient (CPAP 22, innen Winkeltülle 6/12 nach oben)', wand, u, z, 'cpap_pi', False)
            p.add(S.kasten_box((u - 6.0, BL_Y_VO - 0.01, z - 6.0), (u + 6.0, PAT_WY + 6.0, PAT_WZ)),
                  S.tuelle((u, PAT_WY, PAT_WZ), (0, 0, 1), o['bl'], o['bd']))
            # Kanal (01.12.): durch Zapfen in den Block (in Drucklage senkrecht), Tropfenkanal hoch zur Winkeltülle
            d, ob = bohr(o['typ']), DRUCK_OBEN['BlendePatient']
            p.cut(Cy(u, Y_VA - K.BL_T + 0.5, PAT_WY, z, d),
                  *tropfen((u, PAT_WY, z), (u, PAT_WY, PAT_WZ - 2.0), d, ob), Cz(u, PAT_WY, PAT_WZ - 2.0, PAT_WZ + o['bl'] + 1, d))
        out.append(p)
    return out


# ======================= Schläuche =======================
def wege(v):
    """(name, Punkte, R, Ø, gerade Anfang, gerade Ende, Farbe, gemeinsam). Punkte von Tüllenwurzel zu Tüllenwurzel."""
    R, od, bl = v['R'], v['od'], v['bl']
    h = od / 2
    col = ORANGE_S if v['name'] == '8x14' else BLAU_S
    o, ot = S.OBEN, V0.OCS_TUELLE
    out = []
    for s, n in ((-1, 'hi'), (1, 'lo')):
        if s < 0:                                   # hi: gerade durch die linke Gasse, sanft von Z 48 auf 60
            P = [(HI_X, BL_Y_HI, EIN_BZ), (HI_X, 34.0, EIN_BZ), (-EIN_X, 10.0, EIN_Z), (-EIN_X, S.TY + h, EIN_Z)]
        else:                                       # lo: hoch, quer hinter den QVs über die Ablass-Blende, rechts runter in die Gasse
            P = [(LO_X, LO_WY, LO_WZ), (LO_X, LO_WY, Z_QUER), (EIN_X, LO_WY, Z_QUER), (EIN_X, LO_WY, EIN_Z),
                 (EIN_X, S.TY + h, EIN_Z)]                  # nur Bögen in Achsebenen (schräge 3D-Bögen: BOOLEAN_INVALID)
        out.append(('Eingang ' + n, P, R, od, bl, bl, col, False))
        for z, nn in ((S.ZO, 'oben'), (S.ZU, 'unten')):
            out.append(('QV %s %s' % (n, nn), [(s * S.XI, S.TY, z), (s * S.XA, S.TY, z)], R, od, bl, bl, col, False))
        out.append(('Ablass ' + n, [(s * ABL_X, S.TY + h, ABL_Z), (s * ABL_X, BL_Y_HI, ABL_Z)], R, od, bl, bl, col, False))
        w = LAGE[n + '_ein'][1]
        out.append(('Steigleitung ' + n, [(s * S.X_KANAL, Y_ZU, S.ZU + 7.0), (s * S.X_KANAL, Y_ZU, Z_OBEN), (w[0], w[1], Z_OBEN), tuple(w)],
                    o['R'], o['od'], o['bl'], ot, BLAU_S, True))
        a = LAGE[n + '_aus'][1]
        out.append(('%s -> Sammler' % n, [tuple(a), (a[0], a[1], SA_Z0)], o['R'], o['od'], ot, o['bl'], BLAU_S, True))
    m = LAGE['mix_ein'][1]
    out.append(('Sammler -> Mix', [(m[0], m[1], SA_Z0), tuple(m)], o['R'], o['od'], o['bl'], ot, BLAU_S, True))
    a = LAGE['mix_aus'][1]
    out.append(('Mix -> Patient', [tuple(a), (a[0], a[1], Z_OBEN), (PAT_X, PAT_WY, Z_OBEN), (PAT_X, PAT_WY, PAT_WZ)],
                o['R'], o['od'], ot, o['bl'], BLAU_S, True))
    return out


def schlaeuche(v, nur_gemeinsam=False):
    out = []
    for name, P, R, od, s0, s1, col, gem in wege(v):
        if gem != nur_gemeinsam:
            continue
        try:
            mitte, ok = S.verrunden(P, R, s0, s1), 'R %g' % R
        except ValueError as e:
            mitte, ok = np.array(P, float), 'FEHLER %s' % e
        L = float(np.sum(np.linalg.norm(np.diff(mitte, axis=0), axis=1)))
        kenn = ''.join(c for c in name.title() if c.isalnum())
        tag = '' if gem else S._tag(v)
        p = rohr('p2Schlauch%s%s' % (kenn, tag), 'Schlauch %s (%s, %s, %.0f mm)' % (name, '8/14' if od == 14 else '6/12', ok, L), mitte, od, col)
        p.rohr, p.bogen = (mitte, od, s0, s1), (name, ok, L)
        if not gem:
            p.var = v['name']
        out.append(p)
    return out


# ======================= alles =======================
VARIANTEN_REIHE = [S.SCHLAUCH] + [w for w in S.VARIANTEN if w != S.SCHLAUCH]
ZUSTAENDE = ('zu', 'auf')
KLAPPE_ONSHAPE = 'auf'


def teile():
    t = [_gruppe(q, 'wanne') for q in wanne_haelften()]
    t += [_gruppe(q, 'deckel') for q in rahmen_teile() + mulde_teile()]
    t += [_gruppe(q, 'klappe') for z in ZUSTAENDE for q in klappe_teile(z)]
    t += [_gruppe(q, q.name.replace('Frei', '')) for q in strom()]
    t += [_gruppe(q, 'pico' if 'Pico' in q.name else 'pi') for q in elektronik()]
    t += qv_teile()
    for q in OCS_TEILE:
        t.append(_gruppe(q, 'ocs' + q.name.replace('p2OCSHalter', '').replace('p2OCS', '')))
    t.append(_gruppe(traeger(), 'traeger'))
    t.append(_gruppe(sammler(), 'sammler'))
    t += [_gruppe(q, 'rohr_' + q.bogen[0]) for q in schlaeuche(S.OBEN, nur_gemeinsam=True)]
    patient = False
    for w in VARIANTEN_REIHE:
        v = S.VARIANTEN[w]
        for q in blenden(v):
            if getattr(q, 'var', None) or not patient:
                t.append(_gruppe(q, 'blende_' + q.name.replace(S._tag(v), '')))
                patient = patient or q.name == 'p2BlendePatient'
        for q in formstuecke(v):
            q.var = w
            t.append(_gruppe(q, q.name.replace(S._tag(v), '')))
        t += [_gruppe(q, 'rohr_' + q.bogen[0]) for q in schlaeuche(v)]
    namen = [p.name for p in t]
    assert len(namen) == len(set(namen)), 'Teilnamen doppelt'
    return t


def bauen():
    return [p for p in teile() if getattr(p, 'zustand', None) in (None, KLAPPE_ONSHAPE) and not p.name.endswith('Frei')]
