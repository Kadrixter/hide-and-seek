using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Pieces of torso items 15..19: cheap flat lines on a shell (seams, stitching, bindings), true surface normals,
    /// armhole and V-neck bindings, two-sided discs, rimmed metal buttons and outlined glyphs (digits, letters) built
    /// from flat strokes.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>Superellipse value of a shell at p (&lt; 1 inside), 9 outside its height range.</summary>
        static float ShellField(IReadOnlyList<TRing> rings, Vector3 p)
        {
            for (int i = 0; i + 1 < rings.Count; i++)
            {
                TRing a = rings[i], c = rings[i + 1];
                if (c.C.y - a.C.y < 1e-5f || p.y < a.C.y || p.y > c.C.y) continue;
                float t = (p.y - a.C.y) / (c.C.y - a.C.y);
                float rx = Mathf.Max(1e-4f, Mathf.Lerp(a.Rx, c.Rx, t)), rz = Mathf.Max(1e-4f, Mathf.Lerp(a.Rz, c.Rz, t));
                float n = Mathf.Lerp(a.N, c.N, t);
                Vector3 m = Vector3.Lerp(a.C, c.C, t);
                return Mathf.Pow(Mathf.Abs(p.x - m.x) / rx, n) + Mathf.Pow(Mathf.Abs(p.z - m.z) / rz, n);
            }
            return 9f;
        }

        /// <summary>Outward normal of a shell near the surface point p (gradient of <see cref="ShellField"/>).</summary>
        static Vector3 ShellNormal(IReadOnlyList<TRing> rings, Vector3 p)
        {
            const float e = 0.004f;
            float F(Vector3 q) => Mathf.Min(3f, ShellField(rings, q));
            var g = new Vector3(F(p + Vector3.right * e) - F(p - Vector3.right * e), F(p + Vector3.up * e) - F(p - Vector3.up * e),
                F(p + Vector3.forward * e) - F(p - Vector3.forward * e));
            return g.sqrMagnitude > 1e-12f ? g.normalized : TV(p.x, 0f, p.z).normalized;
        }

        /// <summary>
        /// Flat line on the front (side 1) / back (side -1) of a shell through the (x, y) points: rectangular section
        /// (cheap), back face <paramref name="lift"/> - 1 mm off the surface, <paramref name="thick"/> deep.
        /// </summary>
        static void Line(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, Vector2[] xy, float[] halfW, float thick, float side = 1f, float lift = 0.001f, bool pair = false)
        {
            // Subdivide segments whose chord sinks into the shell, so the line follows its curve instead of cutting through it.
            var pts = new List<Vector2>();
            var hw = new List<float>();
            float W(int i) => halfW[Mathf.Min(i, halfW.Length - 1)];
            Vector3 S(Vector2 q) => TV(q.x, q.y, Fz(rings, q.x, q.y, side));
            void Refine(Vector2 a, Vector2 c, float wa, float wc, int depth)
            {
                float za = S(a).z, zc = S(c).z, worst = 0f, at = 0.5f;
                for (int k = 1; k < 8; k++)
                {
                    float f = k / 8f, sink = (S(Vector2.Lerp(a, c, f)).z - Mathf.Lerp(za, zc, f)) * side;
                    if (sink > worst) { worst = sink; at = f; }
                }
                if (depth > 4 || worst < 0.0008f) return;
                Vector2 m = Vector2.Lerp(a, c, at);
                float wm = Mathf.Lerp(wa, wc, at);
                Refine(a, m, wa, wm, depth + 1);
                pts.Add(m);
                hw.Add(wm);
                Refine(m, c, wm, wc, depth + 1);
            }
            for (int i = 0; i < xy.Length; i++)
            {
                if (i > 0) Refine(xy[i - 1], xy[i], W(i - 1), W(i), 0);
                pts.Add(xy[i]);
                hw.Add(W(i));
            }
            var path = new Vector3[pts.Count];
            var nrm = new Vector3[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                nrm[i] = FrontNormal(rings, pts[i].x, pts[i].y, side);
                path[i] = TV(pts[i].x, pts[i].y, Fz(rings, pts[i].x, pts[i].y, side)) + nrm[i] * lift;
            }
            FlatStrip(b, Body, tone, path, nrm, hw.ToArray(), thick, pair, 4);
        }

        /// <summary>Flat line down the side of a shell (x = +its width) through the (z, y) points; pair = both sides.</summary>
        static void SideLine(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, Vector2[] zy, float[] halfW, float thick, float lift = 0.001f)
        {
            var path = new Vector3[zy.Length];
            var nrm = new Vector3[zy.Length];
            for (int i = 0; i < zy.Length; i++)
            {
                Vector3 p = Surf(rings, TV(0f, zy[i].y, zy[i].x), Vector3.right);
                nrm[i] = ShellNormal(rings, p - Vector3.right * 0.002f);
                path[i] = p + nrm[i] * lift;
            }
            FlatStrip(b, Body, tone, path, nrm, halfW, thick, true, 4);
        }

        /// <summary>
        /// Binding round both armholes of a sleeveless top: the loop where the shell meets the leaning plane
        /// x = xTop + (1.33 - y) * lean (top of the shoulder at xTop, the side reached at about 1.33 - (0.224 - xTop) / lean).
        /// </summary>
        static void Armholes(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float xTop, float lean, float halfW, float thick, float lift, int count = 12)
        {
            float X(float y) => xTop + (1.33f - y) * lean;
            const float yc = 1.18f;
            var path = new List<Vector3>();
            var nrm = new List<Vector3>();
            for (int i = 0; i <= count + 1; i++)
            {
                float a = (i % count) * Mathf.PI * 2f / count;
                float sy = Mathf.Sin(a), cz = Mathf.Cos(a);
                Vector3 P(float t) => TV(X(yc + t * sy), yc + t * sy, t * cz);
                float lo = 0f, hi = 0f;
                while (hi < 0.4f && ShellField(rings, P(hi)) <= 1f) hi += 0.004f;
                lo = Mathf.Max(0f, hi - 0.004f);
                for (int k = 0; k < 14; k++)
                {
                    float m = (lo + hi) * 0.5f;
                    if (ShellField(rings, P(m)) <= 1f) lo = m; else hi = m;
                }
                Vector3 p = P(lo);
                Vector3 n = ShellNormal(rings, p);
                path.Add(p + n * lift);
                nrm.Add(n);
            }
            FlatStrip(b, Body, tone, path, nrm, new[] { halfW }, thick, true, 4);
        }

        /// <summary>Rib band round the back of the neck from angle a0 over the back to a1 (degrees, 90 = front), open in front.</summary>
        static void BackNeckBand(KlocekWearBuilder b, WearTone tone, float a0, float a1, float rx = 0.135f, float rz = 0.12f, float top = 1.346f, float thick = 0.016f, int seg = 12)
        {
            b.Shell(Body, tone, seg, a0, a1, thick, new[]
            {
                TR(1.316f, rx, rz, 3.2f, 0f, 0.004f), TR(1.331f, rx + 0.004f, rz + 0.004f, 3.2f, 0f, 0.004f), TR(top, rx, rz, 3.2f, 0f, 0.004f),
            });
        }

        const float VTop = 1.332f;

        /// <summary>Bare-skin triangle of a V-neck: <paramref name="w0"/> half width at the neck, point at <paramref name="tipY"/>.</summary>
        static void SkinV(KlocekWearBuilder b, IReadOnlyList<TRing> rings, float w0, float tipY, float lift = 0.003f)
        {
            b.Plain();
            Line(b, WearTone.Skin, rings, new[] { new Vector2(0f, VTop + 0.002f), new Vector2(0f, (VTop + tipY) * 0.5f), new Vector2(0f, tipY) },
                new[] { w0, w0 * 0.5f + 0.0005f, 0.0008f }, 0.002f, 1f, lift);
        }

        /// <summary>
        /// Rib bands framing the skin triangle of <see cref="SkinV"/> (the same w0 / tipY): two flat bands down to a point
        /// in front, overlapping its edges by 30 % of their width, and a band round the back of the neck meeting their tops.
        /// </summary>
        static void VBands(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float w0, float tipY, float halfW, float thick, float lift = 0f, bool back = true)
        {
            float th = Mathf.Atan2(w0, VTop - tipY), d = halfW * 0.7f;
            float topX = w0 + d / Mathf.Cos(th), apex = tipY - d / Mathf.Sin(th);
            for (int s = -1; s <= 1; s += 2)
                Line(b, tone, rings, new[] { new Vector2(s * topX, VTop), new Vector2(s * topX * 0.5f, (VTop + apex) * 0.5f), new Vector2(-s * halfW * 0.3f, apex - halfW * 0.25f) },
                    new[] { halfW }, thick, 1f, lift);
            if (!back) return;
            var ring = TR(1.331f, 0.139f, 0.124f, 3.2f, 0f, 0.004f);
            float a = 90f;
            while (a < 175f && KlocekMeshBuilder.RingPoint(ring, a * Mathf.Deg2Rad).x > -topX + halfW * 0.4f) a += 1f;
            BackNeckBand(b, tone, a, 540f - a);
        }

        /// <summary>Top of a shell above (x, z): marched down from above the shoulders.</summary>
        static Vector3 TopPoint(IReadOnlyList<TRing> rings, float x, float z)
        {
            float hi = 1.4f;
            while (hi > 1.0f && ShellField(rings, TV(x, hi, z)) > 1f) hi -= 0.003f;
            float lo = hi, up = hi + 0.003f;
            for (int k = 0; k < 12; k++)
            {
                float m = (lo + up) * 0.5f;
                if (ShellField(rings, TV(x, m, z)) <= 1f) lo = m; else up = m;
            }
            return TV(x, lo, z);
        }

        /// <summary>
        /// Flat band lying on a shell through surface points <paramref name="p"/> (their normals taken from the shell),
        /// <paramref name="lift"/> off it; pair = mirrored on the other side as well.
        /// </summary>
        static void BandOver(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, IReadOnlyList<Vector3> p, float[] halfW, float thick, float lift, bool pair)
        {
            var path = new Vector3[p.Count];
            var nrm = new Vector3[p.Count];
            for (int i = 0; i < p.Count; i++)
            {
                nrm[i] = ShellNormal(rings, p[i] - TV(p[i].x, 0f, p[i].z).normalized * 0.002f);
                path[i] = p[i] + nrm[i] * lift;
            }
            FlatStrip(b, Body, tone, path, nrm, halfW, thick, pair, 4);
        }

        /// <summary>Flat disc facing out of the front (side 1) or back (side -1): from |z| = zBack to |z| = zFace.</summary>
        static void DiscS(KlocekWearBuilder b, WearTone tone, float x, float y, float zBack, float zFace, float rx, float ry, int seg = 16, float n = 2f, float side = 1f)
        {
            float p = side * 90f;
            b.Loft(Body, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(x, y, side * zBack, 0f, 0f, n, p), KlocekWearBuilder.Ring(x, y, side * zBack, rx, ry, n, p),
                KlocekWearBuilder.Ring(x, y, side * zFace, rx, ry, n, p), KlocekWearBuilder.Ring(x, y, side * zFace, 0f, 0f, n, p),
            });
        }

        /// <summary>Metal button with a raised rim and a dished centre, its back sunk 2 mm into the surface at |z| = zs.</summary>
        static void RimButton(KlocekWearBuilder b, WearTone tone, float x, float y, float zs, float r, float side = 1f, int seg = 8)
        {
            float p = side * 90f;
            b.Loft(Body, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(x, y, side * (zs - 0.002f), 0f, 0f, 2f, p), KlocekWearBuilder.Ring(x, y, side * (zs - 0.002f), r, r, 2f, p),
                KlocekWearBuilder.Ring(x, y, side * (zs + 0.003f), r, r, 2f, p), KlocekWearBuilder.Ring(x, y, side * (zs + 0.0052f), r * 0.78f, r * 0.78f, 2f, p),
                KlocekWearBuilder.Ring(x, y, side * (zs + 0.0036f), 0f, 0f, 2f, p),
            });
        }

        /// <summary>Highest |z| of the front (side 1) / back (side -1) of a shell over a w x h area round (x, y).</summary>
        static float PlaneZ(IReadOnlyList<TRing> rings, float x, float y, float w, float h, float side = 1f)
        {
            float s = 0f;
            for (int i = 0; i < 3; i++)
            for (int k = 0; k < 3; k++)
                s = Mathf.Max(s, Mathf.Abs(Fz(rings, x + (i - 1) * w * 0.5f, y + (k - 1) * h * 0.5f, side)));
            return s;
        }

        /// <summary>
        /// Text of bold glyphs (digits, K, H) facing out of the front (side 1) or back (side -1), centred on (x, y),
        /// <paramref name="h"/> tall, read from outside, standing on the plane |z| = zs: the strokes in
        /// <paramref name="fill"/> with an outline in <paramref name="edge"/> (none when null) 3 mm under them.
        /// </summary>
        static void Glyphs(KlocekWearBuilder b, WearTone fill, WearTone? edge, string text, float x, float y, float h, float zs, float side = 1f,
            float weight = 0.11f, float edgeW = 0.006f, float aspect = 0.6f, float gap = 0.16f, WearTex fillTex = WearTex.Plain, WearTex edgeTex = WearTex.Plain)
        {
            float hw = weight * h, hc = h - 2f * hw, wc = aspect * hc, cell = wc + 2f * hw, adv = cell + gap * h;
            float total = text.Length * cell + (text.Length - 1) * gap * h;
            float right = -side;
            var nrm = TV(0f, 0f, side);
            for (int layer = edge.HasValue ? 0 : 1; layer < 2; layer++)
            {
                b.Tex(layer == 0 ? edgeTex : fillTex);
                WearTone tone = layer == 0 ? edge.Value : fill;
                float half = layer == 0 ? hw + edgeW : hw, ext = layer == 0 ? edgeW : 0f;
                float zc = edge.HasValue ? (layer == 0 ? zs - 0.002f : zs) : zs - 0.002f;
                float thick = layer == 0 ? 0.0065f : (edge.HasValue ? 0.0075f : 0.0075f);
                for (int i = 0; i < text.Length; i++)
                {
                    float cx = x + right * (-total * 0.5f + cell * 0.5f + i * adv);
                    foreach (var stroke in GlyphStrokes(text[i]))
                    {
                        var path = new Vector3[stroke.Length];
                        var ns = new Vector3[stroke.Length];
                        for (int k = 0; k < stroke.Length; k++)
                        {
                            path[k] = TV(cx + right * (stroke[k].x - 0.5f) * wc, y + (stroke[k].y - 0.5f) * hc, side * zc);
                            ns[k] = nrm;
                        }
                        if (ext > 0f && path.Length > 1)
                        {
                            path[0] += (path[0] - path[1]).normalized * ext;
                            int l = path.Length - 1;
                            path[l] += (path[l] - path[l - 1]).normalized * ext;
                        }
                        FlatStrip(b, Body, tone, path, ns, new[] { half }, thick, false, 4);
                    }
                }
            }
        }
    }
}
