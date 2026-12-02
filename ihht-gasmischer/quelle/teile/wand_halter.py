# Development-Wand: T-Stück als Druckteil (die OCS-Steckhalter stehen in wand_ocshalter.py). Maße in ihht/wand.py (TS_*).
#   Block mit Bohrungen Ø 5 (v3.3): lo von links, Mix nach rechts (3 tiefer), hi von unten, alle bei Y -22.
#   3 Tüllen Ø 7 mit je 3 Sägezahn-Wellen bis Ø 7,5 für Schlauch 6 innen (v3.3).
#   v3.4: druckt ohne Stützen. Vorderseite aufs Bett, Tüllen liegen mit Flachstelle auf, Beine unter den
#   Schraubstellen, Flansch nur noch über Beinen + Block (Brücke 16,5 über den hi-Schlauch).
#   2 x M3 x 16 von hinten durch die Wand, Mutter von vorn in den Sechskant-Schacht.
#   v3.7 (T-Stück v3.5a/b): Varianten t_stueck(plus) mit lo + Mix um plus dicker (TS_PLUS_VARIANTEN), Kennung: plus Punkte hinten rechts.
import math
from ihht.geo import Part, B, C, Cx, Cy, Cz, P
from ihht.wand import *


def t_stueck(plus=0.0):
    """plus = 0: Stand v3.4 (Modell). plus > 0: lo- und Mix-Tülle um plus dicker (Kern, Wellen, Spitze), hi wie v3.4."""
    name = 'dwTStueck' if not plus else 'dwTStueckP%g' % plus
    p = Part(name, 'Dev-Wand T-Stück (Druckteil, 3 Tüllen, Flansch, druckt ohne Stützen)' + (' v3.5a/b, lo + Mix + %g' % plus if plus else ''), HELL)
    bx0, bx1, by, bz0, bz1 = TS_BLOCK
    by -= plus / 2                                                          # Druckbett-Ebene: dicke Tüllen liegen 0,2 flach auf
    fx0, fx1, fz0, fz1 = TS_FL
    (yl, zl), (ym, zm) = TS_LO, TS_MIX
    yh = ym - plus / 2                                                      # hi-Tülle mit nach vorn: bleibt 0,2 flach
    (lx0, lx1, lz1), (rx0, rx1, rz1) = TS_BEINE
    if plus:
        rz1 = TS_BEIN_R_PLUS
    beine = ((lx0, lx1, lz1), (rx0, rx1, rz1))
    p.add(B(lx0, bx1, -H_FT, 0, fz0, lz1), B(bx1 - 0.01, rx1, -H_FT, 0, fz0, rz1),  # Flansch: nur über Beinen + Brücke über den hi-Schlauch
          B(bx0, bx1, by, 0, bz0, bz1))                                             # Block bis an die Wand
    for x0, x1, z1 in beine:
        p.add(B(x0, x1, by, -H_FT + 0.01, fz0, z1))
    tuellen = (((bx0, yl, zl), (-1, 0, 0), plus), ((bx1, ym, zm), (1, 0, 0), plus), ((TS_X, yh, bz0), (0, 0, -1), 0.0))   # Wurzel am Block, Richtung zur Spitze, Zugabe
    for p0, n, zu in tuellen:
        pt = lambda t: tuple(p0[i] + n[i] * t for i in range(3))
        for a, b, d in TS_BARB_D:
            p.add(C(pt(a - 0.01), pt(b), d + zu))
        kern = TS_BARB_D[-1][2] + zu
        for a, b in TS_WELLEN:
            p.add(('cone', pt(a), pt(b), (TS_WELLE_D + zu) / 2, kern / 2))
        p.add(('cone', pt(TS_BARB_D[-1][1] - 0.01), pt(TS_BARB), kern / 2, (TS_SPITZE_D + zu) / 2))
    t, e = TS_BARB + 1, TS_BORE / 2                                         # Bohrungen, an den Ecken um den Radius verlängert
    p.cut(B(fx0 - 20, fx1 + 20, by - 10, by, fz0 - 20, fz1 + 20))           # Druckbett-Ebene: Flachstelle unter den Tüllen
    p.cut(Cx(bx0 - t, TS_X + e, yl, zl, TS_BORE), Cy(TS_X, min(yl, yh) - e, ym + e, zl, TS_BORE),
          Cz(TS_X, yh, bz0 - t, zl + e, TS_BORE), Cx(TS_X - e, bx1 + t, ym, zm, TS_BORE))
    r = TS_MUTTER_SW / 2 / math.cos(math.pi / 6)
    sechs = [(r * math.cos(k * math.pi / 3), r * math.sin(k * math.pi / 3)) for k in range(6)]
    for x, z in TS_HOLES:
        p.cut(Cy(x, -H_FT - 1, 1, z, M3_CLR), P(x, z, by - 1, -H_FT, sechs))
    for k in range(int(round(plus))):                                       # Kennung: 1 bzw. 2 Punkte Ø 2,5 x 0,8 hinten (oben im Druck)
        p.cut(Cy(60.0 + 3.5 * k, -0.8, 1, 120.5, 2.5))
    return p


def bauen():
    return [t_stueck()]
