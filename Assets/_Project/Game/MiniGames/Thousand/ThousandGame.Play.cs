using System.Collections.Generic;

namespace HideAndSeek.Game.MiniGames.Thousand
{
    /// <summary>
    /// TYSIĄC: the tricks and the score. The declarer leads the first trick; the winner of a trick leads the next one.
    /// One must follow suit and, when one can, beat the card winning the trick; without the suit one must play a trump
    /// (and beat a trump already in the trick when one can); without either any card. Leading a king or a queen whose
    /// partner is in the hand, after winning at least one trick, may be a meld: it scores (kier 100, karo 80, trefl 60,
    /// pik 40) and its suit becomes trumps. At the end the declarer scores his bid when he made at least that many points
    /// (cards + melds; 2 players: + the 2 cards he laid aside), else loses it; the others score their points rounded to 10.
    /// </summary>
    public sealed partial class ThousandGame
    {
        /// <summary>Cards <paramref name="p"/> may play now (0 = not his turn).</summary>
        public int LegalMask(int p)
        {
            if (Phase != Play || p != Turn || p < 0) return 0;
            int hand = Hand[p];
            if (Trick.Count == 0) return hand;
            int lead = ThousandCards.Suit(Trick[0]);
            int best = Trick[ThousandCards.TrickWinner(Trick, Trump)];
            bool trumped = Trump >= 0 && lead != Trump && ThousandCards.Suit(best) == Trump;
            int follow = hand & ThousandCards.SuitMask(lead);
            if (follow != 0) return trumped ? follow : Higher(follow, best, follow);
            if (Trump >= 0)
            {
                int tr = hand & ThousandCards.SuitMask(Trump);
                if (tr != 0) return trumped ? Higher(tr, best, tr) : tr;
            }
            return hand;
        }

        /// <summary>The cards of <paramref name="set"/> stronger than <paramref name="best"/> (same suit), or <paramref name="fallback"/> when none is.</summary>
        static int Higher(int set, int best, int fallback)
        {
            int r = 0;
            foreach (int c in ThousandCards.List(set))
                if (ThousandCards.Suit(c) == ThousandCards.Suit(best) && ThousandCards.Strength(c) > ThousandCards.Strength(best)) r |= 1 << c;
            return r != 0 ? r : fallback;
        }

        /// <summary>May <paramref name="p"/> lead <paramref name="card"/> as a meld now?</summary>
        public bool CanMeld(int p, int card)
        {
            if (Phase != Play || p != Turn || Trick.Count != 0 || Tricks[p] < 1) return false;
            int r = ThousandCards.Rank(card), s = ThousandCards.Suit(card);
            if (r != ThousandCards.King && r != ThousandCards.Queen) return false;
            int pair = ThousandCards.Pair(s);
            return (Hand[p] & pair) == pair && (Melds[p] & (1 << s)) == 0;
        }

        public bool CanPlay(int p, int card, bool meld, out string why)
        {
            why = null;
            if (Phase != Play || p != Turn) { why = "to nie twoja kolej"; return false; }
            if (card < 0 || card >= ThousandCards.Count || (Hand[p] & (1 << card)) == 0) { why = "nie masz tej karty"; return false; }
            if ((LegalMask(p) & (1 << card)) == 0)
            {
                int lead = ThousandCards.Suit(Trick[0]);
                why = (Hand[p] & ThousandCards.SuitMask(lead)) != 0
                    ? $"trzeba dołożyć do koloru ({ThousandCards.SuitName(lead)}) i przebić, jeśli się da"
                    : $"nie masz koloru - trzeba dać atut ({ThousandCards.SuitName(Trump)})";
                return false;
            }
            if (meld && !CanMeld(p, card))
            {
                why = Tricks[p] < 1 ? "meldować można dopiero po wzięciu lewy" : Trick.Count != 0 ? "meldować można tylko wychodząc" : "to nie jest para K + D";
                return false;
            }
            return true;
        }

        /// <summary>Plays a card (optionally as a meld). Returns false when illegal (nothing changes).</summary>
        public bool PlayCard(int p, int card, bool meld)
        {
            if (!CanPlay(p, card, meld, out _)) return false;
            TrickClosed = false;
            if (meld)
            {
                int s = ThousandCards.Suit(card);
                Melds[p] |= 1 << s;
                Trump = s;
            }
            if (Trick.Count == 0) Leader = p;
            Hand[p] &= ~(1 << card);
            Trick.Add(card);
            Act(meld ? ActMeld : ActPlay, p, card);
            if (Trick.Count < InDeal)
            {
                Turn = NextActive(p);
                return true;
            }
            int w = PlayerAt(Leader, ThousandCards.TrickWinner(Trick, Trump));
            foreach (int c in Trick) Taken[w] |= 1 << c;
            Tricks[w]++;
            LastTrick.Clear();
            LastTrick.AddRange(Trick);
            LastLeader = Leader;
            LastWinner = w;
            Trick.Clear();
            Leader = Turn = w;
            TrickClosed = true;
            bool empty = true;
            for (int q = 0; q < N; q++) if (Sits(q) && Hand[q] != 0) empty = false;
            if (empty) FinishDeal();
            return true;
        }

        /// <summary>Points made this deal by <paramref name="p"/> so far: cards won + melds (+ the declarer's laid-aside cards, 2 players).</summary>
        public int PointsOf(int p)
        {
            if (!Sits(p)) return 0;
            int pts = ThousandCards.PointsOfMask(Taken[p]) + ThousandCards.MeldSum(Melds[p]);
            if (N == 2 && p == Declarer) pts += ThousandCards.PointsOfMask(Discard);
            return pts;
        }

        void FinishDeal()
        {
            for (int p = 0; p < Max; p++) { DealPoints[p] = 0; DealDelta[p] = 0; }
            for (int p = 0; p < N; p++)
            {
                if (!Sits(p)) continue;
                int pts = PointsOf(p);
                DealPoints[p] = pts;
                DealDelta[p] = p == Declarer ? (pts >= Bid ? Bid : -Bid) : ThousandCards.Round10(pts);
                Score[p] += DealDelta[p];
            }
            HasResult = true;
            Turn = -1;
            int top = -1;
            for (int p = 0; p < N; p++)
            {
                if (Score[p] < Goal) continue;
                if (top < 0 || Score[p] > Score[top] || (Score[p] == Score[top] && p == Declarer)) top = p;
            }
            if (top >= 0)
            {
                Winner = top;
                Phase = MatchOver;
            }
            else Phase = DealOver;
        }

        // ================================================================ the clock

        /// <summary>
        /// Time ran out: the server moves for the player - pas, the first musik, the two cheapest cards away, keep the
        /// bid, the weakest legal card (a meld when leading with a pair after a trick). Returns a Polish description.
        /// </summary>
        public string AutoMove(int p)
        {
            switch (Phase)
            {
                case Bidding:
                    DoPass(p);
                    return "pas";
                case ChooseMusik:
                    DoChooseMusik(p, 0);
                    return "bierze pierwszy musik";
                case Give:
                {
                    var cheap = Cheapest(Hand[p]);
                    DoGive(p, cheap[0], cheap[1]);
                    return N == 2 ? "odkłada dwie najsłabsze karty" : "oddaje dwie najsłabsze karty";
                }
                case Raise:
                    DoRaise(p, Bid);
                    return $"zostaje przy {Bid}";
                case Play:
                {
                    int legal = LegalMask(p);
                    if (Trick.Count == 0)
                    {
                        int bestMeld = -1;
                        foreach (int c in ThousandCards.List(legal))
                            if (ThousandCards.Rank(c) == ThousandCards.King && CanMeld(p, c)
                                && (bestMeld < 0 || ThousandCards.MeldValue[ThousandCards.Suit(c)] > ThousandCards.MeldValue[ThousandCards.Suit(bestMeld)])) bestMeld = c;
                        if (bestMeld >= 0)
                        {
                            PlayCard(p, bestMeld, true);
                            return "melduje: " + ThousandCards.Name(bestMeld);
                        }
                    }
                    int pick = Weakest(legal);
                    if (pick >= 0) PlayCard(p, pick, false);
                    return pick >= 0 ? ThousandCards.Name(pick) : "";
                }
            }
            return "";
        }

        /// <summary>The two cards worth least (points, then strength).</summary>
        public static int[] Cheapest(int hand)
        {
            var l = ThousandCards.List(hand);
            l.Sort((a, b) => ThousandCards.Points(a) != ThousandCards.Points(b) ? ThousandCards.Points(a).CompareTo(ThousandCards.Points(b)) : ThousandCards.Strength(a).CompareTo(ThousandCards.Strength(b)));
            return new[] { l.Count > 0 ? l[0] : -1, l.Count > 1 ? l[1] : -1 };
        }

        public static int Weakest(int mask)
        {
            int pick = -1;
            foreach (int c in ThousandCards.List(mask))
                if (pick < 0 || ThousandCards.Strength(c) < ThousandCards.Strength(pick)
                    || (ThousandCards.Strength(c) == ThousandCards.Strength(pick) && ThousandCards.Points(c) < ThousandCards.Points(pick))) pick = c;
            return pick;
        }

        /// <summary>Cards of all players in the deal + musiks + laid aside + won (tests: always the whole deck).</summary>
        public int AllCards()
        {
            int m = Musik | Musik2 | OutMusik | Discard;
            for (int p = 0; p < N; p++) m |= Hand[p] | Taken[p];
            foreach (int c in Trick) m |= 1 << c;
            return m;
        }

        /// <summary>Copies of the players in this deal in play order from the first after the dealer (tests, HUD).</summary>
        public List<int> DealOrder()
        {
            var r = new List<int>();
            int p = NextActive(Dealer);
            for (int i = 0; i < InDeal && p >= 0; i++) { r.Add(p); p = NextActive(p); }
            return r;
        }
    }
}
