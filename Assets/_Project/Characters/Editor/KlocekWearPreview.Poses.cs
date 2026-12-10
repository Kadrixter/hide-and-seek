using System.Collections.Generic;
using System.IO;
using System.Text;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// -kwpposes: the hanging cloth of a wearable on the real game character (BlockyCharacter + its animator and action
    /// layer, Klocek 2.0, KlocekDresser) driven through the moves that push it hardest - run, crouch walk, crouch idle,
    /// jump in place, running jump, all fours, crawl - without starting the game. Every frame the cloth vertices are
    /// tested against the leg boxes: the text file gets, per move, the deepest vertex inside a leg and how many frames
    /// had any vertex deeper than 4 mm; the board shows each move half way through and at its worst frame.
    /// </summary>
    public static partial class KlocekWearPreview
    {
        sealed class FakeMotion : ICharacterMotionSource
        {
            public Vector3 Velocity { get; set; }
            public float HorizontalSpeed => new Vector2(Velocity.x, Velocity.z).magnitude;
            public bool IsGrounded { get; set; } = true;
            public bool IsCrouching => CrouchAmount > 0.5f;
            public bool IsRunning { get; set; }
            public float CrouchAmount { get; set; }
            public float LookPitch => 0f;
            public LocomotionState State =>
                !IsGrounded ? LocomotionState.Airborne :
                CrouchAmount > 0.5f ? (HorizontalSpeed > 0.1f ? LocomotionState.CrouchWalk : LocomotionState.CrouchIdle) :
                HorizontalSpeed < 0.1f ? LocomotionState.Idle : IsRunning ? LocomotionState.Run : LocomotionState.Walk;
        }

        struct Move
        {
            public string Name;
            public float Length, Speed, Crouch, Prone, Jump;
            public bool Run;
        }

        static readonly Move[] Moves =
        {
            new Move { Name = "bieg", Length = 2f, Speed = 6.2f, Run = true },
            new Move { Name = "kucanie_chod", Length = 2f, Speed = 2f, Crouch = 1f },
            new Move { Name = "kucanie", Length = 1.2f, Crouch = 1f },
            new Move { Name = "skok", Length = 1.4f, Jump = 1f },
            new Move { Name = "skok_bieg", Length = 1.6f, Speed = 6.2f, Run = true, Jump = 1f },
            new Move { Name = "czworaki", Length = 1.5f, Speed = 1.2f, Prone = 0.5f },
            new Move { Name = "czolganie", Length = 2.5f, Speed = 1.5f, Prone = 1f },
        };

        const float PoseTolerance = 0.004f;
        /// <summary>Flap space (origin = pelvis joint, 0.675 m at rest): the torso hems end at 0.64-0.665 m.</summary>
        const float VisibleBelow = -0.035f;
        static readonly string[] BoxNames = { "udo P", "golen P", "but P", "udo L", "golen L", "but L" };

        static void RenderPoses(Camera cam, string dir, string name, WearSlot slot, int item, int size, StringBuilder stats)
        {
            bool backfaces = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;
            var root = new GameObject("PoseRoot").transform;
            var c = BlockyCharacterFactory.Create(root, 0);
            CharacterModels.Apply(c, CharacterModels.Klocek);
            var anim = c.GetComponent<BlockyCharacterAnimator>();
            anim.autoUpdate = false;
            anim.idleLookAround = false;
            anim.randomSeed = 7;
            var motion = new FakeMotion();
            anim.SetMotionSource(motion);
            var actions = c.GetComponent<BlockyCharacterActions>();
            var skin = c.GetComponent<KlocekSkin>();
            var look = new KlocekLook();
            look.SetItem(slot, item);
            var dresser = KlocekDresser.For(c);
            dresser.SetLook(look);

            var leg = new (Transform joint, Vector3 c, Vector3 h)[6];
            Vector3 Half(KlocekShape.Box b) => b.Size * 0.5f;
            Vector3 cu = KlocekShape.UpperLeg.Center - KlocekShape.HipJoint, cl = KlocekShape.LowerLeg.Center - KlocekShape.KneeJoint, cs = KlocekShape.Shoe.Center - KlocekShape.KneeJoint;
            Vector3 M(Vector3 v) => new Vector3(-v.x, v.y, v.z);
            leg[0] = (c.HipRight, cu, Half(KlocekShape.UpperLeg));
            leg[1] = (c.KneeRight, cl, Half(KlocekShape.LowerLeg));
            leg[2] = (c.KneeRight, cs, Half(KlocekShape.Shoe));
            leg[3] = (c.HipLeft, M(cu), Half(KlocekShape.UpperLeg));
            leg[4] = (c.KneeLeft, M(cl), Half(KlocekShape.LowerLeg));
            leg[5] = (c.KneeLeft, M(cs), Half(KlocekShape.Shoe));

            if (floorObject != null)
            {
                floorObject.SetActive(true);
                floorObject.transform.localScale = new Vector3(80f, 0.1f, 80f);
            }
            const float Dt = 1f / 60f;
            int cols = 2;
            var board = new Texture2D(size * cols, size * Moves.Length, TextureFormat.RGB24, false);
            Vector3 pos = Vector3.zero;
            stats.AppendLine($"{name}: pozy (glebokosc w nodze, klatki > {PoseTolerance * 1000f:0} mm / wszystkie)");
            float worstAll = 0f;

            // Settle into the standing pose first.
            for (int i = 0; i < 30; i++)
            {
                anim.Tick(Dt);
                if (skin != null) skin.SyncNow();
                dresser.TickForChecks(Dt);
            }

            for (int m = 0; m < Moves.Length; m++)
            {
                var mv = Moves[m];
                float worst = 0f;
                int bad = 0, frames = 0;
                string worstInfo = "";
                bool midShot = false;
                for (float t = 0f; t < mv.Length; t += Dt)
                {
                    float vy = 0f;
                    bool grounded = true;
                    if (mv.Jump > 0f)
                    {
                        // Take off at 0.3 s, 0.75 s in the air.
                        float a = t - 0.3f;
                        if (a > 0f && a < 0.75f)
                        {
                            grounded = false;
                            vy = 3.7f - 9.81f * a;
                        }
                    }
                    motion.Velocity = new Vector3(0f, vy, mv.Speed);
                    motion.IsGrounded = grounded;
                    motion.IsRunning = mv.Run;
                    motion.CrouchAmount = Mathf.MoveTowards(motion.CrouchAmount, mv.Crouch, Dt * 6f);
                    float prone = Mathf.MoveTowards(lastProne, mv.Prone, Dt * 3f);
                    lastProne = prone;
                    actions.SetProneAmount(prone);
                    pos += motion.Velocity * Dt;
                    if (pos.y < 0f) pos.y = 0f;
                    root.position = pos;
                    anim.Tick(Dt);
                    if (skin != null) skin.SyncNow();
                    dresser.TickForChecks(Dt);

                    // How far the legs come out through the cloth this frame: points all over the leg boxes, each
                    // tested with a ray from the middle of the cloth at its height; a hit on the cloth before the
                    // point = the point is outside it (the cloth lifted clear of a leg is not hit, fine).
                    float deepest = 0f;
                    Vector3 deepAt = Vector3.zero;
                    int deepBox = -1;
                    for (int f = 0; f < dresser.Flaps.Count; f++)
                    {
                        var (sim, r) = dresser.Flaps[f];
                        if (cols3.Count <= f)
                        {
                            var go = new GameObject("FlapCollider");
                            go.transform.SetParent(r.transform, false);
                            cols3.Add(go.AddComponent<MeshCollider>());
                        }
                        cols3[f].sharedMesh = null;
                        cols3[f].sharedMesh = sim.Mesh;
                    }
                    Physics.SyncTransforms();
                    for (int f = 0; f < dresser.Flaps.Count; f++)
                    {
                        var (sim, r) = dresser.Flaps[f];
                        var spec = KlocekWearCatalog.FlapOf(slot, item).Value;
                        float topL = spec.Top - BlockyCharacter.HipHeight, botL = spec.Bottom - BlockyCharacter.HipHeight;
                        for (int b = 0; b < 6; b++)
                        foreach (var lp in BoxPoints)
                        {
                            Vector3 w = leg[b].joint.TransformPoint(leg[b].c + Vector3.Scale(lp, leg[b].h));
                            Vector3 l = r.transform.InverseTransformPoint(w);
                            if (l.y > VisibleBelow || l.y < botL - 0.25f) continue;
                            Vector3 a = r.transform.TransformPoint(new Vector3(0f, l.y, spec.CenterZ));
                            Vector3 d = w - a;
                            float len = d.magnitude;
                            if (len < 1e-4f) continue;
                            if (!cols3[f].Raycast(new Ray(a, d / len), out var hit, len)) continue;
                            float poke = len - hit.distance;
                            if (poke > deepest)
                            {
                                deepest = poke;
                                deepAt = l;
                                deepBox = b;
                            }
                        }
                    }
                    frames++;
                    if (deepest > PoseTolerance) bad++;
                    bool shotWorst = t > 0.35f && deepest > worst + 0.002f;
                    if (deepest > worst)
                    {
                        worst = deepest;
                        worstInfo = $"t {t:0.00} s, punkt (x {deepAt.x:0.000}, y {deepAt.y:0.000}, z {deepAt.z:0.000}) w {BoxNames[deepBox]}";
                    }
                    bool shotMid = !midShot && t >= mv.Length * 0.6f;
                    if (shotMid) midShot = true;
                    if (!shotWorst && !shotMid) continue;

                    // Camera: 3/4 from the front-left, higher and further for the moves near the floor.
                    float low = mv.Prone > 0f ? 1f : 0f;
                    Vector3 aim = c.Pelvis.position + new Vector3(0f, -0.15f - 0.1f * low, 0f);
                    float ya = (-55f + 25f * low) * Mathf.Deg2Rad, pa = (12f + 18f * low) * Mathf.Deg2Rad;
                    Vector3 dirTo = new Vector3(Mathf.Sin(ya) * Mathf.Cos(pa), Mathf.Sin(pa), Mathf.Cos(ya) * Mathf.Cos(pa));
                    float dist = (0.75f + 0.35f * low) / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                    cam.transform.position = aim + dirTo * dist;
                    cam.transform.rotation = Quaternion.LookRotation(-dirTo, Vector3.up);
                    var tex = Render(cam, size, size);
                    board.SetPixels((shotMid ? 0 : 1) * size, (Moves.Length - 1 - m) * size, size, size, tex.GetPixels());
                    Object.DestroyImmediate(tex);
                }
                worstAll = Mathf.Max(worstAll, worst);
                stats.AppendLine($"  {mv.Name,-14} max {worst * 1000f,5:0.0} mm, klatki {bad}/{frames}  {worstInfo}");
            }
            stats.AppendLine($"  NAJGORZEJ {worstAll * 1000f:0.0} mm");
            board.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + "_poses.png"), board.EncodeToPNG());
            Object.DestroyImmediate(board);
            lastProne = 0f;
            if (floorObject != null) floorObject.transform.localScale = new Vector3(8f, 0.1f, 8f);
            cols3.Clear();
            Physics.queriesHitBackfaces = backfaces;
            Object.DestroyImmediate(root.gameObject);
        }

        static float lastProne;
        static readonly List<MeshCollider> cols3 = new List<MeshCollider>();

        /// <summary>Points on the surface of a unit box (-1..1): 5 x 5 on every face.</summary>
        static readonly Vector3[] BoxPoints = MakeBoxPoints();

        static Vector3[] MakeBoxPoints()
        {
            var list = new List<Vector3>();
            for (int axis = 0; axis < 3; axis++)
            for (int sgn = -1; sgn <= 1; sgn += 2)
            for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                float u = -1f + i * 0.5f, v = -1f + j * 0.5f;
                var p = axis == 0 ? new Vector3(sgn, u, v) : axis == 1 ? new Vector3(u, sgn, v) : new Vector3(u, v, sgn);
                list.Add(p);
            }
            return list.ToArray();
        }
    }
}
