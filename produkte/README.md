# Produkte (Stücklisten der Druckteile)

Welche gedruckten Teile zu welchem Produkt gehören und wie weit sie sind. Der Druckwart zeigt das im Bereich „Produkte“.

Eine Datei je Produkt: `produkte/<produkt-id>.json`. Produkt › Komponenten › Teile. Nur Druckteile; Kaufteile
(Schrauben, Bürkle, Motoren, Lager) nur, wenn sie zum Verständnis nötig sind, dann mit `"kauf": true` (zählen nicht mit).

```json
{
  "id": "ihht-gasmischer",
  "name": "IHHT-Gasmischer",
  "stand": "2026-12-02",
  "notiz": "Ein Satz, was das Produkt ist.",
  "komponenten": [
    {
      "id": "chassis",
      "name": "Chassis (Produktkasten)",
      "notiz": "",
      "teile": [
        {
          "id": "wanne-links",
          "name": "Wanne links",
          "anzahl": 1,
          "version": "V2",
          "quelle": "ihht-gasmischer/quelle/teile/produktkasten_v2.py p2WanneL",
          "jobs": ["2026-11-30-pk-v2-wanne-links"],
          "status": "eingebaut",
          "druckdatei": "produkte/dateien/ihht-gasmischer/pk_v2_wannen.3mf",
          "notiz": ""
        }
      ]
    }
  ]
}
```

- `jobs`: Queue-Jobs, die dieses Teil drucken, **ohne Prio-Ziffer** (Job `2-2026-11-30-pk-v2-wanne-links` → `2026-11-30-pk-v2-wanne-links`).
  Ein Job darf mehrere Teile drucken (eine Platte), dann steht er bei jedem dieser Teile.
- `status` (von Hand): `fehlt` | `gedruckt` | `eingebaut` | `?` (unklar, Alex klärt auf der Seite) | `entfällt`.
- **Angezeigter Status** = der höhere aus `status` und dem Stand der Jobs:
  fehlt < in Queue (Job in `offen/`) < druckt (`druckt/`) < gedruckt (`erledigt/`) < eingebaut.
  Verworfene Jobs zählen nicht. `?` bleibt `?` (Anzeige „unklar“), solange kein Job etwas Höheres sagt. `entfällt` zählt nicht mit.
- **Klick schlägt ältere Jobs:** Setzt Alex den Status auf der Seite, schreibt der Druckwart `status_am` („JJJJ-MM-TT HH:MM“) dazu.
  Erledigte Jobs, die davor fertig wurden (`gedruckt_am` + `fertig_um`), zählen dann nicht mehr. So bleibt „fehlt“ nach einem
  kaputten Druck „fehlt“, bis ein neuer Job läuft (Queue/druckt zählen immer) oder später fertig wird. Ohne `status_am`
  (von Hand in die JSON geschrieben) gilt die alte Regel „höherer gewinnt“.
- Auf der Seite setzt Alex `eingebaut`, `gedruckt`, `fehlt` per Klick auf den Status-Chip (oder den Knopf für den nächsten
  Schritt, bei Platten ab 3 Teilen auch für alle auf einmal); der Druckwart schreibt es hier hinein und committet.
- Zählung überall gleich: „fehlen“ (rot) = `fehlt`, „unklar“ (gelb) = `?`, „in Arbeit“ = in Queue/druckt.
- `druckdatei` (optional): Druckplatte im Repo, die dieses Teil enthält (3MF mit Projekteinstellungen, ungeslict oder
  geslict). Liegt unter `produkte/dateien/<produkt>/`. Ohne `druckdatei` nimmt der Druckwart die Datei des letzten Jobs.
  Knopf „Drucken“ im Druckwart: Job anlegen (slicen + Abschiebeblock), 3D-Vorschau, erst nach „Ja, drucken“ startet er.
- `platte_mal` (optional, auf Produktebene): `{"<druckdatei>": 2}` für Platten, die für das Produkt mehrfach gedruckt
  werden müssen (z. B. eine Rahmen-Platte je Quetschventil). Zählt nur für die Gesamtsumme.
- **Gesamt** (Druckwart, unter dem Produktnamen): Druckzeit und Masse aller Druckplatten des Produkts (je einmal bzw.
  `platte_mal` mal, ohne Kauf- und entfallene Teile, ohne Kühlen). Werte aus dem Platten-Cache (Hintergrund-Slicen);
  noch nicht geslicte Platten und Teile ohne Druckdatei stehen in Klammern dahinter.
- Neuer Queue-Job für ein Teil: `queue.py neu … --teil <produkt-id>/<teil-id>` (mehrfach möglich) trägt den Job beim Teil ein.
  Ohne `--teil` steht der Job in der Warteschlange als „gehört zu: ?“.
