# Anordnungsstudie Produktkasten (01.12.2026)

Frage von Alex: Der Kasten (246 × 165 × 208) ist zu hoch und zu breit. Lieber flacher, schmaler, tiefer, in jeder Ansicht näher am Goldenen Schnitt („slim ist sexy“).
Eigenes Skript, das ausgearbeitete Modell (`teile/produktkasten.py`) bleibt unberührt: `quelle/layout_studie.py` → `ansicht/layout_studie.html` (läuft mit System-Python, nur Standardbibliothek).

## Vereinfachungen

- Baugruppen als Hüllquader, aus dem Modell gemessen: QV + Formstücke 120 × 121 × 102, OCS mit Halter 32 × 122 × 36 (lo 30 × 80 × 33), Pi auf Bolzen 85 × 70 × 25, Pico 90 × 64 × 17, Step-down mit Freiraum 108 × 39 × 26, WAGO 14 × 21 × 17, DC-Buchse innen Ø 18 × 30, Blende 50 × 50 × 35, Display-Klappe mit Mulde 190 × 140 × 21.
- Schläuche als Zonen von 15–30 mm zwischen den Schichten, nicht einzeln verlegt.
- QVs bleiben unverändert (Achse in Y). Sie legen die Mindesthöhe fest: 2,4 + 102 + 3 + 21 Mulde + 2,4 ≈ **131**.
- Die Display-Klappe legt die Mindestbreite fest: ≈ **212**.
- Geprüft wird nur: Blöcke in der Hülle, keine Überlappung.

## Varianten

| | Idee | B × T × H | Liter | vorn B:H | oben T:B | Seite T:H |
|---|---|---|---|---|---|---|
| V0 | Ist-Stand | 246 × 165 × 208 | 8,5 | 1,18 | 1,49 | 1,26 |
| V1 | Flach mit Rückenschicht: QVs nebeneinander, dahinter stehende Platte (vorn OCS übereinander + Pico, hinten Pi, Strom, Anschlüsse) | 246 × 234 × 131 | 7,5 | 1,88 | 1,05 | 1,78 |
| V2 | **Favorit**: Tandem, QVs hintereinander rechts, links vorn OCS liegend + Mix darüber mit CPAP-Ausgang vorn links unten, dahinter Pi/Pico/Step-down, Ablässe + Eingänge hinten, Display längs links vorn | 212 × 302 × 131 | 8,4 | **1,62** | 1,42 | 2,31 |
| V3 | Goldener Quader: Tandem, Tiefe = φ × Breite, 41 mm Reserve | 212 × 343 × 131 | 9,5 | **1,62** | **1,62** | 2,62 = φ² |

Alle drei Ansichten zugleich auf φ geht rechnerisch nicht: Ist vorn B:H = φ und oben T:B = φ, dann ist die Seite T:H = φ². Der „goldene Quader“ 1 : φ : φ² trifft die beiden Ansichten, die man sieht (vorn und oben).

Offene Punkte bei Tandem (V2/V3): Eingangsleitungen laufen außen an den QVs entlang (Gasse liegt im 120er-Modul), Ablass und Zufuhr in einem 15-mm-Kanal innen an den QVs entlang; Patient-Blende rechts vorn an der Seite. Plausibel geschätzt, nicht verlegt.

## Favorit V2 (01.12.)

Alex wählt Tandem (Front = schmale Seite 212 × 131). Änderungen danach:
- Display längs: lange Seite (190) entlang der langen Kastenseite, in der linken vorderen Ecke der Oberseite.
- CPAP-Ausgang für den Nutzer vorn links unten. Dafür ist die Anordnung gespiegelt: OCS-Spalte links (Mix direkt hinter dem Ausgang), QVs rechts.
- Hinten: Ablass hi, Eingang hi, Eingang lo, Ablass lo und die DC-Buchse.
- Anschlüsse jetzt genauer: innen nur die Tülle (CPAP 16 × 35 × 16), außen die Blende 50 × 50 sichtbar auf der Wand.
- Eine zwischenzeitliche V4 (ganzer Kasten gedreht, Front an der langen Seite) war ein Missverständnis und ist wieder entfernt.
