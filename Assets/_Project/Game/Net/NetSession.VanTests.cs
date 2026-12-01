using System.Collections;
using System.Globalization;
using HideAndSeek.Core;
using HideAndSeek.Game.Cinematics;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Minibus film tests (30.11). Log lines start with [VanTest].
    ///  -testvanfilm (host; a client with -testready): the host walks up to the van's driver door and starts the
    ///      round there; -vanframes dir = every frame of the lobby film at 30 fps + lobby.wav (use -vanstay so the
    ///      round does not load meanwhile); -vanshots dir = screenshots at the key moments.
    ///  -testarrival (any copy; the host with -autostart): records the arrival film on the map: -arrivalframes dir
    ///      (+ arrival.wav) or -arrivalshots dir; -arrivalintro also records the garage break-in after it.
    /// </summary>
    public partial class NetSession
    {
        private void StartVanTests(System.Func<string, bool> has)
        {
            if (has("-testvanfilm")) StartCoroutine(VanFilmTest());
            if (has("-testarrival")) StartCoroutine(ArrivalTest());
        }

        private IEnumerator VanFilmTest()
        {
            MatchManager mm = null;
            while ((mm = MatchManager.Instance) == null || NetPlayer.Local == null || LobbyVan.Instance == null || NetPlayer.All.Count < 2)
                yield return new WaitForSeconds(0.3f);
            // everybody else ready (the client takes its flashlight with -testready)
            float wait = 0f;
            while (!LobbyButton.EveryoneReady(out _, out _) && wait < 30f) { wait += 0.3f; yield return new WaitForSeconds(0.3f); }
            yield return new WaitForSeconds(1f);
            var van = LobbyVan.Instance;
            var me = NetPlayer.Local;
            Vector3 stand = van.ToWorld(new Vector3(-2.2f, 0.02f, -0.6f));
            me.TeleportLocal(stand, van.Yaw + 70f);
            yield return new WaitForSeconds(0.8f);
            Debug.Log($"[VanTest] owner at {me.transform.position}, pressing E at the van");
            mm.RequestVanStartRpc();
            while (VanLobbyDirector.Current == null) yield return null;
            var d = VanLobbyDirector.Current;
            string frames = ArgOr("-vanframes", ""), shots = ArgOr("-vanshots", "");
            if (frames.Length > 0)
            {
                yield return RecordFilm(frames, "lobby", () => VanLobbyDirector.Current != null, () => VanLobbyDirector.Current != null ? VanLobbyDirector.Current.T : 0f,
                    on => VanLobbyDirector.Recording = on);
            }
            else
            {
                float len = d.Length;
                float[] at = { 0.5f, 1.3f, 1.8f, 2.6f, 3.1f, 3.6f, 3.95f, 4.1f, 4.6f, 5.3f, 5.5f, 6.2f, 7.0f, len - 1.9f, len - 1.6f, len - 0.9f, len - 0.3f };
                int k = 0;
                while (VanLobbyDirector.Current != null && k < at.Length)
                {
                    if (VanLobbyDirector.Current.T >= at[k]) { Shot(shots, $"van_{k:00}_{at[k]:0.00}".Replace(',', '.')); k++; }
                    yield return null;
                }
            }
            Debug.Log($"[VanTest] lobby film over, phase {mm.Phase.Value}");
            Debug.Log("[VanTest] van film done");
        }

        private IEnumerator ArrivalTest()
        {
            MatchManager mm = null;
            // -arrivalmap school|mall (host): the walk-around map instead of the round
            string map = ArgOr("-arrivalmap", "");
            if (map.Length > 0)
            {
                while ((mm = MatchManager.Instance) == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || !mm.IsServer) yield return null;
                yield return new WaitForSeconds(3f);
                Debug.Log("[VanTest] " + mm.ServerConsoleWorld(map == "mall" ? 2 : 3));
            }
            while ((mm = MatchManager.Instance) == null || ArrivalDirector.Current == null) yield return null;
            var d = ArrivalDirector.Current;
            Debug.Log($"[VanTest] arrival up t={d.T:0.00} arriveAt={mm.ArriveAt.Value:0.00} introAt={mm.IntroAt.Value:0.00}");
            string frames = ArgOr("-arrivalframes", ""), shots = ArgOr("-arrivalshots", "");
            if (frames.Length > 0)
            {
                bool intro = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-arrivalintro") >= 0;
                yield return RecordFilm(frames, "arrival",
                    () => ArrivalDirector.Current != null || (intro && (BreakInDirector.Current != null || mm.Now < mm.IntroAt.Value + 0.5)),
                    () => BreakInDirector.Current != null ? ArrivalTimeline.GarageLength + BreakInDirector.Current.T : ArrivalDirector.Current != null ? ArrivalDirector.Current.T : 0f,
                    on => { ArrivalDirector.Recording = on; BreakInDirector.Recording = on; });
            }
            else
            {
                float[] at = { 0.6f, 1.6f, 2.6f, 3.5f, 4.4f, 5.3f, 5.95f, 6.4f, 6.8f, 7.3f, 7.7f, 8.2f, 8.5f, 9.0f, 9.8f, 10.8f, 11.7f, 12.1f, 12.5f, 12.9f, 13.4f, 13.9f };
                int k = 0;
                while (ArrivalDirector.Current != null && k < at.Length)
                {
                    if (ArrivalDirector.Current.T >= at[k]) { Shot(shots, $"{LocalProfile.Nick}_arr_{k:00}_{at[k]:0.00}".Replace(',', '.')); k++; }
                    yield return null;
                }
                yield return new WaitForSeconds(1.5f);
                Shot(shots, $"{LocalProfile.Nick}_arr_after");
            }
            var me = NetPlayer.Local;
            Debug.Log($"[VanTest] arrival over: phase={mm.Phase.Value} breakin={(BreakInDirector.Current != null)} input={(me != null && me.InputReader != null && me.InputReader.InputEnabled)}");
            Debug.Log("[VanTest] arrival done");
        }

        /// <summary>Every frame as PNG at 30 fps while <paramref name="running"/>, then the logged sounds as WAV.</summary>
        private IEnumerator RecordFilm(string dir, string name, System.Func<bool> running, System.Func<float> clock, System.Action<bool> recording)
        {
            System.IO.Directory.CreateDirectory(dir);
            Time.captureFramerate = 30;
            recording(true);
            CineRecorder.Begin();
            // sounds go on the film's own continuous clock (the break-in after the arrival restarts its T at 0)
            CineRecorder.Clock = clock;
            float start = clock();
            int f = 0;
            while (running())
            {
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"f_{f++:0000}.png"));
                yield return null;
            }
            for (int i = 0; i < 12; i++) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"f_{f++:0000}.png")); yield return null; }
            Time.captureFramerate = 0;
            recording(false);
            CineRecorder.Clock = null;
            CineRecorder.WriteWav(System.IO.Path.Combine(dir, name + ".wav"), f / 30f, -start);
            Debug.Log($"[VanTest] recorded {f} frames from t={start.ToString("0.00", CultureInfo.InvariantCulture)} into {dir}");
        }
    }
}
