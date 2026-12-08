using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, the colour palette of a wearable: a popup over the panel (opened by the big colour square of
    /// the slot) with 98 ready colours (greys, the colour wheel in five brightness / saturation rows, skin, browns,
    /// beige and denim) and an exact pick: a saturation / brightness square + a hue bar (HSV, dragged with the mouse,
    /// textures made here), the colour now and before (click = back to it) and its #RRGGBB code. Every change shows on
    /// the character at once; one drag = one undo step. Closes with GOTOWE, X, a click next to it or Esc (only the
    /// palette). The colour it ends with goes to the front of the "ostatnio użyte" row.
    /// </summary>
    public partial class WardrobeEditor
    {
        public const int RecentMax = 8, PaletteCols = 14;
        private const float PalW = 680f, PalH = 800f, PalCell = 40f, PalStep = 44.5f, PalSv = 230f;

        private static readonly List<Color32> _recent = new List<Color32>();
        private static Color32[] _palColors;

        private RectTransform _palRoot, _svRect, _hueRect, _svMark, _hueMark;
        private Texture2D _svTex, _hueTex;
        private Image _palNow;
        private Image _palBefore;
        private Text _palTitle, _palHex;
        private CardParts[] _palCells;
        private bool _palOpen, _palWasDown, _palUndoPending;
        private int _palDrag; // 0 none, 1 the SV square, 2 the hue bar
        private WearSlot _palSlot;
        private Color32 _palStart;
        private float _h, _s, _v, _svHue = -1f;

        public bool PaletteOpen => _palOpen;
        /// <summary>Tests: the left button state used instead of the mouse (null = the real mouse).</summary>
        public bool? TestPress;
        /// <summary>Undo steps pushed since the editor opened (the stack itself is capped at 60; tests).</summary>
        public int UndoCount => _undoPushes;
        public int PaletteSize => PaletteColors.Length;
        public Color32 PaletteColor(int i) => PaletteColors[i];
        public IReadOnlyList<Color32> RecentColors => _recent;

        /// <summary>The ready colours: greys, 14 hues x 5 rows, skin / browns / beige / denim.</summary>
        private static Color32[] PaletteColors
        {
            get
            {
                if (_palColors != null) return _palColors;
                var list = new List<Color32>();
                for (int i = 0; i < PaletteCols; i++)
                {
                    float g = Mathf.Lerp(1f, 0.07f, i / (float)(PaletteCols - 1));
                    list.Add((Color32)new Color(g, g, g, 1f));
                }
                float[] hues = { 0, 15, 30, 45, 58, 80, 120, 155, 180, 200, 220, 245, 275, 320 };
                (float s, float v)[] rows = { (0.28f, 1f), (0.58f, 0.98f), (0.88f, 0.92f), (0.85f, 0.62f), (0.75f, 0.36f) };
                foreach (var (s, v) in rows)
                    foreach (float h in hues)
                        list.Add((Color32)Color.HSVToRGB(h / 360f, s, v));
                int[] earth = { 0xffe0c4, 0xf3c9a0, 0xe0ac69, 0xc68642, 0x8d5524, 0x5c3a21, 0xefe3c8, 0xd8c3a0, 0xb08d57, 0x7a5230, 0x4a3020, 0x8fa9c9, 0x4f6f9f, 0x2b3f66 };
                foreach (int e in earth) list.Add(KlocekWear.Hex(e));
                return _palColors = list.ToArray();
            }
        }

        private static void EnsureRecent()
        {
            if (_recent.Count > 0) return;
            foreach (int i in new[] { 0, 2, 4, 7, 9, 11, 13, 15 }) _recent.Add(KlocekWear.Swatches[i]);
        }

        private static void AddRecent(Color32 c)
        {
            c.a = 255;
            for (int i = _recent.Count - 1; i >= 0; i--) if (Same(_recent[i], c)) _recent.RemoveAt(i);
            _recent.Insert(0, c);
            while (_recent.Count > RecentMax) _recent.RemoveAt(_recent.Count - 1);
        }

        // ================================================================ open / close

        /// <summary>Opens the palette for the current slot (nothing when the slot is empty). Also tests.</summary>
        public void OpenPalette()
        {
            if (_canvas == null || _work == null || _tab == Tab.Face) return;
            var slot = CurrentSlot;
            if (_work.Items[(int)slot] == 0) return;
            if (_palRoot == null) BuildPalette();
            _palSlot = slot;
            _palStart = _work.Colors[(int)slot];
            _palStart.a = 255;
            SetHsvFrom(_palStart);
            _palTitle.text = "KOLOR:  " + KlocekWear.SlotNames[(int)slot].ToUpperInvariant() + " - " + KlocekWear.ItemName(slot, _work.Items[(int)slot]);
            _palRoot.gameObject.SetActive(true);
            _palRoot.SetAsLastSibling();
            _palOpen = true;
            _palDrag = 0;
            _palWasDown = true; // the click that opened it is not a press inside
            RefreshPalette();
        }

        /// <summary>Closes the palette (GOTOWE, X, a click next to it, Esc); the colour it ends with goes to "ostatnio użyte".</summary>
        public void ClosePalette()
        {
            if (!_palOpen) return;
            _palOpen = false;
            _palDrag = 0;
            if (_palRoot != null) _palRoot.gameObject.SetActive(false);
            if (_work != null && _work.Items[(int)_palSlot] > 0)
            {
                Color32 c = _work.Colors[(int)_palSlot];
                if (!Same(c, _palStart)) AddRecent(c);
            }
        }

        private void DestroyPalette()
        {
            _palOpen = false;
            _palDrag = 0;
            _palRoot = null; // destroyed with the canvas
            _palCells = null;
            if (_svTex != null) Destroy(_svTex);
            if (_hueTex != null) Destroy(_hueTex);
            _svTex = _hueTex = null;
            _svHue = -1f;
        }

        // ================================================================ picking

        /// <summary>A ready colour from the grid (one undo step; also tests).</summary>
        public void PickPaletteCell(int i)
        {
            if (!_palOpen || i < 0 || i >= PaletteColors.Length) return;
            PickColor(_palSlot, PaletteColors[i]);
            SetHsvFrom(PaletteColors[i]);
        }

        /// <summary>Tests: an exact HSV colour as if dragged (one undo step).</summary>
        public void SetPaletteHsv(float h, float s, float v)
        {
            if (!_palOpen) return;
            _palUndoPending = true;
            _h = Mathf.Clamp(h, 0f, 0.999f);
            _s = Mathf.Clamp01(s);
            _v = Mathf.Clamp01(v);
            ApplyHsv();
        }

        /// <summary>Screen point of a saturation / brightness in the square (tests drag through it).</summary>
        public Vector2 PaletteSvPoint(float s, float v) => RectPoint(_svRect, new Vector2(s, v));

        /// <summary>Screen point of a hue on the bar.</summary>
        public Vector2 PaletteHuePoint(float h) => RectPoint(_hueRect, new Vector2(0.5f, h));

        private static Vector2 RectPoint(RectTransform rt, Vector2 uv)
        {
            if (rt == null) return new Vector2(-1f, -1f);
            Rect r = rt.rect;
            return RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(new Vector3(r.xMin + r.width * uv.x, r.yMin + r.height * uv.y, 0f)));
        }

        private void SetHsvFrom(Color32 c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (s > 0.001f && v > 0.001f) _h = Mathf.Min(h, 0.999f); // greys keep the hue they had
            _s = s;
            _v = v;
        }

        private void ApplyHsv()
        {
            Color32 c = Color.HSVToRGB(_h, _s, _v);
            if (SetWearColor(_palSlot, c, _palUndoPending)) _palUndoPending = false;
        }

        /// <summary>Every frame: dragging in the square / on the bar (one undo step per drag), the popup's state.</summary>
        private void TickPalette()
        {
            if (!_palOpen || _palRoot == null) return;
            var mouse = Mouse.current;
            Vector2 p = TestPointer ?? (mouse != null ? mouse.position.ReadValue() : new Vector2(-1f, -1f));
            bool down = TestPress ?? (mouse != null && mouse.leftButton.isPressed);
            bool pressed = down && !_palWasDown;
            _palWasDown = down;
            if (pressed)
            {
                if (Inside(_svRect, p, out _)) _palDrag = 1;
                else if (Inside(_hueRect, p, out _)) _palDrag = 2;
                if (_palDrag != 0) _palUndoPending = true;
            }
            if (!down) _palDrag = 0;
            if (_palDrag != 0)
            {
                Inside(_palDrag == 1 ? _svRect : _hueRect, p, out Vector2 uv);
                uv = new Vector2(Mathf.Clamp01(uv.x), Mathf.Clamp01(uv.y));
                if (_palDrag == 1) { _s = uv.x; _v = uv.y; }
                else _h = Mathf.Min(uv.y, 0.999f);
                ApplyHsv();
            }
            RefreshPalette();
        }

        private static bool Inside(RectTransform rt, Vector2 screen, out Vector2 uv)
        {
            uv = Vector2.zero;
            if (rt == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, screen, null, out var local)) return false;
            Rect r = rt.rect;
            uv = new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
            return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
        }

        private void RefreshPalette()
        {
            if (_work == null || _palCells == null) return;
            Color32 c = _work.Colors[(int)_palSlot];
            c.a = 255;
            if (!Mathf.Approximately(_svHue, _h)) RedrawSatVal();
            _palNow.color = c;
            _palBefore.color = _palStart;
            _palHex.text = "#" + ColorUtility.ToHtmlStringRGB(c);
            var cols = PaletteColors;
            for (int i = 0; i < _palCells.Length; i++) Highlight(_palCells[i], Same(cols[i], c));
            Rect sv = _svRect.rect, hb = _hueRect.rect;
            _svMark.anchoredPosition = new Vector2(_s * sv.width, _v * sv.height);
            _hueMark.anchoredPosition = new Vector2(hb.width * 0.5f, _h / 0.999f * hb.height);
        }

        /// <summary>The square for the current hue (x = saturation, y = brightness).</summary>
        private void RedrawSatVal()
        {
            _svHue = _h;
            int w = _svTex.width, h = _svTex.height;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = (Color32)Color.HSVToRGB(_h, x / (float)(w - 1), y / (float)(h - 1));
            _svTex.SetPixels32(px);
            _svTex.Apply(false);
        }
    }
}
