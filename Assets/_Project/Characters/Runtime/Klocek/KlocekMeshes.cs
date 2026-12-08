using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The shared part meshes of the Klocek 2.0 model (<see cref="KlocekShape"/>): one mesh per rig joint, vertices in
    /// that joint's local space at rest, so a part is simply a child of its joint. The two arm meshes are centred on
    /// the joint line and serve both sides and the first-person arms; on the body <see cref="KlocekSkin"/> moves them in
    /// to the torso (<see cref="KlocekShape.ArmShift"/>). Built once, used by every character (the colours come from
    /// the per-skin material, <see cref="KlocekPalette"/>).
    /// </summary>
    public static class KlocekMeshes
    {
        public enum Part
        {
            Torso,      // torso + neck, on BodyMesh
            Pelvis,     // hip block, on Pelvis
            Head,       // head + hair, on Head
            UpperArm,   // either upper arm, on a shoulder
            LowerArm,   // either forearm with its hand and the elbow block, on an elbow
            UpperLegR, LowerLegR, UpperLegL, LowerLegL,
            FaceShell,  // the front of the head again, a hair's breadth proud, UV 0..1: carries the face photo
        }

        /// <summary>How far the photo shell stands in front of the head (the hair slab's fringe still covers its top).</summary>
        const float FaceShellProud = 0.002f;

        static readonly Dictionary<Part, Mesh> Cache = new Dictionary<Part, Mesh>();

        public static Mesh Get(Part part)
        {
            if (Cache.TryGetValue(part, out var mesh) && mesh != null) return mesh;
            mesh = Build(part);
            Cache[part] = mesh;
            return mesh;
        }

        /// <summary>Triangles of one whole character (all body parts, without the first-person arms).</summary>
        public static int TriangleCount
        {
            get
            {
                int n = 0;
                for (Part p = Part.Torso; p <= Part.LowerLegL; p++)
                    n += Get(p).triangles.Length / 3 * (p == Part.UpperArm || p == Part.LowerArm ? 2 : 1);
                return n;
            }
        }

        static Mesh Build(Part part)
        {
            var b = new KlocekMeshBuilder();
            Vector3 origin;

            void Add(KlocekShape.Box box, KlocekPalette.Cell cell) =>
                b.Box(box.Center - origin, box.Size, box.Bevel, KlocekPalette.CellUv(cell));
            KlocekShape.Box Side(KlocekShape.Box box, bool left) => left ? box.Mirrored : box;

            switch (part)
            {
                case Part.Torso:
                    origin = KlocekShape.PelvisJoint;
                    Add(KlocekShape.Torso, KlocekPalette.Cell.Shirt);
                    Add(KlocekShape.Neck, KlocekPalette.Cell.Skin);
                    break;
                case Part.Pelvis:
                    origin = KlocekShape.PelvisJoint;
                    Add(KlocekShape.Pelvis, KlocekPalette.Cell.Pants);
                    break;
                case Part.Head:
                    origin = KlocekShape.NeckJoint;
                    b.Box(KlocekShape.Head.Center - origin, KlocekShape.Head.Size, KlocekShape.Head.Bevel, KlocekPalette.CellUv(KlocekPalette.Cell.Skin),
                        new KlocekMeshBuilder.SidePictures
                        {
                            Front = KlocekPalette.HeadUv(0), Right = KlocekPalette.HeadUv(1), Back = KlocekPalette.HeadUv(2), Left = KlocekPalette.HeadUv(3),
                        }, false);
                    break;
                case Part.FaceShell:
                    origin = KlocekShape.NeckJoint;
                    b.Box(KlocekShape.Head.Center - origin + new Vector3(0f, 0f, FaceShellProud), KlocekShape.Head.Size, KlocekShape.Head.Bevel, Vector2.zero,
                        new KlocekMeshBuilder.SidePictures { Front = new Rect(0f, 0f, 1f, 1f) }, true);
                    break;
                case Part.UpperArm:
                    origin = KlocekShape.ShoulderJoint + KlocekShape.ArmShift;
                    Add(KlocekShape.UpperArm, KlocekPalette.Cell.Sleeve);
                    break;
                case Part.LowerArm:
                {
                    // Forearm and hand are one solid: the hand is the end of the same box in the hand colour.
                    origin = KlocekShape.ElbowJoint + KlocekShape.ArmShift;
                    var arm = KlocekShape.LowerArm;
                    b.Box(arm.Center - origin, arm.Size, arm.Bevel, KlocekPalette.CellUv(KlocekPalette.Cell.Forearm),
                        KlocekPalette.CellUv(KlocekPalette.Cell.Hand), arm.Bottom + KlocekShape.HandHeight - origin.y);
                    Add(KlocekShape.Elbow, KlocekPalette.Cell.Forearm);
                    break;
                }
                case Part.UpperLegR:
                case Part.UpperLegL:
                {
                    bool left = part == Part.UpperLegL;
                    origin = Mirror(KlocekShape.HipJoint, left);
                    Add(Side(KlocekShape.UpperLeg, left), KlocekPalette.Cell.Pants);
                    break;
                }
                default: // LowerLegR / LowerLegL
                {
                    bool left = part == Part.LowerLegL;
                    origin = Mirror(KlocekShape.KneeJoint, left);
                    Add(Side(KlocekShape.LowerLeg, left), KlocekPalette.Cell.Shin);
                    Add(Side(KlocekShape.Knee, left), KlocekPalette.Cell.Shin);
                    Add(Side(KlocekShape.Shoe, left), KlocekPalette.Cell.Shoe);
                    break;
                }
            }

            return b.ToMesh("Klocek_" + part);
        }

        static Vector3 Mirror(Vector3 v, bool left) => left ? new Vector3(-v.x, v.y, v.z) : v;
    }
}
