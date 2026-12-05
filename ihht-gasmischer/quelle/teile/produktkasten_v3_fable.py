"""Produktkasten V3 (Fassung „fable“, 01.12.2026): V2 „Tandem flach“ + Schlauchplan mit gekauften Bürkle-PP-Teilen.

V3 importiert V2 (teile/produktkasten_v2.py) und die Lagen aus schlauchplan.py, nichts davon wird geändert.
Gegenüber V2:
- Alle gedruckten Formstücke (Splitter, Ablass-/Zufuhr-Winkel, Sammler) und die V2-Schläuche entfallen.
- Gasweg = Silikonschlauch + Bürkle-Teile (nur Ansicht, kein Druck/FeatureScript). Gedruckt bleiben die Tüllen der Blenden.
- Neu: Halter (Klemmen) für jedes Bürkle-Teil, Pi-Träger flach oben über QV lo, Träger ohne Sammler-Arme mit 2 Zungen,
  4 Blenden in neuer Lage, Wanne mit versetzten Fenstern, Riegel mit Zusatzbohrungen.

PASS = Spiel der Klemmen im Durchmesser. Bürkle-Maße sind teils geschätzt -> nach Lieferung messen, BU_D anpassen.
"""
import numpy as np
from ihht.geo import Part, B, C, Cx, Cy, Cz, drehen
from ihht import kasten as K, schlauch as S
from ihht.anschluesse import anschluss
from teile import produktkasten_v2 as V
import schlauchplan_fable as SPF          # Run 3: Führung für die vorhandenen V2-Wannen (ändert schlauchplan nur im Speicher)
SP = SPF.SP

# ======================= Parameter =======================
PASS = 0.2                       # Spiel Klemme/Bürkle-Rohr im Durchmesser (Passmaß, nach dem Nachmessen anpassen)
KL_WAND = 2.4                    # Wandstärke der Klemmarme
KL_LIPPE = 0.6                   # Arme reichen 0,6 x r über die Rohrmitte -> Öffnung 0,8 x d (Schnappen)
BU_D = {nr: t['h'] for nr, t in SP.BU.items()}       # Rohr-Außen-Ø der Bürkle-Teile an der Klemmstelle (aus schlauchplan.BU)
T_NABE_D = 1.35 * SP.BU['8705-0006']['h']   # T-Stück: Wulst an der Nabe (GESCHÄTZT wie schlauchplan.t_stueck); Klemme greift links/rechts davon
BL_ALT = [(dx, dz) for dx in (-K.BLENDE_LOCH, K.BLENDE_LOCH) for dz in (-K.BLENDE_LOCH, K.BLENDE_LOCH)]   # V2-Lochbild ±20 / ±20
PAT_NEU = [(20.0, -20.0), (20.0, 20.0)]      # Patient (von innen): nur die 2 rechten V2-Wandlöcher (X -98); links sitzt die Ecksäule
PAT_STECK = 29.0                 # Patient-Zapfen im Fenster 30: 0,5 Luft je Seite (03.12., vorher 29,4 = 0,3: am Druck zu eng)
PAT_STECK_OBEN = 0.3             # oben zusätzlich Luft: die Fenster-Oberkante ist in der Wanne eine Brücke und hängt durch
PAT_SAEULE = 0.5                 # Luft zur Ecksäule (vorher 0,3 und nur in Einbaulage; der Flansch kam nicht an der Säule vorbei)
RED_BUND_D = 16.0                # Reduzierer: Mittelbund Ø (GESCHÄTZT, wie schlauchplan.reduzierer)
TB, T, H = V.TB, V.T, V.H
IX, AX, Y_HI, Y_HA, Y_VI, Y_VA, Y_TR = V.IX, V.AX, V.Y_HI, V.Y_HA, V.Y_VI, V.Y_VA, V.Y_TR
P = {k: np.array(v['w']) for k, v in SP.PO.items()}  # Tüllenwurzeln aus dem Schlauchplan
NABE = {}                                            # Nabe je Bürkle-Teil = Startpunkt seiner ersten Kapsel
for _n, _a, _b, _r in SP.KAPSELN:
    NABE.setdefault(_n, np.array(_a, float))
RIEGEL_Y = S.WY                                      # Riegel-Vorderseite (-20)

# Lagen (aus schlauchplan.py: Maßtabelle Q und Ports)
EIN_M = (V.EIN_U, V.EIN_BZ)                                      # V2-Doppelfenster Eingang hinten links (X -101,5 / Z 48)
ABL = (0.0, 75.0)
PAT_M = (-118.0, 30.0)                                           # Blende Patient: Mitte wie V2, von INNEN eingesetzt
PI_BOX = SP.Q['Pi']                                              # (55, 140, -45, 11, 106, 126)
OCS_LO_X, OCS_LO_Y = 43.0, -80.2
TR_X1 = 124.0
ZUNGE = [(17.0, 34.0, Y_TR), (52.0, 78.0, OCS_LO_Y)]             # Träger-Zungen (x0, x1, Vorderseite) für W_lo_vorn / Red_lo
ZUNGE_Z = 97.0

# local -> Welt. Klemme lokal: Rohrachse x, Öffnung +z, Fuß bei z = -Ls
R_AUF_MINUS_Y = ((1, 0, 0), (0, 0, -1), (0, 1, 0))               # Öffnung nach vorn (-Y), lokal y = Welt Z
R_AUF_PLUS_Y = ((1, 0, 0), (0, 0, 1), (0, -1, 0))                # Öffnung nach hinten (+Y), lokal y = Welt -Z


def klemme(name, label, d, w, Ls, R, mitte, fuss=None, schrauben=(), vorbohren=(), schlitz=None):
    """Klemmblock: Rohr Ø d schnappt von +z (lokal) ein. Block w breit, Fuß bei z = -Ls. Druck: Fuß aufs Bett, Block
    steht, Rohrachse waagerecht -> die Mulde ist eine runde Rinne, die Arme sind oben 0,8 d offen. Keine Stützen.
    fuss = (x0, x1, y0, y1) Fußplatte 3 dick; schrauben = [(x, y)] M3 durch den Fuß; vorbohren = [(x, y)] Ø 2,6 x 10
    von der Fußseite in den Block (Schraube von außen durch die Wand); schlitz = halbe Breite für einen Abgang nach +y."""
    r = (d + PASS) / 2
    hy = r + KL_WAND
    p = Part(name, label, K.GRUEN)
    p.add(B(-w / 2, w / 2, -hy, hy, -Ls, KL_LIPPE * r))
    if fuss:
        p.add(B(fuss[0], fuss[1], fuss[2], fuss[3], -Ls, -Ls + 3.0))
    cut = [Cx(-w / 2 - 1, w / 2 + 1, 0.0, 0.0, 2 * r)]
    cut += [Cz(x, y, -Ls - 1, -Ls + 4, K.M3) for x, y in schrauben]
    cut += [Cz(x, y, -Ls - 1, -Ls + 10, K.M3_SELF) for x, y in vorbohren]
    if schlitz:
        cut.append(B(-schlitz, schlitz, 0.0, hy + 1, -schlitz, r + 1))
    p.cut(*cut)
    q = drehen(p, R, tuple(float(v) for v in mitte), name)
    q.klemme = dict(d=d, w=w, mitte=tuple(float(v) for v in mitte))
    return q


# ======================= Halter für die Bürkle-Teile =======================
R_AUF_OBEN = ((1, 0, 0), (0, 1, 0), (0, 0, 1))                   # Öffnung +Z
R_AUF_UNTEN = ((1, 0, 0), (0, -1, 0), (0, 0, -1))                # Öffnung -Z (Druck: umgedreht, Platte aufs Bett)
BOCK_T = 3.0
BOCK_U_Z = TB + K.FUSS_T + V.FUSS_PLUS + 0.2                     # Platte liegt auf den Riegelfüßen (8,6)
BOCK_O_Z = K.ZD                                                  # Oberkante Riegel oben (106)
BOCK_O_X = 15.3                                                  # halbe Flanschbreite: QV-Platten beginnen bei X ±15,5
BOCK_O_SX, BOCK_O_SZ = 12.75, 97.0                               # M3 selbstschneidend in die Riegel-Vorderseite (Riegel ab X ±10)
V0_PLATTE_Y = -26.0                                              # Vorderseite der QV-Bodenplatte (Y -26 .. -20)
NAHT_Y = (-60.0, -20.0)                                          # vorhandene Naht-Bodenschrauben (X 4,5) halten den Bock unten


def _winkel_klemme(n, nr, s, R, Ls):
    """Klemme am schlauchfreien Stück des Schenkels a (entlang X, zwischen Nabenwulst und Schlauchende)."""
    d, t, N = BU_D[nr], SP.BU[nr], NABE[n]
    bund = 1.35 * d / 2
    frei = t['L'] - d / 2 - SP.STECK[t['d']]
    w = min(6.0, frei - bund - 0.4)
    xm = N[0] + s * (bund + 0.2 + w / 2)
    return klemme('tmp', 'tmp', d, w, Ls, R, (xm, N[1], N[2]))


def bock_unten():
    """Hält beide unteren Winkel (Ablass): Platte auf den Riegelfüßen, verschraubt mit den 2 vorhandenen Naht-Bodenschrauben
    (Y -60 / -20, längere M3), 2 Ständer mit Klemme, Öffnung oben. Druck: Platte aufs Bett, ohne Stützen."""
    z0 = BOCK_U_Z
    p = Part('p3BockUnten', 'Bock unten: Halter W_hi_unten (8707-0006) + W_lo_unten (8707-0008), auf den 2 Naht-Bodenschrauben', K.GRUEN)
    for n, nr, s in (('W_hi_unten', '8707-0006', -1), ('W_lo_unten', '8707-0008', 1)):
        p.stages += _winkel_klemme(n, nr, s, R_AUF_OBEN, float(NABE[n][2]) - z0 - BOCK_T + 0.01).stages
    xn = V.NAHT_B / 2
    p.add(B(-19.0, 20.0, -65.0, RIEGEL_Y - 1.0, z0, z0 + BOCK_T), B(0.0, V.NAHT_B, RIEGEL_Y - 1.01, RIEGEL_Y + 5.0, z0, z0 + BOCK_T))
    p.cut(*[Cz(xn, y, z0 - 1, z0 + BOCK_T + 1, K.M3) for y in NAHT_Y])
    return p


def bock_oben():
    """Hält beide oberen Winkel (Zufuhr): Flansch 3 dick vor den Riegel-Enden (X ±15,3 = Lücke zwischen den QV-Platten),
    2 x M3 selbstschneidend in die Riegel-Vorderseiten (X ±12,75 / Z 97), 2 Stege nach vorn mit Klemme, Öffnung vorn.
    Über den Riegeln ist kein Platz (Mulde ab Z 107,7). Druck: Flansch aufs Bett, Stege stehen, ohne Stützen."""
    yf = RIEGEL_Y - BOCK_T
    p = Part('p3BockOben', 'Bock oben: Halter W_hi_oben (8707-0006) + W_lo_oben (8707-0008), Flansch an den Riegeln oben', K.GRUEN)
    for n, nr, s in (('W_hi_oben', '8707-0006', -1), ('W_lo_oben', '8707-0008', 1)):
        p.stages += _winkel_klemme(n, nr, s, R_AUF_MINUS_Y, yf + 0.01 - float(NABE[n][1])).stages
    z = float(NABE['W_hi_oben'][2])
    p.add(B(-BOCK_O_X, BOCK_O_X, yf, RIEGEL_Y, z - 5.8, BOCK_O_Z - 2.0))
    p.cut(B(-40.0, -BOCK_O_X, V0_PLATTE_Y - 0.3, RIEGEL_Y + 1, z - 20, z + 25), B(BOCK_O_X, 40.0, V0_PLATTE_Y - 0.3, RIEGEL_Y + 1, z - 20, z + 25),
          *[Cy(x, yf - 1, RIEGEL_Y + 1, BOCK_O_SZ, K.M3) for x in (-BOCK_O_SX, BOCK_O_SX)])
    return p


def halter_qv():
    return [bock_unten(), bock_oben(), bock_aussen('W_hi_ao', True), bock_aussen('W_hi_au', False)]


def halter_vorn():
    """W_lo_vorn (Schenkel b entlang +X) und Reduzierer (Mittelbund) an den Träger-Zungen, T_mix an der Frontwand."""
    out = []
    nr = '8707-0008'
    d, t, N = BU_D[nr], SP.BU[nr], NABE['W_lo_vorn']
    bund, frei = 1.35 * d / 2, SP.BU[nr]['L'] - BU_D[nr] / 2 - SP.STECK[8]
    w = min(6.0, frei - bund - 0.4)
    xm = N[0] + bund + 0.2 + w / 2
    hy = (d + PASS) / 2 + KL_WAND
    q = klemme('p3HalterWlovorn', 'Halter W_lo_vorn (Bürkle %s, Fuß an Träger-Zunge 1, 1 x M3 selbstschneidend)' % nr, d, w,
               ZUNGE[0][2] - N[1], R_AUF_MINUS_Y, (xm, N[1], N[2]), fuss=(-w / 2, w / 2 + 12.0, -hy, hy), schrauben=[(w / 2 + 7.0, 0.0)])
    q.loch = (xm + w / 2 + 7.0, float(N[2]))
    q.cut(B(N[0], N[0] + SP.SCHL[8]['r'] + 1.5, N[1] + (d + PASS) / 2 + 1.0, ZUNGE[0][2] + 1, N[2] - 20, N[2] + 20))   # Schlauch am Schenkel a
    out.append(q)
    M = (P['Red_lo.gross'] + P['Red_lo.klein']) / 2       # Mitte Reduzierer
    hy = (RED_BUND_D + PASS) / 2 + KL_WAND
    q = klemme('p3HalterRedlo', 'Halter Reduzierer (esska 189904080810, Klemme am Mittelbund Ø %.0f GESCHÄTZT, Fuß an Träger-Zunge 2)' % RED_BUND_D,
               RED_BUND_D, 5.0, ZUNGE[1][2] - M[1], R_AUF_MINUS_Y, tuple(M), fuss=(-2.5, 14.5, -hy, hy), schrauben=[(9.5, 0.0)])
    q.loch = (float(M[0]) + 9.5, float(M[2]))
    out.append(q)
    nr = '8705-0006'
    d, N = BU_D[nr], NABE['T_mix']
    w = SP.BU[nr]['L'] - 2 * SP.STECK[6]                  # freies Stück des Durchgangs (12)
    q = klemme('p3HalterTmix', 'Halter T_mix (Bürkle %s): klemmt als Schuh auf dem Naht-Rippenpaar vorn (X 0..13), keine Bohrung' % nr, d, w,
               N[1] - Y_VI - 0.2, R_AUF_PLUS_Y, tuple(N), schlitz=d / 2 + 0.3)
    yr = Y_VI + T + V.RIPPE_T                             # Innenseite des Rippenpaars (-140,2)
    xr = V.NAHT_B + V.RIPPE_R                             # rechte Flanke (13)
    hz = (d + PASS) / 2 + KL_WAND
    q.add(B(N[0] + w / 2 - 0.5, xr + 2.6, yr + 0.15, yr + 2.8, N[2] - hz, N[2] + hz),          # Steg über die Rippen
          B(xr + 0.1, xr + 2.6, Y_VI + 0.2, yr + 2.8, N[2] - hz, N[2] + hz))                    # rechte Wange
    q.cut(B(-0.15, xr + 0.1, Y_VI - 1, yr + 0.15, N[2] - hz - 1, N[2] + hz + 1))                 # Rippenpaar + Nahtlasche (0,1 Luft je Seite: klemmt)
    fl = ((T_NABE_D / 2) ** 2 - (d / 2) ** 2) ** 0.5 + 0.3
    q.cut(C((N[0] - fl, N[1], N[2]), (N[0] + fl, N[1], N[2]), T_NABE_D + 0.4),
          B(N[0] - fl, N[0] + fl, N[1], N[1] + 10.0, N[2] - T_NABE_D / 2 - 0.2, N[2] + T_NABE_D / 2 + 0.2))
    q.griff = (w / 2 - fl, w / 2 - (d / 2 + 0.3))
    out.append(q)
    out.append(halter_ylo())
    return out


def halter_ylo():
    """Y-Stück lo (30° gekippt): Klemme am waagerechten Arm 1, Steg nach hinten, Querbalken mit Nut klemmt auf der
    Wandrippe hinten X 66,4 (3 dick, 8 tief). Keine Bohrung. Druck: Balken (Wandseite) aufs Bett, Klemme oben."""
    nr = '8706-0008'
    d, N = BU_D[nr], NABE['Y_lo']
    xr = [c for wand, c, z0, z1 in V.WANDRIPPEN if wand == 'hinten' and 50 < c < 80][0]
    xm, w = N[0] + 16.05, 6.0                             # freies Stück von Arm 1 (bis 19,2 ab Nabe), rechts vom Schlauch an Arm 2
    yb = Y_HI - V.RIPPE_TIEF - 2.6                        # Balken-Vorderseite
    q = klemme('p3HalterYlo', 'Halter Y_lo (Bürkle %s): Klemme an Arm 1, klemmt auf der Wandrippe hinten X %.1f, keine Bohrung' % (nr, xr), d, w,
               yb + 0.01 - N[1], R_AUF_MINUS_Y, (xm, N[1], N[2]))
    q.add(B(xr - 4.0, xm + w / 2, yb, Y_HI - 0.2, N[2] - 5.0, N[2] + 5.0))
    q.cut(B(xr - V.RIPPE_D / 2 - 0.1, xr + V.RIPPE_D / 2 + 0.1, Y_HI - V.RIPPE_TIEF - 0.3, Y_HI + 1, N[2] - 6.0, N[2] + 6.0))
    return q


def bock_aussen(n, oben):
    """Winkel am QV-Außenende hi (W_hi_ao / W_hi_au): Klemme am Schenkel a, Platte über (oben) bzw. unter (unten) dem
    Schlauch, Flansch am freien Riegel-Ende links (X -110 .. -104,8), 1 x M3 selbstschneidend in den Riegel.
    Druck: Platte aufs Bett (oben: umgedreht), Klemme liegt mit waagerechter Bohrung darauf, ohne Stützen."""
    nr = '8707-0006'
    N = NABE[n]
    kl = _winkel_klemme(n, nr, 1, R_AUF_MINUS_Y, 9.0)     # Block bis Y -33
    x0, x1 = kl.klemme['mitte'][0] - kl.klemme['w'] / 2, kl.klemme['mitte'][0] + kl.klemme['w'] / 2
    za, zb = (N[2] + 5.0, N[2] + 13.0) if oben else (N[2] - 15.0, N[2] - 7.0)
    p = Part('p3Bock' + n.replace('_', ''), 'Bock außen %s: Halter %s (Bürkle %s), Flansch am Riegel-Ende links, 1 x M3' % ('oben' if oben else 'unten', n, nr), K.GRUEN)
    p.stages += kl.stages
    yn = N[1] + 6.0                                        # hinter der Winkel-Nabe (Wulst ragt über/unter die Platte)
    p.add(B(x0, x1, N[1] - 4.0, yn + 0.01, za, zb), B(AUSSEN_X0, x1, yn, V0_PLATTE_Y - 0.5, za, zb),
          B(AUSSEN_X0, AUSSEN_X1, V0_PLATTE_Y - 0.6, RIEGEL_Y, za, zb),
          B(x0, x1, N[1] - 4.0, N[1] + 9.0, N[2] + 4.0, za + 0.1) if oben else B(x0, x1, N[1] - 4.0, N[1] + 9.0, zb - 0.1, N[2] - 4.0))
    p.cut(Cy(AUSSEN_SX, V0_PLATTE_Y - 1, RIEGEL_Y + 1, (za + zb) / 2, K.M3))
    p.loch = (AUSSEN_SX, (za + zb) / 2)
    return p


AUSSEN_X0, AUSSEN_X1, AUSSEN_SX = -110.0, -104.8, -107.4  # freies Riegel-Ende links (QV-Platte ab X -104,5)


def _y_klemme(p, n, nr, gr):
    """Arm + Klemme an der Blende: hält den Stamm des Eingangs-Y hi. Klemme nach links (-X) offen, damit sie durchs
    V2-Fenster passt (Blende von außen stecken, Y danach von links einschnappen). Druck wie V2 (Innenseite unten)."""
    d, N = BU_D[nr], NABE[n]
    r = (d + PASS) / 2
    hy, rh = r + KL_WAND, SP.SCHL[gr]['r']
    y0, y1 = N[1] + 2.5, N[1] + 10.5                      # freies Stück des Stamms
    xa = N[0] + rh + 0.5                                  # Arm rechts neben dem Schlauch
    p.add(B(N[0] - KL_LIPPE * r, xa + 3.0, y0, y1, N[2] - hy, N[2] + hy),
          B(xa, xa + 3.0, y1 - 0.01, V.BL_Y_HI + 0.01, N[2] - 4.0, N[2] + 4.0))
    p.cut(Cy(N[0], y0 - 1, y1 + 1, N[2], 2 * r))
    return p


def blenden():
    """Alle Blenden passen in die vorhandenen V2-Fenster und auf die V2-Lochbilder (±20 / ±20)."""
    u, z = EIN_M
    hi, lo = P['ein_hi'], P['ein_lo']
    ei = Part('p3BlendeEingang', 'Doppelblende Eingang für das V2-Fenster: hi O2 außen / 6/12 innen (X %.0f), lo CPAP 22 außen / 8/14 innen (X %.0f), '
              'Arm mit Klemme für Y 8706-0007' % (hi[0], lo[0]), K.GRUEN)
    to, tc = anschluss('o2'), anschluss('cpap_pi')
    xc = lo[0] + 3.0                                      # CPAP außen 3 neben der Innentülle (Bohrung Ø 7,5 liegt in der Bohrung Ø 20,4)
    ei.add(V.xz(V.rr(K.BL_A / 2, K.BL_A / 2, K.BL_R, u, z), Y_HA, Y_HA + K.BL_T),
           V.xz(V.rr(K.BL_STECK / 2, K.BL_STECK / 2, K.FENSTER_R - 0.3, u, z), V.BL_Y_HI, Y_HA + 0.01),
           *to.koerper(hi[0], hi[2], Y_HA + K.BL_T, 1), *tc.koerper(xc, lo[2], Y_HA + K.BL_T, 1),
           C((hi[0], V.BL_Y_HI + 0.01, hi[2]), (hi[0], V.BL_Y_HI - SPF.HI_STECK, hi[2]), 8.0),          # glatte Tüllen ohne Wurzelfase: passen durchs Fenster
           C((lo[0], V.BL_Y_HI + 0.01, lo[2]), (lo[0], V.BL_Y_HI - SPF.LO_STECK, lo[2]), 10.0))
    ei.cut(Cy(hi[0], V.BL_Y_HI - SPF.HI_STECK - 1, Y_HA + K.BL_T + to.laenge + 1, hi[2], 2 * to.r_innen),
           Cy(lo[0], V.BL_Y_HI - SPF.LO_STECK - 1, Y_HA + K.BL_T - 0.5, lo[2], 7.5),
           Cy(xc, Y_HA + 1.0, Y_HA + K.BL_T + tc.laenge + 1, lo[2], 2 * tc.r_innen),
           *[Cy(u + dx, Y_HA - 1, Y_HA + K.BL_T + 1, z + dz, K.M3) for dx, dz in BL_ALT])
    _y_klemme(ei, 'Y_hi', '8706-0007', 6)
    ab = V._blende('p3BlendeAblass', 'Doppelblende Ablass: hi innen 6/12 (X -7,5), lo innen 8/14 (X 7,0), außen 8/14',
                   'hinten', ABL[0], ABL[1], 'qv14', ('qv', 'qv14'), xs=(ABL[0] - float(P['abl_hi'][0]), ABL[0] - float(P['abl_lo'][0])))
    # Patient: Winkeltülle 18 neben der Fenstermitte -> Blende von INNEN (Flansch 3 innen, CPAP-Tülle Ø 24 durchs Fenster 30)
    u, z = PAT_M
    w = P['patient']                                      # Wurzel der Winkeltülle (X -134, Y -138,5, Z 42; schlauchplan_fable.PAT_W)
    o = S.OBEN
    pa = Part('p3BlendePatient', 'Blende Patient von innen (Flansch 3 innen, links an der Ecksäule frei, CPAP 22 außen, Winkeltülle 6/12 bei X %.0f / Y %.1f), 2 x M3 in die rechten V2-Löcher' % (w[0], w[1]), K.GRUEN)
    ta = anschluss('cpap_pi')
    pa.add(B(u - 25.0, u + 24.4, Y_VI, Y_VI + 3.0, z - 25.0, z + 25.0),          # rechts 1,0 Luft zur Wandrippe X -91,1 (vorher 0,4)
           V.xz(V.rr(PAT_STECK / 2, (PAT_STECK - PAT_STECK_OBEN) / 2, K.FENSTER_R - 0.5, u, z - PAT_STECK_OBEN / 2), Y_VA, Y_VI + 0.01),
           *ta.koerper(u, z, Y_VA, -1),
           B(w[0] - 6.0, u + 6.0, Y_VI + 2.99, w[1] + 6.0, z - 6.0, z + 6.0),
           B(w[0] - 6.0, w[0] + 6.0, Y_VI + 2.99, w[1] + 6.0, z - 6.0, w[2]),
           *[Cy(u + dx, Y_VI + 2.99, Y_VI + 7.0, z + dz, 7.0) for dx, dz in PAT_NEU],      # Schraubdome (M3 selbstschneidend, 7 tief)
           S.tuelle(tuple(w), (0, 0, 1), o['bl'], o['bd']))
    bo = V.bohr(o['typ'])
    pa.cut(Cy(u, Y_VA - ta.laenge - 1, Y_VA + 1.0, z, 2 * ta.r_innen),
           Cy(u, Y_VA - 1.0, w[1], z, bo),
           # Drucklage: Block aufs Bett, außen (-Y) oben -> die Kanäle entlang X und Z liegen waagerecht: Tropfendach nach -Y
           *V.tropfen((w[0], w[1], z), (u, w[1], z), bo, (0, -1, 0)), *V.tropfen((w[0], w[1], z), (w[0], w[1], w[2] - 2.0), bo, (0, -1, 0)),
           Cz(w[0], w[1], w[2] - 2.0, w[2] + o['bl'] + 1, bo),
           *[Cy(u + dx, Y_VI - 1, Y_VI + 7.5, z + dz, K.M3_SELF) for dx, dz in PAT_NEU],
           # Ecksäule vorn links: PAT_SAEULE Luft, und zwar über den ganzen geraden Einsetzweg (Säule nach +Y verlängert)
           *[Cz(x, y, z - 30, z + 30, 2 * (V.POST_R + PAT_SAEULE)) for x, y in V.POST if x < 0 and y < 0],
           *[B(-IX - 1.0, x + V.POST_R + PAT_SAEULE, Y_VI - 1.0, y, z - 30, z + 30) for x, y in V.POST if x < 0 and y < 0])
    return [ei, ab, pa]


# ======================= Träger, OCS lo, Pi =======================
OCS_LO_TEILE, OCS_LO_TUELLEN, OCS_LO_SCHRAUBEN = V.ocs_setzen('Lo', V.OCS_LO, V.R_TRAEGER_LO, OCS_LO_X, OCS_LO_Y)


def ocs_lo():
    return [V._kopie(q, 'p3' + q.name[2:], q.label + ' (40 nach rechts, Sensor 180° gedreht: Einlass rechts)') for q in OCS_LO_TEILE]


def traeger(loecher=()):
    """Träger für OCS hi + lo: bis X 124, Oberkante Z 50, ohne Sammler-Arme. 2 Zungen bis Z 97 tragen die Halter für
    W_lo_vorn und den Reduzierer. Druck: Fuß aufs Bett, Platte und Zungen stehen senkrecht."""
    x0, zt = -128.0, SP.Q['Traeger'][5]
    p = Part('p3Traeger', 'OCS-Träger hi + lo (bis X 124, Oberkante Z 50, 2 Zungen für Halter)', K.HELL)
    p.add(B(x0, 30.0, Y_TR, Y_TR + 3.0, TB, zt), B(29.99, TR_X1, OCS_LO_Y, Y_TR + 3.0, TB, zt),
          B(x0, TR_X1, Y_TR + 2.99, Y_TR + 12.0, TB, TB + V.TR_FUSS_T),
          *[V.yz([(Y_TR + 2.99, TB + 3.99), (Y_TR + 12.0, TB + 3.99), (Y_TR + 2.99, 30.0)], x - 2.0, x + 2.0) for x in (-90.0, -40.0, 40.0, 100.0)],
          *[B(a, b, y, Y_TR + 3.0, zt - 0.01, ZUNGE_Z) for a, b, y in ZUNGE],
          *[V.yz([(Y_TR + 2.99, TB + 3.99), (Y_TR + 12.0, TB + 3.99), (Y_TR + 2.99, ZUNGE_Z - 5.0)], (a + b) / 2 + 4.0, (a + b) / 2 + 8.0) for a, b, y in ZUNGE])
    cut = [B(-3.5, V.NAHT_B + 0.5, Y_TR - 1.0, Y_TR + 13.0, TB - 1, TB + T + 0.4)]
    cut += [Cz(x, y, TB - 1, TB + V.DOM_H + 0.2, V.DOM_D + V.DOM_TASCHE) for x, y in V.TR_DOM]
    cut += [Cz(x, y, TB - 1, TB + V.TR_FUSS_T + 1, K.M3) for x, y in V.TR_DOM]
    cut += [Cy(x, Y_TR - 2, Y_TR + 4, z, K.M3) for x, _, z in V.OCS_SCHRAUBEN['Hi'] + OCS_LO_SCHRAUBEN]
    cut += [Cy(x, Y_TR - 2, Y_TR + 4, z, K.M3_SELF) for x, z in loecher]
    p.cut(*cut)
    return p


PI_PLATTE_Z = (PI_BOX[4], PI_BOX[4] + 2.4)
PI_BOLZEN = [(PI_BOX[0] + 3.5 + dx, PI_BOX[2] + 3.5 + dy) for dx in (0.0, 58.0) for dy in (0.0, 49.0)]
PI_RIEGEL_X = (95.0, 106.0)                              # M3 selbstschneidend von oben in den Riegel oben R
PI_WANDBOLZEN = [(y, z) for s, y, z in V._platine_bolzen() if s > 0 and z > 60]      # die 2 oberen V2-Pi-Bolzen der rechten Wand (Y -30 / 28, Z 69,5)
PI_HUELSE = 3.0


def pi_traeger():
    """Platte flach über QV lo: liegt auf dem Riegel oben R (2 x M3 von oben), 2 Laschen nach unten auf die 2 oberen
    vorhandenen Pi-Bolzen der rechten Wand (M2,5 in die Bolzenbohrung Ø 2,2). Keine neue Bohrung in der Wanne.
    Druck: umgedreht (Plattenoberseite aufs Bett), Laschen nach oben, ohne Stützen. Pi auf 4 losen Hülsen Ø 6 x 3."""
    x0, x1, y0, y1 = PI_BOX[:4]
    z0, z1 = PI_PLATTE_Z
    xb = IX - V.BOLZEN_H                                 # Bolzen-Stirnfläche (143,6)
    p = Part('p3PiTraeger', 'Pi-Träger flach über QV lo (Platte 2,4, 2 Laschen auf die vorhandenen Pi-Bolzen, 2 x M3 in Riegel oben R)', K.HELL)
    ymax = max(y for y, z in PI_WANDBOLZEN) + 4.0
    p.add(B(x0, xb, y0, y1, z0, z1), B(xb - 9.0, xb, y1 - 0.01, ymax, z0, z1),
          *[B(xb - 2.4, xb, y - 4.0, y + 4.0, z - 5.5, z0 + 0.01) for y, z in PI_WANDBOLZEN])
    p.cut(*[Cz(x, y, z0 - 1, z1 + 1, 2.9) for x, y in PI_BOLZEN],
          *[Cz(x, RIEGEL_Y + K.BOCK_T / 2, z0 - 1, z1 + 1, K.M3) for x in PI_RIEGEL_X],
          *[Cx(xb - 4, xb + 1, y, z, 2.9) for y, z in PI_WANDBOLZEN])
    out = [p]
    for i, (x, y) in enumerate(PI_BOLZEN):
        h = Part('p3PiHuelse%d' % (i + 1), 'Distanzhülse Pi Ø 6 x %g (M2,5)' % PI_HUELSE, K.HELL)
        h.add(Cz(x, y, z1, z1 + PI_HUELSE, 6.0))
        h.cut(Cz(x, y, z1 - 1, z1 + PI_HUELSE + 1, 2.9))
        out.append(h)
    d = Part('p3Pi', 'Raspberry Pi flach über QV lo (Dummy 85 x 56, Bauteile oben)', (0.35, 0.62, 0.45), printed=False)
    d.add(B(x0, x1, y0, y1, z1 + PI_HUELSE, PI_BOX[5]))
    return out + [d]


def pi_traeger_komplett():
    """05.12.: Pi-Träger + 4 Hülsen Ø 6 x 3 als EIN Teil (Hülsen als Dome auf der Platte, Review 04.12. Nr. 7).
    Druck: umgedreht wie bisher (Laschen nach oben); die Dome stehen dann auf dem Bett, die Platte liegt 3 darüber
    -> Stützen nur vom Bett unter der Platte (Pi-Seite, Oberfläche egal). Alte Teile: pi_traeger()."""
    t = pi_traeger()
    p = t[0]
    p.name, p.label = 'p3PiTraegerKomplett', 'Pi-Träger komplett: Platte 2,4 + 4 Dome Ø 6 x %g (M2,5), 2 Laschen, 2 x M3 in den Riegel oben' % PI_HUELSE
    z1 = PI_PLATTE_Z[1]
    p.add(*[Cz(x, y, z1 - 0.01, z1 + PI_HUELSE, 6.0) for x, y in PI_BOLZEN])
    p.cut(*[Cz(x, y, PI_PLATTE_Z[0] - 1, z1 + PI_HUELSE + 1, 2.9) for x, y in PI_BOLZEN])
    return [p, t[-1]]


# ======================= Riegel =======================
RIEGEL_KLINKE = SPF.RIEGEL_KLINKE_X                      # linke Riegel-Enden bis X -104,5 ausgeklinkt: dort laufen die hi-Schläuche


def riegel(ha):
    """V2-Riegel + Vorbohrungen Ø 2,6 (Bock oben, Böcke außen, Pi-Träger) + Ausklinkung links für die hi-Schläuche.
    Riegel unten R bleibt V2. Die Riegel sind lose Druckteile (nicht die Wanne)."""
    lo = {q.name: q.loch for q in ha}
    out = []
    for s, n in ((-1, 'L'), (1, 'R')):
        p = V._kopie(V.riegel_oben(s), 'p3RiegelO%s' % n, 'Riegel oben %s (V2 + Vorbohrungen%s)' % (n, ', Ausklinkung links unten' if s < 0 else ', 2 x Pi-Träger'))
        cut = [Cy(s * BOCK_O_SX, RIEGEL_Y - 1, RIEGEL_Y + K.BOCK_T + 1, BOCK_O_SZ, K.M3_SELF)]
        if s > 0:
            cut += [Cz(x, RIEGEL_Y + K.BOCK_T / 2, BOCK_O_Z - 9.0, BOCK_O_Z + 1, K.M3_SELF) for x in PI_RIEGEL_X]
        else:
            x, z = lo['p3BockWhiao']
            cut += [Cy(x, RIEGEL_Y - 1, RIEGEL_Y + K.BOCK_T + 1, z, K.M3_SELF), B(-111.0, RIEGEL_KLINKE, RIEGEL_Y - 1, RIEGEL_Y + K.BOCK_T + 1, 83.0, 88.5)]
        p.cut(*cut)
        out.append(p)
    x, z = lo['p3BockWhiau']
    p = V._kopie(V.riegel_unten(-1), 'p3RiegelUL', 'Riegel unten L (V2 + Vorbohrung Bock außen, Ausklinkung links oben inkl. Rippe)')
    p.cut(Cy(x, RIEGEL_Y - 1, RIEGEL_Y + K.BOCK_T + 1, z, K.M3_SELF), B(-111.0, RIEGEL_KLINKE, RIEGEL_Y - 1, 32.0, 29.5, 42.0))
    out.append(p)
    return out


def riegel_oben_balken(ha):
    """05.12.: Riegel oben L + R + Bock oben als EIN Balken über beide QVs (Review 04.12. Nr. 1), X -110 .. 110.
    Anschraubleiste für Bock außen oben (Vorbohrung links) und Pi-Träger (2 Vorbohrungen von oben), hängt an den
    2 oberen Amboss-Schrauben je QV (4 x M3 x 20 von hinten). Die 2 x M3 des Bocks oben entfallen.
    Einsetzen: von oben über beide Hohlräder absenken (Ausschnitte unten offen), Flansch in die Lücke der QV-Platten.
    Druck: Rückseite (+Y) aufs Bett, Flansch und Klemmen stehen, ohne Stützen. Alte Teile: riegel(), bock_oben()."""
    lo = {q.name: q.loch for q in ha}
    yf = RIEGEL_Y - BOCK_T
    p = Part('p3RiegelOben', 'Riegel oben als Balken über beide QVs mit Bock oben (W_hi_oben + W_lo_oben), 4 x M3 x 20 an den oberen Amboss-Ecken', K.HELL)
    for n, nr, s in (('W_hi_oben', '8707-0006', -1), ('W_lo_oben', '8707-0008', 1)):
        p.stages += _winkel_klemme(n, nr, s, R_AUF_MINUS_Y, yf + 0.01 - float(NABE[n][1])).stages
    z = float(NABE['W_hi_oben'][2])
    p.add(B(-BOCK_O_X, BOCK_O_X, yf, RIEGEL_Y + 0.01, z - 5.8, BOCK_O_Z - 2.0))
    p.cut(B(-40.0, -BOCK_O_X, V0_PLATTE_Y - 0.3, RIEGEL_Y + 1, z - 20, z + 25), B(BOCK_O_X, 40.0, V0_PLATTE_Y - 0.3, RIEGEL_Y + 1, z - 20, z + 25))
    for s in (-1, 1):
        p.stages += V.riegel_oben(s).stages
    p.add(B(-S.QX + K.BOCK_HX - 0.01, S.QX - K.BOCK_HX + 0.01, RIEGEL_Y, RIEGEL_Y + K.BOCK_T, V.V0.RIEGEL_O, K.ZD))      # Brücke zwischen L und R
    x, z = lo['p3BockWhiao']
    p.cut(*[Cz(x_, RIEGEL_Y + K.BOCK_T / 2, BOCK_O_Z - 9.0, BOCK_O_Z + 1, K.M3_SELF) for x_ in PI_RIEGEL_X],
          Cy(x, RIEGEL_Y - 1, RIEGEL_Y + K.BOCK_T + 1, z, K.M3_SELF), B(-111.0, RIEGEL_KLINKE, RIEGEL_Y - 1, RIEGEL_Y + K.BOCK_T + 1, 83.0, 88.5))
    return p


# ======================= alles =======================
V2_WEG = ('p2Splitter', 'p2WAblass', 'p2WZufuhr', 'p2Sammler', 'p2Schlauch', 'p2Blende', 'p2Traeger', 'p2RiegelO', 'p2RiegelUL',
          'p2OCSHalterLo', 'p2OCSLo', 'p2Pi')              # ersetzt oder entfallen ('p2Pi' trifft nicht 'p2Pico')


def _weg(name):
    return any(name.startswith(w) for w in V2_WEG) and not name.startswith('p2Pico')


ALT = ('p3RiegelOL', 'p3RiegelOR', 'p3BockOben', 'p3PiTraeger', 'p3PiHuelse')      # 05.12. ersetzt durch p3RiegelOben / p3PiTraegerKomplett


def _alt(name):
    return name in ALT or name.startswith('p3PiHuelse')


def _alle():
    """Alle V3-Teile inkl. der am 05.12. zusammengefassten Einzelteile (für alte Druckplatten)."""
    hq, hv = halter_qv(), halter_vorn()
    wh = [q for q in hq if q.name.startswith('p3BockW')]
    out = [V._gruppe(q, 'riegel') for q in riegel(wh) + [riegel_oben_balken(wh)]]
    out.append(V._gruppe(traeger([q.loch for q in hv if hasattr(q, 'loch')]), 'traeger'))
    out += [V._gruppe(q, 'ocsLo') for q in ocs_lo()]
    out += [V._gruppe(q, 'pi') for q in pi_traeger()[:-1] + pi_traeger_komplett()]
    out += [V._gruppe(q, 'blenden') for q in blenden()]
    out += [V._gruppe(q, 'halter') for q in hq + hv]
    return out


def neu():
    """Nur die Teile, die V3 neu baut oder ändert (Gruppe als Attribut). Seit 05.12. mit Balken und Pi-Träger komplett."""
    return [q for q in _alle() if not _alt(q.name)]


def alt():
    """Die am 05.12. ersetzten Einzelteile (Riegel oben L/R, Bock oben, Pi-Träger + 4 Hülsen): gedruckt vorhanden."""
    return [q for q in _alle() if _alt(q.name)]


def teile():
    t = [p for p in V.teile() if not _weg(p.name) and getattr(p, 'var', None) is None]
    t += neu()
    namen = [p.name for p in t]
    assert len(namen) == len(set(namen)), 'Teilnamen doppelt'
    return t


def bauen():
    """Für build.py (FeatureScript): ohne Freiräume, Klappe wie V2. Schläuche und Bürkle-Teile sind keine Teile."""
    return [p for p in teile() if getattr(p, 'zustand', None) in (None, V.KLAPPE_ONSHAPE) and not p.name.endswith('Frei')]
