#!/usr/bin/env python3
"""Release Valve A v5 – Mesh-Zwilling + Bambu-3MF (PETG).

v5 = Körper aus v4 (Kopf, Hals 10 mm, Gewinde 11 Gänge, 45°-Ein-/Anlauf, Rechtsgewinde) mit dem gewählten
Durchmesser v4c (Außen-Ø 25,5 / Kern 22,903 / Hals 22,603), aber statt der v4-Langlöcher die feine Lochung aus v3:
tropfenförmige Löcher Ø 1,5 mit flacher Decke, mittig im Gewindegrund, entlang der Grund-Wendel,
30 pro Gang über 8 Gänge = 240 Löcher in die Bohrung Ø 18 (Spezifikation: release_valve_a_v3.fs, FLOW OPENINGS).
Der Hals bleibt glatt (die v4-Hals-Langlöcher entfallen, wie in v3).

  ~/.cache/cadvenv/bin/python3 release_valve_a_v5_3mf.py ../druck/release_valve_a_v5_od25_5.3mf   (Standard 25,5 : 22,603)
  ~/.cache/cadvenv/bin/python3 release_valve_a_v5_3mf.py out.3mf --major 25.5 --neck 22.603 --pro-gang 30

Tropfen: Spitze nach oben, flach abgeschnitten (kurze Brücke 0,62 mm), Lochachse radial -> druckt ohne Stütze.
Druck: P1S, PETG Basic (Filament-Schlüssel aus filament_petg_p1s.json, ausgelesen aus einer PETG-Projekt-3MF),
strukturierte PEI, 0,28 mm bis Gewindebeginn (z 16), darüber 0,08 mm, Infill 20 %, Support AUS, KEIN Brim.
z = 0 ist die Kopffläche (Bett).
Abbruch, wenn: Mesh nicht dicht, mehr als ein Körper, nicht alle Löcher durchgehend (Genus +1 je Loch), Löcher am Kamm.
"""
import argparse, json, math, sys
from pathlib import Path

import numpy as np
from manifold3d import CrossSection, Manifold, OpType

sys.path.insert(0, str(Path(__file__).resolve().parent))
import release_valve_a_v4_3mf as v4          # noqa: E402  (Körper, Gewinde, 3MF-Schreiber)

HOLE_D = 1.5            # Tropfenloch im Gewindegrund (v3)
PER_TURN = 30           # Löcher pro Gang (v3)
HOLE_TURNS = 8          # Gänge mit Löchern (v3)
ARC_SEG = 32            # Segmente pro Vollkreis für den Tropfen
HOLE_R_IN = 8.0         # Loch-Prisma beginnt bei r = 8 (in der Bohrung), damit sich die 240 Prismen nicht überlappen


def tropfen():
    """Tropfen in der (Tangente, z)-Ebene, gegen den Uhrzeigersinn: Kreisbogen unten (r = HOLE_D/2) von 135° über
    270° bis 405°, Tangenten unter 45° nach oben, bei y = r flach abgeschnitten (wie v3)."""
    r = HOLE_D / 2
    s2 = r / math.sqrt(2)
    n = int(ARC_SEG * 270 / 360)
    pts = [(r * math.cos(math.radians(135 + 270 * i / n)), r * math.sin(math.radians(135 + 270 * i / n)))
           for i in range(n + 1)]                       # (-s2, s2) ... (s2, s2)
    b = r * (math.sqrt(2) - 1)
    pts += [(b, r), (-b, r)]
    assert abs(pts[0][0] + s2) < 1e-9 and abs(pts[n][0] - s2) < 1e-9
    return pts


def loch(phi_deg, zc, r_out):
    """Ein Tropfenloch, radial von HOLE_R_IN bis r_out, Mitte bei Winkel phi, Höhe zc (keine Neigung, wie v3)."""
    ex = CrossSection([tropfen()]).extrude(r_out - HOLE_R_IN).translate((0, 0, HOLE_R_IN))
    phi = math.radians(phi_deg)
    d = (math.cos(phi), math.sin(phi), 0.0)
    t = (-math.sin(phi), math.cos(phi), 0.0)
    # Welt = x*t + y*Z + z*d + (0,0,zc)
    return ex.transform([[t[0], 0.0, d[0], 0.0], [t[1], 0.0, d[1], 0.0], [t[2], 1.0, d[2], zc]])


def ventil(major, neck_d, per_turn=PER_TURN, right_hand=True):
    """v4-Körper ohne Langlöcher + v3-Lochung. Gibt (Körper, Info) zurück."""
    body, info0 = v4.valve(major, neck_d, right_hand, slots=False)    # v4-Körper ohne Langlöcher
    assert info0["thread_slots"] == 0 and info0["area_neck_mm2"] == 0
    minor = info0["minor"]
    rmC, rmR, rB = major / 2, minor / 2, v4.BORE_D / 2
    z_neck = info0["z_neck"]
    P = v4.P
    hand = 1 if right_hand else -1
    n = per_turn * HOLE_TURNS
    z0 = z_neck + P / 2                       # Grundmitte über dem Winkel 0 (Zahn-Sweep startet bei z_neck - P)
    holes = [loch(hand * 360 * k / per_turn, z0 + P * k / per_turn, rmC + 2) for k in range(n)]
    tool = Manifold.batch_boolean(holes, OpType.Add)
    out = body - tool

    # ---------- Prüfungen ----------
    r = HOLE_D / 2
    # Steg zwischen Nachbarlöchern an der Bohrungswand (Prisma: halbe Breite r tangential)
    gap_ang = 2 * math.pi / per_turn - 2 * math.asin(r / rB)
    steg_bohrung = 2 * rB * math.sin(gap_ang / 2)
    steg_grund = 2 * rmR * math.sin((2 * math.pi / per_turn - 2 * math.asin(r / rmR)) / 2)
    steg_axial = P - HOLE_D                   # Loch k zu Loch k + per_turn (ein Gang höher)
    # Kämme: Abstand Lochoberkante -> Kammflanke (Kamm P/8 breit, mittig zwischen zwei Gründen)
    kamm_abstand = P / 2 - r - P / 16
    # Volumen, das die Löcher oberhalb rmR + 1,0 (oberste 0,3 mm des Zahns, inkl. Kamm) wegnehmen -> soll 0 sein
    ring = (Manifold.cylinder(60, rmC + 1, rmC + 1, v4.SEG) - Manifold.cylinder(60, rmR + 1.0, rmR + 1.0, v4.SEG))
    kamm_weg = ((body - out) ^ ring).volume()
    # jedes Loch muss die Bohrung erreichen und außen offen sein: Genus +1 je Durchgangsloch
    info = dict(info0)
    for k in ("area_neck_mm2", "area_thread_mm2", "thread_slots", "neck_slot_z", "thread_slot_z"):
        info.pop(k, None)
    info.update(holes=n, per_turn=per_turn, hole_d=HOLE_D,
                hole_z=(round(z0 - r, 2), round(z0 + P * (n - 1) / per_turn + r, 2)),
                area_mm2=round(n * math.pi * r * r, 1),
                steg_bohrung_mm=round(steg_bohrung, 3), steg_gewindegrund_mm=round(steg_grund, 3),
                steg_axial_mm=round(steg_axial, 3), loch_bis_kamm_mm=round(kamm_abstand, 3),
                kamm_abtrag_mm3=round(kamm_weg, 4),
                genus_ohne=body.genus(), genus_mit=out.genus())
    return out, info


def filament_petg(proj, quelle=Path(__file__).resolve().parent / "filament_petg_p1s.json"):
    """Slot 1 im Projekt auf PETG setzen: alle Filament-Schlüssel aus der PETG-Projekt-3MF (siehe JSON)."""
    fil = json.loads(quelle.read_text())["filament"]
    nf = len(proj["filament_type"])
    for k, v in fil.items():
        if k not in proj:
            continue
        cur = proj[k]
        if isinstance(cur, list) and isinstance(v, list) and len(cur) % nf == 0 and len(cur) // nf == len(v):
            cur[0:len(v)] = v
        elif not isinstance(cur, list):
            proj[k] = v
    diff = list(proj["different_settings_to_system"])
    diff[1] = ""                               # unverändertes Systemprofil Bambu PETG Basic
    proj["different_settings_to_system"] = diff
    proj["brim_type"], proj["brim_width"] = "no_brim", "0"     # nie Brim (Alex 04.12.)
    proj["raft_first_layer_expansion"] = "0"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("out")
    ap.add_argument("--major", type=float, default=25.5)
    ap.add_argument("--neck", type=float, default=22.603)
    ap.add_argument("--pro-gang", type=int, default=PER_TURN)
    a = ap.parse_args()
    if not v4.helix_is_right_hand(True):
        raise SystemExit("Gewinde-Richtung falsch")
    mf, info = ventil(a.major, a.neck, a.pro_gang)
    if mf.status().name != "NoError" or mf.volume() <= 0:
        raise SystemExit("Mesh kaputt: " + mf.status().name)
    if len(mf.decompose()) != 1:
        raise SystemExit("mehr als ein Körper")
    if info["genus_mit"] - info["genus_ohne"] != info["holes"]:
        raise SystemExit(f"nicht alle Löcher durchgehend: Genus {info['genus_ohne']} -> {info['genus_mit']}")
    if info["kamm_abtrag_mm3"] > 1e-3:
        raise SystemExit(f"Löcher schneiden in die Kämme: {info['kamm_abtrag_mm3']} mm3")
    name = f"RV-A v5 OD{a.major:g} PETG"
    template = Path(__file__).resolve().parents[2] / "YValveSitzring.3mf"
    v4.write_3mf(Path(a.out), [(name, mf, 128, 128, info["z_neck"])], template,
                 title="Release valve A v5 (Lochung v3, PETG)", plate="Release valve A v5", adjust=filament_petg)
    info.update(name=name, volume_cm3=round(mf.volume() / 1000, 2), bodies=len(mf.decompose()),
                status=mf.status().name)
    print(json.dumps(info, indent=1, ensure_ascii=False))


if __name__ == "__main__":
    main()
