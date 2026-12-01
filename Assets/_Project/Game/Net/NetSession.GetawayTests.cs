using System.Collections;
using HideAndSeek.Game.Cinematics;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Getaway tests (1.12). Log lines start with [GetawayTest].
    ///  -testgetaway (host, a seeker: -forceseeker -autostart -autostartplayers N -hidetime 3 [-nointro]): two seconds
    ///      into the seeking every alive hider escapes (in join order) and the round ends the normal way - the getaway
    ///      film, the lobby load, the outro by the lobby's van. -getawaystay: the Ended phase 90 s longer (a copy that
    ///      records frames is slower than real time).
    ///  -getawayframes dir (any copy): every frame of the getaway film at 30 fps into dir/getaway (+ getaway.wav),
    ///      then of the lobby outro into dir/outro (+ outro.wav). -getawayshots dir: screenshots at key moments.
    ///  -getawayfill N (the copy that films): N runners in the van (stand-ins after the real ones), a stand-in killer.
    /// </summary>
    public partial class NetSession
    {
        private void StartGetawayTests(System.Func<string, bool> has)
        {
            if (has("-testgetaway")) StartCoroutine(GetawayHostTest());
            if (has("-getawayframes") || has("-getawayshots")) StartCoroutine(GetawayWatch());
        }

        private IEnumerator GetawayHostTest()
        {
            MatchManager mm = null;
            while ((mm = MatchManager.Instance) == null || !mm.IsServer || mm.Phase.Value != MatchPhase.Seeking) yield return new WaitForSeconds(0.2f);
            yield return new WaitForSeconds(2f);
            Debug.Log("[GetawayTest] host: every hider escapes now");
            mm.TestGetaway();
            while (mm.Phase.Value != MatchPhase.Lobby) yield return new WaitForSeconds(0.2f);
            Debug.Log("[GetawayTest] host: back in the lobby (phase Lobby)");
            float wait = 0f;
            while (OutroDirector.Current == null && wait < 30f) { wait += Time.unscaledDeltaTime; yield return null; }
            Debug.Log($"[GetawayTest] host: lobby outro {(OutroDirector.Current != null ? "up, lobby=" + OutroDirector.Current.InLobby : "MISSING")}");
            while (OutroDirector.Current != null) yield return null;
            var me = NetPlayer.Local;
            yield return new WaitForSeconds(1f);
            Debug.Log($"[GetawayTest] host: lobby outro over, holds={mm.VanFilmHolds} input={(me != null && me.InputReader != null && me.InputReader.InputEnabled)}");
            Debug.Log("[GetawayTest] done");
        }

        private IEnumerator GetawayWatch()
        {
            string frames = ArgOr("-getawayframes", ""), shots = ArgOr("-getawayshots", "");
            while (GetawayDirector.Current == null) yield return null;
            var d = GetawayDirector.Current;
            Debug.Log($"[GetawayTest] film up t={d.T:0.00} length={d.Length:0.00}");
            if (frames.Length > 0)
                yield return RecordFilm(System.IO.Path.Combine(frames, "getaway"), "getaway", () => GetawayDirector.Current != null,
                    () => GetawayDirector.Current != null ? GetawayDirector.Current.T : 0f, on => GetawayDirector.Recording = on);
            else
            {
                float len = d.Length;
                float[] at = { 0.5f, 1.2f, 2.0f, 2.6f, 3.1f, 3.5f, 4.0f, 4.4f, 5.6f, 6.6f, 7.6f, len - 15.5f, len - 14.2f, len - 13.6f, len - 12.8f, len - 11.8f, len - 10.8f,
                               len - 9.8f, len - 8.6f, len - 7.4f, len - 6.2f, len - 5.0f, len - 3.6f, len - 2.2f, len - 1.0f };
                int k = 0;
                while (GetawayDirector.Current != null && k < at.Length)
                {
                    if (GetawayDirector.Current.T >= at[k]) { Shot(shots, $"{LocalProfile.Nick}_ga_{k:00}_{at[k]:0.00}".Replace(',', '.')); k++; }
                    yield return null;
                }
            }
            Debug.Log("[GetawayTest] film over");
            float wait = 0f;
            while ((OutroDirector.Current == null || !OutroDirector.Current.InLobby) && wait < 150f) { wait += Time.unscaledDeltaTime; yield return null; }
            if (OutroDirector.Current == null) { Debug.LogWarning("[GetawayTest] no lobby outro"); yield break; }
            var o = OutroDirector.Current;
            Debug.Log($"[GetawayTest] lobby outro up t={o.T:0.00}");
            if (frames.Length > 0)
                yield return RecordFilm(System.IO.Path.Combine(frames, "outro"), "outro", () => OutroDirector.Current != null,
                    () => OutroDirector.Current != null ? OutroDirector.Current.T : 0f, on => OutroDirector.Recording = on);
            else
            {
                float[] at = { 0.7f, 1.3f, 2.2f, 3.5f, 5.5f, 7.5f, 9.5f, 12f, 15f, 18.5f };
                int k = 0;
                while (OutroDirector.Current != null && k < at.Length)
                {
                    if (OutroDirector.Current.T >= at[k])
                    {
                        Shot(shots, $"{LocalProfile.Nick}_lo_{k:00}_{at[k]:0.00}".Replace(',', '.'));
                        Debug.Log("[GetawayTest] frame " + OutroDirector.Current.FrameReport());
                        k++;
                    }
                    yield return null;
                }
            }
            Debug.Log("[GetawayTest] watch done");
        }
    }

    public partial class MatchManager
    {
        static readonly bool GetawayStay = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-getawaystay") >= 0;

        /// <summary>Tests: every alive hider escapes now (join order), then the round ends as it would.</summary>
        public void TestGetaway()
        {
            if (!IsServer) return;
            // the east gate up to standing height, as in a real escape
            if (EscapeGateAt.Value <= 0d) ServerEscapeGateStart(0);
            EscapeGateAt.Value = Now - (HideAndSeek.Game.Escape.EscapeTimeline.StandAt + 2.5f);
            var list = new System.Collections.Generic.List<NetPlayer>(NetPlayer.All);
            list.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            foreach (var p in list)
                if (p != null && p.IsHider && !p.Escaped.Value && p.Life.Value == HideAndSeek.Core.LifeState.Alive) ServerEscape(p, null);
            if (CheckWin(out var w)) EndMatch(w);
            else EndMatch(MatchWinner.Hiders);
        }
    }
}
