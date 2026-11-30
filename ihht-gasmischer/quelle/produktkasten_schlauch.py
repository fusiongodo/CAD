"""Produktkasten, Schlauchkonzept (30.11.2026): Ansicht und Prüfung des ganzen Kastens, Schlauch 6 x 12 und 8 x 14.

Die Teile kommen aus teile/produktkasten.py, also aus derselben Quelle wie das Onshape-Feature "Produktkasten"
(build.py -> produktkasten.fs). Schlauchgröße: Parameter SCHLAUCH in ihht/schlauch.py (oder IHHT_SCHLAUCH=6x12),
in Onshape der Feature-Parameter "Schlauch innen". Dieses Skript prüft immer beide Varianten (Bogenradius R = 2 x
Außen-Ø, Kollisionen, Netze dicht); die Ansicht öffnet auf der eingestellten.

Warum das Innenleben so aussieht (Befund beim Verlegen):
- Am Außenende der QVs (V1: X ±65) blieben 18 mm bis zur Wand, Bock und QV-Rahmenplatte sperrten den Weg nach hinten.
  Deshalb QVs auf X ±60: außen eine Gasse X ±(105,5..119,5), innen ein Kanal |X| < 14,5. Bock -> 2 Riegel je QV.
- Gasweg je Seite (hi links, lo rechts): Eingang hinten -> Winkeltülle an der Blende -> hinten quer -> Gasse nach vorn ->
  Splitter am Außenende -> beide QV-Schläuche -> Innenende: oben Ablass-Winkel -> Kanal nach hinten -> Ablass-Blende;
  unten Zufuhr-Winkel -> Steigleitung vorn in der Mitte durch den Zwischenboden -> OCS.
- Oben immer 6/12 (OCS-Tüllen 6 mm); bei 8/14 ein Reduzierstück je Steigleitung unter dem Zwischenboden.
- OCS hi und lo gedreht (Einlass vorn), T-Stück, Mix hinten quer, Patient nach vorn. Pi/Pico im Elektronik-Aufsatz.

<venv>/bin/python produktkasten_schlauch.py -> ../ansicht/produktkasten_schlauch.html
"""
import json, math, os, sys
import numpy as np
import trimesh
from ihht import netz, schlauch as S
from teile import produktkasten as PK

HERE = os.path.dirname(os.path.abspath(__file__))


# ======================= Schlauchnetz (glatt, für Ansicht und Prüfung) =======================
def _u(v):
    return v / np.linalg.norm(v)


def _rod(v, k, a):
    return v * math.cos(a) + np.cross(k, v) * math.sin(a) + k * np.dot(k, v) * (1 - math.cos(a))


def rohr_netz(P, d, n=20):
    P = np.asarray(P, float)
    m = len(P)
    T = []
    for i in range(m):
        t = P[1] - P[0] if i == 0 else P[-1] - P[-2] if i == m - 1 else _u(P[i + 1] - P[i]) + _u(P[i] - P[i - 1])
        T.append(_u(t))
    a = np.array([0, 0, 1.0]) if abs(T[0][2]) < 0.9 else np.array([1.0, 0, 0])
    N = _u(np.cross(T[0], a))
    ang = np.linspace(0, 2 * np.pi, n, endpoint=False)
    rings = []
    for i in range(m):
        if i > 0:
            v = np.cross(T[i - 1], T[i]); s = np.linalg.norm(v)
            if s > 1e-9:
                N = _rod(N, v / s, math.atan2(s, float(np.dot(T[i - 1], T[i]))))
            N = _u(N - np.dot(N, T[i]) * T[i])
        B = np.cross(T[i], N)
        rings.append(P[i] + d / 2 * (np.outer(np.cos(ang), N) + np.outer(np.sin(ang), B)))
    V = np.vstack(rings + [P[0][None], P[-1][None]])
    F = []
    for i in range(m - 1):
        for j in range(n):
            a_, b_, c_, e_ = i * n + j, i * n + (j + 1) % n, (i + 1) * n + j, (i + 1) * n + (j + 1) % n
            F += [[a_, b_, c_], [b_, e_, c_]]
    s0, s1 = m * n, m * n + 1
    for j in range(n):
        F.append([s0, (j + 1) % n, j])
        F.append([s1, (m - 1) * n + j, (m - 1) * n + (j + 1) % n])
    mesh = trimesh.Trimesh(V, F, process=True)
    if mesh.volume < 0:
        mesh.invert()
    return mesh


# ======================= Netze =======================
TEILE = PK.teile()
for key, sch in PK.OCS_SCHRAUBEN.items():
    print('  OCS %-3s Schrauben %s' % (key, sch))
netze, pruefnetze = {}, {}
for p in TEILE:
    if getattr(p, 'rohr', None) is not None:
        mitte, od, s0, s1 = p.rohr
        netze[p.name] = rohr_netz(mitte, od)
        pruefnetze[p.name] = rohr_netz(S.kuerzen(mitte, s0 + 0.3, s1 + 0.3), od)
    else:
        netze[p.name] = pruefnetze[p.name] = netz.build(p)


# ======================= Prüfung je Variante =======================
ERLAUBT = {frozenset(p) for p in [('pkOCSHalterHi', 'pkOCSHi'), ('pkOCSHalterMix', 'pkOCSMix'), ('pkOCSHalterLo', 'pkOCSLo'),
                                  ('pkTraegerPi', 'pkPi'), ('pkTraegerPico', 'pkPico')]}


def pruefen(vn):
    t = [p for p in TEILE if getattr(p, 'var', None) in (None, vn)]
    fehler, hinweise, kont = [], [], 0
    for p in t:
        if not netze[p.name].is_watertight:
            fehler.append('%s: Netz offen' % p.name)
    for i, a in enumerate(t):
        for b in t[i + 1:]:
            if a.gruppe == b.gruppe or frozenset((a.name, b.name)) in ERLAUBT:
                continue
            qa, qb = a.gruppe.startswith('rohr_QV '), b.gruppe.startswith('rohr_QV ')
            if (qa and b.gruppe.startswith('qv')) or (qb and a.gruppe.startswith('qv')):
                continue                                            # Schlauch im Ventil: Rolle quetscht ihn
            ma, mb = pruefnetze[a.name], pruefnetze[b.name]
            lo = np.maximum(ma.bounds[0], mb.bounds[0]); hi = np.minimum(ma.bounds[1], mb.bounds[1])
            if np.any(hi - lo <= 0.01):
                continue
            kont += 1
            vol = trimesh.boolean.intersection([ma, mb], engine='manifold').volume
            if vol > 0.5:
                (hinweise if 'Amboss' in a.name + b.name else fehler).append('%s <-> %s: %.1f mm³' % (a.name, b.name, vol))
    return kont, fehler, hinweise


ok_alle = True
for vn in S.VARIANTEN:
    kont, fehler, hinweise = pruefen(vn)
    print('Variante %s: %d Paare geprüft' % (vn, kont))
    for p in TEILE:
        if getattr(p, 'bogen', None) and getattr(p, 'var', None) in (None, vn):
            name, ok, L = p.bogen
            print('  %-22s %-40s %4.0f mm' % (name, ok, L))
            ok_alle &= ok.startswith('R')
    for f in fehler:
        print('  FEHLER', f)
    for f in hinweise:
        print('  HINWEIS Tülle im Amboss-Einlauf', f)
    ok_alle &= not fehler

# ======================= Ansicht =======================
modelle = []
for p in TEILE:
    m = netze[p.name]
    modelle.append({'name': p.name, 'gruppe': p.gruppe, 'label': p.label, 'col': [round(float(c), 3) for c in p.col[:3]],
                    'var': getattr(p, 'var', None), 'zustand': getattr(p, 'zustand', None), 'v': np.round(m.vertices, 1).ravel().tolist(), 'f': m.faces.ravel().tolist()})
tpl = open(os.path.join(HERE, 'produktkasten_schlauch.tpl.html')).read()
html = tpl.replace('/*MODELS*/[]', json.dumps(modelle, separators=(',', ':'))).replace("let VAR = '6x12'", "let VAR = '%s'" % S.SCHLAUCH)
out = os.path.join(HERE, '..', 'ansicht', 'produktkasten_schlauch.html')
open(out, 'w').write(html)
print('Ansicht', out, '%.1f MB' % (os.path.getsize(out) / 1e6))
sys.exit(0 if ok_alle else 1)
