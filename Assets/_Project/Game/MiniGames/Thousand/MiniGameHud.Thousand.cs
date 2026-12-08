using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.MiniGames.Thousand;
using HideAndSeek.Game.Net;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// Card table, TYSIĄC on the HUD (7.12). Between games: the game choice row of the table panel ("Pan" / "Tysiąc").
    /// During a match: the top panel (deal, goal, trump, the declarer's bid, whose move with the clock, the scores or
    /// the last note), the action bar over the own fan (bidding: "Pas" and bids; after the musik: the final
    /// declaration; 2 players: which musik), the own fan with "Zagraj" / "Melduj" / "Oddaj" (MiniGameHud.ThousandHand.cs),
    /// the musik shown to everybody and the score tables (MiniGameHud.ThousandScore.cs). Keys: Spacja = zagraj,
    /// M = melduj, Esc = wstań (drops out of the match).
    /// </summary>
    public sealed partial class MiniGameHud
    {
        Button _thModePan, _thModeThousand;
        Text _thModePanText, _thModeThousandText;
        RectTransform _thBar;
        Text _thBarInfo;
        readonly Button[] _thAct = new Button[5];
        readonly Text[] _thActText = new Text[5];
        readonly int[] _thActValue = new int[5];
        byte _thActKind;
        const byte ActKindNone = 0, ActKindBid = 1, ActKindRaise = 2, ActKindMusik = 3;
        int _thSeenSeq = -1, _thSeenTurn = -2, _thSeenDeal = -1;
        byte _thSeenPhase = 255;
        float _thNoteAt = -99f;
        string _thNote = "";

        /// <summary>The bidding / declaration / musik bar is up with buttons for the local player (tests).</summary>
        public static bool ThousandBarShown { get; private set; }

        // ================================================================ during a match

        void BuildThousandBar(Transform root)
        {
            _thBar = UiKit.Rect("ThousandBar", root);
            _thBar.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 318f), new Vector2(1000f, 110f));
            _thBarInfo = UiKit.Label("Info", _thBar, "", 24, TextAnchor.MiddleCenter, UiKit.Text, FontStyle.Bold);
            _thBarInfo.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 36));
            _thBarInfo.AddOutline(2f, 0.85f);
            for (int i = 0; i < _thAct.Length; i++)
            {
                int k = i;
                var b = UiKit.BoxButton("Act" + i, _thBar, "", () => ThousandActClick(k), 24, new Color(0.05f, 0.055f, 0.06f, 0.88f));
                ((RectTransform)b.transform).Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2((i - 2) * 186f, 4f), new Vector2(176f, 56f));
                _thAct[i] = b;
                _thActText[i] = b.GetComponentInChildren<Text>();
            }
        }

        /// <summary>No match on the HUD: bar, fan, musik off; the score table too unless it is the lobby's final table (<paramref name="all"/>: that one as well).</summary>
        void HideThousand(bool all)
        {
            ThousandBarShown = false;
            if (_thBar != null && _thBar.gameObject.activeSelf) _thBar.gameObject.SetActive(false);
            ShowThousandHand(false);
            ShowThousandMusik(null);
            if (all || !_thScoreLobby) ShowThousandScore(null, false);
        }

        void TickThousand(PanTable t, int seat)
        {
            if (_thBar == null) BuildThousandBar(_canvas.transform);
            var s = t.Thousand;
            int me = t.ThousandLocal;
            bool inMatch = me >= 0;
            bool sitting = inMatch && s.N == 4 && me == s.Dealer;
            if (!_panel.gameObject.activeSelf) _panel.gameObject.SetActive(true);
            FitOneLine(_title, 14);
            FitOneLine(_status, 22);
            FitOneLine(_side, 14);
            var mm = MatchManager.Instance;
            double now = mm != null ? mm.Now : 0d, left = s.TurnEnds - now;
            string trump = s.Trump >= 0 ? $"    atut: {ThousandCards.SuitName(s.Trump)}" : "";
            string bid = s.Declarer >= 0 && s.Phase >= ThousandGame.Give ? $"    gra: {Who(t, s.Declarer, me)} {s.Bid}" : s.Phase == ThousandGame.Bidding ? $"    licytacja: {s.Bid}" : "";
            _title.text = $"Tysiąc - rozdanie {s.DealNo}    do {s.Goal}{bid}{trump}";
            string clock = left > 0 && s.Turn >= 0 && now >= s.HoldUntil ? $"  {Mathf.CeilToInt((float)left)} s" : "";
            bool mine = inMatch && s.Turn == me;
            _status.text = s.Phase == ThousandGame.DealOver ? "Koniec rozdania - wynik"
                : now < s.HoldUntil && s.LastWinner >= 0 ? (s.LastWinner == me ? "Bierzesz lewę" : $"Lewę bierze {t.ThNick(s.LastWinner)}")
                : mine ? PhaseVerb(s.Phase, true) + clock
                : s.Turn >= 0 ? $"{PhaseVerb(s.Phase, false)}: {t.ThNick(s.Turn)}{clock}" : "";
            _status.color = mine ? (left < 8 ? Bad : Good) : UiKit.Text;
            if (s.Seq != _thSeenSeq && !string.IsNullOrEmpty(s.Note) && s.Note != _thNote) { _thNote = s.Note; _thNoteAt = Time.unscaledTime; }
            _side.text = Time.unscaledTime - _thNoteAt < 4f ? _thNote : ScoresLine(t, me);
            TickThousandHand(t, me);
            TickThousandBar(t, me, now);
            ShowThousandMusik(s.Phase == ThousandGame.Give || s.Phase == ThousandGame.Raise ? t : null);
            ShowThousandScore(s.Phase == ThousandGame.DealOver ? t : null, false);
            ThousandFlashes(t, me, sitting);
            // "Twój ruch!" goes as soon as the move is made (or the deal ends: the score table sits there).
            if (_flashText == "Twój ruch!" && (s.Turn != me || s.Phase != ThousandGame.Play)) _flashUntil = 0f;
            _thSeenSeq = s.Seq;
            _hints.text = !inMatch ? "Trwa Tysiąc - zagrasz w następnym meczu    Esc - wstań"
                : sitting ? "Rozdajesz - w tym rozdaniu pauzujesz    Esc - wstań"
                : s.Phase == ThousandGame.Play ? "LPM - wybierz kartę    Spacja - zagraj    M - melduj    Esc - wstań"
                : s.Phase == ThousandGame.Give && s.Declarer == me ? (s.N == 2 ? "LPM - wybierz dwie karty do odłożenia    Spacja - odłóż    Esc - wstań" : "LPM - wybierz dwie karty do oddania    Spacja - oddaj    Esc - wstań")
                : "Esc - wstań (odpadasz z gry)";
            var kb = Keyboard.current;
            if (kb == null || ConfirmDialog.IsOpen || LocalPlayerController.MenuOpen || !mine) return;
            if (kb.spaceKey.wasPressedThisFrame) ThousandPrimaryClick();
            if (kb.mKey.wasPressedThisFrame) ThousandMeldClick();
        }

        static string Who(PanTable t, int p, int me) => p == me ? "Ty" : t.ThNick(p);

        static string PhaseVerb(byte phase, bool mine) => phase switch
        {
            ThousandGame.Bidding => mine ? "Licytujesz" : "Licytuje",
            ThousandGame.ChooseMusik => mine ? "Wybierz musik" : "Wybiera musik",
            ThousandGame.Give => mine ? "Oddaj dwie karty" : "Oddaje karty",
            ThousandGame.Raise => mine ? "Ile grasz?" : "Deklaruje",
            ThousandGame.Play => mine ? "Twój ruch" : "Ruch",
            _ => "",
        };

        /// <summary>"Ala 120 | Ty 340 | Ola 80 (rozdaje)" for the panel.</summary>
        static string ScoresLine(PanTable t, int me)
        {
            var s = t.Thousand;
            var sb = new System.Text.StringBuilder();
            for (int p = 0; p < s.N; p++)
            {
                if (sb.Length > 0) sb.Append("   |   ");
                sb.Append(Who(t, p, me)).Append(' ').Append(s.Score[p]);
                if (p == s.Dealer) sb.Append(s.N == 4 ? " (rozdaje, pauzuje)" : " (rozdaje)");
            }
            return sb.ToString();
        }

        void TickThousandBar(PanTable t, int me, double now)
        {
            var s = t.Thousand;
            bool mine = me >= 0 && s.Turn == me;
            _thActKind = ActKindNone;
            string info = "";
            if (s.Phase == ThousandGame.Bidding)
            {
                info = BidsLine(t, me);
                if (mine) _thActKind = ActKindBid;
            }
            else if (s.Phase == ThousandGame.ChooseMusik)
            {
                info = mine ? "Wybierz musik - drugi odpada bez punktów" : $"{t.ThNick(s.Declarer)} wybiera musik";
                if (mine) _thActKind = ActKindMusik;
            }
            else if (s.Phase == ThousandGame.Raise)
            {
                info = mine ? $"Twoja deklaracja: co najmniej {s.Bid} (możesz podwyższyć)" : $"{t.ThNick(s.Declarer)} ustala, ile gra (co najmniej {s.Bid})";
                if (mine) _thActKind = ActKindRaise;
            }
            int hand = ThousandHand.Mask;
            int max = ThousandCards.MaxBid(hand);
            for (int i = 0; i < _thAct.Length; i++)
            {
                string label = null;
                int value = 0;
                bool on = true;
                if (_thActKind == ActKindBid)
                {
                    int[] steps = { 0, 10, 20, 30, 50 };
                    value = i == 0 ? 0 : s.Bid + steps[i];
                    label = i == 0 ? "Pas" : value.ToString();
                    on = i == 0 || value <= max;
                }
                else if (_thActKind == ActKindRaise)
                {
                    int[] steps = { 0, 10, 20, 30, 50 };
                    value = s.Bid + steps[i];
                    label = i == 0 ? $"Gram {value}" : value.ToString();
                    on = i == 0 || value <= max;
                }
                else if (_thActKind == ActKindMusik && i >= 1 && i <= 2)
                {
                    value = i - 1;
                    label = $"Musik {i}";
                }
                bool show = label != null;
                if (_thAct[i].gameObject.activeSelf != show) _thAct[i].gameObject.SetActive(show);
                if (!show) continue;
                _thActText[i].text = label;
                _thActValue[i] = value;
                _thAct[i].interactable = on && now >= s.HoldUntil;
            }
            if (_thActKind == ActKindBid || _thActKind == ActKindRaise)
                info += max <= ThousandCards.BaseLimit ? "    (bez meldunku: najwyżej 120)" : $"    (twój limit: {max})";
            _thBarInfo.text = info;
            bool bar = info.Length > 0 || _thActKind != ActKindNone;
            ThousandBarShown = _thActKind != ActKindNone;
            if (_thBar.gameObject.activeSelf != bar) _thBar.gameObject.SetActive(bar);
        }

        /// <summary>"Ala 100   Ty 110   Ola pas" - everybody's last word in the bidding.</summary>
        static string BidsLine(PanTable t, int me)
        {
            var s = t.Thousand;
            var sb = new System.Text.StringBuilder("Licytacja:   ");
            for (int p = 0; p < s.N; p++)
            {
                if (!s.Sits(p)) continue;
                int b = s.LastBid[p];
                if (b < 0) continue; // not spoken yet
                sb.Append(Who(t, p, me)).Append(' ').Append(b == 0 ? "pas" : b.ToString()).Append("     ");
            }
            return sb.ToString().TrimEnd();
        }

        void ThousandActClick(int i)
        {
            var me = NetPlayer.Local;
            if (me == null || _panTable == null || !_thAct[i].interactable) return;
            int v = _thActValue[i];
            if (_thActKind == ActKindBid) me.ThousandBidRpc(v);
            else if (_thActKind == ActKindRaise) me.ThousandRaiseRpc(v);
            else if (_thActKind == ActKindMusik) me.ThousandMusikRpc(v);
            else return;
            MiniGameSounds.Select(_panTable);
            for (int k = 0; k < _thAct.Length; k++) _thAct[k].interactable = false; // until the server answers
        }

        /// <summary>Test: clicks the bar button with this value (bid: 0 = pas; musik: 0 / 1). False = no such enabled button.</summary>
        public static bool ThousandTestAct(int value)
        {
            var h = _panHud;
            if (h == null || h._thBar == null || !h._thBar.gameObject.activeInHierarchy || h._thActKind == ActKindNone) return false;
            for (int i = 0; i < h._thAct.Length; i++)
                if (h._thAct[i].gameObject.activeSelf && h._thActValue[i] == value)
                {
                    if (!h._thAct[i].interactable) return false;
                    h._thAct[i].onClick.Invoke();
                    return true;
                }
            return false;
        }

        /// <summary>Test: is there a bar button with this value, and is it enabled?</summary>
        public static bool ThousandTestActEnabled(int value, out bool present)
        {
            present = false;
            var h = _panHud;
            if (h == null || h._thBar == null) return false;
            for (int i = 0; i < h._thAct.Length; i++)
                if (h._thAct[i].gameObject.activeSelf && h._thActValue[i] == value) { present = true; return h._thAct[i].interactable; }
            return false;
        }

        void ThousandFlashes(PanTable t, int me, bool sitting)
        {
            var s = t.Thousand;
            int dealKey = s.Match * 1000 + s.DealNo;
            if (dealKey != _thSeenDeal && s.Phase == ThousandGame.Bidding)
            {
                _thSeenDeal = dealKey;
                if (me >= 0) Flash(sitting ? "Rozdajesz - pauzujesz" : s.NextActive(s.Dealer) == me ? $"Rozdanie {s.DealNo} - zaczynasz od 100" : $"Rozdanie {s.DealNo}", 2.2f, Gold);
            }
            else if (s.Turn != _thSeenTurn && me >= 0 && s.Turn == me && _thSeenTurn != -2 && s.Phase == ThousandGame.Play) Flash("Twój ruch!", 1.2f, Good);
            if (s.Phase != _thSeenPhase && _thSeenPhase != 255)
            {
                if (s.Phase == ThousandGame.Give && s.Declarer >= 0)
                    Flash(s.Declarer == me ? $"Grasz {s.Bid} - bierzesz musik" : $"{t.ThNick(s.Declarer)} gra {s.Bid}", 2f, Gold);
                // The deal's result: the score table's title says it (a flash would sit behind the table).
            }
            if (s.Act == ThousandGame.ActMeld && s.Seq != _thSeenSeq && s.ActCard >= 0)
                Flash($"Meldunek {ThousandCards.SuitAdjective(ThousandCards.Suit(s.ActCard))}: {ThousandCards.MeldValue[ThousandCards.Suit(s.ActCard)]}", 1.8f, Gold);
            _thSeenTurn = s.Turn;
            _thSeenPhase = s.Phase;
        }
    }
}
