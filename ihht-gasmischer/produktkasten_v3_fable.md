# Produktkasten V3 (Fassung „fable“)

Stand 02.12.2026, 01:35 (Run 3). V3 = V2 „Tandem flach“ ([produktkasten_v2.md](produktkasten_v2.md)) mit gekauften Bürkle-PP-Teilen statt gedruckter Formstücke. **Die V2-Wannen L + R sind gedruckt und bleiben unverändert: kein neues Fenster, keine neue Bohrung.** V2 und `schlauchplan.py` werden nur importiert.

| Bestandteil | Datei |
|---|---|
| Schlauchführung für die V2-Fenster | `quelle/schlauchplan_fable.py` (ändert `schlauchplan.py` nur im Speicher, nutzt dessen Router und Prüfung) |
| Teile | `quelle/teile/produktkasten_v3_fable.py` |
| Ansicht + Prüfung | `quelle/produktkasten_v3_fable_ansicht.py` → `ansicht/produktkasten_v3_fable.html` |
| Druckplatten mit Abschiebeblock | `quelle/produktkasten_v3_fable_3mf.py [--slicen]` → `druck/produktkasten_v3_fable_<platte>.3mf` |
| FeatureScript (kein Upload) | `quelle/build_fable.py` → `quelle/produktkasten_v3_fable.fs` |

Aufruf im Ordner `quelle`: `~/.cache/ihht_venv/bin/python produktkasten_v3_fable_ansicht.py` (3 s).

## Schlauchführung (Run 3, 0 Fehler)

- **Eingang hi + lo** durch das V2-Doppelfenster hinten links (Mitte X −101,5 / Z 48), Lochbild V2.
  - hi: glatte Tülle Ø 8 × 9 bei X −112 / Z 56. Y 8706-0007 in der Gasse X −112 (Nabe Y 21,5). Ein 90°-Schlauchbogen in den Nehmer passt dort nicht (bräuchte X ≤ −119,5). Darum **2 zusätzliche Winkel 8707-0006** außen am QV hi (`W_hi_ao`, `W_hi_au`), je ein Bogen R 24 in der Ebene X −112.
  - lo: glatte Tülle Ø 10 × 9 bei X −92 / Z 57. Der Schlauch 8/14 steigt bei X −92 auf Z 113, läuft quer hinter den QVs nach rechts (Y 19,8) und fällt 30° in das Y 8706-0008.
  - Das Y lo liegt 30° gekippt hinter QV lo (Nabe X 73,6 / Y 19,8 / Z 86,5): Arm 1 waagerecht → U-Bogen durch die rechte Gasse in den oberen Nehmer. Arm 2 60° abwärts → waagerecht auf Z 37,5 → Gasse X 136,5 → unterer Nehmer.
- Das eigene lo-Fenster hinten rechts entfällt. Es bleibt kein V2-Fenster übrig, eine Deckblende ist nicht nötig.
- Ablass, Zufuhr, Mix, Patient wie im Schlauchplan.
- **Ausnahmen vom Bogenradius 2 × Außen-Ø:** unterer lo-Strang 2 Bögen R 22 und der letzte Bogen R 20 (wie im ursprünglichen Plan), jeweils 8/14 (Regel R 28).
- Bürkle gesamt: 1 × 8706-0007, 1 × 8706-0008, **4 × 8707-0006** (vorher 2), 3 × 8707-0008, 1 × 8705-0006, 1 × Reduzierer. Schlauch 6/12 849 mm, 8/14 773 mm.

## Neue und geänderte Druckteile

| Teil | Was | Befestigung (ohne Bohrung in der Wanne) |
|---|---|---|
| `p3BlendeEingang` | Doppelblende fürs V2-Fenster: O2 + CPAP 22 außen, 2 glatte Tüllen innen, Arm mit Klemme (nach links offen) für das Y hi | 4 × M3 im V2-Lochbild, von außen gesteckt |
| `p3BlendeAblass` | hi innen 6/12 bei X −7,5, lo innen 8/14 bei X 7,0 | V2-Fenster und V2-Lochbild |
| `p3BlendePatient` (Stand 03.12.) | von innen eingesetzt, gerade nach vorn. Zapfen 29,0 (0,5 Luft je Seite im Fenster 30, oben 0,8). Winkeltülle bei X −134 / Y −138,5, Kanäle mit Tropfendach. Flansch X −137,6 … −93,6: 0,5 Luft zur Ecksäule über den ganzen Einsetzweg, 1,0 zur Wandrippe rechts | 2 × M3 in die rechten V2-Löcher (X −98); gegen Verdrehen hält der Zapfen im Fenster, die linken V2-Löcher bleiben frei |
| `p3BockUnten` | hält W_hi_unten + W_lo_unten | auf den 2 vorhandenen Naht-Bodenschrauben (längere M3) |
| `p3BockOben` | hält W_hi_oben + W_lo_oben | 2 × M3 in die Riegel oben |
| `p3BockWhiao`, `p3BockWhiau` | halten die 2 neuen Winkel außen am QV hi | je 1 × M3 in das linke Riegel-Ende (oben / unten) |
| `p3HalterYlo` | Klemme am waagerechten Arm des Y lo | Nut klemmt auf der Wandrippe hinten X 66,4 |
| `p3HalterTmix` | Klemme am T, Schlitz für den Abgang | Schuh klemmt auf dem Naht-Rippenpaar vorn (X 0…13), 0,1 Luft je Seite |
| `p3HalterWlovorn`, `p3HalterRedlo` | Klemmen für vorderen 8er-Winkel und Reduzierer | je 1 × M3 in eine Träger-Zunge |
| `p3PiTraeger` + 4 `p3PiHuelse` | Platte flach über QV lo, Pi auf 4 losen Hülsen Ø 6 × 3 | 2 × M3 in Riegel oben R, 2 Laschen auf die 2 oberen vorhandenen Pi-Bolzen (M2,5) |
| `p3Traeger` (ersetzt `p2Traeger`) | bis X 124, Oberkante Z 50, 2 Zungen bis Z 97 | 4 vorhandene Bodendome |
| `p3RiegelOL`, `p3RiegelOR`, `p3RiegelUL` (V2 + Änderung) | Vorbohrungen Ø 2,6; links oben und unten ausgeklinkt (X −110 … −104,5), dort laufen die hi-Schläuche; unten links fällt dabei die Rippe oberhalb Z 29,5 weg | lose Teile, neu drucken oder von Hand nacharbeiten |
| `p3OCSHalterLo` (Lage) | OCS lo 40 nach rechts | am Träger |

Unverändert aus V2: Wannen, QVs, Riegel unten R, Deckel-Rahmen, Mulde, Klappe, Display, Pico, Step-down, WAGO, DC-Buchse, OCS hi + mix. Die 2 unteren Pi-Bolzen der rechten Wand bleiben ungenutzt.

Klemmen: Block mit runder Rinne, Arme 0,6 r über die Rohrmitte, Wand 2,4, Druck ohne Stützen und ohne Schrägen, PETG.

## Parameter zum Nachmessen

- `PASS = 0.2` (Spiel im Durchmesser), `BU_D` (aus `schlauchplan.BU`, teils geschätzt), `RED_BUND_D = 16`, `T_NABE_D` (alle in `teile/produktkasten_v3_fable.py`).
- Tüllen- und Y-Lagen: `X_HI`, `Z_HI`, `HI_STECK`, `X_LO`, `Z_LO`, `LO_STECK`, `Y_HI_Y`, `Y_LO_NABE` in `schlauchplan_fable.py`.

## Druckplatten (P1S, alle mit Abschiebeblock, Teile vorn unter Y 195)

Mit der Bambu-CLI geslict (02.12., 01:30):

| Platte | Inhalt | Zeit | Filament |
|---|---|---|---|
| `halter` | 4 Böcke, 4 Halter, Pi-Träger (umgedreht), 4 Hülsen; ohne Stützen | 1 h 45 | 51 g |
| `traeger` | OCS-Träger, 252 lang, ohne Brim | 1 h 58 | 75 g |
| `blenden` | 3 Blenden (Stützen nur vom Bett) + Riegel oben L/R + Riegel unten L | 5 h 24 | 147 g |
| `blende_patient` (03.12.) | nur die korrigierte Patient-Blende, Innenblock aufs Bett, Stützen nur vom Bett | 1 h 30 | 27 g |

Zeit enthält die 12 min Kühlen vor dem Abschieben. Gramm mit dem Filament der Vorlage; die Halter-Platte gehört in PETG. Tür offen lassen.

## Prüfung (Stand 01:30, Lauf 3 s)

- Schlauchplan (Router + analytische Prüfung gegen die Quader-Tabelle): 0 Fehler.
- Neue Druckteile gegen alle anderen Teile inklusive der V2-Wannen: 0 Überschneidungen. Alle neuen Teile dicht und einteilig.
- Schläuche gegen neue Druckteile: kein Abstand unter 1 mm.
- Bürkle gegen neue Druckteile: 1 Hinweis (Y_hi −1,2 an der Eingangsblende) = Endkappe der Kapsel im Modell. Echt: Y-Stamm endet 0,5 vor der Tüllenspitze.
- Schläuche und Bürkle gegen die echten V2-Netze: 4 Hinweise, keine neue Kollision (OCS-Tüllen länger als das Steckmaß; 8er-Winkelschenkel 0,4 im Amboss-Einlauf rechts wie in V2).
- Ansicht im Browser geöffnet: lädt, Ein-/Ausblenden und Teil-Info gehen.

## Stand / nächste Schritte

Fertig: Führung für die V2-Fenster, alle Teile, Ansicht, 3 Druckplatten geslict, FeatureScript-Datei. Nichts gedruckt, nichts in der Queue, nichts committet, nichts hochgeladen.

Offen:

1. **Engstellen, am echten Teil prüfen:** hi-Schläuche 1,0 neben der Getriebeplatte links (X −105); unterer hi-Bogen mit nur 0,8 gerader Strecke vor dem Winkel; Y-Stamm hi 0,5 vor der Tüllenspitze; Querleitung lo 1,8 hinter der Pi-Platte.
2. **Bogenradien unter der Regel** am unteren lo-Strang (R 22, R 22, R 20 bei 8/14). Knickt der Schlauch dort, hilft nur ein weiterer Winkel 8707-0008.
3. **Winkelschenkel im Nehmer:** außen hi ragt der Schenkel 8 in den Nehmer (innen sind es 7,7). Quetschstelle bleibt frei (55 freier Schlauch).
4. **Klemmsitze ohne Schraube** (T-Halter auf dem Naht-Rippenpaar, Y-lo-Halter auf der Wandrippe): 0,1 Luft je Seite, bei Bedarf ein Tropfen Kleber.
5. **Patient-Blende** hält an 2 Schrauben + Formschluss. Reicht das nicht: 2 Löcher links neu bohren (wäre die einzige Nacharbeit an der Wanne).
6. **Riegel:** OL, OR, UL neu drucken (auf der Blenden-Platte) oder die vorhandenen von Hand ausklinken und vorbohren.
7. Blenden drucken mit Stützen vom Bett (wie V2); Träger-Zungen 47 hoch, 3 dick: Steifigkeit zeigt der Druck.
8. Pi-Kabel und Schrauben sind nicht modelliert. FeatureScript nicht in Onshape geprüft.
9. Nach der Bürkle-Lieferung nachmessen und Parameter anpassen.

## Versuchs-Historie

| Datum | Aufbau | Beobachtung |
|---|---|---|
| 01.12.2026 | Winkel-Halter an den QVs zuerst als 4 Einzelklemmen mit Fuß auf der Riegel-Vorderseite. | Die QV-Bodenplatte liegt vor dem Riegel (X ab ±15,5, Y −26 … −20), 350–550 mm³ Überschneidung je Halter. |
| 01.12.2026 | Bock oben als Platte auf den Riegel-Oberkanten. | Die Display-Mulde beginnt bei Z 107,7, nur 1,7 über dem Riegel. Überschneidung 2077 mm³. |
| 01.12.2026 | Bock oben mit Flansch in der Lücke zwischen den QV-Platten (X ±15,3), Bock unten auf den Naht-Bodenschrauben. | 0 Überschneidungen, Schläuche frei. |
| 01.12.2026 | Patient-Blende wie V2 von außen. | Winkeltülle liegt 18 neben der Fenstermitte und passt nicht durchs Fenster 30. Darum von innen eingesetzt; Flansch an der Ecksäule ausgeschnitten. |
| 01.12.2026 | T-Halter mit durchgehender Bohrung. | Die (geschätzte) Nabenwulst des T dringt 1,1 ein. Freistich ergänzt. |
| 01.12.2026 | Zweiter Run: Lochbild der Blenden Eingang hi/lo von ±20 / ±20 auf X ±10 / Z ±20, Patient auf X −124 / −110 mit Schraubdomen. | Alle Schrauben frei von den Ecksäulen. Patient: der Dom oben links musste nach rechts, sonst 0,5 im Patientenschlauch. 0 Überschneidungen. |
| 01.12.2026 | Prüfung Schläuche + Bürkle gegen die echten V2-Netze statt gegen die Quader-Tabelle. | 5 Hinweise, alle erklärbar (OCS-Tüllen länger als das Steckmaß, Amboss-Einlauf wie in V2). Keine neue Kollision. |
| 02.12.2026 | Run 3: V2-Wannen sind gedruckt und bleiben. Eingang hi + lo durchs V2-Doppelfenster. hi-Gasse zuerst X −109 / −111,5. | Schlauch 0,5 in der Getriebeplatte bzw. Klemme passt nicht durchs Fenster. X −112 mit glatter Tülle, Klemme nach links offen, Z 56. |
| 02.12.2026 | hi: Y in der Gasse X −112, Schlauchbogen in den Nehmer. | Passt nicht (Bogen R 24 bräuchte X ≤ −119,5). 2 Winkel 8707-0006 außen am QV, Riegel-Enden links ausgeklinkt. |
| 02.12.2026 | lo: Y waagerecht hinter QV lo, Querleitung vom Router frei verlegt. | Segmente zu kurz für R 28, Kollision mit den Ablass-Schläuchen. Y 30° gekippt (Arm 1 waagerecht), Querleitung über 2 Stützpunkte geführt (Steigrohr X −92, quer Z 113; unten Gasse X 136,5). 0 Fehler. |
| 02.12.2026 | Pi-Träger mit Wandlasche (2 Bohrungen), T-Halter mit 2 Wandschrauben. | Ersetzt: Pi-Träger auf den vorhandenen Pi-Bolzen, T-Halter klemmt auf dem Naht-Rippenpaar. 0 Bohrungen in der Wanne. |
| 02.12.2026 | Druckplatten mit Abschiebeblock, per Bambu-CLI geslict. | Träger zuerst in der gesperrten Ecke vorn links (Abbruch), nach hinten auf Y 30 gerückt. halter 1 h 45 / 51 g, traeger 1 h 58 / 75 g, blenden 5 h 24 / 147 g. |
| 02.12.2026 | Blenden-Platte gedruckt (Stützen vom Bett, Baum). | Überall Support, abgebrochen. Umlegen hilft nicht: jede Blende hat Tüllen auf beiden Seiten des Flansches, in jeder Lage 1200–2600 mm² Überhang. Riegel UL/OL/OR als eigene Platte `riegel` ohne Stützen (1 h 45, 61 g) in die Queue. Blenden offen: teilen oder mit Stützen. |
| 03.12.2026 | Gedruckte Patient-Blende (Stand 60d4e54) in die gedruckte Wanne links (Stand 7f26af2) einsetzen. Alex: „Das Loch ist eigentlich fast zu klein und wenn man ihn doch durchkriegt, dann ist da halt diese Wulst von der Ecke.“ | Passt nicht. Netze aus beiden Druck-3MF überlagert: Wanne und Blende entsprechen dem aktuellen Code (keine alte Wand). In Einbaulage 0 Überschneidung, aber (1) Zapfen 29,4 im Fenster 30 = nur 0,3 Luft je Seite; (2) der Flansch war nur in Einbaulage um die Ecksäule ausgeschnitten (0,3 Luft): beim Einschieben nach vorn steht die Flanschkante X −139,1 auf 50 Höhe 1,0 in der Säule (bis X −138,1), auf den letzten 6 mm des Wegs; (3) der Schlauch 6/12 auf der Winkeltülle X −136 / Y −141 liegt 1,9 in der Säule (101 mm³); (4) Flansch rechts nur 0,4 neben der Wandrippe X −91,1. Die Prüfung vom 01.12. hat nur die Einbaulage und nur Schlauch-Mittellinien gegen neue Teile gerechnet. |
| 03.12.2026 | Blende korrigiert, Wanne unverändert: Zapfen 29,0 × 28,7 (Radius 2,5; oben 0,3 mehr Luft wegen der Brücke über dem Fenster). Säulen-Ausschnitt Radius 7,0 und nach hinten (+Y) verlängert, Flansch links ab X −137,6. Flansch rechts bis X −93,6. Winkeltülle auf X −134 / Y −138,5 (`schlauchplan_fable.PAT_W`). Platte `blende_patient`. | Gerader Einsetzweg 0 … 19,5 in 1-mm-Schritten gegen das gedruckte Wannennetz: 0 Überschneidung, auch 0,45 nach ±X / ±Z versetzt. Schlauch 1,2 neben der Säule. Schlauchplan 0 Fehler (Patient L 84 statt 86), 0 Überschneidungen neue Teile. Geslict 1 h 30 / 27 g. Einbau vor Träger und OCS (der Weg nach hinten braucht 20 mm frei). Die alte Kombiplatte `blenden` (und `pk_v3_blenden.3mf` im Druckwart) enthält noch die alte Patient-Blende. Noch nicht gedruckt. |
| 05.12.2026 | QV-Rahmen einteilig: Bodenplatte + 2 Ambosse als ein Teil (`quelle/qv2/gen_rahmen_einteilig.py`, Platte `druck/qv_rahmen_einteilig.3mf`, 2 Stück für hi + lo). Druck auf der Seite (Lage C aus `review_zusammenfassen.md`, Schichten in der Kraftebene), ohne Stützen, ohne Brim. Ambosse auf der Bettseite als Fuß bis zur Plattenkante verlängert (je 2 Beine, Durchlass 15,6 für Schlauch und Bock unten, hinteres Bein ab y 31 wegen Bock oben). Pilot als Tropfen, Wurzel außen Leiste 3,15 × 5, innen R 2,5. Lochbilder, Eckbohrungen, Ambossabstand 57, Führungsstege unverändert; die 2 mittleren Schrauben Platte → Amboss entfallen. Geslict 4 h 39 / 177 g für beide. | Erwartung: Steg 6200, Welle, Getriebeplatte, Riegel passen unverändert; Spalt weiter über Hülsenwand (zu ≈ 4,0 / offen ≈ 11,0 / neutral ≈ 7,5). Netz wasserdicht, 1 Körper, 0 Überschneidung im Ventil. Im Kastenmodell 0 Überschneidung nur mit **Fuß nach +X bei beiden QVs** (hi zur Mitte, lo nach außen); Fuß nach −X trifft bei hi die Böcke außen, bei lo Bock unten. Nicht geprüft: Schläuche und Bürkle-Winkel am Fuß (nicht im Netzmodell). Rest-Überhang: 6 Führungssteg-Anfänge je 4 × 2 und 2 Streifen 2,5 × 7,2, Pilotbohrung liegt waagerecht (ggf. aufreiben). Noch nicht gedruckt. |
