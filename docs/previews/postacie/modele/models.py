import math, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)

def hexc(h):
    h = h.lstrip('#'); return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], float) / 255.0

def rotm(rx, ry, rz):
    rx, ry, rz = map(math.radians, (rx, ry, rz))
    X = np.array([[1, 0, 0], [0, math.cos(rx), -math.sin(rx)], [0, math.sin(rx), math.cos(rx)]])
    Y = np.array([[math.cos(ry), 0, math.sin(ry)], [0, 1, 0], [-math.sin(ry), 0, math.cos(ry)]])
    Z = np.array([[math.cos(rz), -math.sin(rz), 0], [math.sin(rz), math.cos(rz), 0], [0, 0, 1]])
    return Z @ Y @ X

class Mesh:
    """List of triangles: verts (n,3,3), normals (n,3,3), colors (n,3), smooth flag."""
    def __init__(s):
        s.V, s.N, s.C = [], [], []
    def add(s, V, N, col):
        s.V.append(V); s.N.append(N); s.C.append(np.repeat(col[None], len(V), 0))

class Model:
    def __init__(s, name, sub, desc, role):
        s.name, s.sub, s.desc, s.role = name, sub, desc, role
        s.m = Mesh()

    def _put(s, V, N, col, smooth):
        if not smooth:
            fn = np.cross(V[:, 1] - V[:, 0], V[:, 2] - V[:, 0])
            fn /= np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12
            N = np.repeat(fn[:, None], 3, 1)
        s.m.add(V, N, hexc(col) if isinstance(col, str) else col)
        return s

    def sphere(s, c, r, col, seg=(18, 12), rot=(0, 0, 0), smooth=True, cut=None):
        r = np.array(r if hasattr(r, '__len__') else (r, r, r), float)
        M = rotm(*rot); su, sv = seg
        tris, nors = [], []
        def P(i, j):
            th = 2 * math.pi * i / su; ph = math.pi * j / sv
            n = np.array([math.sin(ph) * math.sin(th), math.cos(ph), math.sin(ph) * math.cos(th)])
            p = n * r
            nn = n / r; nn /= np.linalg.norm(nn)
            return M @ p + c, M @ nn
        for j in range(sv):
            if cut is not None and math.cos(math.pi * j / sv) < cut: continue
            for i in range(su):
                a, na = P(i, j); b, nb = P(i + 1, j); cc, nc = P(i + 1, j + 1); d, nd = P(i, j + 1)
                if j > 0: tris.append([a, d, b]); nors.append([na, nd, nb])
                if j < sv - 1: tris.append([b, d, cc]); nors.append([nb, nd, nc])
        return s._put(np.array(tris), np.array(nors), col, smooth)

    def cyl(s, p0, p1, r0, r1, col, seg=16, smooth=True, caps=True, sz=1.0, twist=0):
        p0 = np.array(p0, float); p1 = np.array(p1, float)
        ax = p1 - p0; L = np.linalg.norm(ax); ax /= L
        ref = np.array([0, 0, 1.0]) if abs(ax[2]) < 0.9 else np.array([1.0, 0, 0])
        u = np.cross(ax, ref); u /= np.linalg.norm(u); w = np.cross(u, ax)
        # keep 'w' roughly pointing +z for depth scaling
        tris, nors = [], []
        def ring(i, p, r):
            t = 2 * math.pi * i / seg + math.radians(twist)
            d = u * math.cos(t) + w * math.sin(t) * sz
            n = u * math.cos(t) + w * math.sin(t) / sz
            n = n - ax * (r1 - r0) / L * 0  # ignore taper in normal
            return p + d * r, n / np.linalg.norm(n)
        for i in range(seg):
            a, na = ring(i, p0, r0); b, nb = ring(i + 1, p0, r0); c, nc = ring(i + 1, p1, r1); d, nd = ring(i, p1, r1)
            tris += [[a, b, c], [a, c, d]]; nors += [[na, nb, nc], [na, nc, nd]]
            if caps:
                tris.append([p0, b, a]); nors.append([-ax, -ax, -ax])
                tris.append([p1, d, c]); nors.append([ax, ax, ax])
        return s._put(np.array(tris), np.array(nors), col, smooth)

    def cap(s, p0, p1, r, col, seg=16, r1=None):
        r1 = r if r1 is None else r1
        s.cyl(p0, p1, r, r1, col, seg, caps=False)
        s.sphere(p0, r, col, (seg, max(6, seg // 2)))
        return s.sphere(p1, r1, col, (seg, max(6, seg // 2)))

    def box(s, c, size, col, rot=(0, 0, 0), smooth=False):
        c = np.array(c, float); h = np.array(size, float) / 2; M = rotm(*rot)
        corners = np.array([[x, y, z] for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]) * h
        corners = corners @ M.T + c
        quads = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
        tris = []
        for q in quads:
            a, b, cc, d = corners[list(q)]
            tris += [[a, b, cc], [a, cc, d]]
        V = np.array(tris)
        return s._put(V, None, col, False)

LIGHT = np.array([-0.45, 0.75, 0.55]); LIGHT /= np.linalg.norm(LIGHT)
RIM = np.array([0.75, 0.25, -0.6]); RIM /= np.linalg.norm(RIM)

def render(model, yaw, W=520, H=700, ss=2, scale=330, pitch=-8):
    W2, H2 = W * ss, H * ss
    img = np.zeros((H2, W2, 3)); zb = np.full((H2, W2), -1e9); alpha = np.zeros((H2, W2))
    R = rotm(pitch, yaw, 0)
    V = np.concatenate(model.m.V); N = np.concatenate(model.m.N); C = np.concatenate(model.m.C)
    Vw = V @ R.T; Nw = N @ R.T
    sc = scale * ss; cx, cy = W2 / 2, H2 * 0.92
    X = cx + Vw[..., 0] * sc; Y = cy - Vw[..., 1] * sc; Z = Vw[..., 2]
    # per-vertex lighting (world normals)
    diff = np.clip((N @ LIGHT), 0, None); rim = np.clip((N @ RIM), 0, None)
    up = np.clip(N[..., 1], -1, 1)
    shade = 0.36 + 0.62 * diff + 0.22 * rim + 0.06 * up
    VC = C[:, None, :] * shade[..., None]
    for t in range(len(V)):
        x = X[t]; y = Y[t]
        area = (x[1] - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (y[1] - y[0])
        if abs(area) < 1e-9: continue
        xmin = max(int(x.min()), 0); xmax = min(int(x.max()) + 1, W2 - 1)
        ymin = max(int(y.min()), 0); ymax = min(int(y.max()) + 1, H2 - 1)
        if xmin > xmax or ymin > ymax: continue
        ys, xs = np.mgrid[ymin:ymax + 1, xmin:xmax + 1]; px = xs + 0.5; py = ys + 0.5
        w0 = ((x[1] - px) * (y[2] - py) - (x[2] - px) * (y[1] - py)) / area
        w1 = ((x[2] - px) * (y[0] - py) - (x[0] - px) * (y[2] - py)) / area
        w2 = 1 - w0 - w1
        m = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        if not m.any(): continue
        z = w0 * Z[t, 0] + w1 * Z[t, 1] + w2 * Z[t, 2]
        reg = zb[ymin:ymax + 1, xmin:xmax + 1]
        m &= z > reg
        if not m.any(): continue
        col = w0[..., None] * VC[t, 0] + w1[..., None] * VC[t, 1] + w2[..., None] * VC[t, 2]
        img[ymin:ymax + 1, xmin:xmax + 1][m] = col[m]; reg[m] = z[m]
        alpha[ymin:ymax + 1, xmin:xmax + 1][m] = 1
    a = alpha; edge = np.zeros_like(a)
    for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
        edge = np.maximum(edge, np.roll(np.roll(a, dy, 0), dx, 1))
    edge = np.clip(edge - a, 0, 1)
    img = np.clip(img, 0, 1)
    rgba = np.dstack([img * a[..., None] + 0.04 * edge[..., None], np.maximum(a, edge)])
    return Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').resize((W, H), Image.LANCZOS)

def mirror(fn):
    for sd in (-1, 1): fn(sd)

models = []

# 1. Low-poly (PS1 horror) -------------------------------------------------------
m = Model('Low-poly', 'realistyczne proporcje, kanciasty', 'Zwykły człowiek ~1,8 m z małej liczby trójkątów,\njak w starych horrorach z PS1. Pasuje do brudnego\nparkingu, łatwo animować (standardowy humanoid).', 'chowający')
SK, JK, JN, SH, HR = '#c99a78', '#5b6347', '#3c4a63', '#2a2522', '#3a2a1f'
F = dict(smooth=False)
def lp(sd):
    m.cyl((sd * 0.10, 0.93, 0), (sd * 0.11, 0.50, 0.01), 0.085, 0.065, JN, 6, **F)
    m.cyl((sd * 0.11, 0.50, 0.01), (sd * 0.11, 0.09, -0.01), 0.065, 0.048, JN, 6, **F)
    m.box((sd * 0.11, 0.045, 0.04), (0.11, 0.09, 0.26), SH)
    m.cyl((sd * 0.21, 1.46, 0), (sd * 0.27, 1.17, 0), 0.06, 0.05, JK, 6, **F)
    m.cyl((sd * 0.27, 1.17, 0), (sd * 0.30, 0.92, 0.03), 0.05, 0.04, JK, 6, **F)
    m.box((sd * 0.305, 0.86, 0.035), (0.05, 0.11, 0.08), SK, rot=(0, 0, -sd * 8))
mirror(lp)
m.cyl((0, 0.88, 0), (0, 1.02, 0), 0.15, 0.16, JN, 6, sz=0.7, **F)
m.cyl((0, 1.0, 0), (0, 1.50, 0), 0.16, 0.21, JK, 6, sz=0.65, **F)
m.cyl((0, 1.49, 0), (0, 1.58, 0), 0.05, 0.05, SK, 5, **F)
m.sphere((0, 1.68, 0.0), (0.10, 0.125, 0.11), SK, (7, 5), smooth=False)
m.sphere((0, 1.71, -0.012), (0.107, 0.11, 0.112), HR, (7, 5), smooth=False, cut=0.05)
m.box((-0.04, 1.685, 0.104), (0.03, 0.018, 0.01), '#1a1a1a'); m.box((0.04, 1.685, 0.104), (0.03, 0.018, 0.01), '#1a1a1a'); m.box((0, 1.625, 0.106), (0.05, 0.01, 0.01), '#7a3b33')
models.append(m)

# 2. Manekin crash-test ---------------------------------------------------------
m = Model('Manekin', 'manekin do testów zderzeniowych', 'Żółto-czarny manekin z przegubami-kulkami.\nPasuje do parkingu i aut, kończyny i tak są\nosobnymi częściami, więc odpadanie wygląda naturalnie.', 'chowający')
YL, BK, GR = '#e8c22a', '#1d1d20', '#8a8d92'
def mk(sd):
    m.cap((sd * 0.10, 0.90, 0), (sd * 0.11, 0.54, 0), 0.075, YL, r1=0.06)
    m.sphere((sd * 0.11, 0.50, 0.01), 0.058, BK)
    m.cap((sd * 0.11, 0.46, 0), (sd * 0.11, 0.12, 0), 0.055, YL, r1=0.045)
    m.box((sd * 0.11, 0.05, 0.04), (0.10, 0.09, 0.25), BK)
    m.sphere((sd * 0.22, 1.43, 0), 0.07, BK)
    m.cap((sd * 0.24, 1.38, 0), (sd * 0.28, 1.16, 0), 0.05, YL, r1=0.045)
    m.sphere((sd * 0.285, 1.12, 0.0), 0.045, BK)
    m.cap((sd * 0.29, 1.08, 0.01), (sd * 0.31, 0.92, 0.03), 0.042, YL, r1=0.037)
    m.sphere((sd * 0.315, 0.86, 0.035), (0.04, 0.06, 0.05), GR)
    m.sphere((sd * 0.10, 0.93, 0), 0.07, BK)
mirror(mk)
m.sphere((0, 0.93, 0), (0.17, 0.09, 0.11), BK)
m.cyl((0, 0.98, 0), (0, 1.14, 0), 0.10, 0.12, GR, 18, sz=0.8)
m.sphere((0, 1.30, 0), (0.20, 0.20, 0.13), YL)
m.cyl((0, 1.46, 0), (0, 1.56, 0), 0.04, 0.04, GR)
m.sphere((0, 1.67, 0), (0.11, 0.13, 0.115), YL)
for sd in (-1, 1):  # side target markers on head
    m.cyl((sd * 0.104, 1.68, 0), (sd * 0.115, 1.68, 0), 0.05, 0.05, BK, 18)
    m.cyl((sd * 0.112, 1.68, 0), (sd * 0.118, 1.68, 0), 0.03, 0.03, YL, 18)
m.cyl((0, 1.30, 0.12), (0, 1.30, 0.135), 0.06, 0.06, BK, 18)
m.cyl((0, 1.30, 0.13), (0, 1.30, 0.14), 0.035, 0.035, YL, 18)
models.append(m)

# 3. Szmaciana lalka ------------------------------------------------------------
m = Model('Szmaciana lalka', 'miękka, zszywana z worka', 'Lalka z jutowego worka z guzikami zamiast oczu\ni szwami. Klimat horroru, wiotkie kończyny\nwyglądają dobrze w ragdollu i przy powaleniu.', 'chowający')
BU, BU2, PT, BT, TH = '#a8875a', '#8f7049', '#6f3a46', '#1c1a18', '#3a2b1d'
def rd(sd):
    m.cap((sd * 0.09, 0.78, 0), (sd * 0.12, 0.12, 0.01), 0.075, BU2, r1=0.07)
    m.cap((sd * 0.20, 1.20, 0), (sd * 0.33, 0.74, 0.03), 0.055, BU, r1=0.06)
    m.cyl((sd * 0.255, 0.99, 0.0), (sd * 0.265, 0.95, 0.01), 0.062, 0.062, TH, 12)
mirror(rd)
m.sphere((0, 0.98, 0), (0.22, 0.30, 0.17), BU)
m.sphere((0.08, 1.04, 0.10), (0.09, 0.08, 0.07), PT)     # patch
m.cyl((0, 1.24, 0), (0, 1.30, 0), 0.07, 0.06, TH, 12)     # tied neck string
m.sphere((0, 1.46, 0), (0.20, 0.19, 0.18), BU)
m.sphere((0, 1.63, -0.02), (0.07, 0.05, 0.07), BU2)      # sack knot top
m.cyl((-0.075, 1.49, 0.165), (-0.075, 1.49, 0.19), 0.04, 0.04, BT, 14)
m.cyl((0.075, 1.49, 0.165), (0.075, 1.49, 0.19), 0.035, 0.035, '#d9d4c7', 14)
for i in range(5):
    x = -0.08 + i * 0.04
    m.box((x, 1.39, 0.175), (0.008, 0.045, 0.01), TH, rot=(0, 0, 25 if i % 2 else -25))
m.box((0, 1.39, 0.172), (0.18, 0.008, 0.01), TH)
models.append(m)

# 4. Fasolka ----------------------------------------------------------------------
m = Model('Fasolka', 'jedna bryła, krótkie nóżki', 'Ciało i głowa to jedna kapsuła z twarzą-wizjerem,\nkrótkie rączki i nóżki. Najprostszy do zrobienia,\nśmieszny kontrast z horrorem i krwią.', 'chowający')
TL, TL2, VI = '#3fa7a0', '#2e8580', '#1b2430'
def fb(sd):
    m.cap((sd * 0.12, 0.42, 0), (sd * 0.13, 0.10, 0.01), 0.075, TL2, r1=0.07)
    m.sphere((sd * 0.13, 0.05, 0.05), (0.085, 0.055, 0.12), '#f0ede6')
    m.cap((sd * 0.30, 0.95, 0), (sd * 0.42, 0.68, 0.04), 0.06, TL, r1=0.055)
    m.sphere((sd * 0.43, 0.62, 0.05), 0.07, '#f0ede6')
mirror(fb)
m.cap((0, 0.62, 0), (0, 1.22, 0), 0.32, TL, 28)
m.sphere((0, 1.15, 0.20), (0.22, 0.13, 0.14), VI)
m.sphere((-0.07, 1.18, 0.33), (0.035, 0.045, 0.01), '#e9f3f7')
m.sphere((0.07, 1.18, 0.33), (0.035, 0.045, 0.01), '#e9f3f7')
m.cyl((0, 0.58, 0.31), (0, 0.58, 0.33), 0.07, 0.07, '#f2c14e', 18)
models.append(m)

# 5. Robot ------------------------------------------------------------------------
m = Model('Robot', 'stary robot serwisowy', 'Kanciasty robot z telewizorkiem zamiast głowy,\nna ekranie mimika (emotki!). Kończyny na tłokach,\nprzy obrażeniach iskry zamiast krwi (opcja).', 'szukający')
RB, RB2, PI, SC = '#c9a86a', '#8c7448', '#5e6166', '#0f1a12'
def rb(sd):
    m.cyl((sd * 0.11, 0.86, 0), (sd * 0.11, 0.50, 0), 0.04, 0.04, PI, 10, smooth=False)
    m.box((sd * 0.11, 0.48, 0), (0.12, 0.08, 0.12), RB2)
    m.cyl((sd * 0.11, 0.46, 0), (sd * 0.11, 0.14, 0), 0.05, 0.05, RB, 8, smooth=False)
    m.box((sd * 0.11, 0.06, 0.04), (0.14, 0.12, 0.26), RB2)
    m.sphere((sd * 0.27, 1.40, 0), 0.07, PI, (10, 6), smooth=False)
    m.box((sd * 0.29, 1.25, 0), (0.09, 0.24, 0.09), RB, rot=(0, 0, sd * 8))
    m.cyl((sd * 0.31, 1.13, 0.0), (sd * 0.33, 0.93, 0.04), 0.03, 0.03, PI, 8, smooth=False)
    m.box((sd * 0.30, 0.88, 0.05), (0.025, 0.09, 0.05), RB2); m.box((sd * 0.36, 0.88, 0.05), (0.025, 0.09, 0.05), RB2)
mirror(rb)
m.box((0, 0.92, 0), (0.30, 0.12, 0.18), RB2)
m.cyl((0, 0.97, 0), (0, 1.05, 0), 0.06, 0.06, PI, 10)
m.box((0, 1.25, 0), (0.42, 0.40, 0.26), RB)
m.box((0, 1.28, 0.132), (0.16, 0.12, 0.01), RB2)
m.sphere((-0.04, 1.28, 0.14), 0.018, '#dd3333', (8, 6)); m.sphere((0.03, 1.28, 0.14), 0.018, '#33cc33', (8, 6))
m.cyl((0, 1.45, 0), (0, 1.52, 0), 0.035, 0.035, PI, 8)
m.box((0, 1.65, 0), (0.30, 0.24, 0.24), RB)
m.box((0, 1.65, 0.121), (0.24, 0.18, 0.01), SC)
m.box((-0.06, 1.68, 0.128), (0.04, 0.04, 0.005), '#5df28a'); m.box((0.06, 1.68, 0.128), (0.04, 0.04, 0.005), '#5df28a')
m.box((0, 1.61, 0.128), (0.10, 0.02, 0.005), '#5df28a')
m.cyl((0.08, 1.77, 0), (0.12, 1.92, 0), 0.008, 0.008, PI, 6)
m.sphere((0.12, 1.93, 0), 0.022, '#e04a4a', (8, 6))
models.append(m)

# 6. Maskotka -----------------------------------------------------------------------
m = Model('Maskotka', 'człowiek w przebraniu królika', 'Zniszczony strój maskotki z wielką głową\ni uszami. Najbardziej niepokojący z całej szóstki,\nidealny dla szukającego (inna sylwetka = od razu widać kto to).', 'szukający')
PK, PK2, WH, DK = '#b9a3a6', '#8f7b7e', '#ddd6cb', '#2a2020'
def ms(sd):
    m.cap((sd * 0.12, 0.85, 0), (sd * 0.13, 0.15, 0), 0.10, PK, r1=0.09)
    m.sphere((sd * 0.13, 0.07, 0.05), (0.11, 0.07, 0.16), WH)
    m.cap((sd * 0.27, 1.38, 0), (sd * 0.34, 0.95, 0.03), 0.085, PK, r1=0.08)
    m.sphere((sd * 0.355, 0.86, 0.04), (0.09, 0.095, 0.08), WH)
    # long ear, one bent
    if sd < 0:
        m.cap((sd * 0.09, 1.92, -0.02), (sd * 0.11, 2.22, -0.03), 0.05, PK)
    else:
        m.cap((sd * 0.09, 1.92, -0.02), (sd * 0.15, 2.08, -0.02), 0.05, PK)
        m.cap((sd * 0.15, 2.08, -0.02), (sd * 0.30, 2.02, 0.02), 0.045, PK2)
mirror(ms)
m.sphere((0, 1.08, 0), (0.28, 0.40, 0.21), PK)
m.sphere((0, 1.02, 0.08), (0.17, 0.25, 0.14), WH)                  # belly
m.sphere((0.07, 0.95, 0.20), (0.04, 0.05, 0.02), '#5a1e1e')         # stain
m.sphere((0, 1.72, 0), (0.26, 0.24, 0.24), PK)                       # head
m.sphere((0, 1.63, 0.15), (0.14, 0.09, 0.11), WH)                    # muzzle
m.sphere((-0.10, 1.80, 0.20), (0.06, 0.07, 0.04), '#f2efe6'); m.sphere((-0.10, 1.80, 0.235), (0.028, 0.035, 0.02), DK)
m.sphere((0.10, 1.79, 0.205), (0.05, 0.035, 0.04), '#f2efe6'); m.sphere((0.10, 1.785, 0.24), (0.022, 0.016, 0.015), DK)
m.sphere((0, 1.70, 0.25), (0.035, 0.025, 0.02), DK)
m.box((-0.022, 1.58, 0.245), (0.04, 0.05, 0.015), '#efe9d6'); m.box((0.022, 1.58, 0.245), (0.04, 0.05, 0.015), '#efe9d6')
m.cyl((-0.08, 1.58, 0.24), (0.08, 1.58, 0.24), 0.006, 0.006, DK, 6)
m.sphere((0.17, 1.74, 0.13), (0.05, 0.03, 0.06), '#2a1c1c')         # torn spot
models.append(m)

# ---------------- sheet ----------------
FB = 'C:/Windows/Fonts/segoeuib.ttf'; FR = 'C:/Windows/Fonts/segoeui.ttf'
fT = ImageFont.truetype(FB, 40); fS = ImageFont.truetype(FR, 24); fD = ImageFont.truetype(FR, 22); fR = ImageFont.truetype(FB, 18); fH = ImageFont.truetype(FB, 54)

def bg(w, h):
    y = np.linspace(0, 1, h)[:, None]
    g = np.array([38, 40, 46]) * (1 - y[..., None]) + np.array([18, 19, 22]) * y[..., None]
    g = np.repeat(g, w, axis=1) + np.random.default_rng(3).normal(0, 3, (h, w, 1))
    return Image.fromarray(np.clip(g, 0, 255).astype(np.uint8), 'RGB')

def shadow(im, cx, y, rx=120):
    W, H = im.size
    sh = Image.new('L', (W, H), 0); ImageDraw.Draw(sh).ellipse((cx - rx, y - 18, cx + rx, y + 18), fill=150)
    im.paste((8, 8, 10), (0, 0), sh.filter(ImageFilter.GaussianBlur(12)))

def card(md, i):
    W, H = 1000, 920
    im = bg(W, H); d = ImageDraw.Draw(im)
    for cx in (270, 730): shadow(im, cx, 740)
    f = render(md, -30, scale=265); b = render(md, 150, scale=265)
    im.paste(f, (10, 96), f); im.paste(b, (470, 96), b)
    d.text((40, 20), f'{i}. {md.name}', font=fT, fill=(235, 235, 235))
    d.text((42, 72), md.sub, font=fS, fill=(150, 152, 158))
    col = (226, 92, 72) if md.role == 'szukający' else (110, 190, 140)
    tw = d.textlength(md.role.upper(), font=fR)
    d.rounded_rectangle((W - 60 - tw, 32, W - 40, 62), 6, outline=col, width=2)
    d.text((W - 50 - tw, 35), md.role.upper(), font=fR, fill=col)
    d.text((40, 790), md.desc, font=fD, fill=(190, 192, 198), spacing=6)
    return im

for i, md in enumerate(models, 1):
    card(md, i).save(os.path.join(OUT, f'{i}_{md.name.replace(" ", "_")}.png'))

W, H = 2400, 1060
im = bg(W, H); d = ImageDraw.Draw(im)
d.text((50, 30), 'Hide and Seek - szkice modeli postaci (test)', font=fH, fill=(235, 235, 235))
for i, md in enumerate(models):
    cx = 200 + i * 400
    shadow(im, cx, 905)
    r = render(md, -22 + (i - 2.5) * 6, scale=300)
    im.paste(r, (cx - 260, 250), r)
    tw = d.textlength(md.name, font=fT); d.text((cx - tw / 2, 960), md.name, font=fT, fill=(230, 230, 230))
im.save(os.path.join(OUT, '0_wszystkie.png'))
print('ok')
