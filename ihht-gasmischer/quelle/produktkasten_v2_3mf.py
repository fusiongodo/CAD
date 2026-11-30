"""Produktkasten V2: Druckdateien der Wannenhälften (02.12.2026), je eine 3MF für den P1S.

Quelle: teile/produktkasten_v2.py (dieselben Teile wie das Onshape-Feature). Boden aufs Bett, offen nach oben, keine
Stützen: Rippen senkrecht (Schrägen unten 45°), Dome und Laschen stehen auf dem Boden, Wandbohrungen waagerecht.
Wand 3,0 und Rippen 3,0 massiv aus Wandlinien (7 x 0,42), Boden 2,4 = 12 Schichten voll, Brim 5.

<venv>/bin/python produktkasten_v2_3mf.py -> ../druck/produktkasten_v2_wanne_links.3mf, ..._rechts.3mf
"""
import os
from ihht import netz
from ihht.bambu import write_3mf
from teile import produktkasten_v2 as V

HERE = os.path.dirname(os.path.abspath(__file__))
PROC = dict(layer_height='0.2', wall_loops='7', sparse_infill_density='15%', bottom_shell_layers='12',
            top_shell_layers='5', brim_type='outer_only', brim_width='5', enable_support='0')

for p in V.wanne_haelften():
    m = netz.build(p)
    assert m.is_watertight, p.name + ': Netz offen'
    assert len(m.split(only_watertight=False)) == 1, p.name + ': mehr als ein Körper'
    m.apply_translation(-(m.bounds[0] + m.bounds[1]) / 2 * [1, 1, 0] - [0, 0, m.bounds[0][2]])
    ext = m.extents
    assert ext[0] + 10 <= 256 and ext[1] + 10 <= 256, ext
    seite = 'links' if p.name.endswith('L') else 'rechts'
    out = os.path.join(HERE, '..', 'druck', 'produktkasten_v2_wanne_%s.3mf' % seite)
    write_3mf([('Wanne %s V2' % seite, m, 128.0, 128.0)], out, proc=PROC)
    print('%s: %.1f x %.1f x %.1f, %.0f cm³ (~%.0f g PLA) -> %s' % (p.name, *ext, m.volume / 1000, m.volume / 1000 * 1.24, os.path.basename(out)))
