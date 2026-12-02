# Low Poly Human Mesh (Comp-3 Interactive, CC0) -> skinned mesh data fitted to the blocky character rig.
# Run: blender -b --factory-startup -P build_mesh.py -- Humanoid.fbx NonOverlapping.png out.json
# Output (Unity coordinates: +X right, +Y up, +Z forward, feet at y = 0): one entry per renderer part
# (Torso, Head, ArmR, ArmL, LegR, LegL), flat-shaded (3 vertices per triangle), up to 2 bones per vertex.
# The arms are swung down from the A-pose and every region is moved so its joints sit on the blocky joints
# (BlockyCharacter.*Rest), so the mesh can be skinned straight onto the blocky joint transforms.
import bpy, bmesh, sys, json, math
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:]
SRC, TEX, OUT = argv
PX = 1.8 / 32.0
BONES = ["Torso", "Head", "ShoulderR", "ElbowR", "ShoulderL", "ElbowL", "HipR", "KneeR", "HipL", "KneeL"]
B = {n: i for i, n in enumerate(BONES)}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=SRC)
o = [o for o in bpy.data.objects if o.name == 'HumanoidBase_NotOverlapping'][0]
img = bpy.data.images.load(TEX)
W, H = img.size
PIX = list(img.pixels)


def samp(u, v):
    x = min(W - 1, max(0, int(u * W))); y = min(H - 1, max(0, int(v * H))); i = (y * W + x) * 4
    return tuple(int(PIX[i + k] * 255 + 0.5) for k in range(3))


def region(c, x):
    r, g, b = c
    side = 'R' if x > 0 else 'L'
    if g > 230 and b > 200 and r < 120: return 'Torso'
    if r > 240 and 190 < g < 225 and 150 < b < 190: return 'Head'
    if (g > 230 and b < 40) or (b > 200 and r < 140 and g < 100): return 'Arm' + side  # upper arm / hand islands
    if r > 240 and (g < 160) and b > 80: return 'Leg' + side                          # pink / red legs
    if r > 240 and 80 < g < 130 and b < 30: return 'Leg' + side                        # orange feet
    if r > 230 and g > 230 and b > 230: return 'Leg' + side                            # white soles
    return 'Torso'


def U(w):  # Blender world -> Unity
    return Vector((-w.x, w.z, -w.y))


bm = bmesh.new(); bm.from_mesh(o.data)
bmesh.ops.triangulate(bm, faces=bm.faces[:])
uvl = bm.loops.layers.uv.active
mw = o.matrix_world
tris = []
for f in bm.faces:
    uvs = [l[uvl].uv.copy() for l in f.loops]
    pos = [U(mw @ l.vert.co) for l in f.loops]
    cu = sum(u.x for u in uvs) / 3; cv = sum(u.y for u in uvs) / 3
    cen = sum(pos, Vector()) / 3
    tris.append((pos, uvs, region(samp(cu, cv), cen.x), [l.vert.index for l in f.loops]))

# Regions touching each vertex (seams).
vreg = {}
for pos, uvs, reg, vi in tris:
    for i in vi: vreg.setdefault(i, set()).add(reg)

# ---- model joints (measured on the mesh) and blocky joints
HIP_Y, KNEE_Y, ANKLE_Y, NECK_Y = 0.86, 0.51, 0.08, 1.52
arm_pts = {s: [p for pos, uvs, reg, vi in tris if reg == 'Arm' + s for p in pos] for s in 'RL'}
PS, AXIS, ALEN = {}, {}, {}
for s in 'RL':
    sg = 1 if s == 'R' else -1
    pts = arm_pts[s]
    tip = max(pts, key=lambda p: p.x * sg)
    root = [p for p in pts if abs(p.x) < 0.22]
    ps = sum(root, Vector()) / len(root)
    PS[s] = ps
    AXIS[s] = (tip - ps).normalized()
    ALEN[s] = (tip - ps).length
    print("ARM", s, "pivot", tuple(round(v, 3) for v in ps), "tip", tuple(round(v, 3) for v in tip), "len %.3f" % ALEN[s])

J = {
    'Torso': Vector((0, 12 * PX, 0)), 'Head': Vector((0, 24 * PX, 0)),
    'ShoulderR': Vector((6 * PX, 22 * PX, 0)), 'ElbowR': Vector((6 * PX, 18 * PX, 0)),
    'ShoulderL': Vector((-6 * PX, 22 * PX, 0)), 'ElbowL': Vector((-6 * PX, 18 * PX, 0)),
    'HipR': Vector((2 * PX, 12 * PX, 0)), 'KneeR': Vector((2 * PX, 6 * PX, 0)),
    'HipL': Vector((-2 * PX, 12 * PX, 0)), 'KneeL': Vector((-2 * PX, 6 * PX, 0)),
}
ARM_LEN = 10 * PX            # blocky: shoulder joint -> end of the hand
ELBOW_AT = 4 * PX / ARM_LEN  # share of the arm length
ARM_CROSS = 1.3              # chunkier arms
TORSO_X = 1.15


def map_torso(p):
    return Vector((p.x * TORSO_X, J['Torso'].y + (p.y - HIP_Y) * (J['Head'].y - J['Torso'].y) / (NECK_Y - HIP_Y), p.z * 1.05))


def map_head(p):
    d = Vector((p.x * TORSO_X, p.y - NECK_Y, p.z))
    return Vector((0, J['Head'].y, 0)) + d * 1.22


def map_leg(p):
    y = p.y
    if y >= KNEE_Y: y2 = J['KneeR'].y + (y - KNEE_Y) * (J['HipR'].y - J['KneeR'].y) / (HIP_Y - KNEE_Y)
    elif y >= ANKLE_Y: y2 = 0.06 + (y - ANKLE_Y) * (J['KneeR'].y - 0.06) / (KNEE_Y - ANKLE_Y)
    else: y2 = y * 0.75
    return Vector((p.x * 1.12, y2, p.z))


def arm_param(p, s):
    return (p - PS[s]).dot(AXIS[s]) / ALEN[s]


def map_arm(p, s):
    sg = 1 if s == 'R' else -1
    d = p - PS[s]
    a = d.dot(AXIS[s])
    perp = d - AXIS[s] * a
    down = Vector((0, -1, 0))
    ang = math.atan2(AXIS[s].cross(down).z, AXIS[s].dot(down))  # rotation about Z taking the axis to 'down'
    c, sn = math.cos(ang), math.sin(ang)
    pr = Vector((perp.x * c - perp.y * sn, perp.x * sn + perp.y * c, perp.z))
    off = Vector((-0.045 * sg, 0.03, 0))
    return J['Shoulder' + s] + off + down * (a / ALEN[s] * ARM_LEN) + pr * ARM_CROSS


def leg_weights(y2, s):
    k = J['Knee' + s].y
    t = min(1, max(0, (y2 - (k - 0.035)) / 0.07))
    return [(B['Hip' + s], t), (B['Knee' + s], 1 - t)]


def arm_weights(p, s):
    t = arm_param(p, s)
    e = min(1, max(0, (t - (ELBOW_AT - 0.05)) / 0.1))
    return [(B['Shoulder' + s], 1 - e), (B['Elbow' + s], e)]


def vertex(p, reg, regs):
    """Mapped position and bone weights of a model vertex seen from a triangle of region reg."""
    if reg.startswith('Arm'):
        s = reg[-1]
        q = map_arm(p, s)
        w = arm_weights(p, s)
        if 'Torso' in regs: w = [(B['Shoulder' + s], 0.6), (B['Torso'], 0.4)]
        return q, w
    if reg.startswith('Leg'):
        s = reg[-1]
        q = map_leg(p)
        w = leg_weights(q.y, s)
        if 'Torso' in regs: w = [(B['Hip' + s], 0.5), (B['Torso'], 0.5)]
        return q, w
    if reg == 'Head':
        q = map_head(p)
        return q, ([(B['Head'], 0.5), (B['Torso'], 0.5)] if 'Torso' in regs else [(B['Head'], 1.0)])
    # torso: seam vertices take the neighbour's mapping so the surface stays closed
    for r in regs:
        if r.startswith('Arm'): return vertex(p, r, regs)
        if r.startswith('Leg'): return vertex(p, r, regs)
        if r == 'Head': return vertex(p, r, regs)
    return map_torso(p), [(B['Torso'], 1.0)]


parts = {n: {"name": n, "pos": [], "uv": [], "bi": [], "bw": [], "tri": []} for n in ["Torso", "Head", "ArmR", "ArmL", "LegR", "LegL"]}
flip_votes = [0, 0]
for pos, uvs, reg, vi in tris:
    part = parts[reg]
    qs = []
    for p, uv, i in zip(pos, uvs, vi):
        q, w = vertex(p, reg, vreg[i])
        qs.append(q)
        w = sorted(w, key=lambda x: -x[1])[:2] + [(0, 0.0)] * 2
        w = w[:2]
        tot = sum(x[1] for x in w) or 1
        part["pos"] += [round(q.x, 5), round(q.y, 5), round(q.z, 5)]
        part["uv"] += [round(uv.x, 5), round(uv.y, 5)]
        part["bi"] += [w[0][0], w[1][0]]
        part["bw"] += [round(w[0][1] / tot, 4), round(w[1][1] / tot, 4)]
    n = (qs[1] - qs[0]).cross(qs[2] - qs[0])
    cen = sum(qs, Vector()) / 3
    # outward = away from the vertical body axis of the part
    ref = Vector((0, cen.y, 0)) if reg in ('Torso', 'Head') else Vector((cen.x, cen.y, 0)) if reg.startswith('Arm') else Vector((cen.x, cen.y, 0))
    out = cen - ref
    if out.length > 1e-4 and n.length > 1e-9: flip_votes[0 if n.dot(out) > 0 else 1] += 1
    base = len(part["pos"]) // 3 - 3
    part["tri"] += [base, base + 1, base + 2]

print("WINDING votes outward/inward (Unity cross):", flip_votes)
flip = flip_votes[1] > flip_votes[0]  # Unity front faces are clockwise: cross(b-a, c-a) points OUT of them
if flip:
    for part in parts.values():
        t = part["tri"]
        for k in range(0, len(t), 3): t[k + 1], t[k + 2] = t[k + 2], t[k + 1]
print("flipped:", flip)

allpos = [v for p in parts.values() for v in p["pos"]]
ys = allpos[1::3]
print("height %.3f..%.3f" % (min(ys), max(ys)))
for p in parts.values(): print("PART", p["name"], len(p["pos"]) // 3, "verts")
json.dump({"bones": BONES, "parts": list(parts.values())}, open(OUT, 'w'))
print("WROTE", OUT)
