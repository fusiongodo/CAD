"""Scan-Base v2 (light): wie v1, Base kleiner und flacher fuer ~30 g statt ~60 g.
Base 80 x 80, Ringe z=4 (10 breit) / 10 (9 breit), Plateau z=16 (18 x 18), Schraegen 45 Grad, Saeule 20 hoch. Koepfe, Keil, Klammer unveraendert."""
from scan_base_v1 import *  # noqa: F401,F403
import scan_base_v1 as _v1

_v1.B_W, _v1.R1_IN, _v1.R2_OUT, _v1.R2_IN, _v1.PLAT = 80.0, 60.0, 48.0, 30.0, 18.0
_v1.Z1, _v1.Z2, _v1.Z3, _v1.POST_H = 4.0, 10.0, 16.0, 20.0
B_W, R1_IN, R2_OUT, R2_IN, PLAT = _v1.B_W, _v1.R1_IN, _v1.R2_OUT, _v1.R2_IN, _v1.PLAT
Z1, Z2, Z3, POST_H = _v1.Z1, _v1.Z2, _v1.Z3, _v1.POST_H
PARTS = _v1.PARTS
