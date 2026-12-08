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
            var b = parts[(int)joint] ??= new KlocekMeshBuilder();
            Placed.Add((new Vector3(cx, cy, cz), new Vector3(w, h, d), bevel, joint, tone));
            b.Box(new Vector3(cx, cy, cz) - Origin(joint), new Vector3(w, h, d), bevel, KlocekWear.Uv(slot, tone));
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
