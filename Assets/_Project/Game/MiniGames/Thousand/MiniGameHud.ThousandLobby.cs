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
    /// TYSIĄC between games in the card table panel (MiniGameHud.Pan.cs): the "Gra: Pan / Tysiąc" choice, the panel
    /// title and the seats for a match, and the final table of the last match.
    /// </summary>
    public sealed partial class MiniGameHud
    {
        // ================================================================ between games: the game choice

        void BuildThousandModeRow(Transform panel)
        {
            var label = UiKit.Label("ModeLabel", panel, "Gra:", 22, TextAnchor.MiddleRight, UiKit.TextDim);
            label.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-262f, -58f), new Vector2(90, 44));
            _thModePan = UiKit.BoxButton("ModePan", panel, "Pan", () => PanModeClick(PanState.ModePan), 22);
            ((RectTransform)_thModePan.transform).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-95f, -58f), new Vector2(230, 44));
            _thModePanText = _thModePan.GetComponentInChildren<Text>();
            _thModeThousand = UiKit.BoxButton("ModeThousand", panel, "Tysiąc", () => PanModeClick(PanState.ModeThousand), 22);
            ((RectTransform)_thModeThousand.transform).Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(145f, -58f), new Vector2(230, 44));
            _thModeThousandText = _thModeThousand.GetComponentInChildren<Text>();
        }

        void PanModeClick(byte mode)
        {
            var me = NetPlayer.Local;
            if (me == null || _panTable == null || _panTable.LocalSeat < 0 || _panTable.State.Mode == mode) return;
            me.PanModeRpc(mode);
            MiniGameSounds.Select(_panTable);
        }

        /// <summary>Test: the game choice like the mouse (false = the panel is not up).</summary>
        public static bool PanTestMode(byte mode)
        {
            var h = _panHud;
            if (h == null || h._panLobby == null || !h._panLobby.activeInHierarchy) return false;
            (mode == PanState.ModeThousand ? h._thModeThousand : h._thModePan).onClick.Invoke();
            return true;
        }

        /// <summary>Between games (after TickPanLobby): the choice row, TYSIĄC titles, the final table of the last match.</summary>
        void TickThousandLobby(PanTable t, int seat)
        {
            var s = t.State;
            bool th = s.Mode == PanState.ModeThousand;
            _thModePanText.text = th ? "Pan" : "Pan  (wybrany)";
            _thModeThousandText.text = th ? "Tysiąc  (wybrany)" : "Tysiąc";
            _thModePanText.color = th ? UiKit.TextDim : Good;
            _thModeThousandText.color = th ? Good : UiKit.TextDim;
            var ts = t.Thousand;
            bool final = th && s.Phase == PanState.Over && ts.Phase == ThousandGame.MatchOver && ts.N > 0;
            ShowThousandScore(final ? t : null, true);
            if (!th) return;
            string win = ts.Winner >= 0 ? t.ThNick(ts.Winner) : "";
            _panLobbyTitle.text = final ? (ts.Winner >= 0 && ts.Seat[ts.Winner] == seat ? "Wygrywasz Tysiąca!" : win.Length > 0 ? $"Tysiąc wygrywa {win}" : "Tysiąc - koniec gry")
                : "Tysiąc - gra do 1000 (2-4 graczy)";
            _panLobbyTitle.color = final && ts.Winner >= 0 && ts.Seat[ts.Winner] == seat ? Gold : UiKit.Text;
            for (int i = 0; i < PanState.Seats; i++)
            {
                if (s.Seat[i] == PanState.Nobody) continue;
                bool ready = (s.Ready & (1 << i)) != 0;
                _panSeatText[i].text = (i == seat ? "Ty: " : "") + t.SeatNick(i) + (ready ? "  - gotowy" : "");
            }
            bool meReady = seat >= 0 && (s.Ready & (1 << seat)) != 0;
            _panReadyText.text = meReady ? "Nie gotowy" : final ? "Gotowy - nowa gra" : "Gotowy";
            _panLobbyStatus.text = s.Seated < 2 ? "Tysiąc: potrzeba 2-4 graczy - poczekaj, aż ktoś usiądzie"
                : s.Seated > ThousandGame.Max ? "Tysiąc: najwyżej 4 graczy - ktoś musi wstać (albo wybierzcie Pana)"
                : meReady ? "Czekamy, aż wszyscy przy stole będą gotowi..." : "Kliknij Gotowy - gra rusza, gdy wszyscy są gotowi";
        }
    }
}
