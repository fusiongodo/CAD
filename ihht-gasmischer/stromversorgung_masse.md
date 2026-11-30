# Stromversorgung – Hüllmaße für das Chassis

Stand 30.11.2026 (Kopie aus ihht-pi `CAD/stromversorgung_masse.md`; Änderungen bitte in beiden Repos). Für den CAD-Agenten: Jedes Teil ist ein einfacher Körper (Quader oder Zylinder) plus Freiraum für Kabel/Stecker.
Maschinenlesbar: [stromversorgung_masse.json](stromversorgung_masse.json). Teile und Bezugsquellen: [ihht-pi Materialliste/stromversorgung.md](https://github.com/fusiongodo/ihht-pi/blob/main/Materialliste/stromversorgung.md).

Alle Maße in mm. **Offiziell** = Datenblatt/Shop. **Schätzung** = typischer Wert für diese Bauform → nach Lieferung nachmessen und hier eintragen. Schätzwerte im CAD als Parameter anlegen, nicht fest verbauen.

Nicht im Gehäuse: das 12-V-Netzteil (steckt außen in der Wand, nur Kabel zur Buchse).

Pro Gerät: 1 × Buchse, 1 × Step-down, 2 × WAGO.

## 1. DC-Einbaubuchse 5,5 × 2,5 mm (goobay 11639, Metall, Lötfahnen)

Zwei koaxiale Zylinder, Achse senkrecht zur Gehäusewand. Die Wand liegt dazwischen.

| Teil | Ø | Länge | Status |
|---|---|---|---|
| Außenteil: Bund vor der Wand | 11 | 2,5 | Schätzung |
| Innenteil: Gewinde + Körper + Lötfahnen hinter der Wand | 8 (Gewinde ~M8) | 20 | Schätzung |
| Mutter innen (Sechskant, als Zylinder) | 12 | 2 | Schätzung |
| Bohrung in der Wand | 8,2 | – | Schätzung (Parameter) |
| Wandstärke an der Buchse | max. 4 | – | Schätzung (Gewinde muss für die Mutter reichen) |

Freiraum:
- **Innen** hinter der Wand: Zylinder Ø 18 × 30 (Lötstellen, 2 starre Adern 1,5 mm² biegen ab).
- **Außen** vor der Wand: Zylinder Ø 14 × 45 (Hohlstecker mit Knickschutz).
- Innen um die Buchse herum Ø 14 frei lassen, damit man die Mutter mit einem Schlüssel/einer Zange anziehen kann.

## 2. Step-down 12 V → 5 V / 8 A (Berrybase REG5V8A, 4 × USB-A)

Quader.

| Parameter | Wert | Status |
|---|---|---|
| L × B × H | 53 × 39 × 21 | offiziell (Berrybase) |
| Befestigungslöcher | unbekannt | nachmessen; bis dahin Wanne mit ~1 mm Spiel + Kabelbinder-Schlitze |
| Eingang | Schraubklemme oder DC-Buchse 5,5 × 2,1 | offiziell |
| Ausgang | 4 × USB-A + Schraubklemme | offiziell |

Freiraum:
- Vor der USB-Seite: 40 (USB-A-Stecker + Kabel, nur 1 Port belegt fürs 7"-Display; bei 5"-DSI-Displays bleibt der Port frei).
- Vor den Schraubklemmen: 15 (starre Adern biegen) + Zugang für einen kleinen Schraubendreher von oben.
- Über dem Modul: 5 Luft (wird bei 2 A warm).
- Welche Seite USB und welche Seite Schraubklemmen hat: nach Lieferung prüfen.

## 3. WAGO 2273-203 (Steckklemme, 3 Leiter, nur starrer Draht 0,5–2,5 mm²)

Quader.

| Parameter | Wert | Status |
|---|---|---|
| B × H × T | 14 × 5,8 × 16,7 | offiziell (WAGO-Datenblatt) |
| Leitereinführung | alle 3 Leiter von einer Stirnseite (14 × 5,8), Einführrichtung entlang T | offiziell (seitliche Verdrahtung) |

Freiraum: vor der Einführseite 15 (starre Adern). 2 Stück nebeneinander mit 2 Abstand → zusammen 30 × 5,8 × 16,7. Halter: einfache Tasche oder Kabelbinder; die Klemmen dürfen auch lose im Kabelkanal liegen.

## Leitungen

- 12 V intern: Adern aus Netzkabel, 1,5 mm², starr, Außen-Ø ca. 3 (braun = +12 V, blau = Minus). Biegeradius ≥ 10.
- 5 V zum Pi: 2 × Dupont-Kabel (female) von der Step-down-Schraubklemme zu GPIO Pin 2 (5 V) und Pin 6 (GND).
