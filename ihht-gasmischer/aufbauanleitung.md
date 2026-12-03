# Aufbauanleitung IHHT-Gasmischer, Produktkasten V3 (Fassung „fable“)

Stand 03.12.2026. Alle Kapitel 1–9 sind ausgearbeitet, am Ende stehen die Gesamt-Stückliste und der Druckstatus.

- Alle Werte stammen aus Code und Doku dieses Repos und aus ihht-pi. Die Quelle steht jeweils in Klammern.
- **„⚠ offen:“** heißt: nicht belegt oder nicht geprüft, nicht raten, am Teil klären.
- Richtungen im Kasten: Du stehst vor der langen Seite. −Y ist vorn, +X rechts, Z oben. QV hi sitzt links (X −60), QV lo rechts (X +60) (`produktkasten_v2.md`, `ihht/schlauch.py`).
- **Interaktive 3D-Anleitung:** `ansicht/aufbau.html` (Schritt für Schritt, erzeugt von `quelle/aufbau_ansicht.py`).
- Ansicht des ganzen Kastens: `ansicht/produktkasten_v3_fable.html`.

## Begriffe

| Begriff | Bedeutung |
|---|---|
| Amboss | Die 2 Balken oben und unten im Ventil. Das Lager drückt den Schlauch gegen ihre Innenfläche |
| Steg | Die vordere Platte des Ventils mit dem Lager 6200. Sie verbindet beide Ambosse |
| Hülse | Dünner Ring (Wand 1,0) über den beiden Lagern 6203. Sie berührt den Schlauch |
| Nehmer | Name im Schlauchplan für die Fronthälfte des Ventils (Ambosse + Steg), durch die der Schlauch läuft |
| Gasse | Freier Streifen zwischen einem Ventil und der Seitenwand: links bei X −112, rechts bei X 136,5 |
| Dom | Runder Sockel Ø 8,6 × 3 auf dem Wannenboden mit Einschmelzmutter M3 |
| Tasche | Vertiefung im Fuß eines Teils, die sich über einen Dom setzt und das Teil ausrichtet |
| Zunge | Die 2 hohen, schmalen Laschen des OCS-Trägers (bis Z 97), an denen 2 Halter sitzen |
| Riegel | Platte, an der ein Ventil hängt: unten mit Fuß am Boden, oben lose am Ventil |
| hi / lo | hi = Sauerstoff-Seite (links, Schlauch 6/12), lo = CPAP-Seite (rechts, Schlauch 8/14) |

## Gesamtreihenfolge

Gegenüber deinem Vorschlag ist eine Stelle umgestellt: Die Riegel unten und der Einbau der QVs sind ein eigenes Kapitel direkt nach den Blenden, und das QV wird dafür in zwei Baugruppen vormontiert (Fronthälfte, Getriebe-Einheit). Grund: Die Schrauben der Riegelfüße liegen unter dem QV, und die unteren QV-Schrauben liegen hinter der Getriebeplatte (siehe 1.7).

1. **Quetschventil vormontieren** (2 Stück, ausgearbeitet): je eine Fronthälfte und eine Getriebe-Einheit, auf dem Tisch testen.
2. **Wanne L + R zusammensetzen:** Einschmelzmuttern M3 × 4 setzen (Bodendome, Naht-Rippen), Lasche der linken Hälfte über die Naht, M3 an Boden, Wänden und quer durch die Naht-Rippen. Die 2 Naht-Bodenschrauben für den Bock unten noch weglassen (längere M3, Kapitel 5).
3. **Blenden außen** (Eingang hi/lo, Ablass, Patient): Eingang und Ablass von außen im V2-Lochbild (je 4 × M3), Patient von innen (2 × M3). Vor den QVs, weil die Rückwand danach hinter den Motoren liegt. DC-Buchse und Pico kommen gleich mit: Beide liegen später hinter bzw. neben QV hi und sind dann nicht mehr erreichbar. ⚠ offen: Druckstand der Blenden widersprüchlich (Kapitel 3).
4. **Riegel unten und Quetschventile einsetzen:** Riegel unten auf die 16 Bodendome (8 je Riegel), QV an die Riegel, Riegel oben. Ablauf und offene Punkte in 1.7.
5. **OCS-Träger, OCS, Halter** (deine „restlichen Wandteile“): Träger auf 4 Bodendome, OCS mix an die Frontwand, OCS hi/lo auf den Träger, Böcke und Klemmhalter für die Bürkle-Teile.
6. **Schläuche und Bürkle-Teile:** Y-Stücke, Winkel, T, Reduzierer und Schläuche nach Schlauchplan (6/12 849 mm, 8/14 773 mm), Engstellen aus `produktkasten_v3_fable.md` prüfen.
7. **Elektrik:** Pi-Träger über QV lo, Step-down, WAGO, Verdrahtung, Motorkabel (Pico und DC-Buchse sitzen schon seit Kapitel 3). Vor dem Deckel, solange man von oben überall hinkommt. **Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.**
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

Die Druckqueue führt beide QV-Sätze am 03.12. unter „druckt“. Einzelplatten derselben Teile liegen unter `produkte/dateien/ihht-gasmischer/qv_*.3mf`.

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
| – | Fett (Lagerfett, wenig) | – | – | Gleitstellen der Welle: Lagersitz Ø 21,8 und Zapfen Ø 14 | ihht-pi README („ein Tropfen Fett hilft“) |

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
4. Motorkabel erst im Kasten anschließen. **Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.**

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
6. Schläuche anschließen (Kapitel 6), Motorkabel in Kapitel 7. **Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.**

**⚠ offen: Schritt 4 geht so im Kasten rechnerisch nicht.** Die Getriebe-Einheit ist mit Pfosten und Motor etwa 70 lang und muss zum Einfädeln des Ritzels rund 20 weiter hinten starten. Zwischen Riegel und Rückwand sind aber nur etwa 76. Umgekehrt (QV komplett, von oben in den Riegel-Ausschnitt abgesenkt, das passt) verdeckt die Getriebeplatte die 2 unteren M3 × 20. Und Riegel + QV zusammen einsetzen geht nicht, weil die 8 Fußschrauben dann unter dem QV liegen (12 Luft). An der Development-Wand gab es das Problem nicht (hinten frei).

Vorschlag, vor dem endgültigen Einbau einmal trocken zu proben (ohne Schläuche, in der rechten Wannenhälfte):

- **Probe A:** Getriebe-Einheit zuerst lose hinter den Riegel stellen (bis an die Rückwand), dann die Fronthälfte von vorn aufschieben und das Ritzel dabei ins Hohlrad fädeln. Die 2 unteren M3 × 20 vorher von hinten in die Riegel-Löcher stecken (sie stehen 17 nach hinten, die Lücke bis zur Getriebeplatte ist 18) und mit einem Maulschlüssel SW 5,5 von der Seite anziehen. Ein Inbus passt axial nicht in die 18 Lücke, darum hier **M3 × 20 DIN 933 Sechskant** (Kaufteile 1.2) statt Zylinderkopf.
- **Probe B:** QV komplett von oben absenken und nur oben verschrauben. Dann hängt es nur am losen Riegel oben und ist unten nicht gehalten. Reicht vermutlich nicht.
- Geht beides nicht, ist das ein Konstruktionspunkt (z. B. Schraube von vorn durch Steg und Amboss, oder Zugangslöcher in der Getriebeplatte). Nichts davon ist konstruiert.

Weitere offene Punkte zum Einbau:

- In V3 sind die Riegel oben L/R und unten L geändert (Vorbohrungen Ø 2,6, links ausgeklinkt). Laut Druckqueue sind die V3-Riegel am 02.12. gedruckt, Drucklog und Stückliste sagen noch „fehlt“ (Kapitel 4). Riegel unten R bleibt V2.
- ⚠ offen: Engstellen am QV hi laut `produktkasten_v3_fable.md`: hi-Schläuche 1,0 neben der Getriebeplatte links (X −105), Winkelschenkel ragt 8 in den Amboss-Einlauf.
- ⚠ offen: Der Bock oben (2 × M3 in die Riegel oben) und der Pi-Träger (2 × M3 in Riegel oben R) hängen an Riegeln, die selbst nur am QV hängen.

---

## 2. Wanne L + R zusammensetzen

Quelle: `produktkasten_v2.md` (Naht, Naht-Rippen, Bodendome), `teile/produktkasten_v2.py` (`NAHT_SCHRAUBEN`, `RIPPE_BOLZEN`, `INS_*`, `DOM_*`).

**Druckteile**

| Teil | Stück | Datei | Stand |
|---|---|---|---|
| Wanne links (mit Lasche 9 über die Naht) | 1 | `druck/produktkasten_v2_wanne_links.3mf` | gedruckt 30.11./01.12. |
| Wanne rechts (mit Aussparungen für die Laschen) | 1 | `druck/produktkasten_v2_wanne_rechts.3mf` | gedruckt 01.12. |

**Kaufteile**

| Teil | Stück | Wo |
|---|---|---|
| Einschmelzmutter M3 × 4 (Bohrung Ø 4,0, 4 tief) | 25 | Bodendome: 16 Riegel, 4 OCS-Träger, 5 Bodennaht (rechte Hälfte) |
| Einschmelzmutter M3 × 4 | 8 | linke Naht-Rippe: 5 für die Wandschrauben (vorn Z 20 / 60 / 95, hinten Z 20 / 45), 3 für die Querschrauben (vorn Z 40 / 78, hinten Z 33) |
| M3, Bodennaht von oben | 5 | Y −128 / −100 / −60 / −20 / 20. Die 2 bei Y −60 und −20 erst in Kapitel 5 (Bock unten, längere Schraube) |
| M3, Wandnaht von außen | 5 | vorn 3, hinten 2 |
| M3, quer durch das Rippenpaar von rechts | 3 | vorn 2, hinten 1 |

- ⚠ offen: Alle Schraubenlängen der Naht sind nicht belegt. Rechnerisch: Boden M3 × 6 (2,8 Lasche über der Tasche + 4 Mutter, Sackloch, darunter nur 1,4 Boden), Wand M3 × 10 (Wand 2,2 + Luft 0,3 + Lasche 3,5 + Mutter 4 = 10; eine M3 × 8 griffe nur 2), quer M3 × 8 (Rippe rechts 4 + Mutter 4). Am Teil mit dem Messschieber prüfen, **nicht zu lang**, sonst drückt die Schraube durch den Boden.
- Widerspruch: Der Kommentar in `produktkasten_v2.py` (Zeile 402) nennt noch „M3 x 10 + Mutter“. Gültig ist der Stand mit Einschmelzmuttern (`produktkasten_v2.md`, 02.12.).

**Werkzeug:** Lötkolben mit Einschmelzspitze M3, Innensechskant 2,5, Messschieber, Cutter (Stützreste an der Lasche).

**Schritte**

1. **Lasche säubern.** An der linken Hälfte die Stützreste unter der Bodenlasche entfernen. Laut Drucklog saßen dort dichte Stützen, dabei ist ein Loch gerissen.
   - Prüfen: Lasche liegt plan, das Loch stört die Naht nicht. ⚠ offen: Lage des Lochs nicht notiert.
2. **Einschmelzmuttern setzen**, solange beide Hälften einzeln liegen: 25 in die Bodendome, 8 in die linke Naht-Rippe.
   - Achten: senkrecht und bündig einschmelzen, nicht tiefer als 4. Unter den Domen bleiben nur 1,4 Boden.
   - Prüfen: Jede Mutter mit einer M3 von Hand anprobieren.
3. **Hälften zusammenschieben.** Die Lasche der linken Hälfte greift in die Aussparungen der rechten (0,3 Luft), die Taschen der Lasche setzen sich auf die 5 Naht-Dome.
   - Prüfen: Naht außen bündig, kein Spalt an Front und Rückwand. Die linke Lasche lag im Druck 0,5 zu tief, die rechte Hälfte ist darauf angepasst.
4. **Verschrauben, erst alles lose:** 3 Bodenschrauben (Y −128, −100, 20), 5 Wandschrauben von außen, 3 Querschrauben von rechts durch die rechte Rippe in die linke. Dann handfest, Boden zuerst.
   - Prüfen: Wanne steht ohne Kippeln, Naht-Rippen liegen aneinander.
   - ⚠ offen: Steifigkeit der Naht ist laut Doku ein Versuch. Verwindet sich die Wanne, zuerst Kapitel 8 abwarten (der Rahmen überbrückt die Naht).

## 3. Blenden außen, DC-Buchse und Pico

Quelle: `produktkasten_v3_fable.md` (Tabelle der Druckteile), `teile/produktkasten_v3_fable.py` (`blenden`), `stromversorgung_masse.md`.

DC-Buchse und Pico sind hierher vorgezogen. Die Buchse sitzt direkt unter der Eingangsblende (X −101,5 / Z 14) und liegt später hinter dem Motor von QV hi. Die 4 Pico-Bolzen stehen an der linken Seitenwand (Stirnfläche X −143,6, Mitte Y −1 / Z 42). Ihre Schrauben gehen waagerecht von rechts hinein, und dieser Weg ist später durch QV hi (Getriebe, Motor) und die Stränge 1, 9 und 10 versperrt.

**Druckteile**

| Teil | Stück | Datei / Platte | Stand |
|---|---|---|---|
| Blende Eingang (`p3BlendeEingang`): O2 + CPAP 22 außen, 2 glatte Tüllen innen, Arm mit Klemme für das Y hi | 1 | `produkte/dateien/ihht-gasmischer/pk_v3_blenden.3mf` (nur die 3 Blenden, 230 min, 76 g) | laut Queue gedruckt 02.12., 2 Sätze |
| Blende Ablass (`p3BlendeAblass`): hi 6/12 bei X −7,5, lo 8/14 bei X 7,0 | 1 | wie oben | wie oben |
| Blende Patient (`p3BlendePatient`, Stand 03.12.): Winkeltülle, von innen | 1 | `druck/produktkasten_v3_fable_blende_patient.3mf` (1 h 30, 27 g) | ⚠ neu drucken: die Blende vom 02.12. passt nicht |

Zum Stand: Das „abgebrochen“ in `produktkasten_v3_fable.md` meint die alte Kombiplatte `druck/produktkasten_v3_fable_blenden.3mf` (Blenden + Riegel, 5 h 24). Danach lief die reine Blenden-Platte `pk_v3_blenden.3mf` zweimal durch (`druckqueue/erledigt/1-2026-12-02-blende-eingang-1746.md`: 21:53, automatisch abgeschoben; `…-1824.md`: 22:46, von Alex abgenommen; beide mit Baumstützen). Stückliste und Drucklog sind nicht nachgeführt und sagen noch „fehlt“. ⚠ offen: Ergebnis am Teil ist nirgends notiert. Vor dem Einbau prüfen, dass in den Kanälen keine Stützen sitzen (durchblasen).

**Kaufteile**

| Teil | Stück | Wo |
|---|---|---|
| M3 + Mutter M3 | 8 | Eingang 4, Ablass 4, im V2-Lochbild. Blende und Wand haben beide Durchgangslöcher Ø 3,4 |
| M3 selbstschneidend | 2 | Patient: von außen durch die 2 rechten Wandlöcher (X −98) in die Schraubdome der Blende (Kernloch 2,6, 7,5 tief) |
| DC-Einbaubuchse 5,5 × 2,5, goobay 11639, mit Mutter | 1 | Rückwand, Loch Ø 8,2 |
| BTT SKR Pico | 1 | linke Seitenwand, 4 Bolzen 5 hoch |
| M2,5 selbstschneidend (Bolzenbohrung Ø 2,2) | 4 | Pico auf die Bolzen |

- ⚠ offen: Längen nicht belegt. Rechnerisch Eingang/Ablass M3 × 12 (Blende 4 + Wand 3 + Mutter), Patient M3 × 10 (Wand 3 + bis 7,5 im Dom).
- ⚠ offen: Maße der DC-Buchse sind Schätzwerte, die Wand ist 3,0 (zulässig bis 4).

**Werkzeug:** Innensechskant 2,5, Schlüssel SW 5,5 für die Muttern, Lötkolben, Zange für die Buchsenmutter.

**Schritte**

1. **DC-Buchse vorbereiten und einsetzen.** 2 Adern anlöten (lang genug bis zu den WAGO vorn rechts, ⚠ offen: Länge und Querschnitt, Doku nennt 1,5 mm² starr), Buchse von außen stecken, Mutter innen anziehen.
   - Prüfen: Buchse dreht nicht mit, Hohlstecker passt.
2. **Blende Ablass** von außen in das Fenster hinten Mitte (X 0 / Z 75) stecken, Zapfen sitzt im Fenster. 4 × M3 von außen, Muttern innen.
   - Achten: hi-Tülle (6/12) links bei X −7,5, lo-Tülle (8/14) rechts bei X 7,0, von vorn gesehen.
3. **Blende Eingang** von außen in das Doppelfenster hinten links (X −101,5 / Z 48). Der Arm mit der Klemme geht mit durch das Fenster, die Klemme ist nach links offen. 4 × M3 von außen, Muttern innen.
   - Achten: innen sitzt hi (glatte Tülle Ø 8) links bei X −112, lo (glatte Tülle Ø 10) rechts bei X −92.
   - Prüfen: Arm steht frei, nichts verspannt.
4. **Blende Patient** (Stand 03.12., `druck/produktkasten_v3_fable_blende_patient.3mf`) von **innen** an die Frontwand links unten (Mitte X −118 / Z 30): Blende hinter das Fenster halten, CPAP-Stutzen voraus **gerade nach vorn** schieben, bis der Flansch anliegt. Sie geht mit 0,5 Luft an der Ecksäule vorbei, kein Drehen nötig. Braucht 20 mm Platz nach hinten, darum vor Träger und OCS. 2 × M3 von außen in die Dome. Die Blende vom 02.12. passt nicht (Zapfen zu eng, Flansch und Schlauch an der Ecksäule).
   - Prüfen: Blende wackelt nicht. Wenn doch: laut Doku 2 Löcher links neu bohren (einzige Nacharbeit an der Wanne).
5. Alle Blenden: handfest, die Schrauben sitzen in 3 Wand.
6. **Pico** auf die 4 Bolzen der linken Seitenwand, 4 × M2,5 waagerecht von rechts, handfest. Bauteile zeigen nach innen.
   - Achten: Vorher überlegen, welche Kabel später an den Pico müssen (USB zum Pi, 12 V, 2 Motorkabel). Die Stecker am Pico bleiben von oben erreichbar, die Schrauben nicht. ⚠ offen: Länge der M2,5 (an der Development-Wand M2,5 × 6).
   - Prüfen: Platine sitzt plan auf allen 4 Bolzen, keine Schraube überdreht.

## 4. Riegel unten und Quetschventile einsetzen

Ablauf, Lage und offene Punkte stehen in **1.7**. Hier nur Teile und Stand.

**Druckteile**

| Teil | Stück | Datei / Platte | Stand |
|---|---|---|---|
| Riegel unten L (`p3RiegelUL`, V3: ausgeklinkt, vorgebohrt) | 1 | `druck/produktkasten_v3_fable_riegel.3mf` | Queue: gedruckt 02.12. 18:21. Drucklog/Stückliste: fehlt |
| Riegel oben L, Riegel oben R (`p3RiegelOL`, `p3RiegelOR`) | 2 | wie oben | wie oben |
| Riegel unten R (`p2RiegelUR`, V2 bleibt) | 1 | `druck/produktkasten_v2_innen_riegel.3mf` | gedruckt 01.12. |
| 2 Quetschventile | 2 | Kapitel 1 | Kapitel 1 |

Auf der V2-Riegel-Platte vom 01.12. liegen auch V2-Riegel unten L und oben L/R. Die **nicht** einbauen (ohne Ausklinkung laufen die hi-Schläuche nicht durch).

**Kaufteile:** 16 × M3 für die Riegelfüße (⚠ offen: Länge, rechnerisch M3 × 6), 8 × M3 × 20 (in Kapitel 1 gezählt).

**Werkzeug:** wie Kapitel 1, dazu ein kurzer Bit mit Ratsche für die Schrauben von hinten.

**Schritte:** 1.7 Schritt 1–6, erst QV lo (rechts), dann QV hi (links). Nach jedem Ventil prüfen: Hohlrad dreht frei im Riegel-Ausschnitt (1 Luft rundum), Motor berührt die Rückwand nicht, DC-Buchse und Eingangsblende bleiben frei.

## 5. OCS-Träger, OCS und Halter

Quelle: `produktkasten_v3_fable.md`, `teile/produktkasten_v3_fable.py` (`halter_qv`, `halter_vorn`, `traeger`), `development_wand.md` (Steckhalter).

**Druckteile**

| Teil | Stück | Datei / Platte | Stand |
|---|---|---|---|
| OCS-Träger (`p3Traeger`, 252 lang, 2 Zungen) | 1 | `druck/produktkasten_v3_fable_traeger.3mf` | gedruckt 02.12. |
| Bock unten, Bock oben, Bock außen oben, Bock außen unten | je 1 | `druck/produktkasten_v3_fable_halter.3mf` | Queue: gedruckt 02.12. 16:27. Stückliste: „?“ |
| Halter Winkel lo vorn, Halter Reduzierer, Halter T-Stück Mix, Halter Y lo | je 1 | wie oben | wie oben |
| Pi-Träger + 4 Hülsen (Einbau in Kapitel 7) | 1 + 4 | wie oben | wie oben |
| Steckhalter OCS hi v3.6 | 1 | `druck/produktkasten_v2_tag.3mf` | gedruckt 01.12. |
| Steckhalter OCS mix, Steckhalter OCS lo | je 1 | `produkte/dateien/ihht-gasmischer/ocs_steckhalter_*_v3_2.3mf` | ⚠ offen: gedruckte Version unklar (Drucklog „?“) |

- ⚠ offen: Material der Halter-Platte. Die Doku verlangt PETG (Klemmen federn), der Queue-Eintrag nennt PETG und PLA nebeneinander.
- ⚠ offen: Klemmen haben 0,2 Spiel auf geschätzte Bürkle-Maße. Erst mit den echten Teilen anprobieren.

**Kaufteile**

| Teil | Stück | Wo |
|---|---|---|
| M3 von oben | 4 | Träger auf die 4 Bodendome (X −105 / −55 / 25 / 65, Y −72) |
| M3, länger als die Nahtschrauben | 2 | Bock unten auf den Naht-Bodenschrauben Y −60 / −20 |
| M3 selbstschneidend | 2 | Bock oben in die Riegel-Vorderseiten (X ±12,75 / Z 97) |
| M3 selbstschneidend | 2 | Bock außen oben / unten, je 1 in das linke Riegel-Ende (X −107,4) |
| M3 selbstschneidend | 2 | Halter Winkel lo vorn, Halter Reduzierer, je 1 an einer Träger-Zunge |
| M3 + Mutter | je 2 pro Steckhalter | OCS hi und lo am Träger, OCS mix an der Frontwand |
| 3 OCS-Sensoren | 3 | hi, lo, mix |

- ⚠ offen: Alle Längen. Belegt ist nur für die Steckhalter an der Development-Wand „M3 × 16, Mutter im Sechskant-Schacht des Halters“. Der Träger ist 3 dick.
- ⚠ offen: Wie der Steckhalter mix an der Frontwand sitzt (Löcher in der Wand) habe ich im Modell nicht nachgeprüft.

**Werkzeug:** Innensechskant 2,5, bei Bedarf ein Tropfen Kleber für die Klemmsitze.

**Schritte**

1. **Träger** mit den Taschen auf die 4 Dome setzen, 4 × M3 von oben.
   - Prüfen: Träger steht senkrecht, Zungen (47 hoch, 3 dick) federn nicht zu stark.
2. **Steckhalter hi und lo** an den Träger, **Steckhalter mix** an die Frontwand. OCS lo sitzt in V3 40 weiter rechts als in V2.
3. **OCS einsetzen:** Stecker vorher einstecken, danach kommt man schlecht dran (`development_wand.md`). Alle drei stehen hochkant, Tüllen oben.
   - Prüfen: Rastwülste eingeschnappt, Platine sitzt gerade (v3.5 saß schräg, darum v3.6).
4. **Bock unten:** Platte auf die Riegelfüße legen, 2 längere M3 durch Bock und Lasche in die Naht-Dome Y −60 / −20.
5. **Bock oben:** Flansch in die Lücke zwischen den QV-Platten (X ±15,3), 2 × M3 in die Riegel oben.
6. **Böcke außen oben und unten:** je 1 × M3 in das linke Ende von Riegel oben L und Riegel unten L.
7. **Halter Winkel lo vorn und Halter Reduzierer:** je 1 × M3 an die Träger-Zungen.
8. **Halter T-Stück Mix:** Schuh auf das Naht-Rippenpaar vorn (X 0…13) drücken. **Halter Y lo:** Nut auf die Wandrippe hinten bei X 66,4 drücken. Beide ohne Schraube, 0,1 Luft je Seite.
   - Prüfen: sitzen fest. Sonst ein Tropfen Kleber.
   - Achten: Halter Y lo sitzt hinter QV lo. Setzen, bevor der Pi-Träger (Kapitel 7) den Zugang von oben verdeckt.

## 6. Schläuche und Bürkle-Teile

Quelle: `quelle/schlauchplan_fable.py` (am 03.12. neu gerechnet: 0 Fehler, 6/12 849 mm, 8/14 773 mm), `produktkasten_v3_fable.md`.

![Schlauchführung von oben](ansicht/anleitung/schlauch_oben.png)

Legende zu den grauen Kästen: **QV L = QV hi** (links, X −60), **QV R = QV lo** (rechts, X +60). „Nehmer“ ist die Fronthälfte des Ventils, „Getriebe“ und „Motor“ liegen dahinter. Höhen: [Ansicht von vorn](ansicht/anleitung/schlauch_vorn.png). Die Stränge 2 und 4 liegen in der Draufsicht genau unter 3 und 5 (oberer und unterer QV-Durchgang). 3D: `ansicht/produktkasten_v3_fable.html`.

**Bürkle- und Kaufteile**

| Teil | Nummer | Stück | Name im Plan |
|---|---|---|---|
| Y-Verbinder für 6er Schlauch | Bürkle 8706-0007 | 1 | Y_hi |
| Y-Verbinder für 8er Schlauch | Bürkle 8706-0008 | 1 | Y_lo |
| Winkel für 6er Schlauch | Bürkle 8707-0006 | 4 | W_hi_oben, W_hi_unten, W_hi_ao, W_hi_au |
| Winkel für 8er Schlauch | Bürkle 8707-0008 | 3 | W_lo_oben, W_lo_unten, W_lo_vorn |
| T-Verbinder für 6er Schlauch | Bürkle 8705-0006 | 1 | T_mix |
| Reduzierer 8 → 6 | esska 189904080810 | 1 | Red_lo |
| Silikonschlauch 6/12 | – | 849 mm | 12 Stücke |
| Silikonschlauch 8/14 | – | 773 mm | 6 Stücke |
| Kabelbinder 2,5 | – | ⚠ offen | auf den OCS-Tüllen (so an der Development-Wand) |

- ⚠ offen: Maße von T-Verbinder und Reduzierer sind im Plan geschätzt, alle Klemmen danach ausgelegt. Nach Lieferung nachmessen.
- Bis die Bürkle-Y da sind: gedruckte Y-Splitter hi 6/12 und lo 8/14 liegen auf `qv_satz_bett_b.3mf` (Ergebnis: ?).

**Schlauchstücke** (Länge = Weg im Plan von Anschluss zu Anschluss, Nummern wie im Bild)

| Stück | Größe | Länge | Strang im Bild | von → nach |
|---|---|---|---|---|
| A | 6/12 | 23 | 1 | Eingangsblende hi → Y_hi Stamm |
| B | 6/12 | 44 | 9 | Y_hi Arm 1 → W_hi_ao (oben außen am QV hi) |
| C | 6/12 | 41 | 10 | Y_hi Arm 2 → W_hi_au (unten außen am QV hi) |
| D | 6/12 | 83 | 2 | W_hi_ao → durch QV hi oben → W_hi_oben |
| E | 6/12 | 83 | 3 | W_hi_au → durch QV hi unten → W_hi_unten |
| F | 6/12 | 80 | 18 | W_hi_oben → OCS hi Einlass (Zufuhr hi) |
| G | 6/12 | 103 | 12 | W_hi_unten → Ablassblende hi |
| H | 6/12 | 85 | 14 | Reduzierer klein → OCS lo Einlass |
| I | 6/12 | 84 | 15 | OCS lo Auslass → T_mix |
| J | 6/12 | 116 | 17 | OCS hi Auslass → T_mix |
| K | 6/12 | 22 | 8 | T_mix Abgang → OCS mix Einlass |
| L | 6/12 | 84 | 16 | OCS mix Auslass → Patientenblende |
| M | 8/14 | 212 | 21 + 22 | Eingangsblende lo → Steigrohr auf Z 113 → quer hinter den QVs → Y_lo Stamm |
| N | 8/14 | 172 | 11 + 4 | Y_lo Arm 1 → U-Bogen rechte Gasse → durch QV lo oben → W_lo_oben |
| O | 8/14 | 223 | 19 + 20 + 5 | Y_lo Arm 2 → Gasse X 136,5 → durch QV lo unten → W_lo_unten |
| P | 8/14 | 100 | 13 | W_lo_unten → Ablassblende lo |
| Q | 8/14 | 33 | 6 | W_lo_oben → W_lo_vorn |
| R | 8/14 | 34 | 7 | W_lo_vorn → Reduzierer groß |

- ⚠ offen: Ob die Planlänge die Stecktiefe schon enthält (14 beim 6er, 16 beim 8er je Ende), habe ich nicht nachgeprüft. Jedes Stück erst mit Zugabe schneiden, anhalten, dann kürzen.
- ⚠ offen: Die 2 Stränge durch QV lo (N, O) sind je ein durchgehendes Stück. Sie müssen schon beim Vormontieren eingelegt werden (1.6) und hängen dann lang heraus. Für D und E (QV hi) reichen 83.

**Werkzeug:** scharfes Messer oder Schlauchschneider, Lineal, Seitenschneider.

**Schritte** (unten vor oben, hinten vor vorn)

1. **Ablass:** P (lo) und G (hi) von den unteren Winkeln durch den Mittelkanal nach hinten auf die Ablassblende, Winkel in den Bock unten clipsen.
2. **QV lo unten:** O vom Winkel W_lo_unten aus ist schon eingelegt. Freies Ende waagerecht auf Z 37,5 nach rechts, durch die Gasse X 136,5 nach hinten, auf Arm 2 des Y_lo (zeigt 60° abwärts).
   - ⚠ offen: Hier liegen die Bögen unter der Regel (R 22, R 22, R 20 statt 28). Knickt der Schlauch, hilft laut Doku nur ein weiterer Winkel 8707-0008.
3. **Y lo** in den Halter Y lo clipsen (30° gekippt, Arm 1 waagerecht auf Z 86,5). **QV lo oben:** N vom Arm 1 im U-Bogen durch die rechte Gasse.
4. **Eingang lo:** M auf die glatte Tülle Ø 10 (X −92), senkrecht hoch auf Z 113, quer hinter den QVs nach rechts, 30° abwärts in den Stamm des Y_lo.
   - Prüfen: 1,8 Abstand zur späteren Pi-Platte, liegt nicht auf den Motoren auf.
5. **Eingang hi:** A auf die glatte Tülle Ø 8 (X −112), Y_hi mit dem Stamm aufstecken und von links in die Klemme am Blenden-Arm schnappen. B und C auf die Arme, je ein Bogen in die Winkel W_hi_ao / W_hi_au, Winkel in die Böcke außen clipsen.
   - Prüfen (Engstellen laut Doku): Schläuche 1,0 neben der Getriebeplatte links, Y-Stamm endet 0,5 vor der Tüllenspitze, unterer Bogen hat nur 0,8 gerade Strecke vor dem Winkel.
6. **Zufuhr:** F vom W_hi_oben zum OCS hi. Q, W_lo_vorn, R, Reduzierer, H zum OCS lo. Winkel und Reduzierer in ihre Halter clipsen, W_hi_oben / W_lo_oben in den Bock oben.
7. **Mix:** I und J auf das T, T in den Halter T-Stück Mix, K zum OCS mix.
8. **Patient:** L vom OCS mix zur Winkeltülle der Patientenblende.
9. Kabelbinder auf die OCS-Tüllen.
   - Prüfen am Ende: kein Knick, kein Schlauch unter Zug, jede Verbindung bis zum Anschlag gesteckt, QV-Schläuche liegen noch mittig (1.6).

## 7. Elektrik

Quelle: `produktkasten_v2.md` (Lagen), `teile/produktkasten_v3_fable.py` (`pi_traeger`), `stromversorgung_masse.md`, ihht-pi `Materialliste/README.md`.

**Bei jedem Schritt mit Motorkabel: Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.** Im Kasten gibt es keinen Schalter. Praktisch heißt das immer: Netzteil aus der DC-Buchse ziehen.

**Druckteile:** Pi-Träger (`p3PiTraeger`) + 4 Hülsen Ø 6 × 3, Platte `halter` (Stand siehe Kapitel 5). Bolzen für Pico, Leisten für den Step-down und Rahmen für die WAGO sind an die Wanne gedruckt.

**Kaufteile**

| Teil | Stück | Wo |
|---|---|---|
| Raspberry Pi | 1 | flach über QV lo auf dem Pi-Träger |
| BTT SKR Pico | – | schon in Kapitel 3 montiert |
| Step-down 12 V → 5 V / 8 A, Berrybase REG5V8A | 1 | vorn rechts stehend zwischen 2 Leisten, USB oben |
| WAGO 2273 | 2 | vorn in flachen Rahmen (X 40 und 58) |
| Motorkabel Pico → Stepper | 2 | QV hi, QV lo |
| M3 selbstschneidend | 2 | Pi-Träger von oben in Riegel oben R (X 95 / 106) |
| M2,5 selbstschneidend (Bolzenbohrung Ø 2,2) | 2 | 2 Laschen des Pi-Trägers auf die 2 oberen Pi-Bolzen der rechten Wand (Y −30 / 28, Z 69,5), waagerecht |
| M2,5 + Mutter M2,5 (nicht selbstschneidend) | 4 | Pi über die 4 losen Hülsen auf den Träger. Träger und Hülsen haben Durchgangslöcher Ø 2,9 |

- ⚠ offen: Längen der M2,5 (an der Development-Wand M2,5 × 6 für Pi und Pico). Pi-Schrauben und Pi-Kabel sind nicht modelliert.
- ⚠ offen: Verdrahtungsplan (12 V von der Buchse über die WAGO zu Pico und Step-down, 5 V per USB zu Pi und Display) steht nicht im CAD-Repo. Welcher Motor an welchen Treiber des Pico kommt, ist für diesen Kasten nicht belegt (ihht-pi nennt für Gerät 1: Treiber X und Y, 650 mA).
- ⚠ offen: Motorkabel-Stecker vor dem Kauf mit Gerät 1 vergleichen (Materialliste). Die 2 unteren Pi-Bolzen der rechten Wand bleiben ungenutzt.
- Widerspruch: V2 stellt den Pi stehend an die rechte Wand, V3 legt ihn flach über QV lo. Es gilt V3.

**Werkzeug:** Innensechskant, kleiner Kreuz- oder Schlitzschraubendreher für die Klemmen, Multimeter, Winkelschrauber oder flache Bit-Ratsche für die 2 Laschen-Schrauben.

**Schritte**

1. **Pico** sitzt schon (Kapitel 3 Schritt 6). Nur prüfen, dass er fest ist.
2. **Step-down** vorn rechts zwischen die Leisten stecken, USB oben, Klemmen unten. ⚠ offen: Halterung ist Konzept, Maße am Teil prüfen.
3. **WAGO** in die 2 Rahmen vorn, Einführseite nach hinten. Adern der DC-Buchse (Kapitel 3) anschließen.
4. **12 V und 5 V verdrahten** nach dem Plan aus ihht-pi. Noch kein Netzteil stecken.
5. **Motorkabel** an beide Motoren (Stecker zeigt nach unten) und an den Pico. **Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.**
   - Achten: Kabel nicht durch das Hohlrad und nicht über die Schläuche in der linken Gasse führen. Hinter dem Motor sind nur 6–8 bis zur Rückwand.
6. **Pi-Träger** flach über QV lo: Platte auf Riegel oben R, 2 × M3 von oben, 2 Laschen mit M2,5 auf die oberen Pi-Bolzen. Pi mit den 4 Hülsen darauf.
   - Achten: Danach kommt man von oben nicht mehr an QV lo, Y lo und die rechte Gasse. Vorher Kapitel 6 Schritt 9 abschließen.
   - ⚠ offen: Die 2 Laschen-Schrauben (M2,5) gehen **waagerecht** von links in die Wandbolzen (Kopf bei X 141, Y −30 und Y 28, Z 69,5). Ein gerader Schraubendreher passt nicht: Bei Y −30 steht QV lo im Weg, bei Y 28 die Stränge 11, 19 und 20 in der rechten Gasse und das Y lo. Ob ein Winkelschrauber oder eine flache Bit-Ratsche von oben zwischen Platte und Wand passt, ist nicht geprüft. Darum den Träger **vor Kapitel 6** einmal trocken aufsetzen und beide Schrauben probieren. Geht es nur ohne Schläuche, dann den Träger ohne Pi schon vor den Strängen N und O montieren und diese Stränge von vorn unter der Platte einfädeln (ebenfalls ungeprüft).
   - Prüfen: Querleitung lo liegt 1,8 hinter der Platte und ist nicht gequetscht.
7. USB Pi ↔ Pico und Stromversorgung des Pi stecken. Display-Kabel (HDMI, Touch-USB, Power-USB) am Pi stecken und lose nach vorn links legen. ⚠ offen: Kabelwege zum Display sind nicht modelliert.

## 8. Deckel-Rahmen, Mulde, Display, Klappe

Quelle: `produktkasten_v2.md`, `teile/produktkasten_v2.py` (`rahmen_teile`, `mulde_teile`, `klappe`, `scharniere`).

**Druckteile**

| Teil | Stück | Datei | Stand |
|---|---|---|---|
| Deckel-Rahmen links, flach, 6 Dome (`p2RahmenL`) | 1 | `druck/produktkasten_v2_deckel_links.3mf` | Stückliste/Queue: gedruckt 02.12. Drucklog nennt nur den Fehldruck vom 02.12. |
| Deckel-Rahmen rechts (`p2RahmenR`) | 1 | `druck/produktkasten_v2_tag.3mf` | gedruckt 01.12. |
| Display-Mulde + Klötzchen Mittelschraube | 1 + 1 | `druck/produktkasten_v2_mulde.3mf` | Queue: gedruckt 02.12. Drucklog: „übergeben“ |
| Display-Klappe | 1 | `druck/produktkasten_v2_klappe.3mf` | gedruckt 01.12. |

**Kaufteile**

| Teil | Stück | Wo |
|---|---|---|
| Einschmelzmutter M3 × 4 | 6 | Dome unter dem Rahmen links (für die Mulde) |
| M3 × 8 | 6 | Mulde von unten in die Dome |
| M3 × 10 selbstschneidend | 2 | Klötzchen, von oben durch den Mulden-Boden |
| M3 × 8 selbstschneidend | 3 | Rahmen rechts auf die Lasche des Rahmens links (X 66, Y −120 / −50 / 20) |
| M3 × 16 selbstschneidend | 4 | Rahmen von oben in die 4 Ecksäulen (Kernloch 2,6, 16 tief) |
| M3 × 12 selbstschneidend | 2 | Mittelschrauben bei X −30, waagerecht von außen: vorn Z 104 ins Klötzchen, hinten Z 122 in den Klotz am Saum |
| Display Waveshare 7HP-CAPQLED | 1 | in der Klappe, 4 Pfosten mit Bohrung Ø 2,2 |
| M2,5 selbstschneidend | 4 | Display an die Pfosten der Klappe |
| Reibscharnier (Konstantmoment) | 2 | Klappe ↔ Mulde |

- ⚠ offen: Typ und Schrauben der Reibscharniere (im Modell nur Platzhalter), Länge der M2,5, Dicke des Displays (im Modell angenommen).
- Widerspruch: `produktkasten_v2.md` nennt an der Rahmennaht „3 × M3 selbstschneidend“ ohne Länge, der Code nennt M3 × 8.

**Werkzeug:** Lötkolben mit Einschmelzspitze, Innensechskant 2,5.

**Schritte**

1. **6 Einschmelzmuttern** in die Dome unter dem Rahmen links.
2. **Display in die Klappe:** Glas nach außen ins Fenster, 4 × M2,5 in die Pfosten. Die Stecker zeigen 90° gewinkelt nach vorn.
   - Achten: handfest, das Glas darf nicht verspannen.
3. **Scharniere** an die Klappe und an die Pads auf dem Mulden-Boden.
   - Prüfen: Klappe öffnet bis 90° und bleibt in jeder Stellung stehen.
4. **Mulde an den Rahmen links:** 6 Ohren unter die Dome, 6 × M3 × 8 von unten. **Klötzchen** unter den Mulden-Boden, 2 × M3 × 10 von oben.
5. **Rahmen rechts** auf die Lasche des linken legen, 3 × M3 × 8.
6. **Display-Kabel** durch die Mulde zum Pi stecken, bevor der Rahmen aufliegt.
7. **Rahmen aufsetzen:** Der Innensaum (8 tief, 0,2 Luft) greift innen über die Wandoberkanten. 4 × M3 × 16 in die Ecksäulen, dann die 2 Mittelschrauben M3 × 12 von außen.
   - Achten: Die Mulde beginnt bei Z 107,7, nur 1,7 über den Riegeln oben. Kein Kabel und kein Schlauch darf dort oben aufliegen.
   - Prüfen: Rahmen liegt rundum auf, Naht der Wanne ist überbrückt, Klappe schließt bündig.

## 9. Erste Inbetriebnahme

⚠ offen: Für diesen Kasten gibt es noch keine belegte Inbetriebnahme-Anleitung. Die Liste ist eine Reihenfolge von Prüfungen, keine Sollwerte.

1. **Sichtprüfung offen** (vor Kapitel 8 Schritt 7): alle Schläuche nach Tabelle gesteckt, keine Knicke, Kabel frei von Hohlrädern.
2. **Ohne Netzteil:** Durchgang 12 V und 5 V mit dem Multimeter prüfen, kein Kurzschluss zwischen Plus und Masse.
3. **Motorkabel prüfen. Schalter AUS bzw. Netzteil aus der DC-Buchse ziehen, bevor das Motorkabel gesteckt oder gezogen wird.** In ihht-pi sind 2 Treiber und ein Arduino am Stecken unter Spannung gestorben.
4. **Netzteil an:** 5 V am Step-down messen, Pi bootet, Display zeigt Bild, Pico meldet sich am Pi.
5. **Jedes QV einzeln langsam fahren:** Drehrichtung, Neutralstellung, beide Endlagen. Nie ohne Steg.
   - Prüfen: kein Hakeln, Motor verliert keine Schritte, in der Zu-Stellung ist der jeweilige Strang dicht (an der Blende gegenblasen).
6. **Dichtheit gesamt:** Eingänge beaufschlagen, Ablass und Patient nacheinander zuhalten, auf Zischen an Tüllen und Y-Stücken achten.
7. Der Steckgriff (Handverstellung am Hohlrad) war fürs Development gedacht. ⚠ offen: ob er im Kasten Platz hat.

---

## Gesamt-Stückliste Kaufteile

Nur belegte Mengen. „rechn.“ = Länge aus der Geometrie gerechnet, nicht in der Doku.

| Teil | Stück | Wo |
|---|---|---|
| NEMA 17, 42 Ncm | 2 | QV |
| Kugellager 6203-2RS | 4 | QV |
| Kugellager 6200 | 2 | QV |
| M8 × 70 DIN 933 | 2 | QV |
| Madenschraube M5 × 8 | 2 | Ritzel |
| M3 × 8 | 2 + 6 + 3 = 11 | Hohlrad-Hals, Mulde, Rahmenlasche |
| M3 × 10 | 8 + 2 = 10 | Motoren (abgeleitet), Klötzchen |
| M3 × 12 | 20 + 2 = 22 | QV, Mittelschrauben Rahmen. Dazu 8 nur für den Tischtest |
| M3 × 16 | 4 | Ecksäulen |
| M3 × 20 Zylinderkopf | 8 | QV an die Riegel (bei Probe A: 4 davon als DIN 933 Sechskant) |
| M3, Länge ⚠ offen | 16 + 4 | Riegelfüße, Träger (rechn. × 6) |
| M3, Länge ⚠ offen | 5 + 5 + 3 | Naht Boden (rechn. × 6, davon 2 länger für den Bock unten), Wand (rechn. × 10), quer (rechn. × 8) |
| M3 + Mutter, Länge ⚠ offen | 8 | Blenden Eingang und Ablass (rechn. × 12) |
| M3 selbstschneidend, Länge ⚠ offen | 2 + 2 + 2 + 2 + 2 | Patient (rechn. × 10), Bock oben, Böcke außen, Halter an den Zungen, Pi-Träger |
| M3 + Mutter, Länge ⚠ offen | 6 | 3 Steckhalter (an der Development-Wand M3 × 16) |
| Mutter M3 | 8 + 6 = 14 | Blenden, Steckhalter |
| Einschmelzmutter M3 × 4 | 25 + 8 + 6 = 39 | Boden, Naht-Rippe, Rahmen links |
| M2,5 selbstschneidend, Länge ⚠ offen | 4 + 2 + 4 = 10 | Pico, Pi-Träger-Laschen, Display |
| M2,5 + Mutter M2,5, Länge ⚠ offen | 4 | Pi auf dem Träger (Durchgangslöcher Ø 2,9) |
| Bürkle 8706-0007 / 8706-0008 | 1 / 1 | Y hi / Y lo |
| Bürkle 8707-0006 / 8707-0008 | 4 / 3 | Winkel 6er / 8er |
| Bürkle 8705-0006 | 1 | T Mix |
| Reduzierer esska 189904080810 | 1 | lo vorn |
| Silikonschlauch 6/12 | 849 mm | 23, 44, 41, 83, 83, 80, 103, 85, 84, 116, 22, 84 |
| Silikonschlauch 8/14 | 773 mm | 212, 172, 223, 100, 33, 34 |
| OCS-Sensor | 3 | hi, lo, mix |
| Raspberry Pi, SKR Pico, Display 7HP-CAPQLED | je 1 | |
| Step-down REG5V8A, DC-Buchse goobay 11639 | je 1 | |
| WAGO 2273, Motorkabel, Reibscharnier | je 2 | |
| Kabelbinder | ⚠ offen | Ambosse, OCS-Tüllen |
| Fett (Lagerfett, wenig) | – | Gleitstellen der QV-Welle: Lagersitz Ø 21,8 und Zapfen Ø 14 |

## Druckstatus je Teil

Drei Quellen: `drucklog.md`, Stückliste `produkte/ihht-gasmischer.json`, Druckqueue (`druckqueue/erledigt`, `druckt`). Sie widersprechen sich, der Drucklog ist seit dem 02.12. abends nicht nachgeführt. ⚠ offen: Bitte am Regal gegenprüfen.

| Teil | Drucklog | Queue (Stand 03.12.) | Fazit |
|---|---|---|---|
| Wanne links, Wanne rechts | gedruckt 01.12. | erledigt | gedruckt |
| Riegel V2 (4 Stück), davon bleibt nur unten R | gedruckt 01.12. | erledigt | gedruckt |
| Riegel V3 unten L, oben L, oben R | nicht eingetragen | erledigt 02.12. 18:21 | laut Queue gedruckt |
| OCS-Träger V3 | nicht eingetragen | erledigt 02.12. | gedruckt (Stückliste) |
| Halter-Platte V3 (4 Böcke, 4 Halter, Pi-Träger, 4 Hülsen) | nicht eingetragen | erledigt 02.12. 16:27 | laut Queue gedruckt, Material offen |
| Blenden Eingang, Ablass, Patient (`produkte/dateien/ihht-gasmischer/pk_v3_blenden.3mf`) | nicht eingetragen. V3-Doku „abgebrochen“ meint die alte Kombiplatte | 2 × erledigt 02.12. (21:53 abgeschoben, 22:46 abgenommen) | laut Queue gedruckt, 2 Sätze. Ergebnis am Teil offen |
| Getriebeplatten (2) + Klappe | gedruckt 01.12. | erledigt | gedruckt |
| QV-Satz Bett A (2 Hohlräder, Griff, Rahmen hi, 2 Hülsen) | 03.12. in der Queue | druckt | läuft |
| QV-Satz Bett B (Rahmen lo, 2 Stege, 2 Wellen + Ringe, 2 Ritzel, 2 Y-Splitter) | 03.12. in der Queue | druckt | läuft |
| Deckel-Rahmen links (flach) | Fehldruck 02.12., neu drucken | erledigt | laut Stückliste gedruckt 02.12. |
| Deckel-Rahmen rechts, Steckhalter hi v3.6 (Tagplatte) | gedruckt 01.12. | erledigt | gedruckt |
| Mulde + Klötzchen | übergeben | erledigt | laut Queue gedruckt 02.12. |
| Steckhalter OCS mix, OCS lo | Version ? | – | offen |
