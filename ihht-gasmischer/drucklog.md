# Drucklog IHHT-Gasmischer

Ein Eintrag je Druck: was gedruckt wurde, aus welcher Datei, und wo es eingebaut ist. Neueste oben.
Claude trägt jeden Druck ein, sobald Alex ihn meldet oder ein Foto ihn zeigt, und fragt nach, wenn Variante oder Einbauort fehlen.
„?“ heißt: nicht notiert, nicht raten.

Dateien: `druck/…` liegt in diesem Repo, `ihht-pi/…` in `~/Desktop/projects/ihht-retrofit/ihht-pi/CAD/quetschventil/druck/`.

## Was gerade eingebaut ist (Stand 25.11.2026 abends)

| Platz | Teil | Version / Variante | Quelle |
|---|---|---|---|
| Wand, Grundplatte, 4 Knotenbleche | Development-Wand | v2.2 / v2.3 (orange) | Fotos 25.11. |
| QV links (hi) | Rahmen v2, Steg 6200, Gegenlagerscheibe, Getriebe v1 | Welle e ?, Hülse ?; Getriebeplatte + Hohlrad vom 24.11. oder Nachtdruck: ? | Alex 25.11. |
| QV rechts (lo) | wie links | Welle e ?, Hülse ?; welches der beiden das ältere Getriebe hat: ? | Alex 25.11. |
| OCS lo (klein), rechts der Mitte | Steckhalter Lo | Version ? (Schraube sitzt in einem selbst gebohrten Loch), M2-Löcher 2,4 | Foto 25.11. |
| OCS hi (groß), links der Mitte | Steckhalter Hi | v3.1 (dunkles Filament), OCS mit Rohr zur Wand eingeclipst, sitzt zu tief | Foto von oben 25.11. |
| OCS Mix, rechts unten | Steckhalter Mix | v3.1 gedruckt, passt aufs Raster; montiert: ? | Alex 25.11. |
| T-Stück | Druckteil | v3.1 gedruckt: ?; montiert: ? | – |
| SKR Pico | direkt auf dem Lochraster verschraubt (Rückseite der Wand, ohne den Pico-Träger aus dem Modell), USB-C und 2 Adern Versorgung angeschlossen | – | Foto 25.11. abends |

## Printing-Backlog (Stand 28.11.2026)

Ab 29.11.2026 steht, was als Nächstes gedruckt wird, in der Druckqueue (`../druckqueue/`). Diese Liste wird nicht mehr gepflegt.

Druckfertig, noch nicht gedruckt:

- `druck/produktkasten_innen_1_deckel.3mf`: Deckel (~130 g, ohne Stützen)
- `druck/produktkasten_innen_2_zwischenboden.3mf`: Zwischenboden Raster 10 (~110 g, ohne Stützen)
- `druck/produktkasten_innen_3_boecke_konsolen.3mf`: 2 QV-Böcke + 6 Konsolen (~180 g, ohne Stützen)
- `druck/produktkasten_innen_4_blenden.3mf`: 5 Blenden (O2, 2 × CPAP 22, 2 × 8/14), Baumstützen (~80 g)
- `druck/produktkasten_v1.3mf`: Außenwanne Produktkasten V1, 246 × 165 × 155, ~540 g, ohne Stützen (29.11., für die Nacht)
- `druck/cpap_cpap_adapter.3mf`: Adapter CPAP auf CPAP (20 min, 5 g, ohne Stützen)
- `druck/cpap_o2_adapter.3mf`: Adapter CPAP auf Tülle 7 (19 min, 3,5 g, ohne Stützen)
- `druck/development_wand_hi_mix.3mf`
- `druck/development_wand_hi.3mf`: nur Steckhalter Hi v3.2 (großer OCS 3F 3.0, Rohr zur Wand, Tülle Y −22), Baumstützen (29.11.)
- Distanzplatten 2 mm aus `druck/qv_neue_motoren.3mf`: gedruckt oder nicht: ?

Noch zu konstruieren:

- ~~Welle mit weiterem M8-Loch (Variante 2)~~ entfällt: M8 geht doch in Variante 1 (Alex 03.12.)

## Parameter und Ergebnis (Passungen, Varianten)

Regel (Alex 26.11.): Zu jeder gedruckten Variante eines Teils stehen hier die Maße, die Druckeinstellungen, der Commit und das Ergebnis am Teil.
Ohne das wissen wir in 2 Wochen nicht mehr, was gedruckt wurde, und drucken alles neu. Maße in mm, Soll aus der Quelle (nicht nachgemessen, außer es steht da).

| Teil / Variante | Datei, Commit | Maße (Soll) | Druck | Ergebnis am Teil | Nächster Schritt |
|---|---|---|---|---|---|
| Y-Splitter (Druck), Variante 1 | `druck/y_splitter_druck.3mf`, Quelle `quelle/y_splitter_druck_3mf.py` | Außenmaße wie Bürkle-Modell (`ihht/buerkle.py`): Arme 60° auseinander, Arm-Ø h 7,7 / 8,8 (die V3-Klemmen greifen dort), Nabe Ø 1,35 h. Tülle an den letzten 9,2: hi wie T-Stück v3.4 (Kern 7,0, Wellen 7,5, Spitze 6,2, Bohrung 5,0), lo wie Reduzierer 8/6 (Kern 9,0, Wellen 9,5, Spitze 8,2, Bohrung 6,5) | liegend, Flachstelle 0,45 unter dem Wellenscheitel, 0,2 Schicht, 5 Wände, 50 %, keine Stützen | auf Bett B 03.12., Ergebnis: ? | – |
| Welle mit Zapfen, M8-Kern, **Variante 1** | `druck/qv_welle_m8kern_e3_5.3mf`, Commit e506d08 (26.11.), Quelle `quelle/qv2/gen_getriebe.py` (`M8_*`) | e 3,5. Loch für M8 × 70 in 3 Stufen: **8,3** frei durch den Exzenter (`M8_FREI`), **8,0** im 10-mm-Zapfen für das 6200 (`M8_ZAPF`, Wand 1,0), **7,2** Kernloch hinten 12 lang, selbstschneidend (`M8_SELF`). Lochgrund z −30,25 | stehend auf dem hinteren Zapfen Ø 14, 0,2 Schicht, 4 Wände, 40 % Füllung, Arachne, Brim 5, keine Stützen | **03.12. (Alex): Korrektur, die M8 ging doch hinein, Variante 1 ist okay so.** Frühere Meldung: 26.11. (Alex): M8 geht nicht hinein, viel zu eng. Sie klemmt schon ganz oben am Einstieg**, also in der Stufe 8,0 im Zapfen (Einstieg von vorn). Alex versucht, sie mit Werkzeug einzudrehen; Ausgang: ? | – (Variante 2 entfällt, 03.12.) |
| Lagerhülse dünn, Wand 1,5 / 1,0 | `druck/qv_huelsen_duenn.3mf`, Quelle `quelle/qv_huelsen_3mf.py` | Bohrung 40,4, Länge 24 + Bund 1 (innen Ø 35). Wand 1,5 (außen 43,4, 1 Punkt) und 1,0 (außen 42,4, 3 Punkte). Vorhandene dünnere Hülse ist laut Alex noch zu dick; ihr Messwert liegt hier nicht vor: ? | Bund unten, 0,2 Schicht, 4 Wände, Arachne, kein Brim | gedruckt (Alex 26.11.), Ergebnis am Teil: ? | – |
| Hohlrad mit Kragen + Steckgriff, Variante 1 | `druck/qv_hohlrad_griff.3mf` (gelöscht, steht in Commit 8040341), Quelle `quelle/qv2/gen_getriebe.py` (`KR_*`, `GR_*`) | Kragen R 34,4 bis 37,6. Schlitze Ø 6,2, Zapfen Ø 5,8, Abstand 20, Griff 4,6 dick, Griff steckt radial | Scheibe unten, 0,2 Schicht, 4 Wände, 40 %, kein Brim | nicht gedruckt. Verworfen (Alex 26.11.): in der Rad-Ebene kein Platz für den Griff, Zugang nur parallel zur Achse | Variante 2: Griff axial aufstecken |
| Hohlrad mit Kragen + Steckgriff, Variante 2 | `druck/qv_hohlrad_griff_v2.3mf`, Quelle `quelle/qv2/gen_getriebe.py` (`KR_*`, `GR_*`, `griff()`), `quelle/qv_hohlrad_griff_3mf.py` | Kragen R 34,4 bis 37,6, hinten bis z −27,5. 8 Schlitzpaare alle 45°, Schlitz 6,2 breit, Abstand 12, nach hinten offen. Griff: Klaue 20 breit, Nut 3,8 für die Kragenwand 3,2 (0,3 Spiel je Seite), 2 Nasen 5,8. Stiel 20 × 7 bis 9, Hebel 20 × 12, reicht bis R 130. Griff wird axial von hinten oben aufgeschoben | Hohlrad Scheibe unten, Griff auf der Seite liegend, 0,2 Schicht, 4 Wände, 40 %, kein Brim, keine Stützen | gedruckt in der Nacht 26./27.11. (Alex), Ergebnis am Teil: ?. Im Modell: Schwenken ±42° frei, Abziehen und Aufstecken ±34° frei (nötig 22,5°). An beiden Ventilplätzen der Development-Wand gegen alle Teile des Moduls geprüft: frei. Erste Fassung (6 Paare, Klaue 24) ließ sich nur bis ±20° abziehen, Umstecken wäre nicht gegangen | – |
| Ritzel v2 (langer Schaft) | `druck/qv_ritzel_lang.3mf`, Quelle `quelle/qv2/gen_getriebe.py` (`RITZEL_LANG`), `quelle/qv_ritzel_lang_3mf.py` | 13 Zähne Modul 1 über 19,3 Länge (z −29,5 bis −10,2), keine Nabe. Bohrung: rund 5,8 auf 7,5, dann D 5,50 / 2,25 mit 2 Quetschstegen. M5-Madenschraube radial bei z −20,1 (Kernloch 4,2). Ausgelegt für Schaft bis 24 ab Flansch (dann 0,4 Luft zur Hohlrad-Scheibe) | Motorseite unten, 0,2 Schicht, 6 Wände, 40 %, Brim 5, keine Stützen | gedruckt (Alex 26.11.), Ergebnis am Teil: ? | – |
| Motor-Distanzplatte | `druck/qv_motor_distanz.3mf`, Quelle `quelle/qv_motor_distanz_3mf.py` | 42,3 × 42,3 × 2,0, Mittelloch Ø 22,4, 4 × Ø 3,4 im Raster 31 | flach, 0,2 Schicht, 3 Wände, 40 %, kein Brim | noch nicht gedruckt | – |
| Ritzel v1 (zum Vergleich) | ihht-pi `getriebe_v1_ohne_welle.3mf` (24.11.) | Nabe Ø 15,4 von z −29,5 bis −18,2, Zähne nur −18,2 bis −10,2, runder Einlauf 3 | – | eingebaut mit den alten Motoren. Mit den neuen Motoren (26.11., Alex): Nabe läuft in die Innenverzahnung, blockiert | ersetzt durch v2 |
| M8-Akkuschrauber-Aufsatz, Variante 1 | `druck/m8_akkuschrauber_aufsatz.3mf`, Quelle `quelle/m8_akkuschrauber_aufsatz_3mf.py` | Kopf Ø 20 × 10, Tasche SW 13,4 × 6,5 tief. Schaft A SW 8,5 × 28 (Bohrfutter), Schaft B SW 6,25 × 26 (Bit) | Tasche unten, 0,2 Schicht, 8 Wände, 40 %, kein Brim, keine Stützen | gedruckt (Alex 26.11.), Ergebnis am Teil: ? | – |
| Adapter CPAP auf Tülle 7, Variante 1 | `druck/cpap_o2_adapter.3mf`, Quelle `quelle/cpap_o2_adapter_3mf.py`, Maße aus `quelle/ihht/anschluesse.py` (`cpap_pi`, `o2`) | CPAP-Seite: Kern Ø 22,5, Wellen Ø 24,0, Bohrung Ø 20,4, 16,2 lang. Dünne Tülle: Kern Ø 7,0, Wellen Ø 7,5, Bohrung Ø 5,0, Spitze Ø 6,2, 12 lang. 45°-Kegel dazwischen, Wand 1,6. Höhe 36,7 | CPAP-Seite unten, 0,2 Schicht, 4 Wände, 40 %, kein Brim, keine Stützen | noch nicht gedruckt | – |
| Adapter CPAP auf CPAP, Variante 1 | `druck/cpap_cpap_adapter.3mf`, Quelle `quelle/cpap_cpap_adapter_3mf.py`, Maße aus `quelle/ihht/anschluesse.py` (`cpap_pi`) | Zwei CPAP-Tüllen Rücken an Rücken: Kern Ø 22,5, Wellen Ø 24,0, Bohrung Ø 20,4, je 16,2 lang, Bund 4 dazwischen. Höhe 36,4. Obere Tülle: Wellen-Stufen als 45°-Schräge | stehend, 0,2 Schicht, 4 Wände, 40 %, kein Brim, keine Stützen | noch nicht gedruckt | – |
| T-Stück v3.4 | `druck/development_wand_t.3mf`, Commit 703be89, Quelle `quelle/ihht/wand.py` (`TS_*`) | Bohrung 5,0, Tüllen Ø 7,0, Wellen Ø 7,5, Spitze 6,2, Mutterschacht SW 5,9 | Vorderseite unten, 0,2 Schicht, 5 Wände, 50 %, kein Brim, keine Stützen | aus dem Backlog gestrichen, Ergebnis nicht gemeldet | – |

## Drucke

| Datum | Datei | Teile / Variante | gedruckt | eingebaut | Ergebnis |
|---|---|---|---|---|---|
| 03.12. | `druck/qv_hohlrad_ohne_griff.3mf`, Quelle `quelle/qv_hohlrad_3mf.py` | 2 × Hohlrad ohne Griff-Kragen (QV_GRIFF=0: kein Kragen, keine Schlitze; Verzahnung, Tasche, Hals, M3 wie v2). Alex 03.12.: Kragen für den Steckgriff wird nicht gebraucht, Steckgriff entfällt. Die Hohlräder aus Bett A haben ihn noch | 2 h 21, 59 g, ohne Stützen | – | – |
| 03.12. | `druck/qv_satz_bett_a.3mf` (Queue) | QV-Satz für den Gasmischer, Bett A: 2 × Hohlrad mit Kragen v2 + Steckgriff, Rahmen v2 (Bodenplatte, 2 Ambosse) für QV hi, 2 × Lagerhülse Wand 1,0 | in der Queue (ca. 4 h 57, 194 g) | – | – |
| 03.12. | `druck/qv_satz_bett_b.3mf` (Queue) | QV-Satz für den Gasmischer, Bett B: Rahmen v2 für QV lo, 2 × Steg 6200, 2 × Welle M8-Kern e 3,5 + Distanzring, 2 × Ritzel v2, Y-Splitter hi 6/12 + lo 8/14 (Druck-Ersatz für Bürkle 8706-0007/-0008, bis die bestellten da sind) | in der Queue (ca. 4 h 58, 194 g) | – | – |
| 02.12. | `druck/development_wand_t_v35.3mf` (Queue-Job `1-2026-12-02-t-stueck-v35`, automatisch mit Abschieben) | T-Stück v3.5a + v3.5b auf einer Platte (Alex: „ein Anschluss passt genau, die 2 anderen mind. 1 mm dicker, vielleicht 2“). Angenommen: lo + Mix (waagerecht, Muffe zum OCS) zu locker, hi (nach unten) passt. a = 1 Punkt hinten: lo + Mix Kern 8,0 / Wellen 8,5 / Spitze 7,2; b = 2 Punkte: Kern 9,0 / Wellen 9,5 / Spitze 8,2. hi wie v3.4 (7,0 / 7,5 / 6,2), Bohrung überall 5,0. Vorderseite unten, 0,2, 5 Wände, 50 %, kein Brim, keine Stützen | in der Queue (Prio 1, 1 h 29, 28 g) | – | Melden: welche Variante sitzt auf lo / Mix; falls doch hi der zu lockere ist, die passende Zugabe trotzdem ablesbar |
| 01.12. | `druck/produktkasten_v2_anschluesse.3mf` (Platte `anschluesse` in `quelle/produktkasten_v2_platten_3mf.py`) | Anschlüsse 8/14 mit Kanälen: Sammler (Oberseite aufs Bett), Blenden Eingang + Ablass (Außenseite oben), Blende Patient (Innenseite oben), 2 Splitter + 2 Ablass-Winkel (Vorderseite aufs Bett), 2 Zufuhr-Winkel (Einbaulage). 0,2 / 5 Wände / 40 %, Baumstützen nur vom Bett | übergeben (6 h 32, 182 g) | – | In den Kanälen dürfen keine Stützen sein: Beim Öffnen die Projekteinstellungen laden (Stützen nur vom Bett) |
| 01.12. | `druck/produktkasten_v2_getriebe_einzeln.3mf` (Platte `getriebe_einzeln` in `quelle/produktkasten_v2_platten_3mf.py`) | 1 QV-Getriebeplatte mit Motor-Distanz 2, allein vorn (Y 26–94, lange Seite in X), Testteil für das automatische Abschieben (Dauerdruck P1S) | übergeben (58 min, 41 g) | – | Klappt der Test, braucht die Klappe-Platte nur noch 1 Getriebeplatte |
| 01.12. | `druck/produktkasten_v2_tag.3mf`, Quelle `quelle/produktkasten_v2_platten_3mf.py` | Tagplatte: Deckel-Rahmen rechts (Oberseite aufs Bett) + OCS-Träger (Stützen nur vom Bett unter den Armen) + Steckhalter Hi v3.6 + Adapter CPAP-CPAP + Adapter CPAP-Tülle 7, Kleinteile mit ihren eigenen Einstellungen. Motor-Distanzplatten entfallen (in der Getriebeplatte, siehe Klappe) | ja (Alex 01.12.; 3 h 39, 165 g) | – | ersetzt die Einzelplatten Träger und Deckel rechts + Klappe sowie die Einzeldateien der Kleinteile (Alex: weniger Platten) |
| 01.12. | `druck/produktkasten_v2_klappe.3mf` | Display-Klappe (Außenseite aufs Bett) + 2 QV-Getriebeplatten mit eingebauter Motor-Distanz 2 mm (Rückseite aufs Bett), ohne Stützen | ja (Alex 01.12.; 2 h 52, 133 g) | – | Alex 01.12.: keine separaten Distanzplatten, Getriebeplatte hinten 2 dicker (`MOTOR_DIST` in `quelle/qv2/gen_getriebe.py`). Motorschrauben 2 länger |
| 01.12. abends | `druck/produktkasten_v2_deckel_links.3mf` (neu) | Deckel-Rahmen links **ohne Mulde**, Oberseite aufs Bett, 6 Dome für Einschmelzmuttern M3 × 4. Stützen nur unter der Lasche über der Naht | 02.12. Fehldruck auf P1S …740 (Standardmodus), nochmal drucken (1 h 54, 87 g) | – | ersetzt den Rahmen mit Mulde (Alex: riesige Stützfläche). **02.12.: Erste Schicht hat sich gelöst, klebte an der Düse und riss die magnetische Kopfabdeckung ab.** Gesendet mit Auto Bed Leveling AUS (Voreinstellung im Sendedialog), große flache Fläche 223 × 213 → Neudruck mit Bed Leveling AN |
| 01.12. abends | `druck/produktkasten_v2_mulde.3mf` | Display-Mulde (Boden aufs Bett) + Klötzchen Mittelschraube vorn, ohne Stützen. Montage: 6 × M3 × 8 von unten in die Dome, Klötzchen 2 × M3 × 10 von oben | übergeben (1 h 51, 100 g) | – | – |
| 01.12. | `druck/produktkasten_v2_deckel_links.3mf` (alter Stand) | Deckel-Rahmen links mit Mulde, Oberseite aufs Bett. Stützen unter dem Mulden-Boden | NICHT drucken (10 h, 249 g) | – | verworfen (Alex 01.12.): Mulden-Boden auf riesiger Stützfläche; Mulde hing zudem nur an 2 Stegen vorn |
| 01.12. | `druck/produktkasten_v2_innen_riegel.3mf`, Quelle `quelle/produktkasten_v2_innen_3mf.py` | Riegel unten L/R (Einbaulage) + Riegel oben L/R (flach), 3 Wände, 15 %, ohne Stützen | ja (Alex 01.12.) | – | – |
| 30.11./01.12. nachts | `druck/produktkasten_v2_wanne_links.3mf` | Wanne links V2, weiß | ja | – | Alex: wunderschön. Bambu Studio hat trotz `enable_support = 0` in der Datei Baumstützen gedruckt (eigenes Prozessprofil). Dichte Stützen unter der Bodenlasche (1,9 hoch, 9 breit) kaum zu entfernen, mit der Zange ein Loch ins Teil gerissen. Lasche lag 0,5 zu tief → rechte Hälfte angepasst |
| 01.12. | `druck/produktkasten_v2_wanne_rechts.3mf` | Wanne rechts V2 mit Aussparungen für die Laschen der linken Hälfte (0,3 Luft), weiß | ja (Alex 01.12.) | – | – |
| 25.11. abends | ihht-pi `welle_zapfen_6200_e3_5.3mf` | Welle mit Zapfen e 3,5 + Distanzring (V9), 1 Stück | ja | noch nicht (Alex fragte nach dem Ring) | – |
| 28.11. | `druck/cpap_cpap_adapter.3mf` | Adapter CPAP-Schlauch auf CPAP-Schlauch, gerade, 1 Stück | übergeben, noch nicht gedruckt (20 min, 5 g) | – | Alex: eilig, ein Stück |
| 28.11. | `druck/cpap_o2_adapter.3mf` | Adapter CPAP-Schlauch (22 mm) auf dünne Tülle Ø 7, gerade 1:1, 1 Stück | übergeben, noch nicht gedruckt (19 min, 3,5 g) | – | Alex: CPAP-Schlauch an den Ausgang des Mischers anschließen. Wie die Splitter, aber ohne Verzweigung |
| 26.11. | `druck/qv_hohlrad_griff_v2.3mf` | 2 × Hohlrad mit Kragen und Schlitzen + 1 Steckgriff Variante 2 (Klaue von hinten über den Kragen, Hebel hinter der Getriebeplatte). Ersetzt beide Hohlräder | gedruckt in der Nacht 26./27.11. (Alex) | – | Alex 26.11.: Griff nur parallel zur Achse möglich. Im Modell der Development-Wand (claude_chassis) passt er an beiden Plätzen. Offen bleibt, was nicht im Modell ist: Kabel, Schläuche in echter Lage, Distanzplatte |
| 26.11. | `druck/qv_neue_motoren.3mf` | Alles für die neuen Motoren in einer Datei: 2 × Ritzel v2 + 2 × Distanzplatte 2 mm | Ritzel gedruckt (Alex 26.11., aus dieser oder der Einzeldatei: ?), Distanzplatten: ? | – | Gleiche Teile wie die zwei Einzeldateien darunter (Alex: alles in eine 3MF) |
| 26.11. | `druck/qv_motor_distanz.3mf` | Distanzplatte 2 mm zwischen Motor und Getriebeplatte, 2 Stück (42,3 × 42,3, Mittelloch Ø 22,4, 4 × Ø 3,4) | übergeben, noch nicht gedruckt | – | Für die neuen Motoren: Schaftspitze hätte sonst nur 0,4 Luft zur Hohlrad-Scheibe. Motorschrauben 2 länger |
| 26.11. | `druck/qv_ritzel_lang.3mf` | Ritzel v2 für die neuen Motoren (Schaft länger), 2 Stück: Zähne über die ganze Länge, runder Einlauf 7,5 | Ritzel gedruckt (Alex 26.11., aus dieser oder der Kombi-Datei: ?) | – | Alex: neue Motoren, Schaft ab Passungsring ca. 21,5 bis 22 statt 18. Altes Ritzel sitzt zu weit vorn, Nabe blockiert die Innenverzahnung |
| 26.11. | `druck/m8_akkuschrauber_aufsatz.3mf` | Akkuschrauber-Aufsatz für die M8 (Sechskantkopf SW 13), 2 Varianten: Schaft SW 8,5 fürs Bohrfutter, Schaft SW 6,25 für den Bithalter | gedruckt (Alex 26.11.) | – | Alex: M8 mit dem Akkuschrauber eindrehen statt 200 Handbewegungen |
| 26.11. | `druck/qv_hohlrad_griff.3mf` (gelöscht, ersetzt durch v2) | 2 × Hohlrad mit Kragen und Steckschlitzen + 1 Steckgriff (Gabel, 2 Zapfen). Ersetzt beide Hohlräder | übergeben, NICHT drucken (2 h 54, 95 g) | – | **Verworfen (Alex 26.11.): Griff steckt radial in der Rad-Ebene, dort ist kein Platz. Zugang nur parallel zur Achse, mit wenig Winkel → Variante 2.** Alex: Hohlrad mit abnehmbarem Griff, um den Exzenter mit mehr Kraft von Hand zu drehen |
| 26.11. | `druck/qv_huelsen_duenn.3mf` | Lagerhülsen dünner, 4 Stück: 2 × Wand 1,5 (außen 43,4, 1 Punkt) + 2 × Wand 1,0 (außen 42,4, 3 Punkte); Punkte vertieft oben auf dem Bodensaum. Erste Fassung der Datei hatte 2,0 + 1,5; Alex: 2,0 ist zu viel, nur 1,5 und weniger. Bohrung 40,4 | gedruckt (Alex 26.11.) | – | Alex: auch die dünnere vorhandene Hülse ist noch zu stark. Deren Wand ist nicht gemessen, darum 2 Stufen |
| 26.11. | `druck/development_wand_t.3mf` | T-Stück v3.4: druckt ohne Stützen (Tüllen liegen flach auf dem Bett, Beine unter den Schraubstellen), 1 Stück | aus dem Backlog gestrichen (Alex 26.11.; ob gedruckt oder nicht mehr nötig: ?) (40 min, 14 g) | – | Ersetzt v3.3 |
| 26.11. | `druck/o2_mundstueck_und_t.3mf` | Eine Platte: O2-Mundstück v2 + T-Stück v3.4, alles ohne Stützen | aus dem Backlog gestrichen (Alex 26.11.; ob gedruckt oder nicht mehr nötig: ?) (1 h 53, 45 g) | – | Mundstück unverändert |
| 26.11. | `druck/o2_mundstueck_und_t.3mf` (alter Stand) | Eine Platte: O2-Mundstück v2 + T-Stück v3.3 (mit Baumstützen) | T-Stück gedruckt (Mundstück: ?) | nein | T-Stück unbrauchbar: Stützen auch innen in den Kanälen → v3.4 | Gleiche Teile wie die beiden Einzeldateien darunter |
| 26.11. | `druck/development_wand_t.3mf` (alter Stand) | T-Stück v3.3: Bohrung 5, Tüllen Ø 7 mit Wellen bis 7,5, 1 Stück | durch v3.4 ersetzt | – | – |
| 26.11. | `druck/o2_mundstueck.3mf` | O2-Mundstück mit Reservoirbeutel v2 (mit Gewinde): Grundkörper, Ventilring, Mundrohr | aus dem Backlog gestrichen (Alex 26.11.; ob gedruckt oder nicht mehr nötig: ?) (1 h 23) | – | – |
| 26.11. | `druck/qv_welle_m8kern_e3_5.3mf` | Welle mit Zapfen e 3,5 und M8-Kern (M8 × 70 von vorn durch das 6200) + Distanzring, 1 Stück | gedruckt (Anzahl ?) | nein | Die ihht-pi-Datei `welle_zapfen_6200_e3_5.3mf` ist seit 26.11. dieselbe Geometrie; der Druck vom 25.11. hat noch das M3-Kernloch **03.12. (Alex): falsche Angabe, M8 ging doch hinein, Welle okay.** Ursprünglich: Ergebnis (Alex 26.11.): M8 geht nicht hinein, Loch viel zu eng → weiter machen. Maße siehe „Parameter und Ergebnis“.** |
| 26.11. | `druck/quetschventil_v3.3mf` | Quetschventil v3 (M8-Kern, 2 × 608, 2 × 6905, e 4,5): Rückwand, Steg, Getriebeplatte, Hohlrad, Welle, Klemmhülse, Ritzel, 2 Distanzscheiben. Ambosse und Motor vom alten Ventil | übergeben, NICHT drucken | – | Braucht 608 und 6905. Vorhanden sind 2 × 6203 und 6200 (Alex 26.11.), die passen hier nicht |
| 29.11. | `druck/development_wand_hi.3mf` | Steckhalter Hi v3.6 (rechte Rastleiste 0,4 enger, Wulst 1,0 über die Platine) | übergeben, noch nicht gedruckt | – | – |
| 29.11. | `druck/development_wand_hi.3mf` (Stand v3.5) | Steckhalter Hi v3.5 (Lochbild nach Scan + Datenblatt, OCS 120,5 lang) | ja | ja (Hi) | passt, Zapfen gut; rechte Leiste zu weit offen, Platine schräg → v3.6 |
| 25.11. | `druck/development_wand_hi_mix.3mf` | Steckhalter Hi + Mix v3.2 (Rohr zur Wand, Tülle Y −22) | übergeben, noch nicht gedruckt | – | – |
| 25.11. | `druck/development_wand_hi_mix_t.3mf` | Steckhalter Hi + Mix v3.1, T-Stück v3.1 | ja (Halter sicher, T-Stück ?) | Hi ja | Mix passt aufs Raster. Hi: OCS mit Rohr zur Wand eingesetzt, dafür zu niedrig → v3.2 |
| 25.11. | `druck/development_wand_ocs_alle.3mf` | Steckhalter Hi, Mix, Lo, T-Stück v3.0 | ja | nein | Clip hält die Platine perfekt. Für Rohr vorn zu hoch, Löcher passten in dieser Lage nicht → v3.1 |
| 24./25.11. nachts | ihht-pi, Datei ? | ein komplettes QV (Rahmen v2, Steg 6200, Getriebe, Welle e ?) | ja | ja, Seite ? | dichtet gerade so, geschätzt 97 % |
| 24.11. | ihht-pi `getriebe_v1.3mf` oder `getriebe_v1_ohne_welle.3mf`: ? | Getriebeplatte, Hohlrad, Ritzel (Welle e 3,5 nur in der ersten Datei) | ja | ja, im anderen QV | dieses QV dichtet nicht, es fehlen 1 bis 2 mm |
| vor 25.11. | `druck/development_wand_1_wand.3mf`, `_2_…`, `_3_…` | Wand, Grundplatte, Träger, Knotenbleche | ja | ja | steht, Raster stimmt mit dem Modell |

**Lagerhülse gilt: Wand 1,0** (Alex 03.12.), Stückliste-Platte `produkte/dateien/ihht-gasmischer/qv_huelse_wand1_0.3mf`.

**Lagerhülsen (Alex 26.11.):** Es gibt zwei Hülsen über den 6203 (ihht-pi `huelse_v1.3mf`, Druck 23.11.). Laut Alex funktioniert die dünnere besser.
Laut Quelle haben beide 2,5 Wand und unterscheiden sich nur in der Bohrung: „eng“ = Bohrung 40,2, außen 45,2, Bund ohne Kerbe; „weit“ = Bohrung 40,4, außen 45,4, eine Kerbe im Bund.
Alex (26.11.) sieht aber an den Teilen deutlich verschiedene Wandstärken und an beiden eine Kerbe (wohl die Naht). Die Quelle passt also nicht zu den Teilen; welche Wand die zwei Hülsen wirklich haben: ? (nicht gemessen).

Ältere Drucke (vor dem 24.11.) stehen in `development_wand.md` und in ihht-pi `VERSUCHE.md`, dort ohne Einbau-Status.
