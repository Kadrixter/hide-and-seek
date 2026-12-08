using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shoes 1..8, smooth lasts with soles, collars, laces and straps (<see cref="Last"/>, .FeetParts.cs). They hang on
    /// the shins; the inner side stops at x 0.002 so the two feet never overlap, boot shafts go over the trouser hems.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] FeetItems() => new[]
        {
            I("Trampki", 0xc0392b, b =>
            {
                // Canvas low-top: white rubber sole with a toe bumper and a tread underneath, padded collar, tongue,
                // white laces, a heel strip and a round ankle patch.
                var up = LowLast();
                var sole = SoleOf(up, 0.033f, 0.026f, 0.004f);
                b.Tex(WearTex.Canvas, null, 0.8f);
                Foot(b, WearTone.Main, up);
                Collar(b, WearTone.Main, 0.124f);
                Tongue(b, WearTone.Main, up, 0.138f, 0.148f);
                b.Tex(WearTex.Tread, null, 0.8f);
                Foot(b, WearTone.White, sole);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.White, up, 0.04f, 0.011f, 0.134f, 0.152f, 0.17f);
                b.Tex(WearTex.Rubber);
                HeelStrip(b, WearTone.White, 0.03f, 0.13f, -0.1365f);
                float px = up.X(0.07f, -0.07f);
                b.Ball(LowerLeg, WearTone.White, px + 0.001f, 0.07f, -0.07f, 0.0055f, 0.02f, 0.02f, 8, 3, 2f, true);
            }),
            I("Glany", 0x232427, b =>
            {
                // Eight-hole leather boot: round bulbous toe, chunky ribbed sole with the yellow welt stitch, laces up the
                // front of the shaft over a darker tongue, a back seam and a two-tone heel loop.
                var up = LowLast(0.002f, 0.06f, 3f);
                var sole = SoleOf(up, 0.042f, 0.004f, 0f, 0.005f, 8f);
                var welt = sole.Grow(0.003f, _ => 0.036f, _ => 0.03f);
                welt.In = 0.1f;
                welt.Stations = 7;
                welt.Seg = 8;
                b.Tex(WearTex.Leather);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.25f, seg: 14);
                HeelStrip(b, WearTone.Dark, 0.065f, 0.215f, -0.137f, 0.012f, 0.002f);
                float zf = ShaftFront(s, ShX);
                b.Tube(LowerLeg, WearTone.Deep, 6, new[] { 0.004f },
                    new[] { V(ShX, 0.1f, 0.15f), V(ShX, 0.118f, zf + 0.002f), V(ShX, 0.245f, zf + 0.002f) },
                    true, 1, 7f, 4f, Vector3.right);
                b.Tex(WearTex.Tread, null, 0.7f);
                Foot(b, WearTone.Charcoal, sole);
                b.Tex(WearTex.Cotton);
                Foot(b, WearTone.Yellow, welt);
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.13f + i * 0.03f, h = 0.036f;
                    b.Tube(LowerLeg, WearTone.Black, 4, new[] { 0.003f },
                        new[] { V(ShX - h, y, ShaftFront(s, ShX - h) - 0.003f), V(ShX - h * 0.6f, y + 0.002f, zf + 0.009f), V(ShX + h * 0.6f, y + 0.002f, zf + 0.009f), V(ShX + h, y, ShaftFront(s, ShX + h) - 0.003f) },
                        true, 0, 1.5f, 2f, Vector3.up);
                }
                Laces(b, WearTone.Black, up, 0.036f, 0.007f, 0.14f, 0.16f);
                b.Tex(WearTex.StripesV, WearTone.Black, 0.35f);
                HeelTab(b, WearTone.Yellow, 0.25f, -0.134f);
            }),
            I("Kalosze", 0x2e7d32, b =>
            {
                // Rubber wellingtons: a flared shaft with a light band at the top, a pull tab, a round badge, a chunky
                // tread sole and a rubber toe bumper.
                var up = LowLast(0.002f, 0.06f, 3f);
                var sole = SoleOf(up, 0.032f, 0.018f, 0f, 0.004f, 8f);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.275f, 0.116f, 0.128f, 0.008f, seg: 16);
                Band(b, WearTone.Light, ShaftAt(s, 0.008f, 0.275f, 0.262f), 0.238f, 0.262f, 0.003f, 16);
                b.Tex(WearTex.Plastic);
                b.Ball(LowerLeg, WearTone.Accent, ShaftSide(ShaftAt(s, 0.008f, 0.275f, 0.205f), -0.01f) + 0.002f, 0.205f, -0.01f, 0.004f, 0.017f, 0.017f, 8, 3, 2f, true);
                b.Tex(WearTex.Rubber);
                HeelTab(b, WearTone.Light, 0.276f, -0.143f, 0.018f);
                b.Tex(WearTex.Tread, null, 0.9f);
                Foot(b, WearTone.Deep, sole);
            }),
            I("Klapki", 0x1e5bb8, b =>
            {
                // Foam flip-flops under a bare foot: a two-layer sole (light footbed on a treaded base) and a Y strap
                // from the toe post round both sides of the foot.
                var foot = BareFoot(b);
                var sole = SoleOf(foot, 0.022f, 0.004f, 0.002f, 0.008f, 6f, false);
                sole.Toe = 0.218f;
                var bed = sole.Grow(-0.004f, _ => 0.023f, _ => 0.01f);
                bed.In = sole.In - 0.004f;
                b.Tex(WearTex.Tread, null, 0.8f);
                Foot(b, WearTone.Main, sole);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.Light, bed);
                Vector3 post = V(ShX - 0.055f, 0.03f, 0.172f), top = V(ShX - 0.05f, foot.Y(ShX - 0.05f, 0.15f) + 0.004f, 0.148f);
                b.Tex(WearTex.Leather);
                b.Tube(LowerLeg, WearTone.Dark, 4, new[] { 0.0025f }, new[] { post, top, foot.Around(0.12f, 72f, 0.004f), foot.Around(0.095f, 30f, 0.004f), foot.Around(0.08f, -12f, 0.004f) }, true, 1, 2.8f, 4f, Vector3.forward);
                b.Tube(LowerLeg, WearTone.Dark, 4, new[] { 0.0025f }, new[] { top, foot.Around(0.13f, 128f, 0.004f), foot.Around(0.1f, 165f, 0.004f), foot.Around(0.085f, 192f, 0.004f) }, true, 1, 2.8f, 4f, Vector3.forward);
                b.Tex(WearTex.Plastic);
                b.Ball(LowerLeg, WearTone.Accent, top.x, top.y + 0.001f, top.z, 0.009f, 0.006f, 0.009f, 8, 3, 2f, true);
            }),
            I("Eleganckie", 0x3b2416, b =>
            {
                // Polished oxford: shapely toe with a cap-toe seam, closed lacing on two flaps, thin leather sole with a
                // separate stacked heel, a low collar and a back seam.
                var up = LowLast(-0.002f, 0.042f, 3.6f);
                up.Taper = 0.1f;
                up.Bot = _ => -0.002f;
                var sole = SoleOf(up, 0.018f, 0f, 0f, 0.0015f, 8f);
                b.Tex(WearTex.Leather, null, 0.7f);
                Foot(b, WearTone.Main, up);
                Collar(b, WearTone.Main, 0.12f, 3f, 0.01f, 32f);
                Strap(b, WearTone.Dark, up, 0.152f, 0.002f, 0.0015f, 0.0025f, -8f, 188f, 9, -0.15f);
                foreach (float dx in new[] { -0.02f, 0.02f })
                    b.Tube(LowerLeg, WearTone.Main, 4, new[] { 0.002f },
                        new[] { V(ShX + dx, up.Y(ShX + dx, 0.09f) - 0.002f, 0.09f), V(ShX + dx, up.Y(ShX + dx, 0.115f) + 0.002f, 0.115f), V(ShX + dx * 0.8f, up.Y(ShX + dx, 0.14f) + 0.002f, 0.14f) },
                        true, 1, 6f, 4f, Vector3.right);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.Black, up, 0.024f, 0.006f, 0.1f, 0.115f, 0.13f);
                b.Tex(WearTex.Leather);
                HeelStrip(b, WearTone.Dark, 0.02f, 0.11f, -0.1355f, 0.01f, 0.003f);
                Foot(b, WearTone.Black, sole);
                b.Tex(WearTex.Rubber);
                HeelBlock(b, WearTone.Deep, sole, -0.058f, 0.024f);
            }),
            I("Sportowe", 0x1e5bb8, b =>
            {
                // Running shoe: breathable mesh upper, thick white midsole rising at the heel, a treaded outsole, swoosh
                // stripes on the side, a padded dark collar, laces and a heel tab.
                var up = LowLast(0.002f, 0.05f, 3.6f);
                var mid = SoleOf(up, 0.044f, 0.022f, 0.012f, 0.005f, 6f);
                mid.Bot = _ => 0.002f;
                var outs = mid.Grow(0.003f, _ => 0.008f, _ => -0.004f);
                outs.N = 8f;
                outs.Stations = 7;
                outs.Seg = 10;
                b.Tex(WearTex.Mesh);
                Foot(b, WearTone.Main, up);
                Tongue(b, WearTone.Light, up, 0.138f, 0.15f);
                b.Tex(WearTex.Knit);
                Collar(b, WearTone.Dark, 0.128f, 5f);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.White, mid);
                b.Tex(WearTex.Tread, null, 0.7f);
                Foot(b, WearTone.Charcoal, outs);
                b.Tex(WearTex.Plastic);
                SideBand(b, WearTone.Accent, up, 0.007f, 0.002f, 0.003f, new Vector2(0.05f, -0.1f), new Vector2(0.06f, -0.03f), new Vector2(0.08f, 0.04f), new Vector2(0.092f, 0.085f));
                SideBand(b, WearTone.White, up, 0.004f, 0.002f, 0.003f, new Vector2(0.05f, -0.06f), new Vector2(0.065f, 0.0f), new Vector2(0.078f, 0.05f));
                HeelStrip(b, WearTone.Accent, 0.05f, 0.145f, -0.1365f, 0.013f);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.White, up, 0.038f, 0.011f, 0.13f, 0.146f, 0.162f, 0.178f);
            }),
            I("Kapcie króliczki", 0xe86aa6, b =>
            {
                // Fluffy bunny slippers: a puffy fur body, a felt sole, a white fur cuff, upright ears with pale insides,
                // button eyes, a pink nose and a cotton tail at the heel.
                var up = LowLast(0.012f, 0.078f, 2.8f);
                up.Out = 0.118f;
                up.Taper = 0.02f;
                var sole = SoleOf(up, 0.02f, 0f, 0f, 0.003f, 8f);
                sole.Stations = 7;
                sole.Seg = 10;
                b.Tex(WearTex.Fur, null, 0.7f);
                Foot(b, WearTone.Main, up);
                Collar(b, WearTone.White, 0.136f, 0f, 0.016f, 22f, 0.1135f, 0.126f, 14);
                b.Ball(LowerLeg, WearTone.White, ShX, 0.07f, -0.142f, 0.03f, 0.028f, 0.024f, 10, 5, 2f, true);
                foreach (float side in new[] { -1f, 1f })
                {
                    var e = up.Around(0.115f, 90f - side * 32f, -0.006f);
                    var rot = Quaternion.Euler(-18f, 0f, -side * 14f);
                    b.Ball(LowerLeg, WearTone.Main, e.x, e.y + 0.055f, e.z, 0.021f, 0.062f, 0.011f, 8, 4, 2f, true, rot);
                    b.Plain();
                    b.Ball(LowerLeg, WearTone.Pale, e.x, e.y + 0.058f, e.z + 0.0105f, 0.012f, 0.044f, 0.003f, 6, 3, 2f, true, rot);
                    b.Tex(WearTex.Plastic);
                    var eye = up.Around(0.172f, 90f - side * 38f, -0.004f);
                    b.Ball(LowerLeg, WearTone.Black, eye.x, eye.y, eye.z, 0.01f, 0.012f, 0.008f, 6, 3, 2f, true);
                    b.Tex(WearTex.Fur, null, 0.7f);
                }
                b.Plain();
                var nose = up.Around(0.194f, 80f, -0.002f);
                b.Ball(LowerLeg, WearTone.Pink, ShX, nose.y, nose.z, 0.011f, 0.008f, 0.008f, 6, 3, 2f, true);
                b.Tex(WearTex.Felt);
                Foot(b, WearTone.Pale, sole);
            }),
            I("Płetwy", 0xf1c40f, b =>
            {
                // Diving fins: a rubber foot pocket with an adjustable heel strap and buckle, and a long ribbed blade
                // flaring forward (only forward: the toe of the foot pocket is where the blade starts).
                var up = LowLast(0.004f, 0.062f, 3.4f);
                var sole = SoleOf(up, 0.02f, 0.01f, 0f, 0.004f, 8f);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.Dark, up);
                Foot(b, WearTone.Dark, sole);
                Loop(b, WearTone.Black, ShIn + 0.112f, -0.004f, 0.114f, 0.131f, 0.078f, 0.012f, 0.0025f, 150f, 392f, 11);
                b.Tex(WearTex.Metal);
                b.Box(LowerLeg, 0.2265f, 0.078f, 0.025f, 0.006f, 0.03f, 0.026f, 0.003f, WearTone.Silver);
                b.Box(WearJoint.LowerLegL, -0.2265f, 0.078f, 0.025f, 0.006f, 0.03f, 0.026f, 0.003f, WearTone.Silver);
                var blade = new List<KlocekMeshBuilder.Ring>();
                float[] zs = { 0.02f, 0.03f, 0.1f, 0.2f, 0.3f, 0.4f, 0.47f, 0.505f, 0.52f, 0.525f };
                float[] rs = { 0f, 0.09f, 0.1f, 0.108f, 0.118f, 0.126f, 0.128f, 0.12f, 0.1f, 0f };
                for (int i = 0; i < zs.Length; i++)
                    blade.Add(RZ(ShIn + 0.003f + Mathf.Max(rs[i], 0.1f), 0.007f, zs[i], rs[i], i == 0 || i == zs.Length - 1 ? 0f : 0.007f, 4f));
                b.Tex(WearTex.StripesV, WearTone.Dark, 0.6f);
                b.Loft(LowerLeg, WearTone.Main, 12, blade, true);
                b.Tex(WearTex.Rubber);
                foreach (float k in new[] { -1f, 1f })
                {
                    var rail = new Vector3[5];
                    for (int i = 0; i < 5; i++)
                    {
                        float z = Mathf.Lerp(0.12f, 0.47f, i / 4f), r = Mathf.Lerp(0.1f, 0.128f, i / 4f) - 0.006f;
                        rail[i] = V(ShIn + 0.003f + Mathf.Max(r + 0.006f, 0.1f) + k * r, 0.016f, z);
                    }
                    b.Tube(LowerLeg, WearTone.Dark, 6, new[] { 0.006f, 0.008f, 0.004f }, rail, true, 2, 1f);
                }
            }),
        };
    }
}
