# Produktkasten (kompakte Bauweise)

Kompakter Kasten mit denselben Bauteilen wie die Development-Wand: 2 Quetschventile mit M8-Kern (je 90 × 121 × 99 inkl. NEMA, `quelle/ihht/qv2.py`), OCS hi / lo / Mix, T-Stück, Raspberry Pi, SKR Pico, Netzteil. Schläuche innen 6 × 12 oder 8 × 14 (Parameter, siehe Schlauchkonzept).

- **Vorlage:** ihht-pi `CAD/produktkasten-skizzen/produkt_kasten_3d.html` (zwei Etagen: unten die QV, darüber OCS, Pi, Pico)
- **Quelle:** `quelle/ihht/kasten.py` (alle Maße und V1-Druckteile), `quelle/ihht/schlauch.py` (Schlauchparameter, Formstücke), `quelle/teile/produktkasten.py` (ganzer Kasten als Builder-Teile)
- **Onshape:** Dokument claude_chassis, Feature Studio + Part Studio „Produktkasten (Konzept, Schlauch 6x12 / 8x14)“ (`produktkasten.fs`, über `build.py` + `ihhtSync`). Ein Feature mit dem ganzen Kasten samt Display, Parameter „Schlauch innen“ im Feature-Dialog. Neu rechnen dauert in Onshape gut eine Minute
- **Wanne:** `quelle/produktkasten_3mf.py` → `druck/produktkasten_v1.3mf`
- **Innenteile:** `quelle/produktkasten_innen_3mf.py` → `druck/produktkasten_innen_{1_deckel,2_zwischenboden,3_boecke_konsolen,4_blenden,5_deckel_blenden_konsolen}.3mf`,
  (30.11.: `_5` = Deckel + Blenden + Konsolen auf einer Platte für die 300-g-Restspule, Deckel und Konsolen mit eigenen Objekteinstellungen; Böcke und Zwischenboden warten auf NEMA-Maße und Schlauchführung)
  prüft dabei den ganzen Zusammenbau (echte QV-Teile aus `ihht/qv2.py`, OCS-Halter und Pi-/Pico-Träger der Development-Wand) auf Kollisionen
  und ob jede Halterschraube ein Rasterloch trifft.
- **Ansicht zum Drehen:** `ansicht/produktkasten.html`, Schlauchkonzept: `ansicht/produktkasten_schlauch.html`

## Versionen

| V | Datum | Setup | Beobachtung |
|---|---|---|---|
| V1 | 29.11.2026 | Wanne 246 × 165 × 155 (statt 140 aus der Skizze: QV 99 hoch + obere Etage), Wand 2,4, Boden 2,4, Außenkanten R 8. Boden M3-Raster 10 (Ø 3,4), Wände M3-Raster 20 (Ø 3,4, Z 20–140). Fenster 30 × 30 mit 4 × Ø 3,4 im Quadrat 40 für Blenden 50 × 50: hinten Ablass hi (X −85 / Z 100), Eingang hi (−30 / 60), Eingang lo (30 / 60), Ablass lo (85 / 100); vorn Ausgang Patient (85 / 120). 12 V Rundloch Ø 12 hinten (0 / 120). Ecksäulen Ø 13 mit Ø 2,6 × 16 für Deckelschrauben, Innenfase 45° × 6 oben. Druck 0,2 / 6 Wände / Boden 13 Schichten / Brim 5, ohne Stützen, ~540 g PLA | offen |

## Innenteile V1 (29.11.2026)

Alles passt in die gedruckte V1-Wanne, an der Wanne ändert sich nichts.

| Teil | Stück | Was | Druck |
|---|---|---|---|
| QV-Bock | 2 | Platte 100 × 6 mit derselben QV-Aufnahme wie die Development-Wand (Ausschnitt Hohlrad + Pfosten, 4 × M3 × 20 von hinten in die Ambosse), Fuß vorn 100 × 42 × 5, 2 Rippen. QV-Achsen X ±65 / Z 62, Rückseite Rahmenplatte Y −20, Motor nach hinten. Oberkante 104 | Rückseite aufs Bett, 5 Wände, 30 % |
| Konsole | 6 | Auflage 14,5 tief für den Zwischenboden, Unterseite 45°. Je 2 links / rechts (Y ±45), 1 vorn, 1 hinten (X 5), Wandschraube auf Rasterzeile Z 100 | auf der Seite liegend |
| Zwischenboden | 1 | 228 × 147 × 3, Unterseite Z 106, M3-Raster 10 wie die Development-Wand. Durchlass 50 × 24 vorn in der Mitte (Schläuche von unten), Kerben hinten über den Ablass-Tüllen, 6,6 Luft zur Wand für Kabel. Passt durch die Öffnung oben | flach, 4 Wände |
| Blenden | 5 | 50 × 50 × 4, Zapfen ins Fenster, 4 × M3. Innen Tülle 8/14 (`qv14`: Ø 10, Bohrung 7,5). Außen: Ablass hi / lo 8/14, Eingang hi O2-Tülle, Eingang lo und Ausgang Patient CPAP 22 (`cpap_pi`) | stehend, Baumstützen |
| Deckel | 1 | 2,4 dick, Zentrierkragen 4 tief in der Fase, 4 × Ø 3,4 auf die Ecksäulen | Oberseite aufs Bett |

Obere Etage (Teile der Development-Wand, unverändert, Schrauben auf dem Raster): links Pi (oben) und Pico (unten) auf ihren Trägern,
rechts daneben Steckhalter Hi, Mix und Lo mit den OCS, Rohr nach unten. Mix und Lo liegen nah am Patientenausgang (vorn rechts).
Höchster Punkt Pi-Dummy Z 150 (Deckel 155).

### Montage

1. Böcke: QV wie an der Development-Wand mit 4 × M3 × 20 von hinten anschrauben. Bock mit M3 × 8 von unten durch den Boden in den Fuß (selbstschneidend, 4–10 Stück).
2. Konsolen: M3 × 10 von außen durch die Wand (Zeile Z 100) in die Konsole.
3. Zwischenboden von oben einlegen, 6 × M3 × 12 in die Konsolen. OCS-Halter M3 × 16 + Mutter, Träger M3 × 12 + Mutter.
4. Blenden von außen: Zapfen ins Fenster, 4 × M3 × 10 + Mutter innen.
5. Deckel: 4 × M3 × 16 in die Ecksäulen. Unter den Boden Gummifüße ≥ 4 mm.

## Schlauchkonzept 6 × 12 / 8 × 14 (30.11.2026)

**Parameter:** `SCHLAUCH = '8x14'` oder `'6x12'` in `quelle/ihht/schlauch.py`. Einmalig geht es auch ohne Änderung: `IHHT_SCHLAUCH=6x12 <venv>/bin/python <skript>.py`.
Alles Feste ist für 8/14 mit R 28 ausgelegt und passt deshalb für beide Größen: QV-Lage, Riegel, Konsolen, Zwischenboden, Aufsatz und die Schlauchwege.
Der Parameter ändert nur, was den Schlauch anfasst: Tüllen der Splitter und Winkel, die Innentüllen der Blenden (`kasten.blende_lokal`, auch für die V1-Blenden) und ob ein Reduzierstück eingesetzt wird.
Standard ist 8x14; damit bleiben die V1-Druckteile gleich. Kommt der Kasten nach Onshape, wird daraus eine Konfigurationsvariable.

`quelle/produktkasten_schlauch.py` → `ansicht/produktkasten_schlauch.html` rechnet und prüft bei jedem Lauf beide Varianten. Die Ansicht öffnet auf der eingestellten, oben links lässt sie sich umschalten. Ein Konzept, noch keine Druckdatei.
Die V1-Wanne bleibt, wie sie gedruckt ist. Das Skript prüft je Variante Bogenradius (R = 2 × Außen-Ø) und Kollisionen; beide Varianten sind sauber.

| | 6 × 12 | 8 × 14 |
|---|---|---|
| Unten (QV, Eingang, Ablass, Steigleitung) | 6/12, R 24 | 8/14, R 28 |
| Oben (OCS, T, Mix, Patient) | 6/12 | 6/12, weil die OCS-Tüllen 6 mm haben. Je Steigleitung ein Reduzierstück 8 → 6 unter dem Zwischenboden (Z 84–90) |
| Hinweis | – | Tüllen an den QV-Enden (Ø 10) ragen 11 mm in den Amboss-Einlauf (Fläche dort 24,5 statt 28,5): Einlauf kürzen oder kürzere Tüllen |

Befund: In der V1-Belegung geht es nicht. Am QV-Außenende bleiben 18 mm bis zur Wand, und Bock und QV-Rahmenplatte sperren den Weg nach hinten. Deshalb ändert das Konzept:
- **QVs auf X ±60** (statt ±65). Außen bleibt eine Gasse X ±105,5…119,5 (Eingangsleitung), innen ein Kanal |X| < 14,5 (Ablass).
- **Bock → 2 Riegel je QV:** unten mit Fuß (Z bis 40, Rippen hinten), oben unter dem Zwischenboden (ab Z 84, Flansch). Dazwischen bleibt es frei.
- **Gasweg je Seite:** Eingang hinten → Winkeltülle an der Blende → hinten quer → Gasse nach vorn → **Splitter** am QV-Außenende → beide QV-Schläuche → am Innenende oben **Ablass-Winkel** → Kanal nach hinten → Ablass-Blende, unten **Zufuhr-Winkel** → Steigleitung vorn in der Mitte (X ±7,5 / Y −57) durch den Zwischenboden → OCS.
- **Obere Etage:** OCS hi und lo um 180° gedreht (Einlass vorn, Y −52,5, Schrauben auf dem Raster), T-Stück mit Nabe 10 bei (−1 / 27,5), Mix quer hinten (Einlass X −1, Auslass X 81), Patientenschlauch nach vorn zur Blende (85 / 120).
- **Elektronik-Aufsatz 47 hoch** zwischen Wanne und Deckel, eigener Boden mit Raster 10, Kabelschlitz. Pi und Pico passen oben neben den OCS nicht mehr hin. Deckel und Aufsatz mit 4 × M3 × 60 in die Ecksäulen.
- **Konsolen:** links und rechts bei Y 5 / 45 (statt ±45), vorn und hinten bei X 5. **Zwischenboden:** Durchlass für die Steigleitungen (32 × 17) statt 50 × 24, Ablass-Schlitze hinten bei X ±85.
- **Blenden:** Eingänge innen mit Winkeltülle, Ablass innen 6/12 bzw. 8/14, Patient innen 6/12.
- **Neue Formstücke:** 2 Splitter, 2 Ablass-Winkel, 2 Zufuhr-Winkel, 1 T-Stück, bei 8/14 dazu 2 Reduzierstücke. Bisher sind das volle Konzeptkörper ohne Kanäle.

Betroffen (noch nicht gedruckt, Platte 5 vorerst nicht drucken): Böcke, Konsolen, Zwischenboden, Blenden, Deckel (nur wenn der Aufsatz kommt).

## Display und Modulsystem (30.11.2026)

Waveshare 7HP-CAPQLED (7", 1024 × 600, Touch über USB, HDMI): flach oben im Deckel. Maße aus der Waveshare-Zeichnung, Konstanten in `quelle/ihht/display.py`.
Außen 164,9 × 124,3 über die Laschen, Löcher 156,9 × 115,0, Glas etwa 166 × 100. Buchsen sitzen hinten am rechten Rand und zeigen nach rechts.

**Lage wählen:** `quelle/produktkasten_draufsicht.py` → `ansicht/produktkasten_draufsicht.html`: Draufsicht (Top Plane) aus den Modellteilen, Anschlüsse beschriftet, Display ziehbar, Goldener Schnitt als Hilfslinien und Vorlagen, Prüfung gegen Wand, Deckelkragen, Dome, Säulen und Pi. Machbar ist DX von etwa −32,5 bis −5 (links Kragen, rechts HDMI-Stecker an der Wand), DY etwa ±10. φ-Vorlagen: Bildmitte auf der φ-Linie DX −29,0; Ränder links : rechts = 1 : φ DX −10,6; vorn : hinten = φ : 1 DY +9,1. Gewählte Lage in `DX, DY` (teile/produktkasten.py) eintragen, betrifft nur Deckel und Display.
**Annahmen, am Gerät nachmessen:** Dicke Glas + LCD 6,0, höchstes Bauteil hinten 7,0, Lochdurchmesser 3,2.

Modulsystem: Nur der Deckel hängt vom Display ab. Alles darunter kann jetzt gedruckt werden.

| Schnittstelle | Wie | Schrauben |
|---|---|---|
| Wanne ↔ Aufsatz | Zentrierkragen in der Wannenfase, Ecksäulen des Aufsatzes oben angesenkt (Ø 6,8) | 4 × M3 × 25 in die Wannensäulen (Ø 2,6 vorhanden) |
| Aufsatz ↔ Deckel | 4 Dome Ø 9 im Aufsatz bei X ±60 / Y ±75,6, oben bündig, darunter 45°; Kragen des Deckels innen an der Aufsatzwand | 4 × M3 × 10 selbstschneidend |
| Deckel ↔ Display | Fenster 156 × 88 über der sichtbaren Fläche, Glasführung (0,4 Luft), 4 Dome Ø 7 auf die Laschen | 4 × M2,5 selbstschneidend (Ø 2,2) |

- **Aufsatz 60 hoch** (statt 47): Display-Rückseite und Stecker liegen über Pi und Pico (Pi-Oberkante bis Display-Unterseite 1,4 mm). Kasten gesamt 217 hoch.
- **Display** mit Mitte bei X −32: Links bleibt Platz für die Tasten. Rechts reichen die Steckerzonen bis X 94 (HDMI mit Knick 45 lang, 2 × Micro-USB je 32 lang).
- **Strom:** 12-V-Einbaubuchse Ø 12 in der Aufsatz-Rückwand (X 102, Z 177). Daneben steht hinten rechts der Platzhalter für den 5-V-Wandler mit 2 × USB (55 × 35 × 22, Annahme), ein Ausgang für den Pi und einer für das Display (Power-USB). Touch-USB geht vom Pi zum Display, HDMI vom Pi zum Display.
- Das 12-V-Loch in der Wanne (hinten X 0 / Z 120) wird nicht mehr gebraucht. Es bleibt Kabeldurchgang oder wird zugestopft. Eine Buchse dort würde mit OCS Mix kollidieren.
- Ohne Display: `deckel(mit_display=False)`, gleiche Schnittstelle.

## Offen

- Maße der neuen, größeren NEMAs (Alex gibt sie nach). Der Dummy in `qv2.py` ist noch 40 lang; Tiefe innen 160 lässt hinter dem QV etwa 40 Reserve.
- Riegel, Formstücke (mit Kanälen), Zwischenboden, Aufsatz und Blenden aus dem Konzept druckfertig machen; die Schlauchgröße bleibt ein Parameter.
- Gummifüße ≥ 4 mm, weil die Schraubenköpfe unten liegen.
- Display nachmessen (Dicke, Lochdurchmesser, Lage der Buchsen) und 5-V-Wandler aussuchen, dann den Display-Deckel druckfertig machen.
