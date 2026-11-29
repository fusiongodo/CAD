# Scan-Base

**Aktuell: v2 (light)** – `druck/scan_base_v2.3mf`: Base 80 × 80 × 42,5 mm (Ringe z = 4 / 10, Plateau z = 16, Säule 20), Köpfe/Keil/Klammer wie v1; 2 Wände, 4 Deck-/3 Bodenschichten, 10 % Gyroid. Ziel ~50 g statt ~80 g für die ganze Platte.

## v1

Halterung für den **Creality CR-Scan Raptor** (Blaulaser-Modus mit Referenzmarkern), um kleine, flache Teile hochkant einzuklemmen und einzeln zu scannen.

3D-Ansicht: `ansicht/index.html` im Browser öffnen.

## Teile (`druck/scan_base_v1.3mf`, eine Platte, ohne Stützen)

| Teil | Maße (mm) | Funktion |
|---|---|---|
| Base | 100 × 100 × 59,5 | Stufenpyramide: Ring z = 8 (12 breit), Schräge, Ring z = 18 (10 breit), Schräge, Plateau z = 28; Säule 14 × 14 × 25, Vierkantzapfen 8 × 8 |
| Kopf A Keilklemme | 32 × 30 × 14 | feste Backe + schräge Wand (20°), Backenhöhe 4 |
| Keil (2×, einer Reserve) | 13,6 × 32 × 4 | Spitze 2 mm, 20° → Teildicke **0,5 … 7,8 mm** |
| Kopf B Platte | 40 × 30 × 14 | 2 Stifte Ø 3 für die Federklemme |
| Federklemme | 54 × 26 × 5 | Festkörpergelenk 1,2 × 10, Backen 8 mm lang, Ruhespalt 0,3 → Teildicke **0,5 … ~5 mm**; Griffenden zusammendrücken = öffnen |

Köpfe stecken mit Buchse 8,5 × 8,5 (0,25 Spiel je Seite) auf dem Zapfen der Säule. Das Teil steht auf dem Kopfboden, gegriffen werden nur die unteren **4 mm** (Kopf A) bzw. **5 mm** (Kopf B).

Druckeinstellungen im 3MF: 0,20 mm, 3 Wände, 15 % Gyroid, ohne Stützen, ohne Brim. Am besten mattes, dunkles PLA (Marker heben sich ab, weniger Reflexe).

## Benutzung

- Marker (6 mm) auf Ringe und Schrägen kleben, unregelmäßig verteilt, nicht alle in einer Ebene.
- Kopf A: Teil an die feste Backe stellen, Keil von der offenen Seite (+y) einschieben, bis es klemmt. Teil in den Bereich legen, über dem der Keil anliegt.
- Kopf B: Klammer auf die Stifte stecken, Griffenden zusammendrücken, Teil einsetzen, loslassen.
- Pro Teil zwei Durchgänge (andere Kante unten), in Creality Scan zusammenführen; Kopf und Backen im Mesh wegschneiden.

## Geprüft (im Modell)

- alle Teile wasserdicht, je ein Körper
- Kopf A / Kopf B auf Säule überschneidungsfrei
- Keil bei Teildicke 0,5 / 4,0 / 7,8 mm überschneidungsfrei, Eingriff ≥ 10 mm
- Federklemme auf Kopf B überschneidungsfrei

## Quelle

`quelle/scan_base_v1.py` (CadQuery, Parameter oben), `quelle/scan_base_v1_3mf.py` baut STLs, 3MF und Viewer-Daten (nutzt `ihht-gasmischer/quelle/ihht/bambu.py`).

## Messungen (Timeline)

_noch keine_
