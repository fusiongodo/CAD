"""Schlauchplan V3 (fable), Run 3 (02.12.2026): Führung für die VORHANDENEN V2-Wannen (schon gedruckt).

schlauchplan.py bleibt unverändert: dieses Modul importiert es und ändert Ports, Bürkle-Lagen, Topologie und Quader
nur im Speicher. Router, Ausrunden (Linie + Radius) und Prüfung kommen von dort.

Änderungen gegenüber schlauchplan.py:
- Eingang hi + lo durch das V2-Doppelfenster hinten links (Mitte X -101,5 / Z 48). hi: gerade Tülle X -112 / Z 58.
  lo: gerade Tülle X -92 / Z 42. Das eigene lo-Fenster hinten rechts entfällt.
- hi: Y 8706-0007 in der Gasse X -112. Ein 90°-Schlauchbogen in den Nehmer passt dort nicht (bräuchte X <= -119,5),
  darum 2 weitere Winkel 8707-0006 am QV-Außenende (W_hi_ao / W_hi_au). Je ein Bogen R 24 in der Ebene X -112.
- lo: Schlauch 8x14 quer hinter den QVs nach rechts. Y 8706-0008 liegt waagerecht hinter QV lo, Stamm nach links,
  geklemmt auf die Wandrippe hinten X 66,4. Von dort 2 Schläuche durch die rechte Gasse in den Nehmer.
- Pi-Träger-Bein an der rechten Wand als Hindernis.

python3 schlauchplan_fable.py  (zeigt Fehler und Längen)
"""
import math
import numpy as np
import schlauchplan as SP

X_HI, Z_HI, HI_STECK = -112.0, 56.0, 9.0         # Innentülle hi (glatt Ø 8, 10,5 lang)
X_LO, Z_LO, LO_STECK = -92.0, 57.0, 9.0          # Innentülle lo (glatt Ø 10, 9 lang)
Y_HI_Y = 21.5                                    # Nabe Y-Stück hi
Y_LO_NABE = (66.4 + 7.15, 19.8, SP.ZO)           # Y-Stück lo, 30° gekippt: Arm 1 waagerecht auf Höhe des oberen QV-Strangs            # Y-Stück lo: freies Stammstück mittig über der Wandrippe X 66,4
PI_BEIN = [(141.2, 143.6, -34.0, -26.0, 64.0, 108.4), (141.2, 143.6, 24.0, 32.0, 64.0, 108.4)]   # 2 Laschen auf den oberen Pi-Bolzen
TY, ZO, ZU = SP.TY, SP.ZO, SP.ZU


def _weg(name):
    for k in [k for k in SP.PO if k.split('.')[0] == name]:
        del SP.PO[k]
    SP.KAPSELN[:] = [k for k in SP.KAPSELN if k[0] != name]
    SP.BUERKLE[:] = [b for b in SP.BUERKLE if b[1] != name]


def _winkel_richtung(tip, h1, hub, arm, R):
    """Ebene (Y, Z): Schlauch verlässt den Y-Arm bei tip mit Richtung h1, ein Bogen R, dann gerade in den Winkelschenkel
    (Länge arm ab Nabe hub). Liefert die Einlaufrichtung h2 (Schenkel b zeigt nach -h2) und die gerade Länge."""
    L = lambda h: np.array([-h[1], h[0]])
    best = None
    for phi in np.radians(np.arange(-45.0, 45.0, 0.01)):
        c, s = math.cos(phi), math.sin(phi)
        h2 = np.array([c * h1[0] - s * h1[1], s * h1[0] + c * h1[1]])
        sg = 1.0 if phi > 0 else -1.0
        end = tip + sg * R * (L(h1) - L(h2))
        l = float((hub - end) @ h2)
        res = float(np.linalg.norm(hub - end - l * h2))
        if l >= arm + 0.8 and (best is None or res < best[0]):
            best = (res, h2, l - arm, math.degrees(phi))
    return best


# ---------- Eingänge ----------
SP.port('ein_hi', (X_HI, 56.8, Z_HI), (0, -1, 0), HI_STECK, 6)
SP.port('ein_lo', (X_LO, 56.8, Z_LO), (0, -1, 0), LO_STECK, 8)
# 03.12.: Patient-Winkeltülle 2 nach rechts / 2,5 nach hinten. Bei X -136 / Y -141 lag der Schlauch 6/12 (r 6) 1,9 in der
# Ecksäule vorn links (Achse X -144,6 / Y -147,2, r 6,5). Neu: 13,7 Achsabstand = 1,2 Luft. 2 x R 24 zum OCS-mix-Auslass bleibt (48,2).
PAT_W = (-134.0, -138.5, 42.0)
SP.port('patient', PAT_W, (0, 0, 1), 12.0, 6)
for n in ('Y_hi', 'Y_lo'):
    _weg(n)
SP.y_stueck('Y_hi', '8706-0007', (X_HI, Y_HI_Y, Z_HI), (0, 1, 0), (0, 0, 1))
_c, _s = math.cos(math.radians(30)), math.sin(math.radians(30))
SP.y_stueck('Y_lo', '8706-0008', Y_LO_NABE, (-_c, 0, _s), (_s, 0, _c))      # Stamm nach links oben, Arm 1 = +X, Arm 2 = 60° nach rechts unten
# ---------- hi: Winkel am QV-Außenende, Schenkel b in der Ebene X = X_HI ----------
t = SP.BU['8706-0007']
arm_y = (t['b'] - t['h']) / 2 / math.sin(math.radians(30))
arm_w = SP.BU['8707-0006']['L'] - SP.BU['8707-0006']['h'] / 2
LOESUNG = {}
for n, z, sz in (('W_hi_ao', ZO, 1.0), ('W_hi_au', ZU, -1.0)):
    h1 = np.array([-math.cos(math.radians(30)), sz * math.sin(math.radians(30))])
    tip = np.array([Y_HI_Y, Z_HI]) + arm_y * h1
    res, h2, gerade, phi = _winkel_richtung(tip, h1, np.array([TY, z]), arm_w, SP.SCHL[6]['R'])
    LOESUNG[n] = dict(rest=round(res, 3), gerade=round(gerade, 2), knick=round(phi, 2))
    SP.winkel(n, '8707-0006', (X_HI, TY, z), (1, 0, 0), (0.0, -h2[0], -h2[1]))
# ---------- Topologie ----------
ERSATZ = {
    'QV hi oben Durchgang': ('W_hi_ao.a', 'W_hi_oben.a', 6, 'qv'),
    'QV hi unten Durchgang': ('W_hi_au.a', 'W_hi_unten.a', 6, 'qv'),
    'QV hi oben (Zufuhr)': ('Y_hi.arm1', 'W_hi_ao.b', 6, 'route'),
    'QV hi unten (Ablass)': ('Y_hi.arm2', 'W_hi_au.b', 6, 'route'),
}
# Stützpunkte (kein Bauteil): teilen zwei lange Schläuche in je zwei Abschnitte mit klaren Bögen. Je Paar derselbe Punkt,
# die Richtungen zeigen in den jeweiligen Abschnitt.
Y_QUER, Z_QUER = 19.8, 113.0                      # Querleitung lo: Steigrohr bei X -92, oben quer auf Z 113
SP.port('VPq.a', (-50.0, Y_QUER, Z_QUER), (-1, 0, 0), 0.0, 8)
SP.port('VPq.b', (-50.0, Y_QUER, Z_QUER), (1, 0, 0), 0.0, 8)
X_GASSE = 136.5                                   # unterer lo-Strang: Arm 2 (60° abwärts) -> waagerecht auf Z 37,5 -> Gasse X 136,5 -> Nehmer
SP.R_AUSNAHME['QV lo unten Zulauf'] = 22.0        # 2 Bögen R 22 (statt 28), der letzte Bogen R 20 wie im Original
SP.port('VPu.a', (X_GASSE, -10.0, ZU), (0, 1, 0), 0.0, 8)
SP.port('VPu.b', (X_GASSE, -10.0, ZU), (0, -1, 0), 0.0, 8)
SP.VERBINDUNGEN[:] = [(v[0],) + ERSATZ.get(v[0], v[1:]) for v in SP.VERBINDUNGEN]
# Querleitung lo zuletzt: sie weicht dann den Ablass-Schläuchen in der Mitte aus
SP.VERBINDUNGEN[:] = [v for v in SP.VERBINDUNGEN if v[0] not in ('Eingang lo', 'QV lo unten (Ablass)')] + [
    ('QV lo unten Zulauf', 'Y_lo.arm2', 'VPu.a', 8, 'route'), ('QV lo unten (Ablass)', 'VPu.b', 'qv_lo_u_aussen', 8, 'route'),
    ('Eingang lo Steigrohr', 'ein_lo', 'VPq.a', 8, 'route'), ('Eingang lo quer', 'VPq.b', 'Y_lo.stamm', 8, 'route')]
# ---------- Quader ----------
for k in ('Blende_EinHi', 'Blende_EinLo'):
    SP.Q.pop(k, None)
for _i, _b in enumerate(PI_BEIN):
    SP.Q['Pi_Bein%d' % (_i + 1)] = _b
# Riegel L: linke Enden sind in V3 ausgeklinkt (p3RiegelOL / p3RiegelUL), dort laufen die hi-Schläuche durch
RIEGEL_KLINKE_X = -104.5
for k, z in (('Riegel_OL', None), ('Riegel_UL', None)):
    b = SP.Q[k]
    SP.Q[k] = (RIEGEL_KLINKE_X,) + tuple(b[1:])
SP.VERSCHIEBUNG[:] = [v for v in SP.VERSCHIEBUNG if not v[0].startswith(('Tülle Eingang hi', 'Eingang lo', 'Y-Stück'))] + [
    ('Eingang hi + lo (Run 3)', 'eigene Fenster X -121 und X 123', 'V2-Doppelfenster X -101,5 / Z 48: hi X -112 / Z 56, lo X -92 / Z 57', 'V2-Wannen sind gedruckt'),
    ('Y-Stück hi', 'X -121', 'X -112 / Y 21,5 / Z 56 + 2 Winkel 8707-0006 außen am QV', 'Schlauchbogen in den Nehmer passt bei X -112 nicht'),
    ('Y-Stück lo', 'rechte Gasse X 124,5', 'waagerecht hinter QV lo (X 73,6 / Y 19,8 / Z 86,5, 30° gekippt), Zuleitung quer hinter den QVs', 'lo kommt durchs linke Fenster'),
]

if __name__ == '__main__':
    print('Winkel hi außen:', LOESUNG)
    erg, f_route = SP.verlegen()
    fehler = f_route + SP.pruefen(erg)
    for n, f in enumerate(fehler):
        print('%2d %-9s %-26s %s' % ((n + 1,) + f[:3]))
    print('%d Fehler' % len(fehler))
    for s_ in erg:
        if s_['art'] == 'route':
            print('  %-24s Ecken %s' % (s_['name'], np.round(s_['ecken'], 0).tolist()))
    print('Schlauch 6x12: %.0f mm, 8x14: %.0f mm' % (sum(s['L'] for s in erg if s['gr'] == 6), sum(s['L'] for s in erg if s['gr'] == 8)))
    from collections import Counter
    print('Bürkle:', dict(Counter(nr for nr, _ in SP.BUERKLE)))
