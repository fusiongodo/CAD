# Bambu Studio: Erfahrungen und Werkzeuge

Stand: 30.11.2026, Bambu Studio 2.9 auf dem Mac, Drucker P1S (0,4er-Düse, kein AMS).
Gilt für alle Projekte, die 3MF-Dateien selbst schreiben. Vor jeder 3MF-Arbeit lesen.

## 3MF selbst schreiben

Beispiele:
- `ihht-gasmischer/quelle/ihht/bambu.py`: mehrere Objekte auf einer Platte, Einstellungen je Objekt.
- `~/Desktop/projects/ihht-retrofit/ihht-pi/CAD/f20-adapter/f20_3mf.py`: ein Objekt aus mehreren Teilen
  (Support-Blocker, Modifier), Filamentprofil aus Bambus Systemprofilen.

Vorlage für Drucker und Prozess: `ihht-gasmischer/druck/passungsraster.3mf` (P1S, strukturierte PEI-Platte).

- **Teile eines Objekts:** in `Metadata/model_settings.config` als `<part subtype="…">`:
  `normal_part`, `support_blocker`, `modifier_part`. Blocker und Modifier gehören zum Objekt und wandern beim
  Vervielfältigen mit.
- **Einstellungen eines Modifiers:** als `<metadata key="…" value="…"/>` im `<part>`, direkt nach `matrix`.
- **Prozess-Einstellungen:** in `Metadata/project_settings.config` überschreiben und jeden Schlüssel zusätzlich in
  `different_settings_to_system[0]` eintragen.
- **Filament setzen:** Systemprofil aus `/Applications/BambuStudio.app/Contents/Resources/profiles/BBL/filament/`
  laden und die `inherits`-Kette auflösen. Dann im Projekt alle Filament-Listen für den Slot überschreiben; die
  Schrittweite ist Listenlänge / Zahl der Filamente. Zuletzt `different_settings_to_system[1 + slot] = ''` setzen.
  PETG Basic für den P1S heißt `Bambu PETG Basic @BBL X1C` (ID `GFG00`). Code: `setze_filament()` in `f20_3mf.py`.
- **manifold3d `CrossSection`:** Polygone müssen gegen den Uhrzeigersinn laufen. Sonst ist der Körper leer und
  der Modifier wirkt einfach nicht, ohne Fehlermeldung.
- **Vorschaubilder** der Vorlage (`Metadata/plate*`, `top*`, `pick*`) nicht übernehmen, sie zeigen das falsche Teil.

## Überhänge als parallele Linien (Alex' Vorgabe)

Bambu druckt die erste Schicht eines flachen Überhangs auf eine von zwei schlechten Arten:
- als Wandschleifen entlang der Kante, die komplett in der Luft hängen;
- als kurze Brückenstücke neben konzentrischer Füllung.

Gewünscht sind parallele Linien quer zur Überhangkante. Jede Linie beginnt auf der gestützten Fläche, liegt dort
möglichst lang auf und ragt nur am Ende frei. Die Geometrie bleibt dabei unverändert; Funktionsflächen wie
Rastflächen werden nicht angeschrägt.

**Lösung:** ein Modifier, der genau diese eine Schicht abdeckt (Unterkante auf der Schichtgrenze, Höhe = eine
Schichthöhe), mit diesen Einstellungen:

| Schlüssel | Wert | Warum |
|---|---|---|
| `wall_loops` | 0 | keine Schleifen entlang der Kante |
| `embedding_wall_into_infill` | 0 | sonst ersetzt Bambu die Wände durch konzentrische Füllschleifen |
| `top_shell_layers`, `bottom_shell_layers` | 0 | sonst wird der Überhang eine Brücke mit eigener Richtung |
| `sparse_infill_density` | 100% | geschlossene Schicht (Linienabstand 0,42 mm) |
| `sparse_infill_pattern` | zig-zag | parallele Linien |
| `infill_direction` | siehe unten | Richtung quer zur Kante |

- **Richtung:** Zickzack dreht sich je Schicht um 90°. Für den gewünschten Winkel w gilt:
  `infill_direction = (w − 90 · (Schichtindex mod 2)) mod 180`, mit Schichtindex = round(z_unterkante / Schichthöhe).
- **Nicht wirksam:** `bridge_angle` allein (der Rest bleibt konzentrisch), `internal_solid_infill_pattern`,
  `detect_narrow_internal_solid_infill`.
- **Runde Überhänge** (Krempe um einen Ring): Tortenstück-Modifier mit je eigener Richtung, z. B. 12 Stück
  (Linien höchstens 15° neben radial). 24 Stück machten das Slicen 60-mal langsamer (90 s statt 1,4 s) und
  blockierten die Oberfläche.
- **Die Richtung ist absolut.** Beim automatischen Anordnen das Drehen ausschalten.

## Kein Brim, nie (Alex 04.12.2026)

Brim haftet flach am Bett; der FarmLoop-Heber (Platte seitlich hochbiegen) löst ihn nicht. Teile ohne Brim fielen beim
Test sofort ab, Teile mit Brim nicht. Dazu zählt auch die automatische Verbreiterung der ersten Support-Lage
(`raft_first_layer_expansion = -1`): sie legt unter jeden Baumstützen-Fuß einen Brim-Kragen.

- `dauerdruck.ohne_brim` setzt vor jedem Slicen `brim_type = no_brim`, `brim_width = 0`, `raft_first_layer_expansion = 0`
  (global und je Objekt). `vorbereiten` macht das immer.
- `dauerdruck.brim_pruefen(datei)` prüft jede fertige Druckdatei (Brim-/Skirt-Bahnen, Brim-Einstellungen, verbreiterte
  Support-Lage). `vorbereiten` bricht bei einem Fund ab, `queue.py` setzt `auto: nein – Brim im G-Code`, der Druckwart lädt
  so eine Datei nie hoch.
- Fertig geslicte Fremd-Dateien (MakerWorld-.gcode.3mf) nicht direkt nehmen: Projekt-3MF durch `ohne_brim`, dann slicen.

## Stützen

- `support_threshold_angle`: Flächen, die flacher als dieser Winkel sind, bekommen Stütze. Ein kleinerer Wert
  bedeutet weniger Stütze.
- Dünne oder federnde Teile (Bänder, Clips) nie stützen, sondern mit Support-Blockern freihalten. Beim Entfernen
  der Stütze brechen sie (F20-Ring R4/R5 in PLA).
- Eine PETG-Kontaktschicht unter PLA braucht ein AMS. Alex hat keins.
- **Support kommt trotz `enable_support = 0` in der 3MF**, wenn Bambu Studio beim Öffnen das eigene Prozessprofil
  statt der Projekteinstellungen nimmt (Wanne links V2, 01.12.2026: dichte Baumstützen unter einer 1,9 hohen Lasche,
  kaum zu entfernen). Beim Öffnen die Projekteinstellungen laden und vor dem Druck prüfen, dass Stützen aus sind.
- Wenn Stützen nötig sind, aber zu dicht: `tree_support_branch_distance` 5 → 10, `support_top_z_distance` 0,2 → 0,3,
  `support_interface_spacing` 0 → 0,5 (halb so dichte Kontaktschicht).

## Material

- Federnde Teile in PETG drucken. PLA ist spröde und bricht nach wenigen Biegungen.
- PETG auf der strukturierten PEI-Platte drucken, auf glatten Platten klebt es zu fest.

## Prüfen ohne Oberfläche

```
/Applications/BambuStudio.app/Contents/MacOS/BambuStudio --slice 0 --outputdir <ordner> <datei.3mf>
```

Das liefert `plate_1.gcode` und `result.json` in etwa 1–2 s. Hilfreiche Markierungen im G-Code: `; Z_HEIGHT:`,
`; FEATURE:`, `; LINE_WIDTH:`. Bambu fasst Kurven zu Bögen zusammen (`G2`/`G3` mit `I`/`J`).

```
python3 gcode_schicht.py <datei.3mf> --z 15.0,19.6 [--fenster x0,y0,x1,y1] [--svg bahnen.svg]
```

Das Skript slict die 3MF und gibt je Schicht und Linientyp Länge und Hauptrichtung aus. Mit `--svg` zeichnet es
die Bahnen. Es braucht keine Zusatzpakete. Z ist die Schicht-Oberkante wie in Bambus Vorschau (Schicht 75 = Z 15,0).

## Dauerdruck (Teile automatisch abschieben)

`dauerdruck/`: slicen, Anfangslinie ersetzen, nach dem Druck abkühlen und Teil vom Bett schieben, Bett per Kamera prüfen,
nächster Druck. Einrichtung und Test: `dauerdruck/README.md`.

**Standard seit 01.12.2026:** Jede Druckdatei läuft durch `dauerdruck.py vorbereiten`; an Alex geht die reine
`.dauer.gcode` mit dem Hinweis „Tür offen lassen“. Teile fallen auf den Boden, keine Wanne.

## Aufstellung des P1S

Der Drucker steht im IKEA IVAR auf der untersten Ebene. Er schwingt als Ganzes mit, das ist unkritisch. Kritisch
ist nur, wenn ein Fuß abhebt und klappert.
- Zusatzgewicht (Hantelscheiben) muss starr mit dem Brett verbunden sein; lose hängende Gewichte pendeln.
- Nach jedem Umstellen die Schwingungskompensation kalibrieren lassen.
