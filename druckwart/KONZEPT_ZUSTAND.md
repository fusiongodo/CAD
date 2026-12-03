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
