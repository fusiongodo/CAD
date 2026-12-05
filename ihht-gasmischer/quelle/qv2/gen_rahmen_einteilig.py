"""Rahmen einteilig fuer das Exzenter-Quetschventil: Bodenplatte + beide Ambosse als EIN Druckteil (05.12.2026, Alex).

Grundlage: review_zusammenfassen.md Abschnitt 1 (04.12.). Ersetzt je QV Bodenplatte + 2 x Amboss aus gen_rahmen.py;
die alten Teile bleiben dort unveraendert. Steg 6200, Welle, Getriebeplatte, Riegel passen ohne Aenderung:

  gleich     Pilot (Lagersitz), Motor-Lochbild 31, Befestigung x ±40 / y ±15 (Getriebe-Pfosten), Ambossflaeche y ±28,5
             (Abstand 57), Fuehrungsstege, Kabelbinder-Schlitze, Eckbohrungen x ±26 / y ±33,5 durchgehend
             (hinten Ø 3,4 + Senkung fuer M3 x 20 durch den Riegel bzw. M3 x 12 im Tischtest, im Amboss Ø 2,6; vorn Steg).
  entfaellt  die 2 mittleren Schrauben Platte -> Amboss (x 0) samt Senkung, die 0,15 Luft an den Anschlagleisten.
  neu        Druck auf der Seite x = -XP (Lage C: Schichten in der Kraftebene, Wurzel am staerksten):
             - beide Ambosse sind auf dieser Seite bis zur Plattenkante verlaengert (Fuss, x -44,5 .. -35,5), damit das
               Teil ohne Stuetzen und ohne Brim steht. Der Fuss besteht je Amboss aus 2 Beinen (z 0 .. 7,2 und 22,8 .. 34);
               dazwischen bleibt ein Durchlass 15,6 breit ueber die ganze Ambossdicke frei: fuer den runden Schlauch und
               fuer Bock unten im Kasten (ragt bei z 9 .. 23 bis 3,6 neben das alte Amboss-Ende). Die Amboss-Unterseite
               ueber dem Durchlass ist im Druck eine Bruecke ueber 15,6.
             - Das hintere Bein beginnt erst bei y 31 (frei fuer die Klemme von Bock oben / Riegel oben als Balken).
             - Die vorderen Fuehrungsstege auf der Fuss-Seite gehen bis zum Bett.
             - Pilot als Tropfen mit flachem Dach nach +x (oben im Druck), die tragenden Seiten (±y) bleiben rund Ø 22,4.
             - Wurzel: aussen durchgehende Leiste 3,15 x 5 (frueher Anschlagleiste), innen Rundung R 2,5.
  Rest-Ueberhang ohne Stuetzen: die 4 Fuehrungsstege der oberen Seite und die 2 hinteren der Fuss-Seite beginnen frei
  (je 4 x 2 mm), dazu je Amboss ein Streifen 2,5 x 7,2 neben dem hinteren Bein.
  Einbau im Kasten V3 (geprueft gegen das Modell): Fuss bei BEIDEN QVs nach +X (hi: zur Kastenmitte, lo: nach aussen).
  Fuss nach -X kollidiert bei hi mit den Boecken aussen, bei lo mit Bock unten.

Der Spalt bleibt wie bisher ueber e und die Huelsenwand einstellbar (Spalt = 8,5 -/+ e - Wand).
Das Teil ist bis auf den Fuss punktsymmetrisch um die Achse: Fuss links oder rechts ist frei waehlbar (180° drehen).
Koordinaten wie gen_rahmen.py. Druck-3MF: ../qv_rahmen_einteilig_3mf.py
"""
import gen_getriebe as G
import gen_rahmen as RV
from gen_getriebe import B, C, Cz, P, Part

XA, XP, PT, YA, YO, YP, LA = RV.XA, RV.XP, RV.PT, RV.YA, RV.YO, RV.YP, RV.LA
LIP_H = RV.LIP_H                    # Leiste aussen an der Wurzel, 5 hoch
R_WURZEL = 2.5                      # Rundung innen an der Wurzel (Huelse beginnt erst bei z 3, Schlauch bei z 7)
FREI_O = 2.5                        # hinteres Bein beginnt 2,5 hinter der Ambossflaeche (Klemme von Bock oben: bis y 30,4, z 0,3 .. 7,2)
DACH = 1.0                          # Tropfen: flaches Dach 1,0 ueber dem Kreis
Z_RIB = [(RV.ZC - RV.GH - 2, RV.ZC - RV.GH), (RV.ZC + RV.GH, RV.ZC + RV.GH + 2)]   # Fuehrungsstege in z


def tropfen(d, dach):
    r = d / 2
    s, h = r / 2 ** 0.5, r + dach
    return [(0, 0), (s, -s), (h, -(2 * s - h)), (h, 2 * s - h), (s, s)]


def rahmen():
    p = Part('rahmen1', 'QV-Rahmen einteilig (Bodenplatte + 2 Ambosse, Druck auf der Seite, Fuss bei x -44,5)')
    for s in (-1, 1):                                               # Rundung innen: Klotz minus Zylinder laengs x
        p.add(B(-XP, XA, s * (YA - R_WURZEL), s * (YA + 0.01), -0.01, R_WURZEL))
    for s in (-1, 1):
        p.cut(C((-XP - 1, s * (YA - R_WURZEL), R_WURZEL), (XA + 1, s * (YA - R_WURZEL), R_WURZEL), 2 * R_WURZEL))
    p.add(B(-XP, XP, -YP, YP, -PT, 0))
    for s in (-1, 1):
        p.add(B(-XP, XA, s * YA, s * YO, -0.01, LA),                # Amboss samt Fuss
              B(-XP, XA, s * (YO - 0.01), s * YP, -0.01, LIP_H))    # Leiste aussen
        for sx in (-1, 1):
            for z0, z1 in Z_RIB:
                p.add(B(sx * RV.X_RIB, -XP if sx < 0 else XA, s * (YA + 0.01), s * (YA - 4), z0, z1))
    p.cut(Cz(0, 0, -PT - 1, 1, G.PILOT), P(0, 0, -PT - 1, 1, tropfen(G.PILOT, DACH)))
    for sx in (-1, 1):
        for sy in (-1, 1):
            p.cut(Cz(sx * 15.5, sy * 15.5, -PT - 1, 1, RV.M3_CLR), Cz(sx * 15.5, sy * 15.5, -RV.HEAD_T, 1, RV.HEAD_D),
                  Cz(sx * G.FIX_X, sy * G.FIX_Y, -PT - 1, 1, RV.M3_CLR))
            p.cut(Cz(sx * RV.SX, sy * RV.SY, -PT - 1, 0.01, RV.M3_CLR), Cz(sx * RV.SX, sy * RV.SY, -PT - 1, -PT + RV.HEAD_T, RV.HEAD_D),
                  Cz(sx * RV.SX, sy * RV.SY, -0.01, LA + 1, RV.M3_SELF))
            zk = RV.ZC + sy * (RV.GH + 2 + 1.4)                     # Kabelbinder 4 x 1,8, auch durch die Leiste
            for s in (-1, 1):
                p.cut(B(sx * (XA - 3.5) - 2, sx * (XA - 3.5) + 2, s * (YA - 1), s * (YP + 1), zk - 0.9, zk + 0.9))
    for s in (-1, 1):                                               # Durchlass im Fuss (Schlauch, Bock unten)
        p.cut(B(-XP - 1, -XA, s * (YA - 0.01), s * (YP + 1), Z_RIB[0][1], Z_RIB[1][0]))
        p.cut(B(-XP - 1, -XA, s * (YA - 4.5), s * (YA + FREI_O), 0, Z_RIB[0][1] + 0.01))   # hinteres Bein erst ab y 31: Bock oben
    return p


rahmen1 = rahmen()

if __name__ == '__main__':
    print('ok', rahmen1.name, 'Ambossabstand', 2 * YA, 'Platte', 2 * XP, 'x', round(2 * YP, 2), 'Fuss x', -XP, '..', -XA)
