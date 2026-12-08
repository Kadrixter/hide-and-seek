using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Body area a Klocek 2.0 wearable covers (one item per slot).</summary>
    public enum WearSlot : byte { Head, Torso, Legs, Feet }

    /// <summary>
    /// Colours a wearable box can take: the first three follow the colour the player picked for the slot
    /// (<see cref="Main"/>, a darker and a lighter shade), the rest are fixed (stripes, soles, buckles), except
    /// <see cref="Skin"/> = the skin tone of the wearer's own palette (bare legs under shorts, feet in flip-flops).
    /// </summary>
    public enum WearTone : byte
    {
        Main, Dark, Light, White, Black, Gray, Yellow, Orange, Red, Silver, Gold, Brown, Skin, Denim, Green, Pink,
        // Second batch. Deep / Pale / Accent follow the player's colour too (much darker, much lighter, the opposite hue).
        Deep, Pale, Accent, Navy, Cream, Olive, Maroon, Teal, Purple, Sky, Charcoal, Tan, Lime, Glow, Rust, Ice,
    }

    /// <summary>
    /// Surface pattern of a wearable part (a slice of <see cref="KlocekWearPatterns"/>): it shades the part's colour and,
    /// for the two-colour ones (stripes, plaid, camo, dots, stars ...), mixes in a second <see cref="WearTone"/>.
    /// </summary>
    public enum WearTex : byte
    {
        Plain, Cotton, Knit, Denim, Leather, Fur, Metal, Plastic, Rubber, StripesH, StripesV, Plaid, Camo, Dots, Stars, Checker,
        Wool, Mesh, Nordic, Quilt, Lens, Canvas, Cord, Flowers, Tread, Zigzag, Carbon, Felt, Pinstripe, Argyle, Glow, Scales,
        Count,
    }

    /// <summary>
    /// The Klocek 2.0 wardrobe: 4 slots x 13 procedural wearables (<see cref="KlocekWearCatalog"/>) plus "nothing",
    /// each in a colour of the player's choice. Colours come from a tiny per-character atlas (one row per slot, one
    /// texel per <see cref="WearTone"/>), so every wearable of a character shares one material.
    /// </summary>
    public static class KlocekWear
    {
        public const int SlotCount = 4;
        /// <summary>Most wearables a slot can hold (item ids 1..21; 0 = nothing; ids 1..13 keep their meaning from old saves).</summary>
        public const int ItemsPerSlot = 21;
        /// <summary>Wearables really available in a slot (<see cref="ItemsPerSlot"/> is only the upper bound of the ids).</summary>
        public static int ItemCount(WearSlot slot) => KlocekWearCatalog.Count(slot);
        public const int AtlasWidth = 32, AtlasHeight = SlotCount;

        public static readonly string[] SlotNames = { "Głowa", "Tułów", "Spodnie", "Buty" };

        /// <summary>Colours offered in the wardrobe for the main colour of a wearable.</summary>
        public static readonly Color32[] Swatches =
        {
            Hex(0xc0392b), Hex(0xe67e22), Hex(0xf1c40f), Hex(0x7cb342), Hex(0x2e7d32), Hex(0x00897b), Hex(0x29b6f6), Hex(0x1e5bb8),
            Hex(0x1b2a4a), Hex(0x7b3fa0), Hex(0xe86aa6), Hex(0x6d4c33), Hex(0xd8c3a0), Hex(0xececec), Hex(0x7f8790), Hex(0x232427),
        };

        static readonly Color32[] Fixed =
        {
            default, default, default,
            Hex(0xf2f2ee), Hex(0x18181a), Hex(0x6e7277), Hex(0xf4d020), Hex(0xf26b1d), Hex(0xc62828), Hex(0xc8ccd2), Hex(0xe3b23c), Hex(0x5d3f2a),
            default, Hex(0x34548a), Hex(0x2f7d3a), Hex(0xf08cb8),
            default, default, default,
            Hex(0x1c2b4d), Hex(0xf1e6c8), Hex(0x5c6b3a), Hex(0x6e1f2a), Hex(0x1f8a84), Hex(0x6a3fa0), Hex(0x7fc4ee), Hex(0x33363b),
            Hex(0xc8a06a), Hex(0x9bd43a), Hex(0x6dff7a), Hex(0xa8502a), Hex(0xd6eef6),
        };

        /// <summary>The opposite hue of a colour at a similar strength (grays get a warm orange).</summary>
        static Color32 Accent(Color32 m)
        {
            Color.RGBToHSV(m, out float h, out float s, out float v);
            if (s < 0.12f) return Hex(0xf26b1d);
            return Color.HSVToRGB(Mathf.Repeat(h + 0.5f, 1f), Mathf.Clamp(s, 0.45f, 0.9f), Mathf.Clamp(v + 0.15f, 0.55f, 1f));
        }

        static Shader wearShader;

        /// <summary>
        /// Material of the wearables of one character (or of the wardrobe tiles): the KlocekWear shader with the colour
        /// <paramref name="atlas"/> and the shared pattern array. Falls back to the plain Klocek material (flat colours)
        /// when the shader is missing.
        /// </summary>
        public static Material NewMaterial(Texture2D atlas, string name, float gloss = 1f)
        {
            if (wearShader == null) wearShader = Shader.Find("HideAndSeek/KlocekWear");
            Material m;
            if (wearShader != null && SystemInfo.supports2DArrayTextures)
            {
                m = new Material(wearShader);
                m.SetTexture("_PatternTex", KlocekWearPatterns.Texture);
                m.SetFloat("_GlossScale", gloss);
            }
            else
            {
                m = new Material(KlocekPalette.MaterialFor(null, 0));
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.22f);
            }
            m.name = name;
            m.hideFlags = HideFlags.DontSave;
            m.mainTexture = atlas;
            return m;
        }

        public static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>Atlas point of a tone in the row of a slot.</summary>
        public static Vector2 Uv(WearSlot slot, WearTone tone) =>
            new Vector2(((int)tone + 0.5f) / AtlasWidth, ((int)slot + 0.5f) / AtlasHeight);

        /// <summary>Polish name of an item (0 = "Brak").</summary>
        public static string ItemName(WearSlot slot, int item) => KlocekWearCatalog.Name(slot, item);

        /// <summary>Colour the item comes in before the player picks one.</summary>
        public static Color32 DefaultColor(WearSlot slot, int item) => KlocekWearCatalog.DefaultColor(slot, item);

        /// <summary>Writes the atlas pixels (row = slot) for the main colours <paramref name="mains"/> and skin tone <paramref name="skin"/>.</summary>
        public static void FillAtlas(Color32[] px, Color32[] mains, Color32 skin)
        {
            for (int s = 0; s < SlotCount; s++)
            {
                Color32 m = mains != null && s < mains.Length ? mains[s] : Swatches[14];
                m.a = 255;
                for (int t = 0; t < AtlasWidth; t++)
                {
                    Color32 c = t switch
                    {
                        (int)WearTone.Main => m,
                        (int)WearTone.Dark => Color32.Lerp(m, new Color32(0, 0, 0, 255), 0.38f),
                        (int)WearTone.Light => Color32.Lerp(m, new Color32(255, 255, 255, 255), 0.35f),
                        (int)WearTone.Deep => Color32.Lerp(m, new Color32(0, 0, 0, 255), 0.62f),
                        (int)WearTone.Pale => Color32.Lerp(m, new Color32(255, 255, 255, 255), 0.68f),
                        (int)WearTone.Accent => Accent(m),
                        (int)WearTone.Skin => skin,
                        _ => Fixed[t],
                    };
                    c.a = 255;
                    px[s * AtlasWidth + t] = c;
                }
            }
        }
    }
}
