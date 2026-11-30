using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Stroke lettering for the minibus textures: capitals as polylines in a unit box (x 0..0.7, y 0..1), laid out
    /// into text either clean (the number plate) or by hand (a finger in the dust: wobble, slant, uneven pressure),
    /// and rasterised into a distance field (<see cref="Field"/>) that the bakes threshold. Pure maths, thread safe.
    /// </summary>
    internal static class VanStrokes
    {
        static readonly Dictionary<char, List<Vector2[]>> Glyphs = new();

        static VanStrokes()
        {
            G('A', P((0, 0), (0.35f, 1), (0.7f, 0)), P((0.13f, 0.36f), (0.57f, 0.36f)));
            G('B', Cat(P((0, 0), (0, 1), (0.42f, 1)), Arc(0.42f, 0.76f, 0.22f, 0.24f, 90, -90), P((0, 0.52f))),
                   Cat(P((0.42f, 0.52f)), Arc(0.45f, 0.26f, 0.25f, 0.26f, 90, -90), P((0, 0))));
            G('C', Arc(0.38f, 0.5f, 0.36f, 0.5f, 45, 315));
            G('D', Cat(P((0, 0), (0, 1), (0.28f, 1)), Arc(0.28f, 0.5f, 0.42f, 0.5f, 90, -90), P((0, 0))));
            G('E', P((0.65f, 1), (0, 1), (0, 0), (0.65f, 0)), P((0, 0.52f), (0.5f, 0.52f)));
            G('F', P((0.65f, 1), (0, 1), (0, 0)), P((0, 0.52f), (0.5f, 0.52f)));
            G('H', P((0, 0), (0, 1)), P((0.7f, 0), (0.7f, 1)), P((0, 0.52f), (0.7f, 0.52f)));
            G('I', P((0.35f, 0), (0.35f, 1)), P((0.15f, 1), (0.55f, 1)), P((0.15f, 0), (0.55f, 0)));
            G('K', P((0, 0), (0, 1)), P((0.65f, 1), (0, 0.38f)), P((0.2f, 0.57f), (0.7f, 0)));
            G('M', P((0, 0), (0, 1), (0.35f, 0.42f), (0.7f, 1), (0.7f, 0)));
            G('N', P((0, 0), (0, 1), (0.7f, 0), (0.7f, 1)));
            G('O', Arc(0.35f, 0.5f, 0.35f, 0.5f, 90, 450));
            G('R', Cat(P((0, 0), (0, 1), (0.38f, 1)), Arc(0.38f, 0.75f, 0.28f, 0.25f, 90, -90), P((0, 0.5f))), P((0.3f, 0.5f), (0.7f, 0)));
            G('S', Cat(Arc(0.36f, 0.75f, 0.32f, 0.25f, 25, 270), Arc(0.36f, 0.25f, 0.33f, 0.25f, 90, -155)));
            G('T', P((0, 1), (0.7f, 1)), P((0.35f, 1), (0.35f, 0)));
            G('W', P((0, 1), (0.17f, 0), (0.35f, 0.62f), (0.53f, 0), (0.7f, 1)));
            G('Y', P((0, 1), (0.35f, 0.5f), (0.7f, 1)), P((0.35f, 0.5f), (0.35f, 0)));
            G('1', P((0.12f, 0.78f), (0.38f, 1), (0.38f, 0)), P((0.12f, 0), (0.64f, 0)));
            G('9', Arc(0.35f, 0.68f, 0.3f, 0.32f, 0, 360), P((0.65f, 0.68f), (0.62f, 0.3f), (0.5f, 0.08f), (0.3f, 0), (0.1f, 0.06f)));
        }

        static void G(char c, params Vector2[][] strokes) => Glyphs[c] = new List<Vector2[]>(strokes);

        static Vector2[] P(params (float x, float y)[] pts)
        {
            var o = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) o[i] = new Vector2(pts[i].x, pts[i].y);
            return o;
        }

        static Vector2[] Cat(params Vector2[][] parts)
        {
            var o = new List<Vector2>();
            foreach (var p in parts) o.AddRange(p);
            return o.ToArray();
        }

        /// <summary>Elliptic arc from angle a0 to a1 (degrees, either direction).</summary>
        static Vector2[] Arc(float cx, float cy, float rx, float ry, float a0, float a1)
        {
            int n = Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(a1 - a0) / 15f));
            var o = new Vector2[n + 1];
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                o[i] = new Vector2(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            }
            return o;
        }

        static float Hash(int a, int b)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        /// <summary>Smooth 1D value noise 0..1 (no Unity natives: the bakes run on worker threads).</summary>
        static float Noise(float x, int seed)
        {
            int i = Mathf.FloorToInt(x);
            float t = x - i;
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(Hash(i, seed), Hash(i + 1, seed), t);
        }

        public struct Stroke
        {
            public List<Vector2> Pts;
            public List<float> Width;
        }

        /// <summary>
        /// Text as strokes: baseline left end at <paramref name="origin"/>, cap height <paramref name="h"/>, glyph
        /// width factor <paramref name="squeeze"/> (1 = 0.7 h), advance gap in h. <paramref name="hand"/> &gt; 0 writes it
        /// by finger: each letter tilted and bounced, the lines wobbling, the pressure uneven.
        /// </summary>
        public static List<Stroke> Layout(string text, Vector2 origin, float h, float squeeze, float gap, float width, float hand, int seed)
        {
            var o = new List<Stroke>();
            float x = origin.x;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == ' ') { x += h * 0.45f; continue; }
                if (!Glyphs.TryGetValue(ch, out var g)) { x += h * 0.7f * squeeze + gap * h; continue; }
                float tilt = (Hash(i, seed) - 0.5f) * 14f * hand, bounce = (Hash(i, seed + 1) - 0.5f) * 0.12f * h * hand;
                float sc = 1f + (Hash(i, seed + 2) - 0.5f) * 0.16f * hand;
                float cs = Mathf.Cos(tilt * Mathf.Deg2Rad), sn = Mathf.Sin(tilt * Mathf.Deg2Rad);
                Vector2 c = new Vector2(0.35f * h * squeeze * sc, 0.5f * h * sc);
                int k = 0;
                foreach (var poly in g)
                {
                    var pts = new List<Vector2>();
                    foreach (var q in poly)
                    {
                        Vector2 p = new Vector2(q.x * h * squeeze * sc, q.y * h * sc);
                        Vector2 q2 = p - c;
                        p = new Vector2(q2.x * cs - q2.y * sn, q2.x * sn + q2.y * cs) + c;
                        pts.Add(new Vector2(x, origin.y + bounce) + p);
                    }
                    o.Add(hand > 0f ? ByHand(pts, width, hand, seed * 131 + i * 17 + k) : Clean(pts, width));
                    k++;
                }
                x += h * 0.7f * squeeze * sc + gap * h;
            }
            return o;
        }

        static Stroke Clean(List<Vector2> pts, float w)
        {
            var s = new Stroke { Pts = pts, Width = new List<float>() };
            for (int i = 0; i < pts.Count; i++) s.Width.Add(w);
            return s;
        }

        /// <summary>A finger's line through the points: smoothed, wobbling, pressed harder where it lands, thinning as it lifts.</summary>
        public static Stroke ByHand(List<Vector2> pts, float w, float hand, int seed)
        {
            var o = new Stroke { Pts = new List<Vector2>(), Width = new List<float>() };
            int n = pts.Count;
            float total = 0f;
            for (int i = 0; i < n - 1; i++) total += Vector2.Distance(pts[i], pts[i + 1]);
            float run = 0f;
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(n - 1, i + 2)];
                float len = Vector2.Distance(p1, p2);
                int steps = Mathf.Max(2, Mathf.CeilToInt(len / (w * 0.35f)));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps, t2 = t * t, t3 = t2 * t;
                    Vector2 p = 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    float along = (run + len * t) / Mathf.Max(total, 1e-4f);
                    Vector2 dir = (p2 - p1).normalized, nrm = new Vector2(-dir.y, dir.x);
                    p += nrm * Mathf.Sin(along * 17f + seed) * w * 0.12f * hand;
                    float press = 1f + 0.35f * Mathf.Exp(-along * 18f) - 0.3f * Mathf.SmoothStep(0.75f, 1f, along);
                    press *= 0.88f + 0.24f * Noise(along * 6f, seed);
                    o.Pts.Add(p);
                    o.Width.Add(w * press);
                }
                run += len;
            }
            o.Pts.Add(pts[n - 1]);
            o.Width.Add(w * 0.66f);
            return o;
        }

        /// <summary>
        /// A grid of signed distances to strokes (negative = under the stroke), over a rectangle in any 2D units:
        /// cell = units per sample.
        /// </summary>
        public sealed class Field
        {
            public readonly float X0, Y0, Cell;
            public readonly int Nx, Ny;
            public readonly float[] D;

            public Field(float x0, float y0, float x1, float y1, float cell)
            {
                X0 = x0; Y0 = y0; Cell = cell;
                Nx = Mathf.CeilToInt((x1 - x0) / cell) + 1;
                Ny = Mathf.CeilToInt((y1 - y0) / cell) + 1;
                D = new float[Nx * Ny];
                for (int i = 0; i < D.Length; i++) D[i] = 1e3f;
            }

            public void Draw(Stroke s)
            {
                for (int i = 0; i < s.Pts.Count - 1; i++) Segment(s.Pts[i], s.Pts[i + 1], s.Width[i] * 0.5f, s.Width[i + 1] * 0.5f);
                if (s.Pts.Count == 1) Segment(s.Pts[0], s.Pts[0], s.Width[0] * 0.5f, s.Width[0] * 0.5f);
            }

            public void Draw(List<Stroke> strokes)
            {
                foreach (var s in strokes) Draw(s);
            }

            void Segment(Vector2 a, Vector2 b, float ra, float rb)
            {
                float r = Mathf.Max(ra, rb) + Cell * 3f;
                int ix0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - r - X0) / Cell));
                int ix1 = Mathf.Min(Nx - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + r - X0) / Cell));
                int iy0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - r - Y0) / Cell));
                int iy1 = Mathf.Min(Ny - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + r - Y0) / Cell));
                Vector2 ab = b - a;
                float l2 = Mathf.Max(ab.sqrMagnitude, 1e-12f);
                for (int iy = iy0; iy <= iy1; iy++)
                for (int ix = ix0; ix <= ix1; ix++)
                {
                    Vector2 p = new Vector2(X0 + ix * Cell, Y0 + iy * Cell);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                    float d = Vector2.Distance(p, a + ab * t) - Mathf.Lerp(ra, rb, t);
                    int k = iy * Nx + ix;
                    if (d < D[k]) D[k] = d;
                }
            }

            /// <summary>Bilinear sample (outside = far).</summary>
            public float At(float x, float y)
            {
                float fx = (x - X0) / Cell, fy = (y - Y0) / Cell;
                if (fx < 0f || fy < 0f || fx > Nx - 1.001f || fy > Ny - 1.001f) return 1e3f;
                int ix = (int)fx, iy = (int)fy;
                float tx = fx - ix, ty = fy - iy;
                float a = D[iy * Nx + ix], b = D[iy * Nx + ix + 1], c = D[(iy + 1) * Nx + ix], d = D[(iy + 1) * Nx + ix + 1];
                return Mathf.Lerp(Mathf.Lerp(a, b, tx), Mathf.Lerp(c, d, tx), ty);
            }
        }
    }
}
