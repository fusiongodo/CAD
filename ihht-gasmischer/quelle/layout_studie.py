"""Anordnungsstudie Produktkasten (01.12.2026): flacher, schmaler, tiefer, näher am Goldenen Schnitt.

Eigenes Skript, ändert nichts am ausgearbeiteten Modell (teile/produktkasten.py). Vereinfachte Annahmen:
- Baugruppen als Hüllquader, Maße aus dem Modell gemessen (Stand 01.12.): QV + Formstücke 120 x 121 x 102,
  OCS mit Halter je 32 x 122 x 36 (lo 30 x 80 x 33), Pi auf Bolzen 85 x 70 x 25, Pico 90 x 64 x 17,
  Step-down mit Freiraum 108 x 39 x 26, WAGO mit Einführseite 14 x 21 x 17, DC-Buchse innen Ø 18 x 30,
  Blende mit Innentülle 50 x 50 x 35, Display-Klappe mit Mulde 190 x 140 x 21 (+ Deckel 2,4).
- Schläuche nicht einzeln: Schlauchzonen 20–30 mm zwischen den Schichten (8/14, R 28 braucht in der Ebene ~30).
- QVs bleiben wie sie sind (Achse in Y, 102 hoch): sie bestimmen die Mindesthöhe 2,4 + 102 + 3 + 21 + 2,4 ≈ 131.
- Breite mindestens ≈ 212 wegen der Display-Klappe (190 + Wände + Rahmendome).
Prüft: alle Blöcke in der Hülle, keine Überlappung fester Blöcke.

python3 layout_studie.py -> ../ansicht/layout_studie.html
"""
import json, os, itertools

HERE = os.path.dirname(os.path.abspath(__file__))
PHI = (1 + 5 ** 0.5) / 2
W_ = 2.4                                    # Wand, Boden, Deckel

FARBE = {'qv': (0.93, 0.6, 0.25), 'ocs': (0.45, 0.68, 0.92), 'elektronik': (0.35, 0.62, 0.45), 'strom': (0.2, 0.4, 0.25),
         'anschluss': (0.25, 0.55, 0.35), 'display': (0.15, 0.15, 0.18), 'zone': (0.75, 0.85, 0.95), 'reserve': (0.95, 0.9, 0.6)}
FEST = {'qv', 'ocs', 'elektronik', 'strom', 'anschluss', 'display'}


class V:
    def __init__(s, key, name, idee, W, D, H):
        s.key, s.name, s.idee, s.W, s.D, s.H, s.b = key, name, idee, W, D, H, []

    def blk(s, name, kat, x, y, z, dx, dy, dz, innen=True):
        """Block in Innenkoordinaten (0 = Innenecke vorn links unten), sonst Außenkoordinaten."""
        o = W_ if innen else 0.0
        s.b.append(dict(name=name, kat=kat, lo=[x + o, y + o, z + o], hi=[x + o + dx, y + o + dy, z + o + dz]))

    def display(s, x0, y0=0.0):
        s.blk('Display-Klappe + Mulde', 'display', x0, y0, s.H - 2 * W_ - 21.0, 190.0, 140.0, 21.0)

    def pruefen(s):
        f = []
        for b in s.b:
            if any(b['lo'][i] < -1e-6 for i in range(3)) or b['hi'][0] > s.W + 1e-6 or b['hi'][1] > s.D + 1e-6 or b['hi'][2] > s.H + 1e-6:
                f.append('%s ragt aus der Hülle' % b['name'])
        for a, c in itertools.combinations([b for b in s.b if b['kat'] in FEST], 2):
            if all(min(a['hi'][i], c['hi'][i]) - max(a['lo'][i], c['lo'][i]) > 0.05 for i in range(3)):
                f.append('%s <-> %s' % (a['name'], c['name']))
        return f


def verhaeltnis(a, b):
    r = max(a, b) / min(a, b)
    return r, (r / PHI - 1) * 100


varianten = []

# ---------------- V0: Ist-Stand (gemessen, zentriert -> Außenecke) ----------------
v = V('V0', 'Ist (Stand 01.12.)', 'QVs nebeneinander, OCS auf dem Zwischenboden darüber, Elektronik im Aufsatz, Display-Klappe oben.', 246.0, 165.0, 208.4)
for name, kat, lo, hi in [
        ('QV hi + Formstücke', 'qv', (-119.5, -72.6, 2.4), (-0.5, 48.0, 106.0)), ('QV lo + Formstücke', 'qv', (0.5, -72.6, 2.4), (119.5, 48.0, 106.0)),
        ('Zwischenboden', 'zone', (-114.0, -73.5, 106.0), (114.0, 73.5, 109.0)),
        ('OCS hi', 'ocs', (-70.4, -71.8, 109.0), (-38.5, 48.8, 144.5)), ('OCS lo', 'ocs', (39.5, -74.0, 109.0), (69.8, 5.1, 141.7)),
        ('OCS Mix', 'ocs', (-20.2, 45.5, 109.0), (100.2, 79.5, 144.5)), ('T-Stück', 'ocs', (-18.0, 10.5, 109.0), (5.0, 44.5, 136.0)),
        ('Pi', 'elektronik', (-100.0, -40.0, 158.0), (-15.0, 30.0, 183.0)), ('Pico', 'elektronik', (0.0, -37.0, 158.0), (90.0, 27.0, 175.0)),
        ('Step-down', 'strom', (23.0, 30.0, 158.0), (76.0, 69.0, 179.0)), ('DC-Buchse', 'strom', (91.0, 50.1, 166.0), (109.0, 80.1, 184.0)),
        ('Display-Klappe + Mulde', 'display', (-98.6, -76.7, 185.4), (85.0, 60.5, 208.4)),
        ('Blende Ablass hi', 'anschluss', (-110.0, 66.3, 75.0), (-60.0, 80.1, 125.0)), ('Blende Eingang hi', 'anschluss', (-55.0, 63.0, 35.0), (-5.0, 80.1, 85.0)),
        ('Blende Eingang lo', 'anschluss', (5.0, 63.0, 35.0), (55.0, 80.1, 85.0)), ('Blende Ablass lo', 'anschluss', (60.0, 66.3, 75.0), (110.0, 80.1, 125.0)),
        ('Blende Patient', 'anschluss', (60.0, -80.1, 95.0), (110.0, -68.3, 145.0))]:
    v.b.append(dict(name=name, kat=kat, lo=[lo[0] + 123.0, lo[1] + 82.5, lo[2]], hi=[hi[0] + 123.0, hi[1] + 82.5, hi[2]]))
varianten.append(v)

H = 131.0                                      # QV-Höhe + Display-Mulde
# ---------------- V1: flach, QVs nebeneinander, Rückenschicht ----------------
v = V('V1', 'Flach mit Rückenschicht', 'QVs nebeneinander wie heute, dahinter eine stehende Platte: vorn die 3 OCS übereinander und der Pico, '
      'hinten Pi, Step-down, WAGO und die Anschlüsse; Patient rechts. Nur die Höhe sinkt, die Breite bleibt.', 246.0, 233.8, H)
iw, di = v.W - 2 * W_, v.D - 2 * W_
v.blk('QV hi + Formstücke', 'qv', 0, 0, 0, 120, 121, 102); v.blk('QV lo + Formstücke', 'qv', iw - 120, 0, 0, 120, 121, 102)
v.blk('Schlauchzone QV -> OCS', 'zone', 0, 121, 0, iw, 30, 102)
v.blk('OCS hi', 'ocs', 4, 151, 4, 122, 36, 32); v.blk('OCS lo', 'ocs', 4, 151, 40, 80, 33, 30); v.blk('OCS Mix', 'ocs', 4, 151, 74, 122, 36, 32)
v.blk('T-Stück', 'ocs', 90, 151, 40, 25, 35, 27); v.blk('Pico (stehend)', 'elektronik', 128, 172, 10, 90, 17, 64)
v.blk('Blende Patient (rechts)', 'anschluss', iw - 35, 121, 55, 35, 50, 50)
v.blk('Platte', 'zone', 0, 190, 0, iw, 3, 126.2)
v.blk('Pi (stehend)', 'elektronik', 10, 193, 56, 85, 25, 70); v.blk('Step-down + Freiraum', 'strom', 110, 193, 80, 108, 21, 39)
v.blk('WAGO', 'strom', 222, 193, 80, 14, 21, 17); v.blk('DC-Buchse innen', 'strom', 98, di - 30, 58, 18, 30, 18)
for i in range(4):
    v.blk('Blende %d hinten' % (i + 1), 'anschluss', 10 + i * 57, di - 35, 5, 50, 35, 50)
v.display((iw - 190) / 2)
varianten.append(v)

# ---------------- V2: Tandem ----------------
def tandem(v, reserve=0.0):
    iw = v.W - 2 * W_
    v.blk('QV hi + Formstücke', 'qv', 0, 0, 0, 120, 121, 102)
    v.blk('Schlauchzone zwischen den QVs', 'zone', 0, 121, 0, 120, 20, 102)
    v.blk('QV lo + Formstücke', 'qv', 0, 141, 0, 120, 121, 102)
    v.blk('Schlauchkanal Ablass / Zufuhr (innen an den QVs entlang)', 'zone', 120, 0, 0, 15, 262, 102)
    v.blk('OCS hi', 'ocs', 136, 0, 0, 32, 122, 36); v.blk('OCS lo', 'ocs', 172, 0, 0, 30, 80, 33); v.blk('T-Stück', 'ocs', 175, 85, 0, 25, 35, 27)
    v.blk('OCS Mix', 'ocs', 136, 0, 40, 34, 121, 36)
    v.blk('Blende Patient (rechts)', 'anschluss', iw - 35, 10, 45, 35, 50, 50)
    v.blk('Schlauchzone OCS -> Elektronik', 'zone', 135, 122, 0, iw - 135, 19, 102)
    v.blk('Pi (flach)', 'elektronik', 136, 145, 0, 70, 85, 25); v.blk('Pico (über dem Pi)', 'elektronik', 136, 145, 30, 64, 90, 17)
    v.blk('Step-down + Freiraum', 'strom', 136, 145, 52, 39, 108, 26); v.blk('WAGO', 'strom', 182, 150, 52, 14, 21, 17)
    if reserve:
        v.blk('Reserve (Netzteil, Schlauchvorrat, Griff)', 'reserve', 0, 262, 0, iw, reserve, 102)
    y = 262 + reserve
    for i in range(4):
        v.blk('Blende %d hinten' % (i + 1), 'anschluss', 1 + i * 52, y, 5, 50, 35, 50)
    v.blk('DC-Buchse innen', 'strom', 170, y + 5, 60, 18, 30, 18)
    v.display((iw - 190) / 2)


v = V('V2', 'Tandem', 'QVs hintereinander links, rechts daneben die OCS (liegend, Mix darüber) und dahinter Pi, Pico, Step-down; '
      'Anschlüsse hinten, Patient rechts. Breite nur noch so viel, wie das Display braucht.', 212.0, 302.0, H)
tandem(v)
varianten.append(v)

v = V('V3', 'Goldener Quader (Tandem)', 'Wie Tandem, Tiefe auf φ x Breite gestreckt: Höhe : Breite : Tiefe = 1 : φ : φ². '
      'Die gewonnenen 41 mm sind Reserve (z. B. Netzteil innen, Schlauchvorrat, Tragegriff).', round(PHI * H, 1), round(PHI * PHI * H, 1), H)
tandem(v, reserve=round(PHI * PHI * H, 1) - 302.0)
varianten.append(v)

# ---------------- V4: Tandem quer (Alex 01.12.): Front an der langen Seite ----------------
v = V('V4', 'Tandem quer (Front lang)', 'Wie Tandem, aber man sitzt vor der langen Seite: vorn OCS, Elektronik und CPAP-Ausgang unten links, '
      'hinten die beiden QVs hintereinander mit Ablässen und Eingängen hi / lo an der Rückwand (Winkeltüllen in der Gasse). '
      'Display längs, vorn links auf dem Deckel.', 302.0, 212.0, H)
il, it = v.W - 2 * W_, v.D - 2 * W_                       # 297,2 lang, 207,2 tief
for i, (x0, n) in enumerate(((0.0, 'hi'), (141.0, 'lo'))):
    v.blk('QV %s' % n, 'qv', x0, 87.2, 0, 121, 105, 102)
    v.blk('Splitter %s (Gasse)' % n, 'qv', x0 + 23.6, it - 15, 30, 28, 15, 63)
    v.blk('Gasse %s (Eingangsleitung)' % n, 'zone', x0, it - 15, 0, 121, 15, 102)
v.blk('Schlauchzone zwischen den QVs', 'zone', 121, 87.2, 0, 20, 120, 102)
v.blk('Schlauchkanal Ablass / Zufuhr', 'zone', 0, 72.2, 0, il, 15, 102)
v.blk('Blende CPAP Patient (vorn links unten)', 'anschluss', 5, 0, 5, 50, 35, 50)
v.blk('OCS Mix', 'ocs', 5, 36, 0, 122, 34, 36)
v.blk('OCS hi', 'ocs', 60, 2, 0, 122, 32, 36); v.blk('OCS lo', 'ocs', 186, 2, 0, 80, 30, 33); v.blk('T-Stück', 'ocs', 270, 2, 0, 25, 35, 27)
v.blk('Pi (flach)', 'elektronik', 140, 0, 40, 85, 70, 25); v.blk('Pico (über dem Pi)', 'elektronik', 140, 4, 70, 90, 64, 17)
v.blk('Step-down + Freiraum', 'strom', 5, 0, 60, 108, 39, 26); v.blk('WAGO', 'strom', 118, 0, 60, 14, 21, 17)
v.blk('DC-Buchse innen (hinten rechts)', 'strom', 270, it - 30, 60, 18, 30, 18)
for i, x0 in enumerate((58.0, 110.0, 196.0, 247.0)):
    v.blk(('Ablass hi', 'Eingang hi', 'Eingang lo', 'Ablass lo')[i] + ' (Rückwand, Winkeltülle)', 'anschluss', x0, it - 15, 5, 50, 15, 50)
v.blk('Display-Klappe + Mulde (längs, vorn links)', 'display', 2, 2, H - 2 * W_ - 21.0, 190.0, 140.0, 21.0)
varianten.append(v)

# ---------------- Prüfen, Kennzahlen, Ausgabe ----------------
daten = []
for v in varianten:
    f = v.pruefen() if v.key != 'V0' else []          # Ist-Stand: grobe Hüllquader überlappen, das echte Modell ist kollisionsfrei
    vorn, oben, seite = verhaeltnis(v.W, v.H), verhaeltnis(v.W, v.D), verhaeltnis(v.D, v.H)
    print('%-3s %-28s %5.0f x %5.0f x %5.0f  Volumen %4.1f l  vorn %.2f  oben %.2f  Seite %.2f  %s' % (
        v.key, v.name, v.W, v.D, v.H, v.W * v.D * v.H / 1e6, vorn[0], oben[0], seite[0], 'ok' if not f else f))
    daten.append(dict(key=v.key, name=v.name, idee=v.idee, W=v.W, D=v.D, H=v.H, volumen=v.W * v.D * v.H / 1e6,
                      vorn=vorn, oben=oben, seite=seite, fehler=f, bloecke=v.b))
tpl = open(os.path.join(HERE, 'layout_studie.tpl.html')).read()
out = os.path.join(HERE, '..', 'ansicht', 'layout_studie.html')
open(out, 'w').write(tpl.replace('/*DATEN*/[]', json.dumps(dict(v=daten, farbe=FARBE, phi=PHI), separators=(',', ':')).replace('"v":', '"v":', 1)))
print('Ansicht', out)
