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
| V2 | Tandem: QVs hintereinander links, rechts OCS liegend + Mix darüber, dahinter Pi/Pico/Step-down, Anschlüsse hinten | 212 × 302 × 131 | 8,4 | **1,62** | 1,42 | 2,31 |
| V3 | Goldener Quader: Tandem, Tiefe = φ × Breite, 41 mm Reserve | 212 × 343 × 131 | 9,5 | **1,62** | **1,62** | 2,62 = φ² |
| V4 | **Favorit (Alex 01.12.)**: Tandem quer, man sitzt vor der langen Seite. Vorn OCS, Pi/Pico, Step-down, CPAP-Ausgang unten links; hinten die QVs hintereinander, Ablass hi, Eingang hi, Eingang lo, Ablass lo an der Rückwand (Winkeltüllen in der 15-mm-Gasse), DC-Buchse hinten rechts; Display längs vorn links auf dem Deckel | 302 × 212 × 131 | 8,4 | 2,31 | 1,42 | **1,62** |

Alle drei Ansichten zugleich auf φ geht rechnerisch nicht: Ist vorn B:H = φ und oben T:B = φ, dann ist die Seite T:H = φ². Der „goldene Quader“ 1 : φ : φ² trifft die beiden Ansichten, die man sieht (vorn und oben).

Offene Punkte bei Tandem (V2/V3): Eingangsleitungen laufen außen an den QVs entlang (Gasse liegt im 120er-Modul), Ablass und Zufuhr in einem 15-mm-Kanal innen an den QVs entlang; Patient-Blende rechts vorn an der Seite. Plausibel geschätzt, nicht verlegt.

## Favorit V4 (01.12.)

Alex wählt Tandem und dreht es: Front ist die lange Seite (302 × 131), wie ein flacher DVD-Player. Display längs (190 entlang der Front) vorn links, CPAP-Ausgang vorn links unten, alle Gas-Anschlüsse hinten.
Was in V4 vereinfacht ist: Die Rückwand-Blenden brauchen Winkeltüllen, die nur 15 mm in die Gasse hinter den QVs ragen (wie die heutigen Eingangsblenden); die Splitter sitzen in derselben Gasse, die Blenden liegen daneben. Ablass vom inneren QV-Ende nach hinten läuft über den Kanal vor den QVs und die Zone zwischen den QVs.
