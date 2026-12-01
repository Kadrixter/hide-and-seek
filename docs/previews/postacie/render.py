import math, random, sys, os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)

def hexc(h):
    h = h.lstrip('#')
    return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], float) / 255.0

# ---------------- model ----------------
class Box:
    def __init__(s, x0, y0, z0, x1, y1, z1, col, noise=0.06, pivot=None, rot=None, faces=None):
        s.a = np.array([x0, y0, z0], float); s.b = np.array([x1, y1, z1], float)
        s.col = col; s.noise = noise; s.pivot = pivot; s.rot = rot or (0, 0, 0)
        s.faces = faces or {}

def rotm(rx, ry, rz):
    rx, ry, rz = map(math.radians, (rx, ry, rz))
    X = np.array([[1, 0, 0], [0, math.cos(rx), -math.sin(rx)], [0, math.sin(rx), math.cos(rx)]])
    Y = np.array([[math.cos(ry), 0, math.sin(ry)], [0, 1, 0], [-math.sin(ry), 0, math.cos(ry)]])
    Z = np.array([[math.cos(rz), -math.sin(rz), 0], [math.sin(rz), math.cos(rz), 0], [0, 0, 1]])
    return Z @ Y @ X

class Char:
    def __init__(s, name, desc, role):
        s.name, s.desc, s.role = name, desc, role
        s.boxes = []
        s.group = None
    def g(s, pivot, rot):
        s.group = (np.array(pivot, float), rot); return s
    def end(s):
        s.group = None; return s
    def box(s, x0, y0, z0, x1, y1, z1, col, noise=0.06, faces=None):
        c = hexc(col) if isinstance(col, str) else col
        f = {k: (hexc(v) if isinstance(v, str) else v) for k, v in (faces or {}).items()}
        b = Box(x0, y0, z0, x1, y1, z1, c, noise, faces=f)
        if s.group is not None:
            b.pivot, b.rot = s.group
        s.boxes.append(b)
        return s

# faces: name -> (origin corner, u-axis, v-axis, normal)
def box_faces(b):
    a, c = b.a, b.b
    x0, y0, z0 = a; x1, y1, z1 = c
    P = lambda x, y, z: np.array([x, y, z], float)
    return {
        'front': (P(x0, y0, z1), P(x1 - x0, 0, 0), P(0, y1 - y0, 0), P(0, 0, 1)),
        'back':  (P(x1, y0, z0), P(x0 - x1, 0, 0), P(0, y1 - y0, 0), P(0, 0, -1)),
        'right': (P(x1, y0, z1), P(0, 0, z0 - z1), P(0, y1 - y0, 0), P(1, 0, 0)),
        'left':  (P(x0, y0, z0), P(0, 0, z1 - z0), P(0, y1 - y0, 0), P(-1, 0, 0)),
        'top':   (P(x0, y1, z1), P(x1 - x0, 0, 0), P(0, 0, z0 - z1), P(0, 1, 0)),
        'bottom': (P(x0, y0, z0), P(x1 - x0, 0, 0), P(0, 0, z1 - z0), P(0, -1, 0)),
    }

LIGHT = np.array([-0.45, 0.75, 0.55]); LIGHT /= np.linalg.norm(LIGHT)
RIM = np.array([0.7, 0.2, -0.6]); RIM /= np.linalg.norm(RIM)

def render(ch, yaw, W=520, H=700, ss=2, scale=15.5):
    W2, H2 = W * ss, H * ss
    img = np.zeros((H2, W2, 3)); zb = np.full((H2, W2), -1e9); alpha = np.zeros((H2, W2))
    R = rotm(-12, yaw, 0)
    sc = scale * ss
    cx, cy = W2 / 2, H2 * 0.90
    def proj(p):
        q = R @ p
        return np.array([cx + q[0] * sc, cy - q[1] * sc]), q[2]
    for b in ch.boxes:
        M = rotm(*b.rot) if b.pivot is not None else np.eye(3)
        pv = b.pivot if b.pivot is not None else np.zeros(3)
        for fname, (o, u, v, n) in box_faces(b).items():
            o = M @ (o - pv) + pv; u = M @ u; v = M @ v; n = M @ n
            nw = R @ n
            if nw[2] <= 1e-4: continue
            so, zo = proj(o); su, zu = proj(o + u); sv, zv = proj(o + v)
            du, dv = su - so, sv - so
            pts = np.array([so, su, sv, su + dv])
            xmin = max(int(math.floor(pts[:, 0].min())), 0); xmax = min(int(math.ceil(pts[:, 0].max())), W2 - 1)
            ymin = max(int(math.floor(pts[:, 1].min())), 0); ymax = min(int(math.ceil(pts[:, 1].max())), H2 - 1)
            if xmin > xmax or ymin > ymax: continue
            A = np.array([[du[0], dv[0]], [du[1], dv[1]]])
            if abs(np.linalg.det(A)) < 1e-9: continue
            Ai = np.linalg.inv(A)
            ys, xs = np.mgrid[ymin:ymax + 1, xmin:xmax + 1]
            px = xs + 0.5 - so[0]; py = ys + 0.5 - so[1]
            uu = Ai[0, 0] * px + Ai[0, 1] * py; vv = Ai[1, 0] * px + Ai[1, 1] * py
            m = (uu >= 0) & (uu <= 1) & (vv >= 0) & (vv <= 1)
            if not m.any(): continue
            z = zo + uu * (zu - zo) + vv * (zv - zo) + 0.002
            reg = zb[ymin:ymax + 1, xmin:xmax + 1]
            m &= z > reg
            if not m.any(): continue
            col = b.faces.get(fname, b.col)
            # texel noise: 1 unit texels
            lu = np.linalg.norm(u); lv = np.linalg.norm(v)
            tu = np.floor(uu * lu - 1e-6); tv = np.floor(vv * lv - 1e-6)
            seed = hash((id(b), fname)) & 0xffff
            hsh = np.sin(tu * 12.9898 + tv * 78.233 + seed * 0.123) * 43758.5453
            hsh = hsh - np.floor(hsh)
            nf = 1 + (hsh - 0.5) * 2 * b.noise
            diff = max(np.dot(n, LIGHT), 0); rim = max(np.dot(n, RIM), 0)
            shade = 0.42 + 0.62 * diff + 0.18 * rim
            # ambient occlusion-ish: darker near bottom
            shade *= 0.88 + 0.12 * min(1, max(0, (o[1] + vv * v[1]).mean() / 30 if False else 1))
            c = col[None, None, :] * (shade * nf)[..., None]
            ri = img[ymin:ymax + 1, xmin:xmax + 1]
            ri[m] = c[m]; reg[m] = z[m]
            alpha[ymin:ymax + 1, xmin:xmax + 1][m] = 1
    # outline
    a = alpha
    edge = np.zeros_like(a)
    for dx, dy in ((2, 0), (-2, 0), (0, 2), (0, -2)):
        edge = np.maximum(edge, np.roll(np.roll(a, dy, 0), dx, 1))
    edge = np.clip(edge - a, 0, 1)
    img = np.clip(img, 0, 1)
    rgba = np.dstack([img * a[..., None] + np.array([0.04, 0.04, 0.05]) * edge[..., None], np.maximum(a, edge)])
    im = Image.fromarray((rgba * 255).astype(np.uint8), 'RGBA').resize((W, H), Image.LANCZOS)
    return im

# ---------------- rig helpers ----------------
# Same 6-part layout as BlockyCharacter (head 8, torso 8x12x4, arms 4x12x4, legs 4x12x4). +z = front.
def legs(c, pants, shoes, shoe_h=2, cuff=None):
    for x0 in (-4, 0):
        c.box(x0, shoe_h, -2, x0 + 4, 12, 2, pants)
        c.box(x0 - 0.15, 0, -2.3, x0 + 4.15, shoe_h, 2.6, shoes)
        if cuff: c.box(x0 - 0.1, shoe_h, -2.1, x0 + 4.1, shoe_h + 1, 2.1, cuff)

def arms(c, sleeve, skin, sleeve_len=12, rot=7, glove=None):
    for side in (-1, 1):
        x0, x1 = (-8, -4) if side < 0 else (4, 8)
        c.g((x0 + 2 if side < 0 else x1 - 2, 22, 0), (0, 0, -rot * side))
        c.box(x0, 24 - sleeve_len, -2, x1, 24, 2, sleeve)
        if sleeve_len < 12:
            c.box(x0 + 0.05, 12, -1.95, x1 - 0.05, 24 - sleeve_len, 1.95, skin)
        if glove: c.box(x0 - 0.1, 12, -2.1, x1 + 0.1, 15, 2.1, glove)
        c.end()

def face(c, skin, eye='#1d1d22', white='#f2efe9', brow=None, mouth='#7a3b33', y=28):
    c.box(-4, 24, -4, 4, 32, 4, skin)
    c.box(-3, y - 1, 4, -1, y, 4.05, white, 0.0); c.box(-2, y - 1, 4, -1, y, 4.08, eye, 0.0)
    c.box(1, y - 1, 4, 3, y, 4.05, white, 0.0); c.box(1, y - 1, 4, 2, y, 4.08, eye, 0.0)
    if brow:
        c.box(-3, y, 4, -1, y + 0.7, 4.06, brow, 0.0); c.box(1, y, 4, 3, y + 0.7, 4.06, brow, 0.0)
    if mouth: c.box(-1.5, y - 3, 4, 1.5, y - 2.4, 4.05, mouth, 0.0)

def hair_top(c, col, back_len=3, fringe=1.2, sides=2):
    c.box(-4.25, 30.8, -4.25, 4.25, 32.4, 4.25, col)
    c.box(-4.25, 32 - fringe - 0.8, 3.9, 4.25, 32, 4.3, col)
    c.box(-4.25, 32 - back_len - 1, -4.3, 4.25, 32, -3.9, col)
    c.box(-4.3, 32 - sides - 1, -4.25, -3.9, 32, 2, col); c.box(3.9, 32 - sides - 1, -4.25, 4.3, 32, 2, col)

chars = []

# 1. Parkingowy -----------------------------------------------------------
c = Char('Parkingowy', 'Nocny stróż garażu. Odblaskowa kamizelka,\nczapka z daszkiem, latarka w ręce.', 'chowający')
skin = '#d9a77e'
legs(c, '#3b3f47', '#1f1c1a', cuff='#2f3239')
c.box(-4, 12, -2, 4, 24, 2, '#2c3a55')                       # shirt
c.box(-4.2, 12.5, -2.2, 4.2, 24, 2.2, '#d7e62f')             # vest
c.box(-1.2, 16, 2.2, 1.2, 24, 2.3, '#2c3a55', 0.0)            # vest opening
for y in (15, 19):
    c.box(-4.25, y, -2.25, 4.25, y + 1, 2.25, '#c9ccd1', 0.02)  # reflective stripes
c.box(-4.25, 12, -2.25, 4.25, 13, 2.25, '#2a2522')             # belt
c.box(-0.6, 12.1, 2.25, 0.6, 12.9, 2.32, '#b59b4a', 0.0)
arms(c, '#2c3a55', skin, sleeve_len=7)
face(c, skin, brow='#3a2a20', mouth=None)
c.box(-2.5, 25.4, 4, 2.5, 26.2, 4.1, '#4a3324', 0.0)            # mustache
c.box(-4.3, 29.5, -4.3, 4.3, 32.6, 4.3, '#30394a')            # cap
c.box(-4.3, 29.5, 4.3, 4.3, 30.2, 7.2, '#262e3c')              # brim
c.box(-1, 30.5, 4.3, 1, 31.7, 4.4, '#d7e62f', 0.0)             # cap badge
c.g((6, 13, 0), (0, 0, -7)).box(5, 9, -0.2, 7, 13, 4.5, '#303236').box(5.2, 9.2, 4.5, 6.8, 12.8, 4.7, '#fff3b0', 0.0).end()
chars.append(c)

# 2. Mechaniczka ---------------------------------------------------------
c = Char('Mechaniczka', 'Kombinezon w smarze, chusta na głowie,\nkucyk, klucz francuski przy pasku.', 'chowający')
skin = '#c58c66'
legs(c, '#4d6475', '#2b2420', cuff='#3e5263')
c.box(-4, 12, -2, 4, 24, 2, '#4d6475')
c.box(-4.05, 21, 1.9, 4.05, 24, 2.1, '#4d6475', faces={'front': '#3f5464'})
for (x, y, w, h) in ((-3, 14, 2, 1), (1, 18, 3, 1), (-2, 20, 1, 2), (2, 7, 1, 2), (-3, 4, 2, 1)):
    c.box(x, y, 2.0, x + w, y + h, 2.12, '#232a2f', 0.1)            # grease stains
c.box(-0.4, 14, 2.05, 0.4, 24, 2.15, '#9aa3a8', 0.0)               # zip
c.box(-4.2, 12, -2.2, 4.2, 13.2, 2.2, '#3b2a1e')                   # tool belt
c.box(2.2, 9.5, 2.2, 3.6, 13, 3.4, '#5a4130')                     # pouch
c.box(-4.6, 7, 0.5, -4.2, 13, 1.3, '#a7adb2', 0.02).box(-4.8, 6, 0.1, -4.1, 7.5, 1.7, '#a7adb2', 0.02)  # wrench
arms(c, '#4d6475', skin, sleeve_len=5)
face(c, skin, brow='#2a1b14', mouth='#8b4a40')
c.box(-4.3, 29.6, -4.3, 4.3, 32.5, 4.3, '#b8352d')               # bandana
c.box(-4.3, 29.6, 4.2, 4.3, 30.4, 4.4, '#e9e2d6', 0.0)
c.box(-4.25, 26, -4.3, 4.25, 29.6, -3.95, '#2c1d16')                # hair back
c.box(-1.2, 22, -6.5, 1.2, 28.5, -4.3, '#2c1d16')                  # ponytail
c.box(-1.5, 27.5, -5, 1.5, 29, -4.2, '#b8352d')
c.box(-3, 24.8, 4, -1.5, 25.6, 4.08, '#2b2b2b', 0.0)               # smear on cheek
chars.append(c)

# 3. Kurier --------------------------------------------------------------
c = Char('Kurier', 'Termotorba na plecach, czapka tyłem,\nszybki i zawsze spóźniony.', 'chowający')
skin = '#8d5a3b'
legs(c, '#55595f', '#eceae4', cuff='#3a3d41')
c.box(-4, 12, -2, 4, 24, 2, '#1f8a6e')
c.box(-4.1, 12, -2.1, 4.1, 13, 2.1, '#18705a')
c.box(-2, 18, 2.0, 2, 21, 2.1, '#f2c14e', 0.0)                    # logo
c.box(-1, 19, 2.1, 1, 20, 2.15, '#1f8a6e', 0.0)
c.box(-4.2, 16, 1.9, -3.2, 24, 2.3, '#262626').box(3.2, 16, 1.9, 4.2, 24, 2.3, '#262626')   # straps
c.box(-4.6, 11, -8.5, 4.6, 24.5, -2.1, '#e65a2e')                  # thermo bag
c.box(-4.7, 22.5, -8.6, 4.7, 24.6, -2.0, '#c74a22')
c.box(-2.5, 15, -8.6, 2.5, 19, -8.5, '#f6f1e6', 0.0)
arms(c, '#1f8a6e', skin, sleeve_len=12, glove='#262626')
face(c, skin, brow='#1a110c', mouth='#5e2c25')
c.box(-4.3, 29.3, -4.3, 4.3, 32.5, 4.3, '#f2c14e')               # cap
c.box(-4.3, 29.3, -7.3, 4.3, 30, -4.3, '#d9a733')                  # brim backwards
c.box(-4.25, 28, 3.95, 4.25, 29.3, 4.3, '#1a110c')
chars.append(c)

# 4. Ochroniarz ----------------------------------------------------------
c = Char('Ochroniarz', 'Czarny mundur, krótkofalówka, łysina\ni słuchawka w uchu. Zawsze patrzy.', 'szukający')
skin = '#e0b394'
legs(c, '#1c1d22', '#0e0e10', cuff='#141519')
c.box(-4, 12, -2, 4, 24, 2, '#24262d')
c.box(-1.5, 22, 2.0, 1.5, 24, 2.1, '#d8dbe0', 0.0)                 # collar
c.box(-0.5, 17, 2.0, 0.5, 22, 2.12, '#101114', 0.0)                # tie
c.box(1.5, 19.5, 2.05, 3.5, 21.5, 2.15, '#c9a43a', 0.02)            # badge
c.box(-3.5, 18, 2.05, -2, 22, 2.9, '#151515')                    # radio
c.box(-3.2, 22, 2.3, -2.8, 24.5, 2.7, '#151515')
c.box(-4.05, 17, -2.15, 4.05, 20, -2.0, '#e8d23a', 0.02)            # back band
c.box(-4.2, 12, -2.2, 4.2, 13, 2.2, '#0c0c0e')
arms(c, '#24262d', skin, sleeve_len=12)
face(c, skin, brow='#5a3d2e', mouth='#80493c')
c.box(-3.6, 27, 4, 3.6, 28.6, 4.15, '#0b0b0d', 0.0)                 # sunglasses
c.box(-4.05, 30.6, -4.05, 4.05, 32.05, 4.05, '#d4a687')             # shaved top tone
c.box(-4.4, 27, 0, -4.0, 28.2, 1, '#191919', 0.0)                  # earpiece
c.box(-4.3, 23.5, -0.2, -4.1, 27, 0.2, '#e6e6e6', 0.0)
chars.append(c)

# 5. Dzieciak w kapturze ---------------------------------------------------
c = Char('Bluza', 'Nastolatek w za dużej bluzie z kapturem,\nsłuchawki na szyi, deskorolkowe buty.', 'chowający')
skin = '#f0c9a8'
legs(c, '#355b8c', '#2a2a2a', cuff='#e9e6df')
c.box(-4.3, 11.5, -2.3, 4.3, 24, 2.3, '#6b3fa0')                   # hoodie (baggy)
c.box(-3, 13, 2.3, 3, 16.5, 2.45, '#5a3388')                        # kangaroo pocket
c.box(-1, 18, 2.3, -0.6, 22, 2.4, '#e9e6df', 0.0).box(0.6, 18, 2.3, 1, 22, 2.4, '#e9e6df', 0.0)  # strings
arms(c, '#6b3fa0', skin, sleeve_len=12)
for side in (-1, 1):
    x0, x1 = (-8.3, -3.7) if side < 0 else (3.7, 8.3)
    c.g((x0 + 2 if side < 0 else x1 - 2, 22, 0), (0, 0, -7 * side)).box(x0, 11.5, -2.3, x1, 13.5, 2.3, '#5a3388').end()
face(c, skin, brow='#5c3b22', mouth='#a05a4a')
c.box(-4.6, 25, -4.6, 4.6, 32.8, -3.6, '#6b3fa0')                   # hood back
c.box(-4.6, 32, -4.6, 4.6, 32.8, 4.6, '#6b3fa0')                    # hood top
c.box(-4.6, 25, -4.6, -4.0, 32.8, 4.6, '#6b3fa0').box(4.0, 25, -4.6, 4.6, 32.8, 4.6, '#6b3fa0')
c.box(-4.6, 31, 3.9, 4.6, 32.8, 4.6, '#5a3388')                     # hood rim
c.box(-4.05, 29.5, 3.95, 4.05, 31, 4.1, '#7a4d2a')                  # fringe
c.box(-5, 22.6, -1.5, 5, 24.6, 3.2, '#202022')                      # headphones band
c.box(-5.3, 22, 1.4, -3.8, 25, 3.6, '#e04a4a').box(3.8, 22, 1.4, 5.3, 25, 3.6, '#e04a4a')
chars.append(c)

# 6. Rzeźnik (szukający) ----------------------------------------------------
c = Char('Rzeźnik', 'Maska gazowa, gumowy fartuch, żółte\nrękawice. Słychać go zanim go widać.', 'szukający')
skin = '#b88e74'
legs(c, '#3d3a35', '#1a1816', shoe_h=4)
c.box(-4.2, 2.5, -2.2, 4.2, 4, 2.6, '#14120f')                      # boot tops
c.box(-4, 12, -2, 4, 24, 2, '#5c5a54')                             # shirt
c.box(-3.6, 6, 2.0, 3.6, 22, 2.25, '#7d6a52')                       # apron
c.box(-3.6, 6, 2.0, 3.6, 22, 2.25, '#7d6a52')
for (x, y, w, h) in ((-2, 9, 2, 2), (1, 13, 2, 3), (-3, 16, 1, 1), (0, 7, 1, 2), (2, 19, 1, 1)):
    c.box(x, y, 2.25, x + w, y + h, 2.32, '#6e1414', 0.1)              # stains
c.box(-2.5, 22, 2.0, -1.8, 24, 2.3, '#4b3f30').box(1.8, 22, 2.0, 2.5, 24, 2.3, '#4b3f30')
c.box(-4.2, 15, -2.2, 4.2, 15.8, 2.2, '#4b3f30')                    # apron strings
arms(c, '#5c5a54', skin, sleeve_len=8, glove='#d3b12c')
for side in (-1, 1):
    x0, x1 = (-8, -4) if side < 0 else (4, 8)
    c.g((x0 + 2 if side < 0 else x1 - 2, 22, 0), (0, 0, -7 * side)).box(x0 - 0.1, 12, -2.1, x1 + 0.1, 19, 2.1, '#d3b12c').end()
c.box(-4, 24, -4, 4, 32, 4, '#3a3a3c')                              # hood/cap under mask
c.box(-4.2, 24, -1, 4.2, 31, 4.3, '#2b2c2e')                        # gas mask
c.box(-3.2, 27.2, 4.3, -0.8, 29.6, 4.5, '#9fb7b0', 0.0).box(0.8, 27.2, 4.3, 3.2, 29.6, 4.5, '#9fb7b0', 0.0)
c.box(-3.4, 27, 4.25, -0.6, 29.8, 4.35, '#151515', 0.0).box(0.6, 27, 4.25, 3.4, 29.8, 4.35, '#151515', 0.0)
c.box(-1.5, 24.2, 4.3, 1.5, 26.6, 6.2, '#232325')                    # filter snout
c.box(-1.1, 24.6, 6.2, 1.1, 26.2, 6.4, '#5d5f62', 0.0)
c.box(-5.8, 23.6, 2, -4.2, 26, 4.2, '#4e5a3c').box(4.2, 23.6, 2, 5.8, 26, 4.2, '#4e5a3c')   # side filters
c.box(-4.3, 29.2, -4.3, 4.3, 29.8, 4.35, '#1c1c1c')                   # strap
chars.append(c)

# ---------------- sheet ----------------
FONT = 'C:/Windows/Fonts/segoeuib.ttf'
FONT2 = 'C:/Windows/Fonts/segoeui.ttf'
fT = ImageFont.truetype(FONT, 40); fD = ImageFont.truetype(FONT2, 22); fR = ImageFont.truetype(FONT, 18); fH = ImageFont.truetype(FONT, 54)

def bg(w, h):
    y = np.linspace(0, 1, h)[:, None]
    top = np.array([38, 40, 46]); bot = np.array([18, 19, 22])
    g = top * (1 - y[..., None]) + bot * y[..., None]
    g = np.repeat(g, w, axis=1)
    noise = np.random.default_rng(3).normal(0, 3, (h, w, 1))
    return Image.fromarray(np.clip(g + noise, 0, 255).astype(np.uint8), 'RGB')

def card(ch, idx):
    W, H = 1000, 900
    im = bg(W, H)
    d = ImageDraw.Draw(im)
    # floor ellipse shadow
    for cx in (270, 730):
        sh = Image.new('L', (W, H), 0); ImageDraw.Draw(sh).ellipse((cx - 120, 712, cx + 120, 752), fill=150)
        sh = sh.filter(ImageFilter.GaussianBlur(12))
        im.paste((8, 8, 10), (0, 0), sh)
    f = render(ch, -28); b = render(ch, 152)
    im.paste(f, (270 - 260, 60), f); im.paste(b, (730 - 260, 60), b)
    d.text((40, 24), f'{idx}. {ch.name}', font=fT, fill=(235, 235, 235))
    col = (226, 92, 72) if ch.role == 'szukający' else (110, 190, 140)
    tw = d.textlength(ch.role.upper(), font=fR)
    d.rounded_rectangle((W - 60 - tw, 34, W - 40, 64), 6, outline=col, width=2)
    d.text((W - 50 - tw, 37), ch.role.upper(), font=fR, fill=col)
    d.text((40, 780), ch.desc, font=fD, fill=(190, 192, 198), spacing=6)
    d.text((262, 735), 'przód', font=fR, fill=(110, 112, 118)); d.text((722, 735), 'tył', font=fR, fill=(110, 112, 118))
    return im

cards = []
for i, ch in enumerate(chars, 1):
    cd = card(ch, i); cd.save(os.path.join(OUT, f'{i}_{ch.name}.png')); cards.append(cd)

# overview: all six front, lineup
W, H = 2400, 1000
im = bg(W, H); d = ImageDraw.Draw(im)
d.text((50, 30), 'Hide and Seek - szkice postaci (test)', font=fH, fill=(235, 235, 235))
for i, ch in enumerate(chars):
    cx = 200 + i * 400
    sh = Image.new('L', (W, H), 0); ImageDraw.Draw(sh).ellipse((cx - 120, 852, cx + 120, 892), fill=150)
    im.paste((8, 8, 10), (0, 0), sh.filter(ImageFilter.GaussianBlur(12)))
    r = render(ch, -22 + (i - 2.5) * 6)
    im.paste(r, (cx - 260, 200), r)
    tw = d.textlength(ch.name, font=fT); d.text((cx - tw / 2, 905), ch.name, font=fT, fill=(230, 230, 230))
im.save(os.path.join(OUT, '0_wszystkie.png'))
print('ok')
