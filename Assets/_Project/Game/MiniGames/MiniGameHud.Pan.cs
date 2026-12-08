using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.Net;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// Card table (PAN) on the HUD. During a game: the top panel (deal number, whose move with the 30 s clock, card
    /// counts of everybody, the last note), the own fan (MiniGameHud.PanHand), flashes ("Twój ruch!", "PAN: X").
    /// Between games: the table panel - six seats (nick, "gotowy", how many times PAN), "Gotowy" and "Odejdź"; a free
    /// seat can be clicked to move there. Keys: Spacja = połóż, T = biorę, R = gotowy, Esc = wstań.
    /// </summary>
    public sealed partial class MiniGameHud
    {
        GameObject _panLobby;
        Text _panLobbyTitle, _panLobbyStatus, _panReadyText;
        readonly Button[] _panSeatBtn = new Button[PanState.Seats];
        readonly Text[] _panSeatText = new Text[PanState.Seats];
        int _panSeenSeq = -1, _panSeenTurn = -2, _panSeenRound = -1;
        byte _panSeenPhase = 255;
        float _panNoteAt = -99f;
        string _panNote = "";

        /// <summary>The between-games panel of the card table is up (tests).</summary>
        public static bool PanLobbyShown { get; private set; }

        void BuildPanLobby(Transform root)
        {
            var panel = UiStyle.Panel("PanLobby", root, new Color(0.05f, 0.055f, 0.06f, 0.9f));
            panel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(700, 410));
            _panLobby = panel.gameObject;
            _panLobbyTitle = UiKit.Label("Title", panel.transform, "", 26, TextAnchor.MiddleCenter, UiKit.Text, FontStyle.Bold);
            _panLobbyTitle.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-30, 36));
            for (int i = 0; i < PanState.Seats; i++)
            {
                int seat = i;
                float x = (i % 2 == 0) ? -165f : 165f;
                float y = -114f - (i / 2) * 56f; // the game choice row (Pan / Tysiąc) above the seats
                var b = UiKit.BoxButton("Seat" + i, panel.transform, "", () => PanSeatClick(seat), 21);
                ((RectTransform)b.transform).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, y), new Vector2(316, 48));
                _panSeatBtn[i] = b;
                _panSeatText[i] = b.GetComponentInChildren<Text>();
            }
            _panLobbyStatus = UiKit.Label("Status", panel.transform, "", 20, TextAnchor.MiddleCenter, UiKit.TextDim);
            _panLobbyStatus.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 68), new Vector2(-30, 28));
            var ready = UiKit.BoxButton("Ready", panel.transform, "Gotowy", PanReadyClick, 22);
            ((RectTransform)ready.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-95, 12), new Vector2(300, 48));
            _panReadyText = ready.GetComponentInChildren<Text>();
            var leave = UiKit.BoxButton("Leave", panel.transform, "Odejdź", () => NetPlayer.Local?.MiniLeaveRpc(), 22);
            ((RectTransform)leave.transform).Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(175, 12), new Vector2(180, 48));
            BuildThousandModeRow(panel.transform); // 7.12 (MiniGameHud.Thousand.cs)
            _panLobby.SetActive(false);
        }

        void PanSeatClick(int seat)
        {
            var me = NetPlayer.Local;
            if (me == null || _panTable == null || _panTable.SeatPlayer(seat) != PanState.Nobody) return;
            me.MiniSitRpc(MatchManager.GamePan, (byte)seat);
        }

        void PanReadyClick()
        {
            var me = NetPlayer.Local;
            if (me == null || _panTable == null) return;
            int seat = _panTable.LocalSeat;
            if (seat < 0) return;
            me.PanReadyRpc((_panTable.State.Ready & (1 << seat)) == 0);
        }

        /// <summary>Test: "Gotowy" like the mouse.</summary>
        public static bool PanTestReady()
        {
            var h = _panHud;
            if (h == null || h._panLobby == null || !h._panLobby.activeInHierarchy) return false;
            h.PanReadyClick();
            return true;
        }

        void TickPan(PanTable t, int seat)
        {
            _panTable = t;
            if (_panHud == null) _panHud = this;
            var s = t.State;
            if (s.Mode == PanState.ModeThousand && s.Phase == PanState.Playing)
            {
                // 7.12: a TYSIĄC match runs at this table (MiniGameHud.Thousand.cs).
                PanLobbyShown = false;
                if (_panLobby != null && _panLobby.activeSelf) _panLobby.SetActive(false);
                ShowPanHand(false);
                TickThousand(t, seat);
                return;
            }
            HideThousand(false);
            bool playing = s.Phase == PanState.Playing;
            bool inGame = playing && s.InGame(seat) && (s.Left & (1 << seat)) == 0;
            TickPanHand(t, seat, inGame);
            if (_panLobby == null) BuildPanLobby(_canvas.transform);
            PanLobbyShown = !playing;
            if (_panLobby.activeSelf != !playing) _panLobby.SetActive(!playing);
            if (_panel.gameObject.activeSelf != playing) _panel.gameObject.SetActive(playing);
            FitOneLine(_title, 14);
            FitOneLine(_status, 22);
            FitOneLine(_side, 14);
            var mm = MatchManager.Instance;
            double left = mm != null ? s.TurnEnds - mm.Now : 0d;
            if (playing)
            {
                _title.text = $"Pan - rozdanie {s.Round}    na stosie: {s.PileCount}" + (s.Top >= 0 ? $"    na wierzchu: {PanCards.Name(s.Top)}" : "");
                string clock = left > 0 ? $"  {Mathf.CeilToInt((float)left)} s" : "";
                bool mine = s.Turn == seat;
                _status.text = mine ? "Twój ruch" + clock : s.Turn >= 0 ? $"Ruch: {t.SeatNick(s.Turn)}{clock}" : "";
                _status.color = mine ? (left < 8 ? Bad : Good) : UiKit.Text;
                if (s.Seq != _panSeenSeq && !string.IsNullOrEmpty(s.Note) && s.Note != _panNote) { _panNote = s.Note; _panNoteAt = Time.unscaledTime; }
                _side.text = Time.unscaledTime - _panNoteAt < 4f ? _panNote : PanCounts(t, seat);
            }
            else
            {
                TickPanLobby(t, seat);
                TickThousandLobby(t, seat);
            }
            PanFlashes(t, seat);
            _panSeenSeq = s.Seq;
            _seenVersion = t.Version;
            _hints.text = inGame ? "LPM - wybierz kartę    Spacja - połóż    T - biorę    Esc - wstań"
                : playing ? "Czekasz na następne rozdanie    Esc - wstań" : "R - gotowy    kółko - przybliż    Esc - wstań";
            // Keys (not while a dialog is open; MiniGameLocal handles Esc and R).
            var kb = Keyboard.current;
            if (kb == null || ConfirmDialog.IsOpen || LocalPlayerController.MenuOpen || !inGame) return;
            if (kb.spaceKey.wasPressedThisFrame) PanPlayClick();
            if (kb.tKey.wasPressedThisFrame) PanTakeClick();
        }

        /// <summary>"Ala 5 | Ty 6 | Ola - wyszła" for the panel.</summary>
        static string PanCounts(PanTable t, int seat)
        {
            var s = t.State;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < PanState.Seats; i++)
            {
                if (!s.InGame(i)) continue;
                if (sb.Length > 0) sb.Append("   |   ");
                string nick = i == seat ? "Ty" : t.SeatNick(i);
                if (string.IsNullOrEmpty(nick)) nick = "?";
                bool left = (s.Left & (1 << i)) != 0;
                sb.Append(nick).Append(left ? " - odszedł" : " " + s.Count[i]);
            }
            return sb.ToString();
        }

        void TickPanLobby(PanTable t, int seat)
        {
            var s = t.State;
            string panNick = s.Pan >= 0 ? (s.Seat[s.Pan] != PanState.Nobody ? t.SeatNick(s.Pan) : "") : "";
            _panLobbyTitle.text = s.Phase == PanState.Over
                ? (s.Pan == seat ? "Jesteś PANEM!" : s.Pan >= 0 ? $"PAN: {(panNick.Length > 0 ? panNick : "gracz, który odszedł")}" : "Koniec rozdania")
                : "Pan - gra w karty (2-6 graczy)";
            _panLobbyTitle.color = s.Phase == PanState.Over && s.Pan == seat ? Bad : UiKit.Text;
            for (int i = 0; i < PanState.Seats; i++)
            {
                ulong id = s.Seat[i];
                bool ready = (s.Ready & (1 << i)) != 0;
                string losses = s.Losses[i] > 0 ? $"  (PAN x{s.Losses[i]})" : "";
                _panSeatText[i].text = id == PanState.Nobody ? "+ wolne miejsce" : (i == seat ? "Ty: " : "") + t.SeatNick(i) + losses + (ready ? "  - gotowy" : "");
                _panSeatText[i].color = id == PanState.Nobody ? UiKit.TextDim : ready ? Good : UiKit.Text;
                _panSeatBtn[i].interactable = id == PanState.Nobody;
            }
            bool meReady = seat >= 0 && (s.Ready & (1 << seat)) != 0;
            _panReadyText.text = meReady ? "Nie gotowy" : s.Phase == PanState.Over ? "Gotowy - jeszcze raz" : "Gotowy";
            _panLobbyStatus.text = s.Seated < 2 ? "Potrzeba co najmniej 2 graczy - poczekaj, aż ktoś usiądzie"
                : meReady ? "Czekamy, aż wszyscy przy stole będą gotowi..." : "Kliknij Gotowy - rozdanie rusza, gdy wszyscy są gotowi";
        }

        void PanFlashes(PanTable t, int seat)
        {
            var s = t.State;
            if (s.Round != _panSeenRound && s.Phase == PanState.Playing)
            {
                _panSeenRound = s.Round;
                if (s.InGame(seat)) Flash(s.Turn == seat ? "Masz 9 kier - zaczynasz!" : "Rozdanie " + s.Round, 2.2f, Gold);
            }
            else if (s.Phase == PanState.Playing && s.Turn != _panSeenTurn && s.Turn == seat && _panSeenTurn != -2) Flash("Twój ruch!", 1.4f, Good);
            if (s.Phase == PanState.Over && _panSeenPhase == PanState.Playing)
                Flash(s.Pan == seat ? "Jesteś PANEM!" : s.Pan >= 0 ? $"PAN: {(s.Seat[s.Pan] != PanState.Nobody ? t.SeatNick(s.Pan) : "ten, kto odszedł")}" : "Koniec rozdania",
                    3.5f, s.Pan == seat ? Bad : Gold);
            // (no "you are not the PAN" flash when out of cards - removed 2026-12-02 at the user's request)
            _panSeenTurn = s.Turn;
            _panSeenPhase = s.Phase;
        }

        /// <summary>Not seated at the card table: its panels are hidden.</summary>
        void HidePan()
        {
            HideThousand(true);
            PanLobbyShown = false;
            if (_panLobby != null && _panLobby.activeSelf) _panLobby.SetActive(false);
            ShowPanHand(false);
        }

        /// <summary>Spectator line near the card table.</summary>
        static string PanWatchLine(PanTable t)
        {
            var s = t.State;
            if (s.Mode == PanState.ModeThousand) return t.ThousandOn ? $"Tysiąc: rozdanie {t.Thousand.DealNo}   |   {ScoresLine(t, -1)}" : ""; // 7.12
            if (s.Phase == PanState.Over)
                return s.Pan >= 0 ? $"Pan: koniec rozdania - PANEM jest {(s.Seat[s.Pan] != PanState.Nobody ? t.SeatNick(s.Pan) : "ten, kto odszedł")}" : "Pan: koniec rozdania";
            if (s.Phase != PanState.Playing) return "";
            return $"Pan: ruch {t.SeatNick(Mathf.Max(0, s.Turn))}   |   {PanCounts(t, -1)}";
        }
    }
}
