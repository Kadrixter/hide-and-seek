using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The surface patterns of the wardrobe (<see cref="WearTex"/>): one 64x64 tile per pattern in a shared
    /// Texture2DArray (repeat, mip-mapped), drawn once in code. Channels: R = brightness of the part's colour (0.5 = as
    /// is), G = mix towards the second colour of the part, B = smoothness, A = glow. Every tile wraps seamlessly.
    /// </summary>
    public static class KlocekWearPatterns
    {
        public const int Size = 64;

        static Texture2DArray texture;

        /// <summary>Tile size in metres each pattern is meant for (<see cref="Density"/> = 1 / this).</summary>
        static readonly float[] TileMetres =
        {
            0.20f, 0.08f, 0.10f, 0.09f, 0.18f, 0.12f, 0.24f, 0.20f, 0.08f, 0.12f, 0.12f, 0.18f, 0.34f, 0.11f, 0.24f, 0.12f,
            0.11f, 0.05f, 0.20f, 0.15f, 1.00f, 0.06f, 0.05f, 0.26f, 0.08f, 0.14f, 0.06f, 0.14f, 0.10f, 0.18f, 0.20f, 0.09f,
        };

        /// <summary>Tiles per metre a pattern is normally laid at.</summary>
        public static float Density(WearTex t) => 1f / TileMetres[Mathf.Clamp((int)t, 0, TileMetres.Length - 1)];

        public static Texture2DArray Texture
        {
            get
            {
                if (texture != null) return texture;
                int n = (int)WearTex.Count;
                texture = new Texture2DArray(Size, Size, n, TextureFormat.RGBA32, true, true)
                {
                    name = "KlocekWearPatterns",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Repeat,
                    anisoLevel = 4,
                };
                var px = new Color32[Size * Size];
                for (int s = 0; s < n; s++)
                {
                    for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        Color c = Pixel((WearTex)s, x, y);
                        px[y * Size + x] = new Color32(B(c.r), B(c.g), B(c.b), B(c.a));
                    }
                    texture.SetPixels32(px, s, 0);
                }
                texture.Apply(true, true);
                return texture;
            }
        }

        static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

        // ------------------------------------------------------------------ periodic noise

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Value noise 0..1 with <paramref name="cells"/> lattice cells across the tile in X and <paramref name="cellsY"/> in Y (wraps).</summary>
        static float Noise(float x, float y, int cells, int cellsY, int seed)
        {
            float fx = x / Size * cells, fy = y / Size * cellsY;
            int x0 = Mathf.FloorToInt(fx), y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0, ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int xa = Mod(x0, cells), xb = Mod(x0 + 1, cells), ya = Mod(y0, cellsY), yb = Mod(y0 + 1, cellsY);
            float a = Mathf.Lerp(Hash(xa, ya, seed), Hash(xb, ya, seed), tx);
            float b = Mathf.Lerp(Hash(xa, yb, seed), Hash(xb, yb, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        static float Noise(float x, float y, int cells, int seed) => Noise(x, y, cells, cells, seed);

        static int Mod(int a, int m) => ((a % m) + m) % m;

        /// <summary>Wrapped distance between two tile coordinates.</summary>
        static float Wrap(float d) => Mathf.Abs(Mathf.Repeat(d + Size * 0.5f, Size) - Size * 0.5f);

        static float Dist(float x, float y, float cx, float cy)
        {
            float dx = Wrap(x - cx), dy = Wrap(y - cy);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        static float Step(float edge, float v, float soft = 0.7f) => Mathf.Clamp01((v - edge) / soft + 0.5f);

        /// <summary>1 inside a five-pointed star of outer radius <paramref name="r"/> round (cx, cy).</summary>
        static float Star(float x, float y, float cx, float cy, float r, float turn = 0f)
        {
            float dx = Mathf.Repeat(x - cx + Size * 0.5f, Size) - Size * 0.5f, dy = Mathf.Repeat(y - cy + Size * 0.5f, Size) - Size * 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d > r) return 0f;
            float a = Mathf.Atan2(dx, dy) + turn;
            float seg = Mathf.PI * 2f / 5f;
            float k = Mathf.Abs(Mathf.Repeat(a + seg * 0.5f, seg) - seg * 0.5f) / (seg * 0.5f); // 0 at a point, 1 between
            float edge = Mathf.Lerp(r, r * 0.42f, k);
            return Step(0f, edge - d);
        }

        static float Flower(float x, float y, float cx, float cy, float r, out float heart)
        {
            float dx = Mathf.Repeat(x - cx + Size * 0.5f, Size) - Size * 0.5f, dy = Mathf.Repeat(y - cy + Size * 0.5f, Size) - Size * 0.5f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            heart = Step(0f, r * 0.24f - d);
            float a = Mathf.Atan2(dx, dy);
            float petal = 0.62f + 0.38f * Mathf.Abs(Mathf.Cos(a * 2.5f));
            return Step(0f, r * petal - d);
        }

        // ------------------------------------------------------------------ the tiles

        static Color Pixel(WearTex t, int x, int y)
        {
            float r = 0.5f, g = 0f, sm = 0.18f, glow = 0f;
            float fine = Noise(x, y, 32, 11) - 0.5f, mid = Noise(x, y, 8, 23) - 0.5f, big = Noise(x, y, 4, 37) - 0.5f;
            switch (t)
            {
                case WearTex.Plain:
                    sm = 0.2f;
                    break;
                case WearTex.Cotton:
                    r += (((x ^ y) & 1) == 0 ? 0.022f : -0.022f) + fine * 0.05f + mid * 0.04f;
                    sm = 0.1f;
                    break;
                case WearTex.Knit:
                {
                    // Columns of V stitches, 8 px wide and 8 px tall.
                    int u = x & 7, v = y & 7;
                    float d = Mathf.Abs(u - 3.5f);
                    float ridge = 1f - Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(v + d * 1.6f, 8f) - 4f) / 2.2f);
                    r += -0.07f + ridge * 0.14f - (u == 0 || u == 7 ? 0.07f : 0f) + fine * 0.03f;
                    sm = 0.06f;
                    break;
                }
                case WearTex.Denim:
                    r += 0.055f * Mathf.Sin((x + y) * Mathf.PI * 0.5f) + fine * 0.06f + (Noise(x, y, 32, 4, 5) - 0.5f) * 0.07f + big * 0.04f;
                    sm = 0.1f;
                    break;
                case WearTex.Leather:
                {
                    float crease = Mathf.Abs(Noise(x, y, 8, 51) - 0.5f);
                    r += mid * 0.07f + big * 0.05f - (crease < 0.035f ? 0.09f : 0f) + fine * 0.02f;
                    sm = 0.42f + mid * 0.1f;
                    break;
                }
                case WearTex.Fur:
                {
                    float strand = Noise(x, y, 32, 6, 71) - 0.5f, tuft = Noise(x, y, 8, 73) - 0.5f;
                    r += 0.03f + strand * 0.24f + tuft * 0.12f;
                    sm = 0.03f;
                    break;
                }
                case WearTex.Metal:
                    r += (Noise(x, y, 3, 32, 81) - 0.5f) * 0.09f + big * 0.03f;
                    sm = 0.74f + (Noise(x, y, 3, 32, 83) - 0.5f) * 0.12f;
                    break;
                case WearTex.Plastic:
                    r += fine * 0.014f + big * 0.02f;
                    sm = 0.66f;
                    break;
                case WearTex.Rubber:
                    r += -0.02f + fine * 0.035f + mid * 0.03f;
                    sm = 0.28f;
                    break;
                case WearTex.StripesH:
                    g = Step(31.5f, Mathf.Abs(y - 31.5f) * 2f);
                    r += (((x ^ y) & 1) == 0 ? 0.018f : -0.018f) + fine * 0.04f;
                    sm = 0.1f;
                    break;
                case WearTex.StripesV:
                    g = Step(31.5f, Mathf.Abs(x - 31.5f) * 2f);
                    r += (((x ^ y) & 1) == 0 ? 0.018f : -0.018f) + fine * 0.04f;
                    sm = 0.1f;
                    break;
                case WearTex.Plaid:
                {
                    bool bx = x >= 8 && x < 28, by = y >= 8 && y < 28;
                    bool lx = x >= 44 && x < 47, ly = y >= 44 && y < 47;
                    g = (bx ? 0.5f : 0f) + (by ? 0.5f : 0f);
                    if (lx || ly) { g = Mathf.Max(g, 0.85f); r -= 0.08f; }
                    r += (((x + y) & 3) < 2 ? 0.03f : -0.03f) + fine * 0.03f - (bx && by ? 0.06f : 0f);
                    sm = 0.08f;
                    break;
                }
                case WearTex.Camo:
                {
                    float a = Noise(x, y, 4, 91) + (Noise(x, y, 8, 93) - 0.5f) * 0.35f;
                    float b = Noise(x, y, 4, 95) + (Noise(x, y, 8, 97) - 0.5f) * 0.35f;
                    g = Step(0.56f, a, 0.02f);
                    r += fine * 0.03f + (b > 0.6f ? -0.15f : b < 0.36f ? 0.07f : 0f);
                    sm = 0.08f;
                    break;
                }
                case WearTex.Dots:
                    g = Mathf.Max(Step(0f, 8.5f - Dist(x, y, 16f, 16f), 1.2f), Step(0f, 8.5f - Dist(x, y, 48f, 48f), 1.2f));
                    r += fine * 0.03f;
                    sm = 0.12f;
                    break;
                case WearTex.Stars:
                    g = Mathf.Max(Star(x, y, 17f, 44f, 12f), Mathf.Max(Star(x, y, 46f, 15f, 8f, 0.6f),
                        Mathf.Max(Step(0f, 1.6f - Dist(x, y, 50f, 48f)), Mathf.Max(Step(0f, 1.3f - Dist(x, y, 12f, 12f)), Step(0f, 1.3f - Dist(x, y, 34f, 30f))))));
                    r += mid * 0.05f + fine * 0.02f + g * 0.04f;
                    sm = 0.1f + g * 0.35f;
                    break;
                case WearTex.Checker:
                    g = (((x >> 5) + (y >> 5)) & 1) == 0 ? 0f : 1f;
                    r += fine * 0.03f;
                    sm = 0.14f;
                    break;
                case WearTex.Wool:
                    r += (Noise(x, y, 16, 101) - 0.5f) * 0.16f + fine * 0.08f + mid * 0.05f;
                    sm = 0.03f;
                    break;
                case WearTex.Mesh:
                {
                    float dd = Mathf.Sqrt(((x & 7) - 3.5f) * ((x & 7) - 3.5f) + ((y & 7) - 3.5f) * ((y & 7) - 3.5f));
                    r += dd < 1.8f ? -0.13f : 0.02f;
                    sm = 0.16f;
                    break;
                }
                case WearTex.Nordic:
                {
                    // A band of zigzag, a row of diamonds and two thin lines on a knit ground (winter hat / sweater).
                    int u = x & 15;
                    int zig = Mathf.Abs(u - 8);
                    bool z1 = y >= 6 && y < 22 && Mathf.Abs((y - 6) - zig * 2) < 3;
                    int dx = Mathf.Abs((x & 15) - 8), dy = Mathf.Abs(y - 42);
                    bool dia = dx + dy < 7 && dx + dy > 2 || dx + dy == 0;
                    bool lines = y == 28 || y == 29 || y == 54 || y == 55 || y == 1 || y == 2;
                    g = z1 || dia || lines ? 1f : 0f;
                    int ku = x & 7, kv = y & 7;
                    float ridge = 1f - Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(kv + Mathf.Abs(ku - 3.5f) * 1.6f, 8f) - 4f) / 2.2f);
                    r += -0.05f + ridge * 0.1f - (ku == 0 || ku == 7 ? 0.05f : 0f);
                    sm = 0.06f;
                    break;
                }
                case WearTex.Quilt:
                {
                    float a = Mathf.Repeat(x + y, 32f), b = Mathf.Repeat(x - y, 32f);
                    float da = Mathf.Min(a, 32f - a), db = Mathf.Min(b, 32f - b);
                    float seam = Mathf.Min(da, db);
                    r += seam < 1.2f ? -0.14f : 0.07f * Mathf.Clamp01(seam / 9f) - 0.02f;
                    r += fine * 0.015f;
                    sm = 0.36f;
                    break;
                }
                case WearTex.Lens:
                {
                    // Rows only: y = 0 at the rim, 63 at the middle of the lens (lay it with one tile over the radius).
                    float k = y / 63f;
                    r = 0.34f + 0.3f * k * k + (k > 0.3f && k < 0.36f ? 0.08f : 0f);
                    g = Mathf.Clamp01(k * 1.25f - 0.1f);
                    sm = 0.9f;
                    glow = 0.25f + 0.65f * k;
                    break;
                }
                case WearTex.Canvas:
                    r += ((x >> 1) + (y >> 1) & 1) == 0 ? 0.045f : -0.045f;
                    r += fine * 0.04f + mid * 0.03f;
                    sm = 0.07f;
                    break;
                case WearTex.Cord:
                    r += 0.085f * Mathf.Cos(x * Mathf.PI * 2f / 8f) + fine * 0.03f + (Noise(x, y, 8, 32, 111) - 0.5f) * 0.04f;
                    sm = 0.06f;
                    break;
                case WearTex.Flowers:
                {
                    float f1 = Flower(x, y, 18f, 20f, 13f, out float h1), f2 = Flower(x, y, 48f, 50f, 10f, out float h2);
                    float leaf = Step(0f, 5f - Dist(x * 0.55f, y, 46f * 0.55f, 16f)) + Step(0f, 4.5f - Dist(x, y * 0.5f, 12f, 52f * 0.5f));
                    g = Mathf.Max(f1, f2) * (1f - Mathf.Max(h1, h2));
                    r += Mathf.Max(h1, h2) * 0.18f - Mathf.Clamp01(leaf) * (1f - Mathf.Max(f1, f2)) * 0.16f + fine * 0.025f;
                    sm = 0.1f;
                    break;
                }
                case WearTex.Tread:
                {
                    int u = x & 15;
                    float z = Mathf.Repeat(y + Mathf.Abs(u - 8) * 0.8f, 12f);
                    r += z < 4f ? -0.17f : 0.02f;
                    r += fine * 0.02f;
                    sm = 0.24f;
                    break;
                }
                case WearTex.Zigzag:
                    g = Mathf.Repeat(y + Mathf.Abs((x & 31) - 16), 32f) < 16f ? 0f : 1f;
                    r += fine * 0.03f + (((x ^ y) & 1) == 0 ? 0.015f : -0.015f);
                    sm = 0.1f;
                    break;
                case WearTex.Carbon:
                {
                    bool c = (((x >> 3) + (y >> 3)) & 1) == 0;
                    float grad = c ? ((x & 7) - 3.5f) / 3.5f : ((y & 7) - 3.5f) / 3.5f;
                    r += grad * 0.08f - 0.02f;
                    sm = 0.62f;
                    break;
                }
                case WearTex.Felt:
                    r += mid * 0.05f + fine * 0.05f + big * 0.03f;
                    sm = 0.03f;
                    break;
                case WearTex.Pinstripe:
                    g = (x & 15) < 2 ? 1f : 0f;
                    r += (((x ^ y) & 1) == 0 ? 0.015f : -0.015f) + fine * 0.03f;
                    sm = 0.14f;
                    break;
                case WearTex.Argyle:
                {
                    float dx = Mathf.Abs(Mathf.Repeat(x, 32f) - 16f) / 16f, dy = Mathf.Abs(Mathf.Repeat(y, 64f) - 32f) / 32f;
                    bool shifted = Mathf.Abs(Mathf.Repeat(x + 16f, 32f) - 16f) / 16f + dy < 1f;
                    g = dx + dy < 1f ? (((x >> 5) & 1) == 0 ? 1f : 0.55f) : 0f;
                    float line = Mathf.Abs(Mathf.Repeat(x + y * 0.5f + 8f, 16f) - 8f);
                    float line2 = Mathf.Abs(Mathf.Repeat(x - y * 0.5f + 8f, 16f) - 8f);
                    if (line < 0.7f || line2 < 0.7f) r += 0.12f;
                    r += fine * 0.03f + (shifted ? 0f : -0.01f);
                    sm = 0.07f;
                    break;
                }
                case WearTex.Glow:
                    r = 0.56f;
                    sm = 0.7f;
                    glow = 1f;
                    break;
                case WearTex.Scales:
                {
                    int row = y >> 4;
                    float ox = (row & 1) == 0 ? 0f : 8f;
                    float lx = Mathf.Repeat(x + ox, 16f) - 8f, ly = (y & 15) - 15f;
                    float d = Mathf.Sqrt(lx * lx + ly * ly);
                    r += d > 9.2f ? -0.16f : 0.07f * (1f - d / 9.2f);
                    sm = 0.5f;
                    break;
                }
            }
            return new Color(r, g, sm, glow);
        }
    }
}
