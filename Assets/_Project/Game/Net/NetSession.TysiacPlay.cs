using System.Collections;
using HideAndSeek.Game.MiniGames;
using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.MiniGames.Thousand;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testtysiac, the moves of one player through the HUD (bot like: bids now and then, gives away the two cheapest
    /// cards, keeps the declaration, leads its strongest card, follows with its weakest legal one, melds when it can)
    /// and the checks made while watching the state change (NetSession.TysiacTests.cs).
    /// </summary>
    public partial class NetSession
    {
        private sealed class TyRun
        {
            public int Match, IdleAt, LeaveAt, Cards;
            public float Pace = 0.25f;
            public string Dir;
            public System.Random Rnd;
            public bool Left, TriedBid, TriedCard, Idled;
            public int SeenDeal = -1, SeenSeq = -1, MusikLogs, ScoreShots, PlayShots, Melds;
            public byte SeenPhase = 255;
            public bool DealChecked;
        }

        private IEnumerator TysiacPlayMatch(PanTable t, NetPlayer me, TyRun run)
        {
            var mm = MatchManager.Instance;
            float until = Time.time + 900f;
            while (Time.time < until && t.State.Phase == PanState.Playing)
            {
                var s = t.Thousand;
                int p = t.ThousandLocal;
                if (p < 0 || !t.ThousandOn) { yield return null; continue; }
                yield return TyObserve(t, s, p, run);
                s = t.Thousand;
                if (s.Turn != p || mm.Now < s.HoldUntil || t.ThousandDealing || ThousandCards.Bits(ThousandHand.Mask) != s.Count[p]) { yield return null; continue; }
                yield return new WaitForSeconds(run.Pace + (float)run.Rnd.NextDouble() * 0.3f);
                s = t.Thousand;
                if (s.Turn != p || mm.Now < s.HoldUntil || !t.ThousandOn) continue;
                int seq = s.Seq, hand = ThousandHand.Mask;
                bool ok = false;
                string what = "";
                switch (s.Phase)
                {
                    case ThousandGame.Bidding:
                    {
                        int max = ThousandCards.MaxBid(hand);
                        if (!run.TriedBid)
                        {
                            run.TriedBid = true;
                            int bad = max + 10;
                            bool hudOff = true;
                            foreach (int step in new[] { 10, 20, 30, 50 })
                                if (s.Bid + step > max) hudOff &= !MiniGameHud.ThousandTestActEnabled(s.Bid + step, out _);
                            me.ThousandBidRpc(bad);
                            yield return new WaitForSeconds(0.7f);
                            TyLog($"bid {bad} over my limit {max} ({(max == 120 ? "no meld" : "melds")}): HUD buttons over the limit off {hudOff}, server kept bid {t.Thousand.Bid} and my turn -> " +
                                  Tf(hudOff && t.Thousand.Bid == s.Bid && t.Thousand.Turn == p));
                            if (t.Thousand.Seq != seq && t.Thousand.Turn != p) continue;
                            s = t.Thousand;
                            seq = s.Seq;
                        }
                        int value = run.Rnd.NextDouble() < 0.35 && s.Bid + 10 <= max && s.Bid + 10 <= 130 ? s.Bid + 10 : 0;
                        if (run.Match == 1 && run.Cards == 0 && _tyShots < 1 && MiniGameHud.ThousandBarShown) { _tyShots++; Shot(run.Dir, _tyPrefix + "10_bidding"); yield return null; }
                        ok = MiniGameHud.ThousandTestAct(value);
                        what = value == 0 ? "pas" : "bid " + value;
                        break;
                    }
                    case ThousandGame.ChooseMusik:
                    {
                        if (run.Match == 1 && run.MusikLogs == 0) { Shot(run.Dir, _tyPrefix + "11_choose_musik"); yield return null; }
                        int which = run.Rnd.Next(2);
                        ok = MiniGameHud.ThousandTestAct(which);
                        what = "musik " + (which + 1);
                        break;
                    }
                    case ThousandGame.Give:
                    {
                        var two = ThousandGame.Cheapest(hand);
                        if (run.ScoreShots == 0 && run.Match == 1)
                        {
                            MiniGameHud.ThousandTestPick(two[0], two[1]);
                            yield return new WaitForSeconds(0.5f);
                            Shot(run.Dir, _tyPrefix + "20_give");
                            yield return null;
                        }
                        ok = MiniGameHud.ThousandTestCards(two[0], two[1], false);
                        what = $"give {ThousandCards.Name(two[0])}, {ThousandCards.Name(two[1])}";
                        break;
                    }
                    case ThousandGame.Raise:
                    {
                        int v = run.Rnd.NextDouble() < 0.2 && s.Bid + 10 <= ThousandCards.MaxBid(hand) ? s.Bid + 10 : s.Bid;
                        ok = MiniGameHud.ThousandTestAct(v);
                        what = "declare " + v;
                        break;
                    }
                    case ThousandGame.Play:
                    {
                        run.Cards++;
                        if (run.Cards == run.LeaveAt)
                        {
                            TyLog($"getting up in deal {s.DealNo} with {s.Count[p]} cards");
                            me.MiniLeaveRpc();
                            run.Left = true;
                            yield break;
                        }
                        if (run.Cards == run.IdleAt && !run.Idled)
                        {
                            run.Idled = true;
                            TyLog($"idling on purpose, clock {s.TurnEnds - mm.Now:0.0} s");
                            Shot(run.Dir, _tyPrefix + "30_clock");
                            for (float w = 0f; w < 45f && t.Thousand.Seq == seq; w += Time.deltaTime) yield return null;
                            TyLog($"clock ran out: the server played for me ('{t.Thousand.Note}'), cards {s.Count[p]} -> {t.Thousand.Count[p]} -> " +
                                  Tf(t.Thousand.Seq != seq && t.Thousand.Note.Contains("koniec czasu")));
                            continue;
                        }
                        int legal = TyLegal(s, p, hand);
                        int illegal = hand & ~legal;
                        if (!run.TriedCard && illegal != 0)
                        {
                            run.TriedCard = true;
                            int bad = ThousandCards.List(illegal)[0];
                            bool hud = MiniGameHud.ThousandTestCards(bad, -1, false);
                            me.ThousandPlayRpc(bad, false);
                            yield return new WaitForSeconds(0.7f);
                            TyLog($"illegal {ThousandCards.Name(bad)} on a trick of '{TyTrick(s)}' (trump {ThousandCards.SuitName(s.Trump)}): HUD refused {!hud}, card kept {(ThousandHand.Mask & (1 << bad)) != 0}, still my turn {t.Thousand.Turn == p} -> " +
                                  Tf(!hud && (ThousandHand.Mask & (1 << bad)) != 0 && t.Thousand.Turn == p));
                            s = t.Thousand;
                            seq = s.Seq;
                            if (s.Turn != p) continue;
                        }
                        int meldCard = -1;
                        if (s.TrickCount == 0 && s.Tricks[p] > 0)
                            foreach (int c in ThousandCards.List(hand))
                                if (ThousandCards.Rank(c) == ThousandCards.King && (hand & ThousandCards.Pair(ThousandCards.Suit(c))) == ThousandCards.Pair(ThousandCards.Suit(c))
                                    && (s.Melds[p] & (1 << ThousandCards.Suit(c))) == 0) meldCard = c;
                        if (meldCard >= 0)
                        {
                            ok = MiniGameHud.ThousandTestCards(meldCard, -1, true);
                            what = "meld " + ThousandCards.Name(meldCard);
                            run.Melds++;
                            break;
                        }
                        int pick = s.TrickCount == 0 ? TyStrongest(legal) : ThousandGame.Weakest(legal);
                        ok = MiniGameHud.ThousandTestCards(pick, -1, false);
                        what = ThousandCards.Name(pick);
                        break;
                    }
                }
                for (float w = 0f; w < 4f && t.Thousand.Seq == seq; w += Time.deltaTime) yield return null;
                if (!ok || t.Thousand.Seq == seq) TyLog($"move '{what}' in phase {s.Phase} -> {Tf(false)} (hud {ok})");
                else if (s.Phase != ThousandGame.Play || run.Cards <= 2) TyLog($"move: {what} -> PASS");
                if (s.Phase == ThousandGame.Play && run.PlayShots < 2 && t.Thousand.TrickCount >= System.Math.Min(2, t.Thousand.N - 1))
                {
                    run.PlayShots++;
                    yield return new WaitForSeconds(0.45f);
                    Shot(run.Dir, _tyPrefix + $"4{run.PlayShots}_play");
                    yield return null;
                    if (mm.IsServer) TyRender(t, run.Dir, _tyPrefix + $"4{run.PlayShots}_table", new Vector3(-1.35f, 1.95f, 0.78f));
                }
            }
        }

        /// <summary>Checks on the state as it changes (every player, also the one sitting a deal out).</summary>
        private IEnumerator TyObserve(PanTable t, ThousandState s, int p, TyRun run)
        {
            int dealKey = s.Match * 1000 + s.DealNo;
            if (dealKey != run.SeenDeal && s.Phase == ThousandGame.Bidding)
            {
                run.SeenDeal = dealKey;
                run.DealChecked = false;
            }
            if (!run.DealChecked && s.Phase == ThousandGame.Bidding && !t.ThousandDealing)
            {
                for (float w = 0f; w < 3f && ThousandCards.Bits(ThousandHand.Mask) != s.Count[p]; w += Time.deltaTime) yield return null;
                run.DealChecked = true;
                s = t.Thousand;
                int per = s.N == 2 ? 10 : 7;
                bool counts = true;
                for (int q = 0; q < s.N; q++) counts &= s.Count[q] == (s.Sits(q) ? per : 0);
                int musik = s.MusikHidden + s.Musik2Hidden;
                bool sitting = !s.Sits(p);
                TyLog($"deal {s.DealNo} ({s.N} players): dealer {t.ThNick(s.Dealer)}{(s.N == 4 ? " sits out" : " plays")}, counts {TyCounts(s)}, musik {s.MusikHidden}{(s.N == 2 ? "+" + s.Musik2Hidden : "")}, own hand {ThousandCards.Bits(ThousandHand.Mask)} = public {s.Count[p]}{(sitting ? " (I sit out: no cards, I see the table)" : "")} -> " +
                      Tf(counts && musik == (s.N == 2 ? 4 : 3) && ThousandCards.Bits(ThousandHand.Mask) == s.Count[p]));
                if (sitting && run.ScoreShots == 0) { Shot(run.Dir, _tyPrefix + "15_dealer_sits_out"); yield return null; }
            }
            if (s.Seq == run.SeenSeq) yield break;
            run.SeenSeq = s.Seq;
            byte was = run.SeenPhase;
            run.SeenPhase = s.Phase;
            if (s.Phase == was) yield break;
            if (s.Phase == ThousandGame.Give && run.MusikLogs < 2)
            {
                run.MusikLogs++;
                yield return new WaitForSeconds(0.3f);
                int want = s.N == 2 ? 2 : 3;
                TyLog($"musik taken by {t.ThNick(s.Declarer)} for {s.Bid}: shown to me {ThousandCards.Bits(s.MusikShownMask)} cards ({TyCards(s.MusikShownMask)}), on my HUD {MiniGameHud.ThousandMusikShown} -> " +
                      Tf(ThousandCards.Bits(s.MusikShownMask) == want && MiniGameHud.ThousandMusikShown == want));
                if (run.MusikLogs == 1 && run.Match == 1) { Shot(run.Dir, _tyPrefix + "12_musik"); yield return null; }
            }
            if (s.Phase == ThousandGame.Play && (was == ThousandGame.Raise || was == ThousandGame.Give))
            {
                int per = s.N == 2 ? 10 : 8;
                bool counts = true;
                for (int q = 0; q < s.N; q++) if (s.Sits(q)) counts &= s.Count[q] == per;
                TyLog($"after the musik: counts {TyCounts(s)}, declaration {s.Bid} by {t.ThNick(s.Declarer)} -> {Tf(counts)}");
            }
            if (s.Phase == ThousandGame.DealOver || s.Phase == ThousandGame.MatchOver)
            {
                bool ok = s.HasResult && s.Declarer >= 0 && (s.DealDelta[s.Declarer] == s.Bid || s.DealDelta[s.Declarer] == -s.Bid);
                for (int q = 0; q < s.N; q++)
                {
                    if (q == s.Declarer) continue;
                    if (!s.Sits(q)) ok &= s.DealDelta[q] == 0;
                    else ok &= s.DealDelta[q] % 10 == 0 && s.DealDelta[q] >= 0 && s.DealDelta[q] == ThousandCards.Round10(s.DealPoints[q]);
                }
                yield return new WaitForSeconds(0.6f);
                bool table = s.Phase == ThousandGame.MatchOver || MiniGameHud.ThousandScoreShown;
                TyLog($"deal {s.DealNo} scored: {t.ThNick(s.Declarer)} played {s.Bid}, made {s.DealPoints[s.Declarer]} -> {s.DealDelta[s.Declarer]:+0;-0}; scores {TyScores(t, s)}; table {table} -> {Tf(ok && table)}");
                if (run.ScoreShots++ == 0 && s.Phase == ThousandGame.DealOver) { Shot(run.Dir, _tyPrefix + $"5{run.Match}_deal_table"); yield return null; }
            }
            if (s.Act == ThousandGame.ActMeld && s.ActCard >= 0)
                TyLog($"meld seen: {t.ThNick(s.ActPlayer)} {ThousandCards.SuitAdjective(ThousandCards.Suit(s.ActCard))}, trump {ThousandCards.SuitName(s.Trump)} -> {Tf(s.Trump == ThousandCards.Suit(s.ActCard))}");
        }

        static int TyLegal(ThousandState s, int me, int hand)
        {
            var g = new ThousandGame { N = s.N, Dealer = s.Dealer, Phase = ThousandGame.Play, Turn = me, Trump = s.Trump };
            g.Hand[me] = hand;
            for (int i = 0; i < s.TrickCount; i++) g.Trick.Add(s.TrickCard(i));
            return g.LegalMask(me);
        }

        static int TyStrongest(int mask)
        {
            int best = -1;
            foreach (int c in ThousandCards.List(mask)) if (best < 0 || ThousandCards.Strength(c) > ThousandCards.Strength(best)) best = c;
            return best;
        }

        static string TyCards(int mask)
        {
            var sb = new System.Text.StringBuilder();
            foreach (int c in ThousandCards.Sorted(mask)) sb.Append(sb.Length > 0 ? ", " : "").Append(ThousandCards.Name(c));
            return sb.ToString();
        }

        static string TyTrick(ThousandState s)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.TrickCount; i++) sb.Append(i > 0 ? ", " : "").Append(ThousandCards.Name(s.TrickCard(i)));
            return sb.ToString();
        }

        static string TyCounts(ThousandState s)
        {
            var sb = new System.Text.StringBuilder();
            for (int q = 0; q < s.N; q++) sb.Append(q > 0 ? "/" : "").Append(s.Count[q]);
            return sb.ToString();
        }

        static string TyScores(PanTable t, ThousandState s)
        {
            var sb = new System.Text.StringBuilder();
            for (int q = 0; q < s.N; q++) sb.Append(q > 0 ? ", " : "").Append(t.ThNick(q)).Append(' ').Append(s.Score[q]);
            return sb.ToString();
        }
    }
}
