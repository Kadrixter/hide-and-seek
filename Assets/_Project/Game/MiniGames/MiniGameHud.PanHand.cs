using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.Net;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// Card table, own hand: a fan of the local player's cards at the bottom of the screen (only this player ever
    /// has them), LMB selects (one card, or three / four of one rank - another rank starts a new selection), the
    /// buttons "Połóż" (only while the selection is a legal move) and "Biorę N". On the player's turn the cards that
    /// cannot be laid now are greyed out, the selected ones stand up.
    /// </summary>
    public sealed partial class MiniGameHud
    {
        const float CardW = 124f, CardH = 182f;

        RectTransform _panHandRoot;
        readonly List<RawImage> _panCards = new();
        readonly List<int> _panCardIds = new();
        Button _panPlayBtn, _panTakeBtn;
        Text _panPlayText, _panTakeText;
        int _panSel, _panHandVersion = -1;
        PanTable _panTable;
        static MiniGameHud _panHud;

        /// <summary>Selected cards (tests).</summary>
        public static int PanSelection => _panHud != null ? _panHud._panSel : 0;

        void BuildPanHand(Transform root)
        {
            _panHud = this;
            _panHandRoot = UiKit.Rect("PanHand", root);
            _panHandRoot.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 66f), new Vector2(1240f, CardH + 50f));
            _panPlayBtn = UiKit.BoxButton("PanPlay", root, "Połóż", PanPlayClick, 26);
            ((RectTransform)_panPlayBtn.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(690f, 150f), new Vector2(230f, 58f));
            _panPlayText = _panPlayBtn.GetComponentInChildren<Text>();
            _panTakeBtn = UiKit.BoxButton("PanTake", root, "Biorę 3", PanTakeClick, 24);
            ((RectTransform)_panTakeBtn.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(690f, 82f), new Vector2(230f, 54f));
            _panTakeText = _panTakeBtn.GetComponentInChildren<Text>();
            ShowPanHand(false);
        }

        void ShowPanHand(bool on)
        {
            if (_panHandRoot == null) return;
            if (_panHandRoot.gameObject.activeSelf != on) _panHandRoot.gameObject.SetActive(on);
            if (_panPlayBtn.gameObject.activeSelf != on) _panPlayBtn.gameObject.SetActive(on);
            if (_panTakeBtn.gameObject.activeSelf != on) _panTakeBtn.gameObject.SetActive(on);
        }

        /// <summary>Rebuilds the fan when the hand changed, then colours / lifts the cards and sets the buttons.</summary>
        void TickPanHand(PanTable t, int seat, bool inGame)
        {
            if (_panHandRoot == null) BuildPanHand(_canvas.transform);
            _panTable = t;
            var s = t.State;
            int hand = PanHand.Mask;
            ShowPanHand(inGame && hand != 0);
            if (!inGame) { _panSel = 0; return; }
            if (PanHand.Version != _panHandVersion)
            {
                _panHandVersion = PanHand.Version;
                _panSel &= hand;
                RebuildPanCards(hand);
            }
            bool myTurn = s.Phase == PanState.Playing && s.Turn == seat;
            bool nineMust = (hand & 1) != 0;
            int n = _panCards.Count;
            float spacing = n <= 1 ? 0f : Mathf.Min(CardW + 10f, 1040f / (n - 1));
            float x0 = -spacing * (n - 1) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int card = _panCardIds[i];
                bool sel = (_panSel & (1 << card)) != 0;
                bool usable = !myTurn || CardUsable(card, hand, s.Top, nineMust);
                var img = _panCards[i];
                var rt = img.rectTransform;
                var want = new Vector2(x0 + i * spacing, sel ? 34f : 0f);
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, want, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
                img.color = usable ? Color.white : new Color(0.5f, 0.5f, 0.52f, 1f);
                var outline = img.GetComponent<Outline>();
                if (outline != null) outline.effectColor = sel ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0f, 0f, 0f, 0.6f);
            }
            bool legal = myTurn && _panSel != 0 && PanCards.LegalSet(_panSel, hand, s.Top, nineMust, out _);
            _panPlayBtn.interactable = legal;
            int take = TakeCount(s);
            _panTakeBtn.interactable = myTurn && take > 0;
            _panPlayText.text = _panSel == 0 ? "Połóż" : $"Połóż ({PanCards.Bits(_panSel)})";
            _panTakeText.text = take > 0 ? $"Biorę {take}" : "Biorę";
        }

        /// <summary>Same count as <see cref="PanGame.TakeCount"/>, from the public pile.</summary>
        static int TakeCount(PanState s)
        {
            int keep = s.PileCount > 0 && s.PileCard(0) == PanCards.NineHearts ? 1 : 0;
            return Mathf.Clamp(s.PileCount - keep, 0, 3);
        }

        /// <summary>The card is part of some legal move now (alone, or in a three / four of its rank).</summary>
        static bool CardUsable(int card, int hand, int top, bool nineMust)
        {
            if (PanCards.LegalSet(1 << card, hand, top, nineMust, out _)) return true;
            int same = hand & PanCards.RankMask(PanCards.Rank(card));
            if (PanCards.Bits(same) < 3) return false;
            if (PanCards.LegalSet(same, hand, top, nineMust, out _)) return true;
            foreach (int c in PanCards.List(same))
                if (c != card && PanCards.LegalSet(same & ~(1 << c), hand, top, nineMust, out _)) return true;
            return false;
        }

        void RebuildPanCards(int hand)
        {
            foreach (var c in _panCards) if (c != null) Destroy(c.gameObject);
            _panCards.Clear();
            _panCardIds.Clear();
            // Sorted by rank, then suit (the ids are already in that order).
            foreach (int card in PanCards.List(hand))
            {
                var go = new GameObject("Card" + card, typeof(RectTransform));
                go.transform.SetParent(_panHandRoot, false);
                var img = go.AddComponent<RawImage>();
                img.texture = PanCardArt.Atlas;
                img.uvRect = PanCardArt.Uv(card);
                var rt = img.rectTransform;
                rt.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(CardW, CardH));
                img.AddOutline(2.5f, 0.6f);
                var b = go.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                var nav = b.navigation;
                nav.mode = Navigation.Mode.None;
                b.navigation = nav;
                int id = card;
                b.onClick.AddListener(() => PanCardClick(id));
                _panCards.Add(img);
                _panCardIds.Add(card);
            }
        }

        void PanCardClick(int card)
        {
            int bit = 1 << card;
            if ((_panSel & bit) != 0) _panSel &= ~bit;
            else if (_panSel != 0 && PanCards.Rank(PanCards.List(_panSel)[0]) != PanCards.Rank(card)) _panSel = bit;
            else _panSel |= bit;
            _panSel &= PanHand.Mask;
            if (_panTable != null) MiniGameSounds.Select(_panTable);
        }

        void PanPlayClick()
        {
            var me = NetPlayer.Local;
            if (me == null || _panSel == 0 || !_panPlayBtn.interactable) return;
            me.PanPlayRpc(_panSel);
            _panSel = 0;
        }

        void PanTakeClick()
        {
            var me = NetPlayer.Local;
            if (me == null || !_panTakeBtn.interactable) return;
            me.PanTakeRpc();
            _panSel = 0;
        }

        /// <summary>Test: clicks the cards of <paramref name="mask"/> in the fan, then "Połóż" (false = the button refused).</summary>
        public static bool PanTestPlay(int mask)
        {
            var h = _panHud;
            if (h == null || h._panHandRoot == null || !h._panHandRoot.gameObject.activeInHierarchy) return false;
            h._panSel = 0;
            foreach (int c in PanCards.List(mask))
            {
                int i = h._panCardIds.IndexOf(c);
                if (i < 0) return false;
                h._panCards[i].GetComponent<Button>().onClick.Invoke();
            }
            h.TickPanHand(h._panTable, h._panTable != null ? h._panTable.LocalSeat : -1, true);
            if (!h._panPlayBtn.interactable) return false;
            h._panPlayBtn.onClick.Invoke();
            return true;
        }

        /// <summary>Test: "Biorę" like the mouse (false = not allowed now).</summary>
        public static bool PanTestTake()
        {
            var h = _panHud;
            if (h == null || h._panTakeBtn == null || !h._panTakeBtn.gameObject.activeInHierarchy || !h._panTakeBtn.interactable) return false;
            h._panTakeBtn.onClick.Invoke();
            return true;
        }
    }
}
