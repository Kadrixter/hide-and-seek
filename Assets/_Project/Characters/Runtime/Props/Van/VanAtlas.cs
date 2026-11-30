using System.Threading.Tasks;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Box-projected UV atlas of the old minibus and the textures baked into it (once, on a worker thread):
    /// <see cref="Paint"/> = sun-faded red paint, a grey primer front passenger door (from the scrapyard), grime
    /// rising from the sills, rust (sills, wheel arch lips, door and tailgate bottoms, hood lip, windscreen corners,
    /// roof rack feet) eaten through to holes in the worst places, rust tears running down, a keyed scratch, stone
    /// chips, bird droppings, peeling clear coat on the roof. <see cref="Glass"/> (for Hns/Glass: R = streaks and the
    /// crack, G = dirt film): dirty glass with the two wiper fans clean on the windscreen, a crack from the passenger
    /// corner, and "UMYJ MNIE" drawn in the dust of the rear window.
    /// Layout (u, v): right side v 0..0.25, left side 0.25..0.5 (u = z, v = y), top 0.5..0.75 (u = z, v = x),
    /// front u 0..0.5 / back u 0.5..1 at v 0.75..1 (u = x, v = y).
    /// </summary>
    internal static class VanAtlas
    {
        public const float Z0 = -2.65f, ZLen = 5.3f, YMax = 2.2f, XHalf = 1.1f;
        const int PaintSize = 2048, GlassSize = 2048;

        static Texture2D _paint, _glass;
        static Task<Color32[]> _paintJob, _glassJob;

        /// <summary>Starts the bake early (the lobby asks before the van is needed).</summary>
        public static void Prewarm()
        {
            if (_paintJob == null && _paint == null) _paintJob = Task.Run(() => BakePaint(PaintSize));
            if (_glassJob == null && _glass == null) _glassJob = Task.Run(() => BakeGlass(GlassSize));
        }

        public static Texture2D Paint
        {
            get
            {
                if (_paint != null) return _paint;
                Prewarm();
                _paint = Upload("VanPaint", _paintJob.Result, PaintSize);
                _paintJob = null;
                return _paint;
            }
        }

        public static Texture2D Glass
        {
            get
            {
                if (_glass != null) return _glass;
                Prewarm();
                _glass = Upload("VanGlass", _glassJob.Result, GlassSize);
                _glassJob = null;
                return _glass;
            }
        }

        static Texture2D Upload(string name, Color32[] px, int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, hideFlags = HideFlags.DontSave };
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Clamp;
            t.anisoLevel = 4;
            t.filterMode = FilterMode.Trilinear;
            t.Apply(true, true);
            return t;
        }

        // ================================================================ projection

        public static Vector2 Uv(Vector3 p, Vector3 f)
        {
            float ax = Mathf.Abs(f.x), ay = Mathf.Abs(f.y), az = Mathf.Abs(f.z);
            float u = Mathf.Clamp01((p.z - Z0) / ZLen);
            if (ax >= ay && ax >= az)
            {
                float v = Mathf.Clamp01(p.y / YMax) * 0.25f;
                return new Vector2(u, f.x > 0f ? v : 0.25f + v);
            }
            if (ay >= az) return new Vector2(u, 0.5f + Mathf.Clamp01((p.x + XHalf) / (2f * XHalf)) * 0.25f);
            float ux = Mathf.Clamp01((p.x + XHalf) / (2f * XHalf)) * 0.5f;
            return new Vector2(f.z > 0f ? ux : 0.5f + (1f - ux * 2f) * 0.5f, 0.75f + Mathf.Clamp01(p.y / YMax) * 0.25f);
        }

        // ================================================================ noise

        static float Hash(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        static float Value(float x, float y, int s)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, s), b = Hash(xi + 1, yi, s), c = Hash(xi, yi + 1, s), d = Hash(xi + 1, yi + 1, s);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        /// <summary>Fractal value noise 0..1 (frequency in cycles per metre).</summary>
        static float Fbm(float x, float y, float freq, int s, int oct = 4)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < oct; o++)
            {
                sum += Value(x * freq, y * freq, s + o * 31) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return sum / norm;
        }

        static float SS(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ================================================================ paint

        static readonly Color PaintRed = new Color(0.5f, 0.1f, 0.075f), FadedRed = new Color(0.66f, 0.3f, 0.25f);
        static readonly Color Primer = new Color(0.43f, 0.43f, 0.41f), RustDark = new Color(0.2f, 0.085f, 0.04f);
        static readonly Color RustOrange = new Color(0.5f, 0.21f, 0.07f), Hole = new Color(0.035f, 0.022f, 0.016f);
        static readonly Color Grime = new Color(0.16f, 0.13f, 0.1f);

        static Color32[] BakePaint(int n)
        {
            var px = new Color32[n * n];
            Parallel.For(0, n, row =>
            {
                float v = (row + 0.5f) / n;
                for (int col = 0; col < n; col++)
                {
                    float u = (col + 0.5f) / n;
                    px[row * n + col] = PaintAt(u, v);
                }
            });
            return px;
        }

        static Color32 PaintAt(float u, float v)
        {
            Color c;
            if (v < 0.5f)
            {
                bool right = v < 0.25f;
                float y = (right ? v : v - 0.25f) / 0.25f * YMax, z = Z0 + u * ZLen;
                c = Side(z, y, right);
            }
            else if (v < 0.75f) c = Top(Z0 + u * ZLen, (v - 0.5f) / 0.25f * 2f * XHalf - XHalf);
            else
            {
                float y = (v - 0.75f) / 0.25f * YMax;
                bool front = u < 0.5f;
                float x = front ? u * 2f * 2f * XHalf - XHalf : (1f - (u - 0.5f) * 2f) * 2f * XHalf - XHalf;
                c = front ? Front(x, y) : Back(x, y);
            }
            return (Color32)c;
        }

        /// <summary>Faded paint: chalky where the sun hits (higher up), blotchy oxidation.</summary>
        static Color Faded(Color baseC, float a, float b, float sun, int s)
        {
            float blot = Fbm(a, b, 1.6f, s);
            float fine = Fbm(a, b, 22f, s + 7, 3);
            Color c = Color.Lerp(baseC, baseC == Primer ? new Color(0.55f, 0.55f, 0.53f) : FadedRed, Mathf.Clamp01(sun * 0.75f + (blot - 0.45f) * 0.9f));
            c *= 0.9f + 0.2f * fine;
            return c;
        }

        static Color RustCol(float a, float b, int s)
        {
            float t = Fbm(a, b, 9f, s, 3), sp = Fbm(a, b, 60f, s + 3, 2);
            Color c = Color.Lerp(RustDark, RustOrange, SS(0.35f, 0.7f, t));
            return c * (0.75f + 0.5f * sp);
        }

        /// <summary>Paint with rust amount r (0..1): bubbled lighter rim, rust, holes past the worst.</summary>
        static Color ApplyRust(Color paint, float r, float a, float b, int s)
        {
            if (r <= 0.02f) return paint;
            Color rust = RustCol(a, b, s);
            float rim = SS(0.05f, 0.22f, r) * (1f - SS(0.25f, 0.4f, r));
            paint = Color.Lerp(paint, paint * 1.25f + new Color(0.05f, 0.04f, 0.03f), rim * 0.6f);
            Color c = Color.Lerp(paint, rust, SS(0.22f, 0.42f, r));
            float hole = SS(0.86f, 0.93f, r + (Fbm(a, b, 30f, s + 11, 2) - 0.5f) * 0.25f);
            return Color.Lerp(c, Hole, hole);
        }

        static float ArchRust(float z, float y)
        {
            float best = 0f;
            foreach (float ax in new[] { VanModel.AxleF, VanModel.AxleR })
            {
                float dz = z - ax, dy = y - VanModel.WheelR;
                float d = Mathf.Sqrt(dz * dz + dy * dy);
                float lip = VanModel.ArchR;
                if (dy < -0.05f) continue;
                best = Mathf.Max(best, SS(lip + 0.16f, lip + 0.005f, d) * SS(lip - 0.02f, lip + 0.01f, d));
            }
            return best;
        }

        static Color Side(float z, float y, bool right)
        {
            int s = right ? 11 : 57;
            bool primer = right && z < VanModel.ZDoorF - 0.01f && z > VanModel.ZDoorR + 0.01f && y > 0.32f;
            float sun = SS(0.9f, 2.0f, y);
            Color c = Faded(primer ? Primer : PaintRed, z, y, sun * (primer ? 0.4f : 1f), s);
            // a keyed scratch down the side (left), some scuffs on the right
            float key = Mathf.Abs(y - (1.0f + 0.03f * Mathf.Sin(z * 1.7f) + 0.012f * Mathf.Sin(z * 9f)));
            if (!right && z > -1.9f && z < 1.3f && key < 0.0035f) c = Color.Lerp(c, new Color(0.62f, 0.6f, 0.56f), 0.8f);
            if (right && Fbm(z, y, 3f, 91) > 0.68f && y > 0.6f && y < 1.05f) c = Color.Lerp(c, new Color(0.3f, 0.3f, 0.3f), 0.35f * Fbm(z, y, 40f, 92, 2));
            // grime from the road, thickest behind the wheels
            float grime = SS(0.95f, 0.3f, y) * 0.55f;
            foreach (float ax in new[] { VanModel.AxleF, VanModel.AxleR })
            {
                float behind = z - (ax - VanModel.ArchR);
                if (behind < 0f && behind > -0.9f) grime += 0.3f * SS(-0.9f, -0.1f, behind) * SS(0.9f, 0.4f, y);
            }
            grime *= 0.6f + 0.6f * Fbm(z, y, 4f, s + 2, 3);
            c = Color.Lerp(c, Grime, Mathf.Clamp01(grime));
            // rust: sills, arch lips, the bottoms of the doors, the sliding door rail, a dent at the rear corner
            float n = Fbm(z, y, 5f, s + 5) - 0.5f, nn = Fbm(z, y, 18f, s + 6, 3) - 0.5f;
            float r = SS(0.53f + n * 0.25f, 0.33f, y) * (0.75f + nn * 0.8f);
            r = Mathf.Max(r, ArchRust(z, y) * (0.85f + n * 1.2f));
            float rail = right ? SS(0.06f, 0.0f, Mathf.Abs(y - 1.08f)) * SS(-0.85f, -1.0f, z) * SS(-2.4f, -2.2f, z) * (0.5f + nn) : 0f;
            r = Mathf.Max(r, rail * 0.8f);
            foreach (float dz in new[] { VanModel.ZDoorR, VanModel.ZSlideR, VanModel.ZSlideF })
                r = Mathf.Max(r, SS(0.05f, 0.0f, Mathf.Abs(z - dz)) * SS(0.75f, 0.35f, y) * (0.6f + nn));
            if (!right) r = Mathf.Max(r, SS(0.3f, 0.0f, Vector2.Distance(new Vector2(z, y), new Vector2(-2.32f, 0.72f))) * (0.7f + n));
            // tears: rust running down from the worst spots
            float tear = Fbm(z * 6f, 0f, 9f, s + 8, 2) * SS(0.55f, 0.75f, Fbm(z, 0f, 1.2f, s + 9, 2));
            if (tear > 0.62f && y < 0.95f && y > 0.4f) r = Mathf.Max(r, (tear - 0.62f) * 2.4f * SS(0.95f, 0.5f, y));
            return ApplyRust(c, Mathf.Clamp01(r), z, y, s);
        }

        static Color Top(float z, float x)
        {
            bool hood = z > VanModel.ZCowl - 0.02f;
            float sun = 1f;
            Color c = Faded(PaintRed, z, x, sun, 23);
            // clear coat peeling on the roof: chalky white flakes with sharp edges
            float peel = Fbm(z, x, 1.3f, 41);
            if (!hood && peel > 0.6f) c = Color.Lerp(c, new Color(0.74f, 0.55f, 0.5f), SS(0.6f, 0.63f, peel) * 0.7f);
            // bird droppings and a few dead leaves in the corners
            if (Hash(Mathf.FloorToInt(z * 9f), Mathf.FloorToInt(x * 9f), 5) > 0.985f)
            {
                float cx = (Mathf.Floor(z * 9f) + 0.5f) / 9f, cy = (Mathf.Floor(x * 9f) + 0.5f) / 9f;
                float d = Vector2.Distance(new Vector2(z, x), new Vector2(cx, cy));
                c = Color.Lerp(c, new Color(0.86f, 0.85f, 0.8f), SS(0.035f, 0.012f, d + (Fbm(z, x, 80f, 6, 2) - 0.5f) * 0.02f));
            }
            float edge = Mathf.Abs(x) / 1.0f;
            c = Color.Lerp(c, Grime, SS(0.86f, 1.0f, edge) * 0.4f * Fbm(z, x, 6f, 43, 3));
            float r = 0f, nn = Fbm(z, x, 14f, 44, 3) - 0.5f;
            if (hood) r = SS(0.12f, 0.0f, VanModel.ZNose - z) * (0.6f + nn * 1.4f);                   // hood front lip
            r = Mathf.Max(r, SS(0.12f, 0.0f, Mathf.Abs(z - VanModel.ZCowl)) * SS(0.55f, 0.9f, Mathf.Abs(x)) * (0.7f + nn)); // windscreen corners
            foreach (float rz in new[] { 0.35f, -1.25f, -2.15f })                                      // roof rack feet
            foreach (float rx in new[] { -0.82f, 0.82f })
                r = Mathf.Max(r, SS(0.08f, 0.0f, Vector2.Distance(new Vector2(z, x), new Vector2(rz, rx))) * (0.8f + nn));
            if (hood)
            {
                // stone chips on the hood front
                float chip = Hash(Mathf.FloorToInt(z * 70f), Mathf.FloorToInt(x * 70f), 9);
                if (chip > 0.985f && z > VanModel.ZNose - 0.4f) c = Color.Lerp(c, RustDark, 0.8f);
            }
            return ApplyRust(c, Mathf.Clamp01(r), z, x, 23);
        }

        static Color Front(float x, float y)
        {
            Color c = Faded(PaintRed, x, y, 0.4f, 61);
            c = Color.Lerp(c, Grime, SS(0.8f, 0.3f, y) * 0.5f);
            float nn = Fbm(x, y, 14f, 62, 3) - 0.5f;
            float r = SS(0.45f, 0.3f, y) * (0.7f + nn);
            r = Mathf.Max(r, SS(0.1f, 0.0f, Mathf.Abs(y - 0.62f)) * SS(0.55f, 0.8f, Mathf.Abs(x)) * (0.8f + nn)); // under the lamps
            return ApplyRust(c, Mathf.Clamp01(r), x, y, 61);
        }

        static Color Back(float x, float y)
        {
            Color c = Faded(PaintRed, x, y, 0.5f, 71);
            c = Color.Lerp(c, Grime, SS(1.2f, 0.4f, y) * 0.6f * (0.6f + 0.6f * Fbm(x, y, 5f, 72, 3)));
            float nn = Fbm(x, y, 14f, 73, 3) - 0.5f;
            float r = SS(0.7f + nn * 0.15f, 0.48f, y) * (0.8f + nn);                                   // tailgate bottom
            foreach (float hx in new[] { -0.55f, 0.55f })                                               // under the hinges
                r = Mathf.Max(r, SS(0.04f, 0.0f, Mathf.Abs(x - hx)) * SS(1.95f, 1.6f, y) * SS(1.4f, 1.85f, y) * 0.9f);
            r = Mathf.Max(r, SS(0.09f, 0.0f, Mathf.Abs(y - 1.0f)) * SS(0.6f, 0.75f, Mathf.Abs(x)) * (0.6f + nn)); // lamp corners
            return ApplyRust(c, Mathf.Clamp01(r), x, y, 71);
        }

        // ================================================================ glass

        static Color32[] BakeGlass(int n)
        {
            var px = new Color32[n * n];
            Parallel.For(0, n, row =>
            {
                float v = (row + 0.5f) / n;
                for (int col = 0; col < n; col++)
                {
                    float u = (col + 0.5f) / n;
                    float streak, dirt;
                    GlassAt(u, v, out streak, out dirt);
                    px[row * n + col] = new Color32((byte)(Mathf.Clamp01(streak) * 255f), (byte)(Mathf.Clamp01(dirt) * 255f), 0, 255);
                }
            });
            return px;
        }

        static void GlassAt(float u, float v, out float streak, out float dirt)
        {
            float a, b;
            if (v < 0.5f)
            {
                float y = (v < 0.25f ? v : v - 0.25f) / 0.25f * YMax, z = Z0 + u * ZLen;
                a = z; b = y;
                dirt = 0.06f + 0.28f * SS(1.5f, 1.12f, y) * Fbm(z, y, 3f, 5, 3) + 0.08f * Fbm(z, y, 12f, 6, 3);
                streak = 0.16f * Fbm(z * 0.3f, y * 6f, 4f, 7, 3) * SS(1.9f, 1.2f, y);
                return;
            }
            if (v < 0.75f) { dirt = 0.3f; streak = 0f; return; }
            float yy = (v - 0.75f) / 0.25f * YMax;
            bool front = u < 0.5f;
            float x = front ? u * 2f * 2f * XHalf - XHalf : (1f - (u - 0.5f) * 2f) * 2f * XHalf - XHalf;
            a = x; b = yy;
            dirt = 0.1f + 0.22f * Fbm(x, yy, 3f, 8, 3) + 0.08f * Fbm(x, yy, 14f, 9, 2);
            streak = 0.12f * Fbm(x * 5f, yy * 0.4f, 4f, 10, 2);
            if (front)
            {
                // the two wiper fans are cleaner (but streaky along the arcs)
                foreach (float px in new[] { -0.55f, 0.15f })
                {
                    Vector2 d = new Vector2(x - px, yy - 1.13f);
                    float r = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (r > 0.12f && r < 0.66f && ang > 8f && ang < 172f)
                    {
                        dirt *= 0.25f;
                        streak += 0.18f * Mathf.Abs(Mathf.Sin(r * 140f)) * Fbm(r * 8f, ang * 0.1f, 2f, 12, 2);
                    }
                }
                // a long crack from the passenger corner, with two short branches
                streak = Mathf.Max(streak, Crack(x, yy));
            }
            else
            {
                dirt = Mathf.Max(dirt, 0.42f + 0.2f * Fbm(x, yy, 6f, 13, 2));
                if (Letters(x, yy)) dirt *= 0.15f;
            }
        }

        static float Crack(float x, float y)
        {
            float best = 0f;
            void Seg(Vector2 a, Vector2 b, float w)
            {
                Vector2 p = new Vector2(x, y), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Vector2.Distance(p, a + ab * t);
                best = Mathf.Max(best, SS(w, 0f, d));
            }
            Vector2[] main = { new(0.86f, 1.17f), new(0.7f, 1.28f), new(0.62f, 1.31f), new(0.43f, 1.45f), new(0.31f, 1.47f), new(0.12f, 1.6f) };
            for (int i = 0; i < main.Length - 1; i++) Seg(main[i], main[i + 1], 0.008f);
            Seg(new(0.62f, 1.31f), new(0.58f, 1.22f), 0.0035f);
            Seg(new(0.43f, 1.45f), new(0.5f, 1.56f), 0.004f);
            // the impact star where it began
            for (int k = 0; k < 6; k++)
            {
                float ang = k * 60f * Mathf.Deg2Rad + 0.3f;
                Seg(new(0.86f, 1.17f), new Vector2(0.86f, 1.17f) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.035f, 0.003f);
            }
            return best;
        }

        /// <summary>"UMYJ MNIE" written by a finger in the dust of the rear window (x seen from behind, so mirrored).</summary>
        static bool Letters(float x, float y)
        {
            // 5x7 glyph grid, finger strokes about 2.2 cm wide
            const float h = 0.16f, cw = h * 5f / 7f, gap = 0.04f;
            string text = "UMYJ MNIE";
            float total = text.Length * (cw + gap);
            float lx = x + total * 0.5f, ly = y - 1.42f; // read from behind the car (facing +z: +x is to the right)
            if (ly < 0f || ly > h || lx < 0f || lx > total) return false;
            int ci = Mathf.FloorToInt(lx / (cw + gap));
            float gx = (lx - ci * (cw + gap)) / cw, gy = ly / h;
            if (gx > 1f || ci >= text.Length) return false;
            return Glyph(text[ci], Mathf.FloorToInt(gx * 5f), 6 - Mathf.FloorToInt(gy * 7f));
        }

        static bool Glyph(char ch, int cx, int cy)
        {
            string[] g = ch switch
            {
                'U' => new[] { "X...X", "X...X", "X...X", "X...X", "X...X", "X...X", ".XXX." },
                'M' => new[] { "X...X", "XX.XX", "X.X.X", "X...X", "X...X", "X...X", "X...X" },
                'Y' => new[] { "X...X", "X...X", ".X.X.", "..X..", "..X..", "..X..", "..X.." },
                'J' => new[] { "..XXX", "...X.", "...X.", "...X.", "...X.", "X..X.", ".XX.." },
                'N' => new[] { "X...X", "XX..X", "X.X.X", "X..XX", "X...X", "X...X", "X...X" },
                'I' => new[] { ".XXX.", "..X..", "..X..", "..X..", "..X..", "..X..", ".XXX." },
                'E' => new[] { "XXXXX", "X....", "X....", "XXXX.", "X....", "X....", "XXXXX" },
                _ => null,
            };
            if (g == null || cy < 0 || cy > 6 || cx < 0 || cx > 4) return false;
            return g[cy][cx] == 'X';
        }
    }
}
