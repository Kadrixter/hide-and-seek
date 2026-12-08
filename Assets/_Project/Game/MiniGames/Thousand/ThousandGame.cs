using System.Collections.Generic;

namespace HideAndSeek.Game.MiniGames.Thousand
{
    /// <summary>
    /// One match of TYSIĄC (pure rules; the server referees with it, the tests simulate it). 2-4 players, players 0..N-1
    /// in table order (<see cref="Seat"/> = their seats at the card table), a match runs deal after deal until somebody
    /// has <see cref="Goal"/> points (1000). The deal goes round the table (<see cref="Dealer"/>).
    /// <para>4 players: the dealer sits the deal out; the other three get 7 cards each, 3 go to the musik.
    /// 3 players: everybody plays, the dealer too, 7 cards each and a musik of 3. 2 players: 10 cards each and two
    /// musiks of 2 (the winner of the bidding picks one and shows it, the other is laid aside without points).</para>
    /// <para>Bidding: the first player after the dealer opens at 100 (he has to), then in turn +10 steps or "pas"
    /// until one is left. Nobody may bid above 120 without a meld in the hand (<see cref="ThousandCards.MaxBid"/>). The
    /// winner takes the musik (shown to everybody), gives one card to each of the other two players (2 players: lays 2
    /// cards aside, they count for him) and may raise the bid. Then he leads the first trick (ThousandGame.Play.cs).</para>
    /// No "beczka" (no 800 rule). A player who walks away drops out of the match; the deal starts again without him.
    /// </summary>
    public sealed partial class ThousandGame
    {
        public const int Max = 4;
        public const byte None = 0, Bidding = 1, ChooseMusik = 2, Give = 3, Raise = 4, Play = 5, DealOver = 6, MatchOver = 7;
        public const byte ActNone = 0, ActDeal = 1, ActBid = 2, ActPass = 3, ActMusik = 4, ActGive = 5, ActRaise = 6, ActPlay = 7, ActMeld = 8;

        public int Goal = 1000;
        /// <summary>Players in the match (2..4).</summary>
        public int N;
        public readonly int[] Seat = new int[Max];
        public readonly int[] Score = new int[Max];
        public readonly int[] Hand = new int[Max];
        /// <summary>Each player's last word in the bidding of this deal: -1 = none yet, 0 = pas, else the bid.</summary>
        public readonly int[] LastBid = new int[Max];
        /// <summary>Melds declared this deal (bit per suit).</summary>
        public readonly int[] Melds = new int[Max];
        /// <summary>Cards won in tricks this deal.</summary>
        public readonly int[] Taken = new int[Max];
        public readonly int[] Tricks = new int[Max];
        /// <summary>Result of the last finished deal: points made (cards + melds) and the change of the score.</summary>
        public readonly int[] DealPoints = new int[Max], DealDelta = new int[Max];
        public bool HasResult;
        public int Dealer = -1, DealNo;
        public byte Phase;
        /// <summary>The musik (3 cards; 2 players: the first of the two musiks of 2) and the second musik (2 players).</summary>
        public int Musik, Musik2;
        /// <summary>The musik taken by the winner of the bidding, shown to everybody until the first card is played.</summary>
        public int MusikShown;
        /// <summary>2 players: the musik not chosen (aside, no points) and the 2 cards laid aside by the declarer (his points).</summary>
        public int OutMusik, Discard;
        public int Bid, Declarer = -1, Passed, Turn = -1, Trump = -1, Leader = -1;
        public readonly List<int> Trick = new();
        public readonly List<int> LastTrick = new();
        public int LastLeader = -1, LastWinner = -1;
        public int Winner = -1;
        /// <summary>The last action (for the server's public state): what, by whom, which card (plays only).</summary>
        public byte LastAct;
        public int LastActor = -1, LastCard = -1;
        /// <summary>Set by <see cref="PlayCard"/> when the card closed a trick.</summary>
        public bool TrickClosed;

        /// <summary>Plays this deal (4 players: everybody but the dealer).</summary>
        public bool Sits(int p) => p >= 0 && p < N && (N < 4 || p != Dealer);
        /// <summary>Players in the deal: 3 (4 or 3 at the table) or 2.</summary>
        public int InDeal => N >= 3 ? 3 : N;
        public bool Running => Phase >= Bidding && Phase <= Play;

        /// <summary>Next player after <paramref name="p"/> who plays this deal.</summary>
        public int NextActive(int p)
        {
            for (int k = 1; k <= N; k++)
            {
                int q = ((p + k) % N + N) % N;
                if (Sits(q)) return q;
            }
            return -1;
        }

        /// <summary>The player who plays the i-th card of a trick led by <paramref name="leader"/>.</summary>
        public int PlayerAt(int leader, int i)
        {
            int p = leader;
            for (int k = 0; k < i; k++) p = NextActive(p);
            return p;
        }

        public int PlayerOfSeat(int seat)
        {
            for (int p = 0; p < N; p++) if (Seat[p] == seat) return p;
            return -1;
        }

        /// <summary>A new match: the players' seats in table order; scores 0; the first dealer drawn.</summary>
        public void StartMatch(IList<int> seats, int goal, System.Random rnd)
        {
            N = System.Math.Min(Max, seats.Count);
            for (int p = 0; p < Max; p++) { Seat[p] = p < N ? seats[p] : -1; Score[p] = 0; }
            Goal = goal;
            DealNo = 0;
            Winner = -1;
            HasResult = false;
            Dealer = N > 0 ? rnd.Next(N) - 1 : -1; // NewDeal moves it on by one
            Phase = None;
        }

        /// <summary>Back to nothing (no match).</summary>
        public void Clear()
        {
            N = 0;
            Phase = None;
            Winner = -1;
            HasResult = false;
            ClearDeal();
        }

        void ClearDeal()
        {
            for (int p = 0; p < Max; p++)
            {
                Hand[p] = Melds[p] = Taken[p] = Tricks[p] = 0;
                LastBid[p] = -1;
            }
            Musik = Musik2 = MusikShown = OutMusik = Discard = 0;
            Trick.Clear();
            LastTrick.Clear();
            Trump = -1;
            Passed = 0;
            Bid = 0;
            Declarer = Turn = Leader = LastLeader = LastWinner = -1;
            TrickClosed = false;
        }

        /// <summary>Shuffles and deals. <paramref name="advance"/>: the deal passes to the next player (false: the same dealer deals again).</summary>
        public void NewDeal(System.Random rnd, bool advance = true)
        {
            if (N < 2) return;
            if (advance || Dealer < 0) Dealer = ((Dealer + 1) % N + N) % N;
            DealNo++;
            ClearDeal();
            HasResult = false;
            var deck = new int[ThousandCards.Count];
            for (int i = 0; i < deck.Length; i++) deck[i] = i;
            for (int i = deck.Length - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            int first = NextActive(Dealer);
            int per = N == 2 ? 10 : 7, k = 0;
            for (int i = 0; i < InDeal; i++)
            {
                int p = PlayerAt(first, i);
                for (int c = 0; c < per; c++) Hand[p] |= 1 << deck[k++];
            }
            if (N == 2)
            {
                Musik = (1 << deck[k]) | (1 << deck[k + 1]);
                Musik2 = (1 << deck[k + 2]) | (1 << deck[k + 3]);
            }
            else Musik = (1 << deck[k]) | (1 << deck[k + 1]) | (1 << deck[k + 2]);
            Phase = Bidding;
            // The first player after the dealer must open at 100.
            Bid = 100;
            Declarer = first;
            LastBid[first] = 100;
            Turn = NextActive(first);
            Act(ActDeal, Dealer, -1);
        }

        void Act(byte act, int who, int card)
        {
            LastAct = act;
            LastActor = who;
            LastCard = card;
        }
    }
}
