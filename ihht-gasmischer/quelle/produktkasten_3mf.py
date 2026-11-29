"""Produktkasten v1 (29.11.2026): Außenwanne des kompakten IHHT-Kastens, erst nur das äußere Teil.

Vorlage: ihht-pi CAD/produktkasten-skizzen/produkt_kasten_3d.html (zwei Etagen). Innen dieselben Bauteile wie die
Development-Wand: 2 Quetschventile mit M8-Kern (je 90 x 121 x 99 inkl. NEMA-Dummy, ihht/qv2.py), OCS hi / lo / Mix,
T-Stück, Raspberry Pi, SKR Pico, Netzteil. Leitungen innen 8 x 14.
Unten die beiden QV aufrecht nebeneinander (Achse quer, Motor nach hinten), darüber ein Zwischenboden (Innenteil, später)
mit OCS, Pi und Pico. Dafür 155 hoch statt 140 aus der Skizze (QV 99 + Montage + Boden + obere Etage).

Die Wanne legt nichts fest, was erst die Innenteile klären:
- Boden: M3-Lochraster 10 mm (Ø 3,4 durch), Schrauben von unten, Kasten steht auf Gummifüßen (≥ 4 mm).
- Wände: M3-Lochraster 20 mm (Ø 3,4 durch) für Winkel, Zwischenboden, Halter; dient auch als Lüftung.
- Anschlüsse: Fenster 30 x 30 mit 4 x Ø 3,4 im Quadrat 40 für aufgeschraubte Blenden (Blende 50 x 50, später je nach
  Anschluss: Durchführung 8 x 14, CPAP 22, O2-Tülle). 12 V als Rundloch Ø 12 (Einbaubuchse).
- 4 Ecksäulen Ø 13 über die volle Höhe mit Ø 2,6 x 16 von oben für die Deckelschrauben (M3 selbstschneidend).
- Oben innen eine 45°-Fase 6 breit: steift den Rand aus, Auflage für den Deckel, druckt ohne Stützen.
Druck: offen nach oben, 0,2, 6 Wände (Wand 2,4 voll), Boden 13 Schichten voll, Brim 5 (246 + 10 = 256), keine Stützen.

<venv>/bin/python produktkasten_3mf.py -> ../druck/produktkasten_v1.3mf
"""
import os
from ihht.bambu import write_3mf
from ihht.kasten import wanne, H

HERE = os.path.dirname(os.path.abspath(__file__))
# Maße und Geometrie seit 29.11. in ihht/kasten.py (gemeinsam mit den Innenteilen, produktkasten_innen_3mf.py)
kasten = wanne()
assert kasten.is_watertight, 'Netz offen'
assert len(kasten.split(only_watertight=False)) == 1, 'mehr als ein Körper'
ext = kasten.extents
assert ext[0] <= 246.01 and ext[1] <= 165.01 and ext[2] <= H + 0.01, ext
print('Kasten %.1f x %.1f x %.1f, Volumen %.0f cm³ (~%.0f g PLA)' % (*ext, kasten.volume / 1000, kasten.volume / 1000 * 1.24))

out = os.path.join(HERE, '..', 'druck', 'produktkasten_v1.3mf')
write_3mf([('Produktkasten v1', kasten, 128.0, 128.0)], out,
          proc=dict(layer_height='0.2', wall_loops='6', sparse_infill_density='15%', bottom_shell_layers='13',
                    top_shell_layers='5', brim_type='outer_only', brim_width='5', enable_support='0'))
