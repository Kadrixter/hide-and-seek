using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Colours of a Klocek 2.0 character, taken from the player's skin (library skin or downloaded Minecraft skin,
    /// 64x64 Minecraft layout) so players stay as different as their skins: the dominant colour of each region
    /// (torso, upper / lower sleeve, hand, upper / lower leg, shoe rows, face, top of the head) becomes one cell of
    /// a 32x16 atlas, and the four sides of the skin's head (with the hat layer: face, hair on the sides and the back)
    /// go in as 8x8 pictures for the sides of the head box.
    /// One atlas + material per skin, shared by every part and every character wearing that skin. Without a usable
    /// skin texture the blueprint's default palette is used (teal shirt, navy trousers, beige shoes).
    /// </summary>
    public static class KlocekPalette
    {
        public enum Cell { Shirt, Sleeve, Forearm, Hand, Pants, Shin, Shoe, Skin, Hair, Count }

        public const int AtlasWidth = 32, AtlasHeight = 16;
        const int Skin = BlockyMeshBuilder.TextureSize;

        static readonly Color32[] Default =
        {
            Hex(0x3f8fa8), Hex(0x3f8fa8), Hex(0xddb08c), Hex(0xddb08c), Hex(0x2f3a48), Hex(0x2f3a48),
            Hex(0xc9c3b5), Hex(0xddb08c), Hex(0x2c2420),
        };

        static readonly Dictionary<Texture2D, Material> ByTexture = new Dictionary<Texture2D, Material>();
        static readonly Dictionary<Texture2D, Color32[]> ColorsByTexture = new Dictionary<Texture2D, Color32[]>();
        static Material defaultMaterial;

        static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>Atlas point of a palette cell (cells are 2x2 texels along the top rows).</summary>
        public static Vector2 CellUv(Cell cell)
        {
            int i = (int)cell;
            return new Vector2((i * 2 + 1f) / AtlasWidth, (AtlasHeight - 1f) / AtlasHeight);
        }

        /// <summary>
        /// Atlas rectangle of one 8x8 head picture along the bottom of the atlas: 0 = front (face), 1 = the character's
        /// right side, 2 = back, 3 = left side.
        /// </summary>
        public static Rect HeadUv(int side)
        {
            const float inset = 0.02f;
            return new Rect((side * 8 + inset) / AtlasWidth, inset / AtlasHeight, (8f - 2f * inset) / AtlasWidth, (8f - 2f * inset) / AtlasHeight);
        }

        /// <summary>The skin texture a character wears (custom Minecraft skin first, then the library skin).</summary>
        public static Texture2D SkinTexture(Texture2D custom, int skinIndex)
        {
            if (custom != null) return custom;
            var skin = SkinLibrary.GetSkin(skinIndex);
            return skin != null ? skin.Texture : null;
        }

        /// <summary>Shared material (palette atlas) for a skin; never null.</summary>
        public static Material MaterialFor(Texture2D custom, int skinIndex)
        {
            var tex = SkinTexture(custom, skinIndex);
            if (tex == null) return defaultMaterial != null ? defaultMaterial : defaultMaterial = Build(null);
            if (ByTexture.TryGetValue(tex, out var m) && m != null) return m;
            m = Build(tex);
            ByTexture[tex] = m;
            return m;
        }

        /// <summary>Palette colours of a skin (index = <see cref="Cell"/>), e.g. for logs / tests.</summary>
        public static Color32[] ColorsFor(Texture2D custom, int skinIndex)
        {
            var tex = SkinTexture(custom, skinIndex);
            if (tex == null) return Default;
            MaterialFor(custom, skinIndex);
            return ColorsByTexture.TryGetValue(tex, out var c) ? c : Default;
        }

        static Material Build(Texture2D skin)
        {
            Color32[] px = skin != null ? ReadPixels(skin) : null;
            var colors = new Color32[(int)Cell.Count];
            var head = new Color32[4 * 64]; // front, right, back, left; each 8x8, rows from the top
            if (px != null) Extract(px, colors, head);
            else DefaultLook(colors, head);
            StripHair(head, 0, colors[(int)Cell.Skin], true);
            for (int side = 1; side < 4; side++) StripHair(head, side * 64, colors[(int)Cell.Skin], false);
            if (skin != null) ColorsByTexture[skin] = colors;

            var atlas = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGBA32, false)
            {
                name = "KlocekAtlas_" + (skin != null ? skin.name : "default"),
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 0,
            };
            var ap = new Color32[AtlasWidth * AtlasHeight];
            for (int i = 0; i < ap.Length; i++) ap[i] = colors[(int)Cell.Skin];
            for (int i = 0; i < colors.Length; i++)
            {
                for (int y = AtlasHeight - 2; y < AtlasHeight; y++)
                for (int x = i * 2; x < i * 2 + 2; x++) ap[y * AtlasWidth + x] = colors[i];
            }
            // Head pictures: row 0 of a picture is its top, the atlas starts at the bottom.
            for (int s = 0; s < 4; s++)
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++) ap[(7 - y) * AtlasWidth + s * 8 + x] = head[s * 64 + y * 8 + x];
            atlas.SetPixels32(ap);
            atlas.Apply(false, true);

            var lib = SkinLibrary.GetSkin(0);
            Material template = lib != null ? lib.Material : null;
            var shader = Shader.Find("Standard");
            var mat = template != null ? new Material(template) : new Material(shader != null ? shader : Shader.Find("Diffuse"));
            mat.name = "Klocek_" + (skin != null ? skin.name : "default");
            mat.hideFlags = HideFlags.DontSave;
            mat.color = Color.white;
            mat.mainTexture = atlas;
            mat.mainTextureScale = Vector2.one;
            mat.mainTextureOffset = Vector2.zero;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.16f);
            return mat;
        }

        /// <summary>
        /// Klocek has no hair: the 8x8 head picture at <paramref name="offset"/> (rows from the top) loses the hair of the skin.
        /// A side or the back becomes plain skin; the face loses its three top rows and any full-width band in the eye
        /// rows (a fringe), so eyes and mouth stay.
        /// </summary>
        public static void StripHair(Color32[] pic, int offset, Color32 skin, bool face)
        {
            if (!face)
            {
                for (int i = 0; i < 64; i++) pic[offset + i] = skin;
                return;
            }
            for (int i = 0; i < 24; i++) pic[offset + i] = skin;
            for (int y = 3; y <= 5; y++)
            {
                int n = 0;
                for (int x = 0; x < 8; x++)
                {
                    Color32 c = pic[offset + y * 8 + x];
                    float dr = c.r - skin.r, dg = c.g - skin.g, db = c.b - skin.b;
                    if (Mathf.Sqrt(dr * dr + dg * dg + db * db) > 48f) n++;
                }
                if (n >= 7) for (int x = 0; x < 8; x++) pic[offset + y * 8 + x] = skin;
            }
        }

        static void DefaultLook(Color32[] colors, Color32[] head)
        {
            for (int i = 0; i < colors.Length; i++) colors[i] = Default[i];
            Color32 skin = colors[(int)Cell.Skin], dark = Hex(0x2a2320), mouth = Hex(0xa8705c);
            for (int i = 0; i < head.Length; i++) head[i] = skin;
            head[4 * 8 + 2] = dark;
            head[4 * 8 + 5] = dark;
            head[6 * 8 + 3] = mouth;
            head[6 * 8 + 4] = mouth;
        }

        // ------------------------------------------------------------------ reading the skin

        /// <summary>Pixels of a 64x64 skin, rows from the TOP (Minecraft order); null when it is not such a texture.</summary>
        static Color32[] ReadPixels(Texture2D tex)
        {
            if (tex.width != Skin || tex.height != Skin) return null;
            Color32[] raw;
            if (tex.isReadable) raw = tex.GetPixels32();
            else
            {
                // Library skins are imported non-readable: copy through a render texture.
                var rt = RenderTexture.GetTemporary(Skin, Skin, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(Skin, Skin, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, Skin, Skin), 0, 0);
                copy.Apply(false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                raw = copy.GetPixels32();
                Object.Destroy(copy);
            }
            var px = new Color32[raw.Length];
            for (int y = 0; y < Skin; y++)
                System.Array.Copy(raw, (Skin - 1 - y) * Skin, px, y * Skin, Skin);
            return px;
        }

        static void Extract(Color32[] px, Color32[] colors, Color32[] head)
        {
            var list = new List<Color32>(512);

            // Base rectangle + the outer layer drawn over it (where that layer is opaque).
            void Add(int x, int y, int w, int h, int ox, int oy)
            {
                for (int j = 0; j < h; j++)
                for (int i = 0; i < w; i++)
                {
                    Color32 b = px[(y + j) * Skin + x + i];
                    Color32 o = ox >= 0 ? px[(oy + j) * Skin + ox + i] : default;
                    list.Add(o.a >= 128 ? new Color32(o.r, o.g, o.b, 255) : new Color32(b.r, b.g, b.b, 255));
                }
            }

            Color32 Take(Color32 fallback)
            {
                Color32 c = list.Count > 0 ? Dominant(list) : fallback;
                list.Clear();
                return c;
            }

            // Limb side strips are 16 px wide (4 faces), rows 0..11 from the shoulder / hip down.
            // Right arm (40,16) + sleeve (40,32), left arm (32,48) + sleeve (48,48); right leg (0,16) + (0,32), left leg (16,48) + (0,48).
            void Strip(bool arm, int row0, int rows)
            {
                if (arm) { Add(40, 20 + row0, 16, rows, 40, 36 + row0); Add(32, 52 + row0, 16, rows, 48, 52 + row0); }
                else { Add(0, 20 + row0, 16, rows, 0, 36 + row0); Add(16, 52 + row0, 16, rows, 0, 52 + row0); }
            }

            Add(16, 20, 24, 12, 16, 36);
            colors[(int)Cell.Shirt] = Take(Default[(int)Cell.Shirt]);
            Strip(true, 0, 6);
            colors[(int)Cell.Sleeve] = Take(colors[(int)Cell.Shirt]);
            Strip(true, 6, 4);
            colors[(int)Cell.Forearm] = Take(colors[(int)Cell.Sleeve]);
            Strip(true, 10, 2);
            Add(48, 16, 4, 4, 48, 32);
            Add(40, 48, 4, 4, 56, 48);
            colors[(int)Cell.Hand] = Take(colors[(int)Cell.Forearm]);
            Strip(false, 0, 6);
            colors[(int)Cell.Pants] = Take(Default[(int)Cell.Pants]);
            Strip(false, 6, 4);
            colors[(int)Cell.Shin] = Take(colors[(int)Cell.Pants]);
            Strip(false, 10, 2);
            Add(8, 16, 4, 4, 8, 32);
            Add(24, 48, 4, 4, 8, 48);
            colors[(int)Cell.Shoe] = Take(colors[(int)Cell.Shin]);
            // A skin without shoes: keep the separate shoe readable.
            if (Distance(colors[(int)Cell.Shoe], colors[(int)Cell.Shin]) < 34f)
                colors[(int)Cell.Shoe] = Color32.Lerp(colors[(int)Cell.Shoe], new Color32(16, 16, 20, 255), 0.45f);

            // Skin: the bare face (below the fringe), base layer only. Hair: top of the head with the hat layer.
            Add(8, 11, 8, 5, -1, -1);
            colors[(int)Cell.Skin] = Take(Default[(int)Cell.Skin]);
            Add(8, 0, 8, 8, 40, 0);
            colors[(int)Cell.Hair] = Take(Default[(int)Cell.Hair]);

            // Head sides with the hat layer, Minecraft strip order right (0), front (8), left (16), back (24) ->
            // atlas order front, right, back, left.
            int[] stripX = { 8, 0, 24, 16 };
            for (int s = 0; s < 4; s++)
            {
                Add(stripX[s], 8, 8, 8, 32 + stripX[s], 8);
                for (int i = 0; i < 64; i++) head[s * 64 + i] = list[i];
                list.Clear();
            }
        }

        static float Distance(Color32 a, Color32 b)
        {
            float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        /// <summary>The most common colour: the fullest 3-bit-per-channel bucket, then the mean of everything close to it.</summary>
        static Color32 Dominant(List<Color32> list)
        {
            var count = new int[512];
            int best = 0;
            foreach (var c in list)
            {
                int k = (c.r >> 5) << 6 | (c.g >> 5) << 3 | (c.b >> 5);
                if (++count[k] > count[best]) best = k;
            }
            float r = 0f, g = 0f, b = 0f;
            int n = 0;
            foreach (var c in list)
            {
                if (((c.r >> 5) << 6 | (c.g >> 5) << 3 | (c.b >> 5)) != best) continue;
                r += c.r; g += c.g; b += c.b; n++;
            }
            var seed = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255);
            r = g = b = 0f;
            n = 0;
            foreach (var c in list)
            {
                if (Distance(c, seed) > 40f) continue;
                r += c.r; g += c.g; b += c.b; n++;
            }
            return n > 0 ? new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 255) : seed;
        }
    }
}
