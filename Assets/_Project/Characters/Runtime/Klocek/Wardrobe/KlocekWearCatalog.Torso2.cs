using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The second batch of wearables (items 9..13 of every slot), appended after the first eight so saved looks
    /// keep their item ids. Torso items 9..13 use the pieces of .TorsoParts.cs / .TorsoParts2.cs / .TorsoParts4.cs.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] Join(Item[] a, Item[] b)
        {
            var r = new Item[a.Length + b.Length];
            a.CopyTo(r, 0);
            b.CopyTo(r, a.Length);
            return r;
        }

        // ------------------------------------------------------------------ torso

        static Item[] MoreTorsoItems() => new[]
        {
            I("Koszulka retro", 0x00897b, RetroTee),
            I("Płaszcz", 0x8a6a45, TrenchCoat),
            I("Koszula hawajska", 0x29b6f6, HawaiianShirt),
            I("Koszulka w paski", 0x1b2a4a, b =>
            {
                // Breton top: knitted stripes all round, wide boat neck, three-quarter sleeves.
                var t = TorsoRings(0.665f, 0.001f, 0.006f);
                b.Tex(WearTex.StripesH, WearTone.White, 0.42f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main);
                LowerSleeves(b, WearTone.Main, 0.762f, 0.082f);
                b.Tex(WearTex.Knit, null, 0.5f);
                RibCollar(b, WearTone.White, 0.15f, 0.128f, 1.343f);
                Cuffs(b, WearTone.Main, 0.758f, 0.782f, 0.086f);
                BandOn(b, WearTone.Main, t, 0.662f, 0.682f, 0.002f, 24);
            }),
            I("Kurtka puchowa", 0xc0392b, PufferJacket),
        };

        static void TrenchCoat(KlocekWearBuilder b)
        {
            // Trench coat, built in layers from the inside out so nothing blends: a shirt and tie in the V, lapels on dark
            // facings, a cord collar that starts at the side of the neck (nothing behind it), a double-breasted front of
            // horn buttons with a dark front edge, a storm flap, epaulettes, flap pockets, a belt with loops, a framed
            // buckle and a hanging tongue, cuff straps with buckles, a cape yoke and a vent at the back.
            var t = TorsoRings(0.66f, 0.008f, 0.012f, 0.004f);
            const float sr = 0.091f;
            b.Tex(WearTex.Canvas, null, 1.4f);
            TorsoShell(b, WearTone.Main, t, 16);
            UpperSleeves(b, WearTone.Main, 0.995f, sr, 0f, 10);
            LowerSleeves(b, WearTone.Main, 0.762f, 0.087f, 0f, 10);
            TrenchSkirt(b, WearTone.Main);

            // Shirt and tie in the V (faces 3.5 / 6.5 mm off the coat).
            b.Tex(WearTex.Cotton);
            VStrip(b, WearTone.Cream, t, 0f, 1.334f, 1.125f, 0.08f, 0.006f, 0.0035f, 0.0005f, 4);
            b.Tex(WearTex.Pinstripe, WearTone.Dark, 0.6f);
            OnFront(b, WearTone.Deep, t, new[] { new Vector2(0f, 1.31f), new Vector2(0f, 1.25f), new Vector2(0f, 1.19f), new Vector2(0f, 1.174f) },
                new[] { 0.009f, 0.013f, 0.0145f, 0.002f }, 0.0045f, 0.003f);
            b.Ball(Body, WearTone.Deep, 0f, 1.318f, Fz(t, 0f, 1.318f) + 0.004f, 0.012f, 0.011f, 0.007f, 6, 3);

            // Lapels: a dark facing 3.5 mm wider all round (face 7 mm), the lapel on it (face 11.5 mm).
            var la = new Vector2(0.068f, 1.322f);
            var lc = new Vector2(0.006f, 1.128f);
            var hw = new[] { 0.009f, 0.027f, 0.033f, 0.022f, 0.002f };
            var hw2 = new float[hw.Length];
            for (int i = 0; i < hw.Length; i++) hw2[i] = hw[i] + 0.0035f;
            b.Tex(WearTex.Canvas, null, 1f);
            Lapel(b, WearTone.Dark, t, la, lc, hw2, -0.0055f, 0.0045f, 0.0035f, -0.02f, 1f);
            b.Tex(WearTex.Canvas, null, 1.4f);
            Lapel(b, WearTone.Main, t, la, lc, hw, -0.002f, 0.006f, 0.0065f);

            // Collar: from the side of the neck over the shoulder top and the front corner down to the gorge.
            b.Tex(WearTex.Cord, null, 0.7f);
            var cp = new List<Vector3>();
            var cn = new List<Vector3>();
            cp.Add(Surf(t, TV(0.135f, 1.2f, -0.012f), Vector3.up, 0.002f)); cn.Add(Vector3.up);
            Vector3 dCorner = TV(0f, 0.766f, 0.643f);
            cp.Add(Surf(t, TV(0.129f, 1.29f, 0f), dCorner, 0.0025f)); cn.Add(dCorner);
            cp.Add(TV(0.124f, 1.302f, Fz(t, 0.124f, 1.302f)) + Nrm(t, 0.124f, 1.302f) * 0.003f); cn.Add(Nrm(t, 0.124f, 1.302f));
            cp.Add(TV(0.113f, 1.272f, Fz(t, 0.113f, 1.272f)) + Nrm(t, 0.113f, 1.272f) * 0.003f); cn.Add(Nrm(t, 0.113f, 1.272f));
            Flat(b, Body, WearTone.Deep, cp, cn, new[] { 0.024f, 0.024f, 0.02f, 0.005f }, 0.008f, true);

            // Storm flap on the right chest: dark facing, flap, button.
            var sf = new[] { new Vector2(0.168f, 1.288f), new Vector2(0.17f, 1.21f), new Vector2(0.17f, 1.172f), new Vector2(0.17f, 1.155f) };
            b.Tex(WearTex.Canvas, null, 1f);
            OnFront(b, WearTone.Dark, t, sf, new[] { 0.0375f, 0.0375f, 0.0235f, 0.0065f }, 0.0045f, 0.0012f);
            b.Tex(WearTex.Canvas, null, 1.4f);
            OnFront(b, WearTone.Main, t, sf, new[] { 0.034f, 0.034f, 0.02f, 0.003f }, 0.0055f, 0.0045f);

            // Front edge of the overlapping panel, on into the skirt.
            b.Tex(WearTex.Canvas, null, 1f);
            OnFront(b, WearTone.Dark, t, new[] { new Vector2(0.015f, 1.118f), new Vector2(0.07f, 1.111f), new Vector2(0.1f, 1.098f), new Vector2(0.106f, 1.06f), new Vector2(0.106f, 0.665f) },
                new[] { 0.004f }, 0.004f, 0.0012f);
            Flat(b, Pelvis, WearTone.Dark, new[] { TV(0.106f, 0.602f, 0.1715f), TV(0.106f, 0.698f, 0.1595f) }, new[] { TV(0f, 0.12f, 1f), TV(0f, 0.12f, 1f) }, new[] { 0.004f }, 0.004f);
            Flat(b, UpperLeg, WearTone.Dark, new[] { TV(0.106f, 0.414f, 0.1455f), TV(0.106f, 0.598f, 0.1415f) }, new[] { TV(0f, 0.02f, 1f), TV(0f, 0.02f, 1f) }, new[] { 0.004f }, 0.004f);
            // Back vent: a dark seam down the middle of the skirt.
            Flat(b, Pelvis, WearTone.Dark, new[] { TV(0f, 0.602f, -0.1715f), TV(0f, 0.698f, -0.1595f) }, new[] { TV(0f, 0.12f, -1f), TV(0f, 0.12f, -1f) }, new[] { 0.004f }, 0.004f);

            // Pocket flaps on dark welts.
            for (int s = -1; s <= 1; s += 2)
            {
                Patch(b, WearTone.Dark, t, s * 0.158f, 0.772f, 0.092f, 0.046f, 0.0045f, 0.02f, 0.004f);
                b.Tex(WearTex.Canvas, null, 1.4f);
                Patch(b, WearTone.Main, t, s * 0.158f, 0.781f, 0.085f, 0.036f, 0.0095f, 0.02f, 0.006f);
                b.Tex(WearTex.Canvas, null, 1f);
            }

            // Belt with two loops, a framed buckle with its prong, the tongue with holes hanging down.
            b.Tex(WearTex.Canvas, null, 0.8f);
            const float by = 0.865f;
            BandOn(b, WearTone.Dark, t, by - 0.02f, by + 0.02f, 0.007f, 20);
            float bz = 0f;
            for (int k = 0; k <= 4; k++) bz = Mathf.Max(bz, Fz(t, 0f, Mathf.Lerp(by - 0.02f, by + 0.02f, k / 4f)));
            bz += 0.007f;
            b.Tex(WearTex.Canvas, null, 1.4f);
            for (int s = -1; s <= 1; s += 2)
                b.Box(Body, s * 0.165f, by, Fz(t, 0.165f, by) + 0.007f + 0.004f - 0.006f, 0.014f, 0.056f, 0.012f, 0.003f, WearTone.Main);
            b.Tex(WearTex.Canvas, null, 0.8f);
            Flat(b, Body, WearTone.Dark, new[] { TV(-0.004f, by, bz + 0.0005f), TV(-0.04f, by, bz + 0.0005f), TV(-0.066f, by - 0.003f, bz + 0.0008f), TV(-0.079f, by - 0.022f, bz), TV(-0.082f, by - 0.05f, bz - 0.0025f), TV(-0.082f, by - 0.085f, bz - 0.0045f) },
                new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }, new[] { 0.018f, 0.018f, 0.018f, 0.018f, 0.018f, 0.018f }, 0.004f);
            b.Plain();
            b.Ball(Body, WearTone.Black, -0.046f, by, bz + 0.0033f, 0.0035f, 0.0035f, 0.0012f, 6, 2);
            b.Ball(Body, WearTone.Black, -0.082f, by - 0.074f, bz - 0.0012f, 0.0035f, 0.0035f, 0.0012f, 6, 2);
            b.Tex(WearTex.Metal);
            const float hx = 0.027f, hy = 0.03f, ch = 0.007f;
            float fz = bz + 0.003f;
            var frame = new[]
            {
                TV(0f, by + hy, fz), TV(hx - ch, by + hy, fz), TV(hx, by + hy - ch, fz), TV(hx, by - hy + ch, fz), TV(hx - ch, by - hy, fz),
                TV(-hx + ch, by - hy, fz), TV(-hx, by - hy + ch, fz), TV(-hx, by + hy - ch, fz), TV(-hx + ch, by + hy, fz), TV(0f, by + hy, fz),
            };
            b.Tube(Body, WearTone.Gold, 4, new[] { 0.0034f }, frame, false, 0);
            b.Tube(Body, WearTone.Gold, 4, new[] { 0.0017f }, new[] { TV(hx, by, fz + 0.001f), TV(-hx + 0.002f, by, fz + 0.0028f) }, false, 1);

            // Buttons: two columns of three (horn), one on the storm flap.
            b.Tex(WearTex.Plastic);
            foreach (float y in new[] { 1.07f, 0.99f, 0.91f })
                for (int s = -1; s <= 1; s += 2) Knob(b, WearTone.Brown, t, s * 0.068f, y, 0.0125f, 0.008f, 8);
            Knob(b, WearTone.Brown, t, 0.17f, 1.178f, 0.009f, 0.0135f);

            // Epaulettes lying along the top of the sleeve caps, buttoned at the inner end.
            float CapY(float off)
            {
                float a = Mathf.Abs(off);
                if (a <= sr * 0.6f) return 1.35f - 0.008f * a / (sr * 0.6f);
                if (a <= sr * 0.9f) return 1.342f - 0.02f * (a - sr * 0.6f) / (sr * 0.3f);
                return 1.322f - 0.052f * (a - sr * 0.9f) / (sr * 0.1f + 0.001f);
            }
            var ep = new List<Vector3>();
            var en = new List<Vector3>();
            foreach (float off in new[] { -0.042f, 0.005f, 0.052f })
            {
                float slope = (CapY(off + 0.002f) - CapY(off - 0.002f)) / 0.004f;
                var n = TV(-slope, 1f, 0f).normalized;
                ep.Add(TV(ArmX + off, CapY(off), 0f) + n * 0.002f);
                en.Add(n);
            }
            b.Tex(WearTex.Canvas, null, 1f);
            Flat(b, UpperArm, WearTone.Dark, ep, en, new[] { 0.012f, 0.014f, 0.014f }, 0.005f, true);

            // Cuff straps with small buckles.
            b.Tex(WearTex.Canvas, null, 0.8f);
            Band(b, LowerArm, WearTone.Dark, 8, ArmX, 0f, 0.8f, 0.824f, 0.0945f, 0.0945f, 4f, 0.02f, true);
            b.Tex(WearTex.Metal);
            b.Ball(LowerArm, WearTone.Gold, ArmX + 0.0955f, 0.812f, 0f, 0.0045f, 0.012f, 0.009f, 6, 2, 4f, true);

            // Cape yoke over the upper back: a band sewn on just under the shoulders, its lower edge standing 8 mm off the
            // coat over a dark piping.
            var yp = new List<Vector3>();
            var yn = new List<Vector3>();
            var dp = new List<Vector3>();
            var dn = new List<Vector3>();
            foreach (float x in new[] { -0.185f, -0.15f, -0.08f, 0f, 0.08f, 0.15f, 0.185f })
            {
                Vector3 n = (Nrm(t, x, 1.205f, -1f) + Vector3.up * 0.087f).normalized;
                yp.Add(TV(x, 1.205f, Fz(t, x, 1.205f, -1f)) + n * 0.003f);
                yn.Add(n);
                Vector3 n2 = Nrm(t, x, 1.124f, -1f);
                dp.Add(TV(x, 1.124f, Fz(t, x, 1.124f, -1f)) + n2 * 0.0012f);
                dn.Add(n2);
            }
            b.Tex(WearTex.Canvas, null, 1f);
            Flat(b, Body, WearTone.Dark, dp, dn, new[] { 0.009f }, 0.004f);
            b.Tex(WearTex.Canvas, null, 1.4f);
            Flat(b, Body, WearTone.Main, yp, yn, new[] { 0.083f }, 0.005f);
        }

        static void PufferJacket(KlocekWearBuilder b)
        {
            // Puffer jacket: quilted shiny shell and sleeves, a two-edged placket with a toothed zip between, a slider with
            // a pull and a cord, snaps, a high quilted stand collar open at the top over a fleece lining, zipped pockets,
            // a chest badge, elastic cuffs and a hem cord with stoppers.
            var t = PuffyTorsoRings(0.655f, 0.01f, 5, 0.026f);
            b.Tex(WearTex.Plastic);
            b.Loft(Body, WearTone.Main, 16, t);
            var up = new List<TRing> { AR(1.009f, 0.066f), AR(0.995f, 0.09f) };
            PuffRings(up, 0.995f, 1.28f, 3, 0.09f, 0.018f);
            up.Add(AR(1.33f, 0.088f, 3.4f));
            up.Add(AR(1.355f, 0.055f, 2.8f));
            up.Add(AR(1.362f, 0f));
            b.Loft(UpperArm, WearTone.Main, 10, up, true);
            var low = new List<TRing> { AR(0.815f, 0.062f), AR(0.8f, 0.088f) };
            PuffRings(low, 0.8f, 1.0f, 2, 0.086f, 0.018f);
            low.Add(AR(1.045f, 0.074f, 4f));
            low.Add(AR(1.075f, 0.042f, 3.5f));
            low.Add(AR(1.088f, 0f));
            b.Loft(LowerArm, WearTone.Main, 10, low, true);
            b.Tex(WearTex.Rubber);
            Cuffs(b, WearTone.Dark, 0.77f, 0.805f, 0.084f);

            // Placket: two edges standing past the puffs (the quilting runs into them), bending back up the collar front.
            float zLo = 1f, zHi = 0f;
            for (int i = 0; i <= 40; i++)
            {
                float z = Fz(t, 0f, Mathf.Lerp(0.66f, 1.29f, i / 40f));
                zLo = Mathf.Min(zLo, z);
                zHi = Mathf.Max(zHi, z);
            }
            float zA = zLo - 0.004f, th = zHi - zLo + 0.012f;
            Vector3 fw = Vector3.forward;
            b.Tex(WearTex.Plastic);
            Flat(b, Body, WearTone.Main, new[] { TV(0.0195f, 0.662f, zA), TV(0.0195f, 1.17f, zA), TV(0.022f, 1.225f, zA + 0.012f), TV(0.026f, 1.262f, zA + 0.02f) },
                new[] { fw, fw, fw, fw }, new[] { 0.0105f }, th, true);
            // Zip: tape, teeth 2.5 mm above it, the slider at the top of the closed part, its pull and cord.
            b.Tex(WearTex.Rubber);
            Flat(b, Body, WearTone.Charcoal, new[] { TV(0f, 0.668f, zLo - 0.004f), TV(0f, 1.17f, zLo - 0.004f), TV(0f, 1.225f, zLo + 0.008f), TV(0f, 1.256f, zLo + 0.014f) },
                new[] { fw, fw, fw, fw }, new[] { 0.0095f }, zHi - zLo + 0.008f);
            b.Tex(WearTex.StripesH, WearTone.Charcoal, 0.04f);
            Flat(b, Body, WearTone.Silver, new[] { TV(0f, 0.672f, zHi + 0.0005f), TV(0f, 1.17f, zHi + 0.0005f), TV(0f, 1.225f, zHi + 0.0125f), TV(0f, 1.25f, zHi + 0.0175f) },
                new[] { fw, fw, fw, fw }, new[] { 0.0045f }, 0.006f);
            b.Tex(WearTex.Metal);
            b.Box(Body, 0f, 1.246f, zHi + 0.026f, 0.016f, 0.022f, 0.008f, 0.003f, WearTone.Silver);
            b.Box(Body, 0f, 1.222f, zHi + 0.0315f, 0.009f, 0.034f, 0.003f, 0.0012f, WearTone.Silver);
            for (int s = -1; s <= 1; s += 2)
                foreach (float y in new[] { 0.86f, 1.12f })
                    b.Ball(Body, WearTone.Silver, s * 0.0195f, y, zHi + 0.0075f, 0.0055f, 0.0055f, 0.002f, 6, 2);
            b.Tex(WearTex.Rubber);
            float cz = zHi + 0.0325f;
            b.Tube(Body, WearTone.Black, 6, new[] { 0.0018f }, new[] { TV(0f, 1.21f, cz), TV(0.001f, 1.194f, cz + 0.001f), TV(0.002f, 1.178f, cz + 0.0015f) }, false, 0);
            b.Ball(Body, WearTone.Black, 0.002f, 1.174f, cz + 0.0015f, 0.0045f, 0.007f, 0.0045f, 6, 3);

            // High stand collar: two quilted rolls standing on the shoulders well proud of the chest and the back (the
            // head starts at y 1.35 right above), open at the front between the placket edges, a fleece lining inside.
            b.Tex(WearTex.Plastic);
            // The front of the collar drops 5.5 cm onto the chest and comes 1.8 cm forward, so it shows under the head.
            TRing CR(float y, float rx, float rz) => TR(y, rx, rz, 5f, 0f, 0.006f);
            Vector3 Drop(Vector3 q)
            {
                float f = Mathf.SmoothStep(0f, 1f, (q.z - 0.03f) / 0.14f);
                return q + TV(0f, -0.055f * f, 0.018f * f);
            }
            // Front rolls (mirrored) either side of the opening, meeting the back roll at the sides inside the shoulders.
            var hs = new[] { 1.262f, 1.286f, 1.31f, 1.331f, 1.347f };
            var rx = new[] { 0.14f, 0.15f, 0.142f, 0.148f, 0.138f };
            var rz = new[] { 0.17f, 0.196f, 0.178f, 0.191f, 0.172f };
            var front = new (TRing, float, float)[5];
            var back = new (TRing, float, float)[5];
            for (int i = 0; i < 5; i++)
            {
                front[i] = (CR(hs[i], rx[i], rz[i]), -18f, 78f - i * 0.9f);
                back[i] = (CR(hs[i], rx[i], rz[i]), 198f, 342f);
            }
            CWall(b, WearTone.Main, 10, front, 0.04f, Drop, true);
            CWall(b, WearTone.Main, 12, back, 0.04f);
            b.Tex(WearTex.Fur, null, 0.5f);
            CWall(b, WearTone.Cream, 4, new[] { (CR(1.27f, 0.112f, 0.155f), 48f, 79f), (CR(1.342f, 0.112f, 0.155f), 48f, 75f) }, 0.03f, Drop, true);

            // Zipped hand pockets along the second puff, a badge on the fourth.
            b.Tex(WearTex.StripesH, WearTone.Charcoal, 0.04f);
            const float py = 0.8455f;
            var pp = new List<Vector3>();
            var pn = new List<Vector3>();
            foreach (float x in new[] { 0.09f, 0.13f, 0.17f })
            {
                pn.Add(Nrm(t, x, py));
                pp.Add(TV(x, py, Fz(t, x, py)) + pn[pn.Count - 1] * 0.0008f);
            }
            Flat(b, Body, WearTone.Silver, pp, pn, new[] { 0.004f }, 0.0035f, true);
            b.Tex(WearTex.Metal);
            b.Ball(Body, WearTone.Silver, 0.088f, py - 0.008f, Fz(t, 0.088f, py) + 0.003f, 0.004f, 0.009f, 0.002f, 6, 2, 2f, true);
            b.Plain();
            Patch(b, WearTone.Accent, t, -0.115f, 1.0995f, 0.06f, 0.034f, 0.004f, 0.024f, 0.006f);
            Patch(b, WearTone.White, t, -0.115f, 1.0995f, 0.036f, 0.01f, 0.0068f, 0.024f, 0.002f);

            // Hem cord coming out at the front, cord locks and metal tips.
            b.Tex(WearTex.Rubber);
            const float hx = 0.15f;
            float hz = Fz(t, hx, 0.662f);
            b.Tube(Body, WearTone.Charcoal, 6, new[] { 0.0026f }, new[] { TV(hx, 0.672f, hz - 0.004f), TV(hx, 0.652f, hz + 0.003f), TV(hx + 0.002f, 0.625f, hz + 0.0045f), TV(hx + 0.003f, 0.598f, hz + 0.0045f) }, true, 0);
            b.Ball(Body, WearTone.Black, hx + 0.002f, 0.62f, hz + 0.0045f, 0.0075f, 0.011f, 0.0065f, 6, 3, 2f, true);
        }
    }
}
