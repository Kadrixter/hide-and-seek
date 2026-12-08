using System.Collections.Generic;

namespace HideAndSeek.Game.MiniGames.Thousand
{
    /// <summary>
    /// The 24 cards of TYSIĄC: the same deck and the same card ids as PAN (<see cref="Pan.PanCards"/>: id = rank * 4 + suit,
    /// rank 0..5 = 9, 10, W, D, K, A; suit 0 kier, 1 karo, 2 trefl, 3 pik), so the card art is shared. In TYSIĄC the
    /// order inside a suit is A > 10 > K > D > W > 9 and the points are A 11, 10 10, K 4, D 3, W 2, 9 0 (120 in the deck).
    /// A king and a queen of one suit in one hand are a meld (meldunek): kier 100, karo 80, trefl 60, pik 40.
    /// </summary>
    public static class ThousandCards
    {
        public const int Count = 24, DeckPoints = 120, BaseLimit = 120;
        public const int Nine = 0, Ten = 1, Jack = 2, Queen = 3, King = 4, Ace = 5;
        static readonly int[] StrengthOf = { 0, 4, 1, 2, 3, 5 };
        static readonly int[] PointsOf = { 0, 10, 2, 3, 4, 11 };
        static readonly string[] RankNames = { "9", "10", "W", "D", "K", "A" };
        static readonly string[] SuitNames = { "kier", "karo", "trefl", "pik" };
        static readonly string[] SuitGenitive = { "kierowy", "karowy", "treflowy", "pikowy" };
        /// <summary>Meld value per suit (kier, karo, trefl, pik).</summary>
        public static readonly int[] MeldValue = { 100, 80, 60, 40 };

        public static int Card(int rank, int suit) => rank * 4 + suit;
        public static int Rank(int card) => card >> 2;
        public static int Suit(int card) => card & 3;
        public static int Strength(int card) => StrengthOf[Rank(card)];
        public static int Points(int card) => PointsOf[Rank(card)];
        public static string Name(int card) => RankNames[Rank(card)] + " " + SuitNames[Suit(card)];
        public static string RankName(int card) => RankNames[Rank(card)];
        public static string SuitName(int suit) => suit >= 0 && suit < 4 ? SuitNames[suit] : "-";
        /// <summary>"kierowy" style adjective (meldunek kierowy).</summary>
        public static string SuitAdjective(int suit) => suit >= 0 && suit < 4 ? SuitGenitive[suit] : "";

        /// <summary>All six cards of a suit.</summary>
        public static int SuitMask(int suit) => 0x111111 << suit;
        /// <summary>The king and the queen of a suit.</summary>
        public static int Pair(int suit) => (1 << Card(King, suit)) | (1 << Card(Queen, suit));

        public static int Bits(int mask)
        {
            int n = 0;
            for (uint m = (uint)mask; m != 0; m &= m - 1) n++;
            return n;
        }

        /// <summary>Cards of a mask, lowest id first.</summary>
        public static List<int> List(int mask)
        {
            var r = new List<int>();
            for (int c = 0; c < Count; c++) if ((mask & (1 << c)) != 0) r.Add(c);
            return r;
        }

        /// <summary>Cards of a mask sorted for a hand: by suit (kier, karo, trefl, pik), strongest first.</summary>
        public static List<int> Sorted(int mask)
        {
            var r = List(mask);
            r.Sort((a, b) => Suit(a) != Suit(b) ? Suit(a).CompareTo(Suit(b)) : Strength(b).CompareTo(Strength(a)));
            return r;
        }

        public static int PointsOfMask(int mask)
        {
            int p = 0;
            for (int c = 0; c < Count; c++) if ((mask & (1 << c)) != 0) p += Points(c);
            return p;
        }

        /// <summary>Suits (bit per suit) whose king and queen are both in <paramref name="hand"/>.</summary>
        public static int MeldsIn(int hand)
        {
            int m = 0;
            for (int s = 0; s < 4; s++) if ((hand & Pair(s)) == Pair(s)) m |= 1 << s;
            return m;
        }

        /// <summary>Sum of the meld values of a suit bit mask.</summary>
        public static int MeldSum(int suits)
        {
            int v = 0;
            for (int s = 0; s < 4; s++) if ((suits & (1 << s)) != 0) v += MeldValue[s];
            return v;
        }

        /// <summary>
        /// The highest bid this hand allows: 120 without a meld in the hand (nobody may go higher without one), else
        /// 120 plus the melds held (more cannot be made).
        /// </summary>
        public static int MaxBid(int hand)
        {
            int melds = MeldsIn(hand);
            return melds == 0 ? BaseLimit : BaseLimit + MeldSum(melds);
        }

        /// <summary>Points rounded to the nearest 10 (5 goes up): 44 -> 40, 45 -> 50.</summary>
        public static int Round10(int x) => x >= 0 ? (x + 5) / 10 * 10 : -((-x + 5) / 10 * 10);

        /// <summary>Does <paramref name="a"/> beat <paramref name="best"/> (the card winning the trick so far)?</summary>
        public static bool Beats(int a, int best, int trump)
        {
            if (Suit(a) == Suit(best)) return Strength(a) > Strength(best);
            return trump >= 0 && Suit(a) == trump;
        }

        /// <summary>Index of the winning card of a trick (cards in play order).</summary>
        public static int TrickWinner(IReadOnlyList<int> trick, int trump)
        {
            int best = 0;
            for (int i = 1; i < trick.Count; i++) if (Beats(trick[i], trick[best], trump)) best = i;
            return best;
        }

        public static string Text(IEnumerable<int> cards)
        {
            var sb = new System.Text.StringBuilder();
            foreach (int c in cards) sb.Append((char)('a' + c));
            return sb.ToString();
        }

        public static string Text(int mask) => Text(List(mask));

        public static int FromText(string s)
        {
            int m = 0;
            if (s == null) return 0;
            foreach (char ch in s) if (ch >= 'a' && ch < 'a' + Count) m |= 1 << (ch - 'a');
            return m;
        }
    }
}
