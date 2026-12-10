using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Torso wearables with cloth hanging from the hips (<see cref="WearJoint.Flap"/>, moved by
    /// <see cref="KlocekWearFlapSim"/>): the butcher's apron (item 5) and the wizard robe (item 21). The pieces they
    /// are made of (panels on the front of a shell, cords) are in .TorsoFlapParts.cs.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static void Apron(KlocekWearBuilder b)
        {
            // Butcher's bib apron over a white tee: a striped bib (narrow on the chest, wider over the belly, hemmed
            // bands on top of both), a neck cord and waist cords running through metal eyelets, a bow with two tails
            // at the back, a chest pocket with a pen, blood stains - and below the hips a sheet of the same cloth that
            // hangs free: the legs push it, it swings and falls back (WearJoint.Flap).
            var t = TorsoRings(0.665f);
            b.Tex(WearTex.Cotton, null, 1.2f);
            TorsoShell(b, WearTone.White, t);
            UpperSleeves(b, WearTone.White, 1.08f, 0.088f, 0.004f);
            RibCollar(b, WearTone.White);

            const float G = 0.008f, Thick = 0.012f, Hem = G + 0.003f, Belly = 0.176f, Cr = 0.0045f;
            b.Tex(WearTex.Pinstripe, WearTone.Deep, 1.2f);
            FrontPanel(b, Body, WearTone.Main, t, G, Thick, 16, (0.672f, Belly), (0.893f, Belly));
            FrontPanel(b, Body, WearTone.Main, t, G, Thick, 12, (0.915f, 0.114f), (1.195f, 0.096f));
            // The skirt: a wide wrap of the same cloth round the front and both sides (open at the back under the
            // bow), from inside the hem of the tee down to the knees; it hangs and moves like the wizard robe's skirt.
            ApronSkirt(b, out var skirtAt);

            b.Tex(WearTex.Canvas, null, 0.6f);
            FrontPanel(b, Body, WearTone.Dark, t, Hem, Thick, 12, (0.893f, Belly + 0.003f), (0.915f, Belly + 0.003f));
            FrontPanel(b, Body, WearTone.Dark, t, Hem, Thick, 8, (1.195f, 0.099f), (1.217f, 0.098f));
            // Chest pocket (plain canvas on the stripes) with a hemmed top and a pen.
            Patch(b, WearTone.Main, t, 0f, 1.085f, 0.1f, 0.085f, G + 0.005f, 0.012f, 0.004f);
            Patch(b, WearTone.Dark, t, 0f, 1.122f, 0.104f, 0.014f, G + 0.008f, 0.012f, 0.003f);
            b.Tex(WearTex.Plastic);
            float pz = Fz(t, 0.025f, 1.13f) + G + 0.009f;
            b.Tube(Body, WearTone.Black, 6, new[] { 0.005f }, new[] { TV(0.025f, 1.115f, pz), TV(0.025f, 1.168f, pz) }, false, 1);
            b.Tex(WearTex.Metal);
            b.Box(Body, 0.025f, 1.142f, pz + 0.006f, 0.004f, 0.04f, 0.003f, 0.001f, WearTone.Silver);

            // Eyelets: the neck cord leaves the corners of the bib, the waist cords the ends of the belly band.
            float wy = 0.904f;
            float ez = Fz(t, 0.078f, 1.206f) + Hem, wz = Fz(t, 0.156f, wy) + Hem;
            for (int s = -1; s <= 1; s += 2)
            {
                b.Ball(Body, WearTone.Silver, s * 0.078f, 1.206f, ez, 0.0105f, 0.0105f, 0.004f, 8, 2);
                b.Ball(Body, WearTone.Silver, s * 0.156f, wy, wz, 0.0105f, 0.0105f, 0.004f, 8, 2);
            }
            b.Tex(WearTex.Canvas, null, 0.5f);
            // Neck cord: out of the eyelet, over the edge of the bib, up over the shoulder beside the collar and round
            // the back of the neck below it (both halves meet at the spine).
            var neck = new List<Vector3> { TV(0.078f, 1.206f, ez + 0.003f), TV(0.079f, 1.22f, ez + 0.002f) };
            foreach (float d in new[] { 29f, 42f, 58f, 74f, 88f, 100f })
                neck.Add(Over(t, Mathf.Lerp(0.08f, 0.15f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(29f, 78f, d))), 1.15f, d, Cr + 0.0005f));
            for (int i = 1; i <= 4; i++)
            {
                float u = i / 4f;
                neck.Add(Over(t, Mathf.Lerp(0.15f, 0f, u), 1.15f, Mathf.Lerp(100f, 135f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u / 0.4f))), Cr + 0.0005f));
            }
            b.Tube(Body, WearTone.Tan, 6, new[] { Cr }, neck.ToArray(), true, 0);
            // Waist cords: round the sides to a bow on the back.
            float zb = Fz(t, 0f, wy, -1f);
            var waist = new List<Vector3> { TV(0.156f, wy, wz + 0.003f), TV(0.183f, wy, Fz(t, 0.183f, wy) + Hem + 0.002f) };
            foreach (float a in new[] { 30f, 16f, 0f, -18f, -36f, -54f, -70f, -83f })
                waist.Add(Surf(t, TV(0f, wy, 0f), TV(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad)), Cr + 0.0005f));
            waist.Add(TV(0.006f, wy, zb - 0.008f));
            b.Tube(Body, WearTone.Tan, 5, new[] { Cr }, waist.ToArray(), true, 0);
            var loop = new List<Vector3>();
            for (int i = 0; i <= 7; i++)
            {
                float u = i / 7f, s1 = Mathf.Sin(Mathf.PI * u);
                loop.Add(TV(0.008f + 0.062f * s1, wy + 0.004f + 0.02f * Mathf.Sin(2f * Mathf.PI * u) + 0.01f * s1, zb - 0.009f - 0.012f * s1));
            }
            b.Tube(Body, WearTone.Tan, 5, new[] { Cr }, loop.ToArray(), true, 0);
            b.Ball(Body, WearTone.Tan, 0f, wy + 0.004f, zb - 0.011f, 0.015f, 0.013f, 0.011f, 8, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                float len = s > 0 ? 1f : 0.72f; // tails of different length
                var tail = new[]
                {
                    TV(s * 0.006f, wy, zb - 0.011f), TV(s * 0.018f, wy - 0.035f * len, zb - 0.013f), TV(s * 0.028f, wy - 0.08f * len, zb - 0.0115f),
                    TV(s * 0.033f, wy - 0.125f * len, zb - 0.0105f), TV(s * 0.031f, wy - 0.165f * len, zb - 0.011f),
                };
                b.Tube(Body, WearTone.Tan, 5, new[] { Cr }, tail, false, 0);
                b.Ball(Body, WearTone.Tan, tail[4].x, tail[4].y - 0.004f, tail[4].z, 0.0075f, 0.0085f, 0.0075f, 6, 2);
            }
            // Blood: splashes (a tilted blot and loose drops beside it) on the bib and on the sheet (those move with the cloth).
            b.Plain();
            foreach (var (x, y, rx, ry, turn) in new[]
            {
                (0.085f, 0.985f, 0.025f, 0.015f, 24f), (0.121f, 0.962f, 0.007f, 0.008f, 0f), (0.058f, 0.952f, 0.005f, 0.009f, 0f),
                (-0.105f, 0.805f, 0.013f, 0.023f, -14f), (-0.086f, 0.762f, 0.006f, 0.008f, 0f), (-0.05f, 1.165f, 0.009f, 0.007f, 0f),
            })
                b.Ball(Body, WearTone.Red, x, y, Fz(t, x, y) + G + 0.001f, rx, ry, 0.0035f, rx > 0.01f ? 7 : 5, 3, 2f, false, Quaternion.Euler(0f, 0f, turn));
            foreach (var (deg, y, rx, ry, turn) in new[] { (76f, 0.56f, 0.019f, 0.028f, 28f), (66f, 0.522f, 0.007f, 0.009f, 0f), (112f, 0.47f, 0.015f, 0.011f, -20f), (140f, 0.44f, 0.012f, 0.016f, 12f) })
            {
                Vector3 p = KlocekMeshBuilder.RingPoint(skirtAt(y, 0.0018f), deg * Mathf.Deg2Rad);
                b.Ball(Flap, WearTone.Red, p.x, y, p.z, rx, ry, 0.0035f, rx > 0.01f ? 7 : 5, 3, 2f, false, Quaternion.Euler(0f, 90f - deg, turn));
            }
        }

        /// <summary>
        /// Ring at the waist inside the torso box (hidden by the body while standing) where a skirt's lap ends: when a
        /// knee pushes the top of the skirt out, the cloth between them covers the thigh. Fixed (above the flap's top).
        /// </summary>
        static TRing LapRing(float g, float n) => TR(0.80f, 0.192f + g, 0.112f + g, n);

        /// <summary>
        /// The skirt of the butcher's apron: striped cloth on an open arc (front and sides, the back open under the
        /// bow) from inside the tee's hem to the knees, flaring a little, a dark hem band, plain cotton inside.
        /// <paramref name="at"/> = its outline at a height (plus a gap), for what lies on it.
        /// </summary>
        static void ApronSkirt(KlocekWearBuilder b, out System.Func<float, float, TRing> at)
        {
            const float Top = 0.70f, Hem = 0.345f, Th = 0.008f, N = 4.4f, A0 = -50f, A1 = 230f;
            TRing At(float y, float g)
            {
                float rx, rz;
                if (y > 0.655f)
                {
                    float k = Mathf.InverseLerp(Top, 0.655f, y);
                    rx = Mathf.Lerp(0.214f, 0.226f, k);
                    rz = Mathf.Lerp(0.137f, 0.149f, k);
                }
                else
                {
                    float k = Mathf.InverseLerp(0.655f, Hem, y);
                    rx = Mathf.Lerp(0.226f, 0.282f, k);
                    rz = Mathf.Lerp(0.149f, 0.212f, k);
                }
                return TR(y, rx + g, rz + g, N);
            }
            at = At;
            const int Lv = KlocekWearFlapSim.Levels;
            var walls = new List<TRing>();
            for (int i = 0; i <= Lv; i++) walls.Add(At(Mathf.Lerp(Hem, Top, i / (float)Lv), 0f).Wall(A0, A1, Th));
            walls.Add(LapRing(0f, N).Wall(A0, A1, Th));
            b.Tex(WearTex.Pinstripe, WearTone.Deep, 1.2f);
            WallLoft(b, Flap, WearTone.Main, 58, walls);
            // Hem band and the two front-to-back edges in the dark canvas, a hair proud of the cloth.
            b.Tex(WearTex.Canvas, null, 0.6f);
            WallLoft(b, Flap, WearTone.Dark, 58, new[] { At(Hem - 0.003f, 0.003f).Wall(A0 - 0.6f, A1 + 0.6f, Th + 0.005f), At(Hem + 0.024f, 0.003f).Wall(A0 - 0.6f, A1 + 0.6f, Th + 0.005f) });
            var top = At(Top, -Th);
            var hem = At(Hem, -Th);
            b.Flap = new WearFlap { Ring = true, ArcFrom = A0, ArcTo = A1, Top = Top, Bottom = Hem, TopX = top.Rx, TopZ = top.Rz, BottomX = hem.Rx, BottomZ = hem.Rz, N = N, Wave = 0.01f, Sway = 0.02f };
        }

        /// <summary>
        /// The skirt of the wizard robe: a light cone of the robe's cloth from inside the hem of the body down to below
        /// the knees, dark inside, with a gold border and the gold front band running on down it.
        /// </summary>
        static void RobeSkirt(KlocekWearBuilder b)
        {
            const float Top = 0.70f, Hem = 0.27f, Th = 0.006f, N = 4.6f;
            TRing Lap(float g) => LapRing(g, N);
            // Slim inside the body's hem (y 0.64), then flaring.
            TRing At(float y, float g)
            {
                float rx, rz;
                if (y > 0.646f)
                {
                    float k = Mathf.InverseLerp(Top, 0.646f, y);
                    rx = Mathf.Lerp(0.222f, 0.228f, k);
                    rz = Mathf.Lerp(0.145f, 0.151f, k);
                }
                else
                {
                    float k = Mathf.InverseLerp(0.646f, Hem, y);
                    rx = Mathf.Lerp(0.228f, 0.284f, k);
                    rz = Mathf.Lerp(0.151f, 0.224f, k);
                }
                return TR(y, rx + g, rz + g, N);
            }
            var outer = new List<TRing> { At(Hem, -Th), At(Hem, 0f) };
            var front = new List<TRing>();
            const int Lv = KlocekWearFlapSim.Levels;
            for (int i = 0; i <= Lv; i++)
            {
                float y = Mathf.Lerp(Hem, Top, i / (float)Lv);
                outer.Add(At(y, 0f));
                front.Add(At(y, 0.004f).Wall(86.6f, 93.4f, 0.006f));
            }
            outer.Add(Lap(0f));
            b.Tex(WearTex.Stars, WearTone.Gold, 0.9f);
            b.Loft(Flap, WearTone.Main, 24, outer);
            var inner = new List<TRing>();
            for (int i = 0; i <= Lv; i++) inner.Add(At(Mathf.Lerp(Hem, Top, i / (float)Lv), -Th));
            inner.Add(Lap(-Th));
            b.Tex(WearTex.Cotton, null, 1.2f);
            b.Loft(Flap, WearTone.Deep, 24, inner, false, true);
            b.Tex(WearTex.Felt);
            b.Loft(Flap, WearTone.Gold, 24, new[] { At(Hem - 0.004f, -0.002f), At(Hem - 0.004f, 0.004f), At(Hem + 0.03f, 0.004f), At(Hem + 0.03f, -0.002f) });
            WallLoft(b, Flap, WearTone.Gold, 6, front);
            TRing top = At(Top, -Th), hem = At(Hem, -Th);
            b.Flap = new WearFlap { Ring = true, Top = Top, Bottom = Hem, TopX = top.Rx, TopZ = top.Rz, BottomX = hem.Rx, BottomZ = hem.Rz, N = N, Wave = 0.012f, Sway = 0.022f };
        }

        static void WizardRobe(KlocekWearBuilder b)
        {
            // Wizard robe: star-strewn cloth, wide bell sleeves with gold trim, gold-edged front and neckline, a rope
            // belt with a tassel, and a light skirt below the hips that the legs push about (RobeSkirt).
            var t = TorsoRings(0.64f, 0.008f, 0.004f);
            b.Tex(WearTex.Stars, WearTone.Gold, 0.9f);
            TorsoShell(b, WearTone.Main, t);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.092f);
            LowerSleeves(b, WearTone.Main, 0.79f, 0.086f, 0.05f);
            RobeSkirt(b);
            b.Tex(WearTex.Stars, WearTone.Gold, 0.9f);
            b.Tex(WearTex.Felt);
            Band(b, LowerArm, WearTone.Gold, 12, ArmX, 0f, 0.784f, 0.804f, 0.14f, 0.14f, 4f, 0.007f, true);
            Strip(b, WearTone.Gold, t, new[] { new Vector2(0f, 0.645f), new Vector2(0f, 1.15f) }, new[] { 0.014f }, 0.002f, 1f, 0.001f);
            for (int s = -1; s <= 1; s += 2)
                Strip(b, WearTone.Gold, t, new[] { new Vector2(s * 0.13f, 1.336f), new Vector2(s * 0.07f, 1.24f), new Vector2(s * 0.003f, 1.15f) }, new[] { 0.013f }, 0.002f, 1f, 0.001f);
            RibCollar(b, WearTone.Gold, 0.135f, 0.12f, 1.344f);
            b.Tex(WearTex.Canvas, null, 0.4f);
            BandOn(b, WearTone.Gold, t, 0.84f, 0.858f, 0.003f, 20, 0.004f);
            float z = Fz(t, -0.07f, 0.85f);
            b.Tube(Body, WearTone.Gold, 6, new[] { 0.006f, 0.005f }, new[] { TV(-0.07f, 0.85f, z + 0.008f), TV(-0.075f, 0.79f, z + 0.01f), TV(-0.07f, 0.73f, z + 0.009f) }, false, 1);
            b.Tex(WearTex.Fur, null, 0.4f);
            b.Ball(Body, WearTone.Gold, -0.07f, 0.71f, z + 0.01f, 0.014f, 0.028f, 0.014f, 8, 4);
        }
    }
}
