# Konzept: Zustand der Druckerkarte, Abbrechen, Automatik, Bettprüfung

Stand 03.12.2026. Anlass: Auf „oben“ liefen Haftungstests außerhalb des Druckwarts. Die Karte zeigte „Drucker bereit · Bereit“,
Alex drückte „▶ Fortsetzen“, der Druckwart startete sofort einen Queue-Job auf ein belegtes Bett mit verschobener Platte,
und es gab keinen Knopf zum Abbrechen.

Dieses Dokument ist die Vorgabe für die Umsetzung in `druckwart.py`, `seite.html` und `README.md`. Es enthält keinen Code.
Alles, was hier nicht genannt ist (Alarmkästen „Räumt ab“, „Bett frei?“ nach Neustart, Kommentar, Produkte, Warteschlange), bleibt, wie es ist.

## 1. Grundregeln

1. **Ein Queue-Job startet nur, wenn alle vier Punkte gelten:** Automatik an, Phase `bereit`, Drucker steht
   (`gcode_state` IDLE/FINISH/FAILED), Bett gilt als leer (`bett_ok`).
2. **`bett_ok` wird nur durch zwei Dinge wahr:** die Kamera hat das Bett leer gesehen, oder Alex hat „Bett ist frei“ bestätigt.
3. **Eigen oder fremd entscheidet der Name:** Alles, was der Druckwart startet, heißt `dw-…` (`dw-<job>`, `dw-abschieben`).
   Jeder andere `subtask_name` ist ein fremder Job (Bambu Studio, `ht-…` vom Haftungstest, Testteil).
4. **Nach einem fremden Job bewegt der Druckwart nichts von selbst.** Kein automatisches Prüffoto (das fährt das Bett),
   kein Start. Alex entscheidet per Knopf.
5. **„Automatik“ meint nur den Start neuer Queue-Jobs.** Sie hält keinen laufenden Druck an. Die Wörter „Pausieren“ und
   „Fortsetzen“ kommen auf der Karte nicht mehr vor.

## 2. Neue Zustandsfelder (`zustand.json` je Drucker)

| Feld | Bedeutung | Standard |
|---|---|---|
| `bett_ok` | Bett gilt als leer. `false` = vor dem nächsten Start erst prüfen | `false` |
| `fremd` | Name des fremden Jobs, der läuft oder lief und nach dem das Bett noch nicht frei gemeldet ist | `null` |
| `fremd_ok` | Name des letzten fremden Jobs, nach dem das Bett schon frei gemeldet wurde (verhindert erneutes Melden) | `null` |
| `fremd_gemeldet` | Push „fremder Job fertig“ ist schon raus | `false` |
| `startet` | Job, der gerade hochgeladen wird (Phase ist dabei noch `bereit`) | `null` |
| `start_abbruch` | Alex hat während des Hochladens abgebrochen | `false` |
| `abbruch_bis` | Zeitstempel: bis dahin wiederholt der Ablauf den Stop-Befehl | `null` |

**Migration:** keine nötig. Fehlt `bett_ok` in einer alten `zustand.json`, gilt `false`. Das kostet höchstens eine Kameraprüfung.
`startet` und `start_abbruch` beim Programmstart immer zurücksetzen.

### Wann `bett_ok` wahr wird

Mit jedem Setzen auf wahr auch: `fremd = null`, `fremd_gemeldet = false`, `fremd_ok = aktueller subtask_name`.

- Kameraprüfung nach dem Druck leer (Phase `pruefe` → `bereit`)
- Kameraprüfung nach dem Abräumen leer (Phase `raeumt` → `bereit`)
- Kameraprüfung vor dem Start leer (Abschnitt 5)
- Aktion `frei` (alle Varianten von „Bett ist frei“), `fehler_erledigt`, `fehler_verwerfen`, `fertig_abgenommen`

### Wann `bett_ok` falsch wird

- Automatik wird von aus auf an geschaltet
- ein fremder Job wird erkannt (Abschnitt 6)
- „Druck abbrechen“
- Kameraprüfung vor dem Start meldet belegt oder kann nicht prüfen

## 3. Kopfzeile der Karte

Reihenfolge: Name · Chip Drucker · Chip Automatik · Chip Fremder Job (nur bei Bedarf) · Chip Filament · Chip Bett/Düse · Abstand · Knopf Automatik.

**Chip Drucker** (meldet nur, was der Drucker selbst sagt; das Wort „bereit“ entfällt, weil es wie „Bett frei“ klang):

| `gcode_state` | Text | Farbe |
|---|---|---|
| IDLE, FINISH | Drucker steht | grün |
| RUNNING | Drucker druckt | grün |
| PREPARE, SLICING | Drucker bereitet vor | grün |
| PAUSE | Drucker pausiert | grün |
| FAILED | Drucker Fehler | rot |
| offline | Drucker offline | rot |

**Chip Automatik** (immer sichtbar):

- an: „Automatik an“, grün. Tooltip: „Queue-Jobs starten von selbst, sobald das Bett frei ist.“
- aus: „Automatik aus – startet keine Queue-Jobs“, gelb. Tooltip: „Ein laufender Druck läuft weiter.“

**Chip Fremder Job** (gelb, nur wenn `fremd` gesetzt ist; sichtbar in jeder Phase, auch über einem Alarmkasten):

- läuft: „Fremder Job läuft: <Name>“
- gelaufen, Bett ungeprüft: „Fremder Job war da: <Name>“

Name auf 28 Zeichen kürzen, voller Name im Tooltip.

**Knopf Automatik** (benennt die Handlung, der Chip daneben den Zustand):

- Automatik an: „Automatik ausschalten“, normaler Knopf, keine Rückfrage. Tooltip: „Nach dem laufenden Druck startet kein neuer Queue-Job. Der laufende Druck läuft weiter.“
- Automatik aus: „Automatik einschalten“, Hauptknopf. Rückfrage nur, wenn `fremd` gesetzt ist:
  „Automatik einschalten? Auf dem Drucker lief ein fremder Job (<Name>). Es startet erst etwas, wenn du das Bett frei gemeldet oder geprüft hast.“
  Sonst ohne Rückfrage. Meldung danach: „Automatik an. Vor dem nächsten Start prüft die Kamera das Bett.“

## 4. Zustände der Karte

Die Karte zeigt immer genau einen der folgenden Zustände. Geprüft wird von oben nach unten, der erste Treffer gilt.
„Zeile 1“ ist die kleine Statuszeile, „Zeile 2“ der große Titel, „Zeile 3“ die kleine Zeile darunter.

### 4.1 Alarmkästen (ersetzen den Karteninhalt)

| Phase | Überschrift | Text | Knöpfe |
|---|---|---|---|
| `belegt`, mit Job | Bett belegt – bitte abräumen | `meldung` | wie bisher: „Bett ist frei, weiter“ (Haupt), „Nochmal abschieben (erst abkühlen)“, „Nochmal prüfen“ |
| `belegt`, ohne Job | Bett nicht leer – es startet nichts | `meldung` | „Bett ist frei, weiter“ (Haupt), „Nochmal prüfen“. Kein „Nochmal abschieben“ (ohne Job ist die Höhe unbekannt) |
| `fehler`, von Alex abgebrochen | Druck abgebrochen | Jobtitel + `meldung` | wie `fehler` |
| `fehler`, sonst | Druck gestoppt | Jobtitel + `meldung` | „Bett frei, nochmal drucken“ (Haupt), „Teil ist ok, weiter“, „Verwerfen …“ |
| `raeumt`, `warte_freigabe` | unverändert | | |

„Nochmal prüfen“ im Kasten `belegt` ohne Job: Ergebnis leer → Phase `bereit`, `bett_ok` wahr, Meldung „Bett leer, es geht weiter“.
Ergebnis belegt → Kasten bleibt, Text mit dem neuen Prozentwert. Im Kasten `belegt` mit Job bleibt „Nochmal prüfen“ wie heute (nur Auskunft).

Rückfragen bleiben: „Bett ist wirklich frei (Teil abgenommen, Platte liegt richtig)?“, „Bett frei? Job kommt wieder in die Warteschlange.“,
„Teil ist doch ok und Bett frei?“, „Job verwerfen (wird nicht nochmal gedruckt)?“ mit der Folgefrage nach Resten.

### 4.2 Queue-Druck läuft (Phase `druckt` oder `pruefe`, eigener Job)

- Zeile 1: „Druckt (Queue)“, bei `gcode_state` PREPARE „Bereitet vor (Queue)“, beim Kühlen „Kühlt ab, danach abschieben“, bei `pruefe` „Prüft das Bett“
- Zeile 2: Jobtitel. Zeile 3: Projekt · Schicht x/n. Darunter Balken, Fortschritt, Restzeit, „Bett frei ca.“ wie bisher
- Ist die Automatik aus, zusätzlich Zeile 3: „Automatik aus: danach startet kein neuer Job“
- Knöpfe in dieser Reihenfolge: „⏩ Jetzt abschieben (Kühlen abbrechen)“ (nur beim Kühlen, wie bisher) · „✓ Schon abgenommen – fertig“ · „💬 Kommentar“ · **„✕ Druck abbrechen“**
- „✕ Druck abbrechen“ steht rechts außen, rote Schrift und roter Rand, kein Hauptknopf. In Phase `pruefe` wird er nicht gezeigt.

### 4.3 Job wird gestartet (`startet` gesetzt, Phase noch `bereit`)

- Zeile 1: „Startet“
- Zeile 2: „Lädt hoch: <Jobtitel>“
- Knopf: „✕ Start abbrechen“ (gleicher Stil wie „Druck abbrechen“)

### 4.4 Fremder Job läuft (`fremd.laeuft`)

- Zeile 1: „Fremder Job läuft (nicht vom Druckwart)“
- Zeile 2: Name des Jobs
- Zeile 3: „Queue-Jobs starten danach erst, wenn das Bett geprüft ist.“
- Balken, Fortschritt, Restzeit wie bei einem Druck. Das Feld „Bett frei ca.“ heißt hier „Fertig ca.“
- Keine Knöpfe. Der Druckwart bricht fremde Jobs nicht ab.

### 4.5 Fremder Job war da, Bett ungeprüft (`fremd` gesetzt, läuft nicht, Phase `bereit`)

Gelber Kasten im Karteninhalt (Stil wie „Bett frei?“), mit Kamerabild:

- Überschrift: „Bett belegt? Erst prüfen“
- Text: „Auf dem Drucker lief „<Name>“, nicht vom Druckwart gestartet. Queue-Jobs starten erst, wenn das Bett frei ist.“
- Ist die Automatik aus, zusätzlich: „Automatik ist aus.“
- Knöpfe: „Bett ist frei“ (Haupt) · „Bett jetzt prüfen (Kamera)“
- „Bett ist frei“: Rückfrage „Bett ist wirklich frei (Teil abgenommen, Platte liegt richtig)?“, Aktion `frei`.
  Meldung: Automatik an → „Bett frei gemeldet, es geht weiter“; Automatik aus → „Bett frei gemeldet. Automatik ist aus.“
- „Bett jetzt prüfen (Kamera)“: Rückfrage „Kamera prüft das Bett. Dafür fährt das Bett auf Fotohöhe. Hände raus?“, Aktion `pruefen`.
  Leer → Meldung „Bett leer (x %)“, Kasten verschwindet. Belegt → Alarmkasten 4.1 „Bett nicht leer – es startet nichts“.

### 4.6 Bereit (Phase `bereit`, nichts Fremdes, nichts läuft)

Zeile 1 und 2 nach dieser Tabelle, erster Treffer gilt. n = Zahl der automatisch druckbaren Jobs in der Warteschlange.

| Bedingung | Zeile 1 | Zeile 2 |
|---|---|---|
| Automatik aus, `bett_ok` falsch | Automatik aus | „Startet keine Queue-Jobs“ + bei n > 0 „ – n Job(s) warten“. Zeile 3: „Bett ungeprüft: beim Einschalten prüft die Kamera.“ |
| Automatik aus, `bett_ok` wahr | Automatik aus | „Startet keine Queue-Jobs“ + bei n > 0 „ – n Job(s) warten“ |
| Automatik an, `bett_ok` falsch, Job für diesen Drucker geplant | Bereit | „Kamera prüft das Bett, dann startet der nächste Druck“ |
| Automatik an, `bett_ok` falsch, kein Job | Bereit | „Nichts zu drucken“. Zeile 3: „Bett ungeprüft: vor dem nächsten Start prüft die Kamera.“ |
| `start_gleich` und Job für diesen Drucker geplant | Bereit | „Nächster Druck startet gleich“ |
| sonst | Bereit | „Nichts zu drucken“ |

Der Knopf „💬 Wie lief …?“ zum letzten Job bleibt in 4.5 und 4.6 wie bisher.

## 5. Bettprüfung vor dem automatischen Start

Die Prüfung sitzt an der einzigen Stelle, an der ein Queue-Job startet (`naechsten_starten()`), nach der Jobauswahl und vor dem Hochladen.

1. Kein passender Job → nichts tun. Es wird also nie geprüft, wenn nichts zu drucken ist.
2. `fremd` gesetzt → nicht starten, nicht prüfen. Einmal Push (normale Priorität):
   „Druckwart: fremder Job fertig – Bett prüfen“ / „„<Name>“ kam nicht vom Druckwart. Queue-Jobs starten erst nach „Bett ist frei“ oder „Bett jetzt prüfen“.“
   Der Push geht nur raus, wenn die Automatik an ist.
3. `bett_ok` wahr → starten wie bisher, ohne zusätzliche Prüfung. Der normale Queue-Betrieb ändert sich nicht.
4. `bett_ok` falsch → Kameraprüfung mit der vorhandenen Routine (`bett_pruefen`, Art `vor_start`, Referenzbilder, `dd.vergleich`):
   - leer → `bett_ok` wahr, Protokoll „Bett leer (x %): Start frei“, weiter mit dem Start
   - belegt → Phase `belegt` ohne Job, Meldung „Bett ist nicht leer (x % verändert): kein Start. Teil abnehmen, Platte gerade
     einlegen, dann „Bett ist frei“.“, Push „Druckwart: Bett nicht leer – kein Start“ mit Bild
   - kein Referenzbild → Phase `belegt` ohne Job, Meldung der Routine („Kein Referenzbild: …“), gleicher Push
   - Kamerafehler → nicht starten, Fehler ins Protokoll, beim nächsten Durchlauf erneut versuchen
5. Nach der Prüfung noch einmal kontrollieren: Automatik an, Phase `bereit`, Drucker steht, Job noch da. Sonst nicht starten.

Der Knopf „Bett jetzt prüfen“ (Wartung und Kasten 4.5) nutzt in Phase `bereit` dieselbe Prüfung mit denselben Folgen.
Arbeitet der Drucker gerade, antwortet er nur „Drucker arbeitet gerade – erst danach prüfen“. In allen anderen Phasen bleibt der Knopf reine Auskunft wie heute.

**Auslöser im Überblick** (wann vor dem Start geprüft wird): Automatik aus → an · Neustart mit altem Zustand ohne `bett_ok` ·
„Druck abbrechen“ mit anschließendem „nochmal drucken“ zählt nicht, weil Alex dabei „Bett frei“ bestätigt.

## 6. Fremde Jobs erkennen

Nur der Ablauf in Phase `bereit` schreibt `fremd`. Die Anzeige „läuft“ kommt in jeder Phase direkt aus dem Druckerstatus.

- **Läuft sichtbar:** Phase `bereit`, `gcode_state` RUNNING/PREPARE/PAUSE/SLICING, Name beginnt nicht mit `dw-` (auch leerer Name → „unbekannt“).
  Folge: `fremd = Name`, `bett_ok = false`, `fremd_ok = null`. Protokoll: „Fremder Job läuft: <Name>. Kein Queue-Start ohne Prüfung.“
- **Lief unbemerkt** (Druckwart war aus oder getrennt): Phase `bereit`, Drucker steht, `subtask_name` nicht leer, beginnt nicht mit `dw-`,
  ist ungleich `fremd_ok` und ungleich `fremd`. Folge: `fremd = Name`, `bett_ok = false`. Protokoll: „Fremder Job war da: <Name>. Bett ungeprüft.“
- Läuft in Phase `bereit` etwas mit `dw-`-Namen (Auslaufen nach „Schon abgenommen“), passiert nichts außer: nicht starten.
- `fremd` bleibt, bis `bett_ok` wahr wird (Abschnitt 2).
- In den Phasen `belegt`, `fehler`, `warte_freigabe` wird nichts gespeichert. Dort wartet der Druckwart ohnehin auf Alex, und nach dessen
  „Bett ist frei“ greift die Erkennung in Phase `bereit` sofort wieder, falls der fremde Job noch läuft.

**Der Fall vom 03.12. mit dieser Regel:** Agent schaltet die Automatik aus und startet `ht-195345`. Karte: Chip „Fremder Job läuft: ht-195345“,
Zustand 4.4. Nach dem Ende: gelber Kasten 4.5 „Bett belegt? Erst prüfen“. Alex drückt „Automatik einschalten“: Rückfrage nennt den fremden Job,
danach startet nichts, der Kasten bleibt. Erst „Bett ist frei“ oder eine Kameraprüfung mit leerem Bett gibt den Start frei.

## 7. Druck abbrechen

### 7.1 Laufender Queue-Druck (Phase `druckt`)

1. Knopf „✕ Druck abbrechen“. Rückfrage:
   „Druck „<Jobtitel>“ auf <Druckername> abbrechen? Der Drucker stoppt sofort. Der Job geht nicht verloren, du entscheidest danach.“
2. Aktion `druck_abbrechen`, in dieser Reihenfolge:
   - Kamerabild und Ereignis `alex_druck_abbrechen` ablegen
   - Resthöhe aus der Schicht merken (dieselbe Rechnung wie beim Fehlschlag), damit ein späteres Abräumen sie kennt
   - Phase `fehler` setzen, **bevor** der Stop rausgeht. In Phase `fehler` tut der Ablauf nichts, also gibt es kein automatisches Abräumen.
     Dazu `bett_ok = false`, `abbruch_bis = jetzt + 60 s`, Meldung:
     „Von dir abgebrochen. Liegt etwas auf dem Bett? Abnehmen, dann „Bett frei, nochmal drucken“ oder „Verwerfen …“. Es wird nichts automatisch abgeschoben.“
   - Stop senden über den vorhandenen Weg `Drucker.stop()` (derselbe Befehl wie bei „Schon abgenommen“ und „Jetzt abschieben“)
   - Antwort an die Seite: „Druck abgebrochen“
3. Solange `abbruch_bis` nicht abgelaufen ist und der Drucker noch einen `dw-`-Job ausführt, wiederholt der Ablauf den Stop bei jedem
   Durchlauf (alle 5 s). Grund: Kommt der Stop an, bevor der Drucker den Startbefehl angenommen hat, liefe der Druck sonst doch an.
4. Die Karte zeigt den Alarmkasten „Druck abgebrochen“ (4.1) mit den vorhandenen Folgeknöpfen:
   - „Bett frei, nochmal drucken“ → Aktion `frei`: Job zurück in die Warteschlange, `bett_ok` wahr
   - „Teil ist ok, weiter“ → `fehler_erledigt`: Job gilt als gedruckt
   - „Verwerfen …“ → Rückfrage nach Resten: ja = `abraeumen` (abkühlen, abschieben; nur auf Alex' Wunsch), nein = `fehler_verwerfen`
5. Die Automatik bleibt, wie sie war. Kein Push (Alex steht selbst am Knopf).

Ob der Kasten „Druck abgebrochen“ oder „Druck gestoppt“ heißt, entscheidet ein Feld im Zustand (siehe Abschnitt 9, `abgebrochen`),
nicht der Meldungstext.

### 7.2 Während des Hochladens (Zustand 4.3)

1. Knopf „✕ Start abbrechen“. Rückfrage: „Start von „<Jobtitel>“ abbrechen? Der Job bleibt in der Warteschlange, die Automatik geht aus.“
2. Aktion `druck_abbrechen` erkennt `startet` in Phase `bereit`: `start_abbruch = true`, Automatik aus.
3. Nach dem Hochladen prüft der Start `start_abbruch` und die Automatik. Ist eins davon gesetzt bzw. aus, sendet er keinen Startbefehl,
   der Job bleibt in `offen`. Protokoll: „Start abgebrochen: <Job> bleibt in der Warteschlange“.
4. Antwort an die Seite: „Start abgebrochen, Job bleibt in der Warteschlange. Automatik ist aus.“
5. Dasselbe gilt, wenn Alex während des Hochladens „Automatik ausschalten“ drückt.

Die Automatik geht hier aus, weil der Job sonst fünf Sekunden später wieder starten würde.

### 7.3 Fremde Jobs

Kein Abbrechen-Knopf. Der Druckwart stoppt nur, was er selbst gestartet hat.

## 8. „Nächster Druck startet gleich“

Der Satz erscheint nur, wenn `start_gleich` wahr ist **und** ein automatisch druckbarer Job diesem Drucker zugeordnet ist.
`start_gleich` rechnet das Backend: Automatik an, Phase `bereit`, `bett_ok` wahr, kein `fremd`, Drucker verbunden,
`gcode_state` IDLE/FINISH/FAILED. In allen anderen Fällen gilt die Tabelle in 4.6.

**Zeitleiste:** `frei_ab` ist zusätzlich `null`, wenn ein fremder Job war und das Bett ungeprüft ist. Der Zusatz in der Zeilenüberschrift
heißt dann „nimmt keine Queue-Jobs (Automatik aus / Bett prüfen / Alarm)“ statt „(Pause/Alarm)“.

## 9. Statusfelder für die Seite (`/api/status`, je Eintrag in `plaetze`)

Neu:

- `fremd`: `null` oder `{name, laeuft}`. `laeuft` wahr = der Drucker führt gerade einen Job ohne `dw-`-Namen aus und der Druckwart
  hat keinen eigenen Job in Phase `druckt`/`pruefe`. `laeuft` falsch = `zustand.fremd` gesetzt, `bett_ok` falsch, Phase `bereit`.
- `start_gleich`: Wahrheitswert nach Abschnitt 8.
- `zustand.bett_ok`, `zustand.startet` (dazu `startet_titel` mit dem Jobtitel), `zustand.abgebrochen` (wahr ab „Druck abbrechen“, zurückgesetzt
  beim Abschließen des Jobs; steuert die Überschrift „Druck abgebrochen“).

Unverändert genutzt: `zustand.modus`, `zustand.phase`, `zustand.job`, `zustand.meldung`, `drucker.gcode_state`, `aktuell`, `job_titel`, `frei_ab`.

Bei einem fremden laufenden Job liefert `aktuell` weiter Fortschritt und Restzeit mit `job: null`; die Seite nimmt den Namen aus `fremd.name`.

Neue Aktion: `druck_abbrechen` (mit `platz`). Geändert: `auto` (setzt `bett_ok` falsch beim Wechsel von aus), `pruefen` (in Phase `bereit` mit Folgen).

## 10. Handy (375 px)

- Kopfzeile bricht um wie bisher. Reihenfolge der Zeilen: Name + Chip Drucker · Chip Automatik (der lange Text „Automatik aus – startet keine
  Queue-Jobs“ darf als eigene Zeile stehen, Chips nicht abschneiden) · Chip Fremder Job · übrige Chips · Knopf Automatik in voller Breite als letzte Zeile.
- Knöpfe unter dem Druck stapeln sich in voller Breite, Mindesthöhe 44 px. „✕ Druck abbrechen“ steht als **letzter** Knopf mit 12 px
  Abstand nach oben, damit er nicht versehentlich neben „Schon abgenommen“ getroffen wird.
- Gelber Kasten 4.5 und alle Alarmkästen: einspaltig, Text und Knöpfe zuerst, Kamerabild darunter (wie die Alarmkästen heute).
  „Bett ist frei“ oben, „Bett jetzt prüfen (Kamera)“ darunter, beide volle Breite.
- Zeile 2 der Karte darf zweizeilig umbrechen (lange Sätze wie „Kamera prüft das Bett, dann startet der nächste Druck“), keine Auslassungspunkte.
- Kein waagerechtes Scrollen; lange Jobnamen (`ht-195345.gcode.3mf`) brechen mitten im Wort um.

## 11. README

Nach der Umsetzung im README ersetzen bzw. ergänzen:

- Abschnitt „Seite → Druckerkarte“: neue Chips und Knopf „Automatik ein-/ausschalten“ statt „⏸ Pausieren / ▶ Fortsetzen“
- neuer Absatz „Druck abbrechen“ (Abschnitt 7)
- neuer Absatz „Bettprüfung vor dem Start“ (Abschnitt 5) und „Fremde Jobs“ (Abschnitt 6)
- der Satz „Ein von Hand gestarteter Druck … startet danach erst nach ‚Bett ist frei‘“ stimmt erst mit dieser Änderung; heute startet der
  Druckwart nach einem fremden Druck sofort den nächsten Job

## 12. Offene Punkte und Risiken

- **Prüffahrt bei unbekanntem Bett:** `bett_pruefen` fährt erst X/Y zur Parkposition, dann das Bett auf Fotohöhe. Steht die Düse nach einem
  fremden Job tief über einem Teil, kann die X/Y-Fahrt es streifen. Darum prüft der Druckwart nach fremden Jobs nie von selbst (Regel 4)
  und fragt beim Knopf nach. Nach Automatik aus → an ohne fremden Job bleibt das Restrisiko wie bei jeder heutigen Prüfung.
- **Verschobene Magnetplatte:** Die Kamera erkennt sie nur, wenn sich genug Bildfläche ändert. Die Rückfrage bei „Bett ist frei“ nennt die Platte
  deshalb ausdrücklich.
- **Fehlalarm der Kamera** nach Automatik aus → an kostet einen Klick auf „Bett ist frei, weiter“. Das ist gewollt.
- **Fremde Jobs mit `dw-`-Namen** gibt es nicht; sollte ein anderes Skript so benennen, gälte es als eigen. Der Haftungstest nutzt `ht-…`.
- **Stop vor Annahme des Startbefehls** ist am Drucker nicht getestet; die Wiederholung über `abbruch_bis` fängt das ab.
- **Zustand von „oben“ beim Ausrollen:** Phase `fehler` mit dem Hohlrad-Job, Automatik aus. Nach „Bett frei, nochmal drucken“ ist `bett_ok` wahr,
  beim Einschalten der Automatik prüft die Kamera trotzdem noch einmal.

## 13. Abschieben auf Ansage („schieb weg, was da liegt“)

Anlass (03.12., oben): Phase `fehler`, Job bei 2 mm abgebrochen, auf dem Bett liegt aber das 17 mm hohe Haftungstest-Teil.
Der Druckwart kennt nur die 2 mm, lehnt wegen `min_hoehe_abbruch` ab, und keiner der drei Knöpfe passt.

### 13.1 Regeln

- **Alex' Knopf schlägt die Höhenregeln.** `min_hoehe_abbruch` (10 mm) und `min_hoehe` (5 mm) gelten nur für Entscheidungen, die der
  Druckwart allein trifft. Drückt Alex „Abschieben“, wird geschoben, egal welche Höhe bekannt ist.
- **Höhe unbekannt = von ganz oben.** Geschoben wird immer am Fuß (`schiebe_z`). Die Höhe bestimmt nur die Freifahrt zwischen den Spuren.
  Bei Abschieben auf Ansage gilt immer `hoehe_unbekannt` (neu in config, Standard 240 mm → Freifahrt bei Z 245), weil etwas Fremdes
  höher sein kann als der Job. Die Jobhöhe wird dabei nicht verwendet.
- Spuren alle 10 mm über das ganze Bett wie beim Abräumen. Dauer bei voller Freifahrt ca. 25–30 min nach dem Abkühlen.
- **Ausnahme:** Kasten „Bett belegt“ mit Job nach einem normalen Druck. Dort liegt das eigene Teil, die Jobhöhe stimmt: der vorhandene Knopf
  „Nochmal abschieben (erst abkühlen)“ bleibt unverändert.
- Flache Reste unter ca. 2 mm überfährt die Düse; das steht in der Rückfrage, geprüft wird es nicht.

### 13.2 Knöpfe

Eine Rückfrage für alle neuen Knöpfe, <Folge> je Knopf:

„Abschieben? Der Drucker wartet, bis das Bett kalt ist (28 °C), referenziert hinten und schiebt dann alles nach vorn vom Bett
(ca. 30 min). Tür offen lassen. Die Platte kann mitrutschen, flache Reste bleiben liegen. <Folge>“

| Kasten | Knöpfe in dieser Reihenfolge | Neuer Knopf: Folge-Satz in der Rückfrage |
|---|---|---|
| `fehler` mit Job („Druck gestoppt“ / „Druck abgebrochen“) | „Bett frei, nochmal drucken“ (Haupt) · **„Abschieben, dann nochmal drucken“** · „Teil ist ok, weiter“ · „Verwerfen …“ | „Danach kommt der Job wieder in die Warteschlange.“ |
| `fehler` ohne Job (Hochladen fehlgeschlagen) | wie bisher, kein neuer Knopf | – |
| `belegt` mit Job | unverändert („Nochmal abschieben (erst abkühlen)“) | – |
| `belegt` ohne Job („Bett nicht leer – es startet nichts“) | „Bett ist frei, weiter“ (Haupt) · **„Abschieben lassen“** · „Nochmal prüfen“ | „Danach prüft die Kamera, ob das Bett leer ist.“ |
| gelb, fremder Job war da („Bett belegt? Erst prüfen“) | „Bett ist frei“ (Haupt) · „Bett jetzt prüfen (Kamera)“ · **„Abschieben lassen“** · „Wie lief …?“ | „Danach prüft die Kamera, ob das Bett leer ist.“ |

„Verwerfen …“ bleibt, wie es ist; sein Zweig „Reste ja“ schiebt künftig ebenfalls mit `hoehe_unbekannt` (gleiche Lage: Alex' Ansage).

### 13.3 Ablauf

Aktion `abraeumen` mit neuem Feld `nach`: `offen` (Knopf im Kasten `fehler`) oder `frei` (Knöpfe ohne Job). Ohne `nach` wie bisher.
Die Ablehnung „Ohne Job ist die Teilhöhe unbekannt“ entfällt für `nach = frei`; erlaubt ist das in Phase `belegt` ohne Job und in Phase
`bereit` mit gesetztem `fremd`. Druckt der Drucker gerade, wird wie bisher abgelehnt.

1. `raeumen_nach = offen | frei`, `raeumen_hoehe = hoehe_unbekannt`, `abbruch_bis = null`, Phase `raeumt`, Lüfter an.
   Meldung wie bisher („warte bis das Bett 28 °C hat …“). Das Bett wird zum Kühlen **nicht** hochgefahren (Höhe unbekannt).
2. Bett ≤ 28 °C (oder 1 h um): Ist `raeumen_hoehe` gesetzt, entfällt die Grenzprüfung („zu flach“); `sicher_schieben(raeumen_hoehe, …,
   spur_abstand=10)`, also X/Y homen, Z hinten an der Stahlkante, Spuren.
3. Kameraprüfung (`bett_pruefen('abraeumen')`, Fotohöhe wie bei unbekannter Teilhöhe).
4. **Leer:** `bett_ok` wahr, `fremd` gelöscht, Phase `bereit`, `raeumen_hoehe = null`.
   - `offen`: Job zurück nach `offen/` mit Ergebnis „Druck fehlgeschlagen <Datum>, abgeschoben, wieder eingereiht“.
     Push (normal): „Druckwart: abgeräumt – Job wieder in der Warteschlange“. Bei Automatik an startet er sofort neu.
   - `frei`: kein Job. Push (normal): „Druckwart: abgeräumt, Bett ist leer“.
5. **Noch belegt oder Schiebedatei nicht ausgeführt:** Phase `belegt`, `raeumen_nach` bleibt, Push mit Bild. Text:
   „Abschieben hat nicht gereicht (x % verändert). Platte prüfen und gerade einlegen, Rest von Hand abnehmen, dann „Bett ist frei“.“
   - mit `raeumen_nach = offen`: Überschrift „Bett belegt – bitte abräumen“, Hauptknopf heißt **„Bett ist frei, nochmal drucken“**,
     daneben „Nochmal abschieben (erst abkühlen)“ (behält `offen` und `raeumen_hoehe`) und „Nochmal prüfen“.
     Aktion `frei` legt den Job dann nach `offen/` zurück, **nicht** als gedruckt ab (heute würde Phase `belegt` ihn als „gedruckt, von Hand
     abgeräumt“ ablegen). Kein Kommentar-Dialog danach.
   - mit `raeumen_nach = frei`: Kasten „Bett nicht leer – es startet nichts“ wie 4.1.

### 13.4 Platte kann mitrutschen

`schiebe_strom` 0,7 A liegt über der gemessenen Rutschgrenze der Magnetplatte (0,4–0,5 A, Haftungstest 03.12.). Entscheidung: Der Satz
„Die Platte kann mitrutschen“ steht in der Rückfrage (ein Halbsatz, kein eigener Dialog), und der Text bei „noch belegt“ nennt die Platte zuerst.
Der Strom wird hier nicht geändert; das ist Sache des Haftungstests. Eine verschobene Platte nach „leer“ erkennt die Kamera nicht sicher (Abschnitt 12).

### 13.5 Felder

- `raeumen_nach`: zusätzlich zu `erledigt` / `verworfen` die Werte `offen` (Job zurück in die Warteschlange) und `frei` (kein Job).
- `raeumen_hoehe`: Freifahrhöhe für Abschieben auf Ansage; gesetzt = Höhenregeln aus. Gelöscht in `job_abschliessen`, bei `frei` und bei „leer“.
- config: `hoehe_unbekannt` (240).
- Keine neuen Statusfelder; die Seite liest `zustand.raeumen_nach` für den Knopftext in 13.3 Punkt 5.

## 14. Kasten „Druck gestoppt / abgebrochen“ neu (ersetzt die Zeile `fehler` in 4.1 und 13.2)

Anlass: „Abschieben, dann nochmal drucken“ mischte zwei Fragen in einem Knopf. Alex las „nochmal drucken“ als „das Teil, das ich
runterschiebe“. Der Kasten trennt jetzt sichtbar: **Was liegt auf dem Bett?** (Überschrift der Gruppe) und **Was passiert mit dem Job?**
(Knopftext). Auf Knöpfen heißt es immer „Job“, nie „Teil“; „abschieben“ bezieht sich immer auf „das Bett“.

### 14.1 Kopf und Infozeilen

- Überschrift: „Druck gestoppt: <Jobtitel>“ bzw. bei `abgebrochen` „Druck abgebrochen: <Jobtitel>“. Titel bricht um, wird nicht gekürzt.
- Zeile 1 (Stand): „Gestoppt um <HH:MM> bei ca. <hoehe_rest> mm von <hoehe> mm (Schicht <x> von <n>).“
  Fehlt die Schicht oder ist sie 0: „Gestoppt um <HH:MM>, bevor die erste Schicht lag.“ Fehlt alles: Zeile weglassen.
- Zeile 2 (Grund): bei `abgebrochen` „Von dir abgebrochen.“, sonst „Drucker meldet <FAILED/IDLE>, Fehler <Code>.“
  „Job nach 10 min nicht angenommen“ behält seinen heutigen Text.
- Zeile 3 (Bett), fett eingeleitet: „**Auf dem Bett:** der angefangene Druck (ca. <hoehe_rest> mm hoch). Liegt noch etwas anderes dort?
  Der Druckwart weiß es nicht, schau aufs Kamerabild.“ Ohne Resthöhe: „**Auf dem Bett:** unbekannt, schau aufs Kamerabild.“
- Darunter wie bisher Plattenbild + 3D des Jobs, rechts das Kamerabild.

`meldung` wird in diesem Kasten nicht mehr als Fließtext gezeigt (die drei Zeilen ersetzen sie); sie bleibt für Push und Protokoll.

### 14.2 Knöpfe: zwei Gruppen, je eine kleine Gruppenüberschrift

**Gruppe A, Überschrift „Bett ist frei – ich habe abgeräumt:“**

| Knopf | Aktion | Rückfrage |
|---|---|---|
| „Job nochmal drucken“ (Haupt) | `frei` | „Bett ist wirklich frei (alles abgenommen, Platte liegt richtig)? „<Titel>“ kommt wieder in die Warteschlange.“ |
| „Job verwerfen“ | `fehler_verwerfen` | „Bett ist wirklich frei? „<Titel>“ wird verworfen und nicht nochmal gedruckt.“ |
| „Job ist fertig (Teil war ok)“ | `fehler_erledigt` | „Bett ist wirklich frei? „<Titel>“ wird als fertig gedruckt abgelegt.“ |

**Gruppe B, Überschrift „Drucker soll das Bett abschieben (erst abkühlen, ca. 30 min):“**

| Knopf | Aktion | Rückfrage |
|---|---|---|
| „Bett abschieben, Job nochmal drucken“ | `abraeumen`, `nach = offen` | gemeinsamer Text + „Danach kommt „<Titel>“ wieder in die Warteschlange.“ |
| „Bett abschieben, Job verwerfen“ | `abraeumen` ohne `nach` (→ `verworfen`) | gemeinsamer Text + „Danach wird „<Titel>“ verworfen.“ |

Gemeinsamer Text Gruppe B: „Alles abschieben, was auf dem Bett liegt? Der Drucker wartet, bis das Bett kalt ist (28 °C), und schiebt dann
alles nach vorn vom Bett (ca. 30 min). Tür offen lassen. Die Platte kann mitrutschen, flache Reste bleiben liegen.“

- Der Knopf „Verwerfen …“ mit seinen zwei Rückfragen entfällt (`fehlerVerwerfen`); seine beiden Wege sind jetzt je ein Knopf.
- „Job ist fertig“ gibt es nur in Gruppe A: ein fertiges Teil schiebt man hier nicht ungefragt vom Bett.
- Meldung nach Gruppe A: „<Titel>: wieder in der Warteschlange“ / „verworfen“ / „als fertig abgelegt“, bei Automatik aus mit Zusatz „Automatik ist aus.“

### 14.3 Ohne Job (Hochladen fehlgeschlagen)

Überschrift „Start fehlgeschlagen“, darunter `meldung`, ein Knopf „Bett ist frei, weiter“ (`frei`, Rückfrage „Bett ist frei?“).
Der Job liegt unverändert in der Warteschlange. Keine Gruppen.

### 14.4 Folgekasten, wenn das Abschieben nicht gereicht hat (Phase `belegt` mit `raeumen_nach` = `offen` oder `verworfen`)

- Überschrift: „Abschieben hat nicht gereicht: <Jobtitel>“, Text wie 13.3 Punkt 5.
- Knöpfe: „Bett ist jetzt frei – Job nochmal drucken“ bzw. „Bett ist jetzt frei – Job verwerfen“ (Haupt, `frei`) ·
  „Bett nochmal abschieben“ (`abraeumen` mit demselben `nach`, behält `raeumen_hoehe`) · „Nochmal prüfen“.

### 14.5 Neue Zustandsfelder

`stopp_schicht`, `stopp_schichten`, `stopp_um` (HH:MM), `stopp_grund` (`alex` | Druckerzustand + Fehlercode). Gesetzt an den beiden Stellen,
an denen heute `hoehe_rest` entsteht (Fehlschlag im Ablauf, `druck_abbrechen`); gelöscht in `job_abschliessen`. `hoehe_rest` und `hoehe` gibt es schon.
Fehlen die Felder (alter Zustand wie jetzt auf „oben“), zeigt Zeile 1 nur „bei ca. <hoehe_rest> mm von <hoehe> mm“ und Zeile 2 die alte `meldung`.

### 14.6 Handy

Gruppenüberschrift je eine Zeile, darunter die Knöpfe der Gruppe gestapelt in voller Breite; 16 px Abstand zwischen Gruppe A und B.

## 15. Kopf der Druckerkarte: „Auf dem Bett“ und „Job“ getrennt (ersetzt Abschnitt 14 und die Kästen `fehler` / `belegt` / Fremdjob)

Alex' Modell (verbindlich): Der Kopf jedes Druckers zeigt zwei getrennte Dinge. **Was auf dem Bett liegt** (das vorherige Teil, noch nicht
abgeschoben) mit Bett-Aktionen. **Der aktuelle Job** (läuft oder gestoppt, rot) mit Job-Aktionen. Kein Knopf mischt beides.

### 15.1 Datenmodell

`zustand.auf_bett`: Liste von Einträgen `{id, art, name, job, hoehe, seit, versuche, grund}`.

| `art` | Bedeutung | `name` (Anzeige) | `hoehe` |
|---|---|---|---|
| `eigen` | fertig gedrucktes Teil eines Queue-Jobs, liegt noch | Jobtitel | Jobhöhe |
| `rest` | Rest eines gestoppten/abgebrochenen Jobs | „Rest von <Jobtitel>“ | `hoehe_rest` |
| `fremd` | Teil eines fremden Jobs | „Fremdes Teil: <subtask_name>“ | unbekannt (`null`) |
| `unbekannt` | Bett ungeprüft oder Kamera sieht etwas ohne bekannten Grund | „Bett ungeprüft“ bzw. „Unbekanntes auf dem Bett“ | unbekannt |

**Entscheidung: `auf_bett` ersetzt `bett_ok`, `fremd`, `fremd_gemeldet`, `raeumen_nach`, `raeumen_hoehe`.** Startregel neu: Automatik an, Phase
`bereit`, Drucker steht, **`auf_bett` leer**. `fremd_ok` bleibt (kein doppeltes Melden). Die Phase `belegt` entfällt; `fehler` heißt nur noch
„Job gestoppt, wartet auf Alex' Entscheidung“. `warte_freigabe` und `raeumt` bleiben.

### 15.2 Wie Einträge aufs Bett kommen und wieder weg

Drauf:
- **Druck fertig, Kamera sieht nach dem Abschieben noch etwas:** Der Job ist als Job erledigt → sofort nach `erledigt/` mit Ergebnis
  „gedruckt <Zeit>, Teil blieb liegen“. Eintrag `eigen` mit `versuche = 1`, Phase `bereit`, Push „Teil liegt noch – Platte verschoben?“.
- **Job gestoppt** (Fehlschlag oder „Druck abbrechen“), wenn der Drucker ihn angenommen hatte und mindestens Schicht 1 lag: Eintrag `rest`.
  **Entscheidung: der Rest ist ein eigener Bett-Eintrag**, auch bei 2 mm. Nur so bleibt der Job reine Job-Entscheidung und der Start gesperrt,
  bis das Bett geklärt ist. Vor Schicht 1: kein Eintrag.
- **Fremder Job erkannt** (Abschnitt 6): Eintrag `fremd`, einer je Name.
- **Automatik aus → an** bei leerem `auf_bett`: Eintrag `unbekannt` mit `grund = "Automatik war aus"` und Kennzeichen „Kamera prüft selbst“.
  Vor dem nächsten Start prüft die Kamera: leer → Eintrag weg; belegt → Eintrag bleibt als „Unbekanntes auf dem Bett (x % verändert)“, Push.

Weg:
- Kamera sieht das Bett leer (nach Druck, nach Abschieben, Knopf „Bett prüfen“, Prüfung vor dem Start) → **alle** Einträge weg.
- Alex: „Ist weg“ am Eintrag → nur dieser Eintrag weg.
- War der Eintrag `eigen`, wird beim Entfernen das Ergebnis des erledigten Jobs ergänzt („…, von Hand abgenommen“ / „…, nachgeschoben“)
  und bei „Ist weg“ der Kommentar-Dialog geöffnet (wie heute nach „Bett ist frei, weiter“).

Unverändert: Schlägt ein Druck im Automatikbetrieb fehl und ist der Rest ≥ `min_hoehe_abbruch`, räumt der Druckwart selbst ab und verwirft den Job
bei leerem Bett (unbeaufsichtigter Betrieb). In allen anderen Fällen bleibt der Job gestoppt stehen.

### 15.3 Aktionen (Bett und Job strikt getrennt)

**Bett** (ändern nie einen Job in der Queue):
- `bett_abschieben`: schiebt das **ganze** Bett ab (ein Schub räumt alle Einträge). Phase `raeumt`, danach zurück in die Phase davor
  (`fehler`, wenn noch ein gestoppter Job wartet, sonst `bereit`). Kühlen, Schub, Kamera wie 13.3. Alex' Knopf schlägt die Höhenregeln.
  - Leer → alle Einträge weg, Push „Druckwart: abgeschoben, Bett ist leer“.
  - Noch belegt → `versuche + 1` bei allen, `bett_meldung` = „Abschieben hat nicht gereicht (x % verändert). Platte prüfen und gerade einlegen.“, Push mit Bild.
- `bett_weg` mit Eintrag-`id`: Alex hat es abgenommen.
- `pruefen`: Kamera; leer → alle Einträge weg.

**Freifahrhöhe beim Schub:** Sind alle Einträge `eigen` mit bekannter Höhe → größte Höhe. Sobald ein Eintrag `rest`, `fremd` oder `unbekannt`
dabei ist → `hoehe_unbekannt` (240). Ein gestoppter Druck ist immer verdächtig: es kann etwas anderes daruntergelegen haben (Fall 03.12.).
Dasselbe gilt für die Fotohöhe danach (höchste Stufe).

**Job** (nur in Phase `fehler`, fassen das Bett nie an):
- `job_nochmal`: Job zurück nach `offen/`, Phase `bereit`. Er startet erst, wenn `auf_bett` leer ist.
- `job_verwerfen`: Job nach `verworfen/`, Phase `bereit`.
- `job_fertig`: Job nach `erledigt/`, Phase `bereit`. Ein `rest`-Eintrag dieses Jobs wird zu `eigen` (es ist dann das fertige Teil).

Die alten Aktionen `frei`, `fehler_verwerfen`, `fehler_erledigt`, `abraeumen` entfallen auf der Seite (`frei` bleibt für `warte_freigabe`).

### 15.4 Layout des Kopfs

Unter der Chip-Zeile, links zwei Blöcke untereinander, rechts das Kamerabild (Handy: Kamerabild unter beiden Blöcken).

**Block 1, Überschrift „AUF DEM BETT“** (klein, wie die h2 der Seite)

- Leer: eine Zeile „Bett ist leer“ mit grünem Punkt, kein Knopf.
- Je Eintrag eine Zeile mit gelbem Hintergrund: links Plattenbild (nur `eigen`/`rest`), dann Name fett, darunter eine Detailzeile, rechts die Knöpfe.

| `art` | Detailzeile |
|---|---|
| `eigen` | „fertig seit <HH:MM> · <hoehe> mm hoch · Abschieben <n>× versucht“ |
| `rest` | „gestoppt <HH:MM> bei ca. <hoehe> mm“ |
| `fremd` | „nicht vom Druckwart · seit <HH:MM> · Höhe unbekannt“ |
| `unbekannt` | „<grund> · Kamera prüft vor dem nächsten Start“ bzw. „Kamera: <x> % verändert“ |

- Knöpfe je Eintrag, in dieser Reihenfolge: **„Abschieben“** (bei `versuche ≥ 1` **„Nochmal abschieben“**) · **„Ist weg (von Hand abgenommen)“**.
  Liegen mehrere Einträge, steht „Abschieben“ nur einmal unter der Liste als „Alles abschieben“.
- Unter dem Block klein: „Bett prüfen (Kamera)“ und, falls vorhanden, `bett_meldung` in Rot.
- Während des Schubs (Phase `raeumt`): statt der Knöpfe die Zeile „Schiebt ab: <meldung>“; Job-Knöpfe bleiben bedienbar.

**Block 2, Überschrift „JOB“**

- Läuft: wie heute (Titel, Balken, Zahlen, „✓ Schon abgenommen – fertig“, „💬 Kommentar“, „✕ Druck abbrechen“).
- **Gestoppt: rote Zeile** (roter Rand, roter Hintergrund wie der Alarmkasten): „Gestoppt: <Jobtitel>“, darunter
  „um <HH:MM> bei ca. <hoehe_rest> mm von <hoehe> mm (Schicht <x> von <n>) · Von dir abgebrochen“ bzw. „… · Drucker meldet <Zustand>, Fehler <Code>“.
  Knöpfe: **„Nochmal drucken“** (Haupt) · **„Job verwerfen“** · **„Job ist fertig“**. Daneben Plattenbild + 3D.
- Kein Job: Texte nach 4.6, mit neuer erster Zeile: `auf_bett` nicht leer → Zeile 1 „Wartet“, Zeile 2 „Bett ist nicht leer – es startet nichts“
  (+ „ – n Job(s) warten“).

Die roten/gelben Alarmkästen `fehler`, `belegt` und „Bett belegt? Erst prüfen“ gibt es nicht mehr; der Chip „Fremder Job läuft: …“ bleibt.

### 15.5 Rückfragen und Meldungen

| Knopf | Rückfrage | Meldung danach |
|---|---|---|
| Abschieben / Nochmal / Alles abschieben | „Alles abschieben, was auf dem Bett liegt? Der Drucker wartet, bis das Bett kalt ist (28 °C), und schiebt dann alles nach vorn (ca. 30 min bei unbekannter Höhe). Tür offen lassen. Die Platte kann mitrutschen, flache Reste bleiben liegen.“ | „Abschieben gestartet: erst abkühlen“ |
| Ist weg (von Hand abgenommen) | „„<Name>“ ist wirklich vom Bett, Platte liegt richtig?“ | „Vom Bett genommen“ + bei jetzt leerem Bett „. Bett ist leer.“ |
| Bett prüfen (Kamera) | „Kamera prüft das Bett. Dafür fährt das Bett auf Fotohöhe. Hände raus?“ | „Bett leer (x %)“ / „Kamera sieht noch etwas (x %)“ |
| Nochmal drucken | keine (ändert nur die Queue) | „<Titel>: wieder in der Warteschlange. Startet, sobald das Bett leer ist.“ |
| Job verwerfen | „„<Titel>“ verwerfen? Er wird nicht nochmal gedruckt.“ | „<Titel>: verworfen“ |
| Job ist fertig | „„<Titel>“ als fertig gedruckt ablegen?“ | „<Titel>: als fertig abgelegt“ |

### 15.6 Handy

Blöcke untereinander: „AUF DEM BETT“, „JOB“, Kamerabild. Je Eintrag: Bild + Name + Detail in einer Zeile, Knöpfe darunter gestapelt in voller
Breite (44 px). Die rote Job-Zeile ebenso. 16 px Abstand zwischen den Blöcken.

### 15.7 Migration und der Fall „oben“ heute

Fehlt `auf_bett` in `zustand.json`, wird es einmal beim Start gebaut:
- Phase `fehler` mit Job und `hoehe_rest` → Eintrag `rest` (Job bleibt gestoppt)
- Phase `belegt` mit Job → Job nach `erledigt/` („Teil blieb liegen“), Eintrag `eigen`, Phase `bereit`; `belegt` ohne Job → Eintrag `unbekannt`, Phase `bereit`
- `fremd` gesetzt → Eintrag `fremd`
- Phase `bereit` und `bett_ok` nicht wahr → Eintrag `unbekannt` (Kamera prüft selbst)
- Phase `druckt`/`pruefe`/`raeumt` → leere Liste

**oben:** Phase `fehler`, Hohlrad-Job, `hoehe_rest` 2,0 → Kopf zeigt
- AUF DEM BETT: „Rest von QV Hohlräder ohne Griff-Kragen“ · „gestoppt bei ca. 2 mm“ · [Abschieben] [Ist weg]
- JOB (rot): „Gestoppt: QV Hohlräder …“ · [Nochmal drucken] [Job verwerfen] [Job ist fertig]

Das Haftungstest-Teil kennt der Druckwart nicht. Damit Alex es sieht, beim Ausrollen **einmalig von Hand** in `zustand.json` von oben ergänzen:
Eintrag `fremd`, Name „Haftungstest-Teil (80×80, ca. 17 mm)“, Höhe unbekannt. Sicher ist der Schub auch ohne diesen Eintrag, weil ein `rest`
immer mit `hoehe_unbekannt` geschoben wird. Alex drückt dann „Alles abschieben“ und unabhängig davon „Nochmal drucken“; der Job startet, sobald die Kamera das Bett leer sieht.

### 15.8 Statusfelder

`zustand.auf_bett`, `zustand.bett_meldung`, die `stopp_*`-Felder aus 14.5 (bleiben), `start_gleich` (jetzt: Automatik an, Phase `bereit`,
`auf_bett` leer, Drucker steht, nichts wird hochgeladen). `fremd {name, laeuft}` bleibt nur für den Chip „läuft“.

## 16. Jobs in der Warteschlange zusammenlegen (03.12.2026, Konzept Fable, noch nicht gebaut)

Alex' Wunsch: Viele kleine Drucke in der Warteschlange nerven (jeder heißt Aufheizen, Kühlen, Abschieben). Er will **in der Warteschlange**
ankreuzen, welche Jobs auf eine Platte kommen, und das dort auslösen. Heute geht „Zusammen drucken“ nur für Druckplatten der Produktliste.

Grundsatz: dasselbe Muster wie in der Produktliste (Häkchen, Leiste unten, Vorschau-Dialog, Job gehalten bis „Ja, drucken“). Kein neuer
Bildschirm. Schlägt etwas fehl, ändert sich an der Warteschlange **nichts**.

### 16.1 Welche Jobs sind zusammenlegbar

Der Server liefert je offenem Job ein Feld `zus` (16.9). Die Quelle für das Zusammenlegen wird in dieser Reihenfolge gesucht:

1. `datei` ist ein Projekt-3MF mit genau einer Platte → direkt (wie heute `zusammen.py`).
2. `datei` (oder `projekt_3mf`, neues optionales Feld) ist ein Projekt oder eine geslicte `.gcode.3mf` **mit Geometrie** und mehreren
   Platten → die eine belegte Platte wird **herausgelöst** (neuer Baustein 16.8). Welche Platte: bei geslicten Dateien die mit
   `Metadata/plate_<n>.gcode`, sonst Feld `platte: <n>`, sonst die einzige belegte.
3. Sonst (reiner G-Code, STL, Datei fehlt) → nicht zusammenlegbar.

Befund 03.12.: Die FarmLoop-Jobs sind `.gcode.3mf` aus „Platte exportieren“. Sie enthalten noch `3D/3dmodel.model`, die Netze der Teile
dieser einen Platte und die Projekteinstellungen (7 Platteneinträge, 6 davon leer). Der Satz „geslicte Dateien gehen nicht“ stimmt für
sie also nur, weil `zusammen.py` heute „genau eine Platte“ verlangt. **Von Opus zu prüfen**, ob das Herauslösen daraus sauber slict; wenn
nicht, gilt für solche Jobs Weg über `projekt_3mf` (Original ins Repo kopieren).

Feste Ausschlussgründe (Job bekommt kein Häkchen):

| Grund | Text in der Zeile |
|---|---|
| keine Geometrie in der Datei | „Einzeln drucken: nur fertiger Druckcode, kein Projekt“ |
| Platte allein passt nicht vor Y 195 | „Einzeln drucken: zu groß für eine gemeinsame Platte“ |
| Teile der Platte nutzen mehr als ein Filament | „Einzeln drucken: mehrere Filamente“ |
| Datei fehlt | „Einzeln drucken: Druckdatei fehlt“ |

Kein Ausschluss: Support-Sperre (`auto: nein – Slice baut Support`), „wartet auf Bestätigung“, schon zusammengelegter Job (16.4).
Jobs in `druckt/` stehen nicht in der Warteschlange und sind damit nie wählbar.

Abhängig von der Auswahl (Häkchen bleibt, wird aber gesperrt, sobald etwas anderes gewählt ist): Material, Bett-Typ, Düse müssen gleich
sein. Das Material kommt aus der Projektdatei (Filament 1), nicht aus `auto_material`, damit es auch bei gesperrten Jobs bekannt ist.

### 16.2 Warteschlange: Anzeige

- **Häkchen** vor dem Titel jedes zusammenlegbaren Jobs (Klasse `.wahl` wie in der Produktliste, Titel ist das Label). Tooltip:
  „Anhaken: diesen Job mit anderen auf eine Platte legen“. Gewählte Zeile blau hinterlegt (wie `.platte.gewaehlt`).
- **Nicht zusammenlegbar:** kein Häkchen. Der Grund steht **nur, solange mindestens ein Job angehakt ist**, als graue Zeile unter dem
  Titel (Texte oben). Ohne Auswahl sieht die Warteschlange aus wie heute, nur mit Häkchen. So liest Alex den Grund genau dann, wenn er
  sich fragt, warum er etwas nicht ankreuzen kann.
- **Passt nicht zur Auswahl:** Häkchen grau/gesperrt, Zeile blass, darunter „Passt nicht dazu: PLA, ausgewählt ist PETG“ (bzw.
  „anderer Bett-Typ“, „andere Düse“).
- Über der Tabelle, rechts neben der Überschrift „Warteschlange“, klein und grau, nur wenn mindestens zwei Jobs zusammenlegbar sind:
  „Kleine Drucke anhaken und auf eine Platte legen“.
- Die Auswahl lebt in einer `Map` (Job → Titel, Minuten, Material) und wird beim Neuzeichnen der Tabelle wieder gesetzt. Verschwindet ein
  gewählter Job aus der Warteschlange (Drucker hat ihn gestartet), fliegt er aus der Auswahl: Meldung „<Titel> druckt inzwischen und ist
  aus der Auswahl“.

### 16.3 Leiste unten (dieselbe `#sammel`)

Eine Leiste für beide Listen. Es gibt immer nur **eine** Auswahl: Wer in der Warteschlange anhakt, hebt eine Platten-Auswahl in der
Produktliste auf und umgekehrt (kein Mischen in Version 1).

| Zustand | Zeile 1 (fett) | Zeile 2 (klein) | Hauptknopf |
|---|---|---|---|
| 1 Job | „1 Job ausgewählt“ | „Noch mindestens einen weiteren Job anhaken“ | „Zusammenlegen“, gesperrt |
| n ≥ 2 | „n Jobs ausgewählt“ | „ein Druck statt n, ca. 1 h 09 (Summe der Einzelzeiten)“, bei fehlender Zeit „ + k × Zeit noch unbekannt“ | **„Zusammenlegen“** |

Daneben wie heute „Auswahl aufheben“. Der Knopf heißt bewusst nicht „drucken“: Er baut nur den gemeinsamen Job, gedruckt wird nach der
Vorschau.

### 16.4 Ablauf beim Drücken

1. Wartedialog: „n Jobs werden auf eine Platte gelegt und geslict … (bis ca. 2 min)“.
2. Server (`jobs_zusammenlegen`, unter `start_sperre` + `git_sperre`, damit kein Drucker einen der Jobs greift):
   prüfen, dass alle Jobs noch in `offen/` liegen → Quellen bestimmen/herauslösen → `zusammenfuehren` → `dq.cmd_neu` (slicen,
   Abschiebeblock) → neuer Job **gehalten** → erst jetzt die Ausgangsjobs ablegen (16.5) → ein Commit.
3. Vorschau-Dialog des neuen Jobs öffnet sich (wie heute nach „Zusammen drucken“), mit den Hinweisen aus `zusammen.py`.
   „Ja, drucken“ gibt frei wie immer. Der Textknopf „Job verwerfen“ heißt bei einem Sammeljob **„Doch einzeln drucken“** (= Trennen, 16.6).
4. Dialog schon zu: Meldung „Gemeinsame Platte ist vorbereitet und wartet in der Warteschlange“.

Ist ein gewählter Job selbst schon ein Sammeljob, wird seine Platte normal mit verwendet; in der Buchführung zählen seine Ausgangsjobs
(flach, keine Verschachtelung); er selbst geht nach `verworfen/` mit `ergebnis: ersetzt durch <neuer Sammeljob>`.

**Der neue Job**

| Feld | Regel |
|---|---|
| `titel` | „Zusammen: A + B + C“. Je Ausgangstitel nur der Teil vor dem ersten „ (“ oder „,“ (Zeiten/Gramm/Plattennummern fallen weg). Über 90 Zeichen: „Zusammen: A + n weitere“. |
| `projekt` | gleich, wenn alle gleich, sonst `mehrere` |
| `prio` | die dringendste der Ausgangsjobs (kleinste Zahl). Nicht pauschal 1: Alex räumt hier auf, er startet nichts. |
| `angelegt` / Jobname | Datum des **ältesten** Ausgangsjobs → der Sammeljob steht dort, wo der erste gewählte Job stand. Kurzname `zusammen-<n>-jobs-<HHMM>`. |
| `aus` | neue Liste: Jobnamen der Ausgangsjobs |
| Produkt-Teile | Vereinigung aller `--teil`-Verknüpfungen der Ausgangsjobs |
| `drucker_wunsch` | übernommen, wenn alle denselben haben, sonst leer |
| `einstellungen.stuetzen` | Will ein Ausgangsjob Stützen ausdrücklich → „wie Ausgangsjobs“ (keine Support-Sperre). Sonst leer: baut der Slice Support, greift die Support-Sperre und Alex bestätigt in der Vorschau wie heute. |
| `halten` | „ja – wartet auf Bestätigung in der Vorschau“ |
| Notiz | „Im Druckwart zusammengelegt aus: <Titel 1>; <Titel 2> …“ + Hinweise aus `zusammen.py` |

### 16.5 Was mit den Ausgangsjobs passiert

**Entscheidung: Sie verlassen `offen/` und liegen in `verworfen/` mit `ergebnis: zusammengelegt in <Sammeljob>` und Feld
`zusammen_in: <Sammeljob>`.** Kein neuer Ordner. Grund: Status = Ordner ist die Regel der Queue; blieben sie in `offen/`, würde
`queue.py naechster` oder ein Chat sie ein zweites Mal drucken. Ihre Dateien in `dateien/` bleiben liegen (wandern nie).

- **Sammeljob gedruckt** (`erledigt/`): Ausgangsjobs wandern mit nach `erledigt/`, `gedruckt_am` gleich, `ergebnis: gedruckt zusammen mit
  <Sammeltitel>`. So stimmt die Historie je Teil. In der Liste „Gedruckt“ erscheint nur der Sammeljob (Jobs mit `zusammen_in` werden dort
  nicht als eigene Zeile gezeigt).
- **Sammeljob verworfen** (Knopf oder automatisch nach Fehldruck): Ausgangsjobs bleiben in `verworfen/`, `ergebnis: verworfen mit <Sammeltitel>`.
- **Sammeljob gestoppt / „Nochmal drucken“:** ändert nichts an den Ausgangsjobs.

In der Warteschlange zeigt die Zeile des Sammeljobs unter dem Titel klein: „enthält: A · B · C“ (statt „gehört zu keinem Produkt“, eine
Produktzugehörigkeit steht zusätzlich darunter).

### 16.6 Rückweg: „Trennen“

Knopf **„Trennen“** in der Zeile jedes Sammeljobs in der Warteschlange (zwischen „nach vorn“ und „verwerfen“) und als „Doch einzeln
drucken“ im Vorschau-Dialog. Server `job_trennen`: Ausgangsjobs zurück nach `offen/` (Felder `zusammen_in` und `ergebnis` leer, `auto` und
`halten` wie vorher, Produkt-Verknüpfungen zurück), Sammeljob nach `verworfen/` mit `ergebnis: getrennt`. Geht nur, solange der Sammeljob in
`offen/` liegt.

„✕ verwerfen“ am Sammeljob verwirft alles (siehe Rückfrage). Wer nur einen Job herausnehmen will: Trennen und neu anhaken.

### 16.7 Texte

| Stelle | Text |
|---|---|
| Hauptknopf Leiste | „Zusammenlegen“ |
| Wartedialog | „n Jobs werden auf eine Platte gelegt und geslict … (bis ca. 2 min)“ |
| Erfolg (Dialog zu) | „Gemeinsame Platte ist vorbereitet und wartet in der Warteschlange“ |
| Knopf Zeile | „Trennen“ (Tooltip: „wieder einzelne Jobs daraus machen“) |
| Rückfrage Trennen | „„<Titel>“ trennen? Die n Jobs stehen danach wieder einzeln in der Warteschlange.“ |
| Meldung Trennen | „Getrennt: n Jobs stehen wieder einzeln in der Warteschlange“ |
| Rückfrage verwerfen (Sammeljob) | „„<Titel>“ verwerfen? Alle n enthaltenen Jobs werden nicht gedruckt. Einzeln behalten: „Trennen“.“ |
| Passt nicht auf eine Platte | „Passt nicht auf eine Platte: <k> Teile hätten keinen Platz vor der Abschiebe-Grenze. Einen Job abwählen und nochmal.“ |
| Ein Teil zu breit | „Passt nicht: <Titel> ist zu breit für das Bett.“ |
| Material/Bett/Düse (falls doch erst am Server bemerkt) | „Nicht zusammen druckbar: <Titel A> ist PETG, <Titel B> ist PLA.“ |
| Job inzwischen gestartet/weg | „<Titel> druckt inzwischen. Auswahl prüfen und nochmal.“ |
| Herauslösen scheitert | „<Titel>: Platte lässt sich nicht aus der Datei lösen. Einzeln drucken.“ |
| Slicen scheitert | „Slicen fehlgeschlagen: <Grund>. Die Jobs stehen unverändert in der Warteschlange.“ |
| Netz | „Druckwart nicht erreichbar“ |

Alle Fehler erscheinen im Wartedialog (wie heute), die Auswahl bleibt bestehen, damit Alex nur einen Job abwählen muss. Bei jedem Fehler
gilt: nichts wurde verschoben, die halb gebaute Datei in `daten/zusammen/` wird gelöscht.

Support im gemeinsamen Slice ist kein Fehler: Der Job entsteht, die Vorschau zeigt die bestehende Support-Warnung, Alex entscheidet dort.

### 16.8 Neuer Baustein: Platte herauslösen (`bambu/dauerdruck/zusammen.py`)

`herausloesen(quelle, platte_nr, ziel)`: aus einer 3MF mit mehreren Platteneinträgen eine Projekt-3MF mit genau einer Platte machen
(nur die Objekte dieser Platte, Platteneinträge der anderen und aller G-Code/Slice-Info raus, Vorschaubilder raus). Abbruch, wenn die Platte
leer ist, Netze fehlen oder ihre Objekte nicht alle Filament 1 nutzen. Das Ergebnis geht unverändert in `zusammenfuehren`.
`zusammen.py` behält seine Regel „genau eine Platte“. Ergebnis je Datei zwischenspeichern (Cache wie `platten_cache`), damit `zus` im
Status nicht bei jedem Abruf rechnet.

### 16.9 Statusfelder und Aktionen

Je Job in `jobs`: `zus: {ok, grund, material, bett, duese}` (`grund` = Text aus 16.1, leer wenn ok) und `aus: [{job, titel}]` (nur
Sammeljobs). Aktionen: `jobs_zusammenlegen {jobs: [...]}` → wie `zusammen_vorbereiten` Rückgabe `job_info` + `meldungen` oder `{fehler}`;
`job_trennen {job}`. `queue.py`: Felder `aus`, `zusammen_in`, `projekt_3mf`, `platte` im README ergänzen.

### 16.10 Handy

- Häkchen 22 px vor dem Titel, der ganze Titel ist Tippfläche. Grund-Zeilen umbrechen unter dem Titel, nie abgeschnitten.
- Leiste wie heute am unteren Rand in voller Breite: Text oben, darunter „Zusammenlegen“ (42 px hoch, volle Breite) und „Auswahl aufheben“.
- „Trennen“ steht in der Knopfreihe der Zeile; „enthält: …“ bricht um.
- Wartedialog und Vorschau sind die bestehenden Dialoge, nichts Neues.

### 16.11 Der Stand heute (03.12.) nach diesem Konzept

| Job | Datei | Anzeige |
|---|---|---|
| FarmLoop Bett-Clips (Platte 4), 15 min, PETG | geslicte `.dauer.gcode.3mf`, Geometrie der Platte drin | Häkchen (über Herauslösen) |
| FarmLoop Schieber + Kopfabdeckung (Platte 5), 54 min, PETG | ebenso | Häkchen (über Herauslösen) |
| FarmLoop Bieger + Stopper + Füße (Platte 3), 6 h | geslicte `.gcode.3mf`, liegt diagonal über das ganze Bett | kein Häkchen: „Einzeln drucken: zu groß für eine gemeinsame Platte“ |
| Patientenblende V3 korrigiert, PLA, Support-Sperre | Projekt-3MF, eine Platte | Häkchen; sobald ein PETG-Job gewählt ist: „Passt nicht dazu: PLA, ausgewählt ist PETG“ |
| QV Hohlräder ohne Griff-Kragen, PLA | Projekt-3MF, eine Platte, liegt in `druckt/` | nicht in der Warteschlange; käme er zurück, wäre er mit der Patientenblende zusammenlegbar (beide PLA) |

Heute sinnvoll: **Bett-Clips + Schieber** → ein Druck von gut 1 h statt zwei, Titel „Zusammen: FarmLoop Bett-Clips + FarmLoop Schieber +
Kopfabdeckung P1S“, Prio 2, Projekt druckwart. Der Bieger bleibt Handarbeit in Bambu Studio. Die Patientenblende hat gerade keinen
PLA-Partner in der Warteschlange.

Falls das Herauslösen aus den geslicten FarmLoop-Dateien nicht sauber slict: `~/Downloads/FarmLoop_Stage1_XP_V5.3mf` einmal nach
`druckqueue/dateien/` kopieren und bei den beiden Jobs `projekt_3mf` + `platte: 4` bzw. `5` eintragen.

### 16.12 Offene Punkte und Risiken

- Herauslösen aus einer geslicten Datei ist ungetestet (nur Dateiinhalt geprüft). Erst Bett-Clips + Schieber als Probelauf slicen und in der Vorschau ansehen.
- Sammeljob schlägt beim Druck fehl und wird automatisch verworfen: Die Ausgangsjobs sind dann auch weg (wie heute jeder verworfene Job).
  „Trennen“ gibt es nur in der Warteschlange.
- Mischen von Produkt-Druckplatten und Warteschlangen-Jobs in einer Auswahl: bewusst nicht in Version 1.
- Die Zeit in der Leiste ist die Summe der Einzelzeiten; der echte Wert (meist kürzer) steht erst nach dem Slicen in der Vorschau.
