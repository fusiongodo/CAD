# Geometrie-Bausteine: ein Teil = Liste von Stufen ('add' / 'cut') aus einfachen Koerpern.
# Dieselben Daten gehen nach FeatureScript (emit.py) und in die Netz-Pruefung (netz.py).
class Part:
    def __init__(s, name, label, col, printed=True):
        s.name, s.label, s.col, s.printed = name, label, col, printed
        s.stages = []
    def add(s, *ops):
        if not s.stages or s.stages[-1][0] != 'add': s.stages.append(['add', []])
        s.stages[-1][1].extend(ops); return s
    def cut(s, *ops):
        if not s.stages or s.stages[-1][0] != 'cut': s.stages.append(['cut', []])
        s.stages[-1][1].extend(ops); return s

def B(x0, x1, y0, y1, z0, z1):                                   # Quader
    return ('box', min(x0, x1), max(x0, x1), min(y0, y1), max(y0, y1), min(z0, z1), max(z0, z1))
def C(p0, p1, d): return ('cyl', tuple(p0), tuple(p1), d)        # Zylinder zwischen zwei Punkten
def Cy(x, y0, y1, z, d): return C((x, y0, z), (x, y1, z), d)     # Achse Y
def Cz(x, y, z0, z1, d): return C((x, y, z0), (x, y, z1), d)     # Achse Z
def Cx(x0, x1, y, z, d): return C((x0, y, z), (x1, y, z), d)     # Achse X
def T(p0, p1, d): return ('tear', tuple(p0), tuple(p1), d)       # waagerechter Kanal mit Tropfenprofil (druckt ohne Support)
def K(x, z, y0, y1, r0, r1): return ('cone', (x, y0, z), (x, y1, z), r0, r1)     # Kegelstumpf, Achse Y
def P(x, z, y0, y1, pts): return ('prism', (x, z), tuple(pts), y0, y1)           # Polygon in XZ, Extrusion in Y

def rrect(x0, x1, y0, y1, z0, z1, r):
    return [B(x0 + r, x1 - r, y0, y1, z0, z1), B(x0, x1, y0 + r, y1 - r, z0, z1),
            Cz(x0 + r, y0 + r, z0, z1, 2 * r), Cz(x1 - r, y0 + r, z0, z1, 2 * r),
            Cz(x0 + r, y1 - r, z0, z1, 2 * r), Cz(x1 - r, y1 - r, z0, z1, 2 * r)]
def slotY(x, y0, y1, z0, z1, w=3.4):                             # Langloch in Y, senkrecht durch (Standard: M3 Durchgang)
    return [B(x - w / 2, x + w / 2, y0, y1, z0, z1), Cz(x, y0, z0, z1, w), Cz(x, y1, z0, z1, w)]
def slotZ(x, y0, y1, z0, z1, w=3.4):                             # Langloch in Z, waagerecht durch
    return [B(x - w / 2, x + w / 2, y0, y1, z0, z1), Cy(x, y0, y1, z0, w), Cy(x, y0, y1, z1, w)]

def G(origin, ex, ey, pts, depth):
    """Polygon [a, b] in der Ebene origin + a*ex + b*ey, extrudiert um depth entlang ex x ey (beliebig liegendes Prisma)."""
    n = (ex[1] * ey[2] - ex[2] * ey[1], ex[2] * ey[0] - ex[0] * ey[2], ex[0] * ey[1] - ex[1] * ey[0])
    if depth < 0:
        origin, depth = tuple(origin[i] + n[i] * depth for i in range(3)), -depth
    return ('pg', tuple(float(v) for v in origin), tuple(float(v) for v in ex), tuple(float(v) for v in ey),
            tuple((float(a), float(b)) for a, b in pts), float(depth))

def _mal(R, p): return tuple(sum(R[i][k] * p[k] for k in range(3)) for i in range(3))

def op_trafo(o, R, t):
    """Op drehen (R: Drehung aus 90°-Schritten, Zeilen) und um t verschieben."""
    P = lambda p: tuple(a + b for a, b in zip(_mal(R, p), t))
    ident = all(R[i][j] == (1 if i == j else 0) for i in range(3) for j in range(3))
    k = o[0]
    if k == 'box':
        a, b = P((o[1], o[3], o[5])), P((o[2], o[4], o[6]))
        return B(a[0], b[0], a[1], b[1], a[2], b[2])
    if k in ('cyl', 'tear'):
        return ('tear' if k == 'tear' and ident else 'cyl', P(o[1]), P(o[2]), o[3])
    if k == 'cone':
        return ('cone', P(o[1]), P(o[2]), o[3], o[4])
    if k == 'prism':
        _, c, pts, y0, y1 = o
        o = G((c[0], y1, c[1]), (1, 0, 0), (0, 0, 1), pts, y1 - y0)
    elif k == 'prismx':
        _, c, pts, x0, x1 = o
        o = G((x0, c[0], c[1]), (0, 1, 0), (0, 0, 1), pts, x1 - x0)
    _, org, ex, ey, pts, d = o
    return G(P(org), _mal(R, ex), _mal(R, ey), pts, d)

def drehen(p, R, t, name, label=None, col=None):
    """Kopie eines Teils, gedreht und verschoben (R mit det +1, nur 0/±1)."""
    for i in range(3):
        assert sorted(abs(v) for v in R[i]) == [0, 0, 1], 'nur 90°-Drehungen'
    q = Part(name, label or p.label, col or p.col, p.printed)
    q.stages = [[k, [op_trafo(o, R, t) for o in ops]] for k, ops in p.stages]
    return q

def grenzen(p):
    """Grob: Hüllquader aller Körper-Ops (ohne Schnitte)."""
    import math
    lo, hi = [1e9] * 3, [-1e9] * 3
    def nimm(q, r=(0, 0, 0)):
        for i in range(3):
            lo[i] = min(lo[i], q[i] - r[i]); hi[i] = max(hi[i], q[i] + r[i])
    for k, ops in p.stages:
        if k != 'add': continue
        for o in ops:
            if o[0] == 'box':
                nimm((o[1], o[3], o[5])); nimm((o[2], o[4], o[6]))
            elif o[0] in ('cyl', 'tear', 'cone'):
                a, b = o[1], o[2]; r = max(o[3:5]) if o[0] == 'cone' else o[3] / 2
                L = math.sqrt(sum((b[i] - a[i]) ** 2 for i in range(3)))
                rr = tuple(r * math.sqrt(max(0.0, 1 - ((b[i] - a[i]) / L) ** 2)) for i in range(3))
                nimm(a, rr); nimm(b, rr)
            else:
                g = o if o[0] == 'pg' else op_trafo(o, ((1, 0, 0), (0, 1, 0), (0, 0, 1)), (0, 0, 0))
                _, org, ex, ey, pts, d = g
                n = (ex[1] * ey[2] - ex[2] * ey[1], ex[2] * ey[0] - ex[0] * ey[2], ex[0] * ey[1] - ex[1] * ey[0])
                for a, b in pts:
                    for w in (0, d):
                        nimm(tuple(org[i] + a * ex[i] + b * ey[i] + w * n[i] for i in range(3)))
    return lo, hi
