using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Pan;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// Rule checks of PAN (pure C#; the editor test PanRulesTests and the player switch -testpanrules run it): fixed
    /// situations (the 9 of hearts opens, never two cards, not lower than the top, suits do not matter, taking keeps
    /// the 9 of hearts, walking away) and many random games of 2-6 players (random legal moves, random takes, now and
    /// then somebody walks away): no exception, the cards always add up, every game ends with exactly one PAN.
    /// </summary>
    public static class PanRulesCheck
    {
        /// <summary>Runs everything; <paramref name="report"/>(name, ok, detail) per check. Returns the number of failures.</summary>
        public static int Run(System.Action<string, bool, string> report, int games = 3000, int seed = 12345)
        {
            int fail = 0;
            void Check(string name, bool ok, string detail = "") { if (!ok) fail++; report(name, ok, detail); }
            int C(int rank, int suit) => rank * 4 + suit;
            int M(params int[] cards) { int m = 0; foreach (int c in cards) m |= 1 << c; return m; }

            // ---- fixed situations
            var g = new PanGame();
            g.Deal(0b11, new System.Random(1), 0);
            Check("deal 2 players: 12 + 12", PanCards.Bits(g.Hand[0]) == 12 && PanCards.Bits(g.Hand[1]) == 12 && (g.Hand[0] & g.Hand[1]) == 0);
            Check("holder of 9 kier starts", (g.Hand[g.Turn] & 1) != 0);
            foreach (int n in new[] { 3, 4, 5, 6 })
            {
                g.Deal((1 << n) - 1, new System.Random(n), 0);
                int min = 99, max = 0, all = 0;
                for (int s = 0; s < n; s++) { int b = PanCards.Bits(g.Hand[s]); min = System.Math.Min(min, b); max = System.Math.Max(max, b); all |= g.Hand[s]; }
                Check($"deal {n} players: whole deck, at most one card difference", all == PanCards.AllMask && max - min <= 1, $"{min}..{max}");
            }

            g = Fixed(new[] { M(C(0, 0), C(0, 1), C(0, 2), C(2, 0)), M(C(1, 0), C(5, 1), C(0, 3), C(3, 3)) }, 0);
            Check("first move: 9 kier alone ok", g.CanPlay(0, M(C(0, 0))));
            Check("first move: another card refused", !g.CanPlay(0, M(C(2, 0))));
            Check("first move: 9 kier + one nine (two cards) refused", !g.CanPlay(0, M(C(0, 0), C(0, 1))));
            Check("first move: three nines refused (one card only)", !g.CanPlay(0, M(C(0, 0), C(0, 1), C(0, 2))));
            Check("first move: 9 karo alone refused", !g.CanPlay(0, M(C(0, 1))));
            Check("nothing to take on an empty pile", !g.CanTake(0));
            g.Play(0, M(C(0, 0)));
            Check("turn passes on", g.Turn == 1);
            Check("not your turn refused", !g.CanPlay(0, M(C(2, 0))));
            Check("same rank of another suit ok (suits do not matter)", g.CanPlay(1, M(C(0, 3))));
            Check("higher card ok", g.CanPlay(1, M(C(5, 1))));
            Check("cards of two ranks refused", !g.CanPlay(1, M(C(1, 0), C(5, 1), C(3, 3))));
            Check("legal plays are single cards only", g.LegalPlays(1).TrueForAll(m => PanCards.Bits(m) == 1));
            g.Play(1, M(C(0, 3)));
            g.Play(0, M(C(0, 1)));
            Check("9 kier lies at the bottom", g.Pile.Count == 3 && g.Pile[0] == PanCards.NineHearts);
            Check("take 3 possible", g.CanTake(1) && g.TakeCount == 2);
            int took = g.Take(1);
            Check("take keeps 9 kier (2 taken from 3)", PanCards.Bits(took) == 2 && g.Pile.Count == 1 && g.Pile[0] == 0 && g.Turn == 0, $"took {PanCards.Bits(took)}");
            Check("only 9 kier left: nothing to take", !g.CanTake(0));

            g = Fixed(new[] { M(C(0, 0)), M(C(1, 0), C(2, 0)), M(C(1, 3), C(3, 0)) }, 0);
            g.Play(0, M(C(0, 0)));
            Check("empty hand: out of the game, not the PAN", !g.IsActive(0) && g.Out.Count == 1 && !g.Over && g.Turn == 1);
            g.Play(1, M(C(2, 0)));
            Check("lower than the top refused (10 on J)", g.Turn == 2 && !g.CanPlay(2, 0) && !g.CanPlay(2, M(C(1, 3))));
            Check("top J: D ok", g.CanPlay(2, M(C(3, 0))));
            g.Play(2, M(C(3, 0)));
            Check("skips players without cards", g.Turn == 1);
            g = Fixed(new[] { M(C(0, 0), C(4, 0)), M(C(1, 0)) }, 0);
            g.Play(0, M(C(0, 0)));
            g.Play(1, M(C(1, 0)));
            Check("last with cards is the PAN", g.Over && g.Pan == 0, $"pan {g.Pan}");

            g = Fixed(new[] { M(C(0, 0), C(4, 0)), M(C(1, 0), C(1, 1)), M(C(2, 2)) }, 0);
            g.Play(0, M(C(0, 0)));
            bool ended = g.Remove(1);
            Check("walking away: out, game goes on with two", !ended && !g.IsActive(1) && g.Turn == 2 && g.Hand[1] == 0);
            ended = g.Remove(2);
            Check("walking away leaving one player: the one who walked away is the PAN", ended && g.Over && g.Pan == 2);

            g = Fixed(new[] { M(C(0, 0), C(4, 0)), M(C(1, 0)) }, 0);
            g.Remove(0);
            Check("9 kier holder walks away 2 players: game over", g.Over && g.Pan == 0);
            g = Fixed(new[] { M(C(0, 0), C(4, 0)), M(C(1, 0), C(4, 1)), M(C(2, 3)) }, 0);
            g.Remove(0);
            Check("9 kier gone before the start: any card opens", g.Turn == 1 && g.CanPlay(1, M(C(4, 1))));
            g = Fixed(new[] { M(C(0, 0), C(5, 0), C(5, 3)), M(C(1, 0), C(4, 3)), M(C(3, 2)) }, 0);
            g.Play(0, M(C(0, 0)));
            Check("only aces left: laid aside on the table, out", g.Aside[0] == M(C(5, 0), C(5, 3)) && g.Hand[0] == 0 && !g.IsActive(0)
                && g.Pile.Count == 1 && g.Out.Count == 1 && g.Turn == 1 && g.LastAside == g.Aside[0] && !g.Over);
            g.Play(1, M(C(1, 0)));
            Check("aces on the table stay there (not on the pile)", g.Aside[0] != 0 && g.LastAside == 0 && g.Pile.Count == 2);
            Check("describe three queens", PanCards.Describe(M(C(3, 0), C(3, 1), C(3, 2))) == "trzy damy", PanCards.Describe(M(C(3, 0), C(3, 1), C(3, 2))));

            // ---- random games
            var rnd = new System.Random(seed);
            int ended0 = 0, maxMoves = 0, walked = 0, error = 0;
            long movesAll = 0;
            string firstError = "";
            for (int game = 0; game < games; game++)
            {
                try
                {
                    int players = 2 + game % 5;
                    int mask = 0;
                    var seats = new List<int> { 0, 1, 2, 3, 4, 5 };
                    for (int i = 0; i < players; i++) { int k = rnd.Next(seats.Count); mask |= 1 << seats[k]; seats.RemoveAt(k); }
                    g = new PanGame();
                    g.Deal(mask, rnd, rnd.Next(6));
                    int removedCards = 0, moves = 0;
                    double takeChance = rnd.NextDouble() * 0.4;
                    bool walkGame = game % 9 == 4;
                    while (!g.Over && moves < 20000)
                    {
                        int s = g.Turn;
                        if (s < 0 || !g.IsActive(s)) throw new System.Exception($"bad turn {s}");
                        if (walkGame && rnd.NextDouble() < 0.03)
                        {
                            int who = g.SeatOrder(rnd.Next(6))[0];
                            removedCards += PanCards.Bits(g.Hand[who]);
                            g.Remove(who);
                            walked++;
                            moves++;
                            continue;
                        }
                        var plays = g.LegalPlays(s);
                        foreach (int p in plays) if (!g.CanPlay(s, p)) throw new System.Exception("LegalPlays lists an illegal set");
                        if (g.CanTake(s) && (plays.Count == 0 || rnd.NextDouble() < takeChance)) g.Take(s);
                        else if (plays.Count > 0) g.Play(s, plays[rnd.Next(plays.Count)]);
                        else throw new System.Exception("no move at all");
                        moves++;
                        int sum = g.Pile.Count + removedCards, union = 0;
                        foreach (int c in g.Pile) union |= 1 << c;
                        for (int i = 0; i < PanGame.Seats; i++) { sum += PanCards.Bits(g.Hand[i]) + PanCards.Bits(g.Aside[i]); if ((union & (g.Hand[i] | g.Aside[i])) != 0) throw new System.Exception("card twice"); union |= g.Hand[i] | g.Aside[i]; }
                        if (sum != PanCards.Count) throw new System.Exception($"cards do not add up: {sum}");
                        if (g.Pile.Count > 0 && g.Pile[0] != PanCards.NineHearts && removedCards == 0) throw new System.Exception("9 kier not at the bottom");
                    }
                    if (!g.Over) throw new System.Exception("did not end in 20000 moves");
                    if (g.Pan < 0 || g.Pan >= PanGame.Seats || (mask & (1 << g.Pan)) == 0) throw new System.Exception($"bad PAN {g.Pan}");
                    if ((g.Left & (1 << g.Pan)) == 0 && PanCards.Bits(g.Hand[g.Pan]) == 0) throw new System.Exception("PAN without cards");
                    ended0++;
                    movesAll += moves;
                    maxMoves = System.Math.Max(maxMoves, moves);
                }
                catch (System.Exception e)
                {
                    error++;
                    if (firstError.Length == 0) firstError = $"game {game}: {e.Message}";
                }
            }
            Check($"random games: {games} played, all ended with one PAN", ended0 == games && error == 0,
                $"ended {ended0}, errors {error} {firstError}, moves avg {(games > 0 ? movesAll / games : 0)} max {maxMoves}, walk-aways {walked}");
            return fail;
        }

        /// <summary>A game with given hands (seat i = hands[i]), the turn at <paramref name="turn"/>, empty pile.</summary>
        static PanGame Fixed(int[] hands, int turn)
        {
            var g = new PanGame();
            g.Deal(0, new System.Random(0), 0);
            for (int i = 0; i < hands.Length; i++)
            {
                g.Hand[i] = hands[i];
                g.Active |= 1 << i;
                g.Dealt |= 1 << i;
            }
            g.Turn = turn;
            return g;
        }
    }
}
