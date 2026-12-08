using System;
using System.Collections.Generic;
using HideAndSeek.Audio;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor UI (uGUI in the game's dark style): the panel on the right with the five tabs and the page of
    /// the current tab, the title and hints top left, Domyślne / Wyjdź and the autosave state bottom left; the colour
    /// palette pops up over the panel (WardrobeEditor.Palette.cs); the rest of the screen is the 3D view of the character.
    /// </summary>
    public partial class WardrobeEditor
    {
        public static readonly string[] TabNames = { "Twarz", "Głowa", "Tułów", "Spodnie", "Buty" };

        private static readonly Color CardColor = new Color(1f, 1f, 1f, 0.06f);
        private static readonly Color CardOn = new Color(UiKit.ButtonHover.r, UiKit.ButtonHover.g, UiKit.ButtonHover.b, 0.32f);
        private static readonly Color BorderOn = new Color(UiKit.ButtonHover.r, UiKit.ButtonHover.g, UiKit.ButtonHover.b, 1f);

        private Canvas _canvas;
        private RectTransform _panel, _facePage, _wearPage;
        private readonly List<(Image bg, Image border)> _tabCards = new List<(Image, Image)>();
        private Text _status;
        private float _statusUntil;

        /// <summary>A clickable card: background, border (lit when selected), centred label.</summary>
        private struct CardParts
        {
            public Button Button;
            public Image Bg, Border;
            public Text Label;
        }

        private CardParts Card(Transform parent, string text, float x, float y, float w, float h, Action click, int font = 22)
        {
            var bg = UiKit.Image("Card", parent, CardColor);
            bg.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            var b = bg.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() =>
            {
                GameAudio.Play2D(GameSfx.UiClick, 0.7f);
                click?.Invoke();
            });
            var border = UiStyle.SquareBorder("Border", bg.transform, UiStyle.SqBorder);
            border.raycastTarget = false;
            Text t = null;
            if (!string.IsNullOrEmpty(text))
            {
                t = UiKit.Label("Text", bg.transform, text, font, TextAnchor.MiddleCenter, UiKit.Text, FontStyle.Bold);
                t.font = UiFonts.SemiBold;
                t.rectTransform.Stretch(6f);
            }
            return new CardParts { Button = b, Bg = bg, Border = border, Label = t };
        }

        private static void Highlight(CardParts c, bool on)
        {
            c.Bg.color = on ? CardOn : CardColor;
            c.Border.color = on ? BorderOn : UiStyle.SqBorder;
        }

        private Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var t = UiKit.Label("Label", parent, text, size, anchor, color ?? UiKit.Text, bold ? FontStyle.Bold : FontStyle.Normal);
            t.font = bold ? UiFonts.Bold : UiFonts.Medium;
            t.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h));
            return t;
        }

        private void BuildUi()
        {
            DestroyUi();
            _canvas = UiKit.CreateCanvas("WardrobeCanvas", 45, transform);
            var root = (RectTransform)_canvas.transform;

            // Soft dark gradient on the right behind the panel and at the top / bottom-left behind the texts.
            var shade = UiKit.Image("Shade", root, new Color(0f, 0f, 0f, 0.28f));
            shade.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(800, 0));
            shade.raycastTarget = false;

            // Title + hints, top left.
            var title = UiKit.Label("Title", root, "SZAFA", 64, TextAnchor.UpperLeft, UiKit.Text, FontStyle.Bold);
            title.font = UiFonts.Bold;
            title.AddDrop(3f, 0.6f);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -40), new Vector2(700, 80));
            var sub = UiKit.Label("Sub", root, "Klocek 2.0 - wygląd postaci", 26, TextAnchor.UpperLeft, UiKit.ButtonHover, FontStyle.Normal);
            sub.font = UiFonts.SemiBold;
            sub.AddDrop(2f, 0.6f);
            sub.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -118), new Vector2(700, 40));
            var hint = UiKit.Label("Hint", root, "Przeciągnij myszą - obrót postaci      Kółko - przybliżenie      Esc - wyjdź", 20, TextAnchor.UpperLeft, UiKit.TextDim, FontStyle.Normal);
            hint.font = UiFonts.Medium;
            hint.AddDrop(2f, 0.6f);
            hint.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(60, -160), new Vector2(1100, 34));

            _status = UiKit.Label("Status", root, "", 24, TextAnchor.LowerLeft, UiKit.ButtonHover, FontStyle.Bold);
            _status.font = UiFonts.SemiBold;
            _status.AddDrop(2f, 0.6f);
            _status.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(60, 130), new Vector2(900, 40));

            // Domyślne / Wyjdź + the autosave state, bottom left.
            var defaults = Card(root, "DOMYŚLNE", 0, 0, 220, 64, ResetDefaults, 24);
            defaults.Bg.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 48), new Vector2(220, 64));
            var exit = Card(root, "WYJDŹ", 0, 0, 200, 64, Exit, 26);
            exit.Bg.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(292, 48), new Vector2(200, 64));
            Highlight(exit, true);
            _saveLabel = UiKit.Label("SaveState", root, "", 20, TextAnchor.MiddleLeft, UiKit.TextDim, FontStyle.Normal);
            _saveLabel.font = UiFonts.Medium;
            _saveLabel.AddDrop(2f, 0.6f);
            _saveLabel.rectTransform.Place(new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(516, 48), new Vector2(420, 64));

            // Right panel with the tabs.
            var panelImg = UiStyle.Panel("Panel", root, UiKit.Panel);
            _panel = panelImg.rectTransform;
            _panel.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), new Vector2(-30, 0), new Vector2(720, -60));
            _tabCards.Clear();
            for (int i = 0; i < TabNames.Length; i++)
            {
                int tab = i;
                var c = Card(_panel, TabNames[i].ToUpperInvariant(), 24 + i * 135, 36, 129, 58, () => SetTab((Tab)tab), 20);
                _tabCards.Add((c.Bg, c.Border));
            }
            _facePage = UiKit.Rect("FacePage", _panel);
            _facePage.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _wearPage = UiKit.Rect("WearPage", _panel);
            _wearPage.Place(new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            BuildFacePage(_facePage);
            BuildWearPage(_wearPage);
            UiFonts.Apply(root);
            RefreshSaveLabel();
        }

        private void DestroyUi()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
            _canvas = null;
            _saveLabel = null;
            DestroyPalette();
            DestroyTiles();
            _tabCards.Clear();
        }

        private void ShowTab()
        {
            if (_canvas == null) return;
            bool face = _tab == Tab.Face;
            _facePage.gameObject.SetActive(face);
            _wearPage.gameObject.SetActive(!face);
            if (!face) ShowWearSlot();
            else RedrawCanvas();
        }

        private void RefreshAllTabs()
        {
            if (_canvas == null) return;
            ShowTab();
        }

        /// <summary>Short message above the buttons.</summary>
        private void Status(string text)
        {
            if (_status == null) return;
            _status.text = text;
            _statusUntil = Time.unscaledTime + 3f;
        }

        private void RefreshUi()
        {
            if (_canvas == null) return;
            for (int i = 0; i < _tabCards.Count; i++)
            {
                bool on = (int)_tab == i;
                _tabCards[i].bg.color = on ? CardOn : CardColor;
                _tabCards[i].border.color = on ? BorderOn : UiStyle.SqBorder;
            }
            if (_status != null && Time.unscaledTime > _statusUntil && _status.text.Length > 0) _status.text = "";
            if (_tab == Tab.Face) RefreshFaceUi();
            else RefreshWearUi();
        }
    }
}
