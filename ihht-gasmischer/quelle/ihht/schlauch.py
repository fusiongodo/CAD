# Produktkasten: Schlauchgröße innen als EIN Parameter (30.11.2026). Doku: ../../produktkasten.md, "Schlauchkonzept".
#
#   SCHLAUCH = '8x14'  oder  '6x12'   (hier umstellen, oder einmalig: IHHT_SCHLAUCH=6x12 <venv>/bin/python <skript>.py)
#
# Alles Feste (QV-Lage, Riegel, Konsolen, Zwischenboden, Aufsatz, Schlauchwege) ist für den größeren Schlauch 8/14 mit
# R 28 ausgelegt und passt deshalb für beide. Der Parameter ändert nur, was den Schlauch anfasst: Tüllen der Formstücke
# (Splitter, Ablass-/Zufuhr-Winkel), Innentüllen der Blenden (Eingang, Ablass) und ob in den Steigleitungen ein
# Reduzierstück 8 -> 6 sitzt. Über dem Zwischenboden ist es immer 6/12 (OCS-Tüllen 6 mm), Patientenblende innen 6/12.
# produktkasten_schlauch.py prüft bei jedem Lauf beide Varianten (Bögen, Kollisionen).
import os
import numpy as np
from . import kasten as K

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
def tuelle(root, richtung, L, d):
    root = np.array(root, float)
    return K.cyl(d, root, root + L * np.array(richtung, float), 32)


def kasten_box(lo, hi):
    return K.box(min(lo[0], hi[0]), max(lo[0], hi[0]), min(lo[1], hi[1]), max(lo[1], hi[1]), min(lo[2], hi[2]), max(lo[2], hi[2]))


def splitter(s, v=None):
    v = v or variante()
    h = v['od'] / 2
    body = kasten_box((s * XA, TY - h, ZU - h), (s * (X_GASSE + h), TY + h, ZO + h))
    t = [tuelle((s * XA, TY, z), (-s, 0, 0), v['bl'], v['bd']) for z in (ZO, ZU)]
    t.append(tuelle((s * X_GASSE, TY + h, Z_GASSE), (0, 1, 0), v['bl'], v['bd']))
    return K.U([body] + t), (s * X_GASSE, TY + h, Z_GASSE)


def winkel_ablass(s, v=None):
    v = v or variante()
    h = v['od'] / 2
    body = kasten_box((s * 0.5, TY - h, Z_KANAL - h), (s * XI, TY + h, ZO + h))
    t = [tuelle((s * XI, TY, ZO), (s, 0, 0), v['bl'], v['bd']), tuelle((s * X_KANAL, TY + h, Z_KANAL), (0, 1, 0), v['bl'], v['bd'])]
    return K.U([body] + t), (s * X_KANAL, TY + h, Z_KANAL)


def winkel_zufuhr(s, v=None):
    v = v or variante()
    h = v['od'] / 2
    body = kasten_box((s * 0.5, Y_STEIG - h, ZU - h), (s * XI, TY + h, ZU + h))
    t = [tuelle((s * XI, TY, ZU), (s, 0, 0), v['bl'], v['bd']), tuelle((s * X_KANAL, Y_STEIG, ZU + h), (0, 0, 1), v['bl'], v['bd'])]
    return K.U([body] + t), (s * X_KANAL, Y_STEIG, ZU + h)


def reduzierstueck(s):
    """Nur bei 8/14: unten 8/14, oben 6/12, Bund Ø 14 auf Z 84..90."""
    x, g = s * X_KANAL, VARIANTEN['8x14']
    return K.U([K.cyl(14.0, [x, Y_STEIG, Z_RED[0]], [x, Y_STEIG, Z_RED[1]], 32),
                tuelle((x, Y_STEIG, Z_RED[0]), (0, 0, -1), g['bl'], g['bd']),
                tuelle((x, Y_STEIG, Z_RED[1]), (0, 0, 1), OBEN['bl'], OBEN['bd'])])


def formstuecke(v=None):
    """Alle Formstücke einer Variante: (name, netz)."""
    v = v or variante()
    out = []
    for s, n in ((-1, 'hi'), (1, 'lo')):
        out += [('Splitter ' + n, splitter(s, v)[0]), ('Ablass-Winkel ' + n, winkel_ablass(s, v)[0]),
                ('Zufuhr-Winkel ' + n, winkel_zufuhr(s, v)[0])]
        if v['name'] == '8x14':
            out.append(('Reduzierstück ' + n, reduzierstueck(s)))
    return out


def blenden(v=None):
    """Blenden im Konzept: (name, netz, Tüllenwurzel innen, Richtung). Eingang mit Winkeltülle zur Gasse, Ablass innen
    wie der Schlauch, Patient innen 6/12."""
    v = v or variante()
    out = []
    y_in = K.AY - K.BL_STECK_T                                         # Zapfen-Innenseite hinten, Y 80,3
    for wand, name, u, z, art, aussen in K.ANSCHLUSS:
        if art != 'fenster':
            continue
        if name.startswith('Eingang'):
            s = -1 if u < 0 else 1
            m = K.transform(K.blende_lokal(aussen, False), *K.blende_lage(wand, u, z))
            h = v['od'] / 2
            body = kasten_box((u - s * h, Y_HINTEN - h, z - h), (s * X_EIN, y_in + 0.01, z + h))
            m = K.U([m, body, tuelle((s * X_EIN, Y_HINTEN, z), (s, 0, 0), v['bl'], v['bd'])])
            out.append((name, m, (s * X_EIN, Y_HINTEN, z), (s, 0, 0)))
        else:
            innen = OBEN['typ'] if wand == 'vorn' else v['typ']
            m = K.transform(K.blende_lokal(aussen, innen), *K.blende_lage(wand, u, z))
            y = -y_in if wand == 'vorn' else y_in
            out.append((name, m, (u, y, z), (0, 1 if wand == 'vorn' else -1, 0)))
    return out
