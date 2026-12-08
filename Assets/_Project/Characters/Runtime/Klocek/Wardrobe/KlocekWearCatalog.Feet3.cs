using System;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>The third batch of the feet slot (items 14..21), built like 1..8 (.FeetParts.cs, .FeetParts2.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] ExtraFeetItems() => new[]
        {
            I("Buty koszykarskie", 0xc0392b, b =>
            {
                // High-top basketball shoes: white leather foot with a coloured padded ankle and toe cap, a fat cupsole
                // with a coloured tread, laces up to a tall tongue, a velcro ankle strap and a star logo on the side.
                var up = LowLast(0.004f, 0.056f, 3.6f);
                up.Stations = 8;
                var sole = SoleOf(up, 0.046f, 0.016f, 0.006f, 0.005f, 6f);
                sole.Bot = _ => 0.002f;
                sole.Stations = 6;
                var outs = sole.Grow(0.003f, _ => 0.008f, _ => -0.004f);
                outs.N = 8f;
                outs.Stations = 6;
                outs.Seg = 10;
                b.Tex(WearTex.Leather, null, 0.7f);
                Foot(b, WearTone.White, up);
                var s = Shaft(b, WearTone.Main, 0.168f, 0.1165f, 0.128f, 0f, 4f, 14, 0.014f);
                ToeCap(b, WearTone.Main, up, 0.135f, 0.003f);
                Tongue(b, WearTone.White, up, 0.145f, 0.19f, 0.034f, 0.006f, ShaftFront(s, ShX) + 0.003f);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.White, sole);
                b.Tex(WearTex.Tread, null, 0.8f);
                Foot(b, WearTone.Main, outs);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.White, up, 0.038f, 0.012f, 0.14f, 0.16f);
                float zf = ShaftFront(s, ShX);
                for (int i = 0; i < 2; i++)
                {
                    float y = 0.115f + i * 0.026f, h = 0.036f;
                    b.Tube(LowerLeg, WearTone.White, 4, new[] { 0.003f },
                        new[] { V(ShX - h, y, ShaftFront(s, ShX - h) - 0.003f), V(ShX - h * 0.6f, y + 0.002f, zf + 0.014f), V(ShX + h * 0.6f, y + 0.002f, zf + 0.014f), V(ShX + h, y, ShaftFront(s, ShX + h) - 0.003f) },
                        true, 0, 1.5f, 2f, Vector3.up);
                }
                b.Tex(WearTex.Rubber);
                Loop(b, WearTone.Black, s.x, s.y, s.z + 0.004f, s.w + 0.004f, 0.152f, 0.011f, 0.0028f, -25f, 205f, 7);
                b.Tex(WearTex.Stars, WearTone.White, 0.35f);
                b.Ball(LowerLeg, WearTone.Accent, ShaftSide(s, -0.03f) + 0.001f, 0.105f, -0.03f, 0.004f, 0.026f, 0.026f, 8, 3, 2f, true);
            }),
            I("Korki piłkarskie", 0xe67e22, b =>
            {
                // Football boots: a sleek low upper with three side stripes, a knitted sock collar, a hard plastic
                // plate underneath with round studs (the studs reach y -0.005, the plate stays above the floor).
                var up = LowLast(-0.004f, 0.044f, 3.8f);
                up.Taper = 0.09f;
                var plate = SoleOf(up, 0.016f, 0.006f, 0.004f, 0.002f, 8f);
                plate.Bot = _ => 0.0f;
                b.Tex(WearTex.Leather, null, 0.6f);
                Foot(b, WearTone.Main, up);
                b.Tex(WearTex.Knit);
                Collar(b, WearTone.Deep, 0.132f, 0f, 0.012f, 30f);
                b.Tex(WearTex.Plastic);
                for (int i = 0; i < 3; i++)
                    SideBand(b, WearTone.White, up, 0.005f, 0.002f, 0.003f, new Vector2(0.03f, -0.02f + i * 0.026f), new Vector2(0.07f, 0.0f + i * 0.026f), new Vector2(0.092f, 0.018f + i * 0.026f));
                Foot(b, WearTone.Black, plate);
                foreach (var st in new[] { new Vector2(-0.045f, -0.095f), new Vector2(0.045f, -0.095f), new Vector2(-0.055f, 0.05f), new Vector2(0.055f, 0.05f), new Vector2(-0.045f, 0.13f), new Vector2(0.045f, 0.13f) })
                    b.Ball(LowerLeg, WearTone.White, ShX + st.x, 0.002f, st.y, 0.011f, 0.007f, 0.011f, 6, 2, 2f, true);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.White, up, 0.034f, 0.006f, 0.118f, 0.136f, 0.154f);
            }),
            I("Buty wyścigowe", 0x1e5bb8, b =>
            {
                // Racing boots (they go with the racing helmet): soft suede ankle boots, a thin rubber sole wrapping
                // up the rounded heel, a velcro strap with a metal tab, a side stripe and a chequered heel patch.
                var up = LowLast(-0.004f, 0.046f, 4f);
                up.Taper = 0.1f;
                var sole = SoleOf(up, 0.014f, 0.012f, 0.03f, 0.002f, 8f);
                b.Tex(WearTex.Felt);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.172f, 0.1165f, 0.128f, 0f, 4f, 14, 0.012f);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.Black, sole);
                b.Tex(WearTex.Plastic);
                SideBand(b, WearTone.Accent, up, 0.006f, 0.002f, 0.003f, new Vector2(0.045f, -0.11f), new Vector2(0.06f, -0.02f), new Vector2(0.07f, 0.06f), new Vector2(0.068f, 0.15f));
                b.Tex(WearTex.Checker, WearTone.Black, 0.25f);
                HeelStrip(b, WearTone.White, 0.06f, 0.16f, s.y - s.w - 0.0015f, 0.022f, 0f);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.Light, up, 0.034f, 0.006f, 0.12f, 0.138f, 0.156f);
                b.Tex(WearTex.Rubber);
                Loop(b, WearTone.Black, s.x, s.y, s.z + 0.004f, s.w + 0.004f, 0.135f, 0.012f, 0.003f, -20f, 200f, 9);
                b.Tex(WearTex.Metal);
                b.Box(LowerLeg, ShaftSide(s, 0.03f) + 0.009f, 0.135f, 0.03f, 0.006f, 0.02f, 0.03f, 0.003f, WearTone.Silver);
                b.Box(WearJoint.LowerLegL, -(ShaftSide(s, 0.03f) + 0.009f), 0.135f, 0.03f, 0.006f, 0.02f, 0.03f, 0.003f, WearTone.Silver);
            }),
            I("Buty taktyczne", 0xc8a06a, b =>
            {
                // Tactical boots: a canvas shaft with a padded top, a leather toe cap and heel, lace rungs up the front,
                // a heel pull loop and a deep lug sole.
                var up = LowLast(0.002f, 0.06f, 3f);
                up.Stations = 8;
                var sole = SoleOf(up, 0.05f, 0.012f, 0.004f, 0.005f, 8f);
                b.Tex(WearTex.Canvas);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.26f, 0.116f, 0.128f, 0f, 4f, 14);
                b.Tex(WearTex.Quilt);
                Band(b, WearTone.Dark, s, 0.232f, 0.258f, 0.004f, 14);
                b.Tex(WearTex.Leather);
                ToeCap(b, WearTone.Dark, up, 0.12f, 0.003f);
                HeelStrip(b, WearTone.Dark, 0.05f, 0.14f, s.y - s.w - 0.0015f, 0.03f, 0f);
                float zf = ShaftFront(s, ShX);
                b.Tube(LowerLeg, WearTone.Dark, 6, new[] { 0.004f },
                    new[] { V(ShX, 0.1f, 0.15f), V(ShX, 0.118f, zf + 0.002f), V(ShX, 0.23f, zf + 0.002f) }, true, 1, 7f, 4f, Vector3.right);
                b.Tex(WearTex.Cotton);
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.13f + i * 0.036f, h = 0.036f;
                    b.Tube(LowerLeg, WearTone.Black, 4, new[] { 0.003f },
                        new[] { V(ShX - h, y, ShaftFront(s, ShX - h) - 0.003f), V(ShX - h * 0.6f, y + 0.002f, zf + 0.009f), V(ShX + h * 0.6f, y + 0.002f, zf + 0.009f), V(ShX + h, y, ShaftFront(s, ShX + h) - 0.003f) },
                        true, 0, 1.5f, 2f, Vector3.up);
                }
                Laces(b, WearTone.Black, up, 0.036f, 0.007f, 0.14f, 0.16f);
                b.Tex(WearTex.Tread, null, 1.3f);
                Foot(b, WearTone.Charcoal, sole);
                b.Tex(WearTex.Rubber);
                HeelTab(b, WearTone.Black, 0.26f, -0.134f);
            }),
            I("Buty Mikołaja", 0x18181a, b =>
            {
                // Santa's boots: glossy black leather, a thick white fur roll round the top, a belt with a gold buckle
                // round the shaft and a sturdy treaded sole with a heel.
                var up = LowLast(0.002f, 0.058f, 3.2f);
                up.Stations = 8;
                var sole = SoleOf(up, 0.03f, 0.006f, 0f, 0.004f, 8f);
                sole.Stations = 6;
                b.Tex(WearTex.Leather, null, 0.6f);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.235f, 0.116f, 0.128f, 0.006f, 4f, 14);
                var r = ShaftAt(s, 0.006f, 0.235f, 0.15f);
                Band(b, WearTone.Black, r, 0.128f, 0.152f, 0.003f, 14);
                b.Tex(WearTex.Metal);
                float bz = ShaftFront(r, ShX) + 0.004f;
                b.Box(LowerLeg, ShX, 0.14f, bz, 0.042f, 0.034f, 0.006f, 0.004f, WearTone.Gold);
                b.Box(WearJoint.LowerLegL, -ShX, 0.14f, bz, 0.042f, 0.034f, 0.006f, 0.004f, WearTone.Gold);
                b.Plain();
                b.Box(LowerLeg, ShX, 0.14f, bz + 0.002f, 0.024f, 0.016f, 0.006f, 0.002f, WearTone.Black);
                b.Box(WearJoint.LowerLegL, -ShX, 0.14f, bz + 0.002f, 0.024f, 0.016f, 0.006f, 0.002f, WearTone.Black);
                b.Tex(WearTex.Fur, null, 0.6f);
                FurRoll(b, WearTone.White, s, 0.006f, 0.235f, 0.055f, 0.02f);
                b.Tex(WearTex.Tread, null, 0.9f);
                Foot(b, WearTone.Charcoal, sole);
                b.Tex(WearTex.Rubber);
                HeelBlock(b, WearTone.Black, sole, -0.06f, 0.036f);
            }),
            I("Ciżmy czarodzieja", 0x4527a0, b =>
            {
                // Wizard's slippers: star-spangled felt with a long pointed toe curling up into a gold bell, a turned-down
                // cuff with a gold band and a thin dark sole.
                Func<Vector3, Vector3> curl = q =>
                {
                    float t = Mathf.Max(0f, q.z - 0.16f);
                    q.y += 5.5f * t * t;
                    q.z -= 1.2f * t * t;
                    return q;
                };
                var up = new Last { Toe = 0.28f, ToeP = 2.2f, Taper = 0.02f, N = 3.4f, Stations = 12,
                    Top = Prof(-0.13f, 0.112f, 0.09f, 0.112f, 0.15f, 0.098f, 0.2f, 0.07f, 0.25f, 0.05f, 0.28f, 0.032f) };
                var sole = SoleOf(up, 0.014f, 0f, 0f, 0.002f, 8f);
                sole.Toe = 0.2f;
                b.Tex(WearTex.Stars, WearTone.Gold, 0.8f);
                Foot(b, WearTone.Main, up, curl);
                b.Tex(WearTex.Felt);
                Collar(b, WearTone.Dark, 0.15f, 0f, 0.012f, 0f, 0.1165f, 0.13f, 16);
                Foot(b, WearTone.Deep, sole);
                b.Tex(WearTex.Metal);
                Loop(b, WearTone.Gold, ShIn + 0.1165f, -0.005f, 0.1205f, 0.134f, 0.13f, 0.006f, 0.002f, 90f, 450f, 13);
                var tip = curl(V(ShX, 0.02f, 0.284f));
                b.Ball(LowerLeg, WearTone.Gold, tip.x, tip.y - 0.004f, tip.z + 0.004f, 0.015f, 0.016f, 0.015f, 10, 5, 2f, true);
                b.Plain();
                b.Ball(LowerLeg, WearTone.Charcoal, tip.x, tip.y - 0.019f, tip.z + 0.004f, 0.005f, 0.004f, 0.005f, 6, 3, 2f, true);
            }),
            I("Wrotki", 0xececec, b =>
            {
                // Retro quad roller skates: a leather boot with laces, a silver plate, trucks with four wheels in the
                // player's accent colour (the front pair in front of the toe, the rear pair behind the heel, so they
                // reach the floor without the foot sinking) and a red toe stop.
                var up = LowLast(0.004f, 0.06f, 3.4f);
                var plate = SoleOf(up, 0.024f, 0f, 0f, 0.003f, 8f);
                plate.Stations = 7;
                plate.Seg = 10;
                b.Tex(WearTex.Leather, null, 0.7f);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.19f, 0.1165f, 0.128f, 0f, 4f, 14, 0.014f);
                Tongue(b, WearTone.Light, up, 0.145f, 0.2f, 0.034f, 0.006f, ShaftFront(s, ShX) + 0.003f);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.Accent, up, 0.038f, 0.012f, 0.14f, 0.16f);
                float zf = ShaftFront(s, ShX);
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.115f + i * 0.028f, h = 0.036f;
                    b.Tube(LowerLeg, WearTone.Accent, 4, new[] { 0.003f },
                        new[] { V(ShX - h, y, ShaftFront(s, ShX - h) - 0.003f), V(ShX - h * 0.6f, y + 0.002f, zf + 0.014f), V(ShX + h * 0.6f, y + 0.002f, zf + 0.014f), V(ShX + h, y, ShaftFront(s, ShX + h) - 0.003f) },
                        true, 0, 1.5f, 2f, Vector3.up);
                }
                b.Tex(WearTex.Metal);
                Foot(b, WearTone.Silver, plate);
                foreach (float az in new[] { 0.2f, -0.155f })
                {
                    b.Tube(LowerLeg, WearTone.Silver, 6, new[] { 0.008f }, new[] { V(ShX, 0.022f, az * 0.72f), V(ShX, 0.024f, az) }, true, 1);
                    b.Tube(LowerLeg, WearTone.Gray, 6, new[] { 0.005f }, new[] { V(ShX - 0.052f, 0.024f, az), V(ShX + 0.052f, 0.024f, az) }, true, 1);
                    b.Tex(WearTex.Rubber);
                    foreach (float wx in new[] { ShX - 0.062f, ShX + 0.062f })
                        b.Loft(LowerLeg, WearTone.Accent, 8, new[]
                        {
                            RX(wx - 0.016f, 0.024f, az, 0f, 0f), RX(wx - 0.016f, 0.024f, az, 0.025f, 0.025f),
                            RX(wx + 0.016f, 0.024f, az, 0.025f, 0.025f), RX(wx + 0.016f, 0.024f, az, 0f, 0f),
                        }, true);
                    b.Tex(WearTex.Metal);
                }
                b.Tex(WearTex.Rubber);
                b.Ball(LowerLeg, WearTone.Red, ShX, 0.03f, 0.205f, 0.02f, 0.02f, 0.02f, 8, 4, 2f, true);
            }),
            I("Śniegowce", 0x1b2a4a, b =>
            {
                // Puffy snow boots: a quilted nylon shaft flaring out, a rubber lower shell, a fur rim, a drawstring
                // with a toggle and a deep treaded sole.
                var up = LowLast(0.01f, 0.07f, 3f);
                up.Out = 0.118f;
                up.Stations = 8;
                var shell = up.Grow(0.004f, z => 0.058f + 0.01f * Smooth01((z - 0.12f) / 0.08f), _ => -0.002f);
                shell.N = 5f;
                shell.Stations = 8;
                var sole = SoleOf(up, 0.034f, 0.008f, 0f, 0.008f, 8f);
                b.Tex(WearTex.Quilt, null, 0.8f);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.25f, 0.118f, 0.13f, 0.012f, 3.6f, 14);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.Deep, shell);
                b.Tex(WearTex.Fur, null, 0.6f);
                FurRoll(b, WearTone.Cream, s, 0.012f, 0.25f, 0.04f, 0.014f);
                b.Tex(WearTex.Cotton);
                var r = ShaftAt(s, 0.012f, 0.25f, 0.2f);
                Loop(b, WearTone.Accent, r.x, r.y, r.z + 0.004f, r.w + 0.004f, 0.2f, 0.003f, 0.003f, 100f, -40f, 9, 3.6f);
                b.Tex(WearTex.Plastic);
                var tg = V(ShaftSide(r, 0.06f, 3.6f) + 0.008f, 0.19f, 0.06f);
                b.Ball(LowerLeg, WearTone.Black, tg.x, tg.y, tg.z, 0.007f, 0.012f, 0.007f, 6, 3, 2f, true);
                b.Tex(WearTex.Tread, null, 1.2f);
                Foot(b, WearTone.Charcoal, sole);
            }),
        };
    }
}
