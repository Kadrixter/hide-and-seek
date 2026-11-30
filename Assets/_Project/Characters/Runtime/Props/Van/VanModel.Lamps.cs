using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The lamps and the grille of the minibus, all in depth: the nose has real openings - the rectangular headlamps
    /// sit in them (a chrome parabolic reflector, an H4 bulb with its cap, a fluted glass lens in a black bezel with an
    /// aiming screw), the grille is a recess with angled slats (one pushed in), the radiator behind and a blank
    /// badge; amber corner indicators with ribbed lenses, side markers, round fog lamps in the bumper (the right one
    /// has lost its glass), tall tail lamp clusters with faceted lenses in three chambers (the left one patched with
    /// red tape), the plate lamp, round red reflectors, and a faded wakaba leaf sticker on the tailgate. Also the lamp
    /// glow sheets (separate meshes with their own unlit material so each van switches its own lamps).
    /// </summary>
    public static partial class VanModel
    {
        public const float HeadLampX = 0.67f, HeadLampY = 0.74f;
        public static readonly Vector2 HeadLampHalf = new Vector2(0.185f, 0.105f);
        const float TailX = 0.885f, TailY = 0.86f;

        /// <summary>Holes in the flat nose (x0, x1, y0, y1): the grille and both headlamps.</summary>
        static readonly Vector4[] FrontOpenings =
        {
            new(-0.42f, 0.42f, 0.62f, 0.86f),
            new(-HeadLampX - 0.195f, -HeadLampX + 0.195f, HeadLampY - 0.11f, HeadLampY + 0.11f),
            new(HeadLampX - 0.195f, HeadLampX + 0.195f, HeadLampY - 0.11f, HeadLampY + 0.11f),
        };

        static void AddLamps(VanMesh m)
        {
            Grille(m);
            for (int s = -1; s <= 1; s += 2)
            {
                HeadLamp(m, s);
                Indicator(m, s);
                SideMarker(m, s);
                FogLamp(m, s);
                TailLamp(m, s);
                m.Cyl(new Vector3(s * 0.8f, 0.43f, BumperR - 0.004f), new Vector3(s * 0.8f, 0.43f, BumperR - 0.012f), 0.03f, MTail, 14);   // reflectors
                m.Cyl(new Vector3(s * 0.8f, 0.43f, BumperR - 0.012f), new Vector3(s * 0.8f, 0.43f, BumperR - 0.014f), 0.022f, MRed, 14, false);
            }
            // plate lamp over the rear plate
            m.RoundSlab(new Vector3(0f, 0.8f, ZR - 0.022f), new Vector3(0.15f, 0.035f, 0.044f), Quaternion.identity, 0.01f, MTrim, 3);
            m.Box(new Vector3(0f, 0.781f, ZR - 0.025f), new Vector3(0.11f, 0.004f, 0.026f), Quaternion.identity, MLens, 0.2f);
            Wakaba(m, new Vector3(-0.62f, 0.93f, ZR - 0.0025f));
        }

        /// <summary>The four inner walls of an opening in the nose and its back plate.</summary>
        static void Recess(VanMesh m, Vector4 o, float depth, int walls, int back)
        {
            float z0 = ZF, z1 = ZF - depth;
            Vector3 A(float x, float y, float z) => new Vector3(x, y, z);
            m.FlatQuadAuto(A(o.x, o.z, z0), A(o.y, o.z, z0), A(o.y, o.z, z1), A(o.x, o.z, z1), Vector3.up, walls);
            m.FlatQuadAuto(A(o.x, o.w, z0), A(o.y, o.w, z0), A(o.y, o.w, z1), A(o.x, o.w, z1), Vector3.down, walls);
            m.FlatQuadAuto(A(o.x, o.z, z0), A(o.x, o.w, z0), A(o.x, o.w, z1), A(o.x, o.z, z1), Vector3.right, walls);
            m.FlatQuadAuto(A(o.y, o.z, z0), A(o.y, o.w, z0), A(o.y, o.w, z1), A(o.y, o.z, z1), Vector3.left, walls);
            if (back >= 0) m.FlatQuadAuto(A(o.x, o.z, z1), A(o.y, o.z, z1), A(o.y, o.w, z1), A(o.x, o.w, z1), Vector3.forward, back);
        }

        /// <summary>A frame of four slabs round a rectangle (centre c, half size h, bar width w, depth d) facing +Z.</summary>
        static void Frame(VanMesh m, Vector3 c, Vector2 h, float w, float d, int slot)
        {
            m.Box(c + new Vector3(0f, h.y + w * 0.5f, 0f), new Vector3(h.x * 2f + w * 2f, w, d), Quaternion.identity, slot, 0.5f);
            m.Box(c - new Vector3(0f, h.y + w * 0.5f, 0f), new Vector3(h.x * 2f + w * 2f, w, d), Quaternion.identity, slot, 0.5f);
            m.Box(c + new Vector3(h.x + w * 0.5f, 0f, 0f), new Vector3(w, h.y * 2f, d), Quaternion.identity, slot, 0.5f);
            m.Box(c - new Vector3(h.x + w * 0.5f, 0f, 0f), new Vector3(w, h.y * 2f, d), Quaternion.identity, slot, 0.5f);
        }

        // ---------------------------------------------------------------- front

        static void Grille(VanMesh m)
        {
            var o = FrontOpenings[0];
            Recess(m, o, 0.1f, MTrim, MInk);
            Frame(m, new Vector3(0f, 0.74f, ZF + 0.006f), new Vector2(0.42f, 0.12f), 0.022f, 0.02f, MTrim);
            // the radiator behind: a dark core with fins, the top tank
            m.Box(new Vector3(0f, 0.74f, ZF - 0.085f), new Vector3(0.8f, 0.22f, 0.02f), Quaternion.identity, MDark, 0.2f);
            for (float x = -0.38f; x <= 0.381f; x += 0.019f) m.Box(new Vector3(x, 0.74f, ZF - 0.074f), new Vector3(0.003f, 0.21f, 0.004f), Quaternion.identity, MUnder, 0.1f);
            m.Box(new Vector3(0f, 0.85f, ZF - 0.08f), new Vector3(0.78f, 0.02f, 0.03f), Quaternion.identity, MInk, 0.3f);
            // slats (the second from the top pushed in by something), a centre bar with the blank badge
            for (int k = 0; k < 5; k++)
            {
                bool bent = k == 3;
                var rot = Quaternion.Euler(-14f + (bent ? 18f : 0f), 0f, bent ? 3f : 0f);
                m.Box(new Vector3(bent ? 0.2f : 0f, 0.645f + k * 0.047f, ZF - (bent ? 0.028f : 0.012f)), new Vector3(bent ? 0.4f : 0.82f, 0.02f, 0.016f), rot, MTrim, 0.5f);
                if (bent) m.Box(new Vector3(-0.2f, 0.645f + k * 0.047f, ZF - 0.012f), new Vector3(0.42f, 0.02f, 0.016f), Quaternion.Euler(-14f, 0f, 0f), MTrim, 0.5f);
            }
            m.Box(new Vector3(0f, 0.74f, ZF - 0.006f), new Vector3(0.05f, 0.235f, 0.02f), Quaternion.identity, MTrim, 0.5f);
            m.Cyl(new Vector3(0f, 0.74f, ZF + 0.004f), new Vector3(0f, 0.74f, ZF + 0.02f), 0.052f, MChrome, 20);
            m.Cyl(new Vector3(0f, 0.74f, ZF + 0.02f), new Vector3(0f, 0.74f, ZF + 0.024f), 0.041f, MInk, 20);
        }

        /// <summary>Depth of the rectangular reflector at (u, v) in -1..1 (0 at the rim, deepest in the middle).</summary>
        static float BowlDepth(float u, float v)
        {
            float r = Mathf.Pow(Mathf.Pow(Mathf.Abs(u), 4f) + Mathf.Pow(Mathf.Abs(v), 4f), 0.25f);
            return 0.072f * (1f - Mathf.Min(1f, r * r));
        }

        static Vector3 BowlPoint(float s, float u, float v, float lift) =>
            new Vector3(s * HeadLampX + u * HeadLampHalf.x, HeadLampY + v * HeadLampHalf.y, ZF - 0.004f - BowlDepth(u, v) + lift);

        /// <summary>The reflector as a grid (also the glow sheet, lifted off it).</summary>
        static void Bowl(VanMesh m, float s, float lift, int slot)
        {
            const int nu = 14, nv = 9;
            for (int j = 0; j < nv; j++)
            for (int i = 0; i < nu; i++)
            {
                float u0 = -1f + 2f * i / nu, u1 = -1f + 2f * (i + 1) / nu, v0 = -1f + 2f * j / nv, v1 = -1f + 2f * (j + 1) / nv;
                Vector3 a = BowlPoint(s, u0, v0, lift), b = BowlPoint(s, u1, v0, lift), c = BowlPoint(s, u1, v1, lift), d = BowlPoint(s, u0, v1, lift);
                Vector3 N(float u, float v)
                {
                    const float e = 0.02f;
                    Vector3 du = BowlPoint(s, u + e, v, 0f) - BowlPoint(s, u - e, v, 0f), dv = BowlPoint(s, u, v + e, 0f) - BowlPoint(s, u, v - e, 0f);
                    Vector3 n = Vector3.Cross(dv, du).normalized;
                    return n.z < 0f ? -n : n;
                }
                m.FaceHint = Vector3.forward;
                Vector3 f = Vector3.Cross(b - a, d - a);
                if (f.z > 0f) m.Quad(a, b, c, d, N(u0, v0), N(u1, v0), N(u1, v1), N(u0, v1), slot);
                else m.Quad(a, d, c, b, N(u0, v0), N(u0, v1), N(u1, v1), N(u1, v0), slot);
                m.FaceHint = null;
            }
        }

        static void HeadLamp(VanMesh m, int s)
        {
            Vector3 c = new Vector3(s * HeadLampX, HeadLampY, ZF);
            Recess(m, FrontOpenings[s < 0 ? 1 : 2], 0.016f, MTrim, -1);
            Bowl(m, s, 0f, MReflector);
            // H4 bulb pointing out of the bowl, its cap shading the tip; the socket boot behind
            Vector3 b0 = c + new Vector3(0f, 0f, -0.074f), b1 = c + new Vector3(0f, 0f, -0.036f);
            m.Cyl(b0, b0 + new Vector3(0f, 0f, 0.01f), 0.016f, MDark, 12);
            m.Cyl(b0 + new Vector3(0f, 0f, 0.01f), b1, 0.0105f, MLens, 12, true, 0.008f);
            m.Cyl(b1 - new Vector3(0f, 0f, 0.004f), b1 + new Vector3(0f, 0f, 0.004f), 0.0095f, MChrome, 12);
            // the lens: slightly domed glass in front of it (both faces map to the lens prisms of the glass atlas)
            const int lu = 8, lv = 5;
            Vector3 L(int i, int j)
            {
                float u = -1f + 2f * i / lu, v = -1f + 2f * j / lv;
                return c + new Vector3(u * (HeadLampHalf.x + 0.008f), v * (HeadLampHalf.y + 0.006f), 0.004f + 0.007f * (1f - u * u) * (1f - v * v));
            }
            m.FaceHint = Vector3.forward;
            for (int j = 0; j < lv; j++)
            for (int i = 0; i < lu; i++)
            {
                Vector3 a = L(i, j), b = L(i + 1, j), cc = L(i + 1, j + 1), d = L(i, j + 1);
                Vector3 n = Vector3.Cross(b - a, d - a).normalized;
                if (n.z < 0f) n = -n;
                m.Quad(a, b, cc, d, n, n, n, n, MGlass);
                m.Quad(a, d, cc, b, -n, -n, -n, -n, MGlass);
            }
            m.FaceHint = null;
            // black bezel with a thin chrome lip, an aiming screw in the top outer corner
            Frame(m, c + new Vector3(0f, 0f, 0.008f), HeadLampHalf + new Vector2(0.01f, 0.006f), 0.018f, 0.016f, MTrim);
            Frame(m, c + new Vector3(0f, 0f, 0.0125f), HeadLampHalf + new Vector2(0.004f, 0.002f), 0.005f, 0.012f, MChrome);
            Vector3 sc = c + new Vector3(s * (HeadLampHalf.x + 0.019f), HeadLampHalf.y + 0.015f, 0.016f);
            m.Cyl(sc, sc + new Vector3(0f, 0f, 0.006f), 0.007f, MChrome, 8);
            m.Box(sc + new Vector3(0f, 0f, 0.0065f), new Vector3(0.009f, 0.0018f, 0.001f), Quaternion.Euler(0f, 0f, 30f), MInk, 0.1f);
        }

        static void Indicator(VanMesh m, int s)
        {
            Vector3 c = new Vector3(s * 0.905f, HeadLampY, ZF - 0.02f);
            var rot = Quaternion.Euler(0f, s * 30f, 0f);
            m.Box(c - rot * new Vector3(0f, 0f, 0.01f), new Vector3(0.1f, 0.23f, 0.06f), rot, MTrim, 0.4f);
            m.Box(c + rot * new Vector3(0f, 0f, 0.022f), new Vector3(0.084f, 0.208f, 0.012f), rot, MReflector, 0.3f);
            m.RoundSlab(c + rot * new Vector3(0f, 0f, 0.032f), new Vector3(0.088f, 0.212f, 0.014f), rot, 0.008f, MAmber, 3);
            for (int k = -4; k <= 4; k++)
                m.Box(c + rot * new Vector3(0f, k * 0.022f, 0.04f), new Vector3(0.08f, 0.004f, 0.004f), rot, MAmber, 0.6f);
        }

        static void SideMarker(VanMesh m, int s)
        {
            float z = 2.18f, w = W(z);
            m.RoundSlab(new Vector3(s * (w + 0.003f), 0.66f, z), new Vector3(0.07f, 0.03f, 0.012f), Quaternion.Euler(0f, 90f, 0f), 0.006f, MTrim, 3);
            m.RoundSlab(new Vector3(s * (w + 0.008f), 0.66f, z), new Vector3(0.06f, 0.022f, 0.008f), Quaternion.Euler(0f, 90f, 0f), 0.005f, MAmber, 3);
        }

        static void FogLamp(VanMesh m, int s)
        {
            Vector3 c = new Vector3(s * 0.66f, 0.37f, BumperF);
            m.Cyl(c + new Vector3(0f, 0f, -0.01f), c + new Vector3(0f, 0f, 0.012f), 0.064f, MTrim, 22);
            m.Cyl(c + new Vector3(0f, 0f, 0.012f), c + new Vector3(0f, 0f, 0.0135f), 0.054f, MReflector, 22);
            m.Cyl(c + new Vector3(0f, 0f, 0.0135f), c + new Vector3(0f, 0f, 0.016f), 0.02f, MChrome, 14);
            m.Cyl(c + new Vector3(0f, 0f, 0.016f), c + new Vector3(0f, 0f, 0.0175f), 0.007f, MLens, 8);
            m.Cyl(c + new Vector3(0f, 0f, 0.012f), c + new Vector3(0f, 0f, 0.02f), 0.066f, MChrome, 22, false, 0.06f);
            if (s < 0)
            {
                m.Cyl(c + new Vector3(0f, 0f, 0.018f), c + new Vector3(0f, 0f, 0.021f), 0.058f, MLens, 22);
                for (int k = -3; k <= 3; k++)
                    m.Box(c + new Vector3(k * 0.014f, 0f, 0.0215f), new Vector3(0.003f, 0.1f * Mathf.Sqrt(1f - k * k / 16f), 0.002f), Quaternion.identity, MLens, 0.5f);
            }
            else
            {
                // the glass is gone: a few shards left in the rim
                for (int k = 0; k < 4; k++)
                {
                    float a = (k * 83f + 20f) * Mathf.Deg2Rad;
                    Vector3 rim = c + new Vector3(Mathf.Cos(a) * 0.052f, Mathf.Sin(a) * 0.052f, 0.018f);
                    m.Box(rim - new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.008f, new Vector3(0.018f, 0.012f, 0.002f), Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + 90f), MLens, 0.2f);
                }
            }
        }

        // ---------------------------------------------------------------- rear

        static void TailLamp(VanMesh m, int s)
        {
            float x = s * TailX, z = ZR;
            m.RoundSlab(new Vector3(x, TailY, z - 0.0175f), new Vector3(0.135f, 0.52f, 0.035f), Quaternion.identity, 0.012f, MTrim, 3);
            Frame(m, new Vector3(x, TailY, z - 0.037f), new Vector2(0.058f, 0.247f), 0.006f, 0.006f, MChrome);
            // three chambers: amber (top), red, white (reverse); the lens is a field of small tilted facets on a coloured base
            void Chamber(float y0, float y1, int slot)
            {
                m.Box(new Vector3(x, (y0 + y1) * 0.5f, z - 0.036f), new Vector3(0.112f, y1 - y0, 0.004f), Quaternion.identity, slot, 0.2f);
                const float t = 0.0124f;
                int cols = 9, rows = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / t));
                float ty = (y1 - y0) / rows;
                for (int r = 0; r < rows; r++)
                for (int k = 0; k < cols; k++)
                {
                    var tilt = Quaternion.Euler(((r + k) % 2 == 0 ? 5f : -5f), ((r * 3 + k) % 3 - 1) * 5f, 0f);
                    Vector3 p = new Vector3(x - 0.0555f + (k + 0.5f) * 0.01233f, y0 + (r + 0.5f) * ty, z - 0.0392f);
                    m.Box(p, new Vector3(0.0118f, ty - 0.0008f, 0.0024f), tilt, slot, 0.7f);
                }
            }
            Chamber(0.98f, 1.106f, MAmber);
            Chamber(0.71f, 0.97f, MTail);
            Chamber(0.614f, 0.70f, MLens);
            foreach (float y in new[] { 0.975f, 0.705f })
                m.Box(new Vector3(x, y, z - 0.04f), new Vector3(0.114f, 0.009f, 0.01f), Quaternion.identity, MTrim, 0.4f);
            if (s < 0)
            {
                // the cracked red lens patched with red tape, the crack showing as a dark line
                m.Box(new Vector3(x + 0.005f, 0.86f, z - 0.0455f), new Vector3(0.122f, 0.036f, 0.002f), Quaternion.Euler(0f, 0f, 24f), MRedTape, 0.1f);
                m.Box(new Vector3(x - 0.01f, 0.79f, z - 0.0458f), new Vector3(0.112f, 0.03f, 0.002f), Quaternion.Euler(0f, 0f, -14f), MRedTape, 0.1f);
                m.Box(new Vector3(x + 0.02f, 0.93f, z - 0.0447f), new Vector3(0.002f, 0.06f, 0.002f), Quaternion.Euler(0f, 0f, 30f), MInk, 0.1f);
            }
        }

        /// <summary>The Japanese beginner driver's leaf (yellow / green chevron), sun-bleached, on the tailgate.</summary>
        static void Wakaba(VanMesh m, Vector3 c)
        {
            const float w = 0.045f, top = 0.05f, notch = 0.022f, tip = -0.055f, side = -0.012f;
            m.FlatQuadAuto(c + new Vector3(-w, top, 0f), c + new Vector3(0f, notch, 0f), c + new Vector3(0f, tip, 0f), c + new Vector3(-w, side, 0f), Vector3.back, MGreen);
            m.FlatQuadAuto(c + new Vector3(0f, notch, 0f), c + new Vector3(w, top, 0f), c + new Vector3(w, side, 0f), c + new Vector3(0f, tip, 0f), Vector3.back, MFoam);
        }

        // ---------------------------------------------------------------- glow sheets

        /// <summary>White vertex colours with alpha from <paramref name="alpha"/>(vertex) - the glow material multiplies them.</summary>
        static void Shade(Mesh mesh, System.Func<Vector3, float> alpha)
        {
            var v = mesh.vertices;
            var c = new Color[v.Length];
            for (int i = 0; i < v.Length; i++) c[i] = new Color(1f, 1f, 1f, alpha(v[i]));
            mesh.colors = c;
            mesh.UploadMeshData(false);
        }

        static void BuildGlows(VanLoft L, out Mesh head, out Mesh tail, out Mesh brake, out Mesh dome, out Mesh dash)
        {
            var h = new VanMesh(1);
            for (int s = -1; s <= 1; s += 2) Bowl(h, s, 0.0025f, 0);
            head = h.ToMesh("Van_GlowHead");
            // hot round the bulb, fading towards the reflector's rim (vertex alpha times the material colour)
            Shade(head, v =>
            {
                float u = (Mathf.Abs(v.x) - HeadLampX) / HeadLampHalf.x, w = (v.y - HeadLampY) / HeadLampHalf.y;
                return Mathf.Lerp(1f, 0.32f, Mathf.Clamp01(Mathf.Sqrt(u * u * 0.8f + w * w) / 1.15f));
            });
            Mesh Tail(float dz, string name)
            {
                var t = new VanMesh(1);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = new Vector3(s * TailX, 0.84f, ZR - 0.0435f - dz);
                    t.FlatQuadAuto(c + new Vector3(-0.054f, -0.128f, 0f), c + new Vector3(0.054f, -0.128f, 0f), c + new Vector3(0.054f, 0.128f, 0f), c + new Vector3(-0.054f, 0.128f, 0f), Vector3.back, 0);
                }
                return t.ToMesh(name);
            }
            tail = Tail(0f, "Van_GlowTail");
            brake = Tail(0.0006f, "Van_GlowBrake");
            foreach (var t in new[] { tail, brake }) Shade(t, v => Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(Mathf.Abs(v.y - 0.84f) / 0.128f)));
            var d = new VanMesh(1);
            Vector3 dc = new Vector3(0f, YRoof(-0.45f) - 0.0835f, -0.45f);
            d.FlatQuadAuto(dc + new Vector3(-0.095f, 0f, -0.05f), dc + new Vector3(0.095f, 0f, -0.05f), dc + new Vector3(0.095f, 0f, 0.05f), dc + new Vector3(-0.095f, 0f, 0.05f), Vector3.down, 0);
            dome = d.ToMesh("Van_GlowDome");
            var g = new VanMesh(1);
            Vector3 gc = new Vector3(-SeatX, 1.13f, 1.33f);
            g.FlatQuadAuto(gc + new Vector3(-0.2f, -0.07f, 0.083f), gc + new Vector3(0.2f, -0.07f, 0.083f), gc + new Vector3(0.2f, 0.07f, 0.113f), gc + new Vector3(-0.2f, 0.07f, 0.113f), new Vector3(0f, 0.2f, -1f), 0);
            dash = g.ToMesh("Van_GlowDash");
        }
    }
}
