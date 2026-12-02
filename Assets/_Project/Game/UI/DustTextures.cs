using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Procedural textures of <see cref="DustBlindOverlay"/>, baked once on first use: a tileable dust cloud (fractal
    /// value noise in sand / earth colours), the same cloud thickening towards the screen edges, grit (dark crumbs and
    /// bright motes, tileable) and a reddish irritated rim.
    /// </summary>
    public static class DustTextures
    {
        private static Texture2D _cloud, _edge, _grit, _rim, _lid;

        public static Texture2D Cloud => _cloud ??= MakeCloud(false);
        public static Texture2D EdgeCloud => _edge ??= MakeCloud(true);
        public static Texture2D Grit => _grit ??= MakeGrit();
        public static Texture2D Rim => _rim ??= MakeRim();
        public static Texture2D Lid => _lid ??= MakeLid();

        private const int N = 256;

        /// <summary>Periodic value noise (period <paramref name="cells"/> cells across the texture).</summary>
        private static float Noise(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(x0, y0, cells, seed), b = Hash(x0 + 1, y0, cells, seed);
            float c = Hash(x0, y0 + 1, cells, seed), d = Hash(x0 + 1, y0 + 1, cells, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Hash(int x, int y, int period, int seed)
        {
            x = ((x % period) + period) % period;
            y = ((y % period) + period) % period;
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        private static float Fbm(float u, float v, int seed)
        {
            float s = 0f, amp = 0.5f;
            int cells = 4;
            for (int o = 0; o < 5; o++) { s += amp * Noise(u, v, cells, seed + o); cells *= 2; amp *= 0.5f; }
            return s / 0.97f;
        }

        private static Texture2D MakeCloud(bool edge)
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = edge ? TextureWrapMode.Clamp : TextureWrapMode.Repeat, name = edge ? "DustEdge" : "DustCloud" };
            var px = new Color32[N * N];
            int seed = edge ? 71 : 13;
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                // Domain warp: billowy, smeared clumps rather than plain noise.
                float w = Fbm(u + 0.37f, v + 0.11f, seed + 9);
                float n = Fbm(u + 0.25f * w, v + 0.25f * w, seed);
                float dens = Mathf.Clamp01(0.55f + (n - 0.5f) * 1.6f);
                if (edge)
                {
                    // Thick towards the screen edges, ragged inner border (not tiled: drawn once over the screen).
                    float cu = u * 2f - 1f, cv = v * 2f - 1f;
                    float r = Mathf.Sqrt(cu * cu * 0.85f + cv * cv * 1.15f) + (n - 0.5f) * 0.45f;
                    dens = Mathf.Clamp01((r - 0.45f) / 0.35f) * Mathf.Clamp01(0.75f + n * 0.5f);
                }
                float shade = edge ? Mathf.Lerp(0.8f, 1.05f, n) : Mathf.Lerp(0.55f, 1.05f, n);
                var c = new Color(0.72f * shade, 0.60f * shade, 0.42f * shade, dens);
                px[y * N + x] = c;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeGrit()
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, name = "DustGrit" };
            var px = new Color32[N * N];
            var rnd = new System.Random(29);
            for (int k = 0; k < 260; k++)
            {
                int cx = rnd.Next(N), cy = rnd.Next(N);
                bool mote = rnd.NextDouble() < 0.2;
                float r = mote ? 0.5f + (float)rnd.NextDouble() * 0.6f : 0.45f + (float)rnd.NextDouble() * 1.1f;
                Color col = mote ? new Color(1f, 0.93f, 0.78f) : new Color(0.22f, 0.16f, 0.1f);
                int ri = Mathf.CeilToInt(r + 1f);
                for (int dy = -ri; dy <= ri; dy++)
                for (int dx = -ri; dx <= ri; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy * 1.3f);
                    float a = Mathf.Clamp01(r - d + 0.5f) * (mote ? 0.7f : 0.95f);
                    if (a <= 0f) continue;
                    int i = ((cy + dy + N) % N) * N + (cx + dx + N) % N;
                    if (px[i].a / 255f >= a) continue;
                    px[i] = new Color(col.r, col.g, col.b, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Eyelid: dark, opaque at the outer edge (v = 1), soft towards the middle of the screen (v = 0).</summary>
        private static Texture2D MakeLid()
        {
            const int H = 64;
            var tex = new Texture2D(4, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "DustLid" };
            var px = new Color32[4 * H];
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)(H - 1);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v / 0.35f));
                for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color(0.06f, 0.035f, 0.025f, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeRim()
        {
            const int W = 160, H = 90;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "DustRim" };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)(W - 1) * 2f - 1f, v = y / (float)(H - 1) * 2f - 1f;
                float r = Mathf.Sqrt(u * u * 0.8f + v * v * 1.2f);
                float a = Mathf.Clamp01((r - 0.55f) / 0.6f);
                px[y * W + x] = new Color(0.55f, 0.12f, 0.06f, a * a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
