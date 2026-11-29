"""Scan-Base v1 fuer den Creality CR-Scan Raptor (Blaulaser-Modus mit Markern).

Teile (alle in Gebrauchslage = Drucklage, ohne Stuetzen):
  base      100 x 100 mm, Stufenpyramide (Ringe auf z=8 / 18 / Plateau 28) mit Saeule 14x14, Vierkantzapfen 8x8 oben
  kopf_a    Keilklemme: feste Backe + schraege Wand (20 Grad), Teil steht auf dem Boden des Kopfs
  keil      Keil zu kopf_a (Spitze 2 mm, 20 Grad) -> Teildicke 0,5 ... 7,8 mm
  kopf_b    Platte fuer die Federklemme mit 2 Stiften
  klammer   Federklemme (Festkoerpergelenk), steckt auf den Stiften von kopf_b, Teildicke 0,5 ... 5 mm
Masse in mm. Koordinaten: Saeule/Kopfmitte bei x=y=0.
"""
import math
import cadquery as cq

# ---------- Base ----------
B_W = 100.0          # Grundflaeche
Z1, Z2, Z3 = 8.0, 18.0, 28.0        # Hoehen: aeusserer Ring, mittlerer Ring, Plateau
R1_IN = 76.0         # Ende aeusserer Ring (Breite 12)
R2_OUT, R2_IN = 60.0, 40.0          # mittlerer Ring (Breite 10)
PLAT = 24.0          # Plateau
POST, POST_H = 14.0, 25.0
PEG, PEG_H = 8.0, 6.5
FIT = 0.25           # Spiel je Seite Zapfen/Buchse
SOCK, SOCK_D = PEG + 2 * FIT, 7.0

# ---------- Koepfe ----------
HEAD_T = 10.0        # Dicke Kopfplatte (Boden fuer das Teil)
JAW_H = 4.0          # Backenhoehe = gegriffener Teil des Teils
KEIL_WINKEL = 20.0
TAN = math.tan(math.radians(KEIL_WINKEL))
FACE_X = -4.0        # feste Backe (Anlageflaeche)
WALL_X0 = 4.0        # schraege Wand bei y=0
KEIL_SPITZE, KEIL_L = 2.0, 32.0

# Federklemme
ARM_W, ARM_GAP, CLIP_T = 8.0, 10.0, 5.0
X_JAW0, X_JAW1 = -16.0, -8.0
X_HINGE, HINGE_W = 13.0, 1.2
X_END = 38.0
REST_GAP = 0.3
PIN_D, PIN_H, HOLE_D = 3.0, 4.0, 3.5
PINS = [(0.0, ARM_GAP / 2 + ARM_W / 2), (16.0, ARM_GAP / 2 + ARM_W / 2)]


def box(x0, x1, y0, y1, z0, z1):
    return cq.Workplane("XY").box(x1 - x0, y1 - y0, z1 - z0, centered=False).translate((x0, y0, z0))


def base():
    b = cq.Workplane("XY").rect(B_W, B_W).extrude(Z1).edges("|Z").fillet(4)
    f1 = cq.Workplane("XY").workplane(offset=Z1).rect(R1_IN, R1_IN).workplane(offset=Z2 - Z1).rect(R2_OUT, R2_OUT).loft()
    m1 = cq.Workplane("XY").workplane(offset=Z1).rect(R2_OUT, R2_OUT).extrude(Z2 - Z1)
    f2 = cq.Workplane("XY").workplane(offset=Z2).rect(R2_IN, R2_IN).workplane(offset=Z3 - Z2).rect(PLAT, PLAT).loft()
    post = cq.Workplane("XY").workplane(offset=Z3 - 1).rect(POST, POST).extrude(POST_H + 1)
    peg = (cq.Workplane("XY").workplane(offset=Z3 + POST_H).rect(PEG, PEG).extrude(PEG_H)
           .faces(">Z").edges().chamfer(0.6))
    s = b.union(f1).union(m1).union(f2).union(post).union(peg)
    return s.faces("<Z").edges().chamfer(0.5)


def head_plate(wx0, wx1):
    p = box(wx0, wx1, -15, 15, 0, HEAD_T)
    sock = box(-SOCK / 2, SOCK / 2, -SOCK / 2, SOCK / 2, 0, SOCK_D)
    return p.cut(sock)


def wall_x(y):
    return WALL_X0 + y * TAN


def kopf_a():
    p = head_plate(-16, 16)
    jaw = box(-16, FACE_X, -15, 15, HEAD_T - 0.5, HEAD_T + JAW_H)
    wall = (cq.Workplane("XY").workplane(offset=HEAD_T - 0.5)
            .polyline([(wall_x(-15), -15), (16, -15), (16, 15), (wall_x(15), 15)]).close()
            .extrude(JAW_H + 0.5))
    return p.union(jaw).union(wall)


def keil():
    tail = KEIL_SPITZE + KEIL_L * TAN
    w = cq.Workplane("XY").polyline([(0, 0), (KEIL_SPITZE, 0), (tail, KEIL_L), (0, KEIL_L)]).close().extrude(JAW_H)
    # Griffmulde am breiten Ende
    return w.cut(cq.Workplane("XY").center(tail / 2, KEIL_L + 3).circle(4.5).extrude(JAW_H))


def kopf_b():
    p = head_plate(-20, 20)
    for x, y in PINS:
        p = p.union(cq.Workplane("XY").workplane(offset=HEAD_T - 0.5).center(x, y).circle(PIN_D / 2).extrude(PIN_H + 0.5)
                    .faces(">Z").edges().chamfer(0.4))
    return p


def klammer():
    yA0, yA1 = ARM_GAP / 2, ARM_GAP / 2 + ARM_W
    armA = box(X_JAW0, X_END, yA0, yA1, 0, CLIP_T)
    armB = box(X_JAW0, X_END, -yA1, -yA0, 0, CLIP_T)
    hinge = box(X_HINGE - HINGE_W / 2, X_HINGE + HINGE_W / 2, -yA0 - 0.5, yA0 + 0.5, 0, CLIP_T)
    nA = box(X_JAW0, X_JAW1, REST_GAP / 2, yA0 + 0.5, 0, CLIP_T)
    nB = box(X_JAW0, X_JAW1, -yA0 - 0.5, -REST_GAP / 2, 0, CLIP_T)
    c = armA.union(armB).union(hinge).union(nA).union(nB)
    for x, y in PINS:
        c = c.cut(cq.Workplane("XY").center(x, y).circle(HOLE_D / 2).extrude(CLIP_T))
    # Griffrillen an den Griffenden
    for x in (30.0, 33.0, 36.0):
        for s in (1, -1):
            c = c.cut(box(x - 0.6, x + 0.6, s * yA1 - 0.8 if s > 0 else -yA1, s * yA1 if s > 0 else -yA1 + 0.8, 0, CLIP_T))
    return c


PARTS = {"base": base, "kopf_a": kopf_a, "keil": keil, "kopf_b": kopf_b, "klammer": klammer}
