# Dauerdruck P1S: Teile automatisch abschieben

Stand 01.12.2026, Stufe 1, **Abschieben am P1S einmal erfolgreich getestet** (siehe Versuche). Backlog: `ihht-retrofit/ihht-pi-materialliste/BACKLOG.md`,
Abschnitt „Continuous Printing mit Auto-Eject“.

Ablauf je Datei: slicen → Anfangslinie durch Füllen über dem Abfallschacht ersetzen → nach dem Druck mindestens 12 min mit allen
Lüftern abkühlen, dann warten bis Bett ≤ 28 °C → Druckkopf schiebt das Teil in Spuren nach vorn vom Bett → Bett auf Fotohöhe → Kamerabild gegen das
Referenzbild → leer: nächste Datei; belegt: einmal nachschieben, sonst anhalten und melden.

Rahmen: PLA, Tür offen, **keine Wanne: Teile fallen auf den Boden** (Entscheidung Alex 01.12.2026, nicht neu diskutieren). Drucker steht waagerecht (Schrägstellen bringt nichts, siehe unten).

## Standard seit 02.12.2026: Abschieben im Ende-G-Code (Prepare bleibt nutzbar)

Alex: reine `.gcode` taugt nicht (öffnet nur als Vorschau, kein Prepare, Teile erscheinen schwebend). Deshalb steckt der
Abschiebeblock jetzt als Bambu-Makro im **Machine end G-code**, Teilmaße kommen aus den Slicer-Variablen
(`first_layer_print_min/max`, `max_layer_z`). Quelle: `profil_abschieben.py` (`block()`).

- **Druckerprofil** `Bambu Lab P1S 0.4 nozzle - Abschieben` (Benutzerprofil, erbt vom P1S 0.4): in Prepare auswählen,
  normal anordnen, slicen, drucken. Gilt für jede Datei, auch fremde.
- **Eigene 3MF** (`ihht/bambu.py` `write_3mf`, Standard `abschieben=True`) tragen den Block in den Projekteinstellungen,
  also auch ohne Profilwechsel. Projekteinstellungen beim Öffnen laden.
- Liegt das Teil hinten über Y 195 (erste Schicht), überspringt das Makro das Abschieben (Kommentar im G-Code).
- Spuren alle 20 mm in X, nur im Bereich Teil ± 25. 12 min Kühlen ist in der Druckzeit enthalten, das Warten auf ≤ 28 °C (`M190 S28`) danach nicht.
- Die Anfangslinie vorn bleibt bei diesem Weg (Start-G-Code unverändert), sie ist 0,2 flach.
- Per Bambu-CLI geprüft (Mulde: 13 Spuren ab Y 237; Deckel links: übersprungen). Am Drucker noch nicht gelaufen.

## Plan 01.12.2026: erst SimplyPrint testen, dieses Skript als Rückfall

- **SimplyPrint Pro, 14 Tage gratis** (startet mit der Registrierung, danach automatisch Free, keine Kreditkarte).
  Warteschlange: Dateien einreihen, Stückzahl setzen, läuft durch, solange Filament da ist. KI prüft vor jedem Druck
  mit der eingebauten Kamera, ob das Bett frei ist. Nach dem Test: 9,99 €/Monat, +3 €/Monat je weiterem Drucker.
- Abschieben beim P1S: SimplyPrints eingebautes „Druckkopf schiebt ab“ ist für Bett-Schubser gedacht, beim P1S
  „eigener G-Code“ wählen und den Abschiebeblock von hier eintragen (`schiebe_gcode()`, ganze Breite, Höhe = höchstes
  Teil der Warteschlange).
- Registrierung, wenn eine Warteschlange ansteht (Abschieben läuft, Auffangen = Boden).
- Kamera-Bestellung (ESP32-S3-CAM mit OV5640, 2 Stück, 34,15 € bei AliExpress) zurückgestellt, bis klar ist, ob die
  KI-Bettprüfung reicht.

## Auffangen

**Standard seit 01.12.2026: jede Druckdatei bekommt den Abschiebeblock. Teile fallen vorn auf den Boden, keine Wanne.**
Bei jeder Übergabe einer Druckdatei an Alex: Hinweis **„Tür offen lassen“**.

- **Innen darf nichts liegen bleiben.** Das Bett fährt nach jedem Druck bis zu 100 mm runter, ein Teil darunter
  blockiert es. Bleibt etwas innen liegen: Rutsche in der Türöffnung (Oberkante ~1 cm unter der Platte in
  Schiebestellung, ~30° nach außen, eingeklemmt).
- **Abfallschacht hinten:** Bei vielen Drucken hintereinander sammelt sich dort Filament, gelegentlich leeren.
- **Filament:** Summe der Gramm in der Warteschlange gegen die Rolle prüfen.

## Einrichten (einmalig)

1. Am P1S: Einstellungen → Netzwerk → **LAN-only an**, **Developer Mode an**. Access-Code und IP stehen dort,
   die Seriennummer unter Einstellungen → Gerät.
2. **microSD-Karte** muss im Drucker stecken (Druckdateien landen dort).
3. `config.beispiel.json` nach `config.json` kopieren und ausfüllen. `config.json` ist in `.gitignore`.
4. Kopfmaß messen: wie weit ragt der Druckkopf (unterer Rand, Lüfterkanal) vor die Düsenspitze? → `kopf_vorn` (mm).
   Standard 40 ist vorsichtig geschätzt.
5. Für die Prüfung: Pillow + numpy (am Mac schon da; sonst `pip install pillow numpy`).

## Slicen: Teile vorn und quer

Der Druckkopf muss hinter das Teil kommen, bevor das Bett hochfährt. Deshalb:
**Teil vorn platzieren, lange Seite in X.** Das hintere Ende (Y) darf höchstens bei `y_start_max − kopf_vorn − 5`
liegen (mit Standardwerten Y 195). `vorbereiten` bricht sonst mit einer Meldung ab.

| Teil | Fläche | ungedreht | gedreht/vorn |
|---|---|---|---|
| Wanne links/rechts v2 | 161 × 223 | Y bis 239, geht nicht | 90° drehen, Y bis ~161 |
| Außenwanne pk1 | 255 × 174 | Y bis 215, geht nicht | nach vorn, Y bis ~174 |

Automatisches Anordnen mit Drehen ist dafür richtig; nur Überhang-Modifier mit fester Richtung vertragen kein Drehen
(siehe `../README.md`).

## Mehrere Platten zusammenlegen (`zusammen.py`, seit 02.12.2026)

Kleine Teile einzeln zu drucken kostet je Platte Aufheizen, Kühlen und Abschieben. `zusammen.py ziel.3mf a.3mf b.3mf …`
legt mehrere Projekt-3MF (je eine Platte) auf eine. Die Bambu-CLI kann das nicht (nimmt nur eine 3MF an erster Stelle).

- Objekte aller Platten kommen in eine 3MF (IDs neu, Modifier/Support-Blocker/Schichtbereiche bleiben am Objekt).
- Projekteinstellungen der ersten Platte gelten. Weicht eine andere Platte bei Druckeinstellungen ab (Support, Wände,
  Füllung, Schichthöhe, Tempo …), bekommen ihre Objekte diese Werte als Objekteinstellung: jedes Teil druckt wie auf
  seiner eigenen Platte. Material, Bett-Typ, Düse verschieden → Abbruch.
- Anordnung (seit 03.12.): Regalpacken und MaxRects (Teile auch um 90° um Z gedreht, jedes so weit vorn wie
  möglich; mehrere Reihenfolgen plus 300 zufällige mit festem Seed). Genommen wird, was hinten am wenigsten belegt.
  6 mm Abstand, Sperrzone vorn links (18 × 28 mm, `bed_exclude_area`) bleibt frei. Hinten Schluss bei Y 195 (Kopf muss
  zum Abschieben dahinter). Passt es nicht → Abbruch „Weniger Teile auswählen“. Beim Drehen bleibt die Z-Verschiebung
  des Items erhalten (sonst liegt das Teil halb unter dem Bett und wird abgeschnitten).
- Vorschaubilder der ersten Platte werden nicht übernommen, sonst rendert der Slicer nicht neu und zeigt nur deren Teile.
- Danach normal `vorbereiten` (Brim aus, slicen, Abschiebeblock über die ganze belegte Breite).
- Test 02.12.: Hülse + Ritzel + Welle + Riegel v3 (11 Objekte, 4 Platten) → Y bis 144, 2 h 48 min, 105 g, slict ohne Fehler.

## Befehle

```
python3 dauerdruck.py vorbereiten teil.3mf            # offline, schreibt teil.dauer.gcode.3mf
python3 dauerdruck.py status
python3 dauerdruck.py bild -o p1s.jpg
python3 dauerdruck.py referenz                        # Bett LEER, fährt Referenz + Fotohöhe an
python3 dauerdruck.py drucken teil.dauer.gcode.3mf
python3 dauerdruck.py pruefe                          # leer / BELEGT
python3 dauerdruck.py schieben [--hoehe 60]           # Nachschieben über die ganze Breite
python3 dauerdruck.py lauf a.3mf b.3mf c.3mf          # alles nacheinander
```

`vorbereiten` nimmt auch eine in Bambu Studio geslicte und als `.gcode.3mf` exportierte Datei. Es schreibt
`teil.dauer.gcode.3mf` (für LAN-Upload) und `teil.dauer.gcode` (**diese in Bambu Studio öffnen und drucken**).

## Erster Test (Reihenfolge)

1. `status` und `bild`: Verbindung und Kamera.
2. Trockenlauf ohne Teil: in `config.json` `"schiebe_z": 10` setzen, `schieben --hoehe 20`, zusehen. Fährt nichts
   gegen die Haltestifte hinten oder den Abstreifer? Danach `schiebe_z` wieder raus.
3. `referenz` mit leerem Bett. Im Bild nachsehen, wo das Bett liegt, und `bereich` darauf beschränken.
4. Kleines Teil (CPAP-Adapter) mit `lauf` drucken und zusehen: Löst es sich nach 12 min? Wohin fällt es? Erkennt
   `pruefe` das leere Bett?

## Annahmen, am Drucker zu bestätigen

- Start per MQTT `project_file` mit `url: file:///sdcard/<name>`; Nachschieben per `gcode_line` mit mehreren Zeilen.
- `G28 X` referenziert X und Y (so kommentiert in Bambus Startskript), ohne Z.
- `M400 S60` wartet 60 s (Bambu nutzt `M400 S3` im Endskript).
- Kamera: Port 6000, TLS, 80-Byte-Anmeldung, Bilder mit 16-Byte-Kopf.
- Der Druckkopf schiebt bei Z 1,5 nur mit der Düse; höhere Teile berühren auch den Kopf. Hohe, schmale Teile können
  kippen statt rutschen.
- Abkühlzeit 12 min mit offener Tür und allen Lüftern reicht, damit PLA sich von der strukturierten PEI-Platte löst.

## Bettprüfung

Graubild 160 × 90, Helligkeit an die Referenz angeglichen, Anteil der Pixel mit Differenz > `schwelle` (30) im
`bereich`. Über `belegt_ab` (1 %) gilt das Bett als belegt. Jedes Prüfbild landet mit Differenzbild in `bilder/`,
Ergebnis in `bilder/protokoll.csv`. Damit lassen sich Schwelle und Bereich nach den ersten Läufen einstellen.

## Schräg stellen? Nein

Ein abgekühltes PLA-Teil haftet kaum noch. Zum Rutschen braucht es dann nur die Reibung, bei 50 g etwa 0,2 N. Der
Druckkopf schiebt mit Vielfachem davon. 30° Neigung würde die Z-Achse seitlich belasten, die Schwingungskompensation
verfälschen und den Stand im IVAR verschlechtern, ohne dass das Schieben einfacher wird.

## Versuche

| Datum | Aufbau | Teil | Beobachtung |
|---|---|---|---|
| 01.12.2026 | P1S, PLA, strukturierte PEI, Tür offen, Wanne davor. `f20_y2.dauer.gcode.3mf` per Bambu Studio „Platte drucken“ | f20_y2 (64 × 65 mm, 65 mm hoch, mittig, 1 h 26) | Druck lief, Abschieben **nicht**. Ursache: Die .gcode.3mf enthielt das Modell, Bambu Studio hat sie als Projekt geöffnet und neu geslict, der Abschiebeblock war weg. |
| 01.12.2026 | Gleich, Teil lag noch ~20 min kalt auf dem Bett. Reine `.gcode` nur mit Abschieben (XY/Z referenzieren, Z hinten an der Stahlkante, 8 mm über dem Schacht spucken, 5 Spuren bei Z 1,5) | f20_y2 | **Hat sehr gut funktioniert.** Kopf hinters Teil, Teil vom Bett geschoben. |
| 02.12.2026 | Erster Vollautomatik-Lauf über den Druckwart (Mac), Tür offen, keine Wanne. Abschieben nach fest 12 min Kühlen, Spuren bei Z 1,5, F4000 | Produktkasten V2 Display-Mulde + Klötzchen (große Auflagefläche) | **Fast.** Teil haftete noch, der Kopf hat die ganze Magnet-Platte mitgeschoben, bis sie vorn nur noch ~1 cm auflag (blieb liegen). Kameraprüfung meldete „leer“, nächster Job startete (Platte war da wieder gerichtet). Abhilfe: nach den 12 min `M190 S28` (warten bis Bett ≤ 28 °C), in `dauerdruck.py`, `profil_abschieben.py` und im Bambu-Profil; ältere Profil-Blöcke rüstet `vorbereiten` nach. |
| 02.12.2026 | Abräumen nach abgebrochenem Druck (Blenden, Support), Bett mit Lüftern auf 28,5 °C, Abschiebe-G-Code (G28 X, Z hinten homen, 13 Spuren) per MQTT `gcode_line` | Blenden-Reste + Riegel | **Nichts bewegt**, Kamera: 68 % verändert. Der P1S hat die lange Befehlsfolge nicht ausgeführt. Umgestellt: eigene Schiebedatei hochladen und als Druck starten. |
| 02.12.2026 | Gleich, aber als eigene Schiebedatei hochgeladen und gestartet (Z hinten gehomt, 25 Spuren alle 10 mm, Z 1,5, F4000, voller Strom) | Blenden-Reste + Riegel | **Fast alles runter**, ein Riegel + Faden blieben (Kamera 2,8 %). Danach geändert: 20 mm/s, X/Y-Strom 0,7 A beim Schieben (rutscht durch statt Hotend zu belasten), nach jeder Spur X/Y neu homen, unter 5 mm Teilhöhe gar nicht schieben. |
| 02.12.2026 | Dritter Versuch mit den neuen Werten (20 mm/s, 0,7 A, nach jeder Spur X/Y homen), Bett 25 °C | übriger Riegel vorn | **Riegel hat sich nicht bewegt** (Kamera 2,9 %), Faden weg. Offen: 0,7 A zu schwach oder trifft die Düse das flache Teil nicht. Nächster Normaldruck zeigt, ob 0,7 A reicht. |
| 02.12.2026 | Erster Normaldruck mit neuem Block: 12 min Lüfter, `M190 S28`, Z 1,5, 20 mm/s, 0,7 A, X/Y homen je Spur | Produktkasten V3 OCS-Träger, 252 lang, 94,6 hoch, Haftfläche erste Schicht 2864 mm² | **Sauber abgeschoben** (Kamera 0,27 %), Alex sehr zufrieden. 0,7 A reicht für normale Teile. Teil war bei 86 % fertig (Schicht 473/473), 100 % erst nach dem Schieben: Druckwart-Kühl-Log hing an 100 % und lief nicht (jetzt: letzte Schicht). Ob M190 gewartet hat, bleibt offen (Bett beim Ende 31 °C). Druckeranzeige stand nach dem Schieben noch auf „86 %, 15 min“: im Abschiebeblock fehlten `M73`-Fortschrittszeilen, die Anzeige blieb auf dem letzten Slicer-Wert bis zum Ende (jetzt: `fortschritt_einfuegen`, M73 je Kühlminute und je Spur). Alex: Teile mit kleiner Haftfläche fast ohne Kühlen schieben → ab jetzt unter 4000 mm² nur 5 min Lüfter, kein M190 (`kurz_unter_flaeche`). |

Erkenntnisse:
- **Aus Bambu Studio nur die reine `.gcode` drucken**, nie die `.dauer.gcode.3mf` (wird als Projekt neu geslict).
  `vorbereiten` schreibt die `.gcode` jetzt mit.
- Bambu Studio lehnt G-Code ohne jede Extrusion ab („does not contain valid gcode“). Normale Drucke haben welche;
  für eine reine Abschiebe-Datei vorher kurz über dem Schacht spucken.
- Noch offen: läuft der Block am Ende eines echten Drucks (Kühlen 12 min, dann Schieben) mit der reinen `.gcode`?
| 02.12.2026 | Normaldruck oben: Riegel-Platte (3 Teile, 37,6 hoch), 12 min Lüfter, M190 S28 | PK V3 Riegel UL + OL/OR | Teile sauber abgeschoben (Alex hat sie vom Boden genommen), **Kamera meldete trotzdem belegt (5,1 %)** → Nachschieben + 25-Spuren-Abräumen umsonst. Ursache: Abendsonne + Spiegelung auf der Platte, Bild heller als Referenz (alter Vergleich nur Helligkeit). Ab jetzt lichtfester Vergleich (Farbton + lokal angeglichene Helligkeit: leeres Bett 0,3 %, blaue Reste 3,5 %) und Prüffoto mit hochgefahrenem Bett (Stufen 40/80/120 mm, Referenz je Stufe), damit die ganze Platte im Bild ist (Alex). M190 hat nicht gewartet (geschoben bei 31 °C nach 16,5 min). |
| 02.12.2026 | Normaldruck unten: Blenden-Platte (3 Teile, 55,2 hoch), Brim 3 mm außen + Baumstützen, 12 min Lüfter, Bett tief (Z 155) | Blende Eingang/Ablass/Patient, Haftfläche 6390 mm² | **Ganze Platte nach vorn verschoben, Teil blieb drauf**, obwohl Bett 31 °C (Alex). Kamera merkte es nicht: Referenzbild unten (16:14) zeigte schon die verschobene Platte (vermutlich seit dem Halter-Druck 16:02, auch dort rutschte die Platte), Blenden also auf schief liegender Platte gedruckt. Folgen: Referenz unten verworfen, Automatik unten pausiert; ab jetzt Brim aus, Bett beim Kühlen hoch (Düse 10 mm über dem Teil), kein Auto-Nachschieben, Haftungs-Log + Kommentar je Druck. Vergleich oben läuft (gleiche Blenden mit Brim, Platte sitzt). |
