# Produktkasten (kompakte Bauweise)

Kompakter Kasten mit denselben Bauteilen wie die Development-Wand: 2 Quetschventile mit M8-Kern (je 90 × 121 × 99 inkl. NEMA, `quelle/ihht/qv2.py`), OCS hi / lo / Mix, T-Stück, Raspberry Pi, SKR Pico, Netzteil. Leitungen innen 8 × 14.

- **Vorlage:** ihht-pi `CAD/produktkasten-skizzen/produkt_kasten_3d.html` (zwei Etagen: unten die QV, darüber OCS, Pi, Pico)
- **Quelle und Druckdatei:** `quelle/produktkasten_3mf.py` → `druck/produktkasten_v1.3mf` (noch kein Onshape-Modul)
- Zuerst nur die Außenwanne. Innenteile (Zwischenboden, QV-Halter, OCS-Halter, Blenden, Deckel) folgen und werden ans Lochraster geschraubt.

## Versionen

| V | Datum | Setup | Beobachtung |
|---|---|---|---|
| V1 | 29.11.2026 | Wanne 246 × 165 × 155 (statt 140 aus der Skizze: QV 99 hoch + obere Etage), Wand 2,4, Boden 2,4, Außenkanten R 8. Boden M3-Raster 10 (Ø 3,4), Wände M3-Raster 20 (Ø 3,4, Z 20–140). Fenster 30 × 30 mit 4 × Ø 3,4 im Quadrat 40 für Blenden 50 × 50: hinten Ablass hi (X −85 / Z 100), Eingang hi (−30 / 60), Eingang lo (30 / 60), Ablass lo (85 / 100); vorn Ausgang Patient (85 / 120). 12 V Rundloch Ø 12 hinten (0 / 120). Ecksäulen Ø 13 mit Ø 2,6 × 16 für Deckelschrauben, Innenfase 45° × 6 oben. Druck 0,2 / 6 Wände / Boden 13 Schichten / Brim 5, ohne Stützen, ~540 g PLA | offen |

## Offen

- Maße der neuen, größeren NEMAs (Alex gibt sie nach). Der Dummy in `qv2.py` ist noch 40 lang; Tiefe innen 160 lässt hinter dem QV etwa 40 Reserve.
- Zwischenboden-Höhe, Halter für QV und OCS, Blenden je Anschluss, Deckel, Gummifüße (≥ 4 mm, weil die Schraubenköpfe unten liegen).
