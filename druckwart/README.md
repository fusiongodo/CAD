# Druckwart

Arbeitet die Druckqueue (`../druckqueue`) auf dem P1S ab, ohne dass Alex Jobs startet. Eingreifen muss er nur, wenn nach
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

**Kühl-Log:** Ab 100 % schreibt der Druckwart alle 30 s die Betttemperatur mit. Bei FINISH wertet er aus, ob der
Drucker vor dem Schieben auf Bett ≤ 28 °C gewartet hat (`M190 S28`) oder nur die festen 12 min: Zeile im Log, Feld
`kuehlen:` im Job (erledigt/), Verlauf in `data/kuehlen.csv`.

Jobs mit anderem Material als dem eingelegten (`vt_tray`) werden übersprungen und grau angezeigt.
**Abräumen automatisch:** Schlägt ein Druck fehl (FAILED/IDLE) oder liegt nach dem Nachschieben noch etwas, räumt der
Druckwart im Automatikmodus selbst ab: alle Lüfter an, warten bis Bett ≤ 28 °C (~1 °C/min ohne Lüfter), X/Y referenzieren,
Z hinten an der Stahlkante referenzieren (nicht in der Bettmitte, dort liegen die Reste), Spuren über das ganze Bett,
Kamera prüfen. Leer → weiter (fehlgeschlagener Job wird verworfen), sonst Push. Von Hand: Knopf im roten Kasten.

Ein von Hand gestarteter Druck (Bambu Studio) wird angezeigt; der Druckwart startet danach erst nach „Bett ist frei“.

## Seite

- Laufender Druck mit Fortschritt, Restzeit, „Bett frei ca.“ und Kamerabild.
- Zeitleiste: laufender + wartende Jobs mit geschätzter Fertigzeit (Druckzeit + ~6 min Vorlauf + 15 min Kühlen/Schieben).
- Warteschlange: ⬆ = dringend (Prio 1), ✕ = verwerfen. Gründe, warum ein Job nicht automatisch läuft.
- Neben jedem Thumbnail die G-Code-Vorschau nach Linientyp (Außenwand, Überhang, Brücke, Oberfläche, Support grün;
  Innenwände/Füllung ausgeblendet): ziehen = drehen, Doppelklick = groß mit Legende. Daten: `/api/bahnen/<job>.json`,
  three.js vom CDN (jsdelivr).
- Werkzeug: Referenzbild aufnehmen (Bett leer!), Bett prüfen, Test-Push.

## Betrieb (VPS, `ssh vps`)

```
/root/druckwart/            Dockerfile, start.sh, compose.yml (Kopien aus diesem Ordner), .env (Passwort-Hash, Hosts)
/root/druckwart/data/       config.json (Drucker-IP, Seriennummer, Access-Code, ntfy), zustand.json, referenz.jpg,
                            bilder/ (jedes Prüfbild), ssh/ (Deploy-Key), CAD/ (sparse Klon: druckqueue, bambu/dauerdruck, druckwart)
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

## Ereignis-Log (Trainingsdaten)

Jeder Schritt, der zu einer Entscheidung führt, landet als Ordner in `data/ereignisse/<Tag>/<Uhrzeit>_<art>/`:
Bilder (`bild.jpg` + `diff.png` bei Prüfungen, `vorher.jpg` vor jedem Schieben, `jetzt.jpg` bei Fehlschlag und bei
Alex' Knöpfen) und `meta.json` (Druckerwerte, Zustand, Schwellen, gesendeter G-Code, Kühlverlauf).
Arten: `fertig_gedruckt` (Foto bei 100 %, Teil noch auf dem Bett), `druckende`, `pruefung_*` (Entscheidung leer/belegt + Anteil), `nachschieben`, `fehlschlag`, `abraeumen`,
`alex_*` (Alex' Knopf = Beschriftung; `bezug` zeigt auf die Prüfung davor, z. B. „belegt“ gemeldet, Alex: „frei“).

