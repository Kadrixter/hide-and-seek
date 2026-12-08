using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Rig joint a wearable box hangs on (the same joints the Klocek 2.0 body parts use).</summary>
    public enum WearJoint : byte
    {
        Body, Pelvis, Head,
        UpperArmR, LowerArmR, UpperArmL, LowerArmL,
        UpperLegR, LowerLegR, UpperLegL, LowerLegL,
        /// <summary>Cloth hanging from the hips (apron skirt, robe skirt): bent at run time, see <see cref="WearFlap"/>.</summary>
        Flap,
        Count,
    }

    /// <summary>
    /// Collects the bevelled boxes of one wearable, sorted by the joint they ride on. Boxes are given in
    /// character-root space at rest (feet at 0, +X = the character's right, +Z forward; the numbers of
    /// <see cref="KlocekShape"/>), so a sleeve is written around the arm where the arm hangs and simply becomes a
    /// child of the shoulder: it bends, swings and falls off with it in every animation.
    /// </summary>
    public sealed class KlocekWearBuilder
    {
        readonly KlocekMeshBuilder[] parts = new KlocekMeshBuilder[(int)WearJoint.Count];
        readonly WearSlot slot;

        public KlocekWearBuilder(WearSlot slot) => this.slot = slot;

        /// <summary>How the shapes on <see cref="WearJoint.Flap"/> hang and move (set by the item that has any).</summary>
        public WearFlap? Flap;

        /// <summary>Every box added so far, in root space (centre, size, bevel): the z-fighting check reads these.</summary>
        public readonly List<(Vector3 center, Vector3 size, float bevel, WearJoint joint, WearTone tone)> Placed = new List<(Vector3, Vector3, float, WearJoint, WearTone)>();

        const float Px = BlockyCharacter.PixelSize;

        /// <summary>Rest position of a joint in root space (the origin of the meshes hanging on it; arms: the shifted joint).</summary>
        public static Vector3 Origin(WearJoint j)
        {
            Vector3 pelvis = BlockyCharacter.PelvisRest;
            // The arms are drawn shifted against the torso (KlocekShape.ArmShift, applied per frame by KlocekDresser
            // like KlocekSkin does): their meshes hang on the shifted joint line.
            Vector3 shoulderR = pelvis + BlockyCharacter.ShoulderRightRest + KlocekShape.ArmShift;
            Vector3 hipR = pelvis + BlockyCharacter.HipRightRest;
            switch (j)
            {
                case WearJoint.Head: return pelvis + BlockyCharacter.NeckRest;
                case WearJoint.UpperArmR: return shoulderR;
                case WearJoint.LowerArmR: return shoulderR + BlockyCharacter.ElbowRest;
                case WearJoint.UpperArmL: return Mirror(shoulderR);
                case WearJoint.LowerArmL: return Mirror(shoulderR + BlockyCharacter.ElbowRest);
                case WearJoint.UpperLegR: return hipR;
                case WearJoint.LowerLegR: return hipR + BlockyCharacter.KneeRest;
                case WearJoint.UpperLegL: return Mirror(hipR);
                case WearJoint.LowerLegL: return Mirror(hipR + BlockyCharacter.KneeRest);
                default: return pelvis; // Body, Pelvis
            }
        }

        static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        /// <summary>The joint on the other side (central joints stay).</summary>
        public static WearJoint Other(WearJoint j) => j switch
        {
            WearJoint.UpperArmR => WearJoint.UpperArmL,
            WearJoint.LowerArmR => WearJoint.LowerArmL,
            WearJoint.UpperArmL => WearJoint.UpperArmR,
            WearJoint.LowerArmL => WearJoint.LowerArmR,
            WearJoint.UpperLegR => WearJoint.UpperLegL,
            WearJoint.LowerLegR => WearJoint.LowerLegL,
            WearJoint.UpperLegL => WearJoint.UpperLegR,
            WearJoint.LowerLegL => WearJoint.LowerLegR,
            _ => j,
        };

        /// <summary>One box: centre (cx, cy, cz) and size (w, h, d) in root space at rest.</summary>
        public void Box(WearJoint joint, float cx, float cy, float cz, float w, float h, float d, float bevel, WearTone tone)
        {
            // Layering rule for soles: a box whose underside lies in the plane of an earlier box's underside (and over its
            // footprint) is made 3 mm deeper, so the two undersides never coincide (a lifted foot would flicker).
            for (int pass = 0; pass < 4; pass++)
            {
                float bottom = cy - h * 0.5f;
                bool moved = false;
                foreach (var q in Placed)
                {
                    if (Mathf.Abs(q.center.y - q.size.y * 0.5f - bottom) > 0.001f) continue;
                    float ox = Mathf.Min(cx + w * 0.5f, q.center.x + q.size.x * 0.5f) - Mathf.Max(cx - w * 0.5f, q.center.x - q.size.x * 0.5f);
                    float oz = Mathf.Min(cz + d * 0.5f, q.center.z + q.size.z * 0.5f) - Mathf.Max(cz - d * 0.5f, q.center.z - q.size.z * 0.5f);
                    if (ox < 0.015f || oz < 0.015f) continue;
                    cy -= 0.0015f;
                    h += 0.003f;
                    moved = true;
                    break;
                }
                if (!moved) break;
            }
            var b = Begin(joint, tone, "Box");
            Placed.Add((new Vector3(cx, cy, cz), new Vector3(w, h, d), bevel, joint, tone));
            b.Box(new Vector3(cx, cy, cz) - Origin(joint), new Vector3(w, h, d), bevel, KlocekWear.Uv(slot, tone));
            End(b);
        }

        /// <summary>
        /// A box on the right side and its mirror image on the left: a right-side joint gets its left counterpart
        /// (sleeves, trouser legs, shoes), a central joint gets the mirrored box on the same joint (pockets, cups).
        /// Give the right side (+X).
        /// </summary>
        public void Pair(WearJoint joint, float cx, float cy, float cz, float w, float h, float d, float bevel, WearTone tone)
        {
            Box(joint, cx, cy, cz, w, h, d, bevel, tone);
            Box(Other(joint), -cx, cy, cz, w, h, d, bevel, tone);
        }

        // ------------------------------------------------------------------ patterns

        WearTex tex = WearTex.Plain;
        WearTone? texSecond;
        float texScale = 1f;

        /// <summary>
        /// Surface pattern of the shapes added from now on (until the next call): <paramref name="pattern"/>, the
        /// <paramref name="second"/> colour of two-colour patterns (null = the shape's own colour, i.e. only the
        /// shading of the pattern shows) and a <paramref name="scale"/> on the pattern's normal size (2 = twice as big).
        /// </summary>
        public KlocekWearBuilder Tex(WearTex pattern, WearTone? second = null, float scale = 1f)
        {
            tex = pattern;
            texSecond = second;
            texScale = Mathf.Max(0.05f, scale);
            return this;
        }

        /// <summary>Back to flat colour.</summary>
        public KlocekWearBuilder Plain() => Tex(WearTex.Plain);

        // ------------------------------------------------------------------ shapes (for the z-fighting check)

        /// <summary>One primitive of the wearable: the triangles [TriStart, TriStart + TriCount) of its joint's mesh.</summary>
        public struct Shape
        {
            public WearJoint Joint;
            public WearTone Tone;
            public WearTex Tex;
            public string Kind;
            public int TriStart, TriCount;
        }

        public readonly List<Shape> Shapes = new List<Shape>();
        int shapeStart;
        Shape pending;

        KlocekMeshBuilder Begin(WearJoint joint, WearTone tone, string kind)
        {
            var b = parts[(int)joint] ??= new KlocekMeshBuilder();
            b.Paint((int)tex, KlocekWearPatterns.Density(tex) / texScale, texSecond.HasValue ? KlocekWear.Uv(slot, texSecond.Value) : (Vector2?)null);
            shapeStart = b.TriangleCount;
            pending = new Shape { Joint = joint, Tone = tone, Tex = tex, Kind = kind, TriStart = shapeStart };
            return b;
        }

        void End(KlocekMeshBuilder b)
        {
            pending.TriCount = b.TriangleCount - shapeStart;
            if (pending.TriCount > 0) Shapes.Add(pending);
        }

        /// <summary>The mesh builder of a joint (null when nothing hangs there): the z-fighting check reads its triangles.</summary>
        public KlocekMeshBuilder Part(WearJoint joint) => parts[(int)joint];

        // ------------------------------------------------------------------ smooth shapes (root space, like Box)

        /// <summary>A ring of a loft in root space: centre, radii across (X) and along (Z), exponent (2 = ellipse, 5+ = rounded box).</summary>
        public static KlocekMeshBuilder.Ring Ring(float x, float y, float z, float rx, float rz, float n = 2f) =>
            new KlocekMeshBuilder.Ring(new Vector3(x, y, z), rx, rz, n);

        /// <summary>The same, tilted: <paramref name="pitch"/> leans the ring's axis forward (+) / back (-), <paramref name="roll"/> to the side.</summary>
        public static KlocekMeshBuilder.Ring Ring(float x, float y, float z, float rx, float rz, float n, float pitch, float roll = 0f) =>
            new KlocekMeshBuilder.Ring(new Vector3(x, y, z), Quaternion.Euler(pitch, 0f, roll), rx, rz, n);

        /// <summary>
        /// Smooth surface through <paramref name="rings"/> (root space, walked with the solid on the left: up the outside =
        /// facing out; repeat a ring for a hard edge; a ring of radius 0 closes the end). <paramref name="pair"/> adds the
        /// mirror image as well (on the other side's joint for arms / legs).
        /// </summary>
        public void Loft(WearJoint joint, WearTone tone, int seg, IReadOnlyList<KlocekMeshBuilder.Ring> rings, bool pair = false, bool flip = false, Func<Vector3, Vector3> warp = null)
        {
            for (int side = 0; side < (pair ? 2 : 1); side++)
            {
                WearJoint j = side == 0 ? joint : Other(joint);
                Vector3 o = Origin(joint); // built on the right side, then mirrored as a whole
                var local = new KlocekMeshBuilder.Ring[rings.Count];
                for (int i = 0; i < local.Length; i++)
                {
                    local[i] = rings[i];
                    local[i].C -= o;
                }
                var b = Begin(j, tone, "Loft");
                b.MirrorX = side == 1;
                b.Loft(local, seg, KlocekWear.Uv(slot, tone), flip, warp == null ? null : (Func<Vector3, Vector3>)(q => warp(q + o) - o));
                b.MirrorX = false;
                End(b);
            }
        }

        /// <summary>
        /// Solid of revolution round the vertical line through (cx, cz): <paramref name="profile"/> = (radius factor, y)
        /// points scaled by <paramref name="rx"/> / <paramref name="rz"/>, section exponent <paramref name="n"/>.
        /// </summary>
        public void Lathe(WearJoint joint, WearTone tone, int seg, float cx, float cz, float rx, float rz, float n, params (float r, float y)[] profile)
        {
            var rings = new KlocekMeshBuilder.Ring[profile.Length];
            for (int i = 0; i < rings.Length; i++) rings[i] = Ring(cx, profile[i].y, cz, rx * profile[i].r, rz * profile[i].r, n);
            Loft(joint, tone, seg, rings);
        }

        /// <summary>
        /// Solid C-shaped wall (helmet sides, a visor, a strap round the head): like <see cref="Loft"/>, but every ring
        /// covers only the angles <paramref name="a0"/>..<paramref name="a1"/> (degrees; 0 = +X the wearer's right, 90 =
        /// +Z front, 180 = left, 270 = back) and is <paramref name="thick"/> deep towards its centre. The top and the
        /// bottom are closed flat.
        /// </summary>
        public void Shell(WearJoint joint, WearTone tone, int seg, float a0, float a1, float thick, IReadOnlyList<KlocekMeshBuilder.Ring> rings, bool pair = false)
        {
            var list = new List<KlocekMeshBuilder.Ring>(rings.Count + 4);
            KlocekMeshBuilder.Ring Closed(KlocekMeshBuilder.Ring r)
            {
                r.Rx -= thick * 0.5f;
                r.Rz -= thick * 0.5f;
                return r.Wall(a0, a1, 0f);
            }
            list.Add(Closed(rings[0]));
            list.Add(rings[0].Wall(a0, a1, thick));
            for (int i = 0; i < rings.Count; i++) list.Add(rings[i].Wall(a0, a1, thick));
            list.Add(rings[rings.Count - 1].Wall(a0, a1, thick));
            list.Add(Closed(rings[rings.Count - 1]));
            Loft(joint, tone, seg, list, pair);
        }

        /// <summary>
        /// Tube along <paramref name="path"/> (root space); <paramref name="radii"/> spread evenly along it. cap: 0 open,
        /// 1 flat, 2 rounded. A strap: <paramref name="across"/> = the direction of its width, <paramref name="squash"/> =
        /// width / thickness (the radii are then half the thickness), <paramref name="n"/> 4 for a flat band.
        /// </summary>
        public void Tube(WearJoint joint, WearTone tone, int sides, float[] radii, Vector3[] path, bool pair = false, int cap = 2, float squash = 1f, float n = 2f, Vector3? across = null)
        {
            for (int side = 0; side < (pair ? 2 : 1); side++)
            {
                WearJoint j = side == 0 ? joint : Other(joint);
                Vector3 o = Origin(joint);
                var local = new Vector3[path.Length];
                for (int i = 0; i < local.Length; i++) local[i] = path[i] - o;
                var b = Begin(j, tone, "Tube");
                b.MirrorX = side == 1;
                b.Tube(local, radii, sides, KlocekWear.Uv(slot, tone), cap, squash, n, across);
                b.MirrorX = false;
                End(b);
            }
        }

        /// <summary>Ellipsoid (n = 2) or rounded block (n higher) round (cx, cy, cz) with radii (rx, ry, rz).</summary>
        public void Ball(WearJoint joint, WearTone tone, float cx, float cy, float cz, float rx, float ry, float rz, int seg = 14, int rows = 8, float n = 2f, bool pair = false, Quaternion? rot = null)
        {
            for (int side = 0; side < (pair ? 2 : 1); side++)
            {
                WearJoint j = side == 0 ? joint : Other(joint);
                var b = Begin(j, tone, "Ball");
                b.MirrorX = side == 1;
                b.Ball(new Vector3(cx, cy, cz) - Origin(joint), new Vector3(rx, ry, rz), seg, rows, KlocekWear.Uv(slot, tone), n, rot);
                b.MirrorX = false;
                End(b);
            }
        }

        /// <summary>Meshes per joint (null where the wearable has nothing).</summary>
        public Mesh[] ToMeshes(string name)
        {
            var r = new Mesh[(int)WearJoint.Count];
            for (int i = 0; i < r.Length; i++)
                if (parts[i] != null && parts[i].TriangleCount > 0) r[i] = parts[i].ToMesh(name + "_" + (WearJoint)i);
            return r;
        }

        /// <summary>Total triangles so far (tests / logs).</summary>
        public int TriangleCount
        {
            get
            {
                int n = 0;
                foreach (var p in parts) if (p != null) n += p.TriangleCount;
                return n;
            }
        }

        // ------------------------------------------------------------------ handy reference numbers (root space)

        /// <summary>X of the arm boxes / the leg boxes (see <see cref="KlocekShape"/>).</summary>
        public const float ArmX = 0.275f, LegX = 0.105f;
        /// <summary>Shoulder and elbow joint heights, hip and knee joint heights.</summary>
        public const float ShoulderY = 12f * Px + 10f * Px, ElbowY = ShoulderY - 4f * Px, HipY = 12f * Px, KneeY = 6f * Px;
    }
}
