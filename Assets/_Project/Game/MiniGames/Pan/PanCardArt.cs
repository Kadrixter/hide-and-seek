using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// The cards' look: one atlas texture (5 x 5 tiles: the 24 faces, then the back). Since 2026-12-02 the "Krolewski"
    /// deck (ivory + gold, black faces, J = jopek) from Resources/PanCards.png (generator: Source~/pan_cards_gen.py,
    /// rounded corners in alpha -> cutout material). Fallback if the PNG is missing: the old deck painted
    /// with <see cref="TextureBaker"/> - rank in the corners, suit pips drawn from circles and triangles (no font
    /// glyphs needed), face cards in a coloured frame; the back is dark red with a white frame and a diamond lattice.
    /// Two-sided card meshes (face + back from the same atlas, so one material draws every card) and UV rects for the
    /// HUD.
    /// </summary>
    public static class PanCardArt
    {
        public const int Cols = 5, Rows = 5, Back = 24;
        public const int TileW = 128, TileH = 188;
        /// <summary>Card size (metres; bigger than a real card so it reads from the stools and fits the blocky hands).</summary>
        public const float W = 0.088f, H = 0.13f;

        static Texture2D _atlas;
        static readonly Dictionary<int, Mesh> Meshes = new();
        static readonly Color Red = new(0.78f, 0.08f, 0.1f), Black = new(0.08f, 0.08f, 0.1f), Paper = new(0.97f, 0.96f, 0.92f);

        public static Texture2D Atlas => _atlas != null ? _atlas : (_atlas = Load() ?? Bake());

        static Texture2D Load()
        {
            var t = Resources.Load<Texture2D>("PanCards");
            if (t == null) Debug.LogWarning("[Pan] Resources/PanCards.png missing - baking the old deck");
            return t;
        }

        /// <summary>UV rect of a tile (card id 0..23, or <see cref="Back"/>).</summary>
        public static Rect Uv(int tile)
        {
            int col = tile % Cols, row = tile / Cols;
            return new Rect(col / (float)Cols, 1f - (row + 1) / (float)Rows, 1f / Cols, 1f / Rows);
        }

        static Texture2D Bake()
        {
            float aspect = Cols * TileW / (float)(Rows * TileH);
            var b = new TextureBaker(Cols * TileW, Rows * TileH, new Color(0.18f, 0.18f, 0.2f));
            for (int c = 0; c <= Back; c++)
            {
                var uv = Uv(c);
                float cx = uv.x + uv.width * 0.5f, cy = uv.y + uv.height * 0.5f;
                // Tile size in "height units" (TextureBaker: Rect w = width fraction, h / circle / triangle = height fraction).
                float th = uv.height, tw = uv.width * aspect;
                if (c == Back) { PaintBack(b, cx, cy, uv, th, tw, aspect); continue; }
                b.Rect(cx, cy, uv.width * 0.94f, uv.height * 0.955f, Paper);
                Color col = PanCards.Red(c) ? Red : Black;
                string rank = PanCards.RankName(c);
                float cornerX = uv.x + uv.width * 0.17f, cornerY = uv.y + uv.height * 0.86f;
                b.Text(rank, cornerX, cornerY, th * 0.105f, col);
                Pip(b, PanCards.Suit(c), cornerX, cornerY - th * 0.13f, th * 0.075f, col, aspect);
                b.Text(rank, uv.x + uv.width * 0.83f, uv.y + uv.height * 0.14f, th * 0.105f, col, TextAnchor.MiddleCenter, true, 0f, 180f);
                Pip(b, PanCards.Suit(c), uv.x + uv.width * 0.83f, uv.y + uv.height * 0.27f, th * 0.075f, col, aspect, true);
                int r = PanCards.Rank(c);
                if (r >= 2 && r <= 4)
                {
                    // Face card: tinted frame with the big letter and a pip.
                    b.Rect(cx, cy, uv.width * 0.5f, uv.height * 0.56f, PanCards.Red(c) ? new Color(0.95f, 0.85f, 0.6f) : new Color(0.78f, 0.84f, 0.92f));
                    b.Frame(cx, cy, uv.width * 0.5f, uv.height * 0.56f, th * 0.012f, col);
                    b.Text(rank, cx, cy + th * 0.07f, th * 0.17f, col);
                    Pip(b, PanCards.Suit(c), cx, cy - th * 0.13f, th * 0.1f, col, aspect);
                }
                else if (r == 5) Pip(b, PanCards.Suit(c), cx, cy, th * 0.3f, col, aspect);
                else
                {
                    // 9 / 10: a column of small pips each side and one / two in the middle.
                    float px = uv.width * 0.155f, step = th * 0.14f;
                    for (int i = -2; i <= 1; i++)
                    {
                        float y = cy + (i + 0.5f) * step;
                        Pip(b, PanCards.Suit(c), cx - px, y, th * 0.085f, col, aspect, i < -0.5f);
                        Pip(b, PanCards.Suit(c), cx + px, y, th * 0.085f, col, aspect, i < -0.5f);
                    }
                    if (r == 0) Pip(b, PanCards.Suit(c), cx, cy, th * 0.085f, col, aspect);
                    else
                    {
                        Pip(b, PanCards.Suit(c), cx, cy + step * 0.75f, th * 0.085f, col, aspect);
                        Pip(b, PanCards.Suit(c), cx, cy - step * 0.75f, th * 0.085f, col, aspect, true);
                    }
                }
            }
            var tex = b.Finish("PanCards");
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            return tex;
        }

        static void PaintBack(TextureBaker b, float cx, float cy, Rect uv, float th, float tw, float aspect)
        {
            var deep = new Color(0.45f, 0.06f, 0.07f);
            b.Rect(cx, cy, uv.width * 0.94f, uv.height * 0.955f, Paper);
            b.Rect(cx, cy, uv.width * 0.84f, uv.height * 0.885f, deep);
            b.Frame(cx, cy, uv.width * 0.76f, uv.height * 0.82f, th * 0.012f, new Color(0.95f, 0.88f, 0.75f));
            var dot = new Color(0.62f, 0.12f, 0.12f);
            for (int iy = -4; iy <= 4; iy++)
                for (int ix = -2; ix <= 2; ix++)
                {
                    float x = cx + ix * uv.width * 0.14f + (iy & 1) * uv.width * 0.07f, y = cy + iy * th * 0.085f;
                    if (Mathf.Abs(x - cx) > uv.width * 0.33f) continue;
                    Diamond(b, x, y, th * 0.05f, dot);
                }
            Diamond(b, cx, cy, th * 0.16f, new Color(0.95f, 0.88f, 0.75f));
            Diamond(b, cx, cy, th * 0.11f, deep);
            _ = tw; _ = aspect;
        }

        static void Diamond(TextureBaker b, float x, float y, float size, Color c)
        {
            float h = size * 0.866f;
            b.Triangle(x, y + h / 3f, size, c);
            b.Triangle(x, y - h / 3f, size, c, true);
        }

        /// <summary>A suit pip of height ~<paramref name="s"/> (height units) centred at (x, y).</summary>
        static void Pip(TextureBaker b, int suit, float x, float y, float s, Color c, float aspect, bool flip = false)
        {
            float f = flip ? -1f : 1f, ax = 1f / aspect;
            switch (suit)
            {
                case 0: // heart: two lobes and a point
                    b.Circle(x - 0.24f * s * ax, y + f * 0.16f * s, 0.27f * s, c);
                    b.Circle(x + 0.24f * s * ax, y + f * 0.16f * s, 0.27f * s, c);
                    b.Triangle(x, y + f * (0.14f * s - 0.26f * s), 0.99f * s, c, !flip);
                    break;
                case 1: // diamond
                    b.Triangle(x, y + 0.2f * s, 0.7f * s, c);
                    b.Triangle(x, y - 0.2f * s, 0.7f * s, c, true);
                    break;
                case 2: // club: three balls and a foot
                    b.Circle(x, y + f * 0.22f * s, 0.23f * s, c);
                    b.Circle(x - 0.24f * s * ax, y - f * 0.06f * s, 0.23f * s, c);
                    b.Circle(x + 0.24f * s * ax, y - f * 0.06f * s, 0.23f * s, c);
                    b.Triangle(x, y - f * 0.3f * s, 0.36f * s, c, flip);
                    break;
                default: // spade: an upside-down heart and a foot
                    b.Circle(x - 0.24f * s * ax, y - f * 0.08f * s, 0.25f * s, c);
                    b.Circle(x + 0.24f * s * ax, y - f * 0.08f * s, 0.25f * s, c);
                    b.Triangle(x, y + f * (0.16f * s), 0.94f * s, c, flip);
                    b.Triangle(x, y - f * 0.33f * s, 0.34f * s, c, flip);
                    break;
            }
        }

        /// <summary>
        /// Two-sided card mesh, lying in the XY plane, face towards -Z (like a quad), the back towards +Z; origin at the
        /// card centre. <paramref name="face"/> = card id, or <see cref="Back"/> for a card shown back on both sides.
        /// </summary>
        public static Mesh Card(int face)
        {
            if (Meshes.TryGetValue(face, out var m) && m != null) return m;
            var f = Uv(face);
            var bk = Uv(Back);
            float w = W * 0.5f, h = H * 0.5f, t = 0.0004f;
            m = new Mesh { name = "PanCard" + face };
            m.vertices = new[]
            {
                new Vector3(-w, -h, -t), new Vector3(-w, h, -t), new Vector3(w, h, -t), new Vector3(w, -h, -t),
                new Vector3(w, -h, t), new Vector3(w, h, t), new Vector3(-w, h, t), new Vector3(-w, -h, t),
            };
            m.uv = new[]
            {
                new Vector2(f.xMin, f.yMin), new Vector2(f.xMin, f.yMax), new Vector2(f.xMax, f.yMax), new Vector2(f.xMax, f.yMin),
                new Vector2(bk.xMin, bk.yMin), new Vector2(bk.xMin, bk.yMax), new Vector2(bk.xMax, bk.yMax), new Vector2(bk.xMax, bk.yMin),
            };
            m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back, Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7 };
            m.RecalculateBounds();
            Meshes[face] = m;
            return m;
        }

        /// <summary>
        /// Card material: the atlas, a touch of emission so the faces stay readable in the dim garage; alpha cutout
        /// for the rounded corners (Standard "Cutout" mode).
        /// </summary>
        public static Material CardMaterial(TableKit kit)
        {
            var m = kit.Mat(Color.white, 0f, 0.35f, Atlas);
            m.SetFloat("_Mode", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(0.16f, 0.16f, 0.15f));
            m.SetTexture("_EmissionMap", Atlas);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }
    }
}
