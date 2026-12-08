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

        // ================================================================ building

        private void BuildPalette()
        {
            EnsureRecent();
            _palRoot = UiKit.Rect("Palette", _canvas.transform);
            _palRoot.Stretch();
            var block = UiKit.Image("Outside", _palRoot, new Color(0f, 0f, 0f, 0.42f));
            block.rectTransform.Stretch();
            var bb = block.gameObject.AddComponent<Button>();
            bb.transition = Selectable.Transition.None;
            var nav = bb.navigation;
            nav.mode = Navigation.Mode.None;
            bb.navigation = nav;
            bb.onClick.AddListener(ClosePalette);

            var winImg = UiStyle.Panel("Window", _palRoot, new Color(0.07f, 0.075f, 0.085f, 0.98f));
            var win = winImg.rectTransform;
            // Right under the tabs, over the slot title and the tiles (the tabs stay visible above it).
            win.Place(new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50f, -138f), new Vector2(PalW, PalH));
            UiStyle.SquareBorder("Edge", win, UiStyle.SqBorder);

            _palTitle = Label(win, "KOLOR", 30, 24, PalW - 130, 44, 26, UiKit.Text, TextAnchor.MiddleLeft, true);
            Card(win, "X", PalW - 30 - 50, 22, 50, 50, ClosePalette, 24);

            Label(win, "GOTOWE KOLORY", 30, 78, 400, 28, 18, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            var cols = PaletteColors;
            _palCells = new CardParts[cols.Length];
            for (int i = 0; i < cols.Length; i++)
            {
                int k = i;
                _palCells[i] = Card(win, null, 30 + (i % PaletteCols) * PalStep, 110 + (i / PaletteCols) * PalStep, PalCell, PalCell, () => PickPaletteCell(k));
                var chip = UiKit.Image("Chip", _palCells[i].Bg.transform, cols[i]);
                chip.rectTransform.Stretch(4f);
                chip.raycastTarget = false;
            }
            int rows = (cols.Length + PaletteCols - 1) / PaletteCols;
            float y = 110 + rows * PalStep + 14f;

            Label(win, "DOKŁADNIE", 30, y, 400, 28, 18, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            y += 34f;
            // Saturation / brightness square.
            var svFrame = UiKit.Image("SvFrame", win, new Color(0f, 0f, 0f, 0.6f));
            svFrame.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(26, -(y - 4)), new Vector2(PalSv + 8, PalSv + 8));
            _svRect = UiKit.Rect("SatVal", win);
            _svRect.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -y), new Vector2(PalSv, PalSv));
            _svTex = NewPaletteTex("WardrobeSatVal", 64, 64);
            var sv = _svRect.gameObject.AddComponent<RawImage>();
            sv.texture = _svTex;
            _svMark = Marker(_svRect, new Vector2(18f, 18f));
            // Hue bar.
            var hueFrame = UiKit.Image("HueFrame", win, new Color(0f, 0f, 0f, 0.6f));
            hueFrame.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30 + PalSv + 16, -(y - 4)), new Vector2(44, PalSv + 8));
            _hueRect = UiKit.Rect("Hue", win);
            _hueRect.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30 + PalSv + 20, -y), new Vector2(36, PalSv));
            _hueTex = NewPaletteTex("WardrobeHue", 1, 128);
            var hpx = new Color32[128];
            for (int i = 0; i < hpx.Length; i++) hpx[i] = (Color32)Color.HSVToRGB(i / (float)(hpx.Length - 1) * 0.999f, 1f, 1f);
            _hueTex.SetPixels32(hpx);
            _hueTex.Apply(false);
            var hue = _hueRect.gameObject.AddComponent<RawImage>();
            hue.texture = _hueTex;
            _hueMark = Marker(_hueRect, new Vector2(48f, 8f));

            // Now / before + the code.
            float px = 30 + PalSv + 80;
            Label(win, "TERAZ", px, y, 150, 26, 16, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            Label(win, "BYŁO (klik = wróć)", px + 162, y, 160, 26, 16, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            var nowBg = UiKit.Image("NowBg", win, new Color(0f, 0f, 0f, 0.6f));
            nowBg.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(px, -(y + 30)), new Vector2(150, 100));
            UiStyle.SquareBorder("Edge", nowBg.transform, UiStyle.SqBorder);
            _palNow = UiKit.Image("Now", nowBg.transform, Color.white);
            _palNow.rectTransform.Stretch(6f);
            _palNow.raycastTarget = false;
            var before = Card(win, null, px + 162, y + 30, 120, 100, () =>
            {
                PickColor(_palSlot, _palStart);
                SetHsvFrom(_palStart);
            });
            _palBefore = UiKit.Image("Before", before.Bg.transform, Color.white);
            _palBefore.rectTransform.Stretch(6f);
            _palBefore.raycastTarget = false;
            _palHex = Label(win, "#000000", px, y + 142, 290, 40, 30, UiKit.Text, TextAnchor.MiddleLeft, true);
            Label(win, "Przeciągnij w kwadracie (jasność, nasycenie) i na pasku (barwa).", px, y + 186, 290, 50, 15, UiKit.TextDim, TextAnchor.UpperLeft);

            float by = PalH - 30 - 54;
            Label(win, "Esc albo klik obok - zamknij", 30, by, 360, 54, 16, UiKit.TextDim, TextAnchor.MiddleLeft);
            var done = Card(win, "GOTOWE", PalW - 30 - 200, by, 200, 54, ClosePalette, 22);
            Highlight(done, true);
            _palRoot.gameObject.SetActive(false);
        }

        private static Texture2D NewPaletteTex(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };

        /// <summary>A white-and-black square outline that marks the picked point.</summary>
        private static RectTransform Marker(RectTransform parent, Vector2 size)
        {
            var m = UiKit.Rect("Mark", parent);
            m.anchorMin = m.anchorMax = Vector2.zero;
            m.pivot = new Vector2(0.5f, 0.5f);
            m.sizeDelta = size;
            var outer = UiStyle.SquareBorder("Black", m, new Color(0f, 0f, 0f, 0.9f));
            outer.rectTransform.Stretch(-2f);
            UiStyle.SquareBorder("White", m, Color.white);
            var inner = UiStyle.SquareBorder("Black2", m, new Color(0f, 0f, 0f, 0.9f));
            inner.rectTransform.Stretch(1f);
            return m;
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
