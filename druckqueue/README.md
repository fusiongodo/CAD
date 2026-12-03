# Druckqueue

Was als Nächstes auf den Drucker kommt. Nur Dateien, keine Datenbank. Bedienbar per Hand, per GitHub-Connector oder mit `queue.py`.

## Aufbau

```
druckqueue/
  offen/       <job>.md    wartet, alphabetisch = Reihenfolge
  druckt/      <job>.md    liegt gerade im Drucker
  erledigt/    <job>.md    gedruckt, mit Ergebnis
  verworfen/   <job>.md    nicht mehr drucken, mit Grund
  dateien/<job>/<datei>    die Druckdatei (Kopie), wandert nie
```

- Jobname: `<prio>-<JJJJ-MM-TT>-<kurzname>`, z. B. `1-2026-11-29-steckhalter-hi-v3-6`.
- Prio: 1 = dringend, 2 = normal, 3 = irgendwann. Innerhalb einer Prio zuerst das Älteste.
- Status = Ordner der `.md`. Statuswechsel = `.md` verschieben (neu anlegen, alte löschen). Die Druckdatei bleibt in `dateien/`.
- Prio ändern = `.md` umbenennen (erste Ziffer). `dateien/` behält den alten Namen; `datei:` im Frontmatter zeigt immer auf die richtige Datei.

## Job-Datei

```markdown
---
titel: Steckhalter Hi v3.6
projekt: ihht-gasmischer
prio: 1
angelegt: 2026-11-29
datei: druckqueue/dateien/1-2026-11-29-steckhalter-hi-v3-6/development_wand_hi.3mf
quelle: fusiongodo/CAD ihht-gasmischer/druck/development_wand_hi.3mf @ c7803e2
einstellungen:
  schicht: 0.2
  waende: 4
  infill: 40 %
  stuetzen: Baum
  material: PETG
  dauer: 1 h 10
  gramm: 25
drucker:
gedruckt_am:
ergebnis:
---

Wofür das Teil ist, in 1–3 Sätzen.
```

- `datei:` Pfad im Repo (bevorzugt 3MF, sonst STL). Kann ein Chat keine Binärdatei hochladen, zeigt `datei:` auf die Quelle im Projekt-Repo.
- Unbekannte Werte leer lassen, nicht raten.
- `ergebnis:` passt / Problem: … / Folgeversion: … . Bei verworfen: `ergebnis: verworfen: <Grund>`.
- Optional, vom Druckwart genutzt: `projekt_3mf:` Projekt-3MF, aus der zusammengelegt wird (sonst `datei:`), `platte:` Plattennummer
  darin. Beim Zusammenlegen im Druckwart (KONZEPT_ZUSTAND.md 16) bekommt der Sammeljob `aus:` (kommagetrennte Ausgangsjobs) und
  jeder Ausgangsjob `zusammen_in:` (Sammeljob); die Ausgangsjobs liegen dann in `verworfen/` und folgen dem Sammeljob nach
  `erledigt/` bzw. `verworfen/`. „Trennen“ holt sie zurück nach `offen/`.

## Abläufe

- **Neuer Druck:** Datei nach `dateien/<job>/` kopieren, `offen/<job>.md` anlegen. Gehört der Druck zu einem Produkt, mit
  `queue.py neu … --teil <produkt>/<teil-id>` (mehrfach möglich) beim Teil eintragen: Stücklisten in `../produkte/` (README dort).
- **„Was drucke ich als Nächstes?“:** oberste Datei in `druckt/` (falls dort etwas liegt, das zuerst nennen), sonst erste in `offen/`. Titel, Einstellungen und Datei-Link nennen. Raw-Link: `https://raw.githubusercontent.com/fusiongodo/CAD/main/<datei>`.
- **Druck gestartet:** `offen/<job>.md` → `druckt/<job>.md`.
- **„Gedruckt“:** → `erledigt/<job>.md`, `gedruckt_am` und `ergebnis` setzen. Das Drucklog des Projekts (z. B. `ihht-gasmischer/drucklog.md`) zusätzlich nachführen.
- **Nicht mehr nötig:** → `verworfen/<job>.md` mit Grund.

Die Projekt-Repos behalten Quelle und Drucklog. Die Queue ersetzt sie nicht.

## queue.py (Komfort für Claude Code)

```
python3 druckqueue/queue.py liste
python3 druckqueue/queue.py naechster
python3 druckqueue/queue.py neu <datei> --titel "…" --projekt … --prio 2 [--kurzname …] [--quelle …] [--schicht 0.2 --waende 4 --infill "40 %" --stuetzen keine --material PETG --dauer "1 h" --gramm 20] [--notiz "…"]
python3 druckqueue/queue.py start <job>
python3 druckqueue/queue.py fertig <job> --ergebnis "passt"
python3 druckqueue/queue.py verwerfen <job> --grund "…"
```

`<job>` = beliebiger eindeutiger Teil des Jobnamens. Jede Änderung wird committet und gepusht (`--no-push` zum Testen).

**Support-Sperre:** Baut der Slice Support (`support_used`), setzt `queue.py` `auto: nein – Slice baut Support …`: meist liegen Teile falsch herum (02.12.2026: V3-Blenden standen auf den Tüllen, 5,4 h statt ~2 h). Gewollte Stützen: `--stuetzen Baum` (alles außer leer/keine/nein/aus) beim Einreihen.
