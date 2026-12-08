using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The "Brak" (nothing) tile picture: a soft disc with a ring and a diagonal slash, drawn once as an anti-aliased
    /// white sprite (tinted by the Image), the familiar "none" sign instead of a crossed-out box.
    /// </summary>
    public static class WardrobeNoneIcon
    {
        const int Size = 128;
        static Sprite sprite;

        public static Sprite Get()
        {
            if (sprite != null) return sprite;
            var px = new Color32[Size * Size];
            float c = (Size - 1) * 0.5f, ring = Size * 0.42f, thick = Size * 0.075f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = x - c, dy = y - c, r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Ring, slash (the line y = -x, i.e. top-left to bottom-right) clipped to the inside of the ring.
                    float aRing = Mathf.Clamp01(thick * 0.5f + 0.5f - Mathf.Abs(r - ring));
                    float dist = Mathf.Abs(dx + dy) * 0.70710678f;
                    float aSlash = Mathf.Clamp01(thick * 0.5f + 0.5f - dist) * Mathf.Clamp01(ring - r + 0.5f);
                    float aDisc = r < ring ? 0.16f : 0f;
                    float a = Mathf.Max(Mathf.Max(aRing, aSlash), aDisc);
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = "WardrobeNoneIcon", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            return sprite;
        }
    }
}
