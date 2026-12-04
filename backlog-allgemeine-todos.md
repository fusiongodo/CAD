# Backlog – allgemeine To-Dos

## Repo-Architektur: Teile schnell auffindbar machen (Priorität hoch)

Problem (23.11.2026): Die Suche nach dem „Phiolenhalter“ hat viel zu lange gedauert, obwohl das Teil gut beschrieben ist (`fiolenbox/`). Ursachen:
- Top-Level voller loser Dateien (`*.3mf`, `*.gcode.3mf`, `*.fs`, Testgitter v2–v9) ohne Projektordner
- Kein Index auf Top-Level: welcher Ordner = welches Teil, Synonyme (Phiole/Fiole/Vial), aktueller Stand
- Ordnernamen nur in einer Schreibweise; Suche nach „phiol“/„vial“ findet nichts
- Build-Umgebung nicht dokumentiert: CadQuery-venv fehlt/ist unklar (`~/.cache/cadvenv` hat kein cadquery) → jedes Mal neu suchen/installieren

**Lösung**
- `README.md` auf Top-Level als Index: Projekt → Ordner, Kurzbeschreibung, Stichworte/Synonyme, aktuelle Druckdatei
- Lose Top-Level-Dateien in Projektordner (bzw. `archiv/`) verschieben
- Einheitliche Struktur je Projekt: `README.md`, `quelle/`, `druck/`
- Eine feste Python-Umgebung (z. B. `requirements.txt` + Pfad zum venv) im Top-Level-README beschreiben

## Kühlbox für Fiolen (Gefrierfach)

Isolierte Box mit Kühlakku, damit die Fiolen beim Öffnen des Gefrierfachs (und bei Abtauzyklen) nicht mit warmer Luft in Kontakt kommen.

**Konzept**
- Kühlakku-Fach im Deckel, darunter gelochter Zwischenboden (Kälte sinkt nach unten zu den Fiolen)
- Fiolen mit gutem Kontakt zum Akku, nicht schwebend entkoppelt (Luftspalt bremst den Wärmeübergang)
- Kein Wasser direkt in den Druck füllen (undicht, Eis dehnt sich ~9 % aus) – fertigen flachen Kühlakku verwenden
- Material: PETG (PLA wird in der Kälte spröde)
- Wandstärke ~2 mm reicht (Luftfilme dominieren den Wärmewiderstand, nicht die Wand)

**Vor dem Konstruieren klären**
- Maximale Außenmaße (Platz im Gefrierfach: B × T × H)
- Anzahl und Maße der Fiolen
- Maße des Kühlakkus (vorhanden oder Standardformat kaufen)

## Kamerastativ (iPhone-Stativ): Unterbein klappbar

Projekt: `~/Desktop/iPhone-Stativ` (Modell `stativ.py`, Onshape-Dokument „IPhone Stativ“). Voraussetzung: Laschenstoß-Beine (Druck 8/9) haben sich im Test bewährt.

**Konzept (Variante 1, bevorzugt)**
- Von den 2 Querschrauben am Laschenstoß wird die innere zur Gelenkachse, die äußere zum Steckbolzen
- Bolzen raus → Unterbein klappt 90° nach unten (parallel zum Mittelrohr) oder ganz hoch; Ober- und Unterbein liegen nebeneinander, kollidieren also nicht
- Enden im Überlappungsbereich um die Achse abrunden, damit beim Klappen nichts hakt
- Steckbolzen mit Öse **unverlierbar eingedruckt** (Print-in-place, Bolzen fängt sich in einer Lasche am Bein) statt Schnur, keine losen Teile
- Zum Tragen: Band/Klett um die drei eingeklappten Unterbeine, Schlaufe an einer Öse am Hauptrohr/an der Basis befestigbar

**Alternativen (falls nötig)**
- Variante 2: Zahnscheibe (Hirth) um die Achse, 1 Flügelmutter → Rast in jedem Winkel (z. B. Hang). Gelenk dafür rund auf ca. 35 mm verbreitern, sonst zu schwach
- Variante 3: oben offene Hüftfassung zum Anwinkeln am Hub – verworfen, schwächt die einzige bombenfeste Stelle

## Telefon-Agent für Claude-Sessions (angelegt 02.12.2026)

Ziel: unterwegs per echtem Anruf erreichbar sein. Ein Agent überwacht alle Claude-Code-Sessions, ruft an, wenn eine fertig ist oder eine Entscheidung braucht, Alex entscheidet verbal, der Agent leitet die Antwort an die Session weiter.

**Stand 02.12.:** Notlösung läuft: Wächter-Session mit Cron (alle 3 min) + Remote Control → Push aufs Handy, Antwort per Claude-App (Diktat), Weiterleitung per SendMessage.

**Ausbau-Idee**
- Telefonie: Twilio-Nummer (oder ElevenLabs/Vapi Voice-Agent) mit Claude als Gehirn, Realtime-STT/TTS
- Brücke Mac ↔ Telefon-Agent: kleiner Dienst auf dem Mac (Claude Agent SDK / Session-Transkripte), auf dem VPS erreichbar
- Trigger: Session wird idle oder stellt Frage → Anruf (Prio) oder SMS/Push (unwichtig)
- Im Call: Überblick „was ist offen“, Entscheidung diktieren, Agent schickt sie an die Session
- Offen: Kosten pro Minute, Sicherheit (nur Alex' Nummer, PIN), Mac muss wach bleiben (Deckel offen)

## Druckwart: Haftung und Abschieben – Platte rutscht mit (angelegt 02.12.2026, erweitert 03.12.2026)

Stichworte: Abschieben, Haftung, Druckplatte, PEI, Motorstrom, Schubkraft, Abkühlen, Entkopplungsschicht, dauerdruck, druckwart.
Grundsatz (Alex 03.12.): **Die Magnetplatte darf sich beim Abschieben nie verschieben.** Volle Kraft/Gegenknallen nur als letztes Mittel.

Problem: Laut Alex rutscht in ca. 3/4 der Fälle die ganze Magnetplatte nach vorn, das Teil bleibt drauf (auch bei Bett ≈ 31 °C).
Daten: `~/druckwart-lauf/data/haftung.csv` (je Druck Fläche, Brim, Stützen, Temperatur, Ergebnis) + `kommentare.csv` (💬 auf der Seite).
Stand 02.12.: oben 2× sauber (2864 / 7803 mm², kein Brim), unten 2× Platte mitgerutscht (Halter 9406 mm²; Blenden 6390 mm² mit Brim + Baumstützen,
gedruckt auf schon verschobener Platte). Schon umgesetzt: Brim aus, Bett beim Kühlen hoch, kein Auto-Nachschieben.

**Ideen (Alex entscheidet)**
- Andere Druckplatte für Abschiebe-Drucke: glatte PEI-/Cool-Plate oder eine Fläche mit wenig Haftung (3DQue verkauft für Bambu-Farmen
  eine „frictionless“ Bettfläche); ggf. ein Drucker mit stark haftender Platte für schwierige Teile, die anderen mit glatter.
- Platte mechanisch sichern: druckbarer Anschlag/Klemme, der die Platte gegen Schub nach vorn hält (z. B. an den hinteren Stiften oder
  seitlich unter Schiebehöhe 1,5 mm). Bei MakerWorld nur Einlege-Hilfen gefunden, keine fertige Sicherung → selbst konstruieren.
- Prüfen, ob die Platte unten richtig auf den hinteren Stiften sitzt (Referenzbild 16:14 zeigte sie schon verdreht).
- Länger/kälter kühlen: Community-Werte 20 bis 60+ min bis PLA von texturiertem PEI loslässt; Raum ist warm.

**Erweiterung 03.12. (Alex), Reihenfolge so gedacht:**

1. **Grenze messen: ab welchem Schub rutscht die Platte? (Voraussetzung für alles Weitere, kleiner Test)**
   - Gesucht: Motorstrom (oder ersatzweise Tempo/Beschleunigung), ab dem die Magnetplatte mitgeht. Diesen Wert nie erreichen.
   - Test: ein gut haftendes Teil auf die Platte, mit steigender Stufe anschieben, Kamera prüft je Stoß, ob Teil oder Platte sich bewegt
     (`dauerdruck.vergleich`). Ergebnis als Grenzwert in die Druckwart-Konfiguration.
   - Offen: Ob die P1S-Firmware Stromgrenzen per G-Code annimmt (M906/M913 o. Ä.). Sonst die Kraft über Beschleunigung (M204), Tempo
     und kurze Probestöße begrenzen. Ein festsitzendes Teil kann Schritte verlieren lassen.
2. **Gestuftes Abkühlen mit begrenztem Schub** (braucht 1)
   - z. B. auf 35 °C kühlen, mit begrenztem Schub kurz anschieben, Kamera prüfen. Bewegt sich nichts: weiter auf 30 °C, dann 25 °C,
     jeweils neu versuchen. PLA löst sich auf PEI unter ca. 35 °C deutlich leichter.
   - Erst wenn alle Stufen scheitern: letzter Versuch mit voller Kraft (Alex' „Last Resort“), sonst Pause und Meldung an Alex.
3. **Druckplatten mit verschiedener Haftung, Druckwart weist den Drucker zu**
   - Kennzahl je 3MF: Höhe zu Haftfläche, etwa Höhe / Wurzel(Haftfläche); beides steht im G-Code (`dauerdruck.haftflaeche`).
   - Hoch mit wenig Fuß: kippt beim Drucken, schiebt sich leicht ab → Platte mit hoher Haftung (z. B. glattes PEI).
   - Flach mit viel Fläche: kippt nicht, klebt beim Abschieben → Platte mit wenig Haftung (z. B. texturiertes PEI, „frictionless“).
   - Ist nur der „falsche“ Drucker frei: zu viel Haftung → länger und kälter kühlen (Stufen aus 2, bis 25 bis 30 °C).
   - Vorher Daten sammeln: Kennzahl + Ergebnis (gelöst / abgeschoben / klemmt / Platte gerutscht) je Druck in `haftung.csv`,
     Grenzwerte aus echten Daten statt geschätzt.
4. **Hardware-Lösungen recherchieren** (parallel möglich)
   - Plattensicherung gegen Schub nach vorn (siehe oben), fertige Lösungen für Druckfarmen (z. B. 3DQue), andere Plattentypen.
5. **Entkopplungsschicht im G-Code/Slicer** (andere Strategie, für flache Teile mit viel Fläche)
   - Unter das Teil einen Unterbau aus Stützmaterial mit wenig Haftung setzen, der unten klein beginnt und nach oben/außen
     auf die volle Grundfläche wächst. Das Teil hängt dann über eine schwache Zwischenschicht (Support-Abstand) am Unterbau
     und lässt sich leichter abschieben oder lösen.
   - Kandidat: Bambu „Raft“ bzw. Stützen mit `support_top_z_distance`, automatisch nur bei hoher Fläche und geringer Höhe.
     Abwägen: Mehr Material, Unterseite rauer, Unterbau bleibt ggf. auf der Platte liegen.
6. **Ausnahme vom Brim-Verbot: dicker, steifer Brim für hohe, schmale Teile** (angelegt 04.12.2026, in der nächsten Zeitlücke von selbst)
   - Seit 04.12. gilt: nie Brim (FarmLoop-Heber löst dünne Brims nicht; `ohne_brim` + `brim_pruefen` sperren jeden Brim,
     auch Stütz-Verbreiterung und Raft, damit ist auch Punkt 5 gerade gesperrt).
   - Alex: Manche Teile (sehr hoch, sehr kleine Auflage) brauchen doch einen Brim. Der muss dann mindestens 2 bis 3 mm
     dick sein, damit er steif genug ist und sich beim Hebeln/Schieben als Ganzes löst.
   - Umsetzung: Option je Job/Teil (z. B. `brim: dick`), Brim als eigene, mehrlagige Geometrie (Kragen ums Teil, 2–3 mm
     hoch) statt Bambu-Brim; `brim_pruefen` lässt nur diese ausdrücklich freigegebene Form durch.
   - Aktuell gibt es keine solchen Teile. **Alex 04.12.: In der nächsten Zeitlücke selbst angehen, ohne erneute Ansage.**
7. **Druckplatte mit Überhang auf beiden Seiten (Heber links und rechts)** (angelegt 04.12.2026)
   - Vorbild: AutoClear (Bett ganz runter, Platte hebt sich an einer Seite; Lüfter im Unterbau).
   - Heute hebt der Bieger nur eine Ecke/Seite. Problem 04.12.: Lag das Teil diagonal (links oben → rechts unten) und wurde
     links unten hochgebogen, lief die Biegung quer zur Teildiagonale, das Teil löste sich nicht.
   - Wunsch Alex: Platte steht auf beiden Seiten über, damit man von beiden Seiten hochhebeln kann (Heber je Seite oder
     wahlweise die Seite, deren Biegung zur Teilausrichtung passt).
