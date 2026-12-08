using System.Collections;
using System.Collections.Generic;
using System.Text;
using HideAndSeek.Core;
using HideAndSeek.Game.Cinematics;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Garage break-in film tests (1.12). Log lines start with [BreakInTest].
    ///  -testgatemap (host alone): the round loads on the garage; an ASCII map of what blocks a walking body around
    ///      the east gate (gate space: x across the gate, z into the garage; '#' blocked, '.' free, '~' other floor
    ///      height), and the colliders found there.
    ///  -testfullintro dir (host; a client with -testready): everything a player sees from the lobby to the hiding
    ///      countdown in real time (the films keep to the server clock): the host walks to the van and starts the round,
    ///      the lobby film, the load, the arrival, the break-in, 4 s of the countdown. JPG frames with their times
    ///      (times.txt, for ffmpeg's concat) + full.wav with the films' sounds.
    ///  -testbreakin (any copy; host -autostart, -breakinfill N for a bigger group): -breakinshots dir = screenshots at
    ///      the key moments of the break-in, -breakinframes dir = every frame at 30 fps + breakin.wav.
    /// </summary>
    public partial class NetSession
    {
        private void StartBreakInTests(System.Func<string, bool> has)
        {
            if (has("-testgatemap")) StartCoroutine(GateMapTest());
            if (has("-testbreakin")) StartCoroutine(BreakInTest());
            if (has("-testfullintro")) StartCoroutine(FullIntroTest());
        }

        private IEnumerator FullIntroTest()
        {
            string dir = ArgOr("-testfullintro", "");
            MatchManager mm = null;
            while ((mm = MatchManager.Instance) == null || NetPlayer.Local == null || LobbyVan.Instance == null || NetPlayer.All.Count < 2)
                yield return new WaitForSeconds(0.3f);
            float wait = 0f;
            while (!LobbyButton.EveryoneReady(out _, out _) && wait < 30f) { wait += 0.3f; yield return new WaitForSeconds(0.3f); }
            yield return new WaitForSeconds(1f);
            var van = LobbyVan.Instance;
            var me = NetPlayer.Local;
            me.TeleportLocal(van.ToWorld(new Vector3(-2.2f, 0.02f, -0.6f)), van.Yaw + 70f);
            yield return new WaitForSeconds(1.5f);
            System.IO.Directory.CreateDirectory(dir);
            float start = Time.realtimeSinceStartup;
            CineRecorder.Clock = () => Time.realtimeSinceStartup - start;
            CineRecorder.Begin();
            var times = new StringBuilder();
            int f = 0;
            bool asked = false, sawIntro = false;
            float endAt = -1f;
            while (true)
            {
                yield return new WaitForEndOfFrame();
                float now = Time.realtimeSinceStartup - start;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f_{f:00000}.jpg"), tex.EncodeToJPG(88));
                Destroy(tex);
                times.Append(now.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
                f++;
                if (!asked && now > 1.2f) { asked = true; Debug.Log("[BreakInTest] full: pressing E at the van"); mm.RequestVanStartRpc(); }
                if (mm.IntroAt.Value > 0d) sawIntro = true;
                if (endAt < 0f && sawIntro && mm.Phase.Value == MatchPhase.Hiding && !mm.IntroHoldsStart) endAt = now + 4f;
                if ((endAt > 0f && now >= endAt) || now > 240f) break;
            }
            float len = Time.realtimeSinceStartup - start;
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "times.txt"), times.ToString());
            CineRecorder.WriteWav(System.IO.Path.Combine(dir, "full.wav"), len + 1f, 0f);
            CineRecorder.Clock = null;
            Debug.Log($"[BreakInTest] full: {f} frames, {len:0.0} s ({f / Mathf.Max(1f, len):0.0} fps) into {dir}");
            Debug.Log("[BreakInTest] full done");
        }

        private IEnumerator BreakInTest()
        {
            MatchManager mm = null;
            while ((mm = MatchManager.Instance) == null || BreakInDirector.Current == null) yield return null;
            var d = BreakInDirector.Current;
            Debug.Log($"[BreakInTest] up t={d.T:0.00} cast={d.CastCount} hidingLeft={mm.PhaseEnd.Value - mm.Now:0.0}");
            string shots = ArgOr("-breakinshots", ""), frames = ArgOr("-breakinframes", "");
            if (frames.Length > 0)
                yield return RecordFilm(frames, "breakin", () => BreakInDirector.Current != null, () => BreakInDirector.Current != null ? BreakInDirector.Current.T : 0f,
                    on => BreakInDirector.Recording = on);
            else
            {
                float[] at = { 0.3f, 1.2f, 2.0f, 2.75f, 3.1f, 3.6f, 4.2f, 4.8f, 5.5f, 6.1f, 6.9f, 7.8f, 8.8f, 9.8f, 11.0f, 12.2f, 13.2f, 14.2f,
                               14.7f, 15.3f, 15.9f, 16.2f, 16.45f, 16.7f, 16.95f, 17.3f, 17.8f, 18.3f, 18.5f, 19.1f, 19.6f, 20.0f, 20.6f, 21.2f,
                               21.8f, 22.6f, 23.4f, 24.1f, 24.45f, 24.8f, 25.1f, 25.9f, 26.8f, 27.9f, 28.9f, 29.9f, 30.6f, 31.2f, 32.2f, 33.6f, 34.4f };
                int k = 0;
                while (BreakInDirector.Current != null && k < at.Length)
                {
                    if (BreakInDirector.Current.T >= at[k]) { Shot(shots, $"{LocalProfile.Nick}_bi_{k:00}_{at[k]:0.00}".Replace(',', '.')); k++; }
                    yield return null;
                }
            }
            yield return new WaitForSeconds(1f);
            var me = NetPlayer.Local;
            Debug.Log($"[BreakInTest] over: phase={mm.Phase.Value} input={(me != null && me.InputReader != null && me.InputReader.InputEnabled)} hidingLeft={mm.PhaseEnd.Value - mm.Now:0.0}");
            Debug.Log("[BreakInTest] done");
        }

        private IEnumerator GateMapTest()
        {
            while (SceneManager.GetActiveScene().name != GameScene || ExitGate.Instance == null || UI.LoadingScreen.Visible) yield return null;
            yield return new WaitForSeconds(2f);
            var g = ExitGate.Instance;
            var rot = g.transform.rotation;
            int mask = ~(1 << 9);
            var sb = new StringBuilder();
            sb.Append("[BreakInTest] gate map (x -14..14 by 0.5 left to right, z 26 top .. -7 bottom)\n");
            var names = new Dictionary<string, Bounds>();
            var hits = new Collider[16];
            for (float z = 26f; z >= -7f; z -= 0.5f)
            {
                sb.Append(z.ToString("00.0").PadLeft(5)).Append(' ');
                for (float x = -14f; x <= 14.01f; x += 0.5f)
                {
                    Vector3 c = g.Local(new Vector3(x, 0.95f, z));
                    int n = Physics.OverlapBoxNonAlloc(c, new Vector3(0.2f, 0.6f, 0.2f), hits, rot, mask, QueryTriggerInteraction.Ignore);
                    char ch = '.';
                    if (n > 0)
                    {
                        ch = '#';
                        for (int i = 0; i < n; i++)
                        {
                            var col = hits[i];
                            string key = col.transform.root.name + "/" + col.name;
                            if (names.TryGetValue(key, out var b)) { b.Encapsulate(new Vector3(x, 0f, z)); names[key] = b; }
                            else names[key] = new Bounds(new Vector3(x, 0f, z), Vector3.zero);
                        }
                    }
                    else if (Physics.Raycast(g.Local(new Vector3(x, 2.2f, z)), Vector3.down, out var hit, 4f, mask, QueryTriggerInteraction.Ignore)
                             && Mathf.Abs(hit.point.y - g.transform.position.y) > 0.12f) ch = '~';
                    if (Mathf.Abs(x) < 0.01f && ch == '.') ch = '|';
                    sb.Append(ch);
                }
                sb.Append('\n');
            }
            Debug.Log(sb.ToString());
            var list = new StringBuilder("[BreakInTest] colliders:\n");
            foreach (var kv in names) list.Append($"  {kv.Key}: x {kv.Value.min.x:0.0}..{kv.Value.max.x:0.0} z {kv.Value.min.z:0.0}..{kv.Value.max.z:0.0}\n");
            Debug.Log(list.ToString());
            Debug.Log("[BreakInTest] gate map done");
        }
    }
}
