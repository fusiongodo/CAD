# Aufbauanleitung IHHT-Gasmischer, Produktkasten V3 (Fassung „fable“)

Stand 03.12.2026, erster Run. Ausgearbeitet ist **Kapitel 1 (Quetschventil)**. Kapitel 2–9 sind nur Gerüst.

- Alle Werte stammen aus Code und Doku dieses Repos und aus ihht-pi. Die Quelle steht jeweils in Klammern.
- **„⚠ offen:“** heißt: nicht belegt oder nicht geprüft, nicht raten, am Teil klären.
- Richtungen im Kasten: Du stehst vor der langen Seite. −Y ist vorn, +X rechts, Z oben. QV hi sitzt links (X −60), QV lo rechts (X +60) (`produktkasten_v2.md`, `ihht/schlauch.py`).
- Ansicht des ganzen Kastens: `ansicht/produktkasten_v3_fable.html`.

## Gesamtreihenfolge

Gegenüber deinem Vorschlag ist eine Stelle umgestellt: Die Riegel unten und der Einbau der QVs sind ein eigenes Kapitel direkt nach den Blenden, und das QV wird dafür in zwei Baugruppen vormontiert (Fronthälfte, Getriebe-Einheit). Grund: Die Schrauben der Riegelfüße liegen unter dem QV, und die unteren QV-Schrauben liegen hinter der Getriebeplatte (siehe 1.7).

1. **Quetschventil vormontieren** (2 Stück, ausgearbeitet): je eine Fronthälfte und eine Getriebe-Einheit, auf dem Tisch testen.
2. **Wanne L + R zusammensetzen:** Einschmelzmuttern M3 × 4 setzen (Bodendome, Naht-Rippen), Lasche der linken Hälfte über die Naht, M3 an Boden, Wänden und quer durch die Naht-Rippen. Die 2 Naht-Bodenschrauben für den Bock unten noch weglassen (längere M3, Kapitel 6).
3. **Blenden außen** (Eingang hi/lo, Ablass, Patient): Eingang und Ablass von außen im V2-Lochbild (je 4 × M3), Patient von innen (2 × M3). Vor den QVs, weil die Rückwand danach hinter den Motoren liegt. ⚠ offen: Die Blenden sind noch nicht gedruckt (Platte am 02.12. abgebrochen).
4. **Riegel unten und Quetschventile einsetzen:** Riegel unten auf die 8 Bodendome, QV an die Riegel, Riegel oben. Ablauf und offene Punkte in 1.7.
5. **OCS-Träger, OCS, Halter:** Träger auf 4 Bodendome, OCS mix an die Frontwand, OCS hi/lo auf den Träger, Böcke und Klemmhalter für die Bürkle-Teile.
6. **Schläuche und Bürkle-Teile:** Y-Stücke, Winkel, T, Reduzierer und Schläuche nach Schlauchplan (6/12 851 mm, 8/14 773 mm), Engstellen aus `produktkasten_v3_fable.md` prüfen.
7. **Elektrik:** Pi-Träger über QV lo, Pico links, Step-down, WAGO, DC-Buchse, Motorkabel. Vor dem Deckel, solange man von oben überall hinkommt. **Schalter AUS, bevor das Motorkabel gesteckt oder gezogen wird.**
8. **Deckel-Rahmen, Mulde, Display, Klappe:** Rahmen links + rechts (3 × M3), Mulde mit 6 × M3 × 8 von unten, Klötzchen 2 × M3 × 10, Rahmen mit 6 Schrauben auf die Wanne.
9. **Erste Inbetriebnahme:** Dichtheit der QVs, Drehrichtung, Neutralstellung.

---

## 1. Quetschventil vormontieren

Gebaut wird der Stand „Rahmen v2 + Getriebe 5 : 1 + Gegenlager 6200 + Welle mit Zapfen und M8-Kern, e 3,5“ (`quelle/qv2/gen_*.py`, Stückliste `produkte/ihht-gasmischer.json`). `quetschventil_v3.fs` (608 + 6905) ist zurückgestellt und wird **nicht** gebaut.

![Explosion](ansicht/anleitung/qv_explosion.png)

Der Punkt am Ende jeder Hinweislinie liegt auf dem gemeinten Teil. Das Ritzel (11) ist im Bild fast ganz vom Hohlrad verdeckt.

Fertig von [vorn](ansicht/anleitung/qv_fertig_vorn.png) und von [hinten](ansicht/anleitung/qv_fertig_hinten.png). Im Bild fehlen die Schrauben (außer der M8) und die Schläuche. Die Hülse ist im Modell noch die alte mit Wand 2,5.

### 1.1 Druckteile

| Nr. im Bild | Teil | je QV | gesamt | Datei / Platte | Stand laut Drucklog |
|---|---|---|---|---|---|
| 9 | Bodenplatte (Rahmen v2) | 1 | 2 | `druck/qv_satz_bett_a.3mf` (QV hi), `druck/qv_satz_bett_b.3mf` (QV lo) | 03.12. in der Queue |
| 7 | Amboss (oben und unten gleich) | 2 | 4 | wie Bodenplatte | 03.12. in der Queue |
| 3 | Steg 6200 (7,2 dick, mit Nabe) | 1 | 2 | `qv_satz_bett_b.3mf` | 03.12. in der Queue |
| 8 | Welle mit Zapfen, M8-Kern, e 3,5 (keine Kennpunkte) | 1 | 2 | `qv_satz_bett_b.3mf` | 03.12. in der Queue |
| 4 | Distanzring e 3,5 | 1 | 2 | `qv_satz_bett_b.3mf` | 03.12. in der Queue |
| 5 | Lagerhülse **Wand 1,0** (außen 42,4, 3 Punkte) | 1 | 2 | `qv_satz_bett_a.3mf` | 03.12. in der Queue |
| 10 | Hohlrad mit Kragen v2 | 1 | 2 | `qv_satz_bett_a.3mf` | 03.12. in der Queue |
| 11 | Ritzel v2 (langer Schaft, 13 Zähne) | 1 | 2 | `qv_satz_bett_b.3mf` | 03.12. in der Queue |
| 12 | Getriebeplatte mit Motor-Distanz 2 | 1 | 2 | `druck/produktkasten_v2_klappe.3mf` | gedruckt 01.12. |
| – | Steckgriff v2 (Werkzeug, einer für beide) | – | 1 | `qv_satz_bett_a.3mf` | 03.12. in der Queue |

Einzelplatten derselben Teile liegen unter `produkte/dateien/ihht-gasmischer/qv_*.3mf`.

Widersprüche in den Quellen:

- **Hohlrad:** Gedruckt wird das Hohlrad mit Kragen (Bett A). Das V2-Modell des Kastens rechnet ohne Kragen (`_ohne_griff` in `teile/produktkasten_v2.py`, „Griff war nur fürs Development“). ⚠ offen: Der Kragen (Ø 75,2) ist im Kasten nicht auf Kollision geprüft.
- **Hülse:** Das Modell (`gen_gegenlager.huelse`) zeigt Wand 2,5. Gültig ist Wand 1,0 (Drucklog, Alex 03.12.).
- **Motor-Distanz:** Die losen Distanzplatten (`qv_motor_distanz.3mf`) entfallen, die 2 mm stecken in der Getriebeplatte (Drucklog 01.12.).
- **Schlauch:** `produktkasten_v2.md` legt innen 8/14 fest. V3 führt durch QV hi 6/12 und durch QV lo 8/14 (`schlauchplan_fable.py`). Es gilt V3.

### 1.2 Kaufteile

| Nr. im Bild | Teil | je QV | gesamt | Wo | Quelle |
|---|---|---|---|---|---|
| 13 | NEMA 17, 42 Ncm, D-Welle, Schaft bis 24 ab Flansch | 1 | 2 | Getriebeplatte | ihht-pi `Materialliste/README.md`, `gen_getriebe.py` (`SHAFT_LANG`) |
| 6 | Kugellager 6203-2RS (17 × 40 × 12) | 2 | 4 | Exzenterzapfen | ihht-pi `CAD/quetschventil/README.md` |
| 2 | Kugellager 6200 (10 × 30 × 9) | 1 | 2 | Steg | `gen_gegenlager.py` |
| 1 | M8 × 70 Sechskant DIN 933 | 1 | 2 | Stahlkern der Welle | `gen_getriebe.py` (`M8_*`) |
| – | Madenschraube M5 × 8, Innensechskant | 1 | 2 | Ritzel | ihht-pi README |
| – | M3 × 8 | 1 | 2 | Hohlrad-Hals radial | `gen_getriebe.py` |
| – | M3 × 12 | 10 | 20 | 2 × Platte → Amboss Mitte, 4 × Steg, 4 × Rahmen → Getriebepfosten | `gen_rahmen.py`, ihht-pi README |
| – | M3 × 20 | 4 | 8 | von hinten durch Riegel und Platte in die Amboss-Ecken (im Kasten) | `ihht/kasten.py` (`QV_SCHRAUBEN`, „gleiche M3 x 20“), `development_wand.md` |
| – | M3 × 20 DIN 933 Sechskant, SW 5,5 (nur für Probe A in 1.7, statt 2 der M3 × 20 oben) | 2 | 4 | untere Amboss-Ecken, von der Seite mit Maulschlüssel | nicht in der Doku, Vorschlag aus 1.7 |
| – | M3 × 10 | 4 | 8 | Motor an Getriebeplatte | abgeleitet: M3 × 8 (ihht-pi README) + „Motorschrauben 2 länger“ (Drucklog 01.12.) |
| – | M3 × 12 zusätzlich, nur für den Tischtest | 4 | 8 | Amboss-Ecken von hinten, solange kein Riegel dazwischen ist | ihht-pi README (6 × M3 × 12) |
| – | Silikonschlauch 6/12 (QV hi), 8/14 (QV lo) | 2 Stränge | 4 Stränge | Durchgang oben und unten | `schlauchplan_fable.py` |
| – | Kabelbinder bis 3,6 breit | bis 4 | bis 8 | Schlitze 4 × 1,8 in den Ambossen | ihht-pi README |
| – | Fett | – | – | Gleitstellen der Welle | ihht-pi README („ein Tropfen Fett hilft“) |

- Alle M3 schneiden ihr Gewinde selbst in Kernlöcher Ø 2,6. Kopfform: Zylinderkopf (Senkungen Ø 6,4 × 3,2 in der Bodenplatte).
- ⚠ offen: Der Steg 6200 ist 7,2 dick, eine M3 × 12 greift nur 4,8 in den Amboss. Die Amboss-Eckbohrungen gehen durch (34 lang), M3 × 16 hätte Platz. Belegt ist nur M3 × 12. Die Steg-Schrauben sitzen in derselben durchgehenden Eckbohrung wie die M3 × 20 von hinten, von beiden Seiten: hinten 8 tief, vorn 4,8 tief, dazwischen bleiben rund 21 frei, keine Kollision (`gen_rahmen.py`).
- ⚠ offen: Länge der Schlauchstücke je QV. Belegt ist nur: 55 freier Schlauch im QV, Gesamtlängen siehe Kapitel 6.
- ⚠ offen: Motortyp und Kabel/Stecker am Motor (in der Materialliste nur „42 Ncm, wie Gerät 1“).

### 1.3 Werkzeug

- Maulschlüssel SW 5,5 (nur für Probe A in 1.7).
- Innensechskant 2,5 (M3 Zylinderkopf) und 2,5 für die Madenschraube M5, möglichst als kurzer Bit mit Ratsche.
- Schlüssel SW 13 für die M8, oder der gedruckte Akkuschrauber-Aufsatz (`druck/m8_akkuschrauber_aufsatz.3mf`, gedruckt 26.11.).
- Steckgriff v2, um das Hohlrad von Hand zu drehen.
- Messschieber, Seitenschneider für Kabelbinder.

### 1.4 Fronthälfte montieren (je QV)

Koordinaten des Ventils: Hauptachse = Welle. „Vorn“ ist die Steg-Seite, „hinten“ die Motorseite. Der Motor sitzt später **unter** der Welle.

1. **Ambosse an die Bodenplatte.** Beide Ambosse mit den Führungsstegen nach innen zwischen die Anschlagleisten der Platte setzen (0,15 Luft). Von hinten je 1 × M3 × 12 in das **mittlere** Loch, Kopf versenkt. Für den Tischtest zusätzlich je 2 × M3 × 12 in die Ecklöcher.
   - Achten: Die Köpfe müssen ganz in der Senkung liegen, sonst streifen sie am Hohlrad.
   - Prüfen: Abstand der Ambossflächen 57,0 (Messschieber).
2. **Welle einstecken.** Welle von vorn durch die Pilotbohrung (Ø 22,4) der Platte schieben, Zapfen Ø 14 und Zweiflach schauen hinten heraus. Ein Tropfen Fett auf den Lagersitz Ø 21,8.
   - Prüfen: dreht von Hand frei, kein Klemmen.
3. **Hohlrad aufsetzen.** Hohlrad von hinten mit der Scheibe zur Platte auf den Zweiflach (SW 17) schieben. M3 × 8 radial in den Hals drehen, durch das Zugangsloch im Kragen. Sie trifft die Senkung der Welle und hält Hohlrad und Welle axial.
   - Achten: handfest, die Schraube schneidet in Kunststoff.
   - Prüfen: 0,6 Luft zwischen Hohlrad-Scheibe und Platte, dreht 360° frei, die 2 mittleren Schraubenköpfe streifen nicht.
4. **Lager 6203.** Beide 6203 nacheinander von vorn auf den Exzenterzapfen (Ø 16,9) schieben, bis an die Schulter.
   - Achten: gerade aufschieben, nur am Innenring drücken.
5. **Lagerhülse.** Hülse Wand 1,0 über beide 6203 schieben, der Bund (innen Ø 35) liegt vorn.
6. **Distanzring.** Ring auf den Lagerzapfen stecken: breite Seite zu den 6203, Bund nach vorn. Er bleibt lose.
7. **Schläuche einlegen** (siehe 1.6). Das geht nur jetzt bequem, solange der Steg fehlt.
8. **6200 in den Steg.** Das 6200 von **vorn** in die Nabe des Stegs drücken, bis es hinten am Rand anliegt. Es schließt vorn bündig ab.
   - Achten: nur am Außenring drücken. Der Sitz (Ø 30,3 mit 6 Quetschrippen) ist ein Schätzwert.
9. **Steg aufsetzen.** Steg mit den Anschlagleisten nach hinten über die Amboss-Stirnseiten setzen, der Zapfen der Welle fädelt in das 6200. 4 × M3 × 12 in die Ecken, über Kreuz handfest.
   - **Nie ohne Steg fahren**, auch nicht von Hand mit Kraft: Die Ambosse hängen sonst nur an der Platte (Rahmen v1 ist so gebrochen).
10. **M8 eindrehen.** M8 × 70 von vorn durch das 6200 in die Welle drehen. Die letzten 12 mm schneidet sie sich selbst (Kernloch 7,2), am besten mit dem Akkuschrauber-Aufsatz, langsam. Der Kopf legt sich auf den Innenring des 6200 und spannt 6200, Distanzring und beide 6203 gegen die Wellenschulter.
    - Achten: Anziehen, bis der Kopf anliegt und das Spiel weg ist, dann aufhören. ⚠ offen: kein Anzugsmoment belegt.
    - Prüfen: Welle dreht am Hohlrad 360° ohne Hakeln, die Lager laufen auf beiden Seiten gleich weit an den Amboss heran, nichts kippt.

### 1.5 Getriebe-Einheit montieren (je QV)

1. **Motor an die Getriebeplatte.** Motorflansch an die flache Rückseite der Platte (Bohrung Ø 22,4 für den Bund, Lochbild 31). 4 × M3 × 10 von vorn durch die Platte in den Motor, über Kreuz handfest. Der Stecker zeigt nach unten (weg von der Wellenbohrung).
   - Achten: Die Platte ist am Motor 6 dick. Schraube nicht länger als M3 × 10 nehmen. ⚠ offen: Gewindetiefe im Motor nicht belegt.
2. **Ritzel auf die Motorwelle.** Die Seite mit dem runden Einlauf (Ø 5,8, 7,5 tief) zeigt zum Motor. Ritzel aufschieben, bis es 0,5 vor der Platte steht, Kernloch der Madenschraube über der Abflachung. M5 × 8 einmal ein-, heraus- und wieder eindrehen (schneidet ihr Gewinde selbst), dann auf der Abflachung handfest anziehen.
   - Achten: Die Passung ist locker (Ø 5,50 / 2,25) mit 2 dünnen Quetschstegen. Nicht aufpressen, nicht hebeln.
   - Prüfen: Ritzel wackelt nicht, Zähne reichen bis etwa 20 vor die Platte.
3. **Probe-Zusammenbau auf dem Tisch.** Getriebe-Einheit von hinten ansetzen: Die 4 Pfosten zeigen zur Bodenplatte, der Zapfen Ø 14 der Welle geht in die Bohrung der Getriebeplatte, das Ritzel fädelt axial ins Hohlrad (Hohlrad dabei leicht drehen). 4 × M3 × 12 von **vorn** durch die Löcher der Bodenplatte (außen neben den Ambossen, x ±40 / y ±15) in die Pfosten.
   - Prüfen: Von Hand am Hohlrad (Steckgriff) 360° drehen: kein Hakeln, Verdrehspiel am Ritzel etwa 0,3.
   - Prüfen: Spalt **Hülse**–Amboss in den Endlagen, von der Hülse aus gemessen: zu ≈ 4,0, offen ≈ 11,0, Neutralstellung beide ≈ 7,5. Rechnung: Spalt = 8,5 ∓ e − Wand, mit e 3,5 und Hülse Wand 1,0 (außen 42,4, `qv_huelsen_3mf.py`). Die Werte 5,0 / 12,0 / 8,5 aus `gen_rahmen.py` gelten für das blanke 6203 ohne Hülse.
   - Prüfen mit Schlauch: In der Zu-Stellung ist der Schlauch dicht (durchblasen). Frühere Ventile ohne Zapfen-Welle dichteten nicht ganz (VERSUCHE V8), das ist der wichtigste Test.
4. Motorkabel erst im Kasten anschließen. **Schalter AUS, bevor das Motorkabel gesteckt oder gezogen wird.**

### 1.6 Schlauch einlegen

- Zwei Stränge je QV, beide quer zur Welle (im Kasten in X-Richtung): einer zwischen Lager und oberem Amboss, einer zwischen Lager und unterem Amboss. Im Kasten liegt oben die Zufuhr (Z 86,5) und unten der Ablass (Z 37,5) (`ihht/schlauch.py`, `schlauchplan_fable.py`).
- QV hi: 6/12. QV lo: 8/14.
- Einlegen von vorn, vor dem Steg (1.4 Schritt 7): Schlauch an beiden Amboss-Enden zwischen die Führungsstege drücken (Innenabstand 15,6). Welle dabei in Neutralstellung (beide Spalte gleich).
- Optional je Amboss-Ende ein Kabelbinder durch das Schlitzpaar.
- Prüfen: Schlauch sitzt mittig unter der Lagerbahn (15 vor der Bodenplatte), ist nicht verdreht und steht an beiden Seiten über. Im Kasten liegen die Schlauchenden bei X ±21,5 (innen) und ±98,5 (außen), also je 3 über das Amboss-Ende hinaus.
- Spalte mit Hülse Wand 1,0: zu ≈ 4,0, offen ≈ 11,0, neutral ≈ 7,5 (siehe 1.5). Beide Schläuche haben 3 Wand, zu werden sie also um 2,0 überpresst (ohne Hülse wären es 1,0).
- ⚠ offen: Auch 6/12 öffnet nicht ganz (Außen-Ø 12 > Spalt 11), der offene Schlauch bleibt 1 gedrückt. 8/14 bleibt offen 3 gedrückt (14 > 11) und liegt flach 17,3 breit, breiter als die Führungsstege (15,6). Der Rahmen ist für 6/12 ohne Hülse ausgelegt. Ob der Durchfluss offen reicht und der Schlauch in den Führungsstegen sitzt, zeigt erst der Tischtest.
- ⚠ offen: In Neutralstellung (7,5) sind beide Stränge schon gedrückt, 6/12 um 4,5 und 8/14 um 6,5.
- ⚠ offen: Schlauch nachträglich wechseln geht nur mit abgenommenem Steg (M8 heraus, 4 × M3 lösen).

### 1.7 Einsetzen in den Kasten

Lage (aus `produktkasten_v2.md`, `ihht/kasten.py`, `teile/produktkasten_v2.py`):

- Wellenachsen bei X −60 (hi) und X +60 (lo), Z 62. Steg nach vorn, Motor nach hinten und unten. Rückseite der Bodenplatte bei Y −20 = Vorderseite der Riegel.
- Der Riegel (6 dick) sitzt **zwischen** Bodenplatte und Getriebeplatte. Hohlrad und Pfosten gehen durch seinen Ausschnitt (R 37,5, Pfostenfeld).
- Riegel unten: Fuß auf 8 Bodendomen, 8 × M3 von oben in Einschmelzmuttern M3 × 4. Riegel oben: hält nur an den 2 oberen Amboss-Schrauben des QV.
- QV an den Riegeln: 4 × M3 × 20 von hinten durch Riegel und Bodenplatte in die Amboss-Ecken (x ±26, 33,5 über und unter der Achse, also Z 95,5 und Z 28,5).
- Hinter dem Motor bleiben etwa 6–8 bis zur Rückwand (innen Y 56).

Ablauf nach Doku („Riegel unten zuerst auf den Boden schrauben, dann die QVs an die Riegel“, sinngemäß wie Schritt 5 der Development-Wand):

1. Am vormontierten QV die Getriebe-Einheit wieder abnehmen (4 × M3 × 12 vorn) und die 4 Eck-Schrauben M3 × 12 hinten herausdrehen. Die 2 mittleren bleiben.
2. Riegel unten L und R mit den Taschen auf die Bodendome setzen, je 8 × M3 von oben handfest. ⚠ offen: Länge nicht belegt. Rechnerisch M3 × 6 (2,8 Fuß über der Tasche + 4 Mutter, Sackloch).
3. Fronthälfte von vorn an den Riegel legen, Hohlrad in den Ausschnitt. 2 × M3 × 20 von hinten in die **unteren** Amboss-Ecken (Z 28,5).
4. Getriebe-Einheit von hinten ansetzen, 4 × M3 × 12 von vorn in die Pfosten.
5. Riegel oben von oben aufstecken, 2 × M3 × 20 von hinten in die **oberen** Amboss-Ecken (Z 95,5, über der Getriebeplatte erreichbar).
6. Schläuche anschließen (Kapitel 6), Motorkabel in Kapitel 7. **Schalter AUS, bevor das Motorkabel gesteckt oder gezogen wird.**

**⚠ offen: Schritt 4 geht so im Kasten rechnerisch nicht.** Die Getriebe-Einheit ist mit Pfosten und Motor etwa 70 lang und muss zum Einfädeln des Ritzels rund 20 weiter hinten starten. Zwischen Riegel und Rückwand sind aber nur etwa 76. Umgekehrt (QV komplett, von oben in den Riegel-Ausschnitt abgesenkt, das passt) verdeckt die Getriebeplatte die 2 unteren M3 × 20. Und Riegel + QV zusammen einsetzen geht nicht, weil die 8 Fußschrauben dann unter dem QV liegen (12 Luft). An der Development-Wand gab es das Problem nicht (hinten frei).

Vorschlag, vor dem endgültigen Einbau einmal trocken zu proben (ohne Schläuche, in der rechten Wannenhälfte):

- **Probe A:** Getriebe-Einheit zuerst lose hinter den Riegel stellen (bis an die Rückwand), dann die Fronthälfte von vorn aufschieben und das Ritzel dabei ins Hohlrad fädeln. Die 2 unteren M3 × 20 vorher von hinten in die Riegel-Löcher stecken (sie stehen 17 nach hinten, die Lücke bis zur Getriebeplatte ist 18) und mit einem Maulschlüssel SW 5,5 von der Seite anziehen. Ein Inbus passt axial nicht in die 18 Lücke, darum hier **M3 × 20 DIN 933 Sechskant** (Kaufteile 1.2) statt Zylinderkopf.
- **Probe B:** QV komplett von oben absenken und nur oben verschrauben. Dann hängt es nur am losen Riegel oben und ist unten nicht gehalten. Reicht vermutlich nicht.
- Geht beides nicht, ist das ein Konstruktionspunkt (z. B. Schraube von vorn durch Steg und Amboss, oder Zugangslöcher in der Getriebeplatte). Nichts davon ist konstruiert.

Weitere offene Punkte zum Einbau:

- ⚠ offen: In V3 sind die Riegel oben L/R und unten L geändert (Vorbohrungen Ø 2,6, links ausgeklinkt). Die V3-Riegel sind noch nicht gedruckt (Platte `riegel` in der Queue). Alternative laut Doku: die gedruckten V2-Riegel von Hand ausklinken und vorbohren. Riegel unten R bleibt V2.
- ⚠ offen: Engstellen am QV hi laut `produktkasten_v3_fable.md`: hi-Schläuche 1,0 neben der Getriebeplatte links (X −105), Winkelschenkel ragt 8 in den Amboss-Einlauf.
- ⚠ offen: Der Bock oben (2 × M3 in die Riegel oben) und der Pi-Träger (2 × M3 in Riegel oben R) hängen an Riegeln, die selbst nur am QV hängen.

---

## 2. Wanne L + R zusammensetzen

Gerüst, siehe Gesamtreihenfolge. Quelle: `produktkasten_v2.md` (Naht, Naht-Rippen, Bodendome).

## 3. Blenden außen

Gerüst. Quelle: `produktkasten_v3_fable.md` (Tabelle „Neue und geänderte Druckteile“).

## 4. Riegel unten und Quetschventile einsetzen

Gerüst. Der QV-Teil steht schon in 1.7.

## 5. OCS-Träger, OCS, Halter

Gerüst. Quelle: `produktkasten_v3_fable.md`, `development_wand.md` (Steckhalter).

## 6. Schläuche und Bürkle-Teile

Gerüst. Quelle: `quelle/schlauchplan_fable.py`, `ansicht/schlauchplan.svg`.

## 7. Elektrik

Gerüst. Bei jedem Schritt mit Motorkabel gilt: **Schalter AUS, bevor das Motorkabel gesteckt oder gezogen wird.**

## 8. Deckel-Rahmen, Mulde, Display, Klappe

Gerüst. Quelle: `produktkasten_v2.md` (Deckel-Rahmen, Mulde, Klappe).

## 9. Erste Inbetriebnahme

Gerüst.
