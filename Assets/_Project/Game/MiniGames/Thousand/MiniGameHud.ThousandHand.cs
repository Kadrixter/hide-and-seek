using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.MiniGames.Thousand;
using HideAndSeek.Game.Net;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// TYSIĄC, the own hand: the fan of the local player's cards (sorted by suit, strongest first; only this player ever
    /// has them). Playing: LMB selects one card, "Zagraj" plays it, "Melduj" plays it as a meld (only when leading a K / D
    /// with its partner after a won trick); on the own turn the cards that may not be played are greyed out. After the
    /// musik: two cards are picked ("dla X" on each, the first for the next player) and "Oddaj" gives them (2 players:
    /// "Odłóż").
    /// </summary>
    public sealed partial class MiniGameHud
    {
        RectTransform _thHandRoot;
        readonly List<RawImage> _thCards = new();
        readonly List<Text> _thTags = new();
        readonly List<int> _thCardIds = new();
        readonly List<int> _thPick = new();
        Button _thPlayBtn, _thMeldBtn;
        Text _thPlayText, _thMeldText;
        int _thHandVersion = -1;

        /// <summary>Picked cards (tests).</summary>
        public static int ThousandSelection
        {
            get
            {
                int m = 0;
                if (_panHud != null) foreach (int c in _panHud._thPick) m |= 1 << c;
                return m;
            }
        }

        void BuildThousandHand(Transform root)
        {
            _thHandRoot = UiKit.Rect("ThousandHand", root);
            _thHandRoot.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 66f), new Vector2(1240f, CardH + 50f));
            _thPlayBtn = UiKit.BoxButton("ThousandPlay", root, "Zagraj", ThousandPrimaryClick, 26);
            ((RectTransform)_thPlayBtn.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(690f, 150f), new Vector2(230f, 58f));
            _thPlayText = _thPlayBtn.GetComponentInChildren<Text>();
            _thMeldBtn = UiKit.BoxButton("ThousandMeld", root, "Melduj", ThousandMeldClick, 22);
            ((RectTransform)_thMeldBtn.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(690f, 82f), new Vector2(230f, 54f));
            _thMeldText = _thMeldBtn.GetComponentInChildren<Text>();
            ShowThousandHand(false);
        }

        void ShowThousandHand(bool on)
        {
            if (_thHandRoot == null) return;
            if (_thHandRoot.gameObject.activeSelf != on) _thHandRoot.gameObject.SetActive(on);
            if (!on)
            {
                if (_thPlayBtn.gameObject.activeSelf) _thPlayBtn.gameObject.SetActive(false);
                if (_thMeldBtn.gameObject.activeSelf) _thMeldBtn.gameObject.SetActive(false);
            }
        }

        void TickThousandHand(PanTable t, int me)
        {
            if (_thHandRoot == null) BuildThousandHand(_canvas.transform);
            var s = t.Thousand;
            int hand = ThousandHand.Mask;
            bool show = me >= 0 && hand != 0;
            ShowThousandHand(show);
            if (!show) { _thPick.Clear(); return; }
            if (ThousandHand.Version != _thHandVersion)
            {
                _thHandVersion = ThousandHand.Version;
                _thPick.RemoveAll(c => (hand & (1 << c)) == 0);
                RebuildThousandCards(hand);
            }
            var mm = MatchManager.Instance;
            bool held = mm != null && mm.Now < s.HoldUntil;
            bool mine = s.Turn == me && !held;
            bool playing = s.Phase == ThousandGame.Play, giving = s.Phase == ThousandGame.Give;
            if (!playing && !giving) _thPick.Clear();
            if (playing && _thPick.Count > 1) _thPick.RemoveRange(1, _thPick.Count - 1);
            int legal = mine && playing ? LegalNow(s, me, hand) : hand;
            int n = _thCards.Count;
            float spacing = n <= 1 ? 0f : Mathf.Min(CardW + 10f, 1040f / (n - 1));
            float x0 = -spacing * (n - 1) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                int card = _thCardIds[i];
                int pick = _thPick.IndexOf(card);
                bool usable = !(mine && playing) || (legal & (1 << card)) != 0;
                var img = _thCards[i];
                var rt = img.rectTransform;
                var want = new Vector2(x0 + i * spacing, pick >= 0 ? 34f : 0f);
                rt.anchoredPosition = Vector2.Lerp(rt.anchoredPosition, want, Mathf.Clamp01(Time.unscaledDeltaTime * 18f));
                img.color = usable ? Color.white : new Color(0.5f, 0.5f, 0.52f, 1f);
                var outline = img.GetComponent<Outline>();
                if (outline != null) outline.effectColor = pick >= 0 ? new Color(1f, 0.85f, 0.3f, 1f) : new Color(0f, 0f, 0f, 0.6f);
                var tag = _thTags[i];
                string tagText = giving && pick >= 0 ? (s.N == 2 ? "odłóż" : "dla " + t.ThNick(s.NextActive(pick == 0 ? s.Declarer : s.NextActive(s.Declarer)))) : "";
                if (tag.text != tagText) tag.text = tagText;
            }
            // The buttons: play / meld while playing, give / lay aside after the musik.
            bool showPlay = mine && (playing || (giving && s.Declarer == me));
            if (_thPlayBtn.gameObject.activeSelf != showPlay) _thPlayBtn.gameObject.SetActive(showPlay);
            int sel = _thPick.Count > 0 ? _thPick[0] : -1;
            if (giving)
            {
                _thPlayText.text = s.N == 2 ? $"Odłóż ({_thPick.Count}/2)" : $"Oddaj ({_thPick.Count}/2)";
                _thPlayBtn.interactable = _thPick.Count == 2;
            }
            else
            {
                _thPlayText.text = "Zagraj";
                _thPlayBtn.interactable = sel >= 0 && (legal & (1 << sel)) != 0;
            }
            bool meld = playing && mine && sel >= 0 && CanMeldNow(s, me, sel, hand);
            bool showMeld = playing && mine && s.TrickCount == 0 && s.Tricks[me] > 0 && ThousandCards.MeldsIn(hand) != 0;
            if (_thMeldBtn.gameObject.activeSelf != showMeld) _thMeldBtn.gameObject.SetActive(showMeld);
            if (showMeld)
            {
                _thMeldBtn.interactable = meld;
                _thMeldText.text = meld ? $"Melduj {ThousandCards.SuitName(ThousandCards.Suit(sel))} ({ThousandCards.MeldValue[ThousandCards.Suit(sel)]})" : "Melduj (wybierz K / D)";
            }
        }

        /// <summary>The same legal set as <see cref="ThousandGame.LegalMask"/>, from the public trick and the own hand.</summary>
        static int LegalNow(ThousandState s, int me, int hand)
        {
            var g = new ThousandGame { N = s.N, Dealer = s.Dealer, Phase = ThousandGame.Play, Turn = me, Trump = s.Trump };
            g.Hand[me] = hand;
            for (int i = 0; i < s.TrickCount; i++) g.Trick.Add(s.TrickCard(i));
            return g.LegalMask(me);
        }

        static bool CanMeldNow(ThousandState s, int me, int card, int hand)
        {
            var g = new ThousandGame { N = s.N, Dealer = s.Dealer, Phase = ThousandGame.Play, Turn = me, Trump = s.Trump };
            g.Hand[me] = hand;
            g.Tricks[me] = s.Tricks[me];
            g.Melds[me] = s.Melds[me];
            for (int i = 0; i < s.TrickCount; i++) g.Trick.Add(s.TrickCard(i));
            return g.CanMeld(me, card);
        }

        void RebuildThousandCards(int hand)
        {
            foreach (var c in _thCards) if (c != null) Destroy(c.gameObject);
            _thCards.Clear();
            _thTags.Clear();
            _thCardIds.Clear();
            foreach (int card in ThousandCards.Sorted(hand))
            {
                var go = new GameObject("Card" + card, typeof(RectTransform));
                go.transform.SetParent(_thHandRoot, false);
                var img = go.AddComponent<RawImage>();
                img.texture = PanCardArt.Atlas;
                img.uvRect = PanCardArt.Uv(card);
                img.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(CardW, CardH));
                img.AddOutline(2.5f, 0.6f);
                var b = go.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                var nav = b.navigation;
                nav.mode = Navigation.Mode.None;
                b.navigation = nav;
                int id = card;
                b.onClick.AddListener(() => ThousandCardClick(id));
                var tag = UiKit.Label("Tag", go.transform, "", 20, TextAnchor.LowerCenter, Gold, FontStyle.Bold);
                tag.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 0), new Vector2(0, 4), new Vector2(40, 28));
                tag.horizontalOverflow = HorizontalWrapMode.Overflow;
                tag.AddOutline(2f, 0.9f);
                _thCards.Add(img);
                _thTags.Add(tag);
                _thCardIds.Add(card);
            }
        }

        void ThousandCardClick(int card)
        {
            var t = _panTable;
            if (t == null) return;
            var s = t.Thousand;
            int i = _thPick.IndexOf(card);
            if (i >= 0) _thPick.RemoveAt(i);
            else if (s.Phase == ThousandGame.Give)
            {
                if (_thPick.Count >= 2) _thPick.RemoveAt(0);
                _thPick.Add(card);
            }
            else
            {
                _thPick.Clear();
                _thPick.Add(card);
            }
            MiniGameSounds.Select(t);
        }

        void ThousandPrimaryClick()
        {
            var me = NetPlayer.Local;
            var t = _panTable;
            if (me == null || t == null || _thPlayBtn == null || !_thPlayBtn.gameObject.activeInHierarchy || !_thPlayBtn.interactable) return;
            var s = t.Thousand;
            if (s.Phase == ThousandGame.Give && _thPick.Count == 2) me.ThousandGiveRpc(_thPick[0], _thPick[1]);
            else if (s.Phase == ThousandGame.Play && _thPick.Count == 1) me.ThousandPlayRpc(_thPick[0], false);
            else return;
            _thPick.Clear();
            _thPlayBtn.interactable = false;
        }

        void ThousandMeldClick()
        {
            var me = NetPlayer.Local;
            if (me == null || _thMeldBtn == null || !_thMeldBtn.gameObject.activeInHierarchy || !_thMeldBtn.interactable || _thPick.Count != 1) return;
            me.ThousandPlayRpc(_thPick[0], true);
            _thPick.Clear();
            _thMeldBtn.interactable = false;
        }

        /// <summary>Test: only picks the cards in the fan (no button; for a picture of the choice).</summary>
        public static bool ThousandTestPick(int first, int second)
        {
            var h = _panHud;
            if (h == null || h._thHandRoot == null || !h._thHandRoot.gameObject.activeInHierarchy) return false;
            h._thPick.Clear();
            foreach (int c in second >= 0 ? new[] { first, second } : new[] { first })
            {
                int i = h._thCardIds.IndexOf(c);
                if (i < 0) return false;
                h._thCards[i].GetComponent<Button>().onClick.Invoke();
            }
            return true;
        }

        /// <summary>Test: clicks the cards in the fan, then "Zagraj" / "Oddaj" (or "Melduj"). False = a card is not there or the button refused.</summary>
        public static bool ThousandTestCards(int first, int second, bool meld)
        {
            var h = _panHud;
            if (h == null || h._thHandRoot == null || !h._thHandRoot.gameObject.activeInHierarchy || h._panTable == null) return false;
            h._thPick.Clear();
            foreach (int c in second >= 0 ? new[] { first, second } : new[] { first })
            {
                int i = h._thCardIds.IndexOf(c);
                if (i < 0) return false;
                h._thCards[i].GetComponent<Button>().onClick.Invoke();
            }
            h.TickThousandHand(h._panTable, h._panTable.ThousandLocal);
            var b = meld ? h._thMeldBtn : h._thPlayBtn;
            if (!b.gameObject.activeInHierarchy || !b.interactable) { h._thPick.Clear(); return false; }
            b.onClick.Invoke();
            return true;
        }
    }
}
