# Produktkasten V2 „Tandem flach“

Stand 01.12.2026. V2 ist Alex' Favorit aus der Layout-Studie ([layout_studie.md](layout_studie.md)) und als Modell mit Schläuchen ausgearbeitet.

| Bestandteil | Datei |
|---|---|
| Quelle | `quelle/teile/produktkasten_v2.py` |
| Onshape-Feature „Produktkasten V2 Tandem flach“ | `quelle/produktkasten_v2.fs` (aus `build.py`) |
| Prüfung und Ansicht | `quelle/produktkasten_v2_schlauch.py`, erzeugt `ansicht/produktkasten_v2.html` |

V0 (`teile/produktkasten.py`, [produktkasten.md](produktkasten.md)) bleibt unverändert. V2 liest daraus nur Maße, Riegel, QVs, Formstücke und die OCS-Dummies.

## Maße und Orientierung

- **Außenmaß:** 303,2 × 213,2 × 131. Die Wanne ist 128,6 hoch, der Rahmen 2,4. Tiefe : Höhe ≈ φ.
- **Wand 3,0** (seit 02.12., vorher 2,4): etwa 2× so steif (Dicke hoch drei), nach außen dicker, Innenraum unverändert. Boden bleibt 2,4. Druck: Wand massiv aus Perimetern (Bambu etwa 7 Wandlinien), Infill spielt keine Rolle. Etwa +15 % Material und Zeit an der Wanne.
- **Wandrippen:** 14 senkrechte Rippen, 3 dick, 8 tief, ohne Support, jeweils mittig in den freien Wandfeldern (Abstand etwa 30–60).
  - Front X −91 / −46 / 56 / 99, Rückwand X −99 / −66 / −36 / 34 / 66 / 99, links Y −101 / −51, rechts Y −91 / −51.
  - Lage per Kollisionssuche über alle Teile (beide Varianten, Klappe zu/auf, Freiräume, Wandbohrungen).
  - Wo unten Teile sitzen (OCS-Mix-Halter, WAGO, DC-Buchse, Motoren), beginnt die Rippe höher und hat unten eine 45°-Schräge.
  - Oben enden alle unter dem Rahmensaum (Z 119,6), der die Oberkante hält.
  - Pi und Pico sind dafür auf Y −1 nach hinten gerückt (vorher −17,5 / −15).
- **Deckel-Rahmen hält die Wandoberkanten:** Innensaum 8 tief, 2,4 dick, 0,2 Luft. Über dem Display liegt die Mulde direkt an der Frontwand. Verschraubt mit 6 Schrauben: 4 Ecksäulen (M3 von oben) und je eine Mittelschraube an den langen Seiten bei X −30, waagerecht von außen (M3 × 12 selbstschneidend) in einen Klotz am Rahmen (vorn unter der Mulde auf Z 104, hinten am Saum auf Z 122).
- **Blickrichtung:** Der Nutzer steht vor der langen Seite, −Y ist vorn.
- **Koordinaten:** wie V0 (QV-Achsen X ±60). Der Kasten liegt deshalb außermittig in Y: von −153,6 bis 58,4.

## Aufbau

- **QVs:** Lage wie in V0, aber direkt vor der Rückwand (Motor bis Y 48, Rückwand innen Y 56).
  - Riegel unten wie V0.
  - Riegel oben ohne Flansch: Er hält über die zwei oberen Amboss-Schrauben am QV, weil es keinen Zwischenboden mehr gibt.
- **Anschlüsse hinten, alle links unten zusammen:**
  - Eingänge hi (O2) und lo (CPAP 22) in einer Doppelblende bei X −101,5, Z 48. Die Tüllen sitzen 20 auseinander, hi bei X −109 und lo bei X −89.
  - DC-Buchse direkt darunter (X −101,5, Z 14).
  - hi läuft fast gerade durch die linke Gasse nach vorn.
  - lo hat an der Blende eine Winkeltülle nach oben. Die Leitung steigt auf Z 117, läuft quer hinter den QVs über die Ablass-Blende (Y 40) und rechts senkrecht hinunter in die Gasse. Alle Bögen liegen in Achsebenen.
  - Ablass hi + lo in einer Doppelblende (X ±7,5, Z 75), gerade durch den Mittelkanal.
  - Weil keine Querleitung vor den QVs liegt, sitzen die QVs direkt an der Rückwand, und vorn bleibt ein Streifen von 78 Tiefe.
- **Vorn (Streifen 78 tief):** Alle drei OCS stehen hochkant, Tüllen oben.
  - Mix ist an die Frontwand geschraubt.
  - hi und lo stehen auf einem Träger dahinter (Platte, Fuß aufs Bodenraster, Rippen).
- **Sammler statt T-Stück:** Ein Balken zwischen den OCS-Reihen auf Z 56..66 liegt auf zwei Trägerarmen.
  - Seine drei Tüllen zeigen nach unten, senkrecht über hi-Auslass, lo-Auslass und Mix-Einlass.
  - Dadurch sind drei kurze, gerade Schläuche ohne Bogen nötig.
- **Steigleitungen:**
  - Der Zufuhr-Winkel hat die Reduzierung eingebaut: QV-Seite je nach Variante, Auslass immer 6/12. Ein Reduzierstück entfällt.
  - Die Leitung führt senkrecht auf Z 84, dann schräg nach vorn und senkrecht in den OCS-Einlass.
- **Patient:** Die Leitung geht vom Mix-Auslass hoch, auf Z 84 über die OCS nach links und dann runter in die Winkeltülle der CPAP-Blende.
  - Die Blende sitzt vorn links unten (X −118, Z 30).
- **Display-Klappe:** vorn links, lange Seite an der Vorderkante (Bildmitte X −47,4 / Y −73,1).
  - Technik wie in V0: Mulde, 2 Reibscharniere, offen 90°.
- **Elektronik:**
  - Pi steht rechts, Pico links, je auf 5er Bolzen an der Seitenwand (Mitte Y −1, davor 2 Wandrippen).
  - Step-down steht vorn rechts (USB oben) zwischen zwei Leisten.
  - 2 WAGO liegen vorn in flachen Rahmen.
- **Druck auf dem P1S (Bett 256):**
  - Die Wanne ist an X 0 geteilt. Die linke Hälfte hat eine Lasche, die 9 über die Naht greift (Boden, Front, Rückwand). Wände: M3 von außen in Einschmelzmuttern der Naht-Rippen. Boden: M3 von oben in Einschmelzmuttern. Druckmaße: links 160,6 × 213,2, rechts 151,6 × 213,2.
- **Naht-Rippen (Versuch, Schalter `NAHT_RIPPEN`, Rücksprung: Tag `pk-v2-vor-nahtrippen`):** An Front- und Rückwand sitzt über der Naht ein Rippenpaar, 8 tief.
  - Links liegt die Rippe auf der Lasche (X 0..9), rechts direkt daneben eine 4 dicke Rippe an der Wand (X 9..13). Vorn reichen sie bis Z 100, hinten bis Z 52 (darüber die Ablass-Blende).
  - Quer verschraubt: M3 von rechts in Einschmelzmuttern der linken Rippe, vorn auf Z 40 und 78, hinten auf Z 33.
  - Die Wandschrauben der Naht greifen von außen in Einschmelzmuttern der linken Rippe statt in Muttern.
  - Die vorderste Bodenschraube der Naht rückt von Y −140 auf −128 (unter der Rippe ist kein Platz für den Schraubenkopf).
  - Oben überbrückt der linke Deckel-Rahmen die Naht ohnehin (Rahmennaht bei X 60).
- **Boden geschlossen:** kein Lochraster mehr (spart Druckzeit, steifer).
  - Riegel unten (8 je QV), OCS-Träger (4) und Bodennaht (5) sitzen auf Domen Ø 8,6 × 3 mit Einschmelzmutter M3 × 4. Sackloch, unten bleiben 1,4 Boden.
  - Die Füße haben Taschen über den Domen (richten die Teile aus) und werden von oben verschraubt. Riegelfuß 6 statt 5, Trägerfuß 6 statt 4.
  - Montage: Riegel unten zuerst auf den Boden schrauben, dann die QVs an die Riegel.
  - Der Rahmen ist an X 60 geteilt. Der linke Teil hat eine Lasche unter dem rechten Teil (3 × M3 selbstschneidend). Druckmaße: 223,6 und 91,6.
  - Die Display-Mulde ist seit 01.12. ein eigenes Teil (`p2Mulde`, Boden aufs Bett, ohne Stützen). Sie hängt mit 6 Ohren (45° darunter) an 6 Domen unter der Rahmenplatte: M3 × 8 von unten in Einschmelzmuttern M3 × 4. Das Klötzchen der vorderen Mittelschraube (`p2MuldeKlotz`) sitzt unter dem Mulden-Boden: 2 × M3 × 10 selbstschneidend von oben durch den Boden.

## Prüfung

`produktkasten_v2_schlauch.py` prüft beide Schlauchvarianten:

- Bögen mit R = 2 × Außen-Ø
- Kollisionen zwischen Baugruppen, mit Klappe zu und offen
- Netze dicht

Stand 02.12.: beide Varianten ohne Fehler. Bei 8/14 kommen dieselben Hinweise „Tülle im Amboss-Einlauf“ wie in V0.

## Offen

- Die Naht der Wanne trägt nur über Laschen und Schrauben. Wie steif sie gedruckt ist, ist noch nicht bekannt. Zur Not kommt eine zweite Lasche oben an der Frontwand dazu.
- Die Formstücke haben seit 01.12. Kanäle (Platte `anschluesse`). Ob sie dicht drucken und die Schläuche halten, zeigt erst der Druck.
- Die Step-down-Halterung (Leisten) und die WAGO-Rahmen sind Konzept, Maße mit den echten Teilen prüfen.
- Kabelwege für das Display (HDMI/USB zum Pi rechts) sind nicht modelliert.

## Versuchs-Historie

| Datum | Aufbau | Beobachtung |
|---|---|---|
| 01.12.2026 | V2 als eigenes Modell aus der Layout-Studie, mit Schläuchen. Anschlüsse hinten zuerst wie V0 (Querleitungen hinter den QVs). | Vorn blieben nur 55 mm. Drei OCS mit Bögen R 24 passen dort nicht. |
| 01.12.2026 | Eingänge durch die Außengassen, Ablässe durch den Mittelkanal, QVs an die Rückwand. | Vorn 78 mm. OCS hochkant (Tüllen oben), Sammler statt T-Stück, Zufuhr-Winkel mit Reduzierung. Prüfung beider Varianten ohne Fehler. |
| 01.12.2026 | Erste Fassung: Sammler auf Z 52, DC-Buchse X 134. | Schläuche zum Sammler zu kurz (unter 20), DC-Freiraum in der Ecksäule. Sammler auf Z 56, Buchse auf X 120. Danach fehlerfrei. |
| 01.12.2026 | In Onshape angelegt. | Wannen- und Rahmen-Lasche berührten ihr Teil nur flächig und wurden eigene Körper (Warnung). Laschen 3 mm ins Teil eingebunden, die Front-Lasche hängt über die Bodenlasche (sonst Kollision mit dem Mix-Halter). Prüfung fehlerfrei. |
| 02.12.2026 | Alex' Wunsch: Eingänge hi + lo dicht beieinander links unten, Strom ganz links unten darunter, Ablass bleibt in der Mitte. Doppelblende Eingang (X −101,5, Z 48), DC darunter, lo als Querleitung über den Motoren (Y 26, Z 100). | Zuerst stand die hi-Tüllenwurzel neben dem Wandfenster, und der lo-Winkelblock ragte in die Wand. hi sitzt jetzt 7,5 links der Blendenmitte, der Steg zur Blende liegt nur im Fenster. Danach beide Varianten fehlerfrei. lo-Leitung 304 mm (8/14). |
| 02.12.2026 | Sync nach Onshape. | Die lo-Querleitung kam als 49 Einzelstücke an (BOOLEAN_INVALID beim Vereinigen aller Zylinder auf einmal). Schrittweise vereinigt klappt es, daher bekommt jeder Schlauchzylinder in V2 eine eigene Stufe. |
| 02.12.2026 | Schrittweise Vereinigung reichte nicht (Abbruch jetzt bei Stufe 13). | Die schrägen 3D-Bögen der lo-Leitung sind das Problem. Neu: steigt bei Y 44 auf Z 117, quer über die Ablass-Blende, rechts senkrecht runter. Nur Bögen in Achsebenen wie bei den anderen Schläuchen, Länge 362 mm (8/14). Prüfung fehlerfrei. |
| 02.12.2026 | Alex: Boden ohne Löcher. Lochraster raus, Dome mit Einschmelzmuttern für Riegel unten, Träger und Bodennaht, Füße mit Taschen, Schrauben von oben. | Prüfung beider Varianten fehlerfrei. Ansicht 3,3 statt 5,8 MB (das Raster waren rund 400 Löcher). |
| 02.12.2026 | Naht-Rippen als Versuch (Stand davor: Tag `pk-v2-vor-nahtrippen`, Commit 71900d5). Rippenpaar vorn bis Z 100 und hinten bis Z 52, quer M3 in Einschmelzmuttern. | Prüfung beider Varianten fehlerfrei. Ob die Naht damit steif genug ist, zeigt erst der Druck. |
| 02.12.2026 | Alex: 2,4 zu weich. Wand 3,0 nach außen, Innensaum am Rahmen 8 tief mit 0,2 Luft, 6 Schrauben (4 Ecken, 2 Mitte lange Seiten bei X −30, waagerecht in Rahmenklötze). lo-Querleitung von Y 44 auf Y 40 für den hinteren Klotz. | Prüfung beider Varianten fehlerfrei. lo 358 mm (8/14). |
| 02.12.2026 | Alex: Rippen regelmäßig, mittig in den freien Wandfeldern. 14 Wandrippen 3 × 8 (Lage aus Kollisionssuche), Pi/Pico auf Y −1. Steckgriff-Kragen am Hohlrad entfernt (nur Development, nur in V2 gefiltert, Generator unverändert). | Prüfung beider Varianten fehlerfrei. Wannenhälften je etwa 323 cm³. |
| 01.12.2026 | Wanne links gedruckt (weiß). Die Laschen links lagen 0,5 in der rechten Hälfte: Bodenlasche ab Z 1,9 statt 2,4, Wandlaschen 0,5 in Front- und Rückwand. Rechts darum Aussparungen mit `NAHT_LUFT` 0,3 (Boden X 0..9,3 auf Z 1,6, Wände 0,8 tief), Bodendome bleiben stehen. | Überlappung links/rechts 0 mm³. Rechte 3MF ohne Support 6 h 54, 401 g. |
| 01.12.2026 | Alex: keine Motor-Distanzplatten mehr. Getriebeplatte hinten 2 dicker (`MOTOR_DIST` 2,0, Motorflansch Z −36 statt −34), Motor-Dummy mit verschoben; Ritzel, Hohlrad, Welle und Pfosten unverändert. Schaftspitze (24 ab Flansch) bei Z −12, 2,4 vor der Hohlrad-Scheibe, 17,5 im Ritzel, Madenschraube bei −20. Motorschrauben 2 länger. | Prüfung beider Varianten fehlerfrei (nur die bekannten Amboss-Hinweise), Development-Wand ohne neue Überschneidung. 2 Getriebeplatten auf der Klappen-Platte. |
| 01.12.2026 | Alex: Schlauch innen **8/14** festgelegt. | `SCHLAUCH` stand schon auf 8x14; 6/12 bleibt nur als Prüfvariante. Splitter, Ablass-/Zufuhr-Winkel, Winkeltüllen der Blenden Eingang lo und Patient sowie der Sammler sind noch volle Konzeptkörper → Kanäle als nächster Schritt. |
| 01.12.2026 | Kanäle in alle Formstücke (8/14): Splitter, Ablass- und Zufuhr-Winkel, Winkeltüllen der Blenden Eingang lo und Patient, Sammler. Jedes Teil hat eine feste Drucklage (`DRUCK_OBEN`). Kanäle, die beim Druck waagerecht liegen, haben ein 45°-Tropfendach nach oben; in den Tüllen bleibt die Bohrung rund. Eingang lo: Ø 7,5 passt nicht neben der hi-Bohrung durchs Wandfenster, darum ein Langloch 5 × 9,5 durch Zapfen und Steg; die hi-Stufe 7,5 → 5,2 ist ein 45°-Kegel. Sammler: Kanal auf Z 61,4 mit gekapptem Dach (Brücke 1,3). Er weicht den Träger-M3 nach vorn aus, dafür sitzen 2 Ausbuchtungen 28 × 5,2 vorn am Balken. Die Schraubenlage bleibt, weil der Träger schon gedruckt ist. | Prüfung beider Varianten fehlerfrei (nur die Amboss-Hinweise). Mit gedeckelten Tüllen ist jedes Kanalsystem ein eigener dichter Hohlraum (Eingang und Ablass je 2). Dünnste Wand im Körper 1,6. Platte `anschluesse`: 6 h 32, 182 g, Stützen nur vom Bett (Flansche der Blenden, Unterseiten liegender Tüllen). |
| 01.12.2026 | Alex: Rahmen links mit Mulde kopfüber druckt den Mulden-Boden (21 über dem Bett) auf einer riesigen Stützfläche, ~10 h. Neu zweiteilig: Rahmen links flach (Platte, Saum, Lasche, Klotz hinten, 6 Dome M3-Einschmelzmutter) + Mulde als eigene Wanne (Boden aufs Bett, Ohren mit 45°, Klappen-Auflagen mit 45°, Scharnier-Pads unten auf dem Boden statt 1,65 darunter) + Klötzchen Mittelschraube vorn. | Dabei gefunden: Der Saum-Schnitt (H − 9 … H) hatte die Mulden-Wände vom Rahmen getrennt, die Mulde hing nur an zwei 2-mm-Stegen vorn. Jetzt verschraubt. Saum vorn um die Wände breiter frei (0,3 Luft). Rahmen rechts unverändert (gleiches Volumen). Prüfung beider Varianten fehlerfrei, Teile untereinander ohne Überschneidung. Druck: Rahmen links 1 h 54 / 87 g (Stützen nur unter der Lasche, 2,4 hoch), Mulde + Klötzchen 1 h 51 / 100 g ohne Stützen. Statt 10 h jetzt 3 h 45. |
