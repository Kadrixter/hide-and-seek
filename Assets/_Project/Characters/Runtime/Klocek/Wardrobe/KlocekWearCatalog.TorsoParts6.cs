using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>Bodies of the hi-vis vest (item 2) and the track top (item 8), built from the pieces of .TorsoParts*.cs.</summary>
    public static partial class KlocekWearCatalog
    {
        static void HiVisVest(KlocekWearBuilder b)
        {
            // Hi-vis vest worn over a dark sweatshirt: a separate layer with a deep V neck, big armholes bound in a dark
            // edging, a front zip, an H of reflective tape, a chest pocket with a pen, an ID card on a clip, a back panel.
            var t = TorsoRings(0.665f, 0f, 0.006f);
            t.RemoveAt(4); // the waist and chest rings sit under the vest
            t.RemoveAt(3);
            b.Tex(WearTex.Cotton, null, 1.2f);
            TorsoShell(b, WearTone.Charcoal, t, 16);
            UpperSleeves(b, WearTone.Charcoal, 0.995f, 0.088f);
            LowerSleeves(b, WearTone.Charcoal, 0.8f, 0.083f, 0f, 10);
            b.Tex(WearTex.Knit, null, 0.5f);
            Band(b, Body, WearTone.Black, 16, 0f, 0f, 0.655f, 0.705f, 0.232f, 0.155f, 6f);
            Band(b, LowerArm, WearTone.Black, 10, ArmX, 0f, 0.77f, 0.815f, 0.086f, 0.086f, 4f, 0.022f, true);

            // The vest: the sweatshirt's section grown by Off, walls Th thick (inner face 8 mm off the sweatshirt).
            const float Off = 0.017f, Th = 0.009f;
            TRing VR(float y) => TR(y, Surf(t, TV(0f, y, 0f), Vector3.right).x + Off, Fz(t, 0f, y) + Off);
            TRing In(TRing r)
            {
                r.Rx -= Th;
                r.Rz -= Th;
                return r;
            }
            var v = new List<TRing>();
            foreach (float y in new[] { 0.745f, 1.04f, 1.046f, 1.10f, 1.16f, 1.22f, 1.30f }) v.Add(VR(y));
            b.Tex(WearTex.Mesh, null, 0.7f);
            b.Loft(Body, WearTone.Main, 14, new[] { In(v[0]), v[0], v[0], v[1], v[1], In(v[1]) });

            // Upper panels: the two fronts (V neck, armhole) and the back, each starting inside the lower band.
            // The armhole edge steps in right above the band (a short ledge) and then rises almost straight up just
            // inside the sleeve's inner wall, so no wedge opens between the panel and the sleeve when the arm moves.
            float AtX(TRing r, float x)
            {
                float lo = 0f, hi = 90f;
                for (int k = 0; k < 24; k++)
                {
                    float m = (lo + hi) * 0.5f;
                    if (KlocekMeshBuilder.RingPoint(r, m * Mathf.Deg2Rad).x > x) lo = m; else hi = m;
                }
                return (lo + hi) * 0.5f;
            }
            float[] py = { 1.034f, 1.046f, 1.10f, 1.16f, 1.22f, 1.30f };
            float[] fa0 = { 4f, 0f, 0f, 0f, 0f, 55f }, fa1 = { 87f, 87f, 84f, 80f, 75f, 68f };
            float[] by = { 1.034f, 1.046f, 1.10f, 1.16f, 1.22f, 1.27f }, be = { 4f, 0f, 0f, 0f, 0f, 56f };
            float[] ex = { 0f, 0.183f, 0.183f, 0.182f, 0.174f };
            for (int i = 1; i < ex.Length; i++)
            {
                fa0[i] = Mathf.Max(AtX(VR(py[i]), ex[i]), 0f);
                be[i] = Mathf.Max(AtX(VR(by[i]), ex[i]), 0f);
            }
            var front = new List<TRing>();
            var back = new List<TRing>();
            for (int i = 0; i < py.Length; i++)
            {
                float d = i == 0 ? 0.004f : 0f;
                TRing f = VR(py[i]), k = VR(by[i]);
                f.Rx -= d; f.Rz -= d; k.Rx -= d; k.Rz -= d;
                front.Add(f.Wall(fa0[i], fa1[i], Th - d * 0.5f));
                back.Add(k.Wall(180f + be[i], 360f - be[i], Th - d * 0.5f));
            }
            WallLoftA(b, Body, WearTone.Main, 8, front, true);
            WallLoftA(b, Body, WearTone.Main, 10, back);

            // Shoulder straps joining the front panels to the back one over the shoulders (as thick as the panels).
            const float sx = 0.123f, sw = 0.032f;
            var sp = new List<Vector3>();
            var sn = new List<Vector3>();
            foreach (float deg in new[] { 35.5f, 55f, 78f, 102f, 128f, 154.4f })
            {
                Vector3 dir = TV(0f, Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad));
                sp.Add(Surf(t, TV(sx, 1.2f, 0f), dir, Off - Th + 0.001f));
                sn.Add(dir);
            }
            FlatStrip(b, Body, WearTone.Main, sp, sn, new[] { sw }, Th, true, 4);

            // Dark edging round the armholes and the neck (over the straps' edges too).
            Vector3 StrapEdge(int i, float side)
            {
                Vector3 tg = (sp[Mathf.Min(i + 1, sp.Count - 1)] - sp[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 ac = Vector3.Cross(tg, sn[i]).normalized;
                return sp[i] + sn[i] * (Th * 0.5f - 0.001f) + ac * (Mathf.Sign(ac.x) * side * sw);
            }
            var arm = new List<Vector3>();
            for (int i = back.Count - 1; i >= 1; i--) arm.Add(WallEdge(back[i], true));
            // Along the ledge on top of the band, round the side under the arm.
            TRing ledge = VR(1.046f);
            ledge.Rx -= Th * 0.5f;
            ledge.Rz -= Th * 0.5f;
            foreach (float a in new[] { 0f })
                arm.Add(KlocekMeshBuilder.RingPoint(ledge, a * Mathf.Deg2Rad));
            for (int i = 1; i < front.Count; i++) arm.Add(WallEdge(front[i], false));
            for (int i = 1; i < sp.Count - 1; i++) arm.Add(StrapEdge(i, 1f));
            arm.Add(arm[0]);
            var neck = new List<Vector3>();
            for (int i = 1; i < front.Count; i++) neck.Add(WallEdge(front[i], true));
            for (int i = 1; i < sp.Count - 1; i++) neck.Add(StrapEdge(i, -1f));
            TRing top = back[back.Count - 1];
            for (int i = 0; i <= 2; i++)
            {
                top.A1 = Mathf.Lerp(292f, 270f, i / 2f) * Mathf.Deg2Rad;
                neck.Add(WallEdge(top, true));
            }
            b.Tex(WearTex.Canvas, null, 0.5f);
            b.Tube(Body, WearTone.Deep, 4, new[] { 0.006f }, arm.ToArray(), true, 0);
            b.Tube(Body, WearTone.Deep, 4, new[] { 0.006f }, neck.ToArray(), true, 0);

            // Reflective tape: two bands round the body and two over the shoulders (front panel, strap, back panel).
            b.Tex(WearTex.Dots, WearTone.White, 0.22f);
            BandOn(b, WearTone.Silver, v, 0.79f, 0.835f, 0.0035f, 14);
            BandOn(b, WearTone.Silver, v, 0.95f, 0.995f, 0.0035f, 14);
            var tp = new List<Vector3>();
            var tn = new List<Vector3>();
            void OnVest(float y, float side)
            {
                tn.Add(FrontNormal(v, sx, y, side));
                tp.Add(TV(sx, y, Fz(v, sx, y, side)) + tn[tn.Count - 1] * 0.0015f);
            }
            foreach (float y in new[] { 0.997f, 1.15f, 1.297f }) OnVest(y, 1f);
            for (int i = 1; i < sp.Count - 1; i++)
            {
                tp.Add(sp[i] + sn[i] * (Th + 0.0005f));
                tn.Add(sn[i]);
            }
            foreach (float y in new[] { 1.267f, 1.15f, 0.997f }) OnVest(y, -1f);
            FlatStrip(b, Body, WearTone.Silver, tp, tn, new[] { 0.019f }, 0.003f, true, 4);

            // Front zip (bottom of the V down to the hem), chest pocket with a pen (left), ID card on a clip (right).
            Zip(b, v, new[] { P2(0f, 0.75f), P2(0f, 1.032f) }, 0.0015f, WearTone.Dark, 1, 1f, false);
            b.Tex(WearTex.Canvas, null, 0.6f);
            float zf = Fz(v, -0.08f, 1.12f);
            Chip(b, Body, WearTone.Main, TV(-0.08f, 1.09f, zf + 0.0005f), 0.06f, 0.074f, 0.01f);
            Chip(b, Body, WearTone.Deep, TV(-0.08f, 1.123f, zf + 0.0065f), 0.062f, 0.007f, 0.004f);
            b.Tex(WearTex.Plastic);
            b.Tube(Body, WearTone.Navy, 4, new[] { 0.0045f }, new[] { TV(-0.095f, 1.128f, zf + 0.0055f), TV(-0.095f, 1.182f, zf + 0.0055f) }, false, 1);
            b.Tex(WearTex.Metal);
            float zc = Fz(v, 0.072f, 1.1f);
            Chip(b, Body, WearTone.Silver, TV(0.072f, 1.134f, zc + 0.004f), 0.014f, 0.014f, 0.006f);
            b.Tex(WearTex.Plastic);
            Chip(b, Body, WearTone.White, TV(0.072f, 1.094f, zc + 0.0035f), 0.044f, 0.058f, 0.003f);
            b.Plain();
            Chip(b, Body, WearTone.Sky, TV(0.061f, 1.103f, zc + 0.006f), 0.015f, 0.019f, 0.003f);

            // Back: a dark panel between the tapes with a white block crew number.
            b.Tex(WearTex.Canvas, null, 0.6f);
            Patch(b, WearTone.Navy, v, 0f, 1.13f, 0.19f, 0.11f, 0.004f, 0.012f, 0.004f, -1f);
            Digits(b, WearTone.White, v, "112", 0f, 1.13f, 0.07f, -1f, 0.0075f);
        }

        /// <summary>Cheap block digits (seven segments of <see cref="Chip"/>s) on the front (side 1) or back (side -1) of a shell.</summary>
        static void Digits(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, string text, float x, float y, float h, float side, float proud)
        {
            float w = h * 0.56f, th = h * 0.18f, gap = h * 0.2f, d = 0.006f;
            float total = text.Length * w + (text.Length - 1) * gap, right = -side;
            void Seg(float cx, float cy, float sw, float sh)
            {
                float z = Fz(rings, cx, cy, side) + side * (proud - d * 0.5f);
                FlatStrip(b, Body, tone, new[] { TV(cx, cy - sh * 0.5f, z - side * (d * 0.5f - 0.001f)), TV(cx, cy + sh * 0.5f, z - side * (d * 0.5f - 0.001f)) },
                    new[] { Vector3.forward * side, Vector3.forward * side }, new[] { sw * 0.5f }, d, false, 4);
            }
            for (int i = 0; i < text.Length; i++)
            {
                string s = DigitSegments[Mathf.Clamp(text[i] - '0', 0, 9)];
                float cx = x + right * (-total * 0.5f + w * 0.5f + i * (w + gap));
                float xr = cx + right * (w * 0.5f - th * 0.5f), xl = cx - right * (w * 0.5f - th * 0.5f);
                bool A = s.Contains("a"), G = s.Contains("g"), D = s.Contains("d");
                void V(float vx, bool up, bool down)
                {
                    // Uprights fill only between the bars, so no two segments overlap.
                    float top = y + h * 0.5f - (A ? th : 0f), bot = y - h * 0.5f + (D ? th : 0f);
                    if (up && down && !G) Seg(vx, (top + bot) * 0.5f, th, top - bot);
                    else
                    {
                        if (up) Seg(vx, (top + y + th * 0.5f) * 0.5f, th, top - y - th * 0.5f);
                        if (down) Seg(vx, (y - th * 0.5f + bot) * 0.5f, th, y - th * 0.5f - bot);
                    }
                }
                V(xr, s.Contains("b"), s.Contains("c"));
                V(xl, s.Contains("f"), s.Contains("e"));
                float hw = w;
                if (A) Seg(cx, y + h * 0.5f - th * 0.5f, hw, th);
                if (G) Seg(cx, y, hw, th);
                if (D) Seg(cx, y - h * 0.5f + th * 0.5f, hw, th);
            }
        }

        static void Suit(KlocekWearBuilder b)
        {
            // Suit jacket built in clean layers round the neck, each at least 3 mm over the one under it: shirt front with
            // a collar stand -> collar points -> knot and tie -> notched lapels and the jacket collar. Flap pockets, a breast
            // pocket with a square, horn buttons, the cut-away front edge, sleeve buttons, back seam and vent.
            var t = TorsoRings(0.645f, 0.006f, 0.012f, 0.004f);
            b.Tex(WearTex.Wool, null, 0.7f);
            TorsoShell(b, WearTone.Main, t, 20);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.09f, 0f, 10);
            LowerSleeves(b, WearTone.Main, 0.79f, 0.085f, 0f, 10);
            b.Tex(WearTex.Cotton);
            Cuffs(b, WearTone.White, 0.77f, 0.80f, 0.079f);
            StripS(b, WearTone.White, t, new[] { P2(0f, 1.32f), P2(0f, 1.25f), P2(0f, 1.12f), P2(0f, 0.99f) }, new[] { 0.095f, 0.088f, 0.05f, 0.004f }, 0.002f, 1f, 0.0005f, 4, true, 0.02f);
            b.Shell(Body, WearTone.White, 10, 25f, 155f, 0.016f, new[] { KlocekWearBuilder.Ring(0f, 1.318f, 0.004f, 0.128f, 0.115f, 3.2f), KlocekWearBuilder.Ring(0f, 1.346f, 0.004f, 0.128f, 0.115f, 3.2f) });
            for (int s = -1; s <= 1; s += 2)
                StripS(b, WearTone.White, t, new[] { P2(s * 0.022f, 1.318f), P2(s * 0.052f, 1.262f) }, new[] { 0.016f, 0.005f }, 0.002f, 1f, 0.004f, 6, false, 0.015f);
            b.Tex(WearTex.StripesH, WearTone.Maroon, 0.35f);
            b.Ball(Body, WearTone.Red, 0f, 1.302f, Fz(t, 0f, 1.302f) + 0.007f, 0.016f, 0.018f, 0.011f, 10, 4, 2.4f);
            StripS(b, WearTone.Red, t, new[] { P2(0f, 1.288f), P2(0f, 1.2f), P2(0f, 1.08f), P2(0f, 1.05f) }, new[] { 0.011f, 0.018f, 0.024f, 0.004f }, 0.002f, 1f, 0.006f, 4, false, 0.04f);

            // Lapels (from the notch down to the top button) and the jacket collar above the notch, in a darker tone.
            b.Tex(WearTex.Wool, null, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                StripS(b, WearTone.Dark, t, new[] { P2(s * 0.092f, 1.255f), P2(s * 0.09f, 1.2f), P2(s * 0.068f, 1.12f), P2(s * 0.035f, 1.03f), P2(s * 0.012f, 0.978f) },
                    new[] { 0.03f, 0.03f, 0.026f, 0.016f, 0.004f }, 0.0035f, 1f, 0.0055f, 4, true, 0.04f);
                StripS(b, WearTone.Dark, t, new[] { P2(s * 0.1f, 1.268f), P2(s * 0.112f, 1.295f), P2(s * 0.122f, 1.318f) }, new[] { 0.016f, 0.017f, 0.016f }, 0.0035f, 1f, 0.0055f, 4, false, 0.02f);
                StripS(b, WearTone.Dark, t, new[] { P2(s * 0.012f, 0.96f), P2(s * 0.02f, 0.8f), P2(s * 0.06f, 0.655f) }, new[] { 0.0025f }, 0.002f, 1f, 0.0005f);
                Patch(b, WearTone.Dark, t, s * 0.125f, 0.80f, 0.095f, 0.028f, 0.008f, 0.012f, 0.004f);
            }
            Patch(b, WearTone.Dark, t, -0.125f, 1.13f, 0.075f, 0.014f, 0.006f, 0.012f, 0.003f);
            StripS(b, WearTone.Dark, t, new[] { P2(0f, 0.65f), P2(0f, 1.25f) }, new[] { 0.0025f }, 0.002f, -1f, 0.0005f);
            b.Box(Body, 0.006f, 0.73f, Fz(t, 0f, 0.73f, -1f) - 0.003f, 0.012f, 0.16f, 0.008f, 0.003f, WearTone.Main);
            b.Tex(WearTex.Cotton);
            Patch(b, WearTone.White, t, -0.13f, 1.145f, 0.04f, 0.024f, 0.0045f, 0.012f, 0.004f);
            b.Tex(WearTex.Plastic);
            Button(b, WearTone.Brown, t, 0f, 0.935f, 0.011f, 0.008f);
            Button(b, WearTone.Brown, t, 0f, 0.845f, 0.011f, 0.008f);
            for (int i = 0; i < 3; i++) b.Ball(LowerArm, WearTone.Brown, ArmX + 0.084f, 0.82f + i * 0.022f, -0.03f, 0.004f, 0.008f, 0.008f, 6, 3, 2f, true);
        }

        static void TrackTop(KlocekWearBuilder b)
        {
            // Retro track top: tricot body, a white yoke over the chest, shoulders and upper back edged in piping, rib stand
            // collar, cuffs and hem, a full-length zip, two stripes down the sleeves, zipped slant pockets, an embroidered badge.
            var t = TorsoRings(0.672f, 0.004f, 0.006f);
            const float ys = 1.16f;
            TRing seam = TR(ys, 0.2297f, 0.1527f);
            b.Tex(WearTex.Cotton, null, 0.9f);
            b.Loft(Body, WearTone.Main, 20, new[] { t[0], t[1], t[2], t[3], t[4], seam, TR(ys + 0.01f, 0f, 0f) });
            b.Loft(Body, WearTone.White, 20, new[] { TR(ys - 0.01f, 0f, 0f), seam, t[5], t[6], t[7], t[8] });
            UpperSleeves(b, WearTone.Main, 0.995f, 0.09f, 0f, 10);
            LowerSleeves(b, WearTone.Main, 0.80f, 0.085f, 0f, 10);
            b.Tex(WearTex.Plastic);
            Band(b, Body, WearTone.Accent, 20, 0f, 0f, ys - 0.006f, ys + 0.006f, seam.Rx + 0.0045f, seam.Rz + 0.0045f, 6f, 0.012f);

            b.Tex(WearTex.Knit, null, 0.45f);
            Band(b, Body, WearTone.Dark, 20, 0f, 0f, 0.655f, 0.71f, 0.232f, 0.155f, 6f);
            Cuffs(b, WearTone.Dark, 0.765f, 0.815f, 0.088f);
            Band(b, Body, WearTone.Dark, 16, 0f, 0.004f, 1.30f, 1.346f, 0.154f, 0.139f, 3.4f, 0.026f, false, 0.004f);

            // Two stripes down the outside of each sleeve.
            b.Tex(WearTex.Cotton, null, 0.6f);
            var rx = new[] { Vector3.right, Vector3.right };
            for (int i = -1; i <= 1; i += 2)
            {
                float z = i * 0.016f;
                FlatStrip(b, UpperArm, WearTone.White, new[] { TV(ArmX + 0.0905f, 1.0f, z), TV(ArmX + 0.0905f, 1.272f, z) }, rx, new[] { 0.009f }, 0.003f, true, 4);
                FlatStrip(b, LowerArm, WearTone.White, new[] { TV(ArmX + 0.0855f, 0.818f, z), TV(ArmX + 0.0855f, 0.998f, z) }, rx, new[] { 0.009f }, 0.003f, true, 4);
            }

            // Full-length zip with the slider under the collar, zipped slant pockets.
            Zip(b, t, new[] { P2(0f, 0.712f), P2(0f, 1.0f), P2(0f, 1.305f) }, 0.001f, WearTone.Deep, 2);
            for (int s = -1; s <= 1; s += 2) Zip(b, t, new[] { P2(s * 0.118f, 0.76f), P2(s * 0.158f, 0.895f) }, 0.001f, WearTone.Deep, 1);

            // Embroidered badge on the left chest: a ring with an arrow pointing up.
            float zb = Fz(t, -0.1f, 1.09f);
            b.Tex(WearTex.Felt, null, 0.3f);
            Disc(b, WearTone.White, -0.1f, 1.09f, zb - 0.003f, zb + 0.003f, 0.021f, 0.021f, 14);
            Disc(b, WearTone.Accent, -0.1f, 1.09f, zb - 0.002f, zb + 0.0057f, 0.0155f, 0.0155f, 14);
            for (int s = -1; s <= 1; s += 2)
                b.Ball(Body, WearTone.White, -0.1f + s * 0.0055f, 1.088f, zb + 0.006f, 0.0028f, 0.011f, 0.0025f, 6, 3, 2f, false, Quaternion.Euler(0f, 0f, s * 38f));
        }
    }
}
