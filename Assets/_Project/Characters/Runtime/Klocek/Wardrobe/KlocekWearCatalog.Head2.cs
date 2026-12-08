using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Headwear 5..9: racing helmet, hard hat, night-vision goggles, headset, horns (see .Head.cs for the rules).</summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>Angle (degrees) -> point on a ring, lifted <paramref name="proud"/> metres outwards.</summary>
        static Vector3 OnRing(KlocekMeshBuilder.Ring r, float degrees, float proud = 0f)
        {
            Vector3 p = KlocekMeshBuilder.RingPoint(r, degrees * Mathf.Deg2Rad);
            Vector3 d = p - r.C;
            d.y = 0f;
            return p + d.normalized * proud;
        }

        static Item[] HeadGearItems() => new[]
        {
            I("Kask wyścigowy", 0x1e5bb8, b =>
            {
                // Full-face kart helmet: glossy shell in three flush parts (chin bar, cheeks / back, dome) round an eye
                // port with a rubber gasket, a raised dark visor on bolts, racing stripes, vents, a padded neck roll.
                KlocekMeshBuilder.Ring SR(float y, float k = 1f, float n = 3.4f, float grow = 0f) =>
                    KlocekWearBuilder.Ring(0f, y, -0.004f, 0.262f * k + grow, 0.252f * k + grow, n);
                b.Tex(WearTex.Plastic);
                b.Loft(Head, WearTone.Main, 28, new[]
                {
                    SR(1.392f, 0.78f), SR(1.386f, 0.9f), SR(1.394f, 0.955f), SR(1.43f, 0.99f), SR(1.505f), SR(1.505f), SR(1.505f, 0.78f),
                });
                b.Shell(Head, WearTone.Main, 32, 127f, 413f, 0.056f, new[] { SR(1.505f), SR(1.585f, 1f, 3.4f, 0.002f), SR(1.665f) });
                var dome = new List<KlocekMeshBuilder.Ring>
                {
                    SR(1.665f, 0.78f), SR(1.665f), SR(1.665f), SR(1.72f), SR(1.78f, 0.975f, 3.2f), SR(1.83f, 0.9f, 3f),
                    SR(1.87f, 0.76f, 2.8f), SR(1.895f, 0.55f, 2.6f), SR(1.908f, 0.3f, 2.4f), SR(1.912f, 0f),
                };
                b.Loft(Head, WearTone.Main, 28, dome);
                // Rubber gasket round the eye port (4 mm proud of the shell).
                b.Tex(WearTex.Rubber);
                b.Shell(Head, WearTone.Black, 16, 49f, 131f, 0.05f, new[] { SR(1.494f, 1f, 3.4f, 0.004f), SR(1.514f, 1f, 3.4f, 0.004f) });
                b.Shell(Head, WearTone.Black, 16, 49f, 131f, 0.05f, new[] { SR(1.656f, 1f, 3.4f, 0.004f), SR(1.676f, 1f, 3.4f, 0.004f) });
                b.Shell(Head, WearTone.Black, 8, 123f, 131f, 0.052f, new[] { SR(1.51f, 1f, 3.4f, 0.004f), SR(1.66f, 1f, 3.4f, 0.004f) });
                b.Shell(Head, WearTone.Black, 8, 49f, 57f, 0.052f, new[] { SR(1.51f, 1f, 3.4f, 0.004f), SR(1.66f, 1f, 3.4f, 0.004f) });
                // Neck roll.
                b.Tex(WearTex.Leather);
                b.Loft(Head, WearTone.Black, 24, new[]
                {
                    SR(1.39f, 0.8f), SR(1.374f, 0.86f), SR(1.37f, 0.905f), SR(1.378f, 0.935f), SR(1.392f, 0.94f), SR(1.398f, 0.9f),
                });
                // Raised visor with its two bolts.
                b.Tex(WearTex.Plastic);
                b.Shell(Head, WearTone.Black, 24, 38f, 142f, 0.018f, new[]
                {
                    SR(1.682f, 1f, 3.4f, 0.012f), SR(1.72f, 1f, 3.4f, 0.014f), SR(1.762f, 0.985f, 3.3f, 0.013f), SR(1.776f, 0.978f, 3.2f, 0.008f),
                });
                b.Tex(WearTex.Metal);
                foreach (float a in new[] { 36f, 144f })
                {
                    Vector3 p = OnRing(SR(1.718f), a, 0.006f);
                    b.Ball(Head, WearTone.Silver, p.x, p.y, p.z, 0.018f, 0.018f, 0.018f, 10, 6);
                }
                // Racing stripes over the top, front to back.
                b.Tex(WearTex.Plastic);
                DomeStripe(b, WearTone.Accent, dome, 0f, 0.238f, -0.25f, 0.03f, 0.004f, -0.001f, 16);
                DomeStripe(b, WearTone.White, dome, 0.047f, 0.237f, -0.249f, 0.008f, 0.004f, -0.001f, 16);
                DomeStripe(b, WearTone.White, dome, -0.047f, 0.237f, -0.249f, 0.008f, 0.004f, -0.001f, 16);
                // Vents: two scoops on the forehead, three slots in the chin bar.
                b.Tex(WearTex.Rubber);
                foreach (float x in new[] { -0.105f, 0.105f })
                    b.Ball(Head, WearTone.Black, x, OnShell(dome, x, 0.13f) + 0.001f, 0.13f, 0.03f, 0.009f, 0.024f, 10, 6, 3.5f);
                for (int i = -1; i <= 1; i++)
                    b.Box(Head, i * 0.052f, 1.452f, 0.2455f, 0.034f, 0.012f, 0.012f, 0.003f, WearTone.Black);
            }),
            I("Kask górniczy", 0xf1c40f, b =>
            {
                // Hard hat: glossy shell with three moulded ribs, a brim with a longer peak, a headband with a ratchet
                // knob, a chin strap with a buckle, a badge and reflective stickers. No lamp.
                KlocekMeshBuilder.Ring MR(float y, float k = 1f, float n = 4.5f, float grow = 0f) =>
                    KlocekWearBuilder.Ring(0f, y, 0f, 0.247f * k + grow, 0.235f * k + grow, n);
                var dome = new List<KlocekMeshBuilder.Ring>
                {
                    MR(1.706f, 0.8f), MR(1.706f), MR(1.75f), MR(1.8f, 0.975f, 4f), MR(1.85f, 0.91f, 3.6f),
                    MR(1.895f, 0.78f, 3.1f), MR(1.925f, 0.58f, 2.7f), MR(1.942f, 0.32f, 2.4f), MR(1.948f, 0f),
                };
                b.Tex(WearTex.Plastic);
                b.Loft(Head, WearTone.Main, 28, dome);
                b.Loft(Head, WearTone.Main, 32, new[]
                {
                    MR(1.705f, 0.8f), RY(1.7f, 0.277f, 0.279f, 3.2f, 0.014f), RY(1.702f, 0.286f, 0.288f, 3.2f, 0.014f), RY(1.708f, 0.289f, 0.291f, 3.2f, 0.014f),
                    RY(1.714f, 0.286f, 0.288f, 3.2f, 0.014f), RY(1.717f, 0.277f, 0.279f, 3.2f, 0.014f), MR(1.726f, 1f, 4.5f, -0.004f),
                }, false, false, q =>
                {
                    if (q.z > 0.2f) q.y -= 0.2f * (q.z - 0.2f);
                    return q;
                });
                DomeStripe(b, WearTone.Main, dome, 0f, 0.2f, -0.2f, 0.024f, 0.008f, 0.001f, 14, true);
                DomeStripe(b, WearTone.Main, dome, 0.09f, 0.186f, -0.186f, 0.014f, 0.007f, 0.001f, 14, true);
                DomeStripe(b, WearTone.Main, dome, -0.09f, 0.186f, -0.186f, 0.014f, 0.007f, 0.001f, 14, true);
                // Headband under the shell and the ratchet knob at the back.
                b.Tex(WearTex.Rubber);
                b.Loft(Head, WearTone.Charcoal, 28, new[]
                {
                    HR(1.642f, 0.92f), HR(1.642f, 1f, 6f, -0.003f), HR(1.71f, 1f, 6f, -0.003f), HR(1.71f, 0.92f),
                });
                b.Tex(WearTex.Tread, null, 0.5f);
                b.Tube(Head, WearTone.Black, 12, new[] { 0.026f }, new[] { V(0f, 1.674f, -0.205f), V(0f, 1.674f, -0.243f) }, false, 1);
                // Chin strap down both cheeks and under the chin (in front of the neck), with a buckle.
                b.Tex(WearTex.Canvas, null, 0.6f);
                var strap = new List<Vector3>();
                Vector3[] half =
                {
                    V(0.2245f, 1.7f, 0.04f), V(0.2245f, 1.55f, 0.046f), V(0.2245f, 1.418f, 0.06f), V(0.196f, 1.378f, 0.078f),
                    V(0.166f, 1.3465f, 0.094f), V(0.09f, 1.3455f, 0.104f),
                };
                foreach (var p in half) strap.Add(p);
                strap.Add(V(0f, 1.3455f, 0.106f));
                for (int i = half.Length - 1; i >= 0; i--) strap.Add(V(-half[i].x, half[i].y, half[i].z));
                b.Tube(Head, WearTone.Black, 8, new[] { 0.003f }, strap.ToArray(), false, 1, 4f, 4f, Vector3.forward);
                b.Tex(WearTex.Metal);
                b.Pair(Head, 0.229f, 1.5f, 0.048f, 0.008f, 0.036f, 0.034f, 0.003f, WearTone.Silver);
                // Badge on the front, reflective stickers on the sides.
                b.Plain();
                b.Box(Head, 0f, 1.772f, 0.2285f, 0.08f, 0.044f, 0.012f, 0.004f, WearTone.White);
                b.Box(Head, 0f, 1.772f, 0.2325f, 0.064f, 0.012f, 0.01f, 0.002f, WearTone.Red);
                b.Tex(WearTex.Metal);
                b.Pair(Head, 0.241f, 1.772f, -0.02f, 0.012f, 0.03f, 0.13f, 0.003f, WearTone.Silver);
            }),
            I("Gogle noktowizyjne", 0x3f4a3c, b =>
            {
                // Dual-tube night vision worn over the eyes: webbing harness with a top strap, battery pack and cable at
                // the back, a forehead mount with an arm, a bridge and two barrels (rubber eyecups against the face,
                // focus rings, glowing green lenses).
                b.Tex(WearTex.Canvas, null, 0.6f);
                b.Loft(Head, WearTone.Black, 28, new[]
                {
                    HR(1.65f, 0.93f), HR(1.65f, 1f, 6f, -0.003f), HR(1.708f, 1f, 6f, -0.003f), HR(1.708f, 0.93f),
                });
                b.Tube(Head, WearTone.Black, 8, new[] { 0.0035f },
                    new[] { V(0f, 1.7f, 0.2115f), V(0f, 1.7305f, 0.2115f), V(0f, 1.7945f, 0.1425f), V(0f, 1.7945f, -0.1425f), V(0f, 1.7305f, -0.2045f), V(0f, 1.7f, -0.2045f) },
                    false, 1, 4.5f, 4f, Vector3.right);
                // Battery pack and cable.
                b.Tex(WearTex.Plastic);
                b.Ball(Head, WearTone.Main, 0f, 1.676f, -0.226f, 0.066f, 0.042f, 0.026f, 14, 8, 5f);
                b.Tex(WearTex.Rubber);
                b.Box(Head, 0f, 1.676f, -0.2505f, 0.05f, 0.03f, 0.008f, 0.003f, WearTone.Charcoal);
                b.Tube(Head, WearTone.Black, 6, new[] { 0.0045f },
                    new[] { V(0.03f, 1.7f, -0.232f), V(0.027f, 1.74f, -0.214f), V(0.025f, 1.8005f, -0.146f), V(0.025f, 1.8005f, 0.146f), V(0.027f, 1.74f, 0.2165f), V(0.03f, 1.705f, 0.226f) });
                // Forehead mount, arm, bridge.
                b.Tex(WearTex.Metal);
                b.Ball(Head, WearTone.Charcoal, 0f, 1.69f, 0.222f, 0.056f, 0.032f, 0.016f, 12, 8, 5f);
                b.Ball(Head, WearTone.Charcoal, 0f, 1.642f, 0.244f, 0.02f, 0.046f, 0.016f, 10, 6, 4f);
                b.Tex(WearTex.Plastic);
                b.Ball(Head, WearTone.Main, 0f, 1.592f, 0.268f, 0.052f, 0.03f, 0.042f, 12, 8, 4.5f);
                b.Tex(WearTex.Rubber);
                b.Ball(Head, WearTone.Charcoal, 0f, 1.626f, 0.286f, 0.013f, 0.012f, 0.013f, 8, 6);
                // The two barrels (right one, mirrored).
                const float bx = 0.078f, by = 1.582f;
                b.Tex(WearTex.Rubber);
                b.Loft(Head, WearTone.Black, 14, new[]
                {
                    RZ(bx, by, 0.2085f, 0f, 0f), RZ(bx, by, 0.2085f, 0.046f, 0.046f), RZ(bx, by, 0.222f, 0.049f, 0.049f),
                    RZ(bx, by, 0.238f, 0.044f, 0.044f), RZ(bx, by, 0.238f, 0.03f, 0.03f),
                }, true);
                b.Tex(WearTex.Plastic);
                b.Loft(Head, WearTone.Main, 14, new[]
                {
                    RZ(bx, by, 0.232f, 0.03f, 0.03f), RZ(bx, by, 0.234f, 0.04f, 0.04f), RZ(bx, by, 0.3f, 0.04f, 0.04f), RZ(bx, by, 0.3f, 0.03f, 0.03f),
                }, true);
                b.Tex(WearTex.Tread, null, 0.35f);
                b.Loft(Head, WearTone.Charcoal, 14, new[]
                {
                    RZ(bx, by, 0.297f, 0.03f, 0.03f), RZ(bx, by, 0.298f, 0.045f, 0.045f), RZ(bx, by, 0.318f, 0.045f, 0.045f), RZ(bx, by, 0.319f, 0.03f, 0.03f),
                }, true);
                b.Tex(WearTex.Plastic);
                b.Loft(Head, WearTone.Main, 14, new[]
                {
                    RZ(bx, by, 0.316f, 0.03f, 0.03f), RZ(bx, by, 0.317f, 0.042f, 0.042f), RZ(bx, by, 0.348f, 0.047f, 0.047f), RZ(bx, by, 0.36f, 0.047f, 0.047f),
                    RZ(bx, by, 0.362f, 0.0445f, 0.0445f), RZ(bx, by, 0.362f, 0.0445f, 0.0445f), RZ(bx, by, 0.3535f, 0.041f, 0.041f), RZ(bx, by, 0.3535f, 0.03f, 0.03f),
                }, true);
                b.Tex(WearTex.Lens, WearTone.Glow, 0.0425f);
                b.Loft(Head, WearTone.Green, 14, new[]
                {
                    RZ(bx, by, 0.352f, 0.0415f, 0.0415f), RZ(bx, by, 0.3565f, 0.03f, 0.03f), RZ(bx, by, 0.3585f, 0.015f, 0.015f), RZ(bx, by, 0.359f, 0f, 0f),
                }, true);
                // Gain knob on the right barrel.
                b.Tex(WearTex.Tread, null, 0.35f);
                b.Tube(Head, WearTone.Charcoal, 8, new[] { 0.013f }, new[] { V(0.112f, 1.596f, 0.27f), V(0.134f, 1.596f, 0.27f) }, false, 1);
            }),
            I("Słuchawki z mikrofonem", 0x26272b, b =>
            {
                // Gaming headset: a squared-off headband that clears the head, a padded top, metal sliders, squarish
                // ear cups with leather cushions and accent rings, a boom microphone at the wearer's left.
                const float cy = 1.56f, a = 0.243f, hb = 0.25f, n = 5f;
                var band = new List<Vector3>();
                for (int i = 0; i <= 22; i++)
                {
                    float ang = Mathf.Lerp(9f, 171f, i / 22f) * Mathf.Deg2Rad;
                    float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                    float r = 1f / Mathf.Pow(Mathf.Pow(Mathf.Abs(c) / a, n) + Mathf.Pow(Mathf.Abs(s) / hb, n), 1f / n);
                    band.Add(V(r * c, cy + r * s, -0.005f));
                }
                b.Tex(WearTex.Plastic);
                b.Tube(Head, WearTone.Main, 8, new[] { 0.009f }, band.ToArray(), false, 2, 2.4f, 4f, Vector3.forward);
                b.Tex(WearTex.Leather);
                b.Tube(Head, WearTone.Dark, 8, new[] { 0.0075f }, new[] { V(-0.125f, 1.7975f, -0.005f), V(0f, 1.7985f, -0.005f), V(0.125f, 1.7975f, -0.005f) }, false, 2, 2.3f, 4f, Vector3.forward);
                b.Tex(WearTex.Metal);
                b.Ball(Head, WearTone.Silver, 0.2415f, 1.692f, -0.005f, 0.012f, 0.032f, 0.022f, 10, 6, 5f, true);
                // Ear cups (right one, mirrored).
                const float ez = -0.005f;
                b.Tex(WearTex.Leather);
                b.Loft(Head, WearTone.Dark, 20, new[]
                {
                    RX(0.218f, cy, ez, 0.062f, 0.05f, 3.4f), RX(0.2225f, cy, ez, 0.079f, 0.066f, 3.4f), RX(0.238f, cy, ez, 0.085f, 0.072f, 3.4f),
                    RX(0.252f, cy, ez, 0.081f, 0.068f, 3.4f), RX(0.2545f, cy, ez, 0.066f, 0.054f, 3.4f),
                }, true);
                b.Tex(WearTex.Plastic);
                b.Loft(Head, WearTone.Main, 20, new[]
                {
                    RX(0.25f, cy, ez, 0.066f, 0.054f, 3.6f), RX(0.2515f, cy, ez, 0.077f, 0.064f, 3.6f), RX(0.282f, cy, ez, 0.075f, 0.062f, 3.6f),
                    RX(0.2935f, cy, ez, 0.067f, 0.054f, 3.6f), RX(0.2955f, cy, ez, 0.058f, 0.046f, 3.6f), RX(0.2955f, cy, ez, 0.03f, 0.024f, 3.6f),
                }, true);
                b.Loft(Head, WearTone.Accent, 20, new[]
                {
                    RX(0.2935f, cy, ez, 0.045f, 0.035f, 3.6f), RX(0.2935f, cy, ez, 0.059f, 0.047f, 3.6f), RX(0.2995f, cy, ez, 0.057f, 0.045f, 3.6f),
                    RX(0.2995f, cy, ez, 0.057f, 0.045f, 3.6f), RX(0.2995f, cy, ez, 0.03f, 0.022f, 3.6f),
                }, true);
                b.Tex(WearTex.Carbon, null, 0.5f);
                b.Loft(Head, WearTone.Charcoal, 20, new[]
                {
                    RX(0.297f, cy, ez, 0.03f, 0.022f, 3.6f), RX(0.2975f, cy, ez, 0.043f, 0.033f, 3.6f), RX(0.3035f, cy, ez, 0.041f, 0.031f, 3.6f),
                    RX(0.3055f, cy, ez, 0.033f, 0.024f, 3.6f), RX(0.306f, cy, ez, 0f, 0f),
                }, true);
                // Boom microphone on the wearer's left.
                b.Tex(WearTex.Plastic);
                b.Ball(Head, WearTone.Charcoal, -0.288f, 1.522f, 0.03f, 0.016f, 0.02f, 0.02f, 10, 6);
                b.Tex(WearTex.Rubber);
                b.Tube(Head, WearTone.Black, 8, new[] { 0.0065f },
                    new[] { V(-0.29f, 1.518f, 0.04f), V(-0.294f, 1.47f, 0.11f), V(-0.276f, 1.445f, 0.19f), V(-0.226f, 1.435f, 0.245f), V(-0.15f, 1.432f, 0.264f), V(-0.092f, 1.432f, 0.266f) });
                b.Tex(WearTex.Felt);
                b.Ball(Head, WearTone.Black, -0.074f, 1.432f, 0.266f, 0.027f, 0.021f, 0.021f, 12, 8);
            }),
            I("Rogi", 0xc62828, b =>
            {
                // Two curved, ridged horns growing straight out of the head (no band): a dark root collar, a paler tip.
                Vector3[] path =
                {
                    V(0.122f, 1.77f, 0.022f), V(0.148f, 1.83f, 0.026f), V(0.186f, 1.888f, 0.022f), V(0.214f, 1.948f, 0.004f),
                    V(0.214f, 2.008f, -0.026f), V(0.186f, 2.058f, -0.054f), V(0.146f, 2.09f, -0.072f), V(0.11f, 2.104f, -0.082f),
                };
                float[] rad = { 0.052f, 0.05f, 0.044f, 0.037f, 0.028f, 0.019f, 0.011f, 0.004f };
                var ctrl = new Vector3[5];
                var rr = new float[5];
                for (int i = 0; i < 5; i++) { ctrl[i] = path[i]; rr[i] = rad[i] * (i == 1 || i == 3 ? 1.05f : 1f); }
                float[] two = { 2f, 2f, 2f, 2f, 2f };
                b.Tex(WearTex.Cord, null, 0.55f);
                b.Loft(Head, WearTone.Main, 14, Along(ctrl, rr, rr, two, 3, 1, false), true);
                var tip = new Vector3[4];
                var tr = new float[4];
                for (int i = 0; i < 4; i++) { tip[i] = path[i + 4]; tr[i] = rad[i + 4]; }
                b.Loft(Head, WearTone.Light, 14, Along(tip, tr, tr, new[] { 2f, 2f, 2f, 2f }, 3, 0), true);
                b.Tex(WearTex.Leather);
                b.Loft(Head, WearTone.Deep, 14, new[]
                {
                    RY(1.783f, 0.04f, 0.04f, 2f, 0.022f, 0.125f), RY(1.785f, 0.066f, 0.064f, 2f, 0.022f, 0.125f), RY(1.796f, 0.064f, 0.062f, 2f, 0.023f, 0.13f),
                    RY(1.808f, 0.056f, 0.055f, 2f, 0.024f, 0.136f), RY(1.81f, 0.04f, 0.04f, 2f, 0.024f, 0.137f),
                }, true);
            }),
        };
    }
}
