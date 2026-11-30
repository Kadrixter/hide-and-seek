using System.Threading.Tasks;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Box-projected UV atlas of the old minibus and the textures baked into it (once, on worker threads):
    /// <see cref="Paint"/> (albedo), <see cref="Normal"/> (bump from a height field: rust pitting, paint blisters,
    /// dents, hail, scratches, the vinyl stripe's edge), <see cref="Gloss"/> (Standard metallic-smoothness: faded
    /// paint satin, primer and rust matte) - see VanAtlas.Paint.cs; and <see cref="Glass"/> (for Hns/Glass: R =
    /// streaks, the crack and the headlamp prisms, G = dirt) with "WASH ME" fingered in the dust of the rear window -
    /// see VanAtlas.Glass.cs.
    /// Layout (u, v): right side v 0..0.25, left side 0.25..0.5 (u = z, v = y), top 0.5..0.75 (u = z, v = x),
    /// front u 0..0.5 / back u 0.5..1 at v 0.75..1 (u = x, v = y; the back mirrored so it reads from behind).
    /// </summary>
    internal static partial class VanAtlas
    {
        public const float Z0 = -2.65f, ZLen = 5.3f, YMax = 2.2f, XHalf = 1.1f;
        const int PaintSize = 2048, GlassSize = 2048;

        sealed class PaintBake
        {
            public Color32[] Albedo, Normal, Gloss;
        }

        static Texture2D _paint, _normal, _gloss, _glass;
        static Task<PaintBake> _paintJob;
        static Task<Color32[]> _glassJob;

        /// <summary>Starts the bake early (the lobby asks before the van is needed).</summary>
        public static void Prewarm()
        {
            if (_paintJob == null && _paint == null) _paintJob = Task.Run(() => BakePaint(PaintSize));
            if (_glassJob == null && _glass == null) _glassJob = Task.Run(() => BakeGlass(GlassSize));
        }

        public static Texture2D Paint { get { EnsurePaint(); return _paint; } }
        public static Texture2D Normal { get { EnsurePaint(); return _normal; } }
        public static Texture2D Gloss { get { EnsurePaint(); return _gloss; } }

        public static Texture2D Glass
        {
            get
            {
                if (_glass != null) return _glass;
                Prewarm();
                _glass = Upload("VanGlass", _glassJob.Result, GlassSize, false);
                _glassJob = null;
                return _glass;
            }
        }

        static void EnsurePaint()
        {
            if (_paint != null) return;
            Prewarm();
            var b = _paintJob.Result;
            _paint = Upload("VanPaint", b.Albedo, PaintSize, false);
            _normal = Upload("VanPaintNormal", b.Normal, PaintSize, true);
            _gloss = Upload("VanPaintGloss", b.Gloss, PaintSize / 2, true);
            _paintJob = null;
        }

        static Texture2D Upload(string name, Color32[] px, int size, bool linear)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, linear) { name = name, hideFlags = HideFlags.DontSave };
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

        /// <summary>
        /// Tangent (xyz) and handedness (w) matching <see cref="Uv"/>: the direction u grows along the face, with
        /// cross(normal, tangent) * w pointing where v grows. Orthogonalised against the vertex normal.
        /// </summary>
        public static Vector4 Tangent(Vector3 f, Vector3 n)
        {
            float ax = Mathf.Abs(f.x), ay = Mathf.Abs(f.y), az = Mathf.Abs(f.z);
            Vector3 t;
            float w;
            if (ax >= ay && ax >= az) { t = Vector3.forward; w = f.x > 0f ? -1f : 1f; }
            else if (ay >= az) { t = Vector3.forward; w = f.y > 0f ? 1f : -1f; }
            else if (f.z > 0f) { t = Vector3.right; w = 1f; }
            else { t = Vector3.left; w = 1f; }
            t -= n * Vector3.Dot(n, t);
            if (t.sqrMagnitude < 1e-6f)
            {
                t = Vector3.Cross(n, Vector3.up);
                if (t.sqrMagnitude < 1e-6f) t = Vector3.right;
            }
            t.Normalize();
            return new Vector4(t.x, t.y, t.z, w);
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

        /// <summary>
        /// Scattered round spots on a grid of <paramref name="cell"/> metres: 0..1 dome of the nearest spot (radius
        /// between rMin and rMax), only in cells whose hash passes <paramref name="keep"/>.
        /// </summary>
        static float Spots(float a, float b, float cell, float keep, float rMin, float rMax, int s)
        {
            int ia = Mathf.FloorToInt(a / cell), ib = Mathf.FloorToInt(b / cell);
            float best = 0f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int ca = ia + i, cb = ib + j;
                if (Hash(ca, cb, s) < keep) continue;
                float px = (ca + 0.15f + 0.7f * Hash(ca, cb, s + 1)) * cell, py = (cb + 0.15f + 0.7f * Hash(ca, cb, s + 2)) * cell;
                float r = Mathf.Lerp(rMin, rMax, Hash(ca, cb, s + 3));
                float d = Mathf.Sqrt((a - px) * (a - px) + (b - py) * (b - py));
                if (d < r) best = Mathf.Max(best, 1f - (d / r) * (d / r));
            }
            return best;
        }

        // ================================================================ bake

        static int Region(int col, int row, int n)
        {
            float v = (row + 0.5f) / n;
            if (v < 0.25f) return 0;
            if (v < 0.5f) return 1;
            if (v < 0.75f) return 2;
            return col < n / 2 ? 3 : 4;
        }

        static PaintBake BakePaint(int n)
        {
            var albedo = new Color32[n * n];
            var height = new float[n * n];
            var smooth = new float[n * n];
            Parallel.For(0, n, row =>
            {
                float v = (row + 0.5f) / n;
                for (int col = 0; col < n; col++)
                {
                    float u = (col + 0.5f) / n;
                    var s = PaintAt(u, v);
                    int k = row * n + col;
                    albedo[k] = (Color32)s.C;
                    height[k] = s.H;
                    smooth[k] = s.S;
                }
            });
            var bake = new PaintBake { Albedo = albedo, Normal = new Color32[n * n] };
            // bump: slopes of the height field in metres per metre (each region has its own scale; no differences across regions)
            Parallel.For(0, n, row =>
            {
                for (int col = 0; col < n; col++)
                {
                    int reg = Region(col, row, n);
                    float du = reg <= 2 ? ZLen / n : 2f * XHalf / (0.5f * n);
                    float dv = reg == 2 ? 2f * XHalf / (0.25f * n) : YMax / (0.25f * n);
                    int c0 = col > 0 && Region(col - 1, row, n) == reg ? col - 1 : col;
                    int c1 = col < n - 1 && Region(col + 1, row, n) == reg ? col + 1 : col;
                    int r0 = row > 0 && Region(col, row - 1, n) == reg ? row - 1 : row;
                    int r1 = row < n - 1 && Region(col, row + 1, n) == reg ? row + 1 : row;
                    float dx = c1 > c0 ? (height[row * n + c1] - height[row * n + c0]) / ((c1 - c0) * du) : 0f;
                    float dy = r1 > r0 ? (height[r1 * n + col] - height[r0 * n + col]) / ((r1 - r0) * dv) : 0f;
                    dx = Mathf.Clamp(dx, -1.2f, 1.2f);
                    dy = Mathf.Clamp(dy, -1.2f, 1.2f);
                    Vector3 nn = new Vector3(-dx, -dy, 1f).normalized;
                    bake.Normal[row * n + col] = new Color32((byte)(nn.x * 127.5f + 127.5f), (byte)(nn.y * 127.5f + 127.5f), (byte)(nn.z * 127.5f + 127.5f), 255);
                }
            });
            // gloss at half size: R = metallic (none), A = smoothness
            int g = n / 2;
            bake.Gloss = new Color32[g * g];
            for (int row = 0; row < g; row++)
            for (int col = 0; col < g; col++)
            {
                int k = row * 2 * n + col * 2;
                float sm = (smooth[k] + smooth[k + 1] + smooth[k + n] + smooth[k + n + 1]) * 0.25f;
                bake.Gloss[row * g + col] = new Color32(0, 0, 0, (byte)(Mathf.Clamp01(sm) * 255f));
            }
            return bake;
        }
    }
}
