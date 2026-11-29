using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: procedural textures (saved once as PNG under <see cref="SchoolArtDir"/>, tileable - the noise wraps)
    /// and the material helpers. Delete a PNG to have it generated again after changing its recipe.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const string SchoolArtDir = Root + "/Maps/SchoolArt";

        private static Texture2D SchoolTex(string name, int size, Func<float, float, Color> px, bool clamp = false)
        {
            string path = $"{SchoolArtDir}/{name}.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var c = new Color[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    c[y * size + x] = px((x + 0.5f) / size, (y + 0.5f) / size);
                t.SetPixels(c);
                t.Apply();
                File.WriteAllBytes(path, t.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.anisoLevel = 4;
                imp.mipmapEnabled = true;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Value noise that wraps at the texture edge: <paramref name="fx"/> x <paramref name="fy"/> cells over 0..1.</summary>
        private static float SNoise(float u, float v, int fx, int fy, int seed)
        {
            float x = u * fx, y = v * fy;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float tx = x - x0, ty = y - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            float H(int ix, int iy)
            {
                unchecked { return Hash01(((ix % fx + fx) % fx) * 73856093 ^ ((iy % fy + fy) % fy) * 19349663 ^ seed * 83492791); }
            }
            return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), tx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), tx), ty);
        }

        private static float SFbm(float u, float v, int freq, int seed, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += SNoise(u, v, freq << o, freq << o, seed + o * 17) * amp;
                total += amp;
                amp *= 0.5f;
            }
            return sum / total;
        }

        private static Color Shade(Color c, float k) => new(c.r * k, c.g * k, c.b * k, 1f);

        /// <summary>Plaster with an oil-paint dado below (one storey high: v 0 = floor): grime, streaks, flaked patches.</summary>
        private static Texture2D SchoolWallTex(string name, Color paint, Color plaster, int seed) => SchoolTex(name, 512, (u, v) =>
        {
            float grime = SFbm(u, v, 4, seed), fine = SNoise(u, v, 96, 96, seed + 5), streak = SNoise(u, v, 64, 3, seed + 9);
            float flake = SFbm(u, v, 3, seed + 31, 5);
            Color c;
            if (v < 0.025f) c = new Color(0.17f, 0.15f, 0.13f);
            else if (v < 0.37f)
            {
                c = Shade(paint, 0.72f + 0.34f * grime + 0.06f * fine);
                if (SFbm(u, v, 6, seed + 77, 4) > 0.68f) c = Shade(plaster, 0.62f + 0.2f * fine); // peeled paint
                if (v < 0.12f) c = Shade(c, 0.78f + v * 1.8f);                                     // kicked and dirty by the floor
            }
            else if (v < 0.385f) c = Shade(paint, 0.5f);
            else
            {
                c = Shade(plaster, 0.74f + 0.3f * grime + 0.05f * fine);
                if (streak > 0.62f) c = Shade(c, 1f - 0.35f * (streak - 0.62f) / 0.38f * Mathf.Clamp01((v - 0.4f) * 2.5f));
                if (v > 0.9f) c = Shade(c, 1f - (v - 0.9f) * 2.2f);
            }
            if (flake > 0.705f && v > 0.03f) c = Shade(new Color(0.42f, 0.38f, 0.34f), 0.7f + 0.5f * fine);
            else if (flake > 0.69f && v > 0.03f) c = Shade(c, 0.75f);
            return c;
        });

        /// <summary>Small square tiles with dark joints: per-tile shade, grime, a few missing ones.</summary>
        private static Texture2D SchoolTileTex(string name, int tiles, Color a, Color b, int seed, float missing) => SchoolTex(name, 512, (u, v) =>
        {
            float x = u * tiles, y = v * tiles;
            int tx = Mathf.FloorToInt(x), ty = Mathf.FloorToInt(y);
            float fx = x - tx, fy = y - ty, h = Hash01(tx * 31 + ty * 57 + seed);
            float grime = SFbm(u, v, 5, seed);
            if (fx < 0.045f || fy < 0.045f) return Shade(new Color(0.2f, 0.19f, 0.17f), 0.6f + 0.6f * grime);
            if (h < missing) return Shade(new Color(0.33f, 0.31f, 0.29f), 0.7f + 0.5f * SNoise(u, v, 80, 80, seed + 3));
            var c = (tx + ty) % 2 == 0 ? a : b;
            return Shade(c, (0.84f + 0.16f * Hash01(tx * 13 + ty * 7 + seed)) * (0.62f + 0.5f * grime));
        });

        /// <summary>Boards laid in rows (a floor, <paramref name="rows"/> across the texture), staggered joints, worn varnish.</summary>
        private static Texture2D SchoolBoardTex(string name, int rows, Color wood, int seed) => SchoolTex(name, 512, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * rows);
            float fy = v * rows - row, x = u * 4f + Hash01(row * 7 + seed) * 4f, fx = x - Mathf.Floor(x);
            int board = Mathf.FloorToInt(x) % 4 + row * 4;
            float grain = SNoise(u, v, 6, 160, seed + row), wear = SFbm(u, v, 4, seed + 50);
            float k = (0.78f + 0.3f * Hash01(board * 19 + seed)) * (0.86f + 0.2f * grain) * (0.7f + 0.45f * wear);
            if (fy < 0.05f || fx < 0.012f) k *= 0.45f;
            return Shade(wood, k);
        });

        /// <summary>A plain surface with soft dirt, optional cracks (dark lines along the noise) and speckles.</summary>
        private static Texture2D SchoolPlainTex(string name, Color colour, Color dirt, int seed, float cracks = 0f, float speckle = 0f, Color? crackFill = null) => SchoolTex(name, 512, (u, v) =>
        {
            float n = SFbm(u, v, 4, seed, 5), fine = SNoise(u, v, 128, 128, seed + 3);
            var c = Color.Lerp(colour, dirt, Mathf.Clamp01((n - 0.4f) * 2.2f));
            c = Shade(c, 0.85f + 0.2f * fine);
            if (speckle > 0f)
            {
                float s = Hash01(Mathf.FloorToInt(u * 200f) * 91 + Mathf.FloorToInt(v * 200f) * 53 + seed);
                if (s < speckle) c = Shade(c, 0.55f);
                else if (s > 1f - speckle) c = Shade(c, 1.5f);
            }
            if (cracks > 0f)
            {
                float a = Mathf.Abs(SFbm(u, v, 3, seed + 41, 5) - 0.5f), b = Mathf.Abs(SFbm(u, v, 5, seed + 67, 4) - 0.5f);
                if (a < 0.006f * cracks || b < 0.004f * cracks) c = crackFill ?? Shade(c, 0.3f);
            }
            return c;
        });

        /// <summary>The outside render: one storey high, streaked darker under the window sills and by the ground.</summary>
        private static Texture2D SchoolFacadeTex() => SchoolTex("facade", 512, (u, v) =>
        {
            float n = SFbm(u, v, 4, 11, 5), streak = SNoise(u, v, 80, 2, 12), fine = SNoise(u, v, 128, 128, 13);
            var c = Shade(new Color(0.5f, 0.48f, 0.43f), 0.62f + 0.4f * n + 0.08f * fine);
            if (streak > 0.55f && v < 0.3f) c = Shade(c, 1f - 0.5f * (streak - 0.55f) / 0.45f);
            if (v < 0.08f) c = Shade(new Color(0.24f, 0.25f, 0.2f), 0.7f + 0.5f * n);
            if (SFbm(u, v, 3, 19, 5) > 0.71f) c = Shade(new Color(0.42f, 0.24f, 0.17f), 0.6f + 0.5f * fine); // bare brick
            return c;
        });

        private static Texture2D SchoolBrickTex() => SchoolTex("brick", 512, (u, v) =>
        {
            int row = Mathf.FloorToInt(v * 16f);
            float x = u * 8f + (row % 2) * 0.5f, fx = x - Mathf.Floor(x), fy = v * 16f - row;
            float n = SFbm(u, v, 6, 5);
            if (fx < 0.04f || fy < 0.1f) return Shade(new Color(0.42f, 0.4f, 0.36f), 0.6f + 0.5f * n);
            float h = Hash01((Mathf.FloorToInt(x) % 8) * 17 + row * 29 + 5);
            return Shade(new Color(0.45f, 0.2f, 0.14f), (0.6f + 0.5f * h) * (0.7f + 0.5f * n));
        });

        /// <summary>The ceiling: dirty whitewash with brown water rings and hairline cracks.</summary>
        private static Texture2D SchoolCeilingTex() => SchoolTex("ceiling", 512, (u, v) =>
        {
            float n = SFbm(u, v, 4, 21, 5), ring = SFbm(u, v, 3, 23, 3);
            var c = Shade(new Color(0.62f, 0.61f, 0.56f), 0.7f + 0.35f * n);
            // a water stain: darker towards its edge, fading out inside
            float wet = Mathf.Clamp01((ring - 0.62f) / 0.05f), rim = Mathf.Clamp01(1f - Mathf.Abs(ring - 0.665f) / 0.03f);
            c = Color.Lerp(c, new Color(0.4f, 0.32f, 0.2f), 0.3f * wet + 0.35f * rim * wet);
            if (Mathf.Abs(SFbm(u, v, 4, 29, 4) - 0.5f) < 0.0025f) c = Shade(c, 0.55f);
            return c;
        });

        /// <summary>Alpha textures: chain-link mesh, a square net, a soft stain, dirt on glass, a tuft of weeds.</summary>
        private static Texture2D SchoolAlphaTex(string kind) => SchoolTex(kind, kind == "stain" || kind == "weeds" ? 128 : 256, (u, v) =>
        {
            switch (kind)
            {
                case "mesh":
                {
                    float a = Mathf.Abs(Mathf.Repeat((u + v) * 8f, 1f) - 0.5f), b = Mathf.Abs(Mathf.Repeat((u - v) * 8f, 1f) - 0.5f);
                    float rust = SFbm(u, v, 4, 3);
                    var c = Color.Lerp(new Color(0.42f, 0.43f, 0.42f), new Color(0.4f, 0.22f, 0.1f), rust);
                    c.a = a < 0.09f || b < 0.09f ? 1f : 0f;
                    return c;
                }
                case "net":
                {
                    float a = Mathf.Abs(Mathf.Repeat(u * 8f, 1f) - 0.5f), b = Mathf.Abs(Mathf.Repeat(v * 8f, 1f) - 0.5f);
                    return new Color(0.8f, 0.8f, 0.74f, a > 0.42f || b > 0.42f ? 1f : 0f);
                }
                case "stain":
                {
                    float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f + (SFbm(u, v, 4, 9) - 0.5f) * 0.7f;
                    return new Color(0.1f, 0.08f, 0.05f, Mathf.Clamp01((0.85f - d) * 2f) * 0.7f);
                }
                case "weeds":
                {
                    // a few blades fanning out from the bottom centre
                    float best = 1f;
                    for (int i = 0; i < 7; i++)
                    {
                        float lean = (i - 3) * 0.13f, top = 0.55f + Hash01(i * 7 + 1) * 0.4f;
                        if (v > top) continue;
                        float cx = 0.5f + lean * v * (1f + v);
                        best = Mathf.Min(best, Mathf.Abs(u - cx) / (0.035f * (1.05f - v / top)));
                    }
                    var g = Shade(new Color(0.2f, 0.3f, 0.1f), 0.6f + 0.6f * v);
                    g.a = best < 1f ? 1f : 0f;
                    return g;
                }
                default: // dirty glass
                {
                    float n = SFbm(u, v, 4, 15, 5), streak = SNoise(u, v, 40, 2, 16);
                    return new Color(0.3f, 0.3f, 0.26f, Mathf.Clamp01(0.16f + 0.5f * n * n + 0.2f * streak * streak + (v < 0.12f ? 0.3f : 0f)));
                }
            }
        }, kind == "stain" || kind == "weeds");

        // ================================================================ materials

        private static Material SchoolMat(string name, Color color, Texture2D tex = null, float tile = 1f, float smooth = 0.08f, float metallic = 0f)
        {
            string path = $"{SchoolArtDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.color = color;
            m.mainTexture = tex;
            m.mainTextureScale = Vector2.one / tile;
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Standard shader blend mode: 1 = cutout, 2 = fade, 3 = transparent (glass).</summary>
        private static Material SchoolBlend(Material m, int mode)
        {
            m.SetFloat("_Mode", mode);
            m.SetOverrideTag("RenderType", mode == 1 ? "TransparentCutout" : "Transparent");
            m.SetInt("_SrcBlend", (int)(mode == 2 ? UnityEngine.Rendering.BlendMode.SrcAlpha : UnityEngine.Rendering.BlendMode.One));
            m.SetInt("_DstBlend", (int)(mode == 1 ? UnityEngine.Rendering.BlendMode.Zero : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetInt("_ZWrite", mode == 1 ? 1 : 0);
            m.DisableKeyword("_ALPHATEST_ON"); m.DisableKeyword("_ALPHABLEND_ON"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.EnableKeyword(mode == 1 ? "_ALPHATEST_ON" : mode == 2 ? "_ALPHABLEND_ON" : "_ALPHAPREMULTIPLY_ON");
            m.renderQueue = mode == 1 ? 2450 : 3000;
            if (mode == 1) m.SetFloat("_Cutoff", 0.5f);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material SchoolGlow(Material m, Color emission)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
