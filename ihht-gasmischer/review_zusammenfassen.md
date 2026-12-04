# Review: Teile zusammenfassen, Riegel, Hohlrad-Lagerung

Stand 04.12.2026. Nur Analyse, keine CAD-Änderung. Belege als Datei:Zeile (Pfade ab `ihht-gasmischer/`, `quelle/` = `quelle/`).
**„⚠ offen“** = nicht belegt, nicht konstruiert oder nicht geslict. Druckzeiten und Gewichte sind Schätzungen aus dem Volumen, nicht geslict.

## Kurzfassung

| Frage | Antwort |
|---|---|
| Bodenplatte + 2 Ambosse als 1 Teil | **Ja, aber erst nach dem Tischtest.** Spart 6 Schrauben je QV und macht den Ambossabstand 57 genauer. Auf der Seite liegend drucken (Schichten in Kraftrichtung). |
| + Riegel unten dazu (4 → 1) | **Nein mit der gedruckten Wanne.** Alle 8 Fußschrauben liegen dann unter dem unteren Amboss bzw. unter der Platte und sind von oben nicht erreichbar. Geht nur mit geändertem Fuß (2 Kerben, siehe 2.2) oder neuer Dom-Lage. |
| Riegel oben | Trägt nichts vom Ventil. Er ist nur noch Anschraubleiste für Bock oben, Bock außen oben und Pi-Träger. Kann entfallen, sobald diese 3 Halter direkt an die QV-Platte gehen. **Später** (V4). |
| Hohlrad-Lager | **Nein.** Das Hohlrad sitzt fest auf der Welle und dreht nicht auf ihr. Die Welle läuft hinten in 2 gedruckten Gleitstellen, vorn im 6200. Fetten: ja, Silikon- oder PTFE-Fett, kein Öl. |

---

## 1. Quetschventil: Bodenplatte + Ambosse (3 → 1)

### Ist-Stand

- 4 Einzelteile mit Absicht: Rahmen v1 war ein Teil und ist **ohne Steg** an der Amboss-Wurzel gebrochen (`quelle/qv2/gen_rahmen.py:3-4`). v2 druckt die Ambosse liegend, „Schichten längs“ (`gen_rahmen.py:9`).
- Die Quetschkraft geht heute über Anschlagleisten, die Schrauben halten nur zusammen (`gen_rahmen.py:86`). Luft Amboss/Leiste 0,15 (`gen_rahmen.py:27`).
- Funktionsmaße: Ambossfläche ±28,5 → Abstand 57,0 (`gen_rahmen.py:23-24`), Amboss 10 dick, 71 lang, 34 tief (`gen_rahmen.py:25,30,31`), Platte 89 × 83,3 × 6 (`gen_rahmen.py:29-30`).

### Druckbarkeit

| Lage | Überhänge | Festigkeit | Urteil |
|---|---|---|---|
| **A: Platte flach aufs Bett, Ambosse stehen** | Nur die 8 Führungsstege (je 4 × 10 Fläche, 4 frei auskragend, `gen_rahmen.py:57`). Als freies Ende sind das keine Brücken, also kleine Stützen oder Stege umgestalten. Pilot Ø 22,4 steht senkrecht, bleibt rund. | Schichten liegen quer zur Amboss-Wurzel. Das ist die Lage, in der v1 gebrochen ist (damals ohne Steg). | geht, schwächste Wurzel |
| **B: stehend wie im Kasten** | Beide Ambosse kragen 34 waagerecht aus (2 × 71 × 34). Stützen nötig. | Kraft drückt die Schichten auseinander. | nein |
| **C: auf der Seite, X senkrecht** | Platte und Ambosse sind in X fast ein Profil (E-Form). Ambosse beginnen 9 über dem Bett (Platte ±44,5, Amboss ±35,5, `gen_rahmen.py:30`): 2 × 34 × 10 Überhang. Entweder Ambosse auf Plattenbreite verlängern (⚠ offen: Kollision mit Schlauchenden X ±98,5 und Böcken außen prüfen) oder parallele Linien vom Bett aus stützen. Pilot Ø 22,4 liegt waagerecht: oben hängt die Bohrung durch, sie ist aber Gleitsitz der Welle. | Schichten liegen in der Kraftebene, Wurzel am stärksten. | **beste Festigkeit**, Pilot nacharbeiten (aufreiben) oder als Tropfenform (⚠ offen) |

- Regel aus `../bambu/README.md:29-35` (Überhänge als parallele Linien, nie anschrägen) ist in A und C einhaltbar, in B nicht sinnvoll.
- Druckzeit grob: Vollvolumen Platte 44 cm³ + 2 × 24 cm³ Amboss ≈ 92 cm³, also etwa 60–70 g und rund 2 h. Zum Vergleich: Bett A mit Rahmen, 2 Hohlrädern, Griff, 2 Hülsen = 4 h 57 / 194 g (`drucklog.md:68`). ⚠ offen: nicht geslict.

### Passungen

- **Abstand 57:** wird besser. Heute addieren sich 2 × 0,15 Luft an den Leisten, der Abstand kann bis 0,3 streuen. In einem Teil bleibt nur die Maßhaltigkeit des Drucks.
- **Spalt zu/offen** hängt nicht am Amboss, sondern an e und Hülsenwand: Spalt = 8,5 ∓ e − Wand (`aufbauanleitung.md:142`). Mit e 3,5 und Wand 1,0: zu ≈ 4,0, offen ≈ 11,0. Die Stellschrauben bleiben also erhalten (Hülsen 1,0 / 1,5 / 2,5, `quelle/qv_huelsen_3mf.py:1-5`).
- Die 6 Schrauben Platte → Amboss entfallen je QV (`gen_rahmen.py:46-48`), damit auch die Köpfe, die am Hohlrad streifen können (`gen_rahmen.py:7-8`).

### Justierbar oder austauschbar?

- Justierbar müssen die Ambosse nicht sein, das macht die Hülse.
- **Austauschbar ist heute noch nützlich:** Der Rahmen ist für 6/12 ausgelegt, die Führungsstege haben 15,6 Innenabstand (`gen_rahmen.py:32`). 8/14 liegt flach 17,3 breit und ist im QV lo ungeprüft (`aufbauanleitung.md:153`). Wenn der Tischtest breitere Stege oder einen anderen Abstand verlangt, druckt man heute nur 2 Ambosse neu, nach der Zusammenfassung den ganzen Rahmen (rund 2 h statt rund 40 min, ⚠ geschätzt).
- Verloren geht außerdem: ein Amboss für hi und lo als gleiches Teil. Zusammengefasst braucht es eine hi- und eine lo-Variante des Rahmens (im Generator ein Parameter).

### Montage

- Welle von vorn durch den Pilot: unverändert, sie geht zwischen den Ambossen durch (`gen_getriebe.py:11-12`).
- Lager, Hülse, Ring, Schlauch von vorn vor dem Steg: unverändert (`aufbauanleitung.md:120-124`).
- Schritt „Ambosse an die Bodenplatte“ und die Prüfung 57,0 entfallen.
- **Nie ohne Steg fahren** gilt weiter und wird wichtiger, weil in Lage A die Wurzel wieder wie bei v1 belastet ist.

**Empfehlung: später.** Erst Tischtest mit 8/14 und Hülse 1,0. Stehen die Maße, als ein Teil drucken, Lage C, mit Rundung an der Amboss-Wurzel.

### Weitere Kandidaten im QV

| Kandidat | Nutzen | Risiko | Empfehlung |
|---|---|---|---|
| Hülse + Distanzring | 1 Teil weniger | Geht mechanisch nicht: Die Hülse sitzt auf den Außenringen der 6203 und steht still bzw. rollt am Schlauch, der Ring liegt an den Innenringen und dreht mit der Welle (`quelle/qv2/gen_gegenlager.py:123-135`). | **nein** |
| Distanzring an die Welle | 1 Teil weniger | Dann passen die 6203 nicht mehr von vorn über den Zapfen (Ring-Hülle größer als Bohrung 17, `gen_gegenlager.py:126`). | **nein** |
| Getriebeplatte + Motor-Distanz | – | Ist seit 01.12. schon ein Teil (`gen_getriebe.py:63`, `drucklog.md` 01.12.). | erledigt |
| Getriebeplatte + 4 Pfosten | – | Ist schon ein Teil (`gen_getriebe.py:366-369`). | erledigt |
| Steg + Ambosse (statt Platte + Ambosse) | Gleiche Ersparnis | Der Schlauch lässt sich dann nicht mehr von vorn einlegen, er müsste durchgefädelt werden. | **nein** |
| Hohlrad + Welle | Madenschraube M3 und Zweiflach entfallen | Die Welle muss von vorn durch den Pilot Ø 22,4, das Hohlrad (Ø 73) passt nicht durch (`gen_getriebe.py:10-13`). | **nein** |

---

## 2. Erweiterung: auch der Riegel unten in den Rahmen (4 → 1)

### 2.1 Was der Riegel unten heute ist

- Platte 100 breit, 6 dick, hinter der QV-Platte (Y −20 … −14), Z 2,4 … 40, mit Rundausschnitt R 37,5 für das Hohlrad (`quelle/ihht/kasten.py:52,57`, `quelle/teile/produktkasten.py:337-352`).
- Fuß 42 lang nach **vorn** (Y −62 … −20), 6 dick, mit 8 Taschen über den Bodendomen (`kasten.py:54`, `quelle/teile/produktkasten_v2.py:661-669`).
- Die 8 Dome liegen bei dx ±15 / ±35 von der QV-Achse und Y −25 / −45 (`produktkasten_v2.py:79`). Sie sind in der gedruckten Wanne fest.

### 2.2 Einbau in den Kasten: die 8 Fußschrauben

Das ist der Knackpunkt. Lage der Schrauben gegen das Ventil:

| Reihe | Lage | Was liegt darüber |
|---|---|---|
| hinten, Y −25 (4 Stück) | in der Dicke der QV-Platte (Y −26 … −20) | die Platte selbst, 83 hoch |
| vorn, Y −45 (4 Stück) | 19 vor der Platte, |dx| 15 und 35 | unterer Amboss (|dx| ≤ 35,5, Y −26 … −60), darüber Schlauch, Lager, oberer Amboss |

- Zwischen Fuß (Oberkante Z 8,4) und Unterkante der QV-Platte (Z 20,35) sind 12 frei (`aufbauanleitung.md:177`). Abzüglich Schraubenkopf bleiben rund 9: kein Inbus, kein Bit passt.
- **Ergebnis: Von oben ist keine der 8 Schrauben erreichbar.** Das gilt auch für den nackten Rahmen ohne Welle, weil die Ambosse Teil desselben Stücks sind.
- Der ⚠-Fund aus 1.7 wäre zwar gelöst (das komplette QV samt Getriebe lässt sich von oben absenken, die 4 × M3 × 20 entfallen, `aufbauanleitung.md:177`). Er wird aber gegen ein neues Problem getauscht: das Teil lässt sich am Boden nicht festschrauben.

Auswege, **nichts davon konstruiert (⚠ offen)**:

1. **2 Kerben in den Amboss-Enden.** Die 2 äußeren vorderen Dome (dx ±35, Y −45) liegen 0,5 innerhalb der Amboss-Kante, in Ventil-Koordinaten bei z 19. Dort ist die Schlauchrinne zwischen den Führungsstegen (z 7,2 … 22,8, `gen_rahmen.py:57`), außerhalb der Lagerbahn (|x| > 25,5). Eine senkrechte Kerbe Ø 6 durch beide Ambosse gibt den Weg für einen langen Inbus frei, solange noch kein Schlauch liegt. Dann halten 2 Schrauben und 8 Taschen. Die äußere Last ist klein (Quetschkraft und Motormoment schließen sich im Rahmen, außen bleiben Gewicht und Schlauchzug). Reihenfolge wäre: nackten Rahmen einschrauben, Ventil im Kasten von vorn aufbauen. Ob 2 Schrauben reichen: ⚠ offen.
2. **Löcher bei dx ±15** gingen durch die Pressfläche unter der Lagerbahn. Nein.
3. **Fuß seitlich oder nach vorn über das Ventil hinaus** mit neuen Domen: braucht neue Wannen. Nein, die Wannen sind gedruckt.
4. **Riegel unten bleibt eigenes Teil**, dafür 2 Zugangslöcher in der Getriebeplatte für die unteren M3 × 20 (steht schon als Idee in `aufbauanleitung.md:183`). Kleinster Eingriff, löst 1.7 ohne Zusammenfassung.

### 2.3 Druckbarkeit 4-in-1

- Lage A (Platte flach): Der Fuß steht als 42 hohe Wand, die Taschen werden runde Löcher in einer Wand, druckbar. Die 2 Rippen des Riegels zeigen nach hinten (`produktkasten.py:347-348`) und lägen unter dem Bett: Sie müssen entfallen oder nach vorn. Die Riegel-Platte hinter der QV-Platte verdoppelt nur die Dicke und kann entfallen, die QV-Platte wird stattdessen bis zum Boden verlängert.
- Lage C (auf der Seite): Fuß, Platte und Ambosse sind zusammen ein Profil, gleiche Punkte wie in Abschnitt 1. Bauhöhe 100.
- Grob 85–95 g, 2,5–3 h je Stück. ⚠ offen: nicht geslict.

### 2.4 Montage

- Schlauch, Welle, Lager, Steg, M8: alles von vorn, wie bisher. Im Kasten ist vorn frei, solange der OCS-Träger (Y −72) fehlt, er kommt erst in Kapitel 5.
- Der Tischtest des kompletten Ventils fände dann im Kasten statt oder das Ventil wird nach dem Test wieder zerlegt (bei Ausweg 1).

**Empfehlung: nein für diesen Kasten.** Für die Montage hilft Ausweg 4 schneller. Für einen V4 mit neuer Wanne: ja, dann Dome neben das Ventil legen.

---

## 3. Riegel oben L + R

**Erklärung für Alex:** Der Riegel oben ist ein Überbleibsel aus dem ersten Kasten. Dort trug er den Zwischenboden, den es seit V2 nicht mehr gibt. Heute ist er nur noch eine Leiste hinter der QV-Platte, an die drei Halter geschraubt werden. Der Rundausschnitt ist einfach die Aussparung, damit das Hohlrad dahinter frei dreht. Für das Ventil selbst tut er nichts.

Belege:

- V0: „trägt den Zwischenboden mit“, Flansch unter dem Boden (`quelle/teile/produktkasten.py:341,344`).
- V2: ohne Flansch, „hält über die zwei oberen Amboss-Schrauben am QV, weil es keinen Zwischenboden mehr gibt“ (`produktkasten_v2.md:31`, `quelle/teile/produktkasten_v2.py:672-682`).
- V3 hängt daran: Bock oben mit 2 × M3 (`produktkasten_v3_fable.md:34`), Bock außen oben am linken Ende (`produktkasten_v3_fable.md:35`), Pi-Träger mit 2 × M3 von oben in Riegel oben R (`produktkasten_v3_fable.md:39`). Bestätigt, auch als offener Punkt in `aufbauanleitung.md:189`.
- Maße: Z 84 … 106, 100 breit. Der Ausschnitt R 37,5 reicht bis Z 99,5, über dem Hohlrad bleibt nur ein Steg von 6,5.

Integrieren oder weglassen:

- **Ersatzlos weglassen geht heute nicht**, weil Bock oben, Bock außen oben und Pi-Träger sonst keinen Halt haben.
- **In den Rahmen integrieren** heißt: QV-Platte oben um 2,4 höher (103,65 → 106) und links/rechts je 5,5 breiter (44,5 → 50). Dabei schließt sich aber die Lücke zwischen den QV-Platten (X ±15,3), in der heute der Flansch von Bock oben sitzt (`quelle/teile/produktkasten_v3_fable.py:113-114`). Bock oben, Bock außen und die Bohrungen des Pi-Trägers müssten neu. ⚠ offen: nicht konstruiert.
- Einfacher: die 3 Halter direkt an die QV-Platte oder an die oberen Amboss-Ecken schrauben, dann entfallen beide Riegel oben und 4 × M3 × 20.

**Empfehlung: später.** Jetzt bauen wie gedruckt. Im nächsten Stand zusammen mit dem Rahmen ändern.

---

## 4. Ganzer Kasten: weitere Kandidaten

| # | Kandidat | Nutzen | Risiko | Empfehlung |
|---|---|---|---|---|
| 1 | Riegel oben L + R als ein Balken über beide QVs (inkl. Bock oben) | 3 Teile → 1, Bock oben sitzt fest statt an 2 losen Riegeln (`aufbauanleitung.md:189`) | Rund 220 lang, passt aufs Bett (256). Verbindet beide QVs, Abstand der Achsen muss stimmen. | **ja** (kleinste Änderung mit echtem Nutzen) |
| 2 | Bock außen oben + unten als ein Teil | 2 → 1, 1 Schraube weniger | Verbindet Riegel oben und unten L, überbrückt den Schlauchdurchgang. Lage der hi-Schläuche (1,0 Luft, `produktkasten_v3_fable.md:102`) prüfen. | später |
| 3 | Halter Winkel lo vorn + Halter Reduzierer an den OCS-Träger andrucken | 3 → 1, 2 Schrauben weniger (`produktkasten_v3_fable.md:38`) | Klemmen sind auf geschätzte Bürkle-Maße ausgelegt. Passt eine nicht, ist der ganze Träger neu zu drucken. | später, wenn die Klemmen am echten Teil sitzen |
| 4 | Steckhalter OCS hi + lo an den OCS-Träger | 3 → 1 | Druckrichtung: Rastwülste und Träger-Zungen wollen verschiedene Lagen. | **nein** |
| 5 | Bock unten + Riegel unten L oder R | 1 Teil weniger | Bock unten liegt auf beiden Riegelfüßen und über der Naht, er verbindet L und R. An einer Seite angedruckt verliert er das. | **nein** |
| 6 | Blende Eingang + Blende Ablass | 2 → 1 | Schon einzeln kaum druckbar: Tüllen auf beiden Seiten, in jeder Lage 1200–2600 mm² Überhang (`produktkasten_v3_fable.md:107`). | **nein** |
| 7 | Pi-Träger + 4 Pi-Hülsen | 5 → 1 | Keins, Hülsen als Dome auf der Platte, stützenfrei. | **ja** |
| 8 | Mulde + Mulden-Klotz | 2 → 1, 2 Schrauben weniger | Klotz wird von oben durch den Muldenboden geschraubt, vermutlich wegen Überhang getrennt. ⚠ offen: Grund nicht belegt. | später |

Schlecht zusammenzufassen sind allgemein: alles, was eine Wanne betrifft (Bettgröße, lange Druckzeit, ein Fehler kostet den ganzen Druck), und alle Klemmen auf geschätzte Kaufteil-Maße.

---

## 5. Hohlrad: Lager, Schmierung, Last

Allgemein beantwortet, ohne Versuchs-Historie.

### Was dreht worauf

- Das **Hohlrad dreht nicht auf der Welle**. Es sitzt formschlüssig auf dem Zweiflach SW 17 und wird mit einer radialen M3 × 8 gehalten (`gen_getriebe.py:10-13`, `300-306`). Hohlrad und Welle sind ein Rotor. Zur Platte hat es 0,6 Luft (`gen_getriebe.py:53,57`), es berührt nichts.
- Gelagert ist die **Welle**:
  - vorn: Kugellager 6200 im Steg, über die M8 verspannt (`gen_gegenlager.py:28`, `gen_getriebe.py:220-223`),
  - Mitte: Lagersitz Ø 21,8 in der Pilotbohrung Ø 22,4 der Platte, 6 breit, Kunststoff auf Kunststoff (`gen_getriebe.py:35,66`),
  - hinten: Zapfen Ø 14 in der Getriebeplatte Ø 14,5 (`gen_getriebe.py:68-69,368`).

### Last

| Größe | Wert | Herkunft |
|---|---|---|
| Quetschkraft | etwa 50–100 N | Richtwert, greift bei z 15 an (Mitte der 6203) |
| davon auf dem Pilot | etwa 55 %, also 30–55 N | Hebel: Pilot z −3, 6200 z 36,7 |
| Flächenpressung im Pilot | 0,2–0,4 N/mm² | 55 N / (21,8 × 6) |
| Zahnkraft | etwa 10 N im Betrieb, bis 65 N beim Blockieren | Moment / Teilkreisradius 32,5 (Modul 1, 65 Zähne, `gen_getriebe.py:43-45`), Motor 42 Ncm × 5 |
| Drehzahl | Stellantrieb, unter 1 Umdrehung je Stellvorgang | – |
| Gleitgeschwindigkeit | etwa 0,03 m/s bei 30 U/min | π × 21,8 mm × 0,5 /s |
| p · v | etwa 0,01 N/mm² · m/s | Richtwert für ungeschmierte Thermoplaste: 0,05–0,1 (⚠ Literatur-Richtwert, kein Messwert) |

Die Belastung ist für eine Kunststoff-Gleitpaarung also gering. Verschleiß ist nicht das Thema. Das Thema ist das Spiel (0,6 im Pilot, 0,5 am Zapfen), und das fängt seit dem Gegenlager das 6200 ab.

### Schmierung

- **Ja, wenig.** Silikonfett oder PTFE-Fett (kunststoffverträglich). Stellen: Lagersitz Ø 21,8, Zapfen Ø 14, ein Hauch auf die Zahnflanken.
- **Kein Öl, kein WD-40, kein Mineralöl-Fett.** Öl kriecht, läuft aus dem Spalt und kann Kunststoff verspröden. Gleiche Werkstoffe aufeinander (PLA auf PLA, PETG auf PETG) neigen trocken zum Quietschen und Fressen, Fett verhindert das.
- Fett nicht an die Schläuche und Tüllen bringen. Auf der O2-Seite gehört kein Fett in den Gasweg.

### Braucht es ein Kugellager?

**Nein, nicht jetzt.** Erst wenn sich am Pilot Spiel, Hakeln oder Abrieb zeigt.

Falls doch, Platz ist da (nur geprüft, nicht konstruiert):

- Dünnringlager **6704-2RS (20 × 27 × 4)** in der Platte (6 dick). Zwischen den Ambossen (57) und neben dem Motor-Lochbild (Lochrand bei r 20,2, `gen_rahmen.py:44`) passt Ø 27.
- Folge: Lagersitz der Welle Ø 21,8 → 20, und der Zweiflach SW 17 muss durch die Bohrung 20 passen (heute Ø 21,8 über Eck). Die Mitnahmeflächen werden dadurch schmaler. ⚠ offen.
- 6804 (20 × 32 × 7) ist breiter als die Platte und lässt nur 4 Wand zum Motor-Lochbild: nicht nehmen.
