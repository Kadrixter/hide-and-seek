using System.Collections.Generic;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// The 24 cards of PAN: 9, 10, J (jopek), D (dama), K, A in four suits. Card id 0..23 = rank * 4 + suit
    /// (rank 0 = 9 ... 5 = A; suit 0 kier, 1 karo, 2 trefl, 3 pik), so the 9 of hearts is card 0. A hand is a bit mask.
    /// </summary>
    public static class PanCards
    {
        public const int Count = 24, NineHearts = 0, AllMask = (1 << Count) - 1;
        static readonly string[] RankNames = { "9", "10", "J", "D", "K", "A" }; // J = jopek
        static readonly string[] SuitNames = { "kier", "karo", "trefl", "pik" };

        public static int Rank(int card) => card >> 2;
        public static int Suit(int card) => card & 3;
        public static bool Red(int card) => (card & 3) < 2;
        public static string RankName(int card) => RankNames[Rank(card)];
        public static string Name(int card) => RankNames[Rank(card)] + " " + SuitNames[Suit(card)];

        public static int Bits(int mask)
        {
            int n = 0;
            for (uint m = (uint)mask; m != 0; m &= m - 1) n++;
            return n;
        }

        /// <summary>Cards of a mask, lowest first.</summary>
        public static List<int> List(int mask)
        {
            var r = new List<int>();
            for (int c = 0; c < Count; c++) if ((mask & (1 << c)) != 0) r.Add(c);
            return r;
        }

        public static int RankMask(int rank) => 0xF << (rank * 4);

        /// <summary>
        /// Can <paramref name="mask"/> be laid from <paramref name="hand"/> on a pile whose top card is <paramref name="top"/>
        /// (-1 = empty pile; then the 9 of hearts must be in the set while <paramref name="nineMustOpen"/>)? Exactly one card
        /// (since 2026-12-02; threes / fours were allowed before), not lower than the top. Same check on the server and in the HUD.
        /// </summary>
        public static bool LegalSet(int mask, int hand, int top, bool nineMustOpen, out string why)
        {
            why = null;
            if (mask == 0 || (mask & ~hand) != 0) { why = "nie masz tych kart"; return false; }
            int n = Bits(mask);
            if (n != 1) { why = "można położyć tylko jedną kartę"; return false; } // 2026-12-02: user's rule, no threes / fours
            int rank = Rank(List(mask)[0]);
            if ((mask & ~RankMask(rank)) != 0) { why = "kilka kart naraz tylko tej samej wysokości"; return false; }
            if (top < 0)
            {
                if (nineMustOpen && (mask & 1) == 0) { why = "zaczyna się od 9 kier"; return false; }
                return true;
            }
            if (rank < Rank(top)) { why = "za niska karta - musi być co najmniej " + RankName(top); return false; }
            return true;
        }

        /// <summary>"9 kier, 9 pik" / "trzy damy" style text of a laid set.</summary>
        public static string Describe(int mask)
        {
            var l = List(mask);
            if (l.Count == 1) return Name(l[0]);
            if (l.Count == 0) return "";
            string rank = RankName(l[0]);
            return (l.Count == 4 ? "cztery " : "trzy ") + RankPlural(Rank(l[0]), rank);
        }

        static string RankPlural(int rank, string fallback) => rank switch
        {
            0 => "dziewiątki", 1 => "dziesiątki", 2 => "jopki", 3 => "damy", 4 => "króle", 5 => "asy", _ => fallback,
        };
    }

    /// <summary>
    /// One game of PAN (pure rules, the server referees with it; tests simulate it). Seats 0..5 in table order.
    /// The whole deck is dealt; the holder of the 9 of hearts starts and must lay it (alone). Then each player in turn
    /// lays one card, not lower than the top card of
    /// the pile (suits do not matter) - or takes the top three cards of the pile (fewer if it is shorter; the 9 of
    /// hearts at the bottom always stays) and loses the turn. Whoever runs out of cards is out of the game; the last
    /// one holding cards is the PAN (the loser). Only aces left = laid aside on the table, out (PanGame.Aces.cs). A player who walks away drops out: the cards go out of the game; if
    /// that leaves only one player with cards, the one who walked away loses.
    /// </summary>
    public sealed partial class PanGame
    {
        public const int Seats = 6;
        /// <summary>Cards in each seat's hand (bit mask).</summary>
        public readonly int[] Hand = new int[Seats];
        /// <summary>Seats dealt into this game that still hold cards.</summary>
        public int Active;
        /// <summary>Seats dealt into this game.</summary>
        public int Dealt;
        /// <summary>Seats that walked away during this game.</summary>
        public int Left;
        /// <summary>The pile, bottom first.</summary>
        public readonly List<int> Pile = new();
        /// <summary>Seats in the order they got rid of their cards.</summary>
        public readonly List<int> Out = new();
        public int Turn = -1, Pan = -1;
        public bool Over;

        public int Top => Pile.Count > 0 ? Pile[Pile.Count - 1] : -1;
        public bool IsActive(int seat) => seat >= 0 && seat < Seats && (Active & (1 << seat)) != 0;
        public int ActiveCount => PanCards.Bits(Active);

        /// <summary>Shuffles and deals the whole deck round the seats of <paramref name="seats"/> (mask), from <paramref name="firstSeat"/> on.</summary>
        public void Deal(int seats, System.Random rnd, int firstSeat)
        {
            for (int s = 0; s < Seats; s++) Hand[s] = 0;
            Pile.Clear();
            Out.Clear();
            ClearAside();
            Active = Dealt = seats & ((1 << Seats) - 1);
            Left = 0;
            Over = false;
            Pan = -1;
            Turn = -1;
            var deck = new int[PanCards.Count];
            for (int i = 0; i < deck.Length; i++) deck[i] = i;
            for (int i = deck.Length - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            var order = SeatOrder(firstSeat);
            if (order.Count == 0) return;
            for (int i = 0; i < deck.Length; i++) Hand[order[i % order.Count]] |= 1 << deck[i];
            for (int s = 0; s < Seats; s++) if ((Hand[s] & 1) != 0) Turn = s;
            AsideAfterDeal();
        }

        /// <summary>Active seats in table order starting at <paramref name="from"/>.</summary>
        public List<int> SeatOrder(int from)
        {
            var r = new List<int>();
            for (int k = 0; k < Seats; k++)
            {
                int s = ((from % Seats) + Seats + k) % Seats;
                if (IsActive(s)) r.Add(s);
            }
            return r;
        }

        /// <summary>The 9 of hearts must open the pile: it is still in a hand (nobody walked away with it).</summary>
        bool NineInPlay
        {
            get
            {
                for (int s = 0; s < Seats; s++) if (IsActive(s) && (Hand[s] & 1) != 0) return true;
                return false;
            }
        }

        /// <summary>Is laying <paramref name="mask"/> a legal move for <paramref name="seat"/> now? <paramref name="why"/> = a Polish reason when not.</summary>
        public bool CanPlay(int seat, int mask, out string why)
        {
            why = null;
            if (Over || seat != Turn || !IsActive(seat)) { why = "to nie twoja kolej"; return false; }
            return PanCards.LegalSet(mask, Hand[seat], Top, NineInPlay, out why);
        }

        public bool CanPlay(int seat, int mask) => CanPlay(seat, mask, out _);

        /// <summary>How many cards "Biorę" takes now (0 = none to take: the pile is empty or just the 9 of hearts).</summary>
        public int TakeCount
        {
            get
            {
                int keep = Pile.Count > 0 && Pile[0] == PanCards.NineHearts ? 1 : 0;
                return System.Math.Min(3, System.Math.Max(0, Pile.Count - keep));
            }
        }

        public bool CanTake(int seat) => !Over && seat == Turn && IsActive(seat) && TakeCount > 0;

        /// <summary>Lays the cards (legal move assumed checked); returns true when the game ended with it.</summary>
        public bool Play(int seat, int mask)
        {
            LastAside = 0;
            Hand[seat] &= ~mask;
            foreach (int c in PanCards.List(mask)) if (c != PanCards.NineHearts) Pile.Add(c);
            if ((mask & 1) != 0) Pile.Insert(0, PanCards.NineHearts); // the 9 of hearts always lies at the bottom
            if (Hand[seat] == 0)
            {
                Active &= ~(1 << seat);
                Out.Add(seat);
            }
            else LayAsideAces(seat); // only aces left: onto the table, out of the game
            return AfterMove(seat);
        }

        /// <summary>Takes the top cards of the pile; returns the taken mask.</summary>
        public int Take(int seat)
        {
            int n = TakeCount, taken = 0;
            for (int i = 0; i < n; i++)
            {
                int c = Pile[Pile.Count - 1];
                Pile.RemoveAt(Pile.Count - 1);
                taken |= 1 << c;
            }
            Hand[seat] |= taken;
            AfterMove(seat);
            return taken;
        }

        /// <summary>A player walked away: out of the game, the cards go out of play. True when that ended the game.</summary>
        public bool Remove(int seat)
        {
            if (!IsActive(seat) || Over) return false;
            Hand[seat] = 0;
            Active &= ~(1 << seat);
            Left |= 1 << seat;
            if (ActiveCount <= 1)
            {
                Over = true;
                Pan = seat; // walking away from a game you would otherwise have won does not save you
                Turn = -1;
                return true;
            }
            if (Turn == seat) Turn = Next(seat);
            return false;
        }

        bool AfterMove(int seat)
        {
            if (ActiveCount <= 1)
            {
                Over = true;
                Pan = -1;
                for (int s = 0; s < Seats; s++) if (IsActive(s)) Pan = s;
                Turn = -1;
                return true;
            }
            Turn = Next(seat);
            return false;
        }

        /// <summary>Next active seat after <paramref name="from"/> in table order.</summary>
        public int Next(int from)
        {
            for (int k = 1; k <= Seats; k++)
            {
                int s = (from + k) % Seats;
                if (IsActive(s)) return s;
            }
            return -1;
        }

        /// <summary>All legal sets for the seat to move (singles, threes, fours), lowest first.</summary>
        public List<int> LegalPlays(int seat)
        {
            var r = new List<int>();
            if (Over || seat != Turn) return r;
            int hand = Hand[seat];
            for (int rank = 0; rank < 6; rank++)
            {
                int same = hand & PanCards.RankMask(rank);
                if (same == 0) continue;
                foreach (int c in PanCards.List(same)) if (CanPlay(seat, 1 << c)) r.Add(1 << c);
                int n = PanCards.Bits(same);
                if (n >= 3)
                    foreach (int c in PanCards.List(same))
                    {
                        int three = same & ~(1 << c);
                        if (n == 4 && CanPlay(seat, three)) r.Add(three);
                    }
                if (n == 3 && CanPlay(seat, same)) r.Add(same);
                if (n == 4 && CanPlay(seat, same)) r.Add(same);
            }
            return r;
        }

        /// <summary>Time ran out: take if possible, else lay the lowest legal single card. Returns the played mask (0 = took).</summary>
        public int AutoMove(int seat)
        {
            if (CanTake(seat))
            {
                Take(seat);
                return 0;
            }
            var plays = LegalPlays(seat);
            int pick = 0;
            foreach (int m in plays) if (PanCards.Bits(m) == 1) { pick = m; break; }
            if (pick == 0 && plays.Count > 0) pick = plays[0];
            if (pick != 0) Play(seat, pick);
            return pick;
        }
    }
}
