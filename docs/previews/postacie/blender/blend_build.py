# Run: blender -b -P blend_build.py -- <outdir>
import sys, os, math
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import defs

OUT = sys.argv[sys.argv.index('--') + 1]
os.makedirs(OUT, exist_ok=True)

# rig split per model: shoulder |x| threshold, hip y, neck y
RIG = {
    'Low-poly':        dict(sh=0.19, hip=0.95, neck=1.53),
    'Manekin':         dict(sh=0.19, hip=0.96, neck=1.50),
    'Szmaciana lalka': dict(sh=0.17, hip=0.80, neck=1.27),
    'Fasolka':         dict(sh=0.26, hip=0.45, neck=9.0),
    'Robot':           dict(sh=0.20, hip=0.88, neck=1.50),
    'Maskotka':        dict(sh=0.20, hip=0.86, neck=1.50),
}

def to_b(p):  # mine: x right(viewer), y up, z front  ->  blender: x, y back, z up (front = -Y)
    return np.stack([p[..., 0], -p[..., 2], p[..., 1]], -1)

def part_of(c, r):
    x, y = c[0], c[1]
    if abs(x) >= r['sh'] and y > 0.3 * r['hip']: return 'Arm.R' if x < 0 else 'Arm.L'
    if y < r['hip'] and abs(x) > 0.03: return 'Leg.R' if x < 0 else 'Leg.L'
    if y > r['neck']: return 'Head'
    return 'Torso'

def pivot(part, r):
    if part == 'Head': return (0, r['neck'], 0)
    if part.startswith('Arm'): return ((-1 if part.endswith('R') else 1) * (r['sh'] + 0.03), min(r['neck'], 2) - 0.08 if r['neck'] < 5 else 1.0, 0)
    if part.startswith('Leg'): return ((-1 if part.endswith('R') else 1) * 0.11, r['hip'], 0)
    return (0, r['hip'], 0)

MATS = {}
def mat(col):
    key = tuple(np.round(col, 3))
    if key in MATS: return MATS[key]
    m = bpy.data.materials.new('M_%02x%02x%02x' % tuple(int(c * 255) for c in col))
    m.use_nodes = True
    b = m.node_tree.nodes['Principled BSDF']
    lin = [((c + 0.055) / 1.055) ** 2.4 if c > 0.04045 else c / 12.92 for c in col]
    b.inputs['Base Color'].default_value = (*lin, 1)
    b.inputs['Roughness'].default_value = 0.72
    MATS[key] = m
    return m

def build(model, offset=(0, 0, 0), coll=None):
    r = RIG[model.name]
    ymin = min(float(V[..., 1].min()) for V, _, _ in model.prims)
    offset = (offset[0], offset[1] - ymin, offset[2])
    groups = {}
    for V, col, smooth in model.prims:
        c = V.reshape(-1, 3).mean(0)
        groups.setdefault(part_of(c, r), []).append((V, col, smooth))
    objs = []
    for part, prims in groups.items():
        pv = np.array(pivot(part, r), float)
        bm = bmesh.new()
        mats = []
        for V, col, smooth in prims:
            m_ = mat(col)
            if m_ not in mats: mats.append(m_)
            mi = mats.index(m_)
            P = to_b(V - pv)
            start = len(bm.verts)
            vs = [bm.verts.new(tuple(p)) for p in P.reshape(-1, 3)]
            new_faces = []
            for t in range(len(V)):
                try:
                    f = bm.faces.new((vs[3 * t], vs[3 * t + 2], vs[3 * t + 1]))
                except ValueError:
                    continue
                f.material_index = mi; f.smooth = smooth
                new_faces.append(f)
            # weld this primitive only (keeps separate parts separate)
            bmesh.ops.remove_doubles(bm, verts=vs, dist=1e-5)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        me = bpy.data.meshes.new(f'{model.name}_{part}')
        bm.to_mesh(me); bm.free()
        for m_ in mats: me.materials.append(m_)
        ob = bpy.data.objects.new(f'{part}', me)
        ob.location = Vector(tuple(to_b(pv + np.array(offset, float))))
        (coll or bpy.context.scene.collection).objects.link(ob)
        bpy.context.view_layer.objects.active = ob
        ob.select_set(True)
        if any(s for _, _, s in prims):
            try: bpy.ops.object.shade_smooth_by_angle(angle=math.radians(40))
            except Exception: pass
        ob.select_set(False)
        objs.append(ob)
    return objs

def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)

def setup_scene(lineup=False):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    try:
        sc.eevee.use_shadows = True; sc.eevee.use_raytracing = True
    except Exception: pass
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('W'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.035, 0.037, 0.045, 1)
    w.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    # shadow catcher floor
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 0, 0))
    fl = bpy.context.active_object
    fm = bpy.data.materials.new('Floor'); fm.use_nodes = True
    fb = fm.node_tree.nodes['Principled BSDF']; fb.inputs['Base Color'].default_value = (0.012, 0.013, 0.016, 1); fb.inputs['Roughness'].default_value = 0.85
    fl.data.materials.append(fm)
    def light(name, typ, loc, energy, size, col=(1, 1, 1)):
        d = bpy.data.lights.new(name, typ); d.energy = energy; d.color = col
        if typ == 'AREA': d.size = size
        o = bpy.data.objects.new(name, d); sc.collection.objects.link(o); o.location = loc
        con = o.constraints.new('TRACK_TO'); con.track_axis = 'TRACK_NEGATIVE_Z'; con.up_axis = 'UP_Y'
        tgt = bpy.data.objects.get('Target') or bpy.data.objects.new('Target', None)
        if tgt.name not in sc.collection.objects: sc.collection.objects.link(tgt)
        tgt.location = (0, 0, 1.0); con.target = tgt
    k = 4 if lineup else 1
    kl = 1.0 if lineup else 0.6
    light('Key', 'AREA', (-3 * k, -4, 4.5), 650 * k * kl, 3 * k, (1, 0.95, 0.88))
    light('Fill', 'AREA', (4 * k, -3, 2), 220 * k, 4 * k, (0.8, 0.88, 1))
    light('Rim', 'AREA', (2 * k, 4, 3.5), 700 * k * kl * kl, 2.5 * k, (0.85, 0.9, 1))

def camera(yaw_deg, ortho, res, target=(0, 0, 1.0)):
    sc = bpy.context.scene
    cd = bpy.data.cameras.new('Cam'); cd.type = 'ORTHO'; cd.ortho_scale = ortho
    cam = bpy.data.objects.new('Cam', cd); sc.collection.objects.link(cam); sc.camera = cam
    yaw = math.radians(yaw_deg); dist = 12
    cam.location = (target[0] + dist * math.sin(yaw), target[1] - dist * math.cos(yaw), target[2] + dist * math.tan(math.radians(8)))
    con = cam.constraints.new('TRACK_TO'); con.track_axis = 'TRACK_NEGATIVE_Z'; con.up_axis = 'UP_Y'
    t = bpy.data.objects.new('CamT', None); sc.collection.objects.link(t); t.location = target; con.target = t
    sc.render.resolution_x, sc.render.resolution_y = res
    return cam

models = defs.models
from bpy_extras import io_utils

for i, md in enumerate(models, 1):
    clear()
    objs = build(md)
    safe = md.name.replace(' ', '_')
    # export FBX (parts as separate objects, origin = joint)
    for o in bpy.data.objects: o.select_set(o in objs)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, f'{i}_{safe}.fbx'), use_selection=True,
                             apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', bake_space_transform=True,
                             object_types={'MESH'}, mesh_smooth_type='FACE')
    setup_scene()
    for tag, yaw in (('front', -30), ('back', 150)):
        cam = camera(yaw, 3.05, (900, 1200), target=(0, 0, 1.3))
        bpy.context.scene.render.filepath = os.path.join(OUT, f'{i}_{safe}_{tag}.png')
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(bpy.data.objects['CamT']); bpy.data.objects.remove(cam)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, f'{i}_{safe}.blend'))

# lineup
clear()
for i, md in enumerate(models):
    build(md, offset=(-3.0 + i * 1.2, 0, 0))
setup_scene(lineup=True)
camera(-14, 7.6, (2400, 1000), target=(0, 0, 1.15))
bpy.context.scene.render.filepath = os.path.join(OUT, 'lineup.png')
bpy.ops.render.render(write_still=True)
print('DONE')
