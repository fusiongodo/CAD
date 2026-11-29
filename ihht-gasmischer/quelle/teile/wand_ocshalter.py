# Development-Wand: Steckhalter OCS hi und Mix (beide 3F 3.0) und OCS lo (3FRL 2.0), Maße und Lage in ihht/wand.py (OH).
#   Flansch 4 an der Wand, 2 x M3 x 16 + Mutter auf dem Raster (vor dem Aufstecken einschrauben). Stützen Ø 5 bis an die
#   Platinen-Rückseite (Bauteilseite zur Wand, Steckergehäuse 6 frei), oben Zapfen durch die Platinenlöcher mit Fase.
#   hi sitzt umgekehrt (Rohr zur Wand, Bauteilseite vorn): Stützen neben dem Rohr bis an die Platine, 1 Luft zum Flansch.
#   hi zusätzlich 2 Randleisten mit Rastwulst: Platine einfach von vorn eindrücken.
#   lo ohne Zapfen: 4 x M2 von vorn durch Platine und Stütze. Mutter entweder seitlich in den Schlitz unter der Platine
#   (M2 x 6 .. 10) oder hinten in die Sechskanttasche im Flansch (M2 x 14), vor dem Anschrauben an die Wand.
# Druck: lo Flansch-Rückseite unten; hi auf der Seite (linke Leiste unten), damit die Schichten längs durch die Leisten laufen.
from ihht.geo import Part, B, Cy, Cz, K, P
from ihht.qv import hex_profile
from ihht.wand import *


def halter(name, h):
    o = h['ocs']
    (fx0, fx1, fz0, fz1) = h['flansch']
    yb, yo = o['y']
    p = Part('dwOCSHalter' + name, 'Dev-Wand Steckhalter OCS %s' % name.lower(), HELL)
    p.add(B(fx0, fx1, -H_FT, 0, fz0, fz1))
    p.add(*[Cy(o['loch'][k][0], -H_FT + 0.01, yb, o['loch'][k][1], h.get('post_d', OH_POST_D)) for k in h['stuetzen']])
    if h.get('fuss'):                                                           # lange Stützen: Steg in Z zur Platinenmitte (weg von den Tüllen)
        zm = (o['z'][0] + o['z'][1]) / 2
        r = h.get('post_d', OH_POST_D) / 2
        for k in h['stuetzen']:
            x, z = o['loch'][k]
            z2 = z + (h['fuss'] if z < zm else -h['fuss'])
            p.add(B(x - r, x + r, -H_FT + 0.01, yb, min(z, z2), max(z, z2)))
    for k, d in h['zapfen'].items():
        x, z = o['loch'][k]
        y1 = yo - 1.2
        p.add(Cy(x, yb + 0.01, y1, z, d), K(x, z, y1 + 0.01, y1 - 0.8, d / 2, d / 2 - 0.5))
    if h['leisten']:
        z0, z1 = h['leisten']
        x0, x1 = o['x']
        (luft_l, ue_l), (luft_r, ue_r) = h.get('leisten_lage', ((LEISTE_LUFT, 0.8), (LEISTE_LUFT, 0.8)))
        for xi, sx, ue in ((x0 - luft_l, -1, ue_l), (x1 + luft_r, 1, ue_r)):     # Innenkante, nach außen dick
            yw = yo - WULST_D / 2                                                   # Wulst liegt vorn auf der Platine
            p.add(B(xi, xi + sx * LEISTE_T, -H_FT + 0.01, yw, z0, z1),
                  Cz(xi + sx * (WULST_D / 2 - ue), yw, z0, z1, WULST_D))          # ragt ue über die Innenkante (ue - Luft über die Platine)
    xm = (o['x'][0] + o['x'][1]) / 2
    for k in h.get('m2', ()):                                                   # M2 durch, Mutter seitlich von außen
        x, z = o['loch'][k]
        sx = 1 if x > xm else -1
        y0 = yb + M2_MUTTER_AB
        p.cut(Cy(x, 1, yb - 1, z, M2_CLR),
              B(min(x, x + sx * 6), max(x, x + sx * 6), y0, y0 + M2_MUTTER_H, z - M2_MUTTER_SW / 2, z + M2_MUTTER_SW / 2))
        p.cut(P(x, z, -M2_FLANSCH_T, 1, hex_profile(M2_MUTTER_SW)))           # oder Mutter hinten im Flansch versenkt (M2 x 14)
    for x, z in h.get('frei', ()):                                              # Mutter eines Trägers vorn an der Wand: U-Ausschnitt zur Kante
        p.cut(Cy(x, -H_FT - 1, 1, z, 7.5), B(fx0 - 1, x, -H_FT - 1, 1, z - 3.75, z + 3.75))
    for x, z in h['schrauben']:
        p.cut(Cy(x, -H_FT - 1, 1, z, M3_CLR))
    return p


def bauen():
    return [halter(n, h) for n, h in OH.items()]
