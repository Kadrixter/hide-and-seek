using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Small textures of the minibus drawn in code: the PL number plate (white, the blue EU band, "WPI 73K2"), the
    /// nineties seat fabric (dark blue-grey weave with coloured flecks), ribbed rubber for the floor, the stained
    /// headliner, and the gauge cluster (speedometer, rev counter, fuel / temperature, warning lamps).
    /// </summary>
    internal static class VanArt
    {
        static Texture2D _plate, _fabric, _ribs, _stains, _gauges;

        public static Texture2D Plate => _plate != null ? _plate : _plate = MakePlate();
        public static Texture2D Fabric => _fabric != null ? _fabric : _fabric = MakeFabric();
        public static Texture2D Ribs => _ribs != null ? _ribs : _ribs = MakeRibs();
        public static Texture2D Stains => _stains != null ? _stains : _stains = MakeStains();
        public static Texture2D Gauges => _gauges != null ? _gauges : _gauges = MakeGauges();

        static Texture2D New(string name, int w, int h, bool repeat)
        {
            return new Texture2D(w, h, TextureFormat.RGBA32, true)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                anisoLevel = 4,
                filterMode = FilterMode.Trilinear,
            };
        }

        static float H(int x, int y, int s)
        {
            unchecked
            {
                uint h = (uint)(x * 73856093 ^ y * 19349663 ^ s * 83492791);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // ---------------------------------------------------------------- plate

        static readonly System.Collections.Generic.Dictionary<char, string[]> Font = new()
        {
            ['W'] = new[] { "X...X", "X...X", "X...X", "X.X.X", "X.X.X", "XX.XX", "X...X" },
            ['P'] = new[] { "XXXX.", "X...X", "X...X", "XXXX.", "X....", "X....", "X...." },
            ['I'] = new[] { ".XXX.", "..X..", "..X..", "..X..", "..X..", "..X..", ".XXX." },
            ['L'] = new[] { "X....", "X....", "X....", "X....", "X....", "X....", "XXXXX" },
            ['K'] = new[] { "X...X", "X..X.", "X.X..", "XX...", "X.X..", "X..X.", "X...X" },
            ['2'] = new[] { ".XXX.", "X...X", "....X", "...X.", "..X..", ".X...", "XXXXX" },
            ['3'] = new[] { "XXXX.", "....X", "....X", ".XXX.", "....X", "....X", "XXXX." },
            ['7'] = new[] { "XXXXX", "....X", "...X.", "..X..", ".X...", ".X...", ".X..." },
        };

        static void Text(Color32[] px, int w, string text, int x0, int y0, int cell, int gap, Color32 c)
        {
            int x = x0;
            foreach (char ch in text)
            {
                if (ch == ' ') { x += cell * 3; continue; }
                if (!Font.TryGetValue(ch, out var g)) { x += cell * 5 + gap; continue; }
                for (int gy = 0; gy < 7; gy++)
                for (int gx = 0; gx < 5; gx++)
                {
                    if (g[gy][gx] != 'X') continue;
                    int cellH = cell * 3 / 2;
                    for (int yy = 0; yy < cellH; yy++)
                    for (int xx = 0; xx < cell; xx++)
                    {
                        int px0 = x + gx * cell + xx, py0 = y0 + (6 - gy) * cellH + yy;
                        if (px0 >= 0 && px0 < w && py0 >= 0 && py0 * w + px0 < px.Length) px[py0 * w + px0] = c;
                    }
                }
                x += cell * 5 + gap;
            }
        }

        static Texture2D MakePlate()
        {
            const int w = 512, h = 112;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = 0.8f + 0.12f * H(x / 6, y / 6, 3) + 0.06f * H(x, y, 4);
                bool border = x < 5 || x >= w - 5 || y < 5 || y >= h - 5;
                Color c = border ? new Color(0.08f, 0.08f, 0.08f) : x < 56 ? new Color(0.05f, 0.2f, 0.62f) : new Color(0.93f, 0.92f, 0.88f) * d;
                // grime from the road at the bottom
                c = Color.Lerp(c, new Color(0.22f, 0.18f, 0.13f), Mathf.Clamp01((30 - y) / 40f) * 0.5f * H(x / 9, y / 4, 5));
                px[y * w + x] = c;
            }
            // EU stars ring and "PL"
            for (int k = 0; k < 12; k++)
            {
                float a = k * Mathf.PI / 6f;
                int cx = 28 + (int)(Mathf.Cos(a) * 15f), cy = 78 + (int)(Mathf.Sin(a) * 15f);
                for (int yy = -2; yy <= 2; yy++) for (int xx = -2; xx <= 2; xx++) px[(cy + yy) * w + cx + xx] = new Color32(240, 210, 40, 255);
            }
            Text(px, w, "PL", 10, 14, 4, 4, new Color32(245, 245, 245, 255));
            Text(px, w, "WPI 73K2", 76, 14, 8, 9, new Color32(16, 16, 16, 255));
            var t = New("VanPlate", w, h, false);
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ---------------------------------------------------------------- fabric, rubber, headliner

        static Texture2D MakeFabric()
        {
            const int n = 128;
            var px = new Color32[n * n];
            Color[] flecks = { new(0.75f, 0.25f, 0.55f), new(0.2f, 0.65f, 0.7f), new(0.85f, 0.75f, 0.3f) };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool weave = ((x + y) & 3) < 2 ^ ((x - y) & 7) < 3;
                Color c = new Color(0.13f, 0.14f, 0.19f) * (weave ? 1.08f : 0.88f) * (0.9f + 0.2f * H(x, y, 1));
                float f = H(x / 3, y / 2, 2);
                if (f > 0.955f) c = Color.Lerp(c, flecks[(int)(H(x / 3, y / 2, 9) * 2.99f)], 0.7f);
                px[y * n + x] = c;
            }
            var t = New("VanFabric", n, n, true);
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D MakeRibs()
        {
            const int n = 64;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float rib = Mathf.Abs(Mathf.Sin(x * Mathf.PI * 4f / n));
                Color c = Color.white * (0.55f + 0.45f * rib) * (0.9f + 0.15f * H(x, y, 6));
                c.a = 1f;
                px[y * n + x] = c;
            }
            var t = New("VanRibs", n, n, true);
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        static Texture2D MakeStains()
        {
            const int n = 256;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = 0f, amp = 0.5f;
                for (int o = 0; o < 4; o++)
                {
                    int s = 8 << o;
                    float fx = x * s / (float)n, fy = y * s / (float)n;
                    int ix = (int)fx, iy = (int)fy;
                    float tx = fx - ix, ty = fy - iy;
                    float a = Mathf.Lerp(H(ix, iy, o), H(ix + 1, iy, o), tx), b = Mathf.Lerp(H(ix, iy + 1, o), H(ix + 1, iy + 1, o), tx);
                    v += Mathf.Lerp(a, b, ty) * amp;
                    amp *= 0.5f;
                }
                float ring = Mathf.Abs(v - 0.62f) < 0.012f ? 0.55f : 0f;             // tide marks of an old leak
                Color c = Color.white * (0.95f + 0.08f * H(x, y, 7));
                c = Color.Lerp(c, new Color(0.72f, 0.6f, 0.38f), Mathf.Clamp01((v - 0.55f) * 3f) * 0.6f + ring);
                c.a = 1f;
                px[y * n + x] = c;
            }
            var t = New("VanStains", n, n, true);
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ---------------------------------------------------------------- gauges

        static Texture2D MakeGauges()
        {
            const int w = 512, h = 192;
            var px = new Color32[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(10, 10, 12, 255);
            void Dial(int cx, int cy, int r, int ticks, float from, float to, float needle)
            {
                for (int y = cy - r - 2; y <= cy + r + 2; y++)
                for (int x = cx - r - 2; x <= cx + r + 2; x++)
                {
                    if (x < 0 || x >= w || y < 0 || y >= h) continue;
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (Mathf.Abs(d - r) < 1.6f) px[y * w + x] = new Color32(150, 150, 150, 255);
                    float a = Mathf.Atan2(y - cy, x - cx) * Mathf.Rad2Deg;
                    for (int k = 0; k <= ticks; k++)
                    {
                        float ta = Mathf.Lerp(from, to, k / (float)ticks);
                        float da = Mathf.DeltaAngle(a, ta);
                        bool major = k % 2 == 0;
                        if (Mathf.Abs(da) < (major ? 1.6f : 0.9f) && d > r * (major ? 0.72f : 0.8f) && d < r * 0.93f) px[y * w + x] = new Color32(235, 235, 230, 255);
                    }
                    float na = Mathf.Lerp(from, to, needle);
                    if (Mathf.Abs(Mathf.DeltaAngle(a, na)) < 2.2f * (r * 0.3f / Mathf.Max(d, 1f)) + 0.6f && d < r * 0.85f) px[y * w + x] = new Color32(255, 120, 20, 255);
                    if (d < r * 0.09f) px[y * w + x] = new Color32(40, 40, 40, 255);
                }
            }
            Dial(140, 96, 80, 14, 220f, -40f, 0f);        // speedometer
            Dial(330, 96, 64, 8, 220f, -40f, 0.12f);      // rev counter
            Dial(455, 120, 34, 4, 180f, 0f, 0.18f);       // fuel (low)
            Dial(455, 46, 30, 4, 180f, 0f, 0.5f);         // temperature
            // warning lamps (dark) along the bottom
            for (int k = 0; k < 5; k++)
                for (int y = 8; y < 18; y++) for (int x = 240 + k * 22; x < 254 + k * 22; x++) px[y * w + x] = new Color32((byte)(k == 1 ? 90 : 30), (byte)(k == 3 ? 70 : 25), 20, 255);
            var t = New("VanGauges", w, h, false);
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }
    }
}
