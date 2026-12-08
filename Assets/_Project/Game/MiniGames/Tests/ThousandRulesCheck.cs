using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Thousand;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// Rule checks of TYSIĄC (pure C#; the editor test ThousandRulesTests and the host of -testtysiac run it): the deal
    /// for 4 (the dealer sits out), 3 and 2 players, the dealer going round, the bidding (from 100, +10 steps, pas, no more
    /// than 120 without a meld), the musik (2 players: one of two), giving away / laying aside, the final declaration,
    /// following suit and beating, trumps, melds (only when leading after a won trick; they set the trump), the trick
    /// winner, the score (bid made or lost, the others rounded to 10), the end at the goal, dropping out; then many
    /// random matches of 2, 3 and 4 players (random legal moves, the clock's moves now and then): no exception, the deck
    /// always complete, 120 card points per deal, every match ends with a winner at the goal.
    /// </summary>
    public static class ThousandRulesCheck
    {
        static int C(int rank, int suit) => ThousandCards.Card(rank, suit);
        static int M(params int[] cards) { int m = 0; foreach (int c in cards) m |= 1 << c; return m; }
        const int Kier = 0, Karo = 1, Trefl = 2, Pik = 3;
        const int R9 = ThousandCards.Nine, R10 = ThousandCards.Ten, W = ThousandCards.Jack, D = ThousandCards.Queen, K = ThousandCards.King, A = ThousandCards.Ace;

        /// <summary>Runs everything; <paramref name="report"/>(name, ok, detail) per check. Returns the number of failures.</summary>
        public static int Run(System.Action<string, bool, string> report, int matches = 300, int seed = 4321)
        {
            int fail = 0;
            void Check(string name, bool ok, string detail = "") { if (!ok) fail++; report(name, ok, detail); }
            var rnd = new System.Random(seed);

            // ---- the deal
            var g = Match(4, rnd);
            g.NewDeal(rnd);
            int dealer = g.Dealer;
            Check("4 players: the dealer sits out with no cards", g.Hand[dealer] == 0 && !g.Sits(dealer));
            bool seven = true;
            for (int p = 0; p < 4; p++) if (p != dealer && ThousandCards.Bits(g.Hand[p]) != 7) seven = false;
            Check("4 players: 7 cards each for the three, musik of 3", seven && ThousandCards.Bits(g.Musik) == 3 && g.AllCards() == (1 << 24) - 1);
            Check("4 players: the first after the dealer opens at 100", g.Declarer == g.NextActive(dealer) && g.Bid == 100 && g.LastBid[g.Declarer] == 100 && g.Turn == g.NextActive(g.Declarer));
            var seen = new HashSet<int>();
            for (int i = 0; i < 4; i++) { seen.Add(g.Dealer); g.NewDeal(rnd); }
            Check("4 players: the deal goes round (each deals once in 4 deals)", seen.Count == 4);

            g = Match(3, rnd);
            g.NewDeal(rnd);
            bool all7 = true;
            for (int p = 0; p < 3; p++) if (ThousandCards.Bits(g.Hand[p]) != 7) all7 = false;
            Check("3 players: everybody plays, the dealer too (7 each, musik 3)", all7 && g.Sits(g.Dealer) && ThousandCards.Bits(g.Musik) == 3 && g.AllCards() == (1 << 24) - 1);

            g = Match(2, rnd);
            g.NewDeal(rnd);
            Check("2 players: 10 cards each, two musiks of 2", ThousandCards.Bits(g.Hand[0]) == 10 && ThousandCards.Bits(g.Hand[1]) == 10
                && ThousandCards.Bits(g.Musik) == 2 && ThousandCards.Bits(g.Musik2) == 2 && g.AllCards() == (1 << 24) - 1);

            // ---- bidding
            g = Match(3, rnd);
            g.NewDeal(rnd);
            int a0 = g.Declarer, a1 = g.NextActive(a0), a2 = g.NextActive(a1);
            g.Hand[a1] = M(C(R9, Kier), C(R9, Karo), C(R9, Trefl), C(R9, Pik), C(W, Kier), C(W, Karo), C(W, Trefl)); // no meld
            g.Hand[a2] = M(C(K, Kier), C(D, Kier), C(W, Pik), C(K, Pik), C(D, Pik), C(A, Pik), C(R10, Pik));      // kier + pik melds
            Check("bid not in steps of 10 refused", !g.CanBid(a1, 105, out _));
            Check("bid not above the current refused", !g.CanBid(a1, 100, out _));
            Check("not your turn refused", !g.CanBid(a2, 110, out _));
            Check("without a meld above 120 refused", !g.CanBid(a1, 130, out string why130), why130);
            Check("bid 110 ok", g.DoBid(a1, 110) && g.Bid == 110 && g.Declarer == a1 && g.Turn == a2);
            Check("with melds kier + pik up to 260 (120 + 140)", g.CanBid(a2, 260, out _) && !g.CanBid(a2, 270, out _));
            g.DoBid(a2, 150);
            g.DoPass(a0);
            Check("bidding goes on among those who did not pass", g.Phase == ThousandGame.Bidding && g.Turn == a1);
            g.DoPass(a1);
            Check("one left: he wins the bidding, takes the musik (10 cards), musik shown", g.Phase == ThousandGame.Give && g.Declarer == a2
                && (g.Hand[a2] & g.MusikShown) == g.MusikShown && ThousandCards.Bits(g.MusikShown) == 3 && g.Musik == 0);

            g = Match(4, rnd);
            g.NewDeal(rnd);
            int first = g.Declarer;
            g.DoPass(g.Turn);
            g.DoPass(g.Turn);
            Check("everybody passes: the opener plays 100", g.Phase == ThousandGame.Give && g.Declarer == first && g.Bid == 100);
            var give = ThousandCards.List(g.Hand[first]);
            int t0 = g.GiveTarget(0), t1 = g.GiveTarget(1);
            Check("give: a card not in the hand refused", !g.CanGive(first, give[0], FirstNotIn(g.Hand[first]), out _));
            Check("give: the same card twice refused", !g.CanGive(first, give[0], give[0], out _));
            g.DoGive(first, give[0], give[1]);
            Check("give: one card to each of the two others (8 / 8 / 8)", (g.Hand[t0] & (1 << give[0])) != 0 && (g.Hand[t1] & (1 << give[1])) != 0
                && ThousandCards.Bits(g.Hand[first]) == 8 && ThousandCards.Bits(g.Hand[t0]) == 8 && ThousandCards.Bits(g.Hand[t1]) == 8 && g.Phase == ThousandGame.Raise);
            Check("declaration below the bid refused", !g.CanRaise(first, 90, out _));
            Check("declaration: keeping the bid ok, he leads", g.DoRaise(first, 100) && g.Phase == ThousandGame.Play && g.Turn == first && g.Leader == first);

            // ---- 2 players: the musik
            g = Match(2, rnd);
            g.NewDeal(rnd);
            int d2 = g.Declarer;
            g.DoPass(g.Turn);
            int m1 = g.Musik2;
            Check("2 players: the winner chooses a musik", g.Phase == ThousandGame.ChooseMusik && g.DoChooseMusik(d2, 1));
            Check("2 players: the chosen musik shown and in the hand (12), the other aside", g.MusikShown == m1 && (g.Hand[d2] & m1) == m1
                && ThousandCards.Bits(g.Hand[d2]) == 12 && ThousandCards.Bits(g.OutMusik) == 2 && g.Phase == ThousandGame.Give);
            var two = ThousandCards.List(g.Hand[d2]);
            g.DoGive(d2, two[0], two[1]);
            Check("2 players: 2 cards laid aside, 10 left", ThousandCards.Bits(g.Hand[d2]) == 10 && ThousandCards.Bits(g.Discard) == 2 && g.AllCards() == (1 << 24) - 1);

            // ---- following suit, beating, trumps
            g = PlaySetup(new[] { M(C(R10, Kier), C(R9, Pik)), M(C(K, Kier), C(R9, Kier), C(A, Pik)), M(C(A, Trefl), C(R9, Trefl), C(W, Karo)) }, -1);
            g.PlayCard(0, C(R10, Kier), false);
            Check("must follow suit (K / 9 kier, not A pik)", g.LegalMask(1) == M(C(K, Kier), C(R9, Kier)));
            g = PlaySetup(new[] { M(C(K, Kier), C(R9, Pik)), M(C(A, Kier), C(R9, Kier), C(A, Pik)), M(C(A, Trefl), C(R9, Trefl), C(W, Karo)) }, -1);
            g.PlayCard(0, C(K, Kier), false);
            Check("must beat when one can (A kier only)", g.LegalMask(1) == M(C(A, Kier)) && !g.CanPlay(1, C(R9, Kier), false, out _));
            g = PlaySetup(new[] { M(C(K, Kier), C(R9, Pik)), M(C(R9, Karo), C(A, Pik)), M(C(R10, Karo), C(W, Karo), C(R9, Trefl)) }, Karo);
            g.PlayCard(0, C(K, Kier), false);
            Check("no suit: must play a trump", g.LegalMask(1) == M(C(R9, Karo)));
            g.PlayCard(1, C(R9, Karo), false);
            Check("no suit, trick trumped: must beat the trump", g.LegalMask(2) == M(C(R10, Karo), C(W, Karo)));
            g = PlaySetup(new[] { M(C(K, Kier), C(R9, Pik)), M(C(R9, Karo), C(A, Pik)), M(C(R9, Kier), C(A, Kier), C(W, Karo)) }, Karo);
            g.PlayCard(0, C(K, Kier), false);
            g.PlayCard(1, C(R9, Karo), false);
            Check("trick trumped: following the led suit with any card of it", g.LegalMask(2) == M(C(R9, Kier), C(A, Kier)));
            g.PlayCard(2, C(A, Kier), false);
            Check("the trump wins the trick (9 karo over A kier)", g.LastWinner == 1 && g.Turn == 1 && g.Tricks[1] == 1);
            g = PlaySetup(new[] { M(C(R10, Trefl), C(R9, Pik)), M(C(A, Pik), C(R9, Kier)), M(C(K, Trefl), C(W, Karo)) }, -1);
            g.PlayCard(0, C(R10, Trefl), false);
            Check("no suit, no trump: any card", g.LegalMask(1) == M(C(A, Pik), C(R9, Kier)));
            g.PlayCard(1, C(A, Pik), false);
            g.PlayCard(2, C(K, Trefl), false);
            Check("off-suit ace does not win; 10 over K of the led suit", g.LastWinner == 0);

            // ---- melds
            g = PlaySetup(new[] { M(C(K, Kier), C(D, Kier), C(R9, Pik)), M(C(A, Pik), C(R9, Kier), C(W, Pik)), M(C(K, Trefl), C(W, Karo), C(R10, Pik)) }, -1);
            Check("meld before winning a trick refused", !g.CanMeld(0, C(K, Kier)));
            g.Tricks[0] = 1;
            Check("meld after a won trick, leading K with D: ok", g.CanMeld(0, C(K, Kier)) && g.CanMeld(0, C(D, Kier)));
            g.PlayCard(0, C(K, Kier), true);
            Check("meld scores 100 and makes kier trumps", g.Trump == Kier && g.Melds[0] == 1 && g.PointsOf(0) == 100 + 0);
            Check("meld when not leading refused", !g.CanPlay(1, C(R9, Kier), true, out _));
            Check("the meld values: 100 / 80 / 60 / 40", ThousandCards.MeldValue[Kier] == 100 && ThousandCards.MeldValue[Karo] == 80 && ThousandCards.MeldValue[Trefl] == 60 && ThousandCards.MeldValue[Pik] == 40);
            Check("card points: A 11, 10 10, K 4, D 3, W 2, 9 0 = 120", ThousandCards.PointsOfMask((1 << 24) - 1) == 120 && ThousandCards.Points(C(A, Pik)) == 11 && ThousandCards.Points(C(W, Pik)) == 2);

            // ---- the score
            Check("rounding: 44 -> 40, 45 -> 50, 0 -> 0", ThousandCards.Round10(44) == 40 && ThousandCards.Round10(45) == 50 && ThousandCards.Round10(0) == 0);
            g = LastTrick(declarerPoints: 118, bid: 120);
            Check("declarer short of his bid: -bid; defenders rounded", g.DealDelta[0] == -120 && g.DealDelta[1] % 10 == 0 && g.DealDelta[2] % 10 == 0 && g.Phase == ThousandGame.DealOver, $"{g.DealPoints[0]} {g.DealDelta[0]} / {g.DealPoints[1]} {g.DealDelta[1]} / {g.DealPoints[2]} {g.DealDelta[2]}");
            g = LastTrick(declarerPoints: 125, bid: 120);
            Check("declarer made it: +bid (not his points)", g.DealDelta[0] == 120 && g.DealPoints[0] >= 120, $"{g.DealPoints[0]} -> {g.DealDelta[0]}");
            g = LastTrick(declarerPoints: 125, bid: 120, score0: 900);
            Check("reaching 1000 ends the match, the winner is the one at the goal", g.Phase == ThousandGame.MatchOver && g.Winner == 0 && g.Score[0] == 1020);

            // ---- dropping out
            g = Match(4, rnd);
            g.NewDeal(rnd);
            g.Score[2] = 70;
            int seat3 = g.Seat[3];
            bool over = g.Remove(1, rnd);
            Check("4 -> 3 players: the deal starts again, nobody sits out", !over && g.N == 3 && g.Phase == ThousandGame.Bidding && g.Sits(g.Dealer)
                && ThousandCards.Bits(g.Hand[g.Dealer]) == 7 && g.Score[1] == 70 && g.Seat[2] == seat3);
            g.Remove(0, rnd);
            Check("3 -> 2 players: 10 cards each", g.N == 2 && ThousandCards.Bits(g.Hand[0]) == 10 && ThousandCards.Bits(g.Hand[1]) == 10);
            over = g.Remove(0, rnd);
            Check("2 -> 1: the match is over, the one left wins", over && g.Phase == ThousandGame.MatchOver && g.Winner == 0 && g.N == 1);

            // ---- random matches
            foreach (int n in new[] { 2, 3, 4 })
            {
                int deals = 0, melds = 0, made = 0, bad = 0, ended = 0;
                string firstBad = "";
                for (int m = 0; m < matches; m++)
                {
                    try
                    {
                        if (!RandomMatch(n, new System.Random(seed + n * 100003 + m), ref deals, ref melds, ref made, out string err)) { bad++; if (firstBad.Length == 0) firstBad = err; }
                        else ended++;
                    }
                    catch (System.Exception e) { bad++; if (firstBad.Length == 0) firstBad = e.GetType().Name + ": " + e.Message; }
                }
                Check($"random {n} players: {matches} matches to 500", bad == 0 && ended == matches, $"deals {deals}, melds {melds}, bids made {made}{(bad > 0 ? ", first error: " + firstBad : "")}");
            }
            return fail;
        }

        static int Strongest(List<int> cards)
        {
            int best = cards[0];
            foreach (int c in cards) if (ThousandCards.Strength(c) > ThousandCards.Strength(best)) best = c;
            return best;
        }

        static int FirstNotIn(int hand)
        {
            for (int c = 0; c < 24; c++) if ((hand & (1 << c)) == 0) return c;
            return 0;
        }

        static ThousandGame Match(int n, System.Random rnd)
        {
            var g = new ThousandGame();
            var seats = new List<int>();
            for (int i = 0; i < n; i++) seats.Add(i);
            g.StartMatch(seats, 1000, rnd);
            return g;
        }

        /// <summary>3 players (dealer 0 plays), play phase, player 0 leads, the given hands and trump.</summary>
        static ThousandGame PlaySetup(int[] hands, int trump)
        {
            var g = Match(3, new System.Random(1));
            g.Dealer = 2;
            g.Phase = ThousandGame.Play;
            for (int p = 0; p < 3; p++) g.Hand[p] = hands[p];
            g.Trump = trump;
            g.Declarer = 0;
            g.Bid = 100;
            g.Leader = g.Turn = 0;
            return g;
        }

        /// <summary>A deal one trick from its end: the declarer (0) has won cards worth about <paramref name="declarerPoints"/>.</summary>
        static ThousandGame LastTrick(int declarerPoints, int bid, int score0 = 0)
        {
            // Last trick: 9 kier, 9 karo, 9 trefl (no points); player 0 leads and wins it.
            int last = M(C(R9, Kier), C(R9, Karo), C(R9, Trefl));
            var g = PlaySetup(new[] { M(C(R9, Kier)), M(C(R9, Karo)), M(C(R9, Trefl)) }, -1);
            g.Bid = bid;
            g.Score[0] = score0;
            // Hand out the other 21 cards: the declarer takes the strongest until he reaches the points, the rest alternate.
            var rest = ThousandCards.List(((1 << 24) - 1) & ~last);
            rest.Sort((a, b) => ThousandCards.Points(b).CompareTo(ThousandCards.Points(a)));
            int pts = 0, k = 0;
            foreach (int c in rest)
            {
                if (pts + ThousandCards.Points(c) <= declarerPoints && ThousandCards.Points(c) > 0) { g.Taken[0] |= 1 << c; pts += ThousandCards.Points(c); }
                else g.Taken[1 + (k++ % 2)] |= 1 << c;
            }
            g.Tricks[0] = g.Tricks[1] = g.Tricks[2] = 2;
            g.PlayCard(0, C(R9, Kier), false);
            g.PlayCard(1, C(R9, Karo), false);
            g.PlayCard(2, C(R9, Trefl), false);
            return g;
        }

        /// <summary>One whole match with random legal moves; false + why when an invariant broke.</summary>
        static bool RandomMatch(int n, System.Random r, ref int deals, ref int melds, ref int made, out string err)
        {
            err = "";
            var g = Match(n, r);
            g.Goal = 500; // random play loses most bids: a goal of 1000 can take hundreds of deals
            int guard = 0;
            while (g.Phase != ThousandGame.MatchOver && guard++ < 5000)
            {
                g.NewDeal(r);
                deals++;
                var scores = new int[4];
                for (int p = 0; p < n; p++) scores[p] = g.Score[p];
                int steps = 0;
                while (g.Running && steps++ < 200)
                {
                    int p = g.Turn;
                    if (p < 0) { err = "no player to move"; return false; }
                    if (r.NextDouble() < 0.05) { g.AutoMove(p); }
                    else if (g.Phase == ThousandGame.Bidding)
                    {
                        int max = g.MaxBidOf(p);
                        if (g.MinBid <= max && r.NextDouble() < 0.35) g.DoBid(p, g.MinBid + 10 * r.Next(0, System.Math.Min(3, (max - g.MinBid) / 10 + 1)));
                        else g.DoPass(p);
                    }
                    else if (g.Phase == ThousandGame.ChooseMusik) g.DoChooseMusik(p, r.Next(2));
                    else if (g.Phase == ThousandGame.Give)
                    {
                        var h = ThousandCards.List(g.Hand[p]);
                        int a = h[r.Next(h.Count)], b;
                        do b = h[r.Next(h.Count)]; while (b == a);
                        g.DoGive(p, a, b);
                    }
                    else if (g.Phase == ThousandGame.Raise) g.DoRaise(p, r.NextDouble() < 0.3 && g.Bid + 10 <= g.MaxBidOf(p) ? g.Bid + 10 : g.Bid);
                    else
                    {
                        var legal = ThousandCards.List(g.LegalMask(p));
                        if (legal.Count == 0) { err = "no legal card"; return false; }
                        // Half careful (the strongest when leading, else the weakest that goes), half random.
                        int c = r.NextDouble() < 0.5 ? legal[r.Next(legal.Count)] : g.Trick.Count == 0 ? Strongest(legal) : ThousandGame.Weakest(g.LegalMask(p));
                        bool meld = g.CanMeld(p, c) && r.NextDouble() < 0.8;
                        if (meld) melds++;
                        if (!g.PlayCard(p, c, meld)) { err = "a legal card refused"; return false; }
                    }
                    if (g.Running && g.AllCards() != (1 << 24) - 1) { err = $"deck not complete in phase {g.Phase}"; return false; }
                }
                if (g.Running) { err = "deal did not end"; return false; }
                int cardPts = 0;
                for (int p = 0; p < n; p++) cardPts += ThousandCards.PointsOfMask(g.Taken[p]);
                cardPts += ThousandCards.PointsOfMask(g.Discard) + ThousandCards.PointsOfMask(g.OutMusik);
                if (cardPts != 120) { err = $"card points {cardPts} != 120"; return false; }
                for (int p = 0; p < n; p++)
                {
                    if (!g.Sits(p)) { if (g.Score[p] != scores[p]) { err = "the dealer's score changed while sitting out"; return false; } continue; }
                    int d = g.Score[p] - scores[p];
                    if (p == g.Declarer) { if (d != g.Bid && d != -g.Bid) { err = $"declarer got {d} on a bid of {g.Bid}"; return false; } if (d > 0) made++; }
                    else if (d % 10 != 0 || d < 0) { err = $"defender got {d}"; return false; }
                }
            }
            if (g.Phase != ThousandGame.MatchOver || g.Winner < 0 || g.Score[g.Winner] < g.Goal) { err = $"match did not end properly ({g.Phase}, winner {g.Winner})"; return false; }
            return true;
        }
    }
}
