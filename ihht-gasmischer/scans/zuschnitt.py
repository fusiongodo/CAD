# Scan zuschneiden: Pappe (Ebene) und Streupunkte weg, nur der OCS 3F 3.0 bleibt. Danach vermessen, STL + 3D-Ansicht schreiben.
#   python3 zuschnitt.py ~/Documents/raptor/Mesh_kuhiuh.stl ocs_3f30_scan1_oben
# Braucht numpy, scipy, trimesh.
# Weg: Ebene per RANSAC (+ Ausgleich über alle Punkte nahe der Ebene), alles bis 0,5 über der Ebene weg, zusammenhängende Stücke
# bilden. Das Rohr hängt im Netz nicht an der Platine (Unterseite verdeckt), deshalb nicht nur das größte Stück, sondern alle
# Stücke im Umriss des größten (>= 300 Dreiecke).
# Ausgabe im Bauteil-Koordinatensystem wie in ihht/wand.py (_ocs): x = u (längs ab dem Ende mit Loch E), y = -v (v ab der
# Tüllenkante), z = Höhe über der Platinen-Rohrseite. Rechtshändig gedreht, nicht gespiegelt.
import sys, json, base64
import numpy as np
import trimesh
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

src, out = sys.argv[1], sys.argv[2]
TOL = 0.5
rng = np.random.default_rng(0)
m = trimesh.load(src)
V, F = m.vertices, m.faces

# --- Ebene
S = V[rng.choice(len(V), min(200000, len(V)), replace=False)]
best = (0, None)
for _ in range(400):
    p = S[rng.choice(len(S), 3, replace=False)]
    n = np.cross(p[1] - p[0], p[2] - p[0]); nn = np.linalg.norm(n)
    if nn < 1e-6: continue
    n /= nn; c = (np.abs((S - p[0]) @ n) < 0.3).sum()
    if c > best[0]: best = (c, (n, p[0]))
n, p0 = best[1]
for _ in range(3):
    inl = V[np.abs((V - p0) @ n) < 0.4]
    p0 = inl.mean(0); n = np.linalg.svd(inl - p0, full_matrices=False)[2][2]
d = (V - p0) @ n
if (d > 3).sum() < (d < -3).sum(): n, d = -n, -d
inl = np.abs(d) < 0.4
ebene = dict(anteil=float(inl.mean()), rms=float(np.sqrt((d[inl] ** 2).mean())))

# --- Stücke über der Ebene
keep = (d[F] > TOL).all(1); FK = F[keep]
e = np.vstack([FK[:, [0, 1]], FK[:, [1, 2]]])
_, lab = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(V),) * 2), directed=False)
fl = lab[FK[:, 0]]; cnt = np.bincount(fl)
a0 = np.array([1, 0, 0.]); ex = a0 - (a0 @ n) * n; ex /= np.linalg.norm(ex); ey = np.cross(n, ex)
X = np.c_[(V - p0) @ ex, (V - p0) @ ey]
vi = np.unique(FK[fl == cnt.argmax()])
c = X[vi].mean(0); ax_ = np.linalg.svd(X[vi] - c, full_matrices=False)[2][0]; ay = np.array([-ax_[1], ax_[0]])
A, B, H = (X - c) @ ax_, (X - c) @ ay, d
stuecke = []
for k in np.nonzero(cnt >= 300)[0]:
    vk = np.unique(FK[fl == k])
    if abs(A[vk].mean()) < 72 and abs(B[vk].mean()) < 28: stuecke.append(k)
FO = FK[np.isin(fl, stuecke)]

# --- Platine: Oberseite und Kanten (robust über Scheiben)
vo = np.unique(FO); a, b, h = A[vo], B[vo], H[vo]
hist, kanten = np.histogram(h, bins=np.arange(1.0, 25.0, 0.1))
ht = kanten[hist.argmax()] + 0.05                                   # Platinen-Oberseite = größte ebene Fläche
top = np.abs(h - ht) < 0.55
ht = float(np.median(h[top])); top = np.abs(h - ht) < 0.55
sl = [b[top & (np.abs(a - x) < 1)] for x in range(-45, 46, 3)]
bm = np.median([np.percentile(s, 0.5) for s in sl if len(s) > 50]); bp = np.median([np.percentile(s, 99.5) for s in sl if len(s) > 50])
# Tüllen zur +b-Seite drehen (Drehung um z um 180°, keine Spiegelung)
if ((b < bm - 2) & (h > ht + 0.8)).sum() > ((b > bp + 2) & (h > ht + 0.8)).sum():
    A, B, ax_, ay = -A, -B, -ax_, -ay; a, b = -a, -b; bm, bp = -bp, -bm
sl2 = [a[top & (np.abs(b - y) < 0.6)] for y in np.arange(bm + 2, bp - 2, 1.0)]
am = np.median([np.percentile(s, 0.2) for s in sl2 if len(s) > 50]); ap = np.median([np.percentile(s, 99.8) for s in sl2 if len(s) > 50])

U = lambda x: x - am; Vv = lambda y: bp - y

# --- Messen
def kreis(x, y):
    M = np.c_[2 * x, 2 * y, np.ones_like(x)]; s = np.linalg.lstsq(M, x * x + y * y, rcond=None)[0]
    return s[0], s[1], float(np.sqrt(s[2] + s[0] ** 2 + s[1] ** 2))

def loch(ca, cb):
    for _ in range(4):
        r = np.hypot(a - ca, b - cb); msk = top & (r < 3.2); idx = np.nonzero(msk)[0]
        ang = np.arctan2(b[idx] - cb, a[idx] - ca); sek = ((ang + np.pi) / (np.pi / 18)).astype(int)
        rim = [idx[sek == k][np.argmin(r[idx[sek == k]])] for k in range(36) if (sek == k).sum() > 3]
        ca, cb, R = kreis(a[rim], b[rim])
    return dict(u=round(float(U(ca)), 2), v=round(float(Vv(cb)), 2), d=round(2 * R, 2))

# Startwerte aus dem Datenblatt (Mitte ± ...), Platinenmitte = (am + ap) / 2
mid = (am + ap) / 2; bmid = (bm + bp) / 2
loecher = {k: loch(mid + du, bmid + dv) for k, (du, dv) in dict(
    E=(-(ap - am) / 2 + 3.4, 8.3), A1=(-35.8, 7.9), A2=(-36.0, -8.5), B1=(32.5, 7.9), B2=(36.0, -8.5)).items()}
if not 2.5 < loecher['E']['d'] < 4.5:      # u-Richtung: Loch E an der Tüllenkante nahe u 0 (gilt für Scan 1, Rohrseite oben)
    print('WARNUNG: Loch E nicht gefunden -> u-Richtung prüfen (Platine andersherum? Scan 2 liegt gespiegelt)')
tuellen = []
for au in (mid - 41, mid + 41):
    msk = (b > bp + 2) & (b < bp + 6) & (np.abs(a - au) < 6) & (h > ht + 0.8)
    ca, ch, R = kreis(a[msk], h[msk])
    spitze = b[(np.abs(a - au) < 6) & (h > ht + 0.8) & (b > bp)].max() - bp
    tuellen.append(dict(u=round(float(U(ca)), 2), achse=round(ch - ht, 2), d=round(2 * R, 2), ueber=round(float(spitze), 2)))
rohr = []
for au in (mid - 30, mid - 20, mid + 20, mid + 30):
    msk = (np.abs(a - au) < 0.5) & (h > ht + 6.5)
    cb_, ch, R = kreis(b[msk], h[msk])
    rohr.append(dict(u=round(float(U(au)), 1), v=round(float(Vv(cb_)), 2), achse=round(ch - ht, 2), d=round(2 * R, 2),
                     scheitel=round(float(h[msk].max() - ht), 2)))
msk = (np.abs(b - bmid) > 7) & (h > ht + 1.7) & (np.abs(a - mid) < 20)
clip = [round(float(U(np.percentile(a[msk], 1))), 2), round(float(U(np.percentile(a[msk], 99))), 2)]
hoch = h > ht + 9
mess = dict(quelle=src.split('/')[-1], ebene=ebene, platine=dict(L=round(float(ap - am), 2), B=round(float(bp - bm), 2),
            ueber_pappe=round(ht, 2)), loecher=loecher, tuellen=tuellen, rohr=rohr, clip_u=clip,
            rohr_bloecke_u=[round(float(U(np.percentile(a[hoch], 0.1))), 2), round(float(U(np.percentile(a[hoch], 99.9))), 2)],
            hoehe_max=round(float(np.percentile(h, 99.95) - ht), 2), dreiecke=int(len(FO)))
print(json.dumps(mess, indent=1, ensure_ascii=False))
json.dump(mess, open(out + '_messwerte.json', 'w'), indent=1, ensure_ascii=False)

# --- STL im Bauteil-System
used, inv = np.unique(FO, return_inverse=True)
P = np.c_[A[used] - am, B[used] - bp, H[used] - ht]
FN = inv.reshape(-1, 3)
trimesh.Trimesh(P, FN, process=False).export(out + '.stl')

# --- 3D-Ansicht (three.js, Netz eingebettet: int16 in 0,01 mm + uint32-Indizes)
q = np.round(P * 100).astype('<i2'); assert np.abs(P).max() < 320
b64 = lambda arr: base64.b64encode(arr.tobytes()).decode()
import os
tpl = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'ansicht.tpl.html')).read()
html = (tpl.replace('__POS__', b64(q)).replace('__IDX__', b64(FN.astype('<u4')))
           .replace('__MESS__', json.dumps(mess, ensure_ascii=False)).replace('__TITEL__', out))
open(out + '.html', 'w').write(html)
