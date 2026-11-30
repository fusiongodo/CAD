# Produktkasten: Schlauchgröße innen als EIN Parameter (30.11.2026). Doku: ../../produktkasten.md, "Schlauchkonzept".
#
#   SCHLAUCH = '8x14'  oder  '6x12'   (hier umstellen, oder einmalig: IHHT_SCHLAUCH=6x12 <venv>/bin/python <skript>.py)
#
# Alles Feste (QV-Lage, Riegel, Konsolen, Zwischenboden, Aufsatz, Schlauchwege) ist für den größeren Schlauch 8/14 mit
# R 28 ausgelegt und passt deshalb für beide. Der Parameter ändert nur, was den Schlauch anfasst: Tüllen der Formstücke
# (Splitter, Ablass-/Zufuhr-Winkel), Innentüllen der Blenden (Eingang, Ablass) und ob in den Steigleitungen ein
# Reduzierstück 8 -> 6 sitzt. Formstücke als Builder-Teile (teile/produktkasten.py -> Onshape). Über dem Zwischenboden ist es immer 6/12 (OCS-Tüllen 6 mm), Patientenblende innen 6/12.
# produktkasten_schlauch.py prüft bei jedem Lauf beide Varianten (Bögen, Kollisionen).
import os
import numpy as np
from . import kasten as K
from .geo import Part, B, C

VARIANTEN = {'6x12': dict(name='6x12', od=12.0, R=24.0, typ='qv', bl=12.0, bd=8.0),       # bl/bd: Tülle Länge / Ø
             '8x14': dict(name='8x14', od=14.0, R=28.0, typ='qv14', bl=14.0, bd=10.0)}  # (anschluesse.py)
SCHLAUCH = os.environ.get('IHHT_SCHLAUCH', '8x14')
assert SCHLAUCH in VARIANTEN, 'IHHT_SCHLAUCH muss 6x12 oder 8x14 sein'
OBEN = VARIANTEN['6x12']                                                # über dem Zwischenboden immer 6/12


def variante(name=None):
    return VARIANTEN[name or SCHLAUCH]


# ======================= Lage (für 8/14 ausgelegt, 6/12 nutzt dieselben Wege) =======================
QX, QZ, WY = 60.0, K.QZ, K.WY          # QV-Achsen X ±60 (V1: ±65)
TY = WY - 22.0                         # Schlauchebene vor dem QV, Y -42
ZO, ZU = QZ + 24.5, QZ - 24.5          # oberer / unterer QV-Schlauch Z 86,5 / 37,5
XI, XA = QX - 38.5, QX + 38.5          # Schlauchenden (= Tüllenwurzeln) innen ±21,5 / außen ±98,5
X_GASSE, Z_GASSE = 112.5, 60.0         # Eingangsleitung außen an der Wand
X_KANAL, Z_KANAL = 7.5, 75.0           # Ablass durch den Kanal zwischen den Riegeln
Y_HINTEN = 70.0                        # Eingangsleitung hinten quer
X_EIN = 38.0                           # Wurzel der Winkeltülle an der Eingangsblende (|X|)
Y_STEIG = -57.0                        # Steigleitungen: vor dem Ablass-Winkel (Y ≤ TY - 7 - 8), hinter der Konsole vorn
Z_RED = (84.0, 90.0)                   # Reduzierstück 8 -> 6 in der Steigleitung (nur 8/14)


# ======================= Formstücke (Konzeptkörper: voll, ohne Kanäle) =======================
FORM = (0.55, 0.55, 0.85)


def _tag(v):
    return 'V' + v['name']


def tuelle(root, richtung, L, d):
    return C(tuple(root), tuple(root[i] + L * richtung[i] for i in range(3)), d)


def kasten_box(lo, hi):
    return B(lo[0], hi[0], lo[1], hi[1], lo[2], hi[2])


def splitter(s, v=None):
    v = v or variante()
    h, n = v['od'] / 2, 'hi' if s < 0 else 'lo'
    p = Part('pkSplitter%s%s' % (n.capitalize(), _tag(v)), 'Splitter %s außen (%s)' % (n, v['name']), FORM)
    p.add(kasten_box((s * XA, TY - h, ZU - h), (s * (X_GASSE + h), TY + h, ZO + h)),
          *[tuelle((s * XA, TY, z), (-s, 0, 0), v['bl'], v['bd']) for z in (ZO, ZU)],
          tuelle((s * X_GASSE, TY + h, Z_GASSE), (0, 1, 0), v['bl'], v['bd']))
    return p, (s * X_GASSE, TY + h, Z_GASSE)


def winkel_ablass(s, v=None):
    v = v or variante()
    h, n = v['od'] / 2, 'hi' if s < 0 else 'lo'
    p = Part('pkWAblass%s%s' % (n.capitalize(), _tag(v)), 'Ablass-Winkel %s innen (%s)' % (n, v['name']), FORM)
    p.add(kasten_box((s * 0.5, TY - h, Z_KANAL - h), (s * XI, TY + h, ZO + h)),
          tuelle((s * XI, TY, ZO), (s, 0, 0), v['bl'], v['bd']), tuelle((s * X_KANAL, TY + h, Z_KANAL), (0, 1, 0), v['bl'], v['bd']))
    return p, (s * X_KANAL, TY + h, Z_KANAL)


def winkel_zufuhr(s, v=None):
    v = v or variante()
    h, n = v['od'] / 2, 'hi' if s < 0 else 'lo'
    p = Part('pkWZufuhr%s%s' % (n.capitalize(), _tag(v)), 'Zufuhr-Winkel %s innen (%s)' % (n, v['name']), FORM)
    p.add(kasten_box((s * 0.5, Y_STEIG - h, ZU - h), (s * XI, TY + h, ZU + h)),
          tuelle((s * XI, TY, ZU), (s, 0, 0), v['bl'], v['bd']), tuelle((s * X_KANAL, Y_STEIG, ZU + h), (0, 0, 1), v['bl'], v['bd']))
    return p, (s * X_KANAL, Y_STEIG, ZU + h)


def reduzierstueck(s):
    """Nur bei 8/14: unten 8/14, oben 6/12, Bund Ø 14 auf Z 84..90."""
    x, g, n = s * X_KANAL, VARIANTEN['8x14'], 'hi' if s < 0 else 'lo'
    p = Part('pkReduzierer%s' % n.capitalize(), 'Reduzierstück 8/14 -> 6/12 %s' % n, FORM)
    p.add(C((x, Y_STEIG, Z_RED[0]), (x, Y_STEIG, Z_RED[1]), 14.0),
          tuelle((x, Y_STEIG, Z_RED[0]), (0, 0, -1), g['bl'], g['bd']), tuelle((x, Y_STEIG, Z_RED[1]), (0, 0, 1), OBEN['bl'], OBEN['bd']))
    return p


def formstuecke(v=None):
    """Alle Formstücke einer Variante als Builder-Teile."""
    v = v or variante()
    out = []
    for s in (-1, 1):
        out += [splitter(s, v)[0], winkel_ablass(s, v)[0], winkel_zufuhr(s, v)[0]]
        if v['name'] == '8x14':
            out.append(reduzierstueck(s))
    return out


# ======================= Schlauchverlauf: Polylinie mit Bögen =======================
def _u(v):
    return v / np.linalg.norm(v)


def verrunden(P, R, s0=0.0, s1=0.0, grad=6.0):
    """Ecken der Polylinie P mit Radius R ausrunden. s0/s1: gerade Länge an den Enden (Tülle). ValueError, wenn ein
    Stück zu kurz ist."""
    import math
    P = [np.array(p, float) for p in P]
    n = len(P)
    t = [0.0] * n
    for i in range(1, n - 1):
        u, w = _u(P[i - 1] - P[i]), _u(P[i + 1] - P[i])
        th = math.acos(float(np.clip(np.dot(u, w), -1, 1)))
        t[i] = 0.0 if math.pi - th < 1e-4 else R * math.tan((math.pi - th) / 2)
    for i in range(n - 1):
        L = np.linalg.norm(P[i + 1] - P[i])
        need = t[i] + t[i + 1] + (s0 if i == 0 else 0) + (s1 if i == n - 2 else 0)
        if need > L + 1e-6:
            raise ValueError('Stück %d zu kurz: %.1f < %.1f' % (i, L, need))
    pts = [P[0]]
    for i in range(1, n - 1):
        if t[i] == 0:
            pts.append(P[i]); continue
        u, w = _u(P[i - 1] - P[i]), _u(P[i + 1] - P[i])
        th = math.acos(float(np.clip(np.dot(u, w), -1, 1)))
        Cm = P[i] + _u(u + w) * (R / math.sin(th / 2))
        a, b = P[i] + u * t[i] - Cm, P[i] + w * t[i] - Cm
        phi = math.pi - th
        k = max(2, int(math.ceil(math.degrees(phi) / grad)))
        for j in range(k + 1):
            f = j / k
            pts.append(Cm + (math.sin((1 - f) * phi) * a + math.sin(f * phi) * b) / math.sin(phi))
    pts.append(P[-1])
    out = [pts[0]]
    for p in pts[1:]:
        if np.linalg.norm(p - out[-1]) > 1e-6:
            out.append(p)
    return np.array(out)


def kuerzen(P, a, b):
    """Mittellinie ab Bogenlänge a bis (Gesamt - b)."""
    d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
    L = d[-1]

    def at(s):
        i = min(np.searchsorted(d, s, side='right') - 1, len(P) - 2)
        f = (s - d[i]) / (d[i + 1] - d[i])
        return P[i] + f * (P[i + 1] - P[i])
    inner = [P[i] for i in range(len(P)) if a < d[i] < L - b]
    return np.array([at(a)] + inner + [at(L - b)])
