using HideAndSeek.Game.MiniGames.Pan;

namespace HideAndSeek.Game.Net
{
    /// <summary>Card table: aces laid aside on the table (house rule, <see cref="PanGame.Aside"/>) in the public state.</summary>
    public partial class MatchManager
    {
        private string PanAsideText()
        {
            bool any = false;
            var sb = new System.Text.StringBuilder();
            for (int s = 0; s < PanState.Seats; s++)
            {
                if (s > 0) sb.Append(',');
                sb.Append(PanState.CardsText(PanCards.List(_panGame.Aside[s])));
                any |= _panGame.Aside[s] != 0;
            }
            return any ? sb.ToString() : "";
        }

        /// <summary>Note after a move that left the player only aces (null = it did not).</summary>
        private string PanAsideNote(string nick)
        {
            int n = PanCards.Bits(_panGame.LastAside);
            if (n == 0) return null;
            UnityEngine.Debug.Log($"[Pan] {nick}: only aces left, {n} laid aside on the table");
            return $"{nick} - zostały same asy, odkłada {(n == 1 ? "asa" : "asy")} na stół";
        }
    }
}
