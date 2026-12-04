# Druckwart

Arbeitet die Druckqueue (`../druckqueue`) auf den P1S ab (seit 02.12. zwei: „oben“ .63, „unten“ .46), ohne dass Alex Jobs startet. Eingreifen muss er nur, wenn nach
dem Druck etwas auf dem Bett liegt oder ein Druck fehlschlägt: dann Push aufs Handy und roter Kasten auf der Seite.

**Lesezeichen:** https://druck.studyme.org (Zugang in `zugang.txt`, nur lokal, nicht im Repo)

## Ablauf

1. Ein Chat reiht ein: `queue.py neu …` baut dabei den Abschiebeblock ein (`bambu/dauerdruck`) und schreibt
   `auto: <datei.dauer.gcode.3mf>`, `auto_dauer_min`, `auto_material` ins Frontmatter. Geht das nicht (Teil zu weit
   hinten, mehrere Platten, Slicer-Fehler), steht `auto: nein – <Grund>` drin; der Job bleibt für Handarbeit.
2. Der Druckwart (VPS) holt die Queue alle 60 s per git. Ist das Bett frei und die Automatik an, lädt er den ersten
   automatisch druckbaren Job hoch (FTPS) und startet ihn (MQTT). Job wandert nach `druckt/`.
3. Am Druckende kühlt der Drucker 12 min und schiebt das Teil nach vorn auf den Boden (Tür offen!).
4. Kamerabild gegen `referenz.jpg`: leer → Job nach `erledigt/`, nächster Job. Belegt → einmal nachschieben, wieder
   prüfen, sonst anhalten + Push. Auf der Seite „Bett ist frei, weiter“.

**Kurz kühlen:** Teile mit Haftfläche der ersten Schicht unter 4000 mm² (`kurz_unter_flaeche`) kühlen nur 5 min und
warten nicht auf 28 °C (geschoben wird am Fuß, also zählt die Fläche, nicht die Höhe). Fläche steht beim Vorbereiten in der Meldung.

**Bettprüfung (seit 02.12. abends):** Vor dem Prüffoto fährt der Druckwart das Bett hoch (Düse hinten links geparkt):
kleinste Stufe aus `foto_stufen` (40/80/120 mm) mit mindestens Teilhöhe + 10 mm, so dass die ganze Platte im Bild ist
(bei 120 mm sah die Kamera nur den hinteren Rand). „Referenzbilder aufnehmen“ nimmt je Stufe ein Bild auf
(`referenz_z40.jpg` …); ohne sie nimmt er wie bisher 120 mm. Prüfbereich je Stufe: `bereiche`. Vergleich lichtfest:
Farbtonänderung (Reste in Farbe) oder lokal angeglichene Helligkeit (≥ `hell_ab` 4 %); vorher hatten Abendsonne und
Spiegelung bei leerem Bett 5 % ergeben → Fehlalarm, Nachschieben und Abräumen umsonst. Diff-Bild: rot = Farbe, gelb = Helligkeit.

**Bett beim Kühlen hoch (02.12.):** Bambus Endskript senkt das Bett auf Teilhöhe + 100 mm, dort erreicht kein Lüfter die Platte.
Der Abschiebeblock fährt jetzt die Düse über die Teilmitte und das Bett auf Teilhöhe + `kuehl_abstand` (10 mm), dann laufen die Lüfter.
Beim Abräumen über den Druckwart ebenso (Düse hinten geparkt). Gilt für neu vorbereitete Jobs.

**Brim aus (02.12.):** `dauerdruck.vorbereiten` slict Projekt-3MFs ohne Brim (immer, seit 04.12. ohne Schalter; auch Stütz-Verbreiterung, Raft, Skirt; `brim_pruefen` vor jedem Upload). Mehr Haftfläche
heißt: das Teil hält fester als die Magnetplatte, beim Schieben rutscht die Platte. Schon geslicte Dateien mit Brim → Warnung.

**Kein automatisches Nachschieben (02.12.):** Liegt nach dem Abschieben noch etwas auf dem Bett, ist meist die Platte mitgerutscht. Nachschieben
würde Z auf der verschobenen Platte homen und sie weiter schieben. Darum: das Teil bleibt als Eintrag „auf dem Bett“, Push
„Platte verschoben?“, Alex richtet die Platte und drückt „Ist weg“ oder „Nochmal abschieben“. Alte Logik: `"nachschieben_auto": true` in config.json.

**Kommentar je Druck (💬):** In der Druckerkarte („Wie lief …?“ zum zuletzt fertigen Job), nach „Ist weg“ bei einem fertigen Teil
(öffnet sich von selbst) und in der Liste „Fertig“ (💬 ✓ = schon kommentiert, der letzte Text ist vorausgefüllt).
Schnellwahl (sauber abgeschoben, Platte verschoben, Teil blieb liegen …) + Freitext; das Textfeld ist sofort aktiv, also einfach
hineindiktieren. 🎤 erscheint nur über https/localhost (Browser-Spracherkennung). Speichert im Job (Feld `beobachtung`, Text unten)
und in `data/kommentare.csv`, Ereignis `alex_kommentar`.

**✓ Schon abgenommen – fertig:** In der Druckerkarte, solange ein Job läuft : Alex hat das Teil schon von Hand
abgenommen. Der Druckwart beendet den Druck (Stop, kein Abschieben/Kühlen mehr), legt den Job als gedruckt ab und öffnet den Kommentar.
💬 geht auch während des Drucks.

**Start bricht ab, HMS 0300-4000 (04.12.):** viermal an einem Tag (PETG, beide Drucker), immer in der Startphase bei Düse 140 °C,
das Bett stoppte vor der Düse. Ursache: harter PETG-Faden hing gerade aus der Düsenspitze. Datei, Abtasten und Platte waren es nicht
(Test mit Bett 70 °C ohne Faden lief sauber). Seitdem: kein Bett-Abtasten vor jedem Druck (`bett_leveln` aus, gespeicherte Messung),
Bett wartet auf Z 200 statt ganz unten (`warte_z`, dort hebt der FarmLoop-Bieger die Platte).

**Haftungs-Log:** Je abgeschlossenem Job eine Zeile in `data/haftung.csv`: Haftfläche, Brim, Stützen, Höhe, Bett-°C beim Schieben,
Kühlminuten, Kamera-%, Ergebnis. Zusammen mit den Kommentaren für die Mustersuche (wann rutscht Teil, wann Platte).

**Jetzt abschieben:** Während der Drucker nach der letzten Schicht kühlt, zeigt seine Karte „⏩ Jetzt abschieben“. Der
Druckwart stoppt den Druck (Rest = nur Kühlen + Schiebeblock) und schiebt sofort mit der Abräum-Routine ab (Homen, Z an der
Stahlkante, Spuren, Kamera), ohne auf kaltes Bett zu warten. Ereignis `alex_jetzt_schieben` im Log. Danach normal weiter.

**Kühl-Log:** Ab der letzten Schicht (nicht 100 %: Kühlen + Schieben zählen in den Prozenten mit) schreibt der Druckwart alle 30 s die Betttemperatur mit. Bei FINISH wertet er aus, ob der
Drucker vor dem Schieben auf Bett ≤ 28 °C gewartet hat (`M190 S28`) oder nur die festen 12 min: Zeile im Log, Feld
`kuehlen:` im Job (erledigt/), Verlauf in `data/kuehlen.csv`.

Jobs mit anderem Material als dem eingelegten (`vt_tray`) werden übersprungen und grau angezeigt.
**Abräumen automatisch:** Schlägt ein Druck fehl (FAILED/IDLE) oder liegt nach dem Nachschieben noch etwas, räumt der
Druckwart im Automatikmodus selbst ab: alle Lüfter an, warten bis Bett ≤ 28 °C (~1 °C/min ohne Lüfter), X/Y referenzieren,
Z hinten an der Stahlkante referenzieren (nicht in der Bettmitte, dort liegen die Reste), Spuren über das ganze Bett,
Kamera prüfen. Leer → weiter (fehlgeschlagener Job wird verworfen), sonst Push. Von Hand: Knopf im roten Kasten.

**Bett und Job getrennt (03.12.2026, `KONZEPT_ZUSTAND.md` 15):** Der Zustand führt eine Liste `auf_bett`: was gerade auf
dem Bett liegt, je Eintrag `art` (`eigen` = fertiges Teil, `rest` = Rest eines gestoppten Drucks, `fremd` = nicht vom
Druckwart, `unbekannt` = Kamera/Neustart), Name, Höhe, seit, Abschiebe-Versuche. Der Job (`job`) ist davon getrennt.
- **Startregel:** Ein Queue-Job startet nur bei Automatik an, Phase `bereit`, Drucker steht und `auf_bett` leer. Einzige Ausnahme:
  ein `unbekannt`-Eintrag mit `selbst=True` (Automatik war aus, Neustart): dann prüft die Kamera vor dem Hochladen; leer → Start,
  belegt → bleibt als Eintrag stehen + Push. Ohne Job wird nie geprüft.
- **Bett-Aktionen:** `bett_abschieben` (alles abschieben; Höhe = größte bekannte Teilhöhe, sonst `hoehe_unbekannt` 240 → Z 245),
  `bett_weg` (ein Eintrag „Ist weg, von Hand abgenommen“), `pruefen` (Kamera). Abschieben klappt nicht → Einträge bleiben,
  Versuche +1, rote Zeile `bett_meldung`. Klappt es → `auf_bett` leer.
- **Job-Aktionen** (nur bei gestopptem Job, Phase `fehler`): `job_nochmal` (zurück in die Warteschlange), `job_verwerfen`,
  `job_fertig` (als gedruckt ablegen). Sie fassen das Bett nicht an.
- **Fremde Jobs:** Alles, was der Druckwart startet, heißt `dw-…`; jeder andere `subtask_name` (Bambu Studio, `ht-…` vom
  Haftungstest) ist fremd und kommt als `fremd`-Eintrag aufs Bett (Push, falls Jobs warten). Chip „Fremder Job läuft“.
- **Druck abbrechen:** „✕ Druck abbrechen“ (nur eigener Job, Phase `druckt`): Stop zuerst (60 s lang wiederholt), dann Phase
  `fehler`, der Rest kommt als `rest`-Eintrag aufs Bett. Nichts wird automatisch abgeschoben. Während des Hochladens heißt der
  Knopf „✕ Start abbrechen“: Job bleibt in der Warteschlange, Automatik geht aus.
- **Druck vom Drucker gestoppt:** Rest ≥ 10 mm und Automatik an → automatisch abräumen und verwerfen; sonst wie Abbrechen.
- Alte Zustände (`bett_ok`, `fremd`, Phase `belegt`) werden beim Start in Einträge umgewandelt; alte Aktionsnamen
  (`fehler_verwerfen`, `fehler_erledigt`, `abraeumen`) gehen weiter.

## Mehrere Drucker

- Eine gemeinsame Queue. Den nächsten automatisch druckbaren Job nimmt der Drucker, der zuerst frei ist
  (Jobauswahl unter einer Sperre, damit nicht beide denselben greifen). Im Job steht `drucker: <name> (Druckwart)`.
- `config.json`: allgemeine Werte oben, je Drucker ein Eintrag in `"drucker": [{id, name, ip, seriennummer, access_code,
  bereich, …}]`; Werte im Eintrag überschreiben die allgemeinen. Ohne Liste gilt die alte Form (ein Drucker).
- Je Drucker eigener Ordner `data/drucker/<id>/` mit `zustand.json`, `referenz.jpg`, `bilder/`; eigener Ablauf-Thread,
  eigene MQTT-Verbindung. Ereignisse tragen `drucker_id` im Ordnernamen und in `meta.json`, `kuehlen.csv` eine Spalte `drucker`.
- Neuer Drucker startet in „Bett frei?“: erst Referenzbild aufnehmen (Bett leer), dann „Bett ist frei, loslegen“.
  Drucker: LAN-only + Entwicklermodus, microSD-Karte drin.

## Seite

Reihenfolge von oben: Hinweis (falls ein Job auf Bestätigung wartet) → Druckerkarten → Zeitleiste (nur wenn etwas geplant ist) →
Warteschlange → Produkte → Fertig → Protokoll (eingeklappt, dort auch der Test-Push).

- **Druckerkarte:** Kopf mit Chips (Drucker steht/druckt/Fehler, „Automatik an“ bzw. „Automatik aus – startet keine Queue-Jobs“,
  „Fremder Job …“ nur bei Bedarf, Filament nur wenn gemeldet, Bett/Düse) und einem Knopf „Automatik einschalten/ausschalten“
  (Automatik = nur der Start neuer Queue-Jobs, ein laufender Druck läuft weiter). „Nächster Druck startet gleich“ nur, wenn das
  Backend `start_gleich` meldet. Läuft nichts, zeigt die Karte nur Status + Kamera (kein leerer Balken). Selten
  gebrauchte Knöpfe (Bett prüfen, Referenzbilder) liegen unter „Wartung“; fehlen Referenzbilder, klappt das von selbst auf.
- **Kopf der Druckerkarte, zwei Blöcke:** „AUF DEM BETT“: je Eintrag eine gelbe Zeile mit Name, Detail und „Abschieben“ /
  „Nochmal abschieben“ + „Ist weg (von Hand abgenommen)“ (bei mehreren Einträgen ein „Alles abschieben“); darunter „Bett prüfen
  (Kamera)“ und die rote Meldung; leer = grüner Punkt „Bett ist leer“; beim Abschieben „Schiebt ab: …“. „JOB“: der laufende
  Druck wie bisher, ein gestoppter Job als rote Zeile „Gestoppt: <Titel>“ mit „Nochmal drucken“, „Job verwerfen“, „Job ist fertig“.
  Kein Job und Bett nicht leer: „Wartet · Bett ist nicht leer – es startet nichts“.
- **Alarmkasten** nur noch für „Bett frei?“ (neuer Drucker/Neustart) und „Start fehlgeschlagen“.
- **Produkte:** sortiert nach Aktivität (laufende Jobs, dann Produkte mit Queue-Geschichte, fertige zuletzt und blass); Komponenten:
  in Arbeit → fehlt → unklar → fertig. Überall dieselben Wörter: „x/n gedruckt · y eingebaut · z in Arbeit (blau) · fehlen (rot) ·
  unklar (gelb)“. Aufklappbar bis zum Teil. Feste Spalten: Bild | Teil | Druckzeit | Status | Aktion (Handy: gestapelt).
  - **Status-Chip** je Teil: Klick klappt „✓ eingebaut / gedruckt / fehlt“ auf. Daneben nur der Knopf für den nächsten Schritt
    (fehlt/unklar → „gedruckt“, gedruckt → „✓ eingebaut“). Schreibt in `produkte/<produkt>.json` (`status` + `status_am`) und committet.
    Ein Klick gilt gegen ältere erledigte Jobs (siehe `../produkte/README.md`), „fehlt“ nach einem kaputten Druck wirkt also.
  - **Eine Zeile je Druckplatte** (gleiche `druckdatei` = ein Eintrag): Bild + 3D der aktuell geslicten Platte (`data/platten/`),
    Druckzeit „+ ca. 12 min Kühlen“ (Vorab-Slice ohne Abschiebeblock), Support, darunter die Teile. „druckt außerdem: …“ nennt Teile
    derselben Platte aus anderen Komponenten. Ab 3 Teilen ein Sammelknopf („alle gedruckt“ / „alle ✓ eingebaut“; Aktion
    `teil_status` mit `teile: [...]`, ein Commit).
  - **Zusammen drucken:** Häkchen im Plattenkopf (nur Platten, die nicht schon in Queue/Druck sind). Unten erscheint eine
    Leiste mit Anzahl und Summe der Einzelzeiten, ab 2 Platten „🖨 Zusammen drucken“. Aktion `zusammen_vorbereiten`
    (`teile: ['produkt/teil', …]`, je Platte ein Teil genügt): legt die Platten mit `../bambu/dauerdruck/zusammen.py` auf eine
    (Ablage `data/zusammen/`), dann wie „Drucken“: Job gehalten, Vorschau-Dialog, alle Teile aller Platten verknüpft.
    Passt es nicht auf eine Platte oder ist das Material verschieden, kommt die Meldung im Dialog.
  - **🖨 Drucken** je Platte: kräftig, wenn etwas fehlt/unklar ist; „↻ nochmal drucken“ (blass), wenn alles gedruckt ist;
    „👁 in Queue / druckt gerade“ statt Drucken, solange ein Job dieser Platte läuft (kein Duplikat).
    Legt einen Job an (slicen + Abschiebeblock), Feld `halten:` hält ihn an. Dialog: 3D-Vorschau, Dauer, Material, „Fertig
    frühestens HH:MM“, Support-Warnung, Druckerwahl mit „jetzt frei / frei ab …“. „Ja, drucken“ löscht `halten`, setzt
    `drucker_wunsch` (leer = nächster freier) und bestätigt bei Bedarf den Support (`stuetzen: Baum (in der Vorschau bestätigt)`).
    „Später“, Escape oder Klick daneben lassen ihn gehalten in der Warteschlange (Meldung + blauer Hinweis ganz oben,
    „Vorschau & drucken“), „Job verwerfen“ verwirft ihn. Auf dem Handy stehen die Knöpfe über der 3D-Ansicht.
  - **✎ Bambu Studio** an der Platte öffnet die 3MF (`produkte/dateien/…`); nach Cmd+S merkt der Vorrechner (alle 8 s) die
    Änderung, slict neu, committet die Platte, die Zeile zeigt den neuen Stand.
- **Korrigieren im Dialog:** „In Bambu Studio korrigieren“ (öffnet die Job-Kopie der Platte), dort drehen/hinlegen, Cmd+S.
  Der Dialog fragt alle 3 s nach; ist die Datei neuer als die geslicte, wird neu vorbereitet (Job bleibt gehalten), die
  3D-Ansicht lädt neu, und die Platte wird zur neuen Vorlage des Teils (`vorlage:` im Job → `produkte/dateien/…`, committet).
- **Druckzeit vorab:** Hintergrund-Thread slict jede `druckdatei` einmal (Bambu-CLI, ohne Abschiebeblock, also ~12 min
  weniger als echt), Cache `data/plattencache.json`.
- **Zeitleiste** je Drucker: laufender + wartende Jobs mit geschätzter Fertigzeit (Druckzeit + ~6 min Vorlauf + Nachlauf);
  ausgeblendet, solange nichts wartet. Über Mitternacht tragen die Marken den Wochentag.
- **Warteschlange:** „gehört zu: Produkt › Komponente › Teil“ je Job, Gründe, warum ein Job nicht automatisch läuft.
  Knöpfe beschriftet: 👁 Vorschau, ⬆ nach vorn (Prio 1), ✕ verwerfen. Handy: gestapelte Zeilen, 3D nur über „Vorschau“
  (kein WebGL je Zeile).
- **Fertig:** Uhrzeit + Drucker | Titel (+ letzter Kommentar) | Ergebnis. Gibt es eine Beobachtung von Alex, steht sie als Chip
  vorn (gelb = Problem, grün = sauber) und der automatische Ablauf klein darunter. Status liefert dafür `um`, `kommentar`, `kommentiert`.
- **Rückmeldung:** Alle Knöpfe laufen über `post()` in `seite.html`: der geklickte Knopf ist gesperrt und zeigt „…“, bis der
  Druckwart geantwortet hat; Netzfehler werden gemeldet. Escape schließt den obersten Dialog (Bild, 3D, Kommentar, Druck).
- Neben den Thumbnails die G-Code-Vorschau nach Linientyp (Außenwand, Überhang, Brücke, Oberfläche, Support grün;
  Innenwände/Füllung ausgeblendet): ziehen = drehen, Doppelklick = groß mit Legende. Daten: `/api/bahnen/<job>.json`,
  three.js vom CDN (jsdelivr).

## Betrieb (VPS, `ssh vps`)

```
/root/druckwart/            Dockerfile, start.sh, compose.yml (Kopien aus diesem Ordner), .env (Passwort-Hash, Hosts)
/root/druckwart/data/       config.json (Drucker-IP, Seriennummer, Access-Code, ntfy), zustand.json, referenz.jpg,
                            bilder/ (jedes Prüfbild), ssh/ (Deploy-Key), CAD/ (sparse Klon: druckqueue, produkte, bambu/dauerdruck, bambu/profile, druckwart; neuer Ordner, den der Druckwart braucht → `git sparse-checkout add …` dort)
cd /root/druckwart && docker compose up -d --build      # starten / nach Dockerfile-Änderung
docker compose restart druckwart                        # nach Code-Änderung (Code kommt per git pull beim Start)
docker compose logs -f druckwart
```

- Der Drucker ist nur im Heimnetz erreichbar: WireGuard-Tunnel VPS → FritzBox (`/etc/wireguard/fritzbox.conf`,
  `AllowedIPs` nur das Heimnetz, sonst kappt der Tunnel die Internetverbindung des VPS).
- P1S: LAN-only + Entwicklermodus an (sonst keine Startbefehle per MQTT), microSD-Karte drin.
- Push: ntfy-Server im selben Compose (`push.studyme.org`); auf dem Handy die ntfy-App, Server + Thema aus `zugang.txt`.
- Schreibzugriff aufs CAD-Repo: Deploy-Key `data/ssh/id_ed25519` (in GitHub unter Settings → Deploy keys, mit Schreibrecht).
  Ohne Key läuft alles, nur die Statuswechsel bleiben lokal auf dem VPS liegen.

## Sicherheit beim Schieben (Kopf nie ins Bett)

- **Abschieben in der Druckdatei** (Normalfall): Z ist seit dem Start des Drucks referenziert, die Motoren bleiben bis
  zum Ende bestromt. Schiebehöhe `schiebe_z` 1,5 mm über dem Bett, also am Fuß des Teils (kleinster Hebel).
- **Abschieben aus dem Druckwart** (Nachschieben nach FINISH, Abräumen nach Abbruch): immer erst X/Y homen, dann Z
  hinten über der Stahlkante homen (X 135, Y 253, hinter jedem Teil); Bambus normales Z-Homing in der Bettmitte würde
  auf ein liegendes Teil fahren. Erst danach runter auf `schiebe_z`.
- Freifahrhöhe zwischen den Spuren: Teilhöhe + 5 mm. Bei Abbruch: Höhe aus der Schicht beim Abbruch
  (`layer_num / total_layer_num × Teilhöhe + 2 mm`).
- Spuren: in der Druckdatei alle 20 mm über Teil ± 25 mm; beim Abräumen alle 10 mm über das ganze Bett (dünne Reste,
  Baum-Support-Äste).
- `dauerdruck.schiebe_gcode` bricht ab, wenn `schiebe_z` außerhalb 1–5 mm liegt.
- **Nach Abbruch erst ab 10 mm Resthöhe** (`min_hoehe_abbruch`, Höhe aus der Abbruchschicht; unbekannt = nicht schieben):
  früh abgebrochene Drucke sind flach und großflächig, 02.12. ging das in 3 Versuchen nicht runter. Dann Push „von Hand“.
- **Mindesthöhe 5 mm** (`min_hoehe`): flachere Teile/Reste werden nicht geschoben (nur die Düsenspitze träfe die Kante,
  Last aufs Hotend, rutscht drüber). Queue: `auto: nein – Zu flach zum Abschieben`; Abräumen: Push „bitte von Hand“.
- Ausgeführt wird das als eigene kleine Druckdatei (`dw-abschieben.gcode.3mf`, Hülle `bambu/dauerdruck/vorlage_nur_schieben.gcode.3mf`
  vom erfolgreichen Test 01.12.), hochgeladen und wie ein Druck gestartet (ohne Bettvermessung). Per MQTT `gcode_line`
  hat der P1S die lange Befehlsfolge am 02.12. nicht ausgeführt (nichts bewegt); kurze Befehle (Lüfter) gehen.

## Schiebe-Videos (03.12.2026)

Jedes Abschieben wird mitgeschnitten: Abräumen/Nachschieben aus dem Druckwart (`sicher_schieben`) und das Abschieben in der
Druckdatei (ab Bett ≤ `kuehl_temp` + 1 °C oder kurz vor Ablauf von `kuehlen_min`, bis der Druck endet). Ein Thread liest den
Kamerastream (Port 6000) mit; solange er läuft, liefert `kamerabild()` seine Bilder (keine zweite Kameraverbindung). Am Ende
macht ffmpeg daraus `data/videos/<drucker>/<Datum>_<art>.mp4` + `.json` (Job, was auf dem Bett lag, Bett °C, Dauer, Bilder/s).
Die letzten 80 je Drucker bleiben. Seite: „▶ Schiebe-Videos“ im Block „Auf dem Bett“ (Liste, Player, Tempo 1×/4×/16×);
während des Schiebens „● Video läuft“. API: `GET /api/videos?p=<id>`, `GET /api/video/<id>/<datei>.mp4` (mit Range).

## Jobs zusammenlegen (03.12.2026, KONZEPT_ZUSTAND.md 16)

In der Warteschlange hat jeder Job, der auf eine gemeinsame Platte passt, ein Häkchen (Projekt-3MF mit einer Platte, ein
Filament, nicht zu groß; Prüfung `zus_quelle` → `bambu/dauerdruck/zusammen.py` `herausloesen`/`pruefen`, gecacht). Ab dem
ersten Haken zeigen die anderen Zeilen, warum sie nicht dazu passen (Material, Bett, Düse) oder einzeln gedruckt werden.
„Zusammenlegen“ (Leiste unten) → Aktion `jobs_zusammenlegen` {jobs}: legt die Teile mit `zusammenfuehren` auf eine Platte,
slict, legt einen Sammeljob an (`halten`, Vorschau zum Bestätigen, `aus:` = Ausgangsjobs) und schiebt die Ausgangsjobs mit
`zusammen_in:` nach `verworfen/`. Wird der Sammeljob gedruckt oder verworfen, ziehen die Ausgangsjobs nach
(`ausgangsjobs_nachziehen`). „Trennen“ bzw. im Vorschau-Dialog „Doch einzeln drucken“ → `job_trennen`: Ausgangsjobs zurück
nach `offen/`, Sammeljob verworfen. Platten-Auswahl (Produkte) und Job-Auswahl schließen sich gegenseitig aus.

## Ereignis-Log (Trainingsdaten)

Jeder Schritt, der zu einer Entscheidung führt, landet als Ordner in `data/ereignisse/<Tag>/<Uhrzeit>_<drucker>_<art>/`:
Bilder (`bild.jpg` + `diff.png` bei Prüfungen, `vorher.jpg` vor jedem Schieben, `jetzt.jpg` bei Fehlschlag und bei
Alex' Knöpfen) und `meta.json` (Druckerwerte, Zustand, Schwellen, gesendeter G-Code, Kühlverlauf).
Arten: `fertig_gedruckt` (Foto bei 100 %, Teil noch auf dem Bett), `druckende`, `pruefung_*` (Entscheidung leer/belegt + Anteil), `nachschieben`, `fehlschlag`, `abraeumen`,
`alex_*` (Alex' Knopf = Beschriftung; `bezug` zeigt auf die Prüfung davor, z. B. „belegt“ gemeldet, Alex: „frei“).

