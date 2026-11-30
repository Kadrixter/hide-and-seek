using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Small textures of the minibus drawn in code: the made-up number plate ("NO BRAKES"), the nineties seat
    /// moquette (dark blue-grey with coloured squiggles), ribbed rubber for the floor, the stained headliner, and the
    /// gauge cluster (speedometer, rev counter, fuel / temperature, warning lamps).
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

        /// <summary>
        /// A made-up plate from nowhere in particular: "NO BRAKES" in embossed navy capitals on sun-yellowed white
        /// with a faded blue band, "STATE OF DECAY" across the top in red, "SINCE 1991" under it, a peeling
        /// registration sticker, rusty bolt holes, grime and a bent corner.
        /// </summary>
        static Texture2D MakePlate()
        {
            const int w = 1024, h = 512;
            var main = new VanStrokes.Field(0f, 0f, w, h, 1f);
            main.Draw(VanStrokes.Layout("NO BRAKES", new Vector2(96f, 150f), 170f, 0.62f, 0.14f, 24f, 0f, 0));
            var small = new VanStrokes.Field(0f, 0f, w, h, 1f);
            small.Draw(VanStrokes.Layout("STATE OF DECAY", new Vector2(260f, 418f), 50f, 0.78f, 0.24f, 8f, 0f, 0));
            small.Draw(VanStrokes.Layout("SINCE 1991", new Vector2(344f, 62f), 46f, 0.78f, 0.24f, 7.5f, 0f, 0));
            var px = new Color32[w * h];
            var navy = new Color(0.08f, 0.12f, 0.3f);
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float d = 0.86f + 0.08f * H(x / 10, y / 10, 3) + 0.04f * H(x, y, 4);
                Color c = new Color(0.93f, 0.91f, 0.82f) * d;
                // a faded sky band behind the top lettering, a thin line over the bottom one
                c = Color.Lerp(c, new Color(0.55f, 0.68f, 0.82f), Mathf.Clamp01((y - 380f) / 60f) * 0.55f);
                if (y > 112 && y < 118) c = Color.Lerp(c, navy, 0.6f);
                // embossed rim
                float edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                if (edge < 22f && edge > 12f) c = navy * (edge < 17f ? 1.3f : 0.9f);
                if (edge <= 12f) c = Color.Lerp(c, new Color(0.7f, 0.68f, 0.62f), 0.5f);
                // the number: navy with a lit top edge and a shadow under it (stamped metal)
                float dm = main.At(x, y);
                if (dm < 1.5f)
                {
                    float k = Mathf.Clamp01(1.5f - dm);
                    float lit = main.At(x - 3f, y - 4f) - dm;
                    Color lc = navy * (1f + Mathf.Clamp(lit * 0.12f, -0.4f, 0.6f));
                    c = Color.Lerp(c, lc, k);
                }
                else if (main.At(x - 4f, y + 5f) < 0f) c *= 0.82f;
                float ds = small.At(x, y);
                if (ds < 1.2f) c = Color.Lerp(c, y > 256 ? new Color(0.68f, 0.1f, 0.08f) : navy, Mathf.Clamp01(1.2f - ds));
                // registration sticker, top right, half peeled
                if (x > 860 && x < 960 && y > 392 && y < 470)
                {
                    bool peeled = x - 860 + (470 - y) * 0.6f < 30f;
                    c = peeled ? new Color(0.85f, 0.84f, 0.8f) : new Color(0.95f, 0.78f, 0.12f) * (0.85f + 0.15f * H(x / 6, y / 6, 8));
                    if (!peeled && x > 885 && x < 935 && y > 415 && y < 448) c *= 0.55f;
                }
                // bolt holes with rust bleeding down
                foreach (int bx in new[] { 222, 802 })
                {
                    float dx = x - bx, dy = y - 462;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 15f) c = new Color(0.1f, 0.08f, 0.07f);
                    else if (r < 30f || (Mathf.Abs(dx) < 10f + 4f * H(x / 3, y / 9, 9) && dy < 0f && dy > -110f * H(bx, 1, 10) - 20f))
                        c = Color.Lerp(c, new Color(0.45f, 0.2f, 0.07f), 0.55f * H(x / 4, y / 4, 11) + 0.2f);
                }
                // road grime rising from the bottom, the bent bottom right corner
                c = Color.Lerp(c, new Color(0.25f, 0.2f, 0.14f), Mathf.Clamp01((140f - y) / 160f) * 0.55f * H(x / 14, y / 6, 5));
                if (x + y * 0.9f > w + 40f && x - y > w - 300f) c *= 0.72f;
                if (Mathf.Abs((x - (w - 120f)) + (y - 30f) * 1.1f) < 3f && x > w - 170) c *= 1.35f;
                c.a = 1f;
                px[y * w + x] = c;
            }
            var t = New("VanPlate", w, h, false);
            t.SetPixels32(px);
            t.Apply(true, true);
            return t;
        }

        // ---------------------------------------------------------------- fabric, rubber, headliner

        /// <summary>
        /// Nineties bus moquette: a dark blue-grey ground with soft unevenness (no regular weave to shimmer) and a
        /// scatter of small coloured squiggles, tiling every ~25 cm on the seats.
        /// </summary>
        static Texture2D MakeFabric()
        {
            const int n = 256, cell = 32, cells = n / cell;
            var px = new Color32[n * n];
            Color[] ink = { new(0.62f, 0.22f, 0.5f), new(0.18f, 0.55f, 0.62f), new(0.8f, 0.68f, 0.28f), new(0.5f, 0.52f, 0.58f) };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float lo = 0.5f * H(x / 16, y / 16, 21) + 0.3f * H(x / 5, y / 5, 22) + 0.2f * H(x, y, 23);
                Color c = new Color(0.12f, 0.13f, 0.18f) * (0.85f + 0.3f * lo);
                // squiggles: short arcs, one per cell at most (cells wrap so the texture tiles)
                int cx = x / cell, cy = y / cell;
                float best = 1e3f;
                int pick = 0;
                for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int ox = cx + i, oy = cy + j;
                    int wx = (ox % cells + cells) % cells, wy = (oy % cells + cells) % cells;
                    if (H(wx, wy, 24) < 0.3f) continue;
                    float px0 = ox * cell + 6 + (cell - 12) * H(wx, wy, 25), py0 = oy * cell + 6 + (cell - 12) * H(wx, wy, 26);
                    float ang = H(wx, wy, 27) * 6.28f, rad = 4f + 4f * H(wx, wy, 28);
                    float dx = x - px0, dy = y - py0;
                    float a = Mathf.Atan2(dy, dx) - ang;
                    a = Mathf.Repeat(a + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
                    if (Mathf.Abs(a) > 1.6f) continue;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - rad);
                    if (d < best) { best = d; pick = (int)(H(wx, wy, 29) * 3.99f); }
                }
                if (best < 1.4f) c = Color.Lerp(c, ink[pick], Mathf.Clamp01(1.4f - best) * 0.8f);
                c.a = 1f;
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
