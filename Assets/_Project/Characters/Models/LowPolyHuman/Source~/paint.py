# Paints the 3 looks of the low poly human (512x512, point-filtered in the game).
# Run: python paint.py LowPolyHumanMesh.json NonOverlapping.png <out dir>
# Every texel knows its island (colour of the original UV layout) and its 3D position on the fitted mesh
# (rasterised from the triangles), so the clothes are painted by body height / side like on a real figure.
import json, sys, os, math, random
from PIL import Image

MESH, LAYOUT, OUT = sys.argv[1:4]
N = 512
mesh = json.load(open(MESH))
lay = Image.open(LAYOUT).convert('RGB')
LW, LH = lay.size
lpx = lay.load()


def island(u, v):
    r, g, b = lpx[min(LW - 1, int(u * LW)), min(LH - 1, int((1 - v) * LH))]
    if g > 230 and b > 200 and r < 120: return 'torso'
    if r > 200 and 150 < g < 230 and 120 < b < 200: return 'head'
    if r < 80 and g < 80 and b < 80: return 'line'  # face drawing
    if g > 230 and b < 40: return 'arm'
    if b > 200 and g < 100: return 'hand'
    if r > 240 and 80 < g < 130 and b < 30: return 'foot'
    if r > 230 and g > 230 and b > 230: return 'sole'
    if r > 240 and b > 80: return 'leg'
    return None


# ---- rasterise positions
pos = [[None] * N for _ in range(N)]
for part in mesh['parts']:
    P, UV, T = part['pos'], part['uv'], part['tri']
    for k in range(0, len(T), 3):
        ids = T[k:k + 3]
        uv = [(UV[i * 2] * N, (1 - UV[i * 2 + 1]) * N) for i in ids]
        p3 = [(P[i * 3], P[i * 3 + 1], P[i * 3 + 2]) for i in ids]
        (x0, y0), (x1, y1), (x2, y2) = uv
        den = (y1 - y2) * (x0 - x2) + (x2 - x1) * (y0 - y2)
        if abs(den) < 1e-9: continue
        for ty in range(max(0, int(min(y0, y1, y2)) - 1), min(N, int(max(y0, y1, y2)) + 2)):
            for tx in range(max(0, int(min(x0, x1, x2)) - 1), min(N, int(max(x0, x1, x2)) + 2)):
                px, py = tx + 0.5, ty + 0.5
                a = ((y1 - y2) * (px - x2) + (x2 - x1) * (py - y2)) / den
                b = ((y2 - y0) * (px - x2) + (x0 - x2) * (py - y2)) / den
                c = 1 - a - b
                if min(a, b, c) < -0.02: continue
                pos[ty][tx] = tuple(a * p3[0][j] + b * p3[1][j] + c * p3[2][j] for j in range(3))


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c)


def noise(x, y, z, s=1.0):
    return math.sin(x * 91.7 * s + y * 37.3 * s) * math.sin(z * 53.1 * s + y * 71.9 * s)


LOOKS = {
    'Dres': dict(skin=(232, 186, 150), hair=(40, 30, 24), top=(28, 36, 70), stripe=(235, 235, 240), pants=(28, 36, 70),
                 shoe=(236, 236, 236), soleC=(60, 60, 60), sleeves='long', hair_len=0.0, beard=False, pstripe=True, zip=True),
    'Robotnik': dict(skin=(214, 160, 120), hair=(92, 58, 30), top=(150, 150, 146), stripe=(255, 120, 20), pants=(44, 70, 120),
                     shoe=(80, 50, 28), soleC=(30, 24, 20), sleeves='short', hair_len=0.0, beard=True, vest=True, pstripe=False),
    'Kurtka': dict(skin=(150, 104, 74), hair=(220, 190, 110), top=(170, 30, 36), stripe=(40, 40, 40), pants=(52, 80, 130),
                   shoe=(24, 24, 26), soleC=(230, 230, 230), sleeves='long', hair_len=0.06, beard=False, hood=True, pstripe=False),
}

HEAD_EYE_Y, EYE_X = 1.562, 0.05


def paint(look, u, v, p):
    isl = island(u, v)
    if isl is None: return None
    x, y, z = p if p else (0, 1, 0)
    L = look
    n = noise(x, y, z) * 0.06
    if isl in ('head', 'line'):
        front = z > 0.02
        # hair
        top = 1.615 if front else (1.56 if z > -0.05 else 1.47 - L['hair_len'])
        if y > top + 0.01 * math.sin(x * 60): return shade(L['hair'], 1 + n)
        if not front or y < 1.43:
            if L.get('hood') and y < 1.43: return shade(L['top'], 0.9 + n)
            return shade(L['skin'], 0.97 + n * 0.5)
        ax = abs(x)
        # eyes
        if abs(y - HEAD_EYE_Y) < 0.012 and abs(ax - EYE_X) < 0.02:
            return (25, 25, 30) if abs(ax - EYE_X) < 0.008 else (245, 245, 240)
        if abs(y - (HEAD_EYE_Y + 0.027)) < 0.006 and abs(ax - EYE_X) < 0.024: return shade(L['hair'], 0.8)  # brows
        if abs(y - 1.495) < 0.005 and ax < 0.03: return (120, 50, 50)  # mouth
        if ax < 0.01 and 1.515 < y < 1.55: return shade(L['skin'], 0.82)  # nose shadow
        if L['beard'] and y < 1.51 and z > 0.03: return shade(L['hair'], 0.9 + n)
        return shade(L['skin'], 1 + n * 0.5)
    if isl == 'hand':
        return shade(L['skin'], 0.95 + n)
    if isl == 'arm':
        if L['sleeves'] == 'short' and y < 1.12: return shade(L['skin'], 0.95 + n)
        if y < 0.875: return shade(L['top'], 0.75 + n)  # cuff
        side = x > 0
        if L.get('zip') and abs(z) < 0.03 and abs(x) > 0.335: return L['stripe']  # stripe down the outside
        return shade(L['top'], 1 + n)
    if isl == 'torso':
        if y < 0.755:
            if y > 0.725: return (30, 26, 22) if not L.get('zip') else shade(L['top'], 0.7)  # belt / waistband
            return shade(L['pants'], 1 + n)
        if L.get('vest') and not (abs(x) > 0.12 and y > 1.1):
            if abs(y - 0.98) < 0.025 or abs(y - 1.12) < 0.025: return (230, 230, 210)  # reflective bands
            return shade(L['stripe'], 1 + n)
        if L.get('zip') and z > 0.05 and abs(x) < 0.008: return (180, 180, 190)
        if L.get('hood') and z < -0.06 and y > 1.2: return shade(L['top'], 0.82 + n)  # hood lying on the back
        if L.get('hood') and z > 0.05 and y > 1.0 and abs(x) > 0.035 and abs(x) < 0.05 and y < 1.25: return (230, 230, 230)  # strings
        if L.get('hood') and z > 0.05 and 0.82 < y < 0.95 and abs(x) < 0.11: return shade(L['top'], 0.8)  # pocket
        return shade(L['top'], 1 + n)
    if isl == 'leg':
        if L['pstripe'] and abs(z) < 0.025 and abs(x) > 0.15: return L['stripe']
        if y < 0.1: return shade(L['pants'], 0.75)
        if L.get('hood') and abs(y - 0.35) < 0.04: return shade(L['pants'], 1.12 + n)  # worn jeans knees
        return shade(L['pants'], 1 + n)
    if isl == 'foot':
        return shade(L['shoe'], 1 + n * 0.5)
    if isl == 'sole':
        return L['soleC']
    return None


def dilate(img, mask, rounds=6):
    px = img.load()
    for _ in range(rounds):
        add = []
        for y in range(N):
            for x in range(N):
                if mask[y][x]: continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < N and 0 <= yy < N and mask[yy][xx]:
                        add.append((x, y, px[xx, yy])); break
        for x, y, c in add:
            px[x, y] = c; mask[y][x] = True


os.makedirs(OUT, exist_ok=True)
for i, (name, look) in enumerate(LOOKS.items(), 1):
    img = Image.new('RGB', (N, N), (0, 0, 0))
    px = img.load()
    mask = [[False] * N for _ in range(N)]
    for ty in range(N):
        for tx in range(N):
            u, v = (tx + 0.5) / N, 1 - (ty + 0.5) / N
            c = paint(look, u, v, pos[ty][tx])
            if c is not None and pos[ty][tx] is not None:
                px[tx, ty] = c; mask[ty][tx] = True
    dilate(img, mask)
    img.save(os.path.join(OUT, f'LowPolyHuman_{i}.png'))
    print('wrote', name)
