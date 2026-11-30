using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the graffiti atlas (2048 x 2048, 4 x 8 tiles of 512 x 256), painted once into
    /// <c>SchoolArt/graffiti.png</c> (delete it to paint again). Text tags are rasterised by rendering a TextMesh in a
    /// system font (Impact / Ink Free / Segoe Print when present) into a render texture, then sprayed in software: two
    /// tone fill, a fat outline, a drop shadow, a shine streak, drips running down from the letters and overspray mist.
    /// The last tiles are symbols drawn with brush strokes (smiley, arrow, crown, eye, star, heart, X face, tally).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public static readonly string[] SchoolGraffitiTexts =
        {
            "NO ESCAPE", "RUN", "HIDE", "NOT ALONE", "BEHIND YOU", "CLASS DISMISSED", "KEEP OUT", "HELP ME",
            "GAME OVER", "FOUND YOU", "READY OR NOT", "DONT LOOK", "WAKE UP", "TOO LATE", "ZED", "NOX",
            "KRAKEN", "R.I.P.", "SKOOL SUX", "EXIT?", "WAS HERE", "COUNT TO 100", "HE SEES YOU", "LOST",
        };
        public const int GraffitiCols = 4, GraffitiRows = 8, GraffitiSymbols = 8;
        public static int GraffitiTiles => GraffitiCols * GraffitiRows;

        private const int GTileW = 512, GTileH = 256;

        /// <summary>UV rectangle of tile <paramref name="i"/> in the atlas.</summary>
        private static Rect GraffitiUv(int i) => new((i % GraffitiCols) / (float)GraffitiCols, (i / GraffitiCols) / (float)GraffitiRows, 1f / GraffitiCols, 1f / GraffitiRows);

        private static Texture2D SchoolGraffitiAtlas()
        {
            string path = $"{SchoolArtDir}/graffiti.png";
            if (!File.Exists(path))
            {
                int W = GTileW * GraffitiCols, H = GTileH * GraffitiRows;
                var atlas = new Color[W * H];
                var rnd = new System.Random(1313);
                Color[] paints =
                {
                    new(0.85f, 0.08f, 0.07f), new(0.05f, 0.05f, 0.06f), new(0.92f, 0.92f, 0.9f), new(0.1f, 0.35f, 0.9f), new(0.1f, 0.7f, 0.25f),
                    new(1f, 0.82f, 0.1f), new(1f, 0.35f, 0.7f), new(0.55f, 0.2f, 0.85f), new(1f, 0.5f, 0.05f), new(0.2f, 0.85f, 0.85f),
                };
                var fonts = GraffitiFonts();
                for (int i = 0; i < GraffitiTiles; i++)
                {
                    float[] mask = i < SchoolGraffitiTexts.Length && i < GraffitiTiles - GraffitiSymbols
                        ? TextMask(SchoolGraffitiTexts[i], fonts[i % fonts.Count], (float)(rnd.NextDouble() * 10.0 - 5.0))
                        : SymbolMask(i - (GraffitiTiles - GraffitiSymbols), rnd);
                    Color fill = paints[rnd.Next(paints.Length)], fill2 = Color.Lerp(fill, paints[rnd.Next(paints.Length)], 0.45f);
                    Color line = fill.grayscale > 0.45f ? new Color(0.04f, 0.04f, 0.05f) : rnd.NextDouble() < 0.5 ? Color.white : paints[rnd.Next(paints.Length)];
                    bool outline = rnd.NextDouble() < 0.75, drips = rnd.NextDouble() < 0.6;
                    var tile = Spray(mask, fill, fill2, line, outline, drips, rnd);
                    int ox = (i % GraffitiCols) * GTileW, oy = (i / GraffitiCols) * GTileH;
                    for (int y = 0; y < GTileH; y++)
                    for (int x = 0; x < GTileW; x++)
                        atlas[(oy + y) * W + ox + x] = tile[y * GTileW + x];
                }
                var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
                t.SetPixels(atlas);
                t.Apply();
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 2048;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static List<Font> GraffitiFonts()
        {
            var list = new List<Font>();
            foreach (var name in new[] { "Impact", "Ink Free", "Segoe Print", "Arial Black" })
            {
                var f = Font.CreateDynamicFontFromOSFont(name, 128);
                if (f != null) list.Add(f);
            }
            if (list.Count == 0) list.Add(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            return list;
        }

        /// <summary>White text on black rendered by a temporary camera, fitted into the tile (0..1 per pixel).</summary>
        private static float[] TextMask(string text, Font font, float tilt)
        {
            const int layer = 31;
            var root = new GameObject("GraffitiRender");
            var tm = new GameObject("Text").AddComponent<TextMesh>();
            tm.transform.SetParent(root.transform, false);
            tm.gameObject.layer = layer;
            tm.font = font;
            tm.text = text;
            tm.fontSize = 128;
            tm.characterSize = 0.1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            tm.fontStyle = FontStyle.Bold;
            var mr = tm.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            tm.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            var b = mr.bounds;
            float aspect = GTileW / (float)GTileH;
            float half = Mathf.Max(b.extents.y, b.extents.x / aspect) * 1.18f;
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.position = b.center - Vector3.forward * 10f;
            cam.orthographic = true;
            cam.orthographicSize = half;
            cam.cullingMask = 1 << layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            var rt = new RenderTexture(GTileW, GTileH, 0, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var read = new Texture2D(GTileW, GTileH, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, GTileW, GTileH), 0, 0);
            read.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            var px = read.GetPixels();
            var m = new float[px.Length];
            for (int i = 0; i < px.Length; i++) m[i] = Mathf.Max(px[i].r, px[i].a * px[i].r);
            Object.DestroyImmediate(read);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(root);
            return m;
        }

        /// <summary>Brush-stroke symbols (tile space 0..512 x 0..256, y up).</summary>
        private static float[] SymbolMask(int kind, System.Random rnd)
        {
            var m = new float[GTileW * GTileH];
            const float cx = 256f, cy = 128f;
            void Line(float x0, float y0, float x1, float y1, float w) => GStroke(m, new Vector2(x0, y0), new Vector2(x1, y1), w);
            void Arc(float x, float y, float r, float a0, float a1, float w)
            {
                int n = 28;
                for (int i = 0; i < n; i++)
                {
                    float t0 = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad, t1 = Mathf.Lerp(a0, a1, (i + 1) / (float)n) * Mathf.Deg2Rad;
                    Line(x + Mathf.Cos(t0) * r, y + Mathf.Sin(t0) * r, x + Mathf.Cos(t1) * r, y + Mathf.Sin(t1) * r, w);
                }
            }
            switch (kind)
            {
                case 0: // smiley
                    Arc(cx, cy, 100f, 0f, 360f, 9f); Line(cx - 35f, cy + 30f, cx - 35f, cy + 50f, 10f); Line(cx + 35f, cy + 30f, cx + 35f, cy + 50f, 10f); Arc(cx, cy, 60f, 200f, 340f, 9f);
                    break;
                case 1: // arrow
                    Line(60f, cy - 10f, 420f, cy + 10f, 16f); Line(420f, cy + 10f, 350f, cy + 70f, 16f); Line(420f, cy + 10f, 360f, cy - 60f, 16f);
                    break;
                case 2: // crown
                    Line(140f, 60f, 370f, 60f, 12f); Line(140f, 60f, 120f, 190f, 12f); Line(120f, 190f, 195f, 110f, 12f); Line(195f, 110f, 256f, 210f, 12f);
                    Line(256f, 210f, 317f, 110f, 12f); Line(317f, 110f, 392f, 190f, 12f); Line(392f, 190f, 370f, 60f, 12f);
                    break;
                case 3: // eye
                    Arc(cx, cy - 90f, 150f, 35f, 145f, 10f); Arc(cx, cy + 90f, 150f, 215f, 325f, 10f); Arc(cx, cy, 34f, 0f, 360f, 26f);
                    break;
                case 4: // star
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (90f + i * 144f) * Mathf.Deg2Rad, b = (90f + (i + 1) * 144f) * Mathf.Deg2Rad;
                        Line(cx + Mathf.Cos(a) * 110f, cy + Mathf.Sin(a) * 110f, cx + Mathf.Cos(b) * 110f, cy + Mathf.Sin(b) * 110f, 11f);
                    }
                    break;
                case 5: // heart with an arrow through it
                    Arc(cx - 45f, cy + 25f, 50f, 0f, 200f, 11f); Arc(cx + 45f, cy + 25f, 50f, -20f, 180f, 11f);
                    Line(cx - 92f, cy + 8f, cx, cy - 100f, 11f); Line(cx + 92f, cy + 8f, cx, cy - 100f, 11f); Line(90f, 40f, 430f, 210f, 7f);
                    break;
                case 6: // X-eyed face
                    Arc(cx, cy, 100f, 0f, 360f, 9f); Line(cx - 55f, cy + 20f, cx - 20f, cy + 55f, 9f); Line(cx - 55f, cy + 55f, cx - 20f, cy + 20f, 9f);
                    Line(cx + 20f, cy + 20f, cx + 55f, cy + 55f, 9f); Line(cx + 20f, cy + 55f, cx + 55f, cy + 20f, 9f); Line(cx - 45f, cy - 45f, cx + 45f, cy - 40f, 9f);
                    break;
                default: // tally marks
                    for (int g = 0; g < 3; g++)
                    {
                        float x0 = 70f + g * 140f;
                        for (int k = 0; k < 4; k++) Line(x0 + k * 22f + (float)rnd.NextDouble() * 4f, 60f, x0 + k * 22f + 6f, 200f, 8f);
                        if (g < 2) Line(x0 - 15f, 80f, x0 + 85f, 180f, 8f);
                    }
                    break;
            }
            return m;
        }

        private static void GStroke(float[] m, Vector2 a, Vector2 b, float w)
        {
            int x0 = Mathf.Max(0, (int)(Mathf.Min(a.x, b.x) - w - 2)), x1 = Mathf.Min(GTileW - 1, (int)(Mathf.Max(a.x, b.x) + w + 2));
            int y0 = Mathf.Max(0, (int)(Mathf.Min(a.y, b.y) - w - 2)), y1 = Mathf.Min(GTileH - 1, (int)(Mathf.Max(a.y, b.y) + w + 2));
            Vector2 ab = b - a;
            float len2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var p = new Vector2(x, y);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                float d = Vector2.Distance(p, a + ab * t);
                float v = Mathf.Clamp01(w - d + 0.5f);
                if (v > m[y * GTileW + x]) m[y * GTileW + x] = v;
            }
        }

        /// <summary>Max filter (square) of radius <paramref name="r"/>, separable.</summary>
        private static float[] GDilate(float[] src, int r)
        {
            var tmp = new float[src.Length];
            var dst = new float[src.Length];
            for (int y = 0; y < GTileH; y++)
            for (int x = 0; x < GTileW; x++)
            {
                float best = 0f;
                for (int k = Mathf.Max(0, x - r); k <= Mathf.Min(GTileW - 1, x + r); k++) best = Mathf.Max(best, src[y * GTileW + k]);
                tmp[y * GTileW + x] = best;
            }
            for (int y = 0; y < GTileH; y++)
            for (int x = 0; x < GTileW; x++)
            {
                float best = 0f;
                for (int k = Mathf.Max(0, y - r); k <= Mathf.Min(GTileH - 1, y + r); k++) best = Mathf.Max(best, tmp[k * GTileW + x]);
                dst[y * GTileW + x] = best;
            }
            return dst;
        }

        private static Color[] Spray(float[] mask, Color fill, Color fill2, Color line, bool outline, bool drips, System.Random rnd)
        {
            int n = mask.Length;
            // Drips: from the bottom edge of the letters, straight down, a blob at the end.
            var fillMask = (float[])mask.Clone();
            if (drips)
                for (int x = 4; x < GTileW - 4; x += 3)
                {
                    if (rnd.NextDouble() > 0.07) continue;
                    int bottom = -1;
                    for (int y = 0; y < GTileH; y++) if (mask[y * GTileW + x] > 0.6f) { bottom = y; break; }
                    if (bottom < 0) continue;
                    int len = 10 + rnd.Next(70);
                    float w = 1.6f + (float)rnd.NextDouble() * 1.8f;
                    GStroke(fillMask, new Vector2(x, bottom + 2), new Vector2(x + (float)rnd.NextDouble() * 2f - 1f, Mathf.Max(2, bottom - len)), w);
                    GStroke(fillMask, new Vector2(x, Mathf.Max(2, bottom - len)), new Vector2(x, Mathf.Max(2, bottom - len)), w * 1.6f);
                }
            float[] outer = outline ? GDilate(fillMask, 7) : fillMask;
            float[] mist = GDilate(fillMask, 16);
            var c = new Color[n];
            for (int y = 0; y < GTileH; y++)
            for (int x = 0; x < GTileW; x++)
            {
                int i = y * GTileW + x;
                float noise = SFbm(x / (float)GTileW, y / (float)GTileH, 24, 7 + (x / GTileW), 3);
                float grain = (float)rnd.NextDouble();
                // shadow: outline shifted right-down
                int sx = x - 7, sy = y + 7;
                float shadow = sx >= 0 && sy < GTileH ? outer[sy * GTileW + sx] : 0f;
                var col = new Color(0f, 0f, 0f, 0f);
                if (shadow > 0f) col = new Color(0.02f, 0.02f, 0.025f, shadow * 0.55f);
                // overspray: sparse speckles around the shapes
                if (mist[i] > 0f && grain < 0.06f && col.a < 0.1f) col = new Color(fill.r, fill.g, fill.b, 0.35f);
                if (outline && outer[i] > 0f) col = Color.Lerp(col, new Color(line.r, line.g, line.b, 1f), outer[i]);
                if (fillMask[i] > 0f)
                {
                    var f = Color.Lerp(fill2, fill, y / (float)GTileH);
                    // shine streak: inside the letter but not just below its top edge
                    int up = Mathf.Min(GTileH - 1, y + 6);
                    if (mask[i] > 0.5f && mask[up * GTileW + x] < 0.3f) f = Color.Lerp(f, Color.white, 0.55f);
                    f = Shade(f, 0.88f + 0.2f * noise);
                    col = Color.Lerp(col, new Color(f.r, f.g, f.b, 1f), fillMask[i]);
                }
                // worn paint: the wall shows through a little
                col.a *= Mathf.Clamp01(0.78f + 0.3f * noise + 0.1f * grain);
                c[i] = col;
            }
            return c;
        }
    }
}
