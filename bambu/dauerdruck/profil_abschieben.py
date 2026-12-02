"""Abschiebe-Block als Bambu-Studio-Makro für den Machine end G-code (Teilmaße aus Slicer-Variablen)."""
def block(kuehlen_min=12, kuehl_temp=28, kopf_vorn=40, y_start_max=240, schiebe_z=1.5, schiebe_f=1200, spur=20, rand=5,
          strom=0.7, min_hoehe=5):
    ys = 'first_layer_print_max[1] + %d' % (kopf_vorn + 5)
    zf = 'max_layer_z + 5'
    g = ['; ===== dauerdruck: abkühlen + abschieben (CAD/bambu/dauerdruck, Profil P1S Abschieben) =====',
         '{if first_layer_print_max[1] + %d <= %d and max_layer_z >= %d}' % (kopf_vorn + 5, y_start_max, min_hoehe),
         'M400', 'M17 X1.2 Y1.2 Z0.75 ; Motorstrom wieder Standard', 'M104 S0', 'M140 S0', 'G90',
         'M106 P1 S255', 'M106 P2 S255', 'M106 P3 S255']
    g += ['M400 S60'] * kuehlen_min
    g += ['M190 S%d ; warten, bis das Bett so kalt ist (sonst nimmt das Teil die Platte mit)' % kuehl_temp, 'M140 S0']
    g += ['M106 P1 S0', 'M106 P2 S0', 'M106 P3 S0',
          '{if max_layer_z + 5 < 250}G1 Z{max_layer_z + 5} F900{else}G1 Z250 F900{endif} ; Düse über dem Teil']
    xs = list(range(10, 246, spur)) + [246]
    for x in xs:
        g += ['{if %d >= first_layer_print_min[0] - %d and %d <= first_layer_print_max[0] + %d}' % (x, rand + spur, x, rand + spur),
              'G1 X%d Y{%s} F12000 ; hinter das Teil' % (x, ys),
              'G1 Z%.2f F900' % schiebe_z,
              'M400', 'M17 X%.2f Y%.2f ; wenig Strom: sitzt das Teil fest, rutschen die Motoren durch' % (strom, strom),
              'G1 Y0 F%d ; langsam nach vorn schieben' % schiebe_f,
              'M400', 'M17 X1.2 Y1.2 Z0.75',
              '{if max_layer_z + 5 < 250}G1 Z{max_layer_z + 5} F900{else}G1 Z250 F900{endif}',
              'G28 X ; X/Y neu referenzieren (falls Schritte verloren)', 'G90',
              '{endif}']
    g += ['G1 X65 Y265 F12000 ; parken', 'G1 Z120 F900', 'M400', 'M17 X0.8 Y0.8 Z0.5',
          '{else}', '; Teil liegt zu weit hinten (Y-Ende > %d) oder ist flacher als %d mm: kein Abschieben' % (y_start_max - kopf_vorn - 5, min_hoehe),
          '{endif}', '; ===== dauerdruck ende =====']
    return '\n'.join(g) + '\n'
if __name__ == '__main__':
    print(block())
