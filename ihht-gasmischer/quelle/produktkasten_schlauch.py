"""Produktkasten V1, Schlauchkonzept (30.11.2026): das Innenleben mit verlegten Schläuchen, Variante 6 x 12 und 8 x 14.

Grundlage ist die gedruckte V1-Wanne (Fenster und Raster bleiben). Alles andere ist Konzept und noch nicht druckfertig:
Formstücke, Riegel, Zwischenboden, Aufsatz. Die V1-Druckdateien (produktkasten_innen_3mf.py) bleiben unverändert.

Warum sich das Innenleben ändert (Befund beim Verlegen):
- Bogen R = 2 x Außen-Ø: 6/12 R 24, 8/14 R 28. Am Außenende der QVs (V1: X ±65) bleiben nur 18 mm bis zur Wand, und
  hinter dem QV sperren Bock und QV-Rahmenplatte den Weg nach hinten. Ein Schlauch kommt nur außen an der Wand
  (Gasse) oder in der Mitte zwischen den Ventilen (Kanal) vorbei.
- Deshalb QVs auf X ±60: außen eine Gasse X ±(105,5..119,5), innen ein Kanal |X| < 14,5 für zwei Schläuche 8/14.
  Bock wird zu zwei Riegeln (unten mit Fuß, oben am Zwischenboden), dazwischen frei für Gasse und Kanal.
- Gasweg je Seite (hi links, lo rechts):
  Eingang hinten -> Winkeltülle an der Blende -> hinten quer -> Gasse nach vorn -> Splitter am Außenende -> beide
  QV-Schläuche -> Innenende: oben Ablass-Winkel -> Kanal nach hinten -> Ablass-Blende; unten Zufuhr-Winkel -> Steigleitung
  vorn in der Mitte durch den Zwischenboden -> OCS.
- Oben ist alles 6/12: die OCS-Tüllen sind 6 mm. Für 8/14 sitzt in jeder Steigleitung unter dem Zwischenboden ein
  Reduzierstück 8 -> 6. Mit Reduzierstücken an jeder OCS-Tülle (je ~25 mm gerade) und R 28 passt die obere Etage nicht.
- Obere Etage: OCS hi und lo gedreht (Einlass vorn, wo die Steigleitungen ankommen), T-Stück in der Mitte, OCS Mix
  hinten quer, Patientenschlauch gerade nach vorn. Pi und Pico passen daneben nicht mehr hin -> Elektronik-Aufsatz
  47 hoch zwischen Wanne und Deckel (eigener Boden mit Raster 10).

<venv>/bin/python produktkasten_schlauch.py -> ../ansicht/produktkasten_schlauch.html
"""
import json, math, os, sys
import numpy as np
import trimesh
from shapely.geometry import box as sbox, Point, Polygon
from shapely.ops import unary_union
from ihht import kasten as K, qv2, netz
from ihht.anschluesse import anschluss
from ihht.netz import mk
from ihht.wand import WT as WAND_T, OCS_HI, OCS_LO, OCS_MIX, OH, TR_MOUNT, TR_POS

HERE = os.path.dirname(os.path.abspath(__file__))

# ======================= Schlauchvarianten =======================
VAR = {'6x12': dict(od=12.0, R=24.0, typ='qv', bl=12.0, bd=8.0),       # bl/bd: Tülle Länge / Ø (anschluesse.py)
       '8x14': dict(od=14.0, R=28.0, typ='qv14', bl=14.0, bd=10.0)}
OBEN = VAR['6x12']                                                     # über dem Zwischenboden immer 6/12
OCS_TUELLE = 8.0                                                       # Schlauch ganz über die OCS-Tülle (hi 7,5 lang)

# ======================= Lage (für 8/14 ausgelegt, 6/12 nutzt dieselben Wege) =======================
QX, QZ, WY = 60.0, K.QZ, K.WY          # QV-Achsen X ±60 (V1: ±65)
TY = WY - 22.0                         # Schlauchebene vor dem QV, Y -42
ZO, ZU = QZ + 24.5, QZ - 24.5          # oberer / unterer QV-Schlauch Z 86,5 / 37,5
XI, XA = QX - 38.5, QX + 38.5          # Schlauchenden (= Tüllenwurzeln) innen ±21,5 / außen ±98,5
X_GASSE, Z_GASSE = 112.5, 60.0         # Eingangsleitung außen an der Wand
X_KANAL, Z_KANAL = 7.5, 75.0           # Ablass durch den Kanal zwischen den Riegeln
Y_HINTEN = 70.0                        # Eingangsleitung hinten quer
X_EIN = 38.0                           # Wurzel der Winkeltülle an der Eingangsblende (|X|)
Z_RED = (84.0, 90.0)                   # Reduzierstück 8 -> 6 in der Steigleitung (nur 8/14)
RIEGEL_U, RIEGEL_O = 40.0, 84.0        # unterer Riegel bis Z 40, oberer ab Z 84 (bis Unterseite Zwischenboden)
KONSOLEN = [('rechts', 5.0), ('rechts', 45.0), ('links', 5.0), ('links', 45.0), ('vorn', 5.0), ('hinten', 5.0)]

# Aufsatz (Elektronik-Etage) zwischen Wanne und Deckel
ZE0, ZE_T, ZE_H = K.H, 3.0, 47.0
ZE1 = ZE0 + ZE_H

BLAU = (0.45, 0.68, 0.92)
ORANGE_S = (0.95, 0.62, 0.25)
FORM = (0.55, 0.55, 0.85)


# ======================= Schlauch: Polylinie mit Bögen, Netz =======================
def _u(v):
    return v / np.linalg.norm(v)


def verrunden(P, R, s0=0.0, s1=0.0, grad=6.0):
    """Ecken der Polylinie P mit Radius R ausrunden. s0/s1: gerade Länge an den Enden (Tülle). Fehler, wenn ein Stück
    zu kurz ist."""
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
        C = P[i] + _u(u + w) * (R / math.sin(th / 2))
        a, b = P[i] + u * t[i] - C, P[i] + w * t[i] - C
        phi = math.pi - th
        k = max(2, int(math.ceil(math.degrees(phi) / grad)))
        for j in range(k + 1):
            f = j / k
            pts.append(C + (math.sin((1 - f) * phi) * a + math.sin(f * phi) * b) / math.sin(phi))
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


def _rod(v, k, a):
    return v * math.cos(a) + np.cross(k, v) * math.sin(a) + k * np.dot(k, v) * (1 - math.cos(a))


def rohr_netz(P, d, n=20):
    P = np.asarray(P, float)
    m = len(P)
    T = []
    for i in range(m):
        if i == 0:
            t = P[1] - P[0]
        elif i == m - 1:
            t = P[-1] - P[-2]
        else:
            t = _u(P[i + 1] - P[i]) + _u(P[i] - P[i - 1])
        T.append(_u(t))
    a = np.array([0, 0, 1.0]) if abs(T[0][2]) < 0.9 else np.array([1.0, 0, 0])
    N = _u(np.cross(T[0], a))
    ang = np.linspace(0, 2 * np.pi, n, endpoint=False)
    rings = []
    for i in range(m):
        if i > 0:
            v = np.cross(T[i - 1], T[i]); s = np.linalg.norm(v)
            if s > 1e-9:
                N = _rod(N, v / s, math.atan2(s, float(np.dot(T[i - 1], T[i]))))
            N = _u(N - np.dot(N, T[i]) * T[i])
        B = np.cross(T[i], N)
        rings.append(P[i] + d / 2 * (np.outer(np.cos(ang), N) + np.outer(np.sin(ang), B)))
    V = np.vstack(rings + [P[0][None], P[-1][None]])
    F = []
    for i in range(m - 1):
        for j in range(n):
            a_, b_, c_, e_ = i * n + j, i * n + (j + 1) % n, (i + 1) * n + j, (i + 1) * n + (j + 1) % n
            F += [[a_, b_, c_], [b_, e_, c_]]
    s0, s1 = m * n, m * n + 1
    for j in range(n):
        F.append([s0, (j + 1) % n, j])
        F.append([s1, (m - 1) * n + j, (m - 1) * n + (j + 1) % n])
    mesh = trimesh.Trimesh(V, F, process=True)
    if mesh.volume < 0:
        mesh.invert()
    return mesh


# ======================= Formstücke (Konzeptkörper: voll, ohne Kanäle) =======================
def tuelle(root, richtung, L, d):
    root = np.array(root, float)
    return K.cyl(d, root, root + L * np.array(richtung, float), 32)


def kasten_box(lo, hi):
    return K.box(min(lo[0], hi[0]), max(lo[0], hi[0]), min(lo[1], hi[1]), max(lo[1], hi[1]), min(lo[2], hi[2]), max(lo[2], hi[2]))


def splitter(s, v):
    h = v['od'] / 2
    body = kasten_box((s * XA, TY - h, ZU - h), (s * (X_GASSE + h), TY + h, ZO + h))
    t = [tuelle((s * XA, TY, z), (-s, 0, 0), v['bl'], v['bd']) for z in (ZO, ZU)]
    t.append(tuelle((s * X_GASSE, TY + h, Z_GASSE), (0, 1, 0), v['bl'], v['bd']))
    return K.U([body] + t), (s * X_GASSE, TY + h, Z_GASSE)


def winkel_ablass(s, v):
    h = v['od'] / 2
    body = kasten_box((s * 0.5, TY - h, Z_KANAL - h), (s * XI, TY + h, ZO + h))
    t = [tuelle((s * XI, TY, ZO), (s, 0, 0), v['bl'], v['bd']), tuelle((s * X_KANAL, TY + h, Z_KANAL), (0, 1, 0), v['bl'], v['bd'])]
    return K.U([body] + t), (s * X_KANAL, TY + h, Z_KANAL)


Y_STEIG = -57.0                        # Steigleitungen: vor dem Ablass-Winkel (Y ≤ TY - 7 - 8), hinter der Konsole vorn


def y_steig(s):
    return Y_STEIG


def winkel_zufuhr(s, v):
    h = v['od'] / 2
    ys = y_steig(s)
    body = kasten_box((s * 0.5, ys - h, ZU - h), (s * XI, TY + h, ZU + h))
    t = [tuelle((s * XI, TY, ZU), (s, 0, 0), v['bl'], v['bd']), tuelle((s * X_KANAL, ys, ZU + h), (0, 0, 1), v['bl'], v['bd'])]
    return K.U([body] + t), (s * X_KANAL, ys, ZU + h)


def reduzierstueck(s):
    ys = y_steig(s)
    x = s * X_KANAL
    return K.U([K.cyl(14.0, [x, ys, Z_RED[0]], [x, ys, Z_RED[1]], 32),
                tuelle((x, ys, Z_RED[0]), (0, 0, -1), VAR['8x14']['bl'], VAR['8x14']['bd']),
                tuelle((x, ys, Z_RED[1]), (0, 0, 1), OBEN['bl'], OBEN['bd'])])


def blende_lokal(aussen, innen):
    """Wie kasten.blende_lokal, Innentülle wählbar (innen=None: keine, für die Winkeltülle)."""
    platte = K.prism_y(K.rrect(K.BL_A / 2, K.BL_A / 2, K.BL_R), -K.BL_T, 0.0)
    zapfen = K.prism_y(K.rrect(K.BL_STECK / 2, K.BL_STECK / 2, K.FENSTER_R - 0.3), -0.01, K.BL_STECK_T)
    ta = anschluss(aussen)
    koerper = [platte, zapfen] + [mk(o) for o in ta.koerper(0.0, 0.0, -K.BL_T, -1)]
    ba = ta.bohr if hasattr(ta, 'bohr') else 2 * ta.r_innen
    cut = [K.cyl(ba, [0, -K.BL_T - ta.laenge - 1, 0], [0, -K.BL_T + 1.0, 0], 48)]
    if innen:
        ti = anschluss(innen)
        koerper += [mk(o) for o in ti.koerper(0.0, 0.0, K.BL_STECK_T, 1)]
        bi = ti.bohr
        gross = ba > bi
        cut = [K.cyl(bi, [0, -K.BL_T - (0.5 if gross else -0.5), 0], [0, K.BL_STECK_T + ti.laenge + 1, 0], 48),
               K.cyl(ba, [0, -K.BL_T - ta.laenge - 1, 0], [0, -K.BL_T + (0.0 if gross else 1.0), 0], 48)]
    cut += [K.cyl(K.M3, [x, -K.BL_T - 1, z], [x, 1, z], 24) for x in (-K.BLENDE_LOCH, K.BLENDE_LOCH) for z in (-K.BLENDE_LOCH, K.BLENDE_LOCH)]
    return K.D(K.U(koerper), cut)


def blenden(v):
    """(name, netz, Tüllenwurzel innen, Richtung). Eingang: Winkeltülle nach außen (zur Gasse)."""
    out = []
    y_in = K.AY - K.BL_STECK_T                                         # Zapfen-Innenseite hinten, Y 80,3
    for wand, name, u, z, art, aussen in K.ANSCHLUSS:
        if art != 'fenster':
            continue
        if name.startswith('Eingang'):
            s = -1 if u < 0 else 1
            m = K.transform(blende_lokal(aussen, None), *K.blende_lage(wand, u, z))
            h = v['od'] / 2
            body = kasten_box((u - s * h, Y_HINTEN - h, z - h), (s * X_EIN, y_in + 0.01, z + h))
            m = K.U([m, body, tuelle((s * X_EIN, Y_HINTEN, z), (s, 0, 0), v['bl'], v['bd'])])
            out.append((name, m, (s * X_EIN, Y_HINTEN, z), (s, 0, 0)))
        else:
            innen = OBEN['typ'] if wand == 'vorn' else v['typ']
            m = K.transform(blende_lokal(aussen, innen), *K.blende_lage(wand, u, z))
            y = -y_in if wand == 'vorn' else y_in
            out.append((name, m, (u, y, z), (0, 1 if wand == 'vorn' else -1, 0)))
    return out


# ======================= Riegel, Konsolen, Zwischenboden, Aufsatz =======================
def riegel(s, oben):
    c = s * QX
    z0, z1 = (RIEGEL_O, K.ZD) if oben else (K.TB, RIEGEL_U)
    teile = [K.box(c - K.BOCK_HX, c + K.BOCK_HX, WY, WY + K.BOCK_T, z0, z1)]
    if oben:
        teile.append(K.box(c - K.BOCK_HX, c + K.BOCK_HX, WY + K.BOCK_T - 0.01, WY + 14.0, z1 - 6.0, z1))   # Flansch unter dem Boden
    else:
        teile.append(K.box(c - K.BOCK_HX, c + K.BOCK_HX, WY - K.FUSS_L, WY + 0.01, K.TB, K.TB + K.FUSS_T))
        tri = Polygon([(WY + K.BOCK_T - 0.01, K.TB), (WY + K.BOCK_T + 30.0, K.TB), (WY + K.BOCK_T - 0.01, RIEGEL_U - 2)])
        for x0, x1 in ((c - 50.0, c - 45.5), (c + 45.5, c + 50.0)):                                  # Rippen hinten
            teile.append(K.prism_x(tri, x0, x1))
    feld = unary_union([Point(c, QZ).buffer(K.QV_CUT_R, resolution=48),
                        sbox(c - 40.0, QZ - 15.0, c + 40.0, QZ + 15.0).buffer(K.QV_CUT_ECKE, resolution=16)])
    cut = [K.prism_y(feld, WY - 1, WY + K.BOCK_T + 1)]
    cut += [K.cyl(K.M3, [c + x, WY - 1, QZ + z], [c + x, WY + K.BOCK_T + 1, QZ + z]) for x, z in K.QV_SCHRAUBEN if z0 < QZ + z < z1]
    if oben:
        cut += [K.cyl(K.M3_SELF, [c + dx, WY + 5.0, z1 - 9.0], [c + dx, WY + 5.0, z1 + 1]) for dx in (-35.0, 35.0)]
    else:
        cut += [K.cyl(K.M3_SELF, [c + dx, WY - dy, K.TB - 1], [c + dx, WY - dy, K.TB + K.FUSS_T + 1]) for dx in (-35.0, -15.0, 15.0, 35.0) for dy in (5.0, 25.0)]
    return K.D(K.U(teile), cut)


KON_DECK = [K._kon_punkt(w, v_, K.KON_DECK_U) for w, v_ in KONSOLEN]


def konsolen():
    k = K.konsole_lokal()
    return [K.transform(k, *K._kon_lage(w, v_)) for w, v_ in KONSOLEN]


def boden_raster(cut2d, extra=()):
    weg = cut2d.buffer(3.0) if cut2d is not None else None
    return [(x, y) for x in K.ZB_RASTER_X for y in K.ZB_RASTER_Y
            if (weg is None or not weg.contains(Point(x, y)))
            and all(np.hypot(x - px, y - py) > K.POST_R + 3.5 for px, py in K.POST)
            and all(np.hypot(x - kx, y - ky) > 4.5 for kx, ky in extra)]


def zwischenboden():
    umriss = K.rrect(K.ZB_HX, K.ZB_HY, K.ZB_R).difference(unary_union([Point(x, y).buffer(K.POST_R + 0.7, resolution=24) for x, y in K.POST]))
    ys = (y_steig(-1) + y_steig(1)) / 2
    luecken = unary_union([K.rrect(16.0, 8.5, 3.0, 0.0, ys)]                                   # Steigleitungen
                          + [sbox(s * 85.0 - 9.0, 15.0, s * 85.0 + 9.0, K.IY + 5) for s in (-1, 1)])   # Ablass vor der Blende
    umriss = umriss.difference(luecken)
    m = K.extr(umriss, K.ZD, K.ZT)
    cut = [K.cyl(K.M3, [x, y, K.ZD - 1], [x, y, K.ZT + 1], 20) for x, y in boden_raster(luecken, KON_DECK) + KON_DECK]
    return K.D(m, cut)


def aufsatz():
    aussen = K.extr(K.rrect(K.AX, K.AY, K.R_AUSSEN), ZE0, ZE1)
    raum = K.extr(K.rrect(K.IX, K.IY, K.R_AUSSEN - K.T), ZE0 + ZE_T, ZE1 + 1)
    po = K.rrect(K.IX - K.FASE - K.DK_LUFT, K.IY - K.FASE - K.DK_LUFT, 1.0)
    pi = K.rrect(K.IX - K.FASE - K.DK_LUFT - K.DK_KRAGEN_T, K.IY - K.FASE - K.DK_LUFT - K.DK_KRAGEN_T, 1.0)
    kragen = po.difference(pi).difference(unary_union([Point(x, y).buffer(K.POST_R + 0.6, resolution=24) for x, y in K.POST]))
    saeulen = [K.cyl(2 * K.POST_R, [x, y, ZE0 + 1], [x, y, ZE1]) for x, y in K.POST]
    m = K.U([K.D(aussen, [raum]), K.extr(kragen, ZE0 - K.DK_KRAGEN, ZE0 + 0.01)] + saeulen)
    m = trimesh.boolean.intersection([m, K.extr(K.rrect(K.AX, K.AY, K.R_AUSSEN), ZE0 - K.DK_KRAGEN - 1, ZE1)], engine=K.ENG)
    kabel = K.rrect(30.0, 8.0, 3.0, 0.0, 55.0)
    cut = [K.cyl(K.M3, [x, y, ZE0 - 1], [x, y, ZE1 + 1], 24) for x, y in K.POST]                # M3 x 60 durch Deckel + Aufsatz in die Ecksäule
    cut += [K.cyl(K.M3, [x, y, ZE0 - 1], [x, y, ZE0 + ZE_T + 1], 20) for x, y in boden_raster(kabel)]
    cut.append(K.extr(kabel, ZE0 - 1, ZE0 + ZE_T + 1))
    return K.D(m, cut)


# ======================= Development-Wand-Teile platzieren =======================
from teile import wand_ocshalter, wand_dummies, wand_traeger
DEV = {p.name: p for p in wand_ocshalter.bauen() + wand_dummies.bauen() + wand_traeger.bauen()}
R_VORN = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]], float)
R_HINTEN = np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0]], float)


def rz(grad):
    c, s = round(math.cos(math.radians(grad))), round(math.sin(math.radians(grad)))
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]], float)


def _snap(t, s0):
    return 10.0 * round((t - (5.0 - s0)) / 10.0) + (5.0 - s0)


def ocs_setzen(key, ocs, grad, port, ziel):
    """OCS-Gruppe (Halter + Dummy) flach auf den Zwischenboden, um Z gedreht, Halterschrauben auf dem Raster.
    port: 0 Einlass, 1 Auslass soll möglichst auf ziel (x, y) liegen. Liefert Netze und Tüllen (Spitze, Wurzel, Richtung)."""
    R = rz(grad) @ R_VORN
    sch = [R @ np.array([x, 0.0, z]) for x, z in OH[key]['schrauben']]
    seite = 1.0 if ocs['tx'][1] > ocs['tx'][0] else -1.0
    ueber = abs(ocs['tx'][1] - ocs['tx'][0])
    spitze_w = [np.array([ocs['tx'][1], ocs['ty'], z]) for z in ocs['tz']]
    sp = R @ spitze_w[port]
    t = [_snap(ziel[0] - sp[0], sch[0][0]), _snap(ziel[1] - sp[1], sch[0][1])]
    for p in sch:
        for k in (0, 1):
            assert abs(((p[k] + t[k]) - 5.0) / 10.0 - round(((p[k] + t[k]) - 5.0) / 10.0)) < 1e-6, 'Schraube nicht auf dem Raster'
    off = np.array([t[0], t[1], K.ZT])
    namen = ['dwOCSHalter' + key, 'dwOCS' + key]
    netze = {n: K.transform(netz.build(DEV[n]), R, off) for n in namen}
    rich = R @ np.array([seite, 0, 0])
    tuellen = []
    for w in spitze_w:
        s_ = R @ w + off
        tuellen.append((s_, s_ - rich * ueber, rich))
    schrauben = [(p[0] + t[0], p[1] + t[1]) for p in sch]
    return netze, tuellen, schrauben


# ======================= Zusammenbau =======================
teile = {}                       # name -> (label, netz, farbe, gruppe, variante)


def add(name, label, m, col, gruppe=None, var=None):
    teile[name] = (label, m, col, gruppe or name, var)


add('wanne', 'Wanne V1 (gedruckt)', K.wanne(), K.BEIGE, 'wanne')
dk = K.deckel(); dk.apply_translation([0, 0, ZE1 - K.H])
add('deckel', 'Deckel (auf dem Aufsatz)', dk, K.BEIGE, 'deckel')
add('aufsatz', 'Elektronik-Aufsatz 47 hoch (neu)', aufsatz(), (0.80, 0.76, 0.66), 'aufsatz')
for s, n in ((-1, 'L'), (1, 'R')):
    for p in qv2.teile('qv%s_' % n, s * QX, QZ, printed=False):
        m = netz.build(p); m.apply_translation([0, WY, 0])
        add(p.name, 'QV %s: %s' % (n, p.label), m, tuple(p.col[:3]), 'qv' + n)
    add('riegelU' + n, 'Riegel unten %s (mit Fuß)' % n, riegel(s, False), K.HELL, 'riegelU' + n)
    add('riegelO' + n, 'Riegel oben %s (trägt den Zwischenboden mit)' % n, riegel(s, True), K.HELL, 'riegelO' + n)
for i, m in enumerate(konsolen()):
    add('konsole%d' % i, 'Konsole %d (%s %g)' % (i + 1, KONSOLEN[i][0], KONSOLEN[i][1]), m, K.HELL)

# --- obere Etage: OCS ---
LAGE = {}
ocs_teile = {}
for key, ocs, grad, port, ziel, name in (('Hi', OCS_HI, 180, 0, (-42.0, -57.0), 'hi'),
                                         ('Lo', OCS_LO, 180, 0, (42.0, -57.0), 'lo'),
                                         ('Mix', OCS_MIX, 90, 1, (85.0, 47.0), 'mix')):
    netze, tl, sch = ocs_setzen(key, ocs, grad, port, ziel)
    LAGE[name + '_ein'], LAGE[name + '_aus'] = tl
    for n, m in netze.items():
        add('dev_' + n, 'OCS %s: %s' % (key, DEV[n].label), m, tuple(DEV[n].col[:3]), 'ocs' + key)
    print('  OCS %-3s Einlass %s  Auslass %s  Schrauben %s' % (key, np.round(tl[0][0][:2], 1), np.round(tl[1][0][:2], 1), sch))
assert abs(LAGE['hi_ein'][0][1] - LAGE['lo_ein'][0][1]) < 1e-6

# T-Stück: links hi, unten lo, oben zum Mix
T_H = 5.0                                                            # Nabe 10: Mix-Tülle liegt nur 25,5 hinter dem T
XT, YT = LAGE['mix_ein'][0][0], 27.5                                 # Y: lo braucht ≥ 27,5 (Bogen + Tülle), Mix ≤ 28
ZS = K.ZT + 22.0                                                     # Tüllenebene oben, Z 131
t_stueck = K.U([kasten_box((XT - T_H, YT - T_H, ZS - T_H), (XT + T_H, YT + T_H, ZS + T_H)),
                K.box(XT - 4.5, XT + 4.5, YT - 4.5, YT + 4.5, K.ZT, ZS - T_H + 0.01),
                K.box(XT - 6, XT + 6, YT - 15, YT + 15, K.ZT, K.ZT + 3),
                tuelle((XT - T_H, YT, ZS), (-1, 0, 0), OBEN['bl'], OBEN['bd']),
                tuelle((XT, YT - T_H, ZS), (0, -1, 0), OBEN['bl'], OBEN['bd']),
                tuelle((XT, YT + T_H, ZS), (0, 1, 0), OBEN['bl'], OBEN['bd'])])
add('tstueck', 'T-Stück 6/12 (neu)', t_stueck, FORM, 'tstueck')

# --- Aufsatz: Pi und Pico (Träger wie an der Wand, Raster 10) ---
x_cursor = None
for g, namen, x_links, y_mitte in (('pi', ['dwTraegerPi', 'dwPi'], -105.0, 0.0), ('pico', ['dwTraegerPico', 'dwPico'], None, 0.0)):
    ms = [K.transform(netz.build(DEV[n]), R_HINTEN, [0, 0, 0]) for n in namen]
    lo = np.min([m.bounds[0] for m in ms], axis=0); hi = np.max([m.bounds[1] for m in ms], axis=0)
    xl = x_links if x_links is not None else x_cursor + 8.0
    ox = 10.0 * np.ceil((xl - lo[0]) / 10.0)
    oy = 10.0 * np.round((y_mitte - (lo[1] + hi[1]) / 2 + 21.0) / 10.0) - 21.0
    x_cursor = ox + hi[0]
    for n, m in zip(namen, ms):
        m.apply_translation([ox, oy, ZE0 + ZE_T - WAND_T])
        add('dev_' + n, 'Aufsatz: %s' % DEV[n].label, m, tuple(DEV[n].col[:3]), g)
    for x, z in TR_MOUNT:
        cx, cz = TR_POS['Pi' if g == 'pi' else 'Pico']
        px, py = -(cx + x) + ox, cz + z + oy
        assert abs((px - 5) / 10 - round((px - 5) / 10)) < 1e-6 and abs((py - 5) / 10 - round((py - 5) / 10)) < 1e-6, 'Träger nicht auf dem Raster'

add('zwischenboden', 'Zwischenboden (neu: Durchlass Steigleitungen, Ablass-Schlitze)', zwischenboden(), K.HELL, 'zwischenboden')


# ======================= Schläuche je Variante =======================
def wege(v):
    """(name, Punkte, R, Ø, gerade Anfang, gerade Ende, Farbe). Punkte von Tüllenwurzel zu Tüllenwurzel."""
    R, od, bl = v['R'], v['od'], v['bl']
    h = od / 2
    col = ORANGE_S if v is VAR['8x14'] else BLAU
    out = []
    bl_ = {n: (p, d) for n, _, p, d in blenden(v)}
    for s, n, ein in ((-1, 'hi', 'Eingang hi (O2)'), (1, 'lo', 'Eingang lo (CPAP)')):
        root_e = bl_[ein][0]
        sp_in = (s * X_GASSE, TY + h, Z_GASSE)
        out.append(('Eingang ' + n, [root_e, (s * X_GASSE, Y_HINTEN, Z_GASSE), sp_in], R, od, bl, bl, col))
        for z, nn in ((ZO, 'oben'), (ZU, 'unten')):
            out.append(('QV %s %s' % (n, nn), [(s * XI, TY, z), (s * XA, TY, z)], R, od, bl, bl, col))
        a0 = (s * X_KANAL, TY + h, Z_KANAL)
        root_a = bl_['Ablass ' + n][0]
        out.append(('Ablass ' + n, [a0, (s * X_KANAL, -14.0, Z_KANAL), (s * X_KANAL, 33.0, 84.0), (root_a[0], 33.0, root_a[2]), root_a], R, od, bl, bl, col))
        ys = y_steig(s)
        tip = LAGE[n + '_ein']
        ueber = np.linalg.norm(tip[0] - tip[1])
        vor = tuple(tip[0] + tip[2] * max(4.0, OCS_TUELLE + 2.5 - ueber))   # kurz vor der Tülle: Versatz Y -57 -> Tülle
        z0 = ZU + h
        if v is VAR['8x14']:
            out.append(('Steigleitung %s 8/14' % n, [(s * X_KANAL, ys, z0), (s * X_KANAL, ys, Z_RED[0])], R, od, bl, bl, col))
            out.append(('Steigleitung %s 6/12' % n, [(s * X_KANAL, ys, Z_RED[1]), (s * X_KANAL, ys, ZS), vor, tuple(tip[1])], OBEN['R'], OBEN['od'], OBEN['bl'], OCS_TUELLE, BLAU))
        else:
            out.append(('Steigleitung %s' % n, [(s * X_KANAL, ys, z0), (s * X_KANAL, ys, ZS), vor, tuple(tip[1])], R, od, bl, OCS_TUELLE, col))
    o = OBEN
    hr = LAGE['hi_aus'][1]
    out.append(('hi -> T', [tuple(hr), (hr[0] + 14.0, hr[1], ZS), (hr[0] + 22.0, YT, ZS), (XT - T_H, YT, ZS)], o['R'], o['od'], OCS_TUELLE, o['bl'], BLAU))
    lo_a = LAGE['lo_aus'][1]
    out.append(('lo -> T', [tuple(lo_a), (XT, lo_a[1], ZS), (XT, YT - T_H, ZS)], o['R'], o['od'], OCS_TUELLE, o['bl'], BLAU))
    out.append(('T -> Mix', [(XT, YT + T_H, ZS), tuple(LAGE['mix_ein'][1])], o['R'], o['od'], o['bl'], OCS_TUELLE, BLAU))
    mx = LAGE['mix_aus'][1]
    pat = bl_['Ausgang Patient'][0]
    out.append(('Mix -> Patient', [tuple(mx), (mx[0], mx[1] - 25.0, ZS), (pat[0], pat[1] + 45.0, pat[2]), pat], o['R'], o['od'], OCS_TUELLE, o['bl'], BLAU))
    return out


ERGEBNIS = {}
for vn, v in VAR.items():
    berichte = []
    for name, P, R, od, s0, s1, col in wege(v):
        try:
            mitte = verrunden(P, R, s0, s1)
            ok = 'R %g' % R
        except ValueError as e:
            mitte = np.array(P, float)
            ok = 'FEHLER %s' % e
        L = float(np.sum(np.linalg.norm(np.diff(mitte, axis=0), axis=1)))
        add('rohr_%s_%s' % (vn, name), 'Schlauch %s (%s, %s, %.0f mm)' % (name, '8/14' if od == 14 else '6/12', ok, L), rohr_netz(mitte, od), col, 'rohr_' + name, vn)
        teile['rohr_%s_%s' % (vn, name)] += (kuerzen(mitte, s0 + 0.3, s1 + 0.3), od)
        berichte.append((name, ok, L))
    for s, n in ((-1, 'hi'), (1, 'lo')):
        add('splitter_%s_%s' % (vn, n), 'Splitter %s außen (%s, neu)' % (n, vn), splitter(s, v)[0], FORM, 'splitter' + n, vn)
        add('wablass_%s_%s' % (vn, n), 'Ablass-Winkel %s innen (%s, neu)' % (n, vn), winkel_ablass(s, v)[0], FORM, 'wablass' + n, vn)
        add('wzufuhr_%s_%s' % (vn, n), 'Zufuhr-Winkel %s innen (%s, neu)' % (n, vn), winkel_zufuhr(s, v)[0], FORM, 'wzufuhr' + n, vn)
        if vn == '8x14':
            add('red_%s' % n, 'Reduzierstück 8/14 -> 6/12 %s (neu)' % n, reduzierstueck(s), FORM, 'red' + n, vn)
    for name, m, _, _ in blenden(v):
        add('blende_%s_%s' % (vn, name.split()[0].lower() + '_' + name.split()[-1].strip('()').lower()),
            'Blende %s (%s)' % (name, vn), m, K.GRUEN, 'blende_' + name, vn)
    ERGEBNIS[vn] = berichte


# ======================= Prüfung je Variante =======================
def pruefen(vn):
    namen = [n for n, t in teile.items() if t[4] in (None, vn)]
    fehler, hinweise = [], []
    for n in namen:
        if not teile[n][1].is_watertight:
            fehler.append('%s: Netz offen' % n)
    pruef = {}
    for n in namen:
        t = teile[n]
        if n.startswith('rohr_'):
            pruef[n] = rohr_netz(t[5], t[6]) if len(t[5]) >= 2 else None
        else:
            pruef[n] = t[1]
    ERLAUBT = {frozenset(p) for p in [('dev_dwOCSHalterHi', 'dev_dwOCSHi'), ('dev_dwOCSHalterMix', 'dev_dwOCSMix'),
                                      ('dev_dwOCSHalterLo', 'dev_dwOCSLo'), ('dev_dwTraegerPi', 'dev_dwPi'), ('dev_dwTraegerPico', 'dev_dwPico')]}
    kont = 0
    for i, a in enumerate(namen):
        for b in namen[i + 1:]:
            ga, gb = teile[a][3], teile[b][3]
            if ga == gb or frozenset((a, b)) in ERLAUBT:
                continue
            if ('QV ' in a and gb.startswith('qv')) or ('QV ' in b and ga.startswith('qv')):
                continue                                            # Schlauch im Ventil: Rolle quetscht ihn
            ma, mb = pruef[a], pruef[b]
            if ma is None or mb is None:
                continue
            lo = np.maximum(ma.bounds[0], mb.bounds[0]); hi = np.minimum(ma.bounds[1], mb.bounds[1])
            if np.any(hi - lo <= 0.01):
                continue
            kont += 1
            vol = trimesh.boolean.intersection([ma, mb], engine='manifold').volume
            if vol > 0.5:
                if 'Amboss' in a + b:
                    hinweise.append('Tülle im Amboss-Einlauf %s <-> %s: %.1f mm³' % (a, b, vol))
                else:
                    fehler.append('Kollision %s <-> %s: %.1f mm³' % (a, b, vol))
    return kont, fehler, hinweise


ok_alle = True
for vn in VAR:
    kont, fehler, hinweise = pruefen(vn)
    print('Variante %s: %d Paare geprüft' % (vn, kont))
    for name, ok, L in ERGEBNIS[vn]:
        print('  %-22s %-40s %4.0f mm' % (name, ok, L))
        ok_alle &= ok.startswith('R')
    for f in fehler:
        print('  FEHLER', f)
    for f in hinweise:
        print('  HINWEIS', f)
    ok_alle &= not fehler

# ======================= Ansicht =======================
modelle = []
for n, t in teile.items():
    label, m, col, g, var = t[:5]
    modelle.append({'name': n, 'label': label, 'col': [round(c, 3) for c in col], 'var': var,
                    'v': np.round(m.vertices, 1).ravel().tolist(), 'f': m.faces.ravel().tolist()})
tpl = open(os.path.join(HERE, 'produktkasten_schlauch.tpl.html')).read()
html = tpl.replace('/*MODELS*/[]', json.dumps(modelle, separators=(',', ':')))
out = os.path.join(HERE, '..', 'ansicht', 'produktkasten_schlauch.html')
open(out, 'w').write(html)
print('Ansicht', out, '%.1f MB' % (os.path.getsize(out) / 1e6))
sys.exit(0 if ok_alle else 1)
