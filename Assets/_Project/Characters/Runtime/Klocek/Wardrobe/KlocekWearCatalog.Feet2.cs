using System;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>The second batch of shoes (items 9..13), built like 1..8 (.FeetParts.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] MoreFeetItems() => new[]
        {
            I("Kowbojki", 0x8b5a2b, b =>
            {
                // Western boots: a pointed toe with a darker toe cap, a tall flared shaft with stitched scrolls and pull
                // straps, a stacked heel and a spur on a strap round the ankle.
                var up = new Last { Toe = 0.222f, ToeP = 2.6f, Taper = 0f, N = 3.4f, Top = Prof(-0.13f, 0.11f, 0.1f, 0.11f, 0.15f, 0.1f, 0.19f, 0.075f, 0.222f, 0.045f) };
                var sole = SoleOf(up, 0.016f, 0.004f, 0f, 0.003f, 8f);
                b.Tex(WearTex.Leather);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.29f, 0.116f, 0.128f, 0.012f, seg: 14);
                Strap(b, WearTone.Dark, up, 0.165f, 0.004f, 0.002f, 0.003f, -10f, 190f, 7, -0.25f);
                b.Tex(WearTex.Cotton);
                foreach (float k in new[] { -1f, 1f })
                {
                    var path = new Vector3[6];
                    for (int i = 0; i < path.Length; i++)
                    {
                        float y = Mathf.Lerp(0.11f, 0.26f, i / 5f), z = -0.006f + k * (0.035f + 0.02f * Mathf.Sin(i * 1.4f));
                        path[i] = V(ShaftSide(ShaftAt(s, 0.012f, 0.29f, y), z) + 0.0025f, y, z);
                    }
                    b.Tube(LowerLeg, WearTone.Cream, 4, new[] { 0.0018f }, path, true, 1, 1.4f);
                }
                b.Tex(WearTex.Leather);
                var st = ShaftAt(s, 0.012f, 0.29f, 0.29f);
                foreach (float k in new[] { -1f, 1f })
                {
                    float z = -0.006f + k * 0.05f, sx = ShaftSide(st, z);
                    b.Tube(LowerLeg, WearTone.Dark, 4, new[] { 0.002f },
                        new[] { V(sx - 0.004f, 0.272f, z), V(sx + 0.006f, 0.3f, z), V(sx - 0.004f, 0.318f, z), V(sx - 0.03f, 0.31f, z) },
                        true, 1, 6f, 4f, Vector3.forward);
                }
                Foot(b, WearTone.Deep, sole);
                HeelBlock(b, WearTone.Dark, sole, -0.06f, 0.045f);
                Loop(b, WearTone.Deep, s.x, s.y, s.z + 0.004f, s.w + 0.004f, 0.075f, 0.007f, 0.002f, 150f, 390f, 7);
                b.Tex(WearTex.Metal);
                b.Tube(LowerLeg, WearTone.Silver, 4, new[] { 0.003f }, new[] { V(ShX, 0.075f, -0.13f), V(ShX, 0.07f, -0.165f) }, true, 1);
                b.Ball(LowerLeg, WearTone.Silver, ShX, 0.07f, -0.175f, 0.0035f, 0.017f, 0.017f, 10, 3, 1.2f, true);
            }),
            I("Sandały", 0x6d4c33, b =>
            {
                // Leather sandals on a bare foot: a cork footbed on a treaded sole, two straps over the toes and the
                // instep, an ankle strap with a gold buckle and a heel strap.
                var foot = BareFoot(b);
                var sole = SoleOf(foot, 0.03f, 0.004f, 0.002f, 0.008f, 6f, false);
                sole.Toe = 0.218f;
                sole.Seg = 10;
                var bed = sole.Grow(-0.004f, _ => 0.03f, _ => 0.012f);
                bed.In = sole.In - 0.004f;
                bed.Stations = 7;
                b.Tex(WearTex.Tread, null, 0.8f);
                Foot(b, WearTone.Deep, sole);
                b.Tex(WearTex.Felt);
                Foot(b, WearTone.Tan, bed);
                b.Tex(WearTex.Leather);
                Strap(b, WearTone.Main, foot, 0.14f, 0.011f, 0.003f, 0.004f, -15f, 195f, 7, 0.2f);
                Strap(b, WearTone.Main, foot, 0.06f, 0.012f, 0.003f, 0.004f, -15f, 195f, 7, -0.2f);
                Loop(b, WearTone.Main, ShX, -0.035f, 0.119f, 0.101f, 0.075f, 0.009f, 0.003f, 160f, 380f, 9);
                HeelStrip(b, WearTone.Main, 0.025f, 0.08f, -0.1365f, 0.011f, 0f);
                b.Tex(WearTex.Metal);
                var bk = foot.Around(0.06f, 8f, 0.008f);
                b.Box(LowerLeg, bk.x, bk.y, bk.z, 0.005f, 0.026f, 0.022f, 0.002f, WearTone.Gold);
                b.Box(WearJoint.LowerLegL, -bk.x, bk.y, bk.z, 0.005f, 0.026f, 0.022f, 0.002f, WearTone.Gold);
            }),
            I("Buty narciarskie", 0x1e5bb8, b =>
            {
                // Hard plastic ski boots: a tall shell with four buckle straps and silver levers, a velcro power strap,
                // a quilted liner showing at the top and a flat sole with binding lips at the toe and the heel.
                var up = LowLast(0.012f, 0.078f, 3f);
                up.Out = 0.12f;
                up.Taper = 0.03f;
                var sole = SoleOf(up, 0.03f, 0f, 0f, 0.004f, 9f);
                b.Tex(WearTex.Plastic);
                Foot(b, WearTone.Main, up);
                var s = Shaft(b, WearTone.Main, 0.285f, 0.12f, 0.132f, 0.006f, seg: 14, rim: 0.016f);
                b.Tex(WearTex.Rubber);
                Band(b, WearTone.Black, ShaftAt(s, 0.006f, 0.285f, 0.272f), 0.25f, 0.272f, 0.003f, 14);
                b.Tex(WearTex.Metal);
                Strap(b, WearTone.Silver, up, 0.135f, 0.006f, 0.0025f, 0.004f, -12f, 150f, 6);
                foreach (float y in new[] { 0.165f, 0.215f })
                {
                    var r = ShaftAt(s, 0.006f, 0.285f, y);
                    Loop(b, WearTone.Silver, r.x, r.y, r.z + 0.004f, r.w + 0.004f, y, 0.006f, 0.0025f, 120f, -15f, 6);
                }
                foreach (var lv in new[] { up.Around(0.135f, -10f, 0.009f), V(ShaftSide(ShaftAt(s, 0.006f, 0.285f, 0.165f), 0.03f) + 0.009f, 0.165f, 0.03f), V(ShaftSide(ShaftAt(s, 0.006f, 0.285f, 0.215f), 0.03f) + 0.009f, 0.215f, 0.03f) })
                {
                    b.Box(LowerLeg, lv.x, lv.y, lv.z, 0.01f, 0.016f, 0.04f, 0.004f, WearTone.Silver);
                    b.Box(WearJoint.LowerLegL, -lv.x, lv.y, lv.z, 0.01f, 0.016f, 0.04f, 0.004f, WearTone.Silver);
                }
                b.Tex(WearTex.Tread, null, 0.8f);
                Foot(b, WearTone.Black, sole);
                b.Tex(WearTex.Rubber);
                b.Pair(LowerLeg, ShX, 0.022f, 0.212f, 0.12f, 0.03f, 0.026f, 0.008f, WearTone.Black);
                b.Pair(LowerLeg, ShX, 0.022f, -0.142f, 0.12f, 0.03f, 0.022f, 0.008f, WearTone.Black);
            }),
            I("Drewniaki", 0xd8a35c, b =>
            {
                // Dutch wooden clogs: one carved piece with an upturned toe and wood grain, a painted tulip on the toe,
                // a dark rubber tread underneath and a white knitted sock showing at the ankle.
                Func<Vector3, Vector3> upturn = q =>
                {
                    float t = Smooth01((q.z - 0.12f) / 0.1f);
                    q.y += 0.03f * t * t;
                    return q;
                };
                var up = new Last { Out = 0.118f, N = 3f, Toe = 0.215f, ToeP = 2.8f, Taper = 0f, Bot = _ => 0.008f,
                    Top = Prof(-0.13f, 0.12f, -0.1f, 0.126f, 0.09f, 0.124f, 0.14f, 0.11f, 0.18f, 0.08f, 0.215f, 0.05f) };
                var sole = SoleOf(up, 0.014f, 0f, 0f, 0.001f, 8f);
                b.Tex(WearTex.Pinstripe, WearTone.Dark, 1.4f);
                Foot(b, WearTone.Main, up, upturn);
                b.Tex(WearTex.Knit);
                Collar(b, WearTone.White, 0.15f, 0f, 0.012f, 0f, 0.1135f, 0.128f, 16);
                b.Tex(WearTex.Tread, null, 0.8f);
                Foot(b, WearTone.Deep, sole);
                b.Plain();
                var c = upturn(up.Around(0.16f, 90f, 0.002f));
                for (int i = 0; i < 3; i++)
                {
                    float a = (i - 1) * 0.6f;
                    b.Ball(LowerLeg, WearTone.Red, c.x + Mathf.Sin(a) * 0.013f, c.y + 0.004f, c.z + 0.012f - Mathf.Abs(i - 1) * 0.004f, 0.009f, 0.004f, 0.014f, 6, 3, 2f, true, Quaternion.Euler(-30f, a * 40f, 0f));
                }
                b.Tube(LowerLeg, WearTone.Green, 4, new[] { 0.0025f }, new[] { V(c.x, c.y + 0.001f, c.z + 0.004f), V(c.x, c.y - 0.006f, c.z - 0.02f), V(c.x + 0.004f, c.y - 0.013f, c.z - 0.04f) }, true, 1, 1f);
                b.Ball(LowerLeg, WearTone.Green, c.x + 0.012f, c.y - 0.007f, c.z - 0.022f, 0.006f, 0.003f, 0.013f, 6, 3, 2f, true, Quaternion.Euler(-25f, 30f, 0f));
                b.Ball(LowerLeg, WearTone.Yellow, c.x, c.y + 0.007f, c.z + 0.006f, 0.005f, 0.004f, 0.005f, 6, 3, 2f, true);
            }),
            I("Buty klauna", 0xc0392b, b =>
            {
                // Huge clown shoes: a long bulbous toe (it grows forward and to the outer side only), polka dots, a fat
                // white sole, two giant laces and a big yellow bow.
                Func<Vector3, Vector3> bulb = q =>
                {
                    if (q.x > ShX) q.x = ShX + (q.x - ShX) * (1f + 0.22f * Smooth01((q.z - 0.08f) / 0.18f));
                    return q;
                };
                var up = new Last { Toe = 0.36f, N = 3.2f, Taper = 0f, HeelP = 6f, Stations = 12, Seg = 14,
                    Top = Prof(-0.13f, 0.12f, 0.1f, 0.12f, 0.2f, 0.14f, 0.3f, 0.15f, 0.34f, 0.12f, 0.36f, 0.07f) };
                var sole = SoleOf(up, 0.038f, 0.01f, 0f, 0.005f, 7f);
                b.Tex(WearTex.Dots, WearTone.Light, 1.3f);
                Foot(b, WearTone.Main, up, bulb);
                Collar(b, WearTone.Main, 0.132f, 0f, 0.012f, 30f);
                b.Tex(WearTex.Rubber);
                Foot(b, WearTone.White, sole, bulb);
                b.Tex(WearTex.Cotton);
                Laces(b, WearTone.Yellow, up, 0.04f, 0.009f, 0.135f, 0.165f);
                var k = up.Around(0.2f, 90f, 0.004f);
                b.Ball(LowerLeg, WearTone.Yellow, k.x, k.y + 0.006f, k.z, 0.014f, 0.012f, 0.012f, 8, 4, 2f, true);
                foreach (float sd in new[] { -1f, 1f })
                {
                    b.Ball(LowerLeg, WearTone.Yellow, k.x + sd * 0.036f, k.y + 0.008f, k.z - 0.004f, 0.03f, 0.018f, 0.009f, 10, 4, 2f, true, Quaternion.Euler(-40f, 0f, sd * 18f));
                    b.Tube(LowerLeg, WearTone.Yellow, 4, new[] { 0.004f }, new[] { V(k.x + sd * 0.005f, k.y + 0.004f, k.z), V(k.x + sd * 0.025f, k.y - 0.006f, k.z + 0.03f), V(k.x + sd * 0.03f, k.y - 0.02f, k.z + 0.05f) }, true, 1, 2.5f);
                }
            }),
        };
    }
}
