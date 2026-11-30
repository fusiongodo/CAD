"""Produktkasten: Draufsicht (Top Plane) mit Anschlüssen, Display-Klappe frei verschiebbar (30.11.2026).

Umrisse aus denselben Teilen wie Onshape (teile/produktkasten.py), von oben projiziert. Das Display zeichnet die Seite
selbst aus ihht/display.py, damit es sich ziehen lässt; sie prüft dabei Wand, Kragen, Dome, Säulen und die Stecker gegen
Pi / Pico / Wandler. Goldener Schnitt als Hilfslinien. Gewählte Lage: DX, DY in teile/produktkasten.py eintragen.

<venv>/bin/python produktkasten_draufsicht.py -> ../ansicht/produktkasten_draufsicht.html
"""
import json, os
import numpy as np
from shapely.geometry import Polygon, MultiPolygon
from shapely.ops import unary_union
from ihht import netz, kasten as K, schlauch as S, display as DSP
from teile import produktkasten as PK

HERE = os.path.dirname(os.path.abspath(__file__))


def silhouette(p):
    m = netz.build(p)
    tri = m.vertices[m.faces][:, :, :2]
    n = m.face_normals[:, 2]
    polys = [Polygon(t) for t, nz in zip(tri, n) if abs(nz) > 1e-3]
    polys = [q for q in polys if q.is_valid and q.area > 1e-4]
    g = unary_union(polys).buffer(0.05).buffer(-0.05).simplify(0.15)
    geoms = g.geoms if isinstance(g, MultiPolygon) else [g]
    out = []
    for q in geoms:
        if q.is_empty:
            continue
        out.append([np.round(np.array(q.exterior.coords), 2).tolist()] + [np.round(np.array(r.coords), 2).tolist() for r in q.interiors])
    return out, [round(float(m.bounds[0][2]), 1), round(float(m.bounds[1][2]), 1)]


def ebene(p):
    g = p.gruppe
    if g in ('wanne', 'deckel', 'display', 'klappe', 'aufsatz'):
        return None
    if g in ('pi', 'pico', 'pkWandler5V', 'pkBuchse12V') or g.startswith('pkWago'):
        return 'elektronik'
    if g.startswith('blende'):
        return 'anschluss'
    return 'innen'


teile = []
for p in PK.teile():
    e = ebene(p)
    if e is None or p.name.endswith('Frei') or getattr(p, 'var', None) not in (None, S.SCHLAUCH):
        continue
    if getattr(p, 'rohr', None) is not None:
        mitte, od, _, _ = p.rohr
        polys = [[np.round(np.array(mitte)[:, :2], 1).tolist()]]
        teile.append(dict(name=p.name, label=p.label, ebene=e, col=[round(float(c), 3) for c in p.col[:3]], rohr=od, polys=polys))
        continue
    polys, z = silhouette(p)
    teile.append(dict(name=p.name, label=p.label, ebene=e, col=[round(float(c), 3) for c in p.col[:3]], polys=polys, z=z))
    print('%-28s %-11s z %s' % (p.name, e, z))

anschluesse = [dict(wand=w, name=n, x=u, art=a) for w, n, u, z, a, _ in K.ANSCHLUSS]
anschluesse = [a if a['art'] != 'rund12' else dict(a, name='altes 12-V-Loch (Wanne, frei)') for a in anschluesse]
anschluesse.append(dict(wand='hinten', name='12 V (Aufsatz)', x=PK.BUCHSE12[0], art='rund12'))

ZE1 = PK.ZE1
pv, ph, pb = PK._display_z()
daten = dict(
    kasten=dict(AX=K.AX, AY=K.AY, R=K.R_AUSSEN, IX=K.IX, IY=K.IY, KRAGEN=K.DK_LUFT + K.DK_KRAGEN_T, POST=K.POST, POST_R=K.POST_R,
                DOM=PK.DOM, DOM_D=PK.DOM_D, DOM_Z=[ZE1 - PK.DOM_T - PK.DOM_D / 2, ZE1], ZE1=ZE1, H=ZE1 + K.DK_T, SCHLAUCH=S.SCHLAUCH),
    dsp=dict(B_GLAS=DSP.B_GLAS, H_GLAS=DSP.H_GLAS, B_PCB=DSP.B_PCB, H_PCB=DSP.H_PCB, B_AKTIV=DSP.B_AKTIV, H_AKTIV=DSP.H_AKTIV,
             LOCH_X=DSP.LOCH_X, LOCH_Y=DSP.LOCH_Y, LASCHE_D=DSP.LASCHE_D, TASTEN=DSP.TASTEN_RAND, BUCHSEN=DSP.BUCHSEN,
             BUCHSE_TIEF=DSP.BUCHSE_TIEF, pv=pv, ph=ph, pb=pb, DX=PK.DX, DY=PK.DY),
    klappe=dict(x0=PK.KL_X0 - PK.DX, x1=PK.KL_X1 - PK.DX, y1=PK.KL_Y1 - PK.DY, AXY=PK.AXY, RN=PK.RN, SPALT=PK.SPALT, MW=PK.MW,
                SCH_X=PK.SCH_X, SCH_B=PK.SCH_B, SCH_D=PK.SCH_D, PAD_Y1=PK.AXY + PK.SCH_L + 1),
    teile=teile, anschluesse=anschluesse)
tpl = open(os.path.join(HERE, 'produktkasten_draufsicht.tpl.html')).read()
out = os.path.join(HERE, '..', 'ansicht', 'produktkasten_draufsicht.html')
open(out, 'w').write(tpl.replace('/*DATEN*/{}', json.dumps(daten, separators=(',', ':'))))
print('Ansicht', out, '%.0f kB' % (os.path.getsize(out) / 1e3))
