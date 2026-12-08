using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shared shoe pieces (smooth solids). A shoe is built round a "last": a loft along the foot (rings standing across
    /// +Z, heel to toe) with a rounded outline, a top line and a cross-section exponent. The right foot is described,
    /// <c>pair: true</c> mirrors it onto the left shin. Frame: centre line x = <see cref="ShX"/>; the outer side reaches
    /// x 0.218..0.224, the inner side stops at x >= 0.002 (a 4 mm gap between the shoes). The base shoe of the body is
    /// x 0..0.21, y 0.003..0.09, z -0.11..0.17; the shin x 0.005..0.205, z +-0.105; trouser hems end at y ~0.08 and
    /// are up to 0.225 wide, so collars and shafts sit round them. Soles stay at y >= -0.004.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>
        /// Centre line of the shoe, heel and toe of the standard last, and the inner limit. The base shoe of the body is
        /// flat on its inner side at x = 0, so the inner side of a shoe goes 3 mm past it (the two shoes touch / overlap
        /// by up to 6 mm when standing still, hidden inside each other) instead of letting the dark base shoe show.
        /// </summary>
        const float ShX = 0.108f, ShHeel = -0.13f, ShToe = 0.198f, ShIn = -0.003f;

        /// <summary>One loft along the foot: outline, top / bottom lines (functions of z) and section.</summary>
        sealed class Last
        {
            public Func<float, float> Top, Bot = _ => 0.004f;
            /// <summary>Half widths: outer side, inner side (x from ShX).</summary>
            public float Out = 0.114f, In = ShX - ShIn;
            public float Heel = ShHeel, Toe = ShToe, N = 3.8f;
            /// <summary>How much the outer side of the toe is pulled in (an asymmetric, foot-like toe).</summary>
            public float Taper = 0.07f;
            /// <summary>How flat the inner side is (0 = as round as the outer side; 0.8 = a nearly flat wall, like a real shoe).</summary>
            public float Flat = 0.8f;
            /// <summary>Outline exponents of the toe and the heel (lower = more pointed).</summary>
            public float ToeP = 4f, HeelP = 4.5f;
            public int Stations = 9, Seg = 12;

            public Last Copy() => (Last)MemberwiseClone();

            /// <summary>The same last grown by <paramref name="g"/> all round (sides, ends; top / bottom via the functions).</summary>
            public Last Grow(float g, Func<float, float> top = null, Func<float, float> bot = null)
            {
                var l = Copy();
                l.Out += g;
                l.In = Mathf.Min(In + g, ShX - ShIn + 0.003f);
                l.Heel -= g;
                l.Toe += g;
                if (top != null) l.Top = top;
                if (bot != null) l.Bot = bot;
                return l;
            }

            /// <summary>Width fraction (0..1) of the outline at z: a superellipse with a rounder toe than heel.</summary>
            public float F(float z)
            {
                float mid = (Heel + Toe) * 0.5f, half = (Toe - Heel) * 0.5f;
                float u = Mathf.Clamp((z - mid) / half, -1f, 1f);
                float p = u > 0f ? ToeP : HeelP;
                return Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(u), p)), 1f / p);
            }

            float OuterK(float z) => 1f - Taper * Smooth01((z - 0.12f) / (Toe - 0.12f));

            /// <summary>Inner side: share s (0..1 of Out) of the round section -> share of In, flattened towards the wall.</summary>
            float H(float s) => s <= 1f ? s + Flat * s * s * (1f - s) : 1f + (s - 1f) * (1f - Flat);

            float HInv(float v)
            {
                if (v >= 1f) return 1f + (v - 1f) / Mathf.Max(0.05f, 1f - Flat);
                float lo = 0f, hi = 1f;
                for (int i = 0; i < 24; i++)
                {
                    float m = (lo + hi) * 0.5f;
                    if (H(m) < v) lo = m; else hi = m;
                }
                return (lo + hi) * 0.5f;
            }

            /// <summary>The warp that shapes the inner side (narrower, flat) and tapers the outer toe.</summary>
            public Vector3 Warp(Vector3 q)
            {
                q.x = q.x >= ShX ? ShX + (q.x - ShX) * OuterK(q.z) : ShX - In * H((ShX - q.x) / Out);
                return q;
            }

            /// <summary>Height of the top surface at (x, z) (x in root space).</summary>
            public float Y(float x, float z)
            {
                float t = Top(z), b = Bot(z), rx = Out * F(z);
                float dx = x >= ShX ? (x - ShX) / OuterK(z) : HInv((ShX - x) / In) * Out;
                float d = rx > 1e-5f ? Mathf.Clamp01(dx / rx) : 1f;
                return (t + b) * 0.5f + (t - b) * 0.5f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(d, N)), 1f / N);
            }

            /// <summary>X of the side surface at height y and z (outer side when <paramref name="outer"/>).</summary>
            public float X(float y, float z, bool outer = true)
            {
                float t = Top(z), b = Bot(z), ry = (t - b) * 0.5f;
                float d = ry > 1e-5f ? Mathf.Clamp01(Mathf.Abs(y - (t + b) * 0.5f) / ry) : 1f;
                float w = Out * F(z) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(d, N)), 1f / N);
                return outer ? ShX + w * OuterK(z) : ShX - In * H(w / Out);
            }

            /// <summary>
            /// Point of the cross-section at z, <paramref name="deg"/> degrees round it (0 = outer side, 90 = top,
            /// 180 = inner side), <paramref name="lift"/> off the surface.
            /// </summary>
            public Vector3 Around(float z, float deg, float lift)
            {
                float t = Top(z), b = Bot(z), a = deg * Mathf.Deg2Rad;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), N) + Mathf.Pow(Mathf.Abs(s), N), 1f / N);
                float rx = Out * F(z) + lift, ry = (t - b) * 0.5f + lift;
                return Warp(new Vector3(ShX + c / d * rx, (t + b) * 0.5f + s / d * ry, z));
            }
        }

        /// <summary>
        /// The standard low shoe last (clears the base shoe by >= 5 mm): <paramref name="lift"/> raises the top line,
        /// <paramref name="toe"/> the height of the toe tip.
        /// </summary>
        static Last LowLast(float lift = 0f, float toe = 0.05f, float n = 3.8f) => new Last
        {
            N = n,
            Top = Prof(-0.13f, 0.108f + lift, -0.1f, 0.114f + lift, 0.09f, 0.114f + lift, 0.14f, 0.108f + lift, 0.165f, 0.094f + lift, 0.185f, 0.076f + lift * 0.7f, 0.198f, toe),
        };

        /// <summary>
        /// A sole under a last: <paramref name="h"/> thick (top at y h - 0.004), rising by <paramref name="toeRise"/> at
        /// the toe. <paramref name="hug"/>: as wide as the upper where it meets the sole plus <paramref name="grow"/> (a
        /// welt), not as wide as the upper's widest point (which would make a thin sole look like a plate).
        /// </summary>
        static Last SoleOf(Last up, float h, float toeRise = 0f, float heelRise = 0f, float grow = 0.004f, float n = 7f, bool hug = true)
        {
            float t = h - 0.004f;
            var s = up.Grow(grow, Prof(up.Heel - grow, t + heelRise, -0.09f, t, 0.13f, t, 0.17f, t + toeRise * 0.4f, up.Toe + grow, t + toeRise), _ => -0.004f);
            if (hug)
            {
                float top = up.Top(0.03f), bot = up.Bot(0.03f);
                float d = Mathf.Clamp01(Mathf.Abs(t - (top + bot) * 0.5f) / Mathf.Max(0.001f, (top - bot) * 0.5f));
                float k = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(d, up.N)), 1f / up.N);
                s.Out = up.Out * k + grow;
                s.In = Mathf.Min(up.In * k + grow, ShX - ShIn + 0.003f);
            }
            s.N = n;
            s.Stations = 7;
            s.Seg = 12;
            return s;
        }

        static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Piecewise linear profile through (z, value) pairs.</summary>
        static Func<float, float> Prof(params float[] zv) => z =>
        {
            if (z <= zv[0]) return zv[1];
            for (int i = 2; i < zv.Length; i += 2)
                if (z <= zv[i]) return Mathf.Lerp(zv[i - 1], zv[i + 1], (z - zv[i - 2]) / (zv[i] - zv[i - 2]));
            return zv[zv.Length - 1];
        };

        /// <summary>
        /// Lofts a last heel to toe on both shins (stations closer together at the rounded ends, which are closed by a
        /// small flat cap: no knife edge at the heel).
        /// </summary>
        static void Foot(KlocekWearBuilder b, WearTone tone, Last l, Func<Vector3, Vector3> extra = null)
        {
            var rings = new List<KlocekMeshBuilder.Ring>(l.Stations + 2);
            float mid = (l.Heel + l.Toe) * 0.5f, half = (l.Toe - l.Heel) * 0.5f;
            for (int i = -1; i <= l.Stations; i++)
            {
                bool cap = i < 0 || i == l.Stations;
                float u = cap ? (i < 0 ? -1.02f : 1.02f) : 0.995f * Mathf.Sin((-1f + 2f * i / (l.Stations - 1)) * Mathf.PI * 0.5f);
                float z = mid + half * u, zz = mid + half * Mathf.Clamp(u, -0.995f, 0.995f);
                float top = l.Top(zz), bot = l.Bot(zz);
                rings.Add(RZ(ShX, (top + bot) * 0.5f, z, cap ? 0f : l.Out * l.F(z), cap ? 0f : (top - bot) * 0.5f, l.N));
            }
            Func<Vector3, Vector3> w = extra == null ? (Func<Vector3, Vector3>)l.Warp : q => extra(l.Warp(q));
            b.Loft(LowerLeg, tone, l.Seg, rings, true, false, w);
        }

        /// <summary>
        /// Padded collar round the ankle (a C-shaped wall open at the front for the tongue): rings round the shin,
        /// leaning back by <paramref name="pitch"/> degrees (higher at the heel), top at <paramref name="top"/> on the sides.
        /// </summary>
        static void Collar(KlocekWearBuilder b, WearTone tone, float top, float pitch = 4f, float thick = 0.013f, float gap = 25f, float rx = 0.1135f, float rz = 0.126f, int seg = 18)
        {
            float cx = ShIn + rx, cz = -0.005f;
            b.Shell(LowerLeg, tone, seg, 90f + gap, 450f - gap, thick, new[]
            {
                KlocekWearBuilder.Ring(cx, 0.07f, cz, rx - 0.008f, rz - 0.008f, 5f, pitch),
                KlocekWearBuilder.Ring(cx, top - 0.008f, cz, rx, rz, 5f, pitch),
                KlocekWearBuilder.Ring(cx, top, cz, rx - 0.005f, rz - 0.005f, 5f, pitch),
            }, true);
        }

        /// <summary>A vertical strap down the back of the heel (heel counter / pull tab), centre at z <paramref name="z"/>.</summary>
        static void HeelStrip(KlocekWearBuilder b, WearTone tone, float y0, float y1, float z, float halfW = 0.014f, float lean = 0.004f)
        {
            b.Tube(LowerLeg, tone, 4, new[] { 0.002f },
                new[] { V(ShX, y0, z + lean), V(ShX, (y0 + y1) * 0.5f, z), V(ShX, y1, z - lean * 0.5f) }, true, 1, halfW / 0.002f, 4f, Vector3.right);
        }

        /// <summary>
        /// Boot shaft round the shin (over the trouser hem) from y 0.05 to <paramref name="top"/>: a solid wall with a
        /// rolled rim and an inside going down (open at its bottom edge, hidden by the trouser leg), so no gap shows at the top. <paramref name="flare"/> widens it towards
        /// the top on the outer side, the front and the back (the inner side stays at <see cref="ShIn"/>). Returns the
        /// bottom ring (centre x, centre z, rx, rz); <see cref="ShaftAt"/> gives the ring at another height.
        /// </summary>
        static Vector4 Shaft(KlocekWearBuilder b, WearTone tone, float top, float rx = 0.116f, float rz = 0.128f, float flare = 0f, float n = 4f, int seg = 14, float rim = 0.012f)
        {
            float cx = ShIn + rx, cz = -0.006f, f = flare;
            b.Loft(LowerLeg, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(cx, 0.05f, cz, 0f, 0f, n),
                KlocekWearBuilder.Ring(cx, 0.05f, cz, rx, rz, n),
                KlocekWearBuilder.Ring(cx + f, top - 0.004f, cz, rx + f, rz + f, n),
                KlocekWearBuilder.Ring(cx + f, top, cz, rx + f - 0.004f, rz + f - 0.004f, n),
                KlocekWearBuilder.Ring(cx + f, top - 0.002f, cz, rx + f - rim, rz + f - rim, n),
                KlocekWearBuilder.Ring(cx + f * 0.5f, top - 0.03f, cz, rx + f * 0.5f - rim, rz + f * 0.5f - rim, n),
            }, true);
            return new Vector4(cx, cz, rx, rz);
        }

        /// <summary>The outer ring of a shaft (bottom ring <paramref name="s"/>, its flare and top) at height y.</summary>
        static Vector4 ShaftAt(Vector4 s, float flare, float top, float y)
        {
            float f = flare * Mathf.Clamp01((y - 0.05f) / (top - 0.054f));
            return new Vector4(s.x + f, s.y, s.z + f, s.w + f);
        }

        /// <summary>X of the outer side of a shaft ring (cx, cz, rx, rz, exponent n) at z.</summary>
        static float ShaftSide(Vector4 s, float z, float n = 4f)
        {
            float d = Mathf.Clamp01(Mathf.Abs(z - s.y) / s.w);
            return s.x + s.z * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(d, n)), 1f / n);
        }

        /// <summary>Z of the front of a shaft ring (cx, cz, rx, rz, exponent n) at x.</summary>
        static float ShaftFront(Vector4 s, float x, float n = 4f)
        {
            float d = Mathf.Clamp01(Mathf.Abs(x - s.x) / s.z);
            return s.y + s.w * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(d, n)), 1f / n);
        }

        /// <summary>
        /// Tongue: a padded strap that comes out of the instep at <paramref name="z0"/> and lies up the front of the shin
        /// to <paramref name="top"/> (laces lifted ~9 mm cross over it).
        /// </summary>
        static void Tongue(KlocekWearBuilder b, WearTone tone, Last l, float z0, float top, float halfW = 0.036f, float halfT = 0.005f, float front = 0.1235f)
        {
            b.Tube(LowerLeg, tone, 4, new[] { halfT },
                new[] { V(ShX, l.Y(ShX, z0 + 0.025f) - 0.012f, z0 + 0.025f), V(ShX, l.Y(ShX, z0) + 0.001f, z0), V(ShX, (l.Y(ShX, z0) + top) * 0.5f, front + 0.002f), V(ShX, top, front) },
                true, 1, halfW / halfT, 4f, Vector3.right);
        }

        /// <summary>Lace rungs across the instep at the given z, lying <paramref name="lift"/> above the upper.</summary>
        static void Laces(KlocekWearBuilder b, WearTone tone, Last l, float halfSpan, float lift, params float[] zs)
        {
            foreach (float z in zs)
            {
                float yo = l.Y(ShX + halfSpan, z) - 0.003f, yi = l.Y(ShX - halfSpan, z) - 0.003f, ym = l.Y(ShX, z) + lift;
                // Open ends sunk into the upper (no caps to pay for).
                b.Tube(LowerLeg, tone, 4, new[] { 0.0035f },
                    new[] { V(ShX - halfSpan, yi, z), V(ShX - halfSpan * 0.6f, ym - lift * 0.15f, z), V(ShX + halfSpan * 0.6f, ym - lift * 0.15f, z), V(ShX + halfSpan, yo, z) },
                    true, 0, 1.6f, 2f, Vector3.forward);
            }
        }

        /// <summary>A flat band lying on the outer side of a last (a stripe, a logo), through (y, z) points, <paramref name="lift"/> proud.</summary>
        static void SideBand(KlocekWearBuilder b, WearTone tone, Last l, float halfW, float halfT, float lift, params Vector2[] yz)
        {
            var path = new Vector3[yz.Length];
            for (int i = 0; i < yz.Length; i++) path[i] = V(l.X(yz[i].x, yz[i].y) + lift, yz[i].x, yz[i].y);
            b.Tube(LowerLeg, tone, 4, new[] { halfT }, path, true, 1, halfW / halfT, 4f, Vector3.up);
        }

        /// <summary>A pull tab / heel loop: a flat strap bent over the top of the heel.</summary>
        static void HeelTab(KlocekWearBuilder b, WearTone tone, float yTop, float zBack, float halfW = 0.016f)
        {
            b.Tube(LowerLeg, tone, 4, new[] { 0.003f },
                new[] { V(ShX + 0.003f, yTop - 0.03f, zBack - 0.003f), V(ShX + 0.003f, yTop + 0.006f, zBack - 0.006f), V(ShX + 0.003f, yTop + 0.022f, zBack + 0.004f), V(ShX + 0.003f, yTop + 0.008f, zBack + 0.016f) },
                true, 1, halfW / 0.003f, 4f, Vector3.right);
        }
    }
}
