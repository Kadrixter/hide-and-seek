using HideAndSeek.Characters;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, the Głowa / Tułów / Spodnie / Buty pages: "Brak" + up to 21 wearables of the slot as 3D tiles
    /// (6 x 4, WardrobeEditor.Tiles.cs), then the colour of the chosen one: a big square with the current colour (click =
    /// the palette popup, WardrobeEditor.Palette.cs) and a row of the last used colours. Every click shows at once on
    /// the character.
    /// </summary>
    public partial class WardrobeEditor
    {
        public const int TileCols = 6;
        private const float TileW = 102f, TileH = 134f, TileGap = 9.6f, TilesY = 166f;

        private Text _wearTitle, _wearInfo, _colorLabel, _colorHex, _colorOpen;
        private CardParts _colorCard;
        private Image _colorChip;
        private readonly CardParts[] _recentCards = new CardParts[RecentMax];
        private readonly Image[] _recentChips = new Image[RecentMax];

        private WearSlot CurrentSlot => _tab switch
        {
            Tab.Head => WearSlot.Head,
            Tab.Legs => WearSlot.Legs,
            Tab.Feet => WearSlot.Feet,
            _ => WearSlot.Torso,
        };

        private void BuildWearPage(RectTransform page)
        {
            EnsureRecent();
            _wearTitle = Label(page, "", 30, 112, 660, 44, 30, UiKit.Text, TextAnchor.MiddleLeft, true);
            BuildTiles(page, 30f, TilesY, TileCols, TileW, TileH, TileGap);

            // Colour: the big square (opens the palette) + the last used colours.
            float y = TilesY + 4 * TileH + 3 * TileGap + 16f;
            _colorLabel = Label(page, "KOLOR", 30, y, 300, 30, 20, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            Label(page, "OSTATNIO UŻYTE", 152, y, 400, 30, 20, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            _colorCard = Card(page, null, 30, y + 36, 106, 106, OpenPalette);
            _colorChip = UiKit.Image("Chip", _colorCard.Bg.transform, Color.gray);
            _colorChip.rectTransform.Stretch(9f);
            _colorChip.raycastTarget = false;
            var open = _colorOpen = UiKit.Label("Open", _colorCard.Bg.transform, "PALETA", 14, TextAnchor.LowerCenter, Color.white, FontStyle.Normal);
            open.font = UiFonts.Bold;
            open.AddDrop(1.5f, 0.9f);
            open.raycastTarget = false;
            open.rectTransform.Stretch(13f);
            for (int i = 0; i < RecentMax; i++)
            {
                int k = i;
                _recentCards[i] = Card(page, null, 152 + i * 66, y + 36, 58, 58, () => PickRecent(k));
                _recentChips[i] = UiKit.Image("Chip", _recentCards[i].Bg.transform, Color.gray);
                _recentChips[i].rectTransform.Stretch(6f);
                _recentChips[i].raycastTarget = false;
            }
            _colorHex = Label(page, "", 152, y + 100, 540, 42, 18, UiKit.TextDim, TextAnchor.MiddleLeft);
            _wearInfo = Label(page, "", 30, y + 154, 660, 60, 18, UiKit.TextDim, TextAnchor.UpperLeft);
        }

        private void ShowWearSlot()
        {
            var slot = CurrentSlot;
            ShowTiles(slot);
            _wearInfo.text = slot switch
            {
                WearSlot.Head => "Nakrycia głowy ruszają się razem z głową (w przygotowaniu: nowe, gładkie modele).",
                WearSlot.Torso => "Rękawy idą za ramionami i łokciami, więc ubranie pasuje w każdej animacji.",
                WearSlot.Legs => "Nogawki zginają się z kolanami. Ogrodniczki mają szelki pod bluzą.",
                _ => "Buty widać w grze z bliska - a postać chętnie je obejrzy.",
            };
        }

        private void RefreshWearUi()
        {
            if (_work == null) return;
            var slot = CurrentSlot;
            int item = _work.Items[(int)slot];
            _wearTitle.text = KlocekWear.SlotNames[(int)slot].ToUpperInvariant() + ":  " + KlocekWear.ItemName(slot, item);
            for (int i = 0; i < _tiles.Length; i++) if (_tiles[i] != null) Highlight(_tiles[i].Card, i == item);
            Color32 c = _work.Colors[(int)slot];
            c.a = 255;
            bool any = item > 0;
            _colorCard.Button.interactable = any;
            _colorOpen.enabled = any;
            _wearTitle.enabled = !_palOpen; // the palette window covers it (no text showing through its edge)
            _colorChip.color = any ? (Color)c : new Color(1f, 1f, 1f, 0.08f);
            _colorHex.text = any ? "#" + ColorUtility.ToHtmlStringRGB(c) + "    kliknij kwadrat - cała paleta" : "Najpierw wybierz rzecz, potem kolor.";
            for (int i = 0; i < RecentMax; i++)
            {
                bool has = i < _recent.Count;
                _recentCards[i].Bg.gameObject.SetActive(has);
                if (!has) continue;
                _recentChips[i].color = (Color)_recent[i];
                _recentCards[i].Button.interactable = any;
                Highlight(_recentCards[i], any && Same(_recent[i], c));
            }
        }

        /// <summary>Puts on item <paramref name="item"/> (0 = nothing) in the current slot (also tests).</summary>
        public void PickItem(int item) => PickItem(CurrentSlot, item);

        public void PickItem(WearSlot slot, int item)
        {
            if (_work == null) return;
            PushUndo();
            _work.SetItem(slot, item);
            LookChanged();
            Status(item > 0 ? KlocekWear.ItemName(slot, item) : "Bez " + (slot == WearSlot.Head ? "czapki" : slot == WearSlot.Feet ? "butów" : "ubrania"));
        }

        /// <summary>Colour swatch <paramref name="swatch"/> for the current slot (also tests).</summary>
        public void PickColor(int swatch) => PickColor(CurrentSlot, KlocekWear.Swatches[Mathf.Clamp(swatch, 0, KlocekWear.Swatches.Length - 1)]);

        /// <summary>Any colour for a slot (one undo step; nothing when the slot is empty).</summary>
        public void PickColor(WearSlot slot, Color32 color) => SetWearColor(slot, color, true);

        /// <summary>Sets the colour of a slot (true = it changed); <paramref name="undoStep"/> = false while a palette drag goes on.</summary>
        private bool SetWearColor(WearSlot slot, Color32 color, bool undoStep)
        {
            if (_work == null || _work.Items[(int)slot] == 0) return false;
            color.a = 255;
            if (Same(_work.Colors[(int)slot], color)) return false;
            if (undoStep) PushUndo();
            _work.Colors[(int)slot] = color;
            LookChanged();
            return true;
        }

        /// <summary>A colour from the "ostatnio użyte" row (also tests).</summary>
        public void PickRecent(int i)
        {
            if (i < 0 || i >= _recent.Count) return;
            PickColor(CurrentSlot, _recent[i]);
        }
    }
}
