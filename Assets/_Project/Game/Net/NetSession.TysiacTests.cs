using System.Collections;
using HideAndSeek.Game.MiniGames;
using HideAndSeek.Game.MiniGames.Pan;
using HideAndSeek.Game.MiniGames.Thousand;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// TYSIĄC at the card table (-testtysiac &lt;dir&gt; on every instance: the host + 1..3 clients joined with -join).
    /// Switches: -tysiacseat N (seat, default host 0 / client 1), -tysiacplayers N (how many sit, 2-4), -tysiacmatches M
    /// (matches, default 1), -tysiacidle K (lets the clock run out on the own K-th card of match 1), -tysiacleave K
    /// (gets up after the own K-th card of the last match), -tysiacpace S (seconds before each own move, default 0.25),
    /// -tysiacvideo DIR (frames of the first match for a film). The server should get -panturn 6 -tysiacdo 100 -tysiacpauza 4
    /// (short clock, a short match, a short score table). The host also runs the rules check (ThousandRulesCheck).
    /// Everything goes through the HUD (the "Tysiąc" choice, "Gotowy", the bidding bar, the fan, "Oddaj" / "Zagraj" /
    /// "Melduj"); one bid over the limit and one illegal card are tried on purpose (the HUD and the server refuse them).
    /// Checks: the deal (7 / 10 cards, musik 3 / 2 + 2, the 4-player dealer holds nothing), own hand = public count, the
    /// musik visible to everybody, 8 / 8 / 8 after giving away, the clock's move, the score of every deal, the end of the
    /// match with the final table, a player getting up (the match goes on without him), no exceptions.
    /// Logs: [TysiacTest] nick: ... PASS / FAIL, a RESULT line, then quits. NetSession.TysiacPlay.cs: the moves.
    /// </summary>
    public partial class NetSession
    {
        private static int _tyFails, _tyErrors, _tyShots;
        private static string _tyNick = "", _tyPrefix = "";

        private static void TyLog(string s) => Debug.Log($"[TysiacTest] {_tyNick}: {s}");
        private static string Tf(bool ok) { if (!ok) _tyFails++; return Pf(ok); }

        private static void TyErr(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || (type == LogType.Error && !msg.Contains("[TysiacTest]"))) _tyErrors++;
        }

        private static int TyArg(string name, int def) => int.TryParse(ArgOr(name, def.ToString()), out int v) ? v : def;

        private IEnumerator TysiacTest(string dir)
        {
            _tyFails = _tyErrors = _tyShots = 0;
            Application.logMessageReceived += TyErr;
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || MiniGameTables.Pan == null) { mm = MatchManager.Instance; yield return null; }
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
            bool host = mm.IsServer;
            var t = MiniGameTables.Pan;
            var me = NetPlayer.Local;
            _tyNick = me.Nick;
            int seat = TyArg("-tysiacseat", host ? 0 : 1), expect = TyArg("-tysiacplayers", 4), matches = TyArg("-tysiacmatches", 1);
            int idleAt = TyArg("-tysiacidle", -1), leaveAt = TyArg("-tysiacleave", -1);
            _tyPrefix = $"{expect}p_s{seat}_";
            yield return new WaitForSeconds(1.5f);
            if (host)
            {
                // Pure C# on a worker thread: the host keeps answering the joining clients meanwhile.
                var pass = new int[1];
                var lines = new System.Collections.Concurrent.ConcurrentQueue<string>();
                var job = System.Threading.Tasks.Task.Run(() => ThousandRulesCheck.Run((name, ok, detail) =>
                {
                    if (ok) System.Threading.Interlocked.Increment(ref pass[0]);
                    lines.Enqueue($"rules {(ok ? "ok" : "FAIL")}: {name} {detail}");
                }, 200));
                while (!job.IsCompleted) yield return null;
                while (lines.TryDequeue(out string line)) Debug.Log("[TysiacTest] " + line);
                int fail = job.IsFaulted ? 1 : job.Result;
                TyLog($"rules check: passed {pass[0]}, failed {fail} -> {Tf(fail == 0)}");
            }
            for (float w = 0f; w < 90f && NetPlayer.All.Count < expect; w += Time.deltaTime) yield return null;
            TyLog($"players in the lobby {NetPlayer.All.Count}/{expect} -> {Tf(NetPlayer.All.Count >= expect)}");
            yield return new WaitForSeconds(host ? 0.3f : 0.8f + seat * 0.5f);

            // Sit down (E at the seat: the real request).
            me.TeleportLocal(t.LeavePoint(seat), t.SeatYaw(seat));
            me.Motor.SetLook(t.SeatYaw(seat), 25f);
            for (int attempt = 0; attempt < 5 && t.LocalSeat != seat; attempt++)
            {
                yield return new WaitForSeconds(0.8f);
                me.MiniSitRpc(MatchManager.GamePan, (byte)seat);
                for (float w = 0f; w < 2.5f && t.LocalSeat != seat; w += Time.deltaTime) yield return null;
            }
            TyLog($"sat at seat {seat} -> {Tf(t.LocalSeat == seat)}");
            for (float w = 0f; w < 60f && t.State.Seated < expect; w += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.2f);
            TyLog($"seated {t.State.Seated}/{expect}, table panel {MiniGameHud.PanLobbyShown} -> {Tf(t.State.Seated == expect && MiniGameHud.PanLobbyShown)}");

            // The game choice: the host clicks "Tysiąc" in the table panel; everybody sees it.
            if (host)
            {
                Shot(dir, _tyPrefix + "00_lobby_pan");
                yield return null;
                TyLog($"clicks 'Tysiąc' -> {Tf(MiniGameHud.PanTestMode(PanState.ModeThousand))}");
            }
            for (float w = 0f; w < 15f && t.State.Mode != PanState.ModeThousand; w += Time.deltaTime) yield return null;
            TyLog($"game at the table: {(t.State.Mode == PanState.ModeThousand ? "Tysiąc" : "Pan")} -> {Tf(t.State.Mode == PanState.ModeThousand)}");
            yield return new WaitForSeconds(0.8f);
            Shot(dir, _tyPrefix + "01_lobby_tysiac");
            yield return null;

            bool left = false;
            for (int match = 1; match <= matches && !left; match++)
            {
                yield return new WaitForSeconds(0.6f + seat * 0.3f);
                int before = t.Thousand.Match;
                for (float w = 0f; w < 10f && !MiniGameHud.PanLobbyShown; w += Time.deltaTime) yield return null;
                TyLog($"match {match}: clicks 'Gotowy' -> {Tf(MiniGameHud.PanTestReady())}");
                for (float w = 0f; w < 40f && !(t.ThousandOn && t.Thousand.Match != before); w += Time.deltaTime) yield return null;
                var s = t.Thousand;
                TyLog($"match {match} started: {s.N} players, deal {s.DealNo}, phase {s.Phase}, goal {s.Goal} -> {Tf(t.ThousandOn && s.N == expect && s.Phase == ThousandGame.Bidding)}");
                if (match == 1 && ArgOr("-tysiacvideo", null) is string vid) StartCoroutine(TyVideo(vid, t));
                var run = new TyRun { Match = match, IdleAt = match == 1 ? idleAt : -1, LeaveAt = match == matches ? leaveAt : -1, Dir = dir, Rnd = new System.Random(seat * 131 + match * 17),
                    Pace = float.TryParse(ArgOr("-tysiacpace", "0.25"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float pace) ? pace : 0.25f };
                yield return TysiacPlayMatch(t, me, run);
                if (run.Left)
                {
                    left = true;
                    yield return TysiacAfterLeave(t, expect, dir);
                    break;
                }
                for (float w = 0f; w < 30f && t.State.Phase == PanState.Playing; w += Time.deltaTime) yield return null;
                yield return new WaitForSeconds(1.2f);
                s = t.Thousand;
                int win = s.Winner;
                TyLog($"match {match} over: winner {(win >= 0 ? t.ThNick(win) : "-")} with {(win >= 0 ? s.Score[win] : 0)} (goal {s.Goal}), deals {s.DealNo}, final table {MiniGameHud.ThousandFinalShown} -> " +
                      Tf(t.State.Phase == PanState.Over && s.Phase == ThousandGame.MatchOver && win >= 0 && s.Score[win] >= s.Goal && MiniGameHud.ThousandFinalShown));
                Shot(dir, _tyPrefix + $"9{match}_final");
                yield return null;
            }

            TyLog($"errors / exceptions during the test: {_tyErrors} -> {Tf(_tyErrors == 0)}");
            TyLog($"RESULT: {(_tyFails == 0 ? "all checks PASS" : _tyFails + " FAIL")}");
            Application.logMessageReceived -= TyErr;
            // The host stays until the clients are gone (they quit on their own).
            if (host) for (float w = 0f; w < 40f && NetPlayer.All.Count > 1; w += Time.deltaTime) yield return null;
            else yield return new WaitForSeconds(2f);
            Application.Quit();
        }

        /// <summary>-tysiacvideo &lt;dir&gt;: the own screen as numbered frames at 15 fps until the first match ends (ffmpeg makes the mp4).</summary>
        private IEnumerator TyVideo(string dir, PanTable t)
        {
            System.IO.Directory.CreateDirectory(dir);
            int n = 0;
            float next = 0f, end = -1f;
            while (n < 6000 && (end < 0f || Time.unscaledTime < end))
            {
                if (end < 0f && t.State.Phase != PanState.Playing) end = Time.unscaledTime + 5f; // the final table for a moment
                if (Time.unscaledTime >= next)
                {
                    next = Time.unscaledTime + 1f / 15f;
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"f_{n++:00000}.png"));
                }
                yield return null;
            }
            TyLog($"video: {n} frames");
        }

        /// <summary>After getting up mid-match: the others go on without this player (a fresh deal; 3 players: nobody sits out).</summary>
        private IEnumerator TysiacAfterLeave(PanTable t, int was, string dir)
        {
            for (float w = 0f; w < 6f && t.LocalSeat >= 0; w += Time.deltaTime) yield return null;
            yield return new WaitForSeconds(1.5f);
            var s = t.Thousand;
            bool dealerPlays = s.N < 4 && s.Dealer >= 0 && s.Count[s.Dealer] > 0;
            TyLog($"after getting up: seat free {t.LocalSeat < 0}, own hand {ThousandHand.Mask}, players {was} -> {s.N}, deal {s.DealNo} phase {s.Phase}, dealer {t.ThNick(s.Dealer)} holds {(s.Dealer >= 0 ? s.Count[s.Dealer] : -1)}, note '{s.Note}' -> " +
                  Tf(t.LocalSeat < 0 && ThousandHand.Mask == 0 && s.N == was - 1 && (s.N != 3 || dealerPlays) && t.ThousandOn));
            TyRender(t, dir, _tyPrefix + "80_after_leave", new Vector3(-1.35f, 1.95f, 0.78f));
            for (float w = 0f; w < 600f && t.State.Phase == PanState.Playing; w += Time.deltaTime) yield return null;
            TyLog($"watching: the match ended without me, winner {t.ThNick(t.Thousand.Winner)} -> {Tf(t.State.Phase != PanState.Playing && t.Thousand.Phase == ThousandGame.MatchOver)}");
        }

        /// <summary>Free camera over the free stools 4 / 5 (the test seats 0-3), what the others see; side_*.png.</summary>
        private static void TyRender(PanTable t, string dir, string name, Vector3 local, float fov = 50f)
        {
            if (string.IsNullOrEmpty(dir)) return;
            foreach (var p in NetPlayer.All) if (p != null && !p.IsOwner) p.SetGhostBody(false);
            CamShot(dir, "side_" + name, t.transform.TransformPoint(local), t.Centre + Vector3.down * 0.12f);
        }
    }
}
