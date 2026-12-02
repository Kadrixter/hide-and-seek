using System.Collections;
using System.Collections.Generic;
using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.MiniGames
{
    /// <summary>
    /// -testpan &lt;dir&gt; on every instance (host + 1..5 clients): PAN at the card table. Switches: -panseat N (seat,
    /// default host 0 / client 1), -panplayers N (how many sit), -panidle K (this player lets the clock run out on his
    /// K-th move of game 1), -panleave K (gets up after his K-th move of game 2), -panrounds N (games, default 2).
    /// The server should get -panturn 8 for a short clock. The host also runs the rules check (PanRulesCheck).
    /// Moves go through the HUD (card clicks + "Połóż" / "Biorę"); one illegal set is tried on purpose.
    /// Checks: E prompt, seating, ready panel, deal (counts add up to 24, 9 kier starts), own hand = public count,
    /// the server refusing an illegal set, the clock, the end with one PAN, the rematch, getting up mid-game.
    /// </summary>
    public sealed partial class MiniGameProbe
    {
        int _panMoves, _panShots;
        bool _panAsideShot;
        bool _panTriedIllegal;

        IEnumerator PanRun()
        {
            var t = MiniGameTables.Pan;
            var me = NetPlayer.Local;
            int seat = ArgInt("-panseat", _host ? 0 : 1), expect = ArgInt("-panplayers", 2);
            int idleAt = ArgInt("-panidle", -1), leaveAt = ArgInt("-panleave", -1), rounds = ArgInt("-panrounds", 2);
            _prefixOverride = $"s{seat}_";
            if (t == null) { Log("no card table => FAIL"); yield break; }
            if (_host)
            {
                Log($"table at {t.transform.position} => OK");
                // The rules check runs on a worker thread (pure C#): the host must keep answering the joining clients.
                var pass = new int[1];
                var lines = new System.Collections.Concurrent.ConcurrentQueue<string>();
                var job = System.Threading.Tasks.Task.Run(() => PanRulesCheck.Run((name, ok, detail) =>
                {
                    if (ok) System.Threading.Interlocked.Increment(ref pass[0]); else lines.Enqueue($"rules FAIL {name} {detail}");
                    if (name.StartsWith("random")) lines.Enqueue($"rules: {name} {detail}");
                }, 3000));
                while (!job.IsCompleted) yield return null;
                while (lines.TryDequeue(out string line)) Log(line);
                int fail = job.IsFaulted ? 1 : job.Result;
                Log($"rules check: passed {pass[0]} failed {fail} => {(fail == 0 ? "OK" : "FAIL")}");
                RenderTable(t, "00_lobby_far", new Vector3(-3.6f, 2.7f, -2.6f), 62f);
                RenderTable(t, "00_table_empty", new Vector3(-1.5f, 1.7f, -1.3f), 50f);
                Render("00_top", t.transform.position + new Vector3(-0.01f, 3.4f, 0.01f), t.transform.position, 90f);
                SaveAtlas();
            }
            // The E prompt from where a player walks up to the seat.
            me.TeleportLocal(t.LeavePoint(seat), t.SeatYaw(seat));
            yield return new WaitForSeconds(0.5f);
            Vector3 eye = t.LeavePoint(seat) + Vector3.up * 1.6f, fwd = (t.Centre - eye).normalized;
            bool prompt = MiniGameTables.TryPrompt(eye, fwd, (c, tr) => true, out int pg, out int ps, out _, out string text, out _);
            Log($"prompt: '{text}' game {pg} seat {ps} => {(prompt && pg == MatchManager.GamePan ? "OK" : "FAIL")}");
            yield return new WaitForSeconds(_host ? 0f : 1f + seat * 0.3f);
            yield return SitDown(t, seat);
            for (float w = 0f; w < 40f && t.State.Seated < expect; w += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(0.8f);
            Log($"seated {t.State.Seated}/{expect}, panel {MiniGameHud.PanLobbyShown} => {(t.State.Seated >= expect && MiniGameHud.PanLobbyShown ? "OK" : "FAIL")}");
            Shot(Prefix() + "01_lobby");
            for (int round = 1; round <= rounds; round++)
            {
                yield return new WaitForSeconds(0.5f + seat * 0.25f);
                int before = t.State.Round;
                bool clicked = round == 1 ? MiniGameHud.PanTestReady() : true;
                if (round > 1) me.MiniRematchRpc(); // R
                for (float w = 0f; w < 30f && !(t.State.Phase == PanState.Playing && t.State.Round > before); w += Time.deltaTime) yield return null;
                var s = t.State;
                int sum = 0;
                for (int i = 0; i < PanState.Seats; i++) sum += s.Count[i];
                Log($"game {round}: ready clicked {clicked}, phase {s.Phase}, round {s.Round}, counts sum {sum}, turn seat {s.Turn} => {(s.Phase == PanState.Playing && sum == PanCards.Count ? "OK" : "FAIL")}");
                yield return new WaitForSeconds(2.6f); // deal animation
                Shot(Prefix() + $"1{round}_dealt");
                if (seat == s.Turn) Log($"I start: 9 kier in my hand {(PanHand.Mask & 1) != 0} => {((PanHand.Mask & 1) != 0 ? "OK" : "FAIL")}");
                Log($"own hand {PanCards.Bits(PanHand.Mask)} cards = public count {t.State.Count[seat]} => {(PanCards.Bits(PanHand.Mask) == t.State.Count[seat] ? "OK" : "FAIL")}");
                _panMoves = 0;
                yield return PanPlay(t, me, seat, round == 1 ? idleAt : -1, round == 2 ? leaveAt : -1);
                if (t.LocalSeat < 0)
                {
                    Log("got up during the game => OK");
                    yield return PanAfterLeave(t);
                    yield break;
                }
                for (float w = 0f; w < 60f && t.State.Phase == PanState.Playing; w += Time.deltaTime) yield return null;
                s = t.State;
                int withCards = 0;
                for (int i = 0; i < PanState.Seats; i++) if (s.InGame(i) && s.Count[i] > 0 && (s.Left & (1 << i)) == 0) withCards++;
                Log($"game {round} over: PAN seat {s.Pan} ({(s.Pan >= 0 ? t.SeatNick(s.Pan) : "-")}), out order '{s.OutOrder}', left {s.Left}, still holding {withCards} => {(s.Phase == PanState.Over && s.Pan >= 0 && withCards <= 1 ? "OK" : "FAIL")}");
                yield return new WaitForSeconds(1.2f);
                Shot(Prefix() + $"4{round}_over");
            }
        }

        /// <summary>Plays until the game ends (or this player has no cards / gets up).</summary>
        IEnumerator PanPlay(PanTable t, NetPlayer me, int seat, int idleAt, int leaveAt)
        {
            var rnd = new System.Random(seat * 977 + t.State.Round);
            float until = Time.time + 400f;
            while (Time.time < until && t.State.Phase == PanState.Playing)
            {
                var s = t.State;
                if (!s.StillPlaying(seat)) { yield return null; continue; }
                if (s.Turn != seat || t.Flying > 0 || PanCards.Bits(PanHand.Mask) != s.Count[seat]) { yield return null; continue; }
                _panMoves++;
                if (_panMoves == leaveAt)
                {
                    Log($"getting up during game {s.Round} with {s.Count[seat]} cards");
                    me.MiniLeaveRpc();
                    for (float w = 0f; w < 5f && t.LocalSeat >= 0; w += Time.deltaTime) yield return null;
                    yield break;
                }
                if (_panMoves == idleAt)
                {
                    double ends = s.TurnEnds;
                    int seq = s.Seq, cards = s.Count[seat];
                    Log($"idling on purpose, clock {(ends - MatchManager.Instance.Now):0.0} s");
                    Shot(Prefix() + "30_clock");
                    for (float w = 0f; w < 45f && t.State.Seq == seq; w += Time.deltaTime) yield return null;
                    Log($"clock ran out: server moved for me ({t.State.Note}), cards {cards} -> {t.State.Count[seat]} => {(t.State.Seq != seq && t.State.Count[seat] != cards ? "OK" : "FAIL")}");
                    continue;
                }
                yield return new WaitForSeconds(0.2f + (float)rnd.NextDouble() * 0.3f);
                s = t.State;
                if (s.Turn != seat || s.Phase != PanState.Playing) continue;
                int hand = PanHand.Mask;
                var plays = Legal(hand, s.Top);
                int take = TakeCountOf(s);
                if (!_panTriedIllegal && s.Top >= 0)
                {
                    // One illegal set on purpose: the HUD refuses it, and the server too when sent past the HUD.
                    int bad = 0;
                    foreach (int c in PanCards.List(hand)) if (PanCards.Rank(c) < PanCards.Rank(s.Top)) { bad = 1 << c; break; }
                    if (bad != 0)
                    {
                        _panTriedIllegal = true;
                        bool hud = MiniGameHud.PanTestPlay(bad);
                        int seq = s.Seq;
                        me.PanPlayRpc(bad);
                        yield return new WaitForSeconds(0.6f);
                        Log($"illegal {PanCards.Name(PanCards.List(bad)[0])} on {PanCards.Name(s.Top)}: HUD refused {!hud}, hand kept {(PanHand.Mask & bad) != 0}, still my turn {t.State.Turn == seat} => {(!hud && (PanHand.Mask & bad) != 0 && t.State.Turn == seat ? "OK" : "FAIL")}");
                        _ = seq;
                        if (t.State.Turn != seat) continue;
                    }
                }
                // Bots play like a careful player: the lowest card that goes, take only when stuck (or rarely).
                bool doTake = take > 0 && (plays.Count == 0 || rnd.NextDouble() < 0.06);
                bool ok;
                string what;
                if (doTake) { ok = MiniGameHud.PanTestTake(); what = $"take {take}"; }
                else
                {
                    int pick = plays[0];
                    foreach (int m in plays) if (PanCards.Bits(m) >= 3 && rnd.NextDouble() < 0.6) { pick = m; break; }
                    ok = MiniGameHud.PanTestPlay(pick);
                    what = PanCards.Describe(pick);
                }
                int seqNow = t.State.Seq;
                for (float w = 0f; w < 4f && t.State.Seq == seqNow; w += Time.deltaTime) yield return null;
                if (!ok || t.State.Seq == seqNow) Log($"move {_panMoves} ({what}) => FAIL (hud {ok})");
                else if (_panMoves <= 2 || _panMoves % 5 == 0) Log($"move {_panMoves}: {what}, pile {t.State.PileCount} => OK");
                if (_host && !_panAsideShot && !string.IsNullOrEmpty(t.State.Aside))
                {
                    _panAsideShot = true;
                    yield return new WaitForSeconds(0.8f);
                    Render("60_aside", t.transform.position + new Vector3(-0.01f, 1.75f, 0.01f), t.transform.position, 80f);
                    Log($"aces aside on the table: '{t.State.Aside}' => OK");
                }
                if (_panShots < 3 && _panMoves % 4 == 2)
                {
                    _panShots++;
                    yield return new WaitForSeconds(0.15f);
                    Shot(Prefix() + $"2{_panShots}_move");
                    if (_host) RenderTable(t, $"2{_panShots}_side", new Vector3(-1.75f, 2.0f, -1.0f), 50f); // between seats 3 and 4
                }
            }
        }

        IEnumerator PanAfterLeave(PanTable t)
        {
            yield return new WaitForSeconds(1.5f);
            Log($"after getting up: seat free {t.State.SeatOf(NetPlayer.Local.NetworkObjectId) < 0}, own hand cleared {PanHand.Mask == 0}, phase {t.State.Phase} note '{t.State.Note}' => {(PanHand.Mask == 0 ? "OK" : "FAIL")}");
            for (float w = 0f; w < 400f && t.State.Phase == PanState.Playing; w += Time.deltaTime) yield return null;
            Log($"watching: game ended, PAN seat {t.State.Pan}, left mask {t.State.Left} => {(t.State.Phase != PanState.Playing ? "OK" : "FAIL")}");
            Render("50_after_leave", t.transform.TransformPoint(new Vector3(1.6f, 1.8f, -1.6f)), t.Centre, 55f);
        }

        static int TakeCountOf(PanState s)
        {
            int keep = s.PileCount > 0 && s.PileCard(0) == PanCards.NineHearts ? 1 : 0;
            return Mathf.Clamp(s.PileCount - keep, 0, 3);
        }

        static List<int> Legal(int hand, int top)
        {
            var r = new List<int>();
            bool nine = (hand & 1) != 0;
            for (int rank = 0; rank < 6; rank++)
            {
                int same = hand & PanCards.RankMask(rank);
                if (same == 0) continue;
                foreach (int c in PanCards.List(same)) if (PanCards.LegalSet(1 << c, hand, top, nine, out _)) r.Add(1 << c);
                if (PanCards.Bits(same) >= 3)
                {
                    if (PanCards.LegalSet(same, hand, top, nine, out _)) r.Add(same);
                    if (PanCards.Bits(same) == 4)
                        foreach (int c in PanCards.List(same))
                            if (PanCards.LegalSet(same & ~(1 << c), hand, top, nine, out _)) r.Add(same & ~(1 << c));
                }
            }
            return r;
        }

        void SaveAtlas()
        {
            if (_dir == null) return;
            System.IO.Directory.CreateDirectory(_dir);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(_dir, "atlas.png"), PanCardArt.Atlas.EncodeToPNG());
        }
    }
}
