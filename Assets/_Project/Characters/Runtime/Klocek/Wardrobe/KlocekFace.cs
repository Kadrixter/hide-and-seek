using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Faces of the Klocek 2.0 model: the four <see cref="FaceFrame"/>s made automatically from a skin's 8x8 face
    /// (scaled to 16x16: eyes found as the non-skin pixels of rows 3..5 get a closed-lid version, the mouth found
    /// in rows 5..7 an opened one), and the composition of an eye frame + a mouth frame into the 16x16 picture shown
    /// on the front of the head. Pixel arrays are rows from the TOP.
    /// </summary>
    public static class KlocekFace
    {
        const int N = KlocekLook.FaceSize;
        const int SkinSize = BlockyMeshBuilder.TextureSize;

        static readonly Dictionary<Texture2D, Color32[][]> ByTexture = new Dictionary<Texture2D, Color32[][]>();
        static readonly Dictionary<Texture2D, Color32> SkinByTexture = new Dictionary<Texture2D, Color32>();
        static Color32[][] defaultFrames;

        /// <summary>The frames made from a skin (cached per texture; the caller must not change them).</summary>
        public static Color32[][] AutoFrames(Texture2D custom, int skinIndex)
        {
            var tex = KlocekPalette.SkinTexture(custom, skinIndex);
            if (tex != null && ByTexture.TryGetValue(tex, out var f)) return f;
            if (tex == null && defaultFrames != null) return defaultFrames;
            Color32[] face8 = tex != null ? ReadFace(tex) : null;
            Color32 skin = KlocekPalette.ColorsFor(custom, skinIndex)[(int)KlocekPalette.Cell.Skin];
            if (face8 == null) face8 = DefaultFace(skin);
            f = Build(face8, skin);
            if (tex != null) { ByTexture[tex] = f; SkinByTexture[tex] = skin; }
            else defaultFrames = f;
            return f;
        }

        /// <summary>Skin tone of a skin (the palette's skin cell).</summary>
        public static Color32 SkinTone(Texture2D custom, int skinIndex) => KlocekPalette.ColorsFor(custom, skinIndex)[(int)KlocekPalette.Cell.Skin];

        /// <summary>Copy of the auto frames (to start drawing from).</summary>
        public static Color32[][] CopyOfAuto(Texture2D custom, int skinIndex)
        {
            var src = AutoFrames(custom, skinIndex);
            var r = new Color32[KlocekLook.FrameCount][];
            for (int i = 0; i < r.Length; i++) r[i] = (Color32[])src[i].Clone();
            return r;
        }

        /// <summary>Eye frame (transparent = <paramref name="skin"/>) with the mouth frame over it, into <paramref name="dst"/>.</summary>
        public static void Compose(Color32[] eyes, Color32[] mouth, Color32 skin, Color32[] dst)
        {
            for (int i = 0; i < KlocekLook.FacePixels; i++)
            {
                Color32 c = eyes != null && eyes[i].a >= 128 ? eyes[i] : skin;
                if (mouth != null && mouth[i].a >= 128) c = mouth[i];
                c.a = 255;
                dst[i] = c;
            }
        }

        /// <summary>Writes rows-from-top pixels into a 16x16 texture (whose rows start at the bottom).</summary>
        public static void Upload(Texture2D tex, Color32[] top, Color32[] scratch)
        {
            for (int y = 0; y < N; y++) System.Array.Copy(top, y * N, scratch, (N - 1 - y) * N, N);
            tex.SetPixels32(scratch);
            tex.Apply(false, false);
        }

        public static Texture2D NewTexture(string name) => new Texture2D(N, N, TextureFormat.RGBA32, false)
        {
            name = name,
            hideFlags = HideFlags.DontSave,
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 0,
        };

        // ------------------------------------------------------------------ automatic frames

        static Color32[] DefaultFace(Color32 skin)
        {
            var f = new Color32[64];
            Color32 dark = new Color32(0x2a, 0x23, 0x20, 255), mouth = new Color32(0xa8, 0x70, 0x5c, 255), hair = new Color32(0x2c, 0x24, 0x20, 255);
            for (int i = 0; i < 64; i++) f[i] = i < 16 ? hair : skin;
            f[4 * 8 + 2] = dark;
            f[4 * 8 + 5] = dark;
            f[6 * 8 + 3] = mouth;
            f[6 * 8 + 4] = mouth;
            return f;
        }

        static Color32[][] Build(Color32[] face8, Color32 skin)
        {
            face8 = (Color32[])face8.Clone();
            KlocekPalette.StripHair(face8, 0, skin, true); // no hair on Klocek, also not on the drawn face
            var open = new Color32[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++) open[y * N + x] = face8[(y / 2) * 8 + x / 2];

            // Eyes: non-skin pixels of rows 3..5 (8x8), columns 0..7, that are not part of the hair line.
            var eye = new bool[64];
            for (int y = 3; y <= 5; y++)
            for (int x = 0; x < 8; x++)
                if (Distance(face8[y * 8 + x], skin) > 48f) eye[y * 8 + x] = true;
            // A whole row of "not skin" is a hair fringe / band, not eyes.
            for (int y = 3; y <= 5; y++)
            {
                int n = 0;
                for (int x = 0; x < 8; x++) if (eye[y * 8 + x]) n++;
                if (n >= 7) for (int x = 0; x < 8; x++) eye[y * 8 + x] = false;
            }

            var closed = (Color32[])open.Clone();
            Color32 lid = Color32.Lerp(skin, new Color32(0, 0, 0, 255), 0.12f);
            Color32 lash = Darkest(face8, eye, skin);
            for (int x = 0; x < 8; x++)
            {
                int bottom = -1;
                for (int y = 3; y <= 5; y++)
                    if (eye[y * 8 + x])
                    {
                        bottom = y;
                        for (int sy = 0; sy < 2; sy++)
                        for (int sx = 0; sx < 2; sx++) closed[(y * 2 + sy) * N + x * 2 + sx] = lid;
                    }
                if (bottom >= 0)
                    for (int sx = 0; sx < 2; sx++) closed[(bottom * 2 + 1) * N + x * 2 + sx] = lash;
            }

            // Mouth: non-skin pixels of rows 5..7 not taken by the eyes. The open mouth drops it by 2 px (16 grid):
            // lip colour on top, dark inside, a lighter lower lip.
            var mouthClosed = new Color32[N * N];
            var mouthOpen = new Color32[N * N];
            int minX = 99, maxX = -1, minY = 99, maxY = -1;
            for (int y = 5; y <= 7; y++)
            for (int x = 1; x < 7; x++)
            {
                if (eye[y * 8 + x] || Distance(face8[y * 8 + x], skin) <= 40f) continue;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            if (maxX < 0) { minX = 3; maxX = 4; minY = maxY = 6; }
            int x0 = minX * 2, x1 = maxX * 2 + 1, y0 = maxY * 2;
            Color32 inside = new Color32(0x3a, 0x12, 0x14, 255), tongue = new Color32(0xc8, 0x5a, 0x5e, 255), lower = Color32.Lerp(skin, new Color32(0x9a, 0x50, 0x48, 255), 0.55f);
            int y1 = Mathf.Min(N - 1, y0 + 3);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Color32 c = y == y1 ? lower : y == y1 - 1 && x > x0 && x < x1 ? tongue : inside;
                mouthOpen[y * N + x] = c;
            }
            return new[] { open, closed, mouthClosed, mouthOpen };
        }

        static Color32 Darkest(Color32[] face8, bool[] mask, Color32 skin)
        {
            Color32 best = Color32.Lerp(skin, new Color32(0, 0, 0, 255), 0.7f);
            float lum = 999f;
            for (int i = 0; i < 64; i++)
            {
                if (!mask[i]) continue;
                Color32 c = face8[i];
                float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                if (l < lum) { lum = l; best = c; }
            }
            return best;
        }

        static float Distance(Color32 a, Color32 b)
        {
            float dr = a.r - b.r, dg = a.g - b.g, db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        /// <summary>The 8x8 face (front of the head, hat layer over it), rows from the top; null when not a 64x64 skin.</summary>
        static Color32[] ReadFace(Texture2D tex)
        {
            if (tex.width != SkinSize || tex.height != SkinSize) return null;
            Color32[] raw;
            if (tex.isReadable) raw = tex.GetPixels32();
            else
            {
                var rt = RenderTexture.GetTemporary(SkinSize, SkinSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var prev = RenderTexture.active;
                Graphics.Blit(tex, rt);
                RenderTexture.active = rt;
                var copy = new Texture2D(SkinSize, SkinSize, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, SkinSize, SkinSize), 0, 0);
                copy.Apply(false);
                RenderTexture.active = prev;
                RenderTexture.ReleaseTemporary(rt);
                raw = copy.GetPixels32();
                Object.Destroy(copy);
            }
            Color32 Px(int x, int yTop) => raw[(SkinSize - 1 - yTop) * SkinSize + x];
            var f = new Color32[64];
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                Color32 b = Px(8 + x, 8 + y), o = Px(40 + x, 8 + y);
                f[y * 8 + x] = o.a >= 128 ? new Color32(o.r, o.g, o.b, 255) : new Color32(b.r, b.g, b.b, 255);
            }
            return f;
        }
    }
}
