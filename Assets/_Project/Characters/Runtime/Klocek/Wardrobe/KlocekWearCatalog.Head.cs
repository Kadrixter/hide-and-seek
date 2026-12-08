using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Headwear, smooth solids (<see cref="KlocekWearBuilder.Loft"/>): hats 1..4 here, helmets and gear 5..9 in
    /// .Head2.cs. The head is a box 0.44 x 0.44 x 0.40 round (0, 1.57, 0): top 1.79, sides x +-0.22, back z -0.20,
    /// the face shell at z +0.207, all edges chamfered by 6 cm. Whatever goes round the head uses a rounded-box ring
    /// (<see cref="HR"/>, exponent 6) 9 mm proud of the sides and 8 mm of the face, and starts with a ring inside the
    /// head, so there is never a gap to look through from below.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        const float HatX = 0.229f, HatZ = 0.2145f, HatC = 0.0035f;

        /// <summary>Hat ring round the head at height y: <paramref name="k"/> scales it, <paramref name="grow"/> adds millimetres.</summary>
        static KlocekMeshBuilder.Ring HR(float y, float k = 1f, float n = 6f, float grow = 0f) =>
            KlocekWearBuilder.Ring(0f, y, HatC, k <= 0f ? 0f : HatX * k + grow, k <= 0f ? 0f : HatZ * k + grow, n);

        /// <summary>Ring round the vertical line through the middle of the head.</summary>
        static KlocekMeshBuilder.Ring RY(float y, float rx, float rz, float n = 2.5f, float z = 0f, float x = 0f) =>
            KlocekWearBuilder.Ring(x, y, z, rx, rz, n);

        /// <summary>Ring of a barrel pointing forward (+Z): radii across (X) and up (Y).</summary>
        static KlocekMeshBuilder.Ring RZ(float x, float y, float z, float rx, float ry, float n = 2f) =>
            new KlocekMeshBuilder.Ring(new Vector3(x, y, z), Quaternion.Euler(90f, 0f, 0f), rx, ry, n);

        /// <summary>Ring of a barrel pointing to the wearer's right (+X): radii up (Y) and along (Z).</summary>
        static KlocekMeshBuilder.Ring RX(float x, float y, float z, float ry, float rz, float n = 2f) =>
            new KlocekMeshBuilder.Ring(new Vector3(x, y, z), Quaternion.Euler(0f, 0f, -90f), ry, rz, n);

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>
        /// Rings of a bent cone: a smooth curve through <paramref name="ctrl"/> (<paramref name="sub"/> rings per span) with
        /// the section (rx, rz, exponent) given at every control point; the rings stand across the curve. The first
        /// <paramref name="upright"/> control points keep level rings (the part that sits on the head). Ends in a point.
        /// </summary>
        static List<KlocekMeshBuilder.Ring> Along(Vector3[] ctrl, float[] rx, float[] rz, float[] n, int sub = 2, int upright = 2, bool closeEnd = true)
        {
            var pos = new List<Vector3>();
            var par = new List<float>();
            for (int i = 0; i + 1 < ctrl.Length; i++)
            {
                Vector3 p0 = ctrl[Mathf.Max(i - 1, 0)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Mathf.Min(i + 2, ctrl.Length - 1)];
                for (int s = 0; s < sub; s++)
                {
                    float t = s / (float)sub;
                    pos.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                    par.Add(i + t);
                }
            }
            pos.Add(ctrl[ctrl.Length - 1]);
            par.Add(ctrl.Length - 1);

            var rings = new List<KlocekMeshBuilder.Ring>(pos.Count + 1);
            Quaternion rot = Quaternion.identity;
            Vector3 prev = Vector3.up;
            for (int i = 0; i < pos.Count; i++)
            {
                Vector3 tan = (pos[Mathf.Min(i + 1, pos.Count - 1)] - pos[Mathf.Max(i - 1, 0)]).normalized;
                if (par[i] < upright - 1 + 0.001f) tan = Vector3.up;
                rot = Quaternion.FromToRotation(prev, tan) * rot;
                prev = tan;
                int a = Mathf.Min((int)par[i], ctrl.Length - 2);
                float f = par[i] - a;
                rings.Add(new KlocekMeshBuilder.Ring(pos[i], rot, Mathf.Lerp(rx[a], rx[a + 1], f), Mathf.Lerp(rz[a], rz[a + 1], f), Mathf.Lerp(n[a], n[a + 1], f)));
            }
            if (closeEnd)
            {
                var last = rings[rings.Count - 1];
                rings.Add(new KlocekMeshBuilder.Ring(last.C + last.Rot * Vector3.up * (last.Rx * 0.6f), last.Rot, 0f, 0f));
            }
            return rings;
        }

        /// <summary>
        /// Height of the surface of an upright shell (rings from the bottom up, as given to Loft) above the point (x, z);
        /// used to lay ribs and stripes on a dome.
        /// </summary>
        static float OnShell(IReadOnlyList<KlocekMeshBuilder.Ring> rings, float x, float z)
        {
            float F(KlocekMeshBuilder.Ring r)
            {
                if (r.Rx < 1e-5f || r.Rz < 1e-5f) return 1e9f;
                return Mathf.Pow(Mathf.Abs(x - r.C.x) / r.Rx, r.N) + Mathf.Pow(Mathf.Abs(z - r.C.z) / r.Rz, r.N);
            }
            for (int i = rings.Count - 1; i > 0; i--)
            {
                float hi = F(rings[i]), lo = F(rings[i - 1]);
                if (hi < 1f || lo > 1f || rings[i].C.y - rings[i - 1].C.y < 1e-5f) continue;
                // Between these two rings the point leaves the shell: bisect on the blended ring.
                float a = 0f, b = 1f;
                for (int it = 0; it < 18; it++)
                {
                    float m = (a + b) * 0.5f;
                    var r = rings[i - 1];
                    var q = rings[i];
                    r.C = Vector3.Lerp(r.C, q.C, m);
                    r.Rx = Mathf.Lerp(r.Rx, q.Rx, m);
                    r.Rz = Mathf.Lerp(r.Rz, q.Rz, m);
                    r.N = Mathf.Lerp(r.N, q.N, m);
                    if (F(r) > 1f) b = m; else a = m;
                }
                return Mathf.Lerp(rings[i - 1].C.y, rings[i].C.y, (a + b) * 0.5f);
            }
            return rings[rings.Count - 1].C.y;
        }

        /// <summary>A flat ribbon lying on a dome along the line x = const from z0 to z1 (a stripe, a moulded rib).</summary>
        static void DomeStripe(KlocekWearBuilder b, WearTone tone, IReadOnlyList<KlocekMeshBuilder.Ring> dome, float x, float z0, float z1, float halfWidth, float halfThick, float lift, int steps = 12, bool taper = false)
        {
            var path = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float z = Mathf.Lerp(z0, z1, 0.5f - 0.5f * Mathf.Cos(Mathf.PI * i / steps)); // closer together where the dome is steep
                path[i] = new Vector3(x, OnShell(dome, x, z) + lift, z);
            }
            float[] radii = taper ? new[] { halfThick * 0.35f, halfThick, halfThick, halfThick, halfThick, halfThick * 0.35f } : new[] { halfThick };
            b.Tube(Head, tone, 8, radii, path, false, 2, halfWidth / halfThick, 4f, Vector3.right);
        }

        static Item[] HeadItems() => new[]
        {
            I("Czapka z pomponem", 0x1e5bb8, b =>
            {
                // Knitted dome with a Nordic band, a thick ribbed cuff, a fluffy pompon and a leather label.
                b.Tex(WearTex.Nordic, WearTone.White, 1.15f);
                b.Loft(Head, WearTone.Main, 28, new[]
                {
                    HR(1.66f, 0.9f), HR(1.66f), HR(1.74f), HR(1.785f, 0.975f, 5f), HR(1.825f, 0.88f, 4f),
                    HR(1.855f, 0.7f, 3.2f), HR(1.872f, 0.42f, 2.6f), HR(1.879f, 0f),
                });
                b.Tex(WearTex.Knit, null, 0.75f);
                b.Loft(Head, WearTone.Dark, 28, new[]
                {
                    HR(1.606f, 0.9f), HR(1.6f, 1f, 6f, 0.008f), HR(1.611f, 1f, 6f, 0.019f), HR(1.66f, 1f, 6f, 0.023f),
                    HR(1.706f, 1f, 6f, 0.019f), HR(1.719f, 1f, 6f, 0.008f), HR(1.717f, 1f, 6f, -0.004f),
                });
                b.Tex(WearTex.Fur, null, 0.55f);
                b.Ball(Head, WearTone.White, 0f, 1.928f, HatC, 0.068f, 0.064f, 0.068f, 14, 8);
                b.Tex(WearTex.Leather);
                b.Box(Head, 0.105f, 1.655f, 0.2395f, 0.052f, 0.034f, 0.01f, 0.003f, WearTone.Tan);
                b.Plain();
                b.Box(Head, 0.105f, 1.655f, 0.243f, 0.03f, 0.008f, 0.01f, 0.002f, WearTone.Brown);
            }),
            I("Cylinder", 0x26272b, b =>
            {
                // Felt top hat: brim curled up at the sides, a waisted crown, a satin ribbon with a buckle and a feather.
                Func<Vector3, Vector3> curl = q =>
                {
                    float t = Mathf.Abs(q.x) / 0.3f;
                    q.y += 0.032f * t * t * t * t;
                    return q;
                };
                b.Tex(WearTex.Felt);
                b.Loft(Head, WearTone.Main, 32, new[]
                {
                    RY(1.775f, 0f, 0f), RY(1.775f, 0.285f, 0.268f), RY(1.7785f, 0.3f, 0.283f), RY(1.789f, 0.305f, 0.288f),
                    RY(1.7995f, 0.3f, 0.283f), RY(1.803f, 0.285f, 0.268f), RY(1.803f, 0.15f, 0.14f),
                }, false, false, curl);
                b.Loft(Head, WearTone.Main, 28, new[]
                {
                    RY(1.798f, 0.176f, 0.166f), RY(1.86f, 0.171f, 0.161f), RY(1.95f, 0.17f, 0.16f), RY(2.03f, 0.178f, 0.168f),
                    RY(2.06f, 0.185f, 0.175f), RY(2.07f, 0.181f, 0.171f), RY(2.07f, 0.181f, 0.171f), RY(2.074f, 0.11f, 0.1f), RY(2.075f, 0f, 0f),
                });
                b.Tex(WearTex.Plastic);
                b.Loft(Head, WearTone.Accent, 28, new[]
                {
                    RY(1.806f, 0.17f, 0.16f), RY(1.806f, 0.1808f, 0.1708f), RY(1.864f, 0.1758f, 0.1658f), RY(1.864f, 0.166f, 0.156f),
                });
                b.Tex(WearTex.Metal);
                b.Box(Head, 0f, 1.835f, 0.1705f, 0.066f, 0.052f, 0.012f, 0.004f, WearTone.Gold);
                b.Tex(WearTex.Plastic);
                b.Box(Head, 0f, 1.835f, 0.175f, 0.038f, 0.026f, 0.009f, 0.002f, WearTone.Accent);
                // Feather tucked into the ribbon on the wearer's right.
                b.Tex(WearTex.Fur, null, 0.45f);
                b.Tube(Head, WearTone.White, 8, new[] { 0.004f, 0.018f, 0.024f, 0.019f, 0.003f },
                    new[] { V(0.178f, 1.83f, 0.03f), V(0.192f, 1.89f, 0.012f), V(0.204f, 1.95f, -0.012f), V(0.208f, 2.005f, -0.04f), V(0.2f, 2.05f, -0.07f) },
                    false, 2, 0.22f, 2f, Vector3.right);
                b.Plain();
                b.Tube(Head, WearTone.Gray, 6, new[] { 0.0035f, 0.002f },
                    new[] { V(0.176f, 1.815f, 0.034f), V(0.193f, 1.89f, 0.012f), V(0.206f, 1.96f, -0.016f), V(0.203f, 2.04f, -0.064f) });
            }),
            I("Kapelusz czarodzieja", 0x4527a0, b =>
            {
                // Star-strewn cone, bent back and crumpled, on a floppy wavy brim; leather band, gold buckle, a bell on the tip.
                Func<Vector3, Vector3> wave = q =>
                {
                    float r = Mathf.Sqrt(q.x * q.x + q.z * q.z);
                    float w = Mathf.Clamp01((r - 0.235f) / 0.11f);
                    float a = Mathf.Atan2(q.z, q.x);
                    q.y += w * (0.018f * Mathf.Sin(a * 3f + 0.6f) + 0.008f * Mathf.Sin(a * 5f + 2f)) - 0.024f * w * w;
                    return q;
                };
                b.Tex(WearTex.Felt);
                b.Loft(Head, WearTone.Dark, 32, new[]
                {
                    HR(1.7f, 0.9f), RY(1.696f, 0.3f, 0.29f, 2.6f, HatC), RY(1.697f, 0.345f, 0.335f, 2.3f, HatC), RY(1.704f, 0.353f, 0.343f, 2.3f, HatC),
                    RY(1.711f, 0.345f, 0.335f, 2.3f, HatC), RY(1.716f, 0.3f, 0.29f, 2.6f, HatC), HR(1.724f, 1f, 6f, -0.004f),
                }, false, false, wave);
                b.Tex(WearTex.Stars, WearTone.Gold, 0.9f);
                var cone = Along(
                    new[]
                    {
                        V(0f, 1.712f, HatC), V(0f, 1.8f, 0.002f), V(0f, 1.9f, -0.002f), V(0.006f, 1.995f, -0.016f), V(0.02f, 2.085f, -0.042f),
                        V(0.042f, 2.165f, -0.085f), V(0.072f, 2.228f, -0.145f), V(0.105f, 2.262f, -0.212f), V(0.128f, 2.262f, -0.272f), V(0.14f, 2.238f, -0.315f),
                    },
                    new[] { HatX, HatX * 0.975f, 0.186f, 0.142f, 0.118f, 0.084f, 0.066f, 0.043f, 0.03f, 0.014f },
                    new[] { HatZ, HatZ * 0.975f, 0.176f, 0.138f, 0.108f, 0.086f, 0.06f, 0.044f, 0.028f, 0.014f },
                    new[] { 6f, 5f, 3.4f, 2.8f, 2.5f, 2.3f, 2.2f, 2f, 2f, 2f }, 2, 2);
                b.Loft(Head, WearTone.Main, 28, cone);
                b.Tex(WearTex.Leather);
                b.Loft(Head, WearTone.Brown, 28, new[]
                {
                    HR(1.726f, 0.97f), HR(1.726f, 1f, 6f, 0.007f), HR(1.778f, 0.985f, 5.4f, 0.007f), HR(1.778f, 0.94f, 5.4f),
                });
                b.Tex(WearTex.Metal);
                b.Box(Head, 0f, 1.752f, 0.2265f, 0.07f, 0.058f, 0.012f, 0.004f, WearTone.Gold);
                b.Plain();
                b.Box(Head, 0f, 1.752f, 0.231f, 0.04f, 0.03f, 0.009f, 0.002f, WearTone.Black);
                b.Tex(WearTex.Metal);
                b.Ball(Head, WearTone.Gold, 0.147f, 2.208f, -0.33f, 0.022f, 0.024f, 0.022f, 10, 6);
                b.Plain();
                b.Tube(Head, WearTone.Gold, 6, new[] { 0.004f }, new[] { V(0.141f, 2.24f, -0.317f), V(0.146f, 2.222f, -0.328f) }, false, 0);
            }),
            I("Czapka Mikołaja", 0xc62828, b =>
            {
                // Red felt cone flopping over to the right with a few folds, a lumpy fur trim and a fur pompon on the tip.
                Func<Vector3, Vector3> fluff = q =>
                {
                    float a = Mathf.Atan2(q.z - HatC, q.x), r = Mathf.Sqrt(q.x * q.x + (q.z - HatC) * (q.z - HatC));
                    if (r < 0.215f) return q;
                    float k = 1f + 0.028f * Mathf.Sin(a * 9f + q.y * 55f) + 0.02f * Mathf.Sin(a * 5f - q.y * 90f);
                    return new Vector3(q.x * k, q.y + 0.004f * Mathf.Sin(a * 7f), HatC + (q.z - HatC) * k);
                };
                b.Tex(WearTex.Felt);
                var cone = Along(
                    new[]
                    {
                        V(0f, 1.7f, HatC), V(0f, 1.775f, 0.002f), V(0.008f, 1.855f, -0.008f), V(0.04f, 1.93f, -0.028f), V(0.1f, 1.985f, -0.052f),
                        V(0.18f, 2.002f, -0.074f), V(0.258f, 1.966f, -0.09f), V(0.312f, 1.892f, -0.1f), V(0.336f, 1.812f, -0.102f),
                    },
                    new[] { HatX, HatX * 0.985f, 0.2f, 0.162f, 0.116f, 0.098f, 0.07f, 0.058f, 0.04f },
                    new[] { HatZ, HatZ * 0.985f, 0.188f, 0.15f, 0.122f, 0.09f, 0.074f, 0.052f, 0.04f },
                    new[] { 6f, 5f, 3.6f, 2.8f, 2.4f, 2.2f, 2f, 2f, 2f }, 2, 2);
                b.Loft(Head, WearTone.Main, 28, cone);
                b.Tex(WearTex.Fur, null, 0.7f);
                b.Loft(Head, WearTone.White, 28, new[]
                {
                    HR(1.6f, 0.88f), HR(1.592f, 1f, 5.5f, 0.006f), HR(1.606f, 1f, 5.5f, 0.02f), HR(1.662f, 1f, 5.5f, 0.027f),
                    HR(1.716f, 1f, 5.5f, 0.021f), HR(1.734f, 1f, 5.5f, 0.007f), HR(1.73f, 0.9f),
                }, false, false, fluff);
                b.Ball(Head, WearTone.White, 0.342f, 1.762f, -0.103f, 0.066f, 0.064f, 0.066f, 14, 8);
            }),
        };
    }
}
