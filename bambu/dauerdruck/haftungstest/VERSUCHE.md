# Haftungstest: Schub-Grenze und gestuftes Abkühlen

Backlog: `CAD/backlog-allgemeine-todos.md` → „Druckwart: Haftung und Abschieben“ (Punkt 1 und 2).
Werkzeug: `haftungstest.py` (Testteil, Kurz-Jobs je Stufe, Fotos in `bilder/`, Messwerte in `ergebnisse.csv`).

## Ausgangslage (03.12.2026)

- Abschieben läuft mit `M17 X0.7 Y0.7` (Standard 1,2 A), Kühlen bis 28 °C, Schub 20 mm/s bei Z 1,5.
- Trotzdem 02.12.: zweimal ist die Magnetplatte mitgerutscht, beide Male auf dem Drucker **unten** (9406 mm² und 6390 mm²
  mit Brim). **Oben** zweimal sauber (2864 mm², 7803 mm²). Alex: „in 3/4 der Fälle wird nur die Platte verschoben“.

## Plan

1. **Test A, Schub-Grenze der Platte (oben):** Testteil drucken, Haftplatte 80 × 80 × 2 (6400 mm², wie die Blende) mit
   Schiebewand 15 hoch. Bett heiß halten (55 °C, Teil haftet fest). Je Stufe ein Schub mittig, höchstens 10 mm, mit
   steigendem Strom 0,3 / 0,4 / 0,5 / 0,6 / 0,7 / 0,8 / 1,0 A. Fotos vorher/nachher.
   Ergebnis je Stufe: nichts (Motor rutscht durch) / Teil löst sich / Platte rutscht.
2. **Test B, gestuftes Abkühlen:** mit einem Strom sicher unter der Grenze aus A bei 45 / 40 / 35 / 30 / 25 °C schieben.
   Ergebnis: Temperatur, ab der das Teil sich löst.
3. Danach dasselbe auf **unten** (dort rutschte die Platte), um zu sehen, ob es am Drucker oder an der Platte liegt.

## Protokoll
