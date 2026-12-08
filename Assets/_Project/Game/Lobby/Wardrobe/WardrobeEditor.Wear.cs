using HideAndSeek.Characters;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, the Głowa / Tułów / Spodnie / Buty pages: "Brak" + the 13 wearables of the slot as 3D tiles (WardrobeEditor.Tiles.cs), the
    /// colour of the chosen one from 16 swatches. Every click shows at once on the character.
    /// </summary>
    public partial class WardrobeEditor
    {
        private Text _wearTitle, _wearInfo;
        private readonly CardParts[] _swatchCards = new CardParts[16];
        private Text _colorLabel;

        private WearSlot CurrentSlot => _tab switch
        {
            Tab.Head => WearSlot.Head,
            Tab.Legs => WearSlot.Legs,
            Tab.Feet => WearSlot.Feet,
            _ => WearSlot.Torso,
        };

        private void BuildWearPage(RectTransform page)
        {
            _wearTitle = Label(page, "", 30, 118, 660, 44, 30, UiKit.Text, TextAnchor.MiddleLeft, true);
            BuildTiles(page, 30f, 170f, 5, 124f, 146f, 10f);
            _colorLabel = Label(page, "KOLOR", 30, 640, 660, 40, 24, UiKit.TextDim, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < _swatchCards.Length; i++)
            {
                int sw = i;
                float x = 30 + (i % 8) * 82, y = 684 + (i / 8) * 82;
                _swatchCards[i] = Card(page, null, x, y, 74, 74, () => PickColor(sw));
                var chip = UiKit.Image("Chip", _swatchCards[i].Bg.transform, KlocekWear.Swatches[i]);
                chip.rectTransform.Stretch(8f);
                chip.raycastTarget = false;
            }
            _wearInfo = Label(page, "", 30, 858, 660, 100, 20, UiKit.TextDim, TextAnchor.UpperLeft);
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
            bool any = item > 0;
            _colorLabel.text = any ? "KOLOR" : "KOLOR (najpierw wybierz rzecz)";
            for (int i = 0; i < _swatchCards.Length; i++)
            {
                Color32 s = KlocekWear.Swatches[i];
                Highlight(_swatchCards[i], any && s.r == c.r && s.g == c.g && s.b == c.b);
                _swatchCards[i].Button.interactable = any;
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

        public void PickColor(WearSlot slot, Color32 color)
        {
            if (_work == null || _work.Items[(int)slot] == 0) return;
            PushUndo();
            color.a = 255;
            _work.Colors[(int)slot] = color;
            LookChanged();
        }
    }
}
