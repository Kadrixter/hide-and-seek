using System.Collections.Generic;

namespace HideAndSeek.Game.MiniGames.Thousand
{
    /// <summary>
    /// TYSIĄC rules, the part before the first card (ThousandGame.cs): the bidding, the musik (2 players: the choice of
    /// one of two), giving away / laying aside two cards, the final declaration; and a player dropping out of the match.
    /// </summary>
    public sealed partial class ThousandGame
    {
        // ================================================================ bidding

        /// <summary>The lowest bid the player to move may make now (current + 10).</summary>
        public int MinBid => Bid + 10;
        public int MaxBidOf(int p) => p >= 0 && p < N ? ThousandCards.MaxBid(Hand[p]) : 0;

        public bool CanBid(int p, int value, out string why)
        {
            why = null;
            if (Phase != Bidding || p != Turn) { why = "to nie twoja kolej"; return false; }
            if (value % 10 != 0 || value < MinBid) { why = $"licytuje się co 10, najmniej {MinBid}"; return false; }
            int max = MaxBidOf(p);
            if (value > max) { why = max <= ThousandCards.BaseLimit ? "bez meldunku na ręce najwyżej 120" : $"z twoimi meldunkami najwyżej {max}"; return false; }
            return true;
        }

        public bool DoBid(int p, int value)
        {
            if (!CanBid(p, value, out _)) return false;
            Bid = value;
            Declarer = p;
            LastBid[p] = value;
            Act(ActBid, p, -1);
            AfterBid(p);
            return true;
        }

        public bool DoPass(int p)
        {
            if (Phase != Bidding || p != Turn) return false;
            Passed |= 1 << p;
            LastBid[p] = 0;
            Act(ActPass, p, -1);
            AfterBid(p);
            return true;
        }

        int StillBidding
        {
            get
            {
                int n = 0;
                for (int p = 0; p < N; p++) if (Sits(p) && (Passed & (1 << p)) == 0) n++;
                return n;
            }
        }

        void AfterBid(int p)
        {
            if (StillBidding <= 1)
            {
                EndBidding();
                return;
            }
            int q = p;
            for (int k = 0; k < N; k++)
            {
                q = NextActive(q);
                if ((Passed & (1 << q)) == 0) break;
            }
            Turn = q;
        }

        void EndBidding()
        {
            for (int p = 0; p < N; p++) if (Sits(p) && (Passed & (1 << p)) == 0) Declarer = p;
            Turn = Declarer;
            if (N == 2)
            {
                Phase = ChooseMusik;
                return;
            }
            MusikShown = Musik;
            Hand[Declarer] |= Musik;
            Musik = 0;
            Phase = Give;
        }

        // ================================================================ musik, giving away, raising

        /// <summary>2 players: the declarer picks musik 0 or 1; it is shown and goes into his hand, the other is laid aside.</summary>
        public bool DoChooseMusik(int p, int which)
        {
            if (Phase != ChooseMusik || p != Declarer || (which != 0 && which != 1)) return false;
            int chosen = which == 0 ? Musik : Musik2;
            OutMusik = which == 0 ? Musik2 : Musik;
            MusikShown = chosen;
            Musik = Musik2 = 0;
            Hand[p] |= chosen;
            Phase = Give;
            Act(ActMusik, p, which);
            return true;
        }

        /// <summary>The two opponents who get a card each (3-4 players): next after the declarer, then the one after him.</summary>
        public int GiveTarget(int i) => i == 0 ? NextActive(Declarer) : NextActive(NextActive(Declarer));

        public bool CanGive(int p, int a, int b, out string why)
        {
            why = null;
            if (Phase != Give || p != Declarer) { why = "to nie twoja kolej"; return false; }
            if (a == b || a < 0 || b < 0 || a >= ThousandCards.Count || b >= ThousandCards.Count) { why = "wybierz dwie różne karty"; return false; }
            if ((Hand[p] & (1 << a)) == 0 || (Hand[p] & (1 << b)) == 0) { why = "nie masz tych kart"; return false; }
            return true;
        }

        /// <summary>3-4 players: card <paramref name="a"/> to <see cref="GiveTarget"/>(0), <paramref name="b"/> to (1). 2 players: both laid aside.</summary>
        public bool DoGive(int p, int a, int b)
        {
            if (!CanGive(p, a, b, out _)) return false;
            Hand[p] &= ~((1 << a) | (1 << b));
            if (N == 2) Discard = (1 << a) | (1 << b);
            else
            {
                Hand[GiveTarget(0)] |= 1 << a;
                Hand[GiveTarget(1)] |= 1 << b;
            }
            Phase = Raise;
            Act(ActGive, p, -1);
            return true;
        }

        public bool CanRaise(int p, int value, out string why)
        {
            why = null;
            if (Phase != Raise || p != Declarer) { why = "to nie twoja kolej"; return false; }
            if (value == Bid) return true;
            if (value % 10 != 0 || value < Bid) { why = $"co najmniej {Bid}, co 10"; return false; }
            int max = MaxBidOf(p);
            if (value > max) { why = max <= ThousandCards.BaseLimit ? "bez meldunku na ręce najwyżej 120" : $"z twoimi meldunkami najwyżej {max}"; return false; }
            return true;
        }

        /// <summary>The final declaration (= the bid to keep it); the declarer leads the first trick.</summary>
        public bool DoRaise(int p, int value)
        {
            if (!CanRaise(p, value, out _)) return false;
            Bid = value;
            Phase = Play;
            Leader = Turn = Declarer;
            Act(ActRaise, p, value);
            return true;
        }

        // ================================================================ dropping out

        /// <summary>
        /// A player leaves the match (got up, timed out three times, disconnected). One left: the match is over and he
        /// wins it. Else the running deal is thrown in and the same dealer deals again without him (the deal moves on
        /// if he was the dealer). Returns true when the match ended.
        /// </summary>
        public bool Remove(int p, System.Random rnd)
        {
            if (p < 0 || p >= N) return false;
            for (int i = p; i < N - 1; i++)
            {
                Seat[i] = Seat[i + 1];
                Score[i] = Score[i + 1];
            }
            Seat[N - 1] = -1;
            Score[N - 1] = 0;
            int oldDealer = Dealer;
            N--;
            if (N <= 1)
            {
                ClearDeal();
                Winner = N == 1 ? 0 : -1;
                Phase = MatchOver;
                return true;
            }
            if (p < oldDealer) Dealer = oldDealer - 1;
            else if (p == oldDealer) Dealer = oldDealer % N; // the next player deals
            else Dealer = oldDealer;
            NewDeal(rnd, false);
            return false;
        }
    }
}
