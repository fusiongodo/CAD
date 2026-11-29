# Scans

3D-Scans mit dem Creality CR-Scan Raptor (Blue Laser, Marker), zugeschnitten mit `zuschnitt.py` (numpy, scipy, trimesh).

```bash
python3 zuschnitt.py ~/Documents/raptor/Mesh_kuhiuh.stl ocs_3f30_scan1_oben
```

Das Skript findet die Pappe als Ebene (RANSAC) und entfernt alles bis 0,5 darüber. Es behält alle Netzstücke im Umriss des Bauteils.
Ein Stück allein reicht nicht: Das Rohr hängt im Netz nicht an der Platine. Danach vermisst es Platine, Löcher, Tüllen, Rohr und Clip.
Es schreibt `<name>.stl`, `<name>_messwerte.json` und `<name>.html` (three.js, drehbar, Netz eingebettet; Vorlage `ansicht.tpl.html`).

| Datei | Inhalt |
|---|---|
| `ocs_3f30_scan1_oben.*` | Winpower OCS 3F 3.0 (OCS hi / Mix), Scan 1 mit der Rohrseite oben, 29.11. Koordinaten wie `_ocs` in `ihht/wand.py`: x = u (ab dem Ende mit Loch E), y = −v (v ab der Tüllenkante), z über der Platinen-Rohrseite. Ergebnis siehe `development_wand.md` v3.5 |

Scan 2 (Teil umgedreht, Bauteilseite oben) folgt. Zusammenfügen in Creality Scan unter Alignment.
Danach mit demselben Skript schneiden. Achtung: Die Achsen-Automatik ist auf die Rohrseite oben ausgelegt, bei Scan 2 die Warnung zu Loch E beachten.
