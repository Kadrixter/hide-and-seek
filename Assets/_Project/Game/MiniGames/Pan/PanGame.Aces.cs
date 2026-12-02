namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// House rule (2026-12-02): a player left with nothing but aces lays them face up on the table in front of him (not
    /// on the pile) and is out of the game, like one who ran out of cards.
    /// </summary>
    public sealed partial class PanGame
    {
        /// <summary>Aces each seat laid aside on the table this game (bit masks).</summary>
        public readonly int[] Aside = new int[Seats];
        /// <summary>Aces the last <see cref="Play"/> (or the deal) made someone lay aside (0 = none).</summary>
        public int LastAside;

        public static bool OnlyAces(int hand) => hand != 0 && (hand & ~PanCards.RankMask(5)) == 0;

        /// <summary>Lays the seat's hand aside when it is only aces; true when it did.</summary>
        bool LayAsideAces(int seat)
        {
            if (!IsActive(seat) || !OnlyAces(Hand[seat])) return false;
            Aside[seat] |= Hand[seat];
            LastAside |= Hand[seat];
            Hand[seat] = 0;
            Active &= ~(1 << seat);
            Out.Add(seat);
            return true;
        }

        /// <summary>After the deal: anyone dealt only aces lays them aside at once (the 9 of hearts holder never is).</summary>
        void AsideAfterDeal()
        {
            for (int s = 0; s < Seats; s++) LayAsideAces(s);
            if (LastAside == 0 || ActiveCount > 1) return;
            Over = true;
            Pan = -1;
            for (int s = 0; s < Seats; s++) if (IsActive(s)) Pan = s;
            Turn = -1;
        }

        /// <summary>Clears the aces on the table (new deal / reset).</summary>
        public void ClearAside()
        {
            System.Array.Clear(Aside, 0, Seats);
            LastAside = 0;
        }
    }
}
