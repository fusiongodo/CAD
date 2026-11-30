# Produktkasten komplett (Konzept 30.11.2026) als Builder-Teile -> Onshape-Feature "Produktkasten" (produktkasten.fs).
#   Wanne V1 (wie gedruckt), Elektronik-Aufsatz 47 hoch mit Deckel, QVs auf X ±60 auf je 2 Riegeln, 6 Konsolen,
#   Zwischenboden, OCS hi / lo / Mix auf dem Zwischenboden, T-Stück, Pi und Pico im Aufsatz, Blenden, Formstücke, Schläuche.
#   Schlauchabhängige Teile gibt es je Variante (Attribut var); im Onshape-Feature wählt der Parameter "Schlauch innen"
#   (Standard = SCHLAUCH aus ihht/schlauch.py). Maße: ihht/kasten.py, Schlauch-Lage und Formstücke: ihht/schlauch.py.
#   Ansicht und Prüfung (Bögen, Kollisionen, beide Varianten): produktkasten_schlauch.py. Doku: produktkasten.md.
# Nur numpy (läuft auch im System-Python von build.py).
import math
import numpy as np
from ihht.geo import Part, B, C, Cy, Cz, G, drehen, grenzen
from ihht import kasten as K, schlauch as S, qv2
from ihht.anschluesse import anschluss
from ihht.wand import WT as WAND_T, OCS_HI, OCS_LO, OCS_MIX, OH, TR_MOUNT, TR_POS

RIEGEL_U, RIEGEL_O = 40.0, 84.0        # unterer Riegel bis Z 40, oberer ab Z 84 (bis Unterseite Zwischenboden)
KONSOLEN = [('rechts', 5.0), ('rechts', 45.0), ('links', 5.0), ('links', 45.0), ('vorn', 5.0), ('hinten', 5.0)]
ZE0, ZE_T, ZE_H = K.H, 3.0, 47.0       # Elektronik-Aufsatz: Unterkante = Wannenrand, Boden 3, 47 hoch
ZE1 = ZE0 + ZE_H
ZS = K.ZT + 22.0                       # Tüllenebene oben (OCS liegen flach), Z 131
T_H, YT = 5.0, 27.5                    # T-Stück: Nabe 10; Y: lo braucht ≥ 27,5 (Bogen + Tülle), Mix ≤ 28
OCS_TUELLE = 8.0                       # Schlauch ganz über die OCS-Tülle (hi 7,5 lang)

BLAU_S = (0.45, 0.68, 0.92)            # Schlauch 6/12
ORANGE_S = (0.95, 0.62, 0.25)          # Schlauch 8/14
AUFSATZ_F = (0.80, 0.76, 0.66)
XY, XZ, YZ = ((1, 0, 0), (0, 1, 0)), ((1, 0, 0), (0, 0, 1)), ((0, 1, 0), (0, 0, 1))


# ======================= Hilfen =======================
def rr(hx, hy, r, cx=0.0, cy=0.0, n=8):
    """Abgerundetes Rechteck (halbe Maße) als Punktliste, n Stücke je Viertelkreis."""
    pts = []
    for qx, qy, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        mx, my = cx + qx * (hx - r), cy + qy * (hy - r)
        for i in range(n + 1):
            a = math.radians(a0 + 90.0 * i / n)
            pts.append((mx + r * math.cos(a), my + r * math.sin(a)))
    return pts


def in_rr(x, y, hx, hy, r, cx=0.0, cy=0.0):
    dx, dy = max(abs(x - cx) - (hx - r), 0.0), max(abs(y - cy) - (hy - r), 0.0)
    return abs(x - cx) < hx and abs(y - cy) < hy and math.hypot(dx, dy) < r


def xy(pts, z0, z1):
    return G((0, 0, z0), *XY, pts, z1 - z0)


def xz(pts, y0, y1):                    # Punkte (x, z), Extrusion von y0 bis y1
    return G((0, y1, 0), *XZ, pts, y1 - y0)


def yz(pts, x0, x1):                    # Punkte (y, z)
    return G((x0, 0, 0), *YZ, pts, x1 - x0)


def aussen_kappen(z0, z1):
    """Schnitte, die alles außerhalb der Außenkontur (246 x 165, R 8) wegnehmen: Ecksäulen ragen sonst 0,1 heraus."""
    A, Bb, R = K.AX, K.AY, K.R_AUSSEN
    ops = [B(A, A + 5, -Bb - 5, Bb + 5, z0, z1), B(-A - 5, -A, -Bb - 5, Bb + 5, z0, z1),
           B(-A - 5, A + 5, Bb, Bb + 5, z0, z1), B(-A - 5, A + 5, -Bb - 5, -Bb, z0, z1)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            cx, cy = sx * (A - R), sy * (Bb - R)
            arc = [(cx + sx * R * math.cos(math.radians(90.0 * i / 8)), cy + sy * R * math.sin(math.radians(90.0 * i / 8))) for i in range(9)]
            ops.append(xy([(sx * A, sy * Bb)] + arc, z0, z1))
    return ops


def wand_achse(wand, u, z, d, tief=1.0):
    if wand in ('vorn', 'hinten'):
        s = -1 if wand == 'vorn' else 1
        return C((u, s * (K.AY + tief), z), (u, s * (K.IY - tief), z), d)
    s = -1 if wand == 'links' else 1
    return C((s * (K.AX + tief), u, z), (s * (K.IX - tief), u, z), d)


def rohr(name, label, mitte, od, col, e=0.6):
    """Schlauch als Kette aus Zylindern entlang der Mittellinie (innen überlappend, an den Tüllen bündig)."""
    p = Part(name, label, col, printed=False)
    n = len(mitte) - 1
    for k in range(n):
        a, b = np.array(mitte[k], float), np.array(mitte[k + 1], float)
        u = (b - a) / np.linalg.norm(b - a)
        p.add(C(tuple(a - u * (e if k > 0 else 0.0)), tuple(b + u * (e if k < n - 1 else 0.0)), od))
    return p


# ======================= Wanne, Deckel, Aufsatz =======================
def wanne():
    p = Part('pkWanne', 'Wanne V1 (gedruckt)', K.BEIGE)
    H, f, zf = K.H, K.FASE + 1.0, K.H - K.FASE
    p.add(xy(rr(K.AX, K.AY, K.R_AUSSEN), 0, H))
    p.cut(xy(rr(K.IX, K.IY, K.R_AUSSEN - K.T), K.TB, zf + 0.01), xy(rr(K.IX - f, K.IY - f, 0.5), zf, H + 1))
    for s in (-1, 1):                                                   # 45°-Fase innen oben (Ecken liegen in den Säulen)
        p.cut(yz([(s * (K.IY - f), zf), (s * K.IY, zf), (s * (K.IY - f), H + 1)], -K.IX, K.IX),
              xz([(s * (K.IX - f), zf), (s * K.IX, zf), (s * (K.IX - f), H + 1)], -K.IY, K.IY))
    p.add(*[Cz(x, y, K.TB - 0.5, H, 2 * K.POST_R) for x, y in K.POST])
    p.cut(*aussen_kappen(-1, H + 1))
    loch = [Cz(x, y, H - K.DECKEL_T, H + 1, K.DECKEL_D) for x, y in K.POST]
    nah = lambda x, y, r: any(math.hypot(x - px, y - py) < r for px, py in K.POST)
    loch += [Cz(x, y, -1, K.TB + 1, K.M3) for x in K.BODEN_X for y in K.BODEN_Y if not nah(x, y, K.POST_R + 2.5)]
    sperr = {'vorn': [], 'hinten': []}
    for wand, name, u, z, art, _ in K.ANSCHLUSS:
        if art == 'fenster':
            y0 = K.IY - 1 if wand == 'hinten' else -(K.AY + 1)
            loch.append(xz(rr(K.FENSTER / 2, K.FENSTER / 2, K.FENSTER_R, u, z), y0, y0 + 2 * K.T + 2))
            loch += [wand_achse(wand, u + du, z + dz, K.M3) for du in (-K.BLENDE_LOCH, K.BLENDE_LOCH) for dz in (-K.BLENDE_LOCH, K.BLENDE_LOCH)]
            sperr[wand].append((u, z, K.SPERR))
        else:
            loch.append(wand_achse(wand, u, z, 12.0))
            sperr[wand].append((u, z, 12.0))
    for wand in ('vorn', 'hinten'):
        loch += [wand_achse(wand, x, z, K.M3) for x in K.WAND_X for z in K.WAND_Z
                 if not any(abs(x - u) <= s and abs(z - w) <= s for u, w, s in sperr[wand])]
    for wand in ('links', 'rechts'):
        loch += [wand_achse(wand, y, z, K.M3) for y in K.WAND_Y for z in K.WAND_Z]
    p.cut(*loch)
    return p


def _kragen(p, z):
    """Zentrierkragen in der Fase (unter z), ohne die Ecksäulen."""
    lu = K.FASE + K.DK_LUFT
    p.add(xy(rr(K.IX - lu, K.IY - lu, 1.0), z - K.DK_KRAGEN, z + 0.01))
    p.cut(xy(rr(K.IX - lu - K.DK_KRAGEN_T, K.IY - lu - K.DK_KRAGEN_T, 1.0), z - K.DK_KRAGEN - 1, z),
          *[Cz(x, y, z - K.DK_KRAGEN - 1, z, 2 * (K.POST_R + 0.6)) for x, y in K.POST])


def deckel():
    p = Part('pkDeckel', 'Deckel (auf dem Aufsatz)', K.BEIGE)
    p.add(xy(rr(K.AX, K.AY, K.R_AUSSEN), ZE1, ZE1 + K.DK_T))
    _kragen(p, ZE1)
    p.cut(*[Cz(x, y, ZE1 - 1, ZE1 + K.DK_T + 1, K.M3) for x, y in K.POST])
    return p


def boden_raster(weg, extra=()):
    """Rasterpunkte 10 (wie Zwischenboden), ohne Säulen, Konsolenschrauben und Aussparungen (weg: Liste rr-Argumente, +3)."""
    return [(x, y) for x in K.ZB_RASTER_X for y in K.ZB_RASTER_Y
            if not any(in_rr(x, y, hx + 3, hy + 3, r + 3, cx, cy) for hx, hy, r, cx, cy in weg)
            and all(math.hypot(x - px, y - py) > K.POST_R + 3.5 for px, py in K.POST)
            and all(math.hypot(x - kx, y - ky) > 4.5 for kx, ky in extra)]


def aufsatz():
    p = Part('pkAufsatz', 'Elektronik-Aufsatz 47 hoch (neu)', AUFSATZ_F)
    p.add(xy(rr(K.AX, K.AY, K.R_AUSSEN), ZE0, ZE1))
    p.cut(xy(rr(K.IX, K.IY, K.R_AUSSEN - K.T), ZE0 + ZE_T, ZE1 + 1))
    _kragen(p, ZE0)
    p.add(*[Cz(x, y, ZE0 + 1, ZE1, 2 * K.POST_R) for x, y in K.POST])
    p.cut(*aussen_kappen(ZE0 - K.DK_KRAGEN - 1, ZE1 + 1))
    kabel = (30.0, 8.0, 3.0, 0.0, 55.0)
    p.cut(*[Cz(x, y, ZE0 - 1, ZE1 + 1, K.M3) for x, y in K.POST],               # M3 x 60 durch Deckel + Aufsatz in die Ecksäule
          *[Cz(x, y, ZE0 - 1, ZE0 + ZE_T + 1, K.M3) for x, y in boden_raster([kabel])],
          xy(rr(*kabel), ZE0 - 1, ZE0 + ZE_T + 1))
    return p


# ======================= Riegel, Konsolen, Zwischenboden =======================
def riegel(s, oben):
    c, n = s * S.QX, 'L' if s < 0 else 'R'
    z0, z1 = (RIEGEL_O, K.ZD) if oben else (K.TB, RIEGEL_U)
    p = Part('pkRiegel%s%s' % ('O' if oben else 'U', n),
             'Riegel %s %s' % ('oben' if oben else 'unten', n) + (' (trägt den Zwischenboden mit)' if oben else ' (mit Fuß)'), K.HELL)
    p.add(B(c - K.BOCK_HX, c + K.BOCK_HX, S.WY, S.WY + K.BOCK_T, z0, z1))
    if oben:
        p.add(B(c - K.BOCK_HX, c + K.BOCK_HX, S.WY + K.BOCK_T - 0.01, S.WY + 14.0, z1 - 6.0, z1))     # Flansch unter dem Boden
    else:
        p.add(B(c - K.BOCK_HX, c + K.BOCK_HX, S.WY - K.FUSS_L, S.WY + 0.01, K.TB, K.TB + K.FUSS_T))
        tri = [(S.WY + K.BOCK_T - 0.01, K.TB), (S.WY + K.BOCK_T + 30.0, K.TB), (S.WY + K.BOCK_T - 0.01, RIEGEL_U - 2)]
        p.add(yz(tri, c - 50.0, c - 45.5), yz(tri, c + 45.5, c + 50.0))                              # Rippen hinten
    e = K.QV_CUT_ECKE
    cut = [Cy(c, S.WY - 1, S.WY + K.BOCK_T + 1, S.QZ, 2 * K.QV_CUT_R),
           xz(rr(K.QV_CUT_PF[0] + e, K.QV_CUT_PF[1] + e, e, c, S.QZ), S.WY - 1, S.WY + K.BOCK_T + 1)]
    cut += [Cy(c + x, S.WY - 1, S.WY + K.BOCK_T + 1, S.QZ + z, K.M3) for x, z in K.QV_SCHRAUBEN if z0 < S.QZ + z < z1]
    if oben:
        cut += [Cz(c + dx, S.WY + 5.0, z1 - 9.0, z1 + 1, K.M3_SELF) for dx in (-35.0, 35.0)]
    else:
        cut += [Cz(c + dx, S.WY - dy, K.TB - 1, K.TB + K.FUSS_T + 1, K.M3_SELF) for dx in (-35.0, -15.0, 15.0, 35.0) for dy in (5.0, 25.0)]
    p.cut(*cut)
    return p


KON_DECK = [K._kon_punkt(w, v, K.KON_DECK_U) for w, v in KONSOLEN]


def konsolen():
    out = []
    for i, (w, v) in enumerate(KONSOLEN):
        p = Part('pkKonsole%d' % (i + 1), 'Konsole %d (%s %g)' % (i + 1, w, v), K.HELL)
        prof = [(0, K.ZD - K.KON_H), (0, K.ZD), (K.KON_U, K.ZD), (K.KON_U, K.ZD - K.KON_ST)]          # (u, z), Unterseite 45°
        p.add(G((0, K.KON_V, 0), *XZ, prof, 2 * K.KON_V))
        p.cut(C((-0.5, 0, K.KON_WAND_Z), (7.0, 0, K.KON_WAND_Z), K.M3_SELF), C((K.KON_DECK_U, 0, K.ZD - 9.0), (K.KON_DECK_U, 0, K.ZD + 0.5), K.M3_SELF))
        out.append(drehen(p, *K._kon_lage(w, v), p.name))
    return out


def zwischenboden():
    p = Part('pkZwischenboden', 'Zwischenboden (Durchlass Steigleitungen, Ablass-Schlitze)', K.HELL)
    p.add(xy(rr(K.ZB_HX, K.ZB_HY, K.ZB_R), K.ZD, K.ZT))
    steig = (16.0, 8.5, 3.0, 0.0, S.Y_STEIG)
    kerben = [(9.0, (K.IY + 5 - 15.0) / 2, 0.0, s * 85.0, (K.IY + 5 + 15.0) / 2) for s in (-1, 1)]
    p.cut(*[Cz(x, y, K.ZD - 1, K.ZT + 1, 2 * (K.POST_R + 0.7)) for x, y in K.POST],
          xy(rr(*steig), K.ZD - 1, K.ZT + 1),
          *[B(s * 85.0 - 9.0, s * 85.0 + 9.0, 15.0, K.IY + 5, K.ZD - 1, K.ZT + 1) for s in (-1, 1)])
    p.cut(*[Cz(x, y, K.ZD - 1, K.ZT + 1, K.M3) for x, y in boden_raster([steig] + kerben, KON_DECK) + KON_DECK])
    return p


# ======================= Blenden =======================
def _blende(name, label, wand, u, z, aussen, innen):
    p = Part(name, label, K.GRUEN)
    p.add(xz(rr(K.BL_A / 2, K.BL_A / 2, K.BL_R), -K.BL_T, 0.0), xz(rr(K.BL_STECK / 2, K.BL_STECK / 2, K.FENSTER_R - 0.3), -0.01, K.BL_STECK_T))
    ta = anschluss(aussen)
    p.add(*ta.koerper(0.0, 0.0, -K.BL_T, -1))
    ba = ta.bohr if hasattr(ta, 'bohr') else 2 * ta.r_innen
    cut = [Cy(0, -K.BL_T - ta.laenge - 1, -K.BL_T + 1.0, 0, ba)]
    if innen:
        ti = anschluss(innen)
        p.add(*ti.koerper(0.0, 0.0, K.BL_STECK_T, 1))
        bi = ti.bohr if hasattr(ti, 'bohr') else 2 * ti.r_innen
        gross = ba > bi
        cut = [Cy(0, -K.BL_T - (0.5 if gross else -0.5), K.BL_STECK_T + ti.laenge + 1, 0, bi),
               Cy(0, -K.BL_T - ta.laenge - 1, -K.BL_T + (0.0 if gross else 1.0), 0, ba)]
    cut += [Cy(x, -K.BL_T - 1, 1, zz, K.M3) for x in (-K.BLENDE_LOCH, K.BLENDE_LOCH) for zz in (-K.BLENDE_LOCH, K.BLENDE_LOCH)]
    p.cut(*cut)
    return drehen(p, *K.blende_lage(wand, u, z), name)


Y_IN = K.AY - K.BL_STECK_T                                         # Zapfen-Innenseite, Y ±80,3


def blende_wurzeln(v):
    """Tüllenwurzel innen je Blende (Schlauchende)."""
    out = {}
    for wand, name, u, z, art, aussen in K.ANSCHLUSS:
        if art != 'fenster':
            continue
        if name.startswith('Eingang'):
            out[name] = (math.copysign(S.X_EIN, u), S.Y_HINTEN, z)
        else:
            out[name] = (u, -Y_IN if wand == 'vorn' else Y_IN, z)
    return out


def blenden(v):
    """Blenden einer Variante: Eingang mit Winkeltülle zur Gasse, Ablass innen wie der Schlauch. Patient (immer 6/12)
    nur mit var=None, wird von teile() einmal genommen."""
    out = []
    for wand, name, u, z, art, aussen in K.ANSCHLUSS:
        if art != 'fenster':
            continue
        kurz = name.split()[0] + {'Eingang': name.split()[1].capitalize(), 'Ablass': name.split()[1].capitalize()}.get(name.split()[0], '')
        if name.startswith('Eingang'):
            s = -1 if u < 0 else 1
            h = v['od'] / 2
            p = _blende('pkBlende%s%s' % (kurz, S._tag(v)), 'Blende %s (%s, Winkeltülle)' % (name, v['name']), wand, u, z, aussen, False)
            p.add(S.kasten_box((u - s * h, S.Y_HINTEN - h, z - h), (s * S.X_EIN, Y_IN + 0.01, z + h)),
                  S.tuelle((s * S.X_EIN, S.Y_HINTEN, z), (s, 0, 0), v['bl'], v['bd']))
            p.var = v['name']
        elif wand == 'vorn':
            p = _blende('pkBlendePatient', 'Blende %s (innen 6/12)' % name, wand, u, z, aussen, S.OBEN['typ'])
        else:
            p = _blende('pkBlende%s%s' % (kurz, S._tag(v)), 'Blende %s (innen %s)' % (name, v['name']), wand, u, z, aussen, v['typ'])
            p.var = v['name']
        out.append(p)
    return out


# ======================= obere Etage: OCS, T-Stück, Pi / Pico =======================
from teile import wand_ocshalter, wand_dummies, wand_traeger
DEV = {p.name: p for p in wand_ocshalter.bauen() + wand_dummies.bauen() + wand_traeger.bauen()}
R_VORN = ((1, 0, 0), (0, 0, 1), (0, -1, 0))
R_HINTEN = ((-1, 0, 0), (0, 0, 1), (0, 1, 0))


def rz(grad):
    c, s = round(math.cos(math.radians(grad))), round(math.sin(math.radians(grad)))
    return ((c, -s, 0), (s, c, 0), (0, 0, 1))


def _mm(A, Bm):
    return tuple(tuple(sum(A[i][k] * Bm[k][j] for k in range(3)) for j in range(3)) for i in range(3))


def _snap(t, s0):
    return 10.0 * round((t - (5.0 - s0)) / 10.0) + (5.0 - s0)


def ocs_setzen(key, ocs, grad, port, ziel):
    """OCS-Gruppe (Halter + Dummy) flach auf den Zwischenboden, um Z gedreht, Halterschrauben auf dem Raster.
    port: 0 Einlass, 1 Auslass soll möglichst auf ziel (x, y) liegen. Liefert Teile und Tüllen (Spitze, Wurzel, Richtung)."""
    R = _mm(rz(grad), R_VORN)
    Rn = np.array(R, float)
    sch = [Rn @ np.array([x, 0.0, z]) for x, z in OH[key]['schrauben']]
    seite = 1.0 if ocs['tx'][1] > ocs['tx'][0] else -1.0
    ueber = abs(ocs['tx'][1] - ocs['tx'][0])
    spitze_w = [np.array([ocs['tx'][1], ocs['ty'], z]) for z in ocs['tz']]
    sp = Rn @ spitze_w[port]
    t = [_snap(ziel[0] - sp[0], sch[0][0]), _snap(ziel[1] - sp[1], sch[0][1])]
    for p in sch:
        for k in (0, 1):
            assert abs(((p[k] + t[k]) - 5.0) / 10.0 - round(((p[k] + t[k]) - 5.0) / 10.0)) < 1e-6, 'Schraube nicht auf dem Raster'
    off = (t[0], t[1], K.ZT)
    teile = [drehen(DEV[n], R, off, 'pk' + n[2:], 'OCS %s: %s' % (key, DEV[n].label)) for n in ('dwOCSHalter' + key, 'dwOCS' + key)]
    rich = Rn @ np.array([seite, 0, 0])
    tuellen = [(Rn @ w + off, Rn @ w + off - rich * ueber, rich) for w in spitze_w]
    return teile, tuellen, [(float(p[0] + t[0]), float(p[1] + t[1])) for p in sch]


LAGE, OCS_TEILE, OCS_SCHRAUBEN = {}, [], {}
for _key, _ocs, _grad, _port, _ziel, _n in (('Hi', OCS_HI, 180, 0, (-42.0, -57.0), 'hi'),
                                            ('Lo', OCS_LO, 180, 0, (42.0, -57.0), 'lo'),
                                            ('Mix', OCS_MIX, 90, 1, (85.0, 47.0), 'mix')):
    _t, _tl, OCS_SCHRAUBEN[_key] = ocs_setzen(_key, _ocs, _grad, _port, _ziel)
    LAGE[_n + '_ein'], LAGE[_n + '_aus'] = _tl
    OCS_TEILE += _t
XT = float(LAGE['mix_ein'][0][0])


def t_stueck():
    o = S.OBEN
    p = Part('pkTStueck', 'T-Stück 6/12 (neu)', S.FORM)
    p.add(S.kasten_box((XT - T_H, YT - T_H, ZS - T_H), (XT + T_H, YT + T_H, ZS + T_H)),
          B(XT - 4.5, XT + 4.5, YT - 4.5, YT + 4.5, K.ZT, ZS - T_H + 0.01), B(XT - 6, XT + 6, YT - 15, YT + 15, K.ZT, K.ZT + 3),
          S.tuelle((XT - T_H, YT, ZS), (-1, 0, 0), o['bl'], o['bd']), S.tuelle((XT, YT - T_H, ZS), (0, -1, 0), o['bl'], o['bd']),
          S.tuelle((XT, YT + T_H, ZS), (0, 1, 0), o['bl'], o['bd']))
    return p


def elektronik():
    """Pi und Pico mit ihren Trägern von der Wand flach auf den Aufsatzboden, Träger-Schrauben auf dem Raster 10."""
    out, x_cursor = [], None
    for g, namen, x_links in (('Pi', ['dwTraegerPi', 'dwPi'], -105.0), ('Pico', ['dwTraegerPico', 'dwPico'], None)):
        gedreht = [drehen(DEV[n], R_HINTEN, (0, 0, 0), n) for n in namen]
        bs = [grenzen(q) for q in gedreht]
        lo = [min(b[0][i] for b in bs) for i in range(3)]
        hi = [max(b[1][i] for b in bs) for i in range(3)]
        xl = x_links if x_links is not None else x_cursor + 8.0
        ox = 10.0 * math.ceil((xl - lo[0]) / 10.0)
        oy = 10.0 * round((0.0 - (lo[1] + hi[1]) / 2 + 21.0) / 10.0) - 21.0
        x_cursor = ox + hi[0]
        for n in namen:
            out.append(drehen(DEV[n], R_HINTEN, (ox, oy, ZE0 + ZE_T - WAND_T), 'pk' + n[2:], 'Aufsatz: %s' % DEV[n].label))
        cx, cz = TR_POS[g]
        for x, z in TR_MOUNT:
            px, py = -(cx + x) + ox, cz + z + oy
            assert abs((px - 5) / 10 - round((px - 5) / 10)) < 1e-6 and abs((py - 5) / 10 - round((py - 5) / 10)) < 1e-6, 'Träger nicht auf dem Raster'
    return out


# ======================= Schläuche =======================
def wege(v):
    """(name, Punkte, R, Ø, gerade Anfang, gerade Ende, Farbe). Punkte von Tüllenwurzel zu Tüllenwurzel."""
    R, od, bl = v['R'], v['od'], v['bl']
    h = od / 2
    col = ORANGE_S if v['name'] == '8x14' else BLAU_S
    o = S.OBEN
    bw = blende_wurzeln(v)
    out = []
    for s, n, ein in ((-1, 'hi', 'Eingang hi (O2)'), (1, 'lo', 'Eingang lo (CPAP)')):
        out.append(('Eingang ' + n, [bw[ein], (s * S.X_GASSE, S.Y_HINTEN, S.Z_GASSE), (s * S.X_GASSE, S.TY + h, S.Z_GASSE)], R, od, bl, bl, col))
        for z, nn in ((S.ZO, 'oben'), (S.ZU, 'unten')):
            out.append(('QV %s %s' % (n, nn), [(s * S.XI, S.TY, z), (s * S.XA, S.TY, z)], R, od, bl, bl, col))
        ra = bw['Ablass ' + n]
        out.append(('Ablass ' + n, [(s * S.X_KANAL, S.TY + h, S.Z_KANAL), (s * S.X_KANAL, -14.0, S.Z_KANAL), (s * S.X_KANAL, 33.0, 84.0),
                                    (ra[0], 33.0, ra[2]), ra], R, od, bl, bl, col))
        ys, tip = S.Y_STEIG, LAGE[n + '_ein']
        ueber = np.linalg.norm(tip[0] - tip[1])
        vor = tuple(tip[0] + tip[2] * max(4.0, OCS_TUELLE + 2.5 - ueber))     # kurz vor der Tülle: Versatz Y -57 -> Tülle
        if v['name'] == '8x14':
            out.append(('Steigleitung %s 8/14' % n, [(s * S.X_KANAL, ys, S.ZU + h), (s * S.X_KANAL, ys, S.Z_RED[0])], R, od, bl, bl, col))
            out.append(('Steigleitung %s 6/12' % n, [(s * S.X_KANAL, ys, S.Z_RED[1]), (s * S.X_KANAL, ys, ZS), vor, tuple(tip[1])],
                        o['R'], o['od'], o['bl'], OCS_TUELLE, BLAU_S))
        else:
            out.append(('Steigleitung %s' % n, [(s * S.X_KANAL, ys, S.ZU + h), (s * S.X_KANAL, ys, ZS), vor, tuple(tip[1])], R, od, bl, OCS_TUELLE, col))
    hr = LAGE['hi_aus'][1]
    out.append(('hi -> T', [tuple(hr), (hr[0] + 14.0, hr[1], ZS), (hr[0] + 22.0, YT, ZS), (XT - T_H, YT, ZS)], o['R'], o['od'], OCS_TUELLE, o['bl'], BLAU_S))
    la = LAGE['lo_aus'][1]
    out.append(('lo -> T', [tuple(la), (XT, la[1], ZS), (XT, YT - T_H, ZS)], o['R'], o['od'], OCS_TUELLE, o['bl'], BLAU_S))
    out.append(('T -> Mix', [(XT, YT + T_H, ZS), tuple(LAGE['mix_ein'][1])], o['R'], o['od'], o['bl'], OCS_TUELLE, BLAU_S))
    mx, pat = LAGE['mix_aus'][1], bw['Ausgang Patient']
    out.append(('Mix -> Patient', [tuple(mx), (mx[0], mx[1] - 25.0, ZS), (pat[0], pat[1] + 45.0, pat[2]), pat], o['R'], o['od'], OCS_TUELLE, o['bl'], BLAU_S))
    return out


GEMEINSAM_OBEN = ('hi -> T', 'lo -> T', 'T -> Mix', 'Mix -> Patient')       # oben: in beiden Varianten gleich


def schlaeuche(v, nur_oben=False):
    """Schlauch-Teile einer Variante mit p.rohr = (Mittellinie, Ø, gerade Anfang, gerade Ende) und p.bogen (Bericht)."""
    out = []
    for name, P, R, od, s0, s1, col in wege(v):
        if (name in GEMEINSAM_OBEN) != nur_oben:
            continue
        try:
            mitte, ok = S.verrunden(P, R, s0, s1), 'R %g' % R
        except ValueError as e:
            mitte, ok = np.array(P, float), 'FEHLER %s' % e
        L = float(np.sum(np.linalg.norm(np.diff(mitte, axis=0), axis=1)))
        kenn = ''.join(c for c in name.title() if c.isalnum())
        tag = '' if nur_oben else S._tag(v)
        p = rohr('pkSchlauch%s%s' % (kenn, tag), 'Schlauch %s (%s, %s, %.0f mm)' % (name, '8/14' if od == 14 else '6/12', ok, L), mitte, od, col)
        p.rohr, p.bogen = (mitte, od, s0, s1), (name, ok, L)
        if not nur_oben:
            p.var = v['name']
        out.append(p)
    return out


# ======================= alles =======================
def _gruppe(p, g):
    p.gruppe = g
    return p


def teile():
    """Alle Teile; schlauchabhängige zuerst für die Standardvariante (= erster Enum-Wert in Onshape)."""
    t = [_gruppe(wanne(), 'wanne'), _gruppe(aufsatz(), 'aufsatz'), _gruppe(deckel(), 'deckel')]
    for s, n in ((-1, 'L'), (1, 'R')):
        for q in qv2.teile('qv%s_' % n, s * S.QX, S.QZ, printed=False):
            t.append(_gruppe(drehen(q, ((1, 0, 0), (0, 1, 0), (0, 0, 1)), (0, S.WY, 0), 'pkQV%s%s' % (n, q.name.split('_', 1)[1]), 'QV %s: %s' % (n, q.label)), 'qv' + n))
        t.append(_gruppe(riegel(s, False), 'riegelU' + n))
        t.append(_gruppe(riegel(s, True), 'riegelO' + n))
    t += [_gruppe(k, k.name) for k in konsolen()]
    t.append(_gruppe(zwischenboden(), 'zwischenboden'))
    for q in OCS_TEILE:
        t.append(_gruppe(q, 'ocs' + q.name.replace('pkOCSHalter', '').replace('pkOCS', '')))
    t.append(_gruppe(t_stueck(), 'tstueck'))
    for q in elektronik():
        t.append(_gruppe(q, 'pico' if 'Pico' in q.name else 'pi'))
    t += [_gruppe(q, 'rohr_' + q.bogen[0]) for q in schlaeuche(S.OBEN, nur_oben=True)]
    reihe = [S.SCHLAUCH] + [w for w in S.VARIANTEN if w != S.SCHLAUCH]
    patient = False
    for w in reihe:
        v = S.VARIANTEN[w]
        for q in blenden(v):
            if getattr(q, 'var', None) or not patient:
                t.append(_gruppe(q, 'blende_' + q.name.replace(S._tag(v), '')))
                patient = patient or q.name == 'pkBlendePatient'
        for q in S.formstuecke(v):
            q.var = w
            g = q.name.replace(S._tag(v), '')
            t.append(_gruppe(q, g))
        t += [_gruppe(q, 'rohr_' + q.bogen[0]) for q in schlaeuche(v)]
    namen = [p.name for p in t]
    assert len(namen) == len(set(namen)), 'Teilnamen doppelt'
    return t


VARIANTEN_REIHE = [S.SCHLAUCH] + [w for w in S.VARIANTEN if w != S.SCHLAUCH]


def bauen():
    return teile()
