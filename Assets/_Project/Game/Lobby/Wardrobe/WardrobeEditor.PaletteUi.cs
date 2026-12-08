using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, building the colour palette popup (WardrobeEditor.Palette.cs has the logic): a dark blocker
    /// over the whole screen (click = close), the window right under the tabs with the 14 x 7 grid of ready colours,
    /// the saturation / brightness square + hue bar (textures made here, HideFlags.DontSave, freed in DestroyPalette),
    /// the colour now / before, its code and GOTOWE.
    /// </summary>
    public partial class WardrobeEditor
    {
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
    }
}
