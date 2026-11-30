using System.Collections;
using HideAndSeek.Game.Net;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// -loadingshots DIR (host, best with -loadscreen -fps 60): pictures for the loading screen and the lobby sky.
    /// In the lobby: the track sky (moon wide / close / zenith) and lobby views; then the console walk-around to the
    /// parking garage and to the school, views from the spawn points of each (cand_*). Every picture goes through the
    /// player's own camera (graphics profile + post effects), 1920 x 1080. While the maps load the screen itself is
    /// captured too (screen_*), so the loading screen can be checked. Logs "[LoadingShots]". The window stays open.
    /// </summary>
    public sealed class LoadingShotsProbe : MonoBehaviour
    {
        private const int W = 1920, H = 1080;
        private string _dir;
        private bool _torch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-loadingshots") < 0) return;
            var g = new GameObject("LoadingShotsProbe");
            DontDestroyOnLoad(g);
            g.AddComponent<LoadingShotsProbe>();
        }

        private static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        private static void Log(string s) => Debug.Log("[LoadingShots] " + s);

        private IEnumerator Start()
        {
            _dir = Arg("-loadingshots");
            System.IO.Directory.CreateDirectory(_dir);
            bool onlyScreen = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-loadingscreenonly") >= 0;
            string only = Arg("-loadingonly"); // sky / lobby / parking / school
            yield return WaitLobby();
            yield return new WaitForSeconds(3f);
            var mm = MatchManager.Instance;

            if (only == null ? !onlyScreen : only.Contains("sky") || only.Contains("lobby"))
            {
                DriftTrack.ForceVisible = true;
                yield return null;
                Vector3 gate = new Vector3(DriftTrackLayout.PadEast - 9f, 1.7f, DriftTrackLayout.ArchZ);
                Vector3 m = (DriftTrackLayout.PadCenter + DriftTrackMoon.Dir * 420f - gate) / 42f; // 10 m towards the moon
                yield return Shot("sky_moon_wide", gate, gate + m * 10f - Vector3.up * 2.5f, 75f);
                yield return Shot("sky_moon_close", gate, gate + m * 10f, 9f);
                yield return Shot("sky_moon_mid", gate, gate + m * 10f + Vector3.up * 0.6f, 32f);
                yield return Shot("sky_zenith", DriftTrackLayout.PadCenter + Vector3.up * 1.7f, DriftTrackLayout.PadCenter + new Vector3(0.3f, 10f, 0.2f), 90f);
                yield return Shot("sky_north", gate, gate + new Vector3(-6f, 2.2f, 8f), 80f);
                yield return Shot("sky_track", gate + new Vector3(0f, 2.5f, 0f), gate + m * 10f - Vector3.up * 4.5f, 70f);
                DriftTrack.ForceVisible = false;
                foreach (var v in LobbyShotsProbe.Views)
                    if (v.name.StartsWith("overview") || v.name == "lounge" || v.name == "games" || v.name == "gate" || v.name == "fireplace")
                        yield return Shot("cand_lobby_" + v.name, v.eye, v.at, Mathf.Min(v.fov, 66f));
            }

            if (only != null && only.Contains("lights")) // lobby lamps on the switch + the TV over the fireplace
            {
                Vector3 fe = new Vector3(-4f, 1.6f, 0.2f), fa = new Vector3(-4f, 2.1f, 6f);
                yield return Shot("lights_fireplace_on", fe, fa, 72f);
                yield return Shot("lights_overview_on", new Vector3(7.4f, 2.7f, -5.4f), new Vector3(-3f, 0.6f, 2.5f), 72f);
                ToSwitch();
                yield return new WaitForSeconds(0.6f);
                mm.ServerUseProp(NetPlayer.Local, (byte)LobbyPropKind.LightSwitch);
                Log("switch -> " + LobbyPropDriver.On(LobbyPropKind.LightSwitch));
                yield return new WaitForSeconds(1.5f);
                yield return Shot("lights_fireplace_off", fe, fa, 72f);
                yield return Shot("lights_overview_off", new Vector3(7.4f, 2.7f, -5.4f), new Vector3(-3f, 0.6f, 2.5f), 72f);
                yield return Shot("lights_mirror_off", new Vector3(1.6f, 1.6f, -2.2f), new Vector3(1.6f, 1.45f, -6f), 60f);
                ToSwitch();
                yield return new WaitForSeconds(0.6f);
                mm.ServerUseProp(NetPlayer.Local, (byte)LobbyPropKind.LightSwitch);
                Log("switch -> " + LobbyPropDriver.On(LobbyPropKind.LightSwitch));
                yield return new WaitForSeconds(1.5f);
            }
            if (only != null && only.Contains("fire")) // the fireplace close up, a few moments apart
                for (int f = 0; f < 4; f++)
                {
                    yield return Shot($"fire_close_{f}", new Vector3(-4f, 0.75f, 4.5f), new Vector3(-4f, 0.45f, 6f), 45f);
                    yield return Shot($"fire_room_{f}", new Vector3(-4f, 1.5f, 2.2f), new Vector3(-4f, 1.4f, 6f), 70f);
                    yield return new WaitForSeconds(0.37f);
                }
            if (only != null && only.Contains("tvpanel")) // the TV panel (E at the TV) as the player sees it
            {
                LobbyTvVideo.OpenPanel();
                yield return new WaitForSeconds(1.2f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_dir, "tvpanel.png"));
                yield return new WaitForSeconds(0.5f);
                LobbyTvVideo.ClosePanel();
            }
            if (only != null && only.Contains("gate")) yield return GateWalk(); // walk out through the track gate and back
            if (only == null || only.Contains("parking")) yield return Map(mm, 1, NetSession.GameScene, "parking", onlyScreen);
            if (only == null || only.Contains("school")) yield return Map(mm, 3, NetSession.SchoolScene, "school", onlyScreen);
            Log("done");
        }

        /// <summary>Puts the local player in front of the light switch (the server checks the reach).</summary>
        private static void ToSwitch()
        {
            var sw = LobbyProp.Of(LobbyPropKind.LightSwitch);
            if (sw == null || NetPlayer.Local == null) return;
            NetPlayer.Local.Motor.Teleport(new Vector3(sw.Aim.x, 0.02f, sw.Aim.z + 0.9f), 180f);
            Physics.SyncTransforms();
        }

        /// <summary>
        /// Walks the local player in 0.1 m steps from the lobby through the track gate onto the pad (facing west) and back
        /// (facing east), a screen capture per step (gate_out_NNN / gate_in_NNN) and a log line with the track state.
        /// </summary>
        private IEnumerator GateWalk()
        {
            var me = NetPlayer.Local;
            float z = DriftTrackLayout.ArchZ, from = -LobbyLayout.HalfW + 4f, to = DriftTrackLayout.PadEast - 4f;
            for (int pass = 0; pass < 2; pass++)
            {
                int n = Mathf.RoundToInt((from - to) / 0.1f);
                for (int i = 0; i <= n; i++)
                {
                    float x = pass == 0 ? Mathf.Lerp(from, to, i / (float)n) : Mathf.Lerp(to, from, i / (float)n);
                    me.Motor.Teleport(new Vector3(x, 0.02f, z), pass == 0 ? 270f : 90f);
                    yield return null;
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    var tr = DriftTrack.Instance;
                    var cam = me.Camera;
                    Log($"gate {(pass == 0 ? "out" : "in")} {i:000} x {x:0.00} cam {(cam != null ? cam.transform.position.x : 0f):0.00} far {(cam != null ? cam.farClipPlane : 0f):0} shown {(tr != null && tr.Shown)}");
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_dir, $"gate_{(pass == 0 ? "out" : "in")}_{i:000}.png"));
                }
            }
            // head bob at the wall line: 0.1 m back and forth every frame for 2 s, facing the room - count track switches
            int flips = 0;
            bool was = DriftTrack.Instance != null && DriftTrack.Instance.Shown;
            for (int f = 0; f < 120; f++)
            {
                me.Motor.Teleport(new Vector3(-LobbyLayout.HalfW + ((f & 1) == 0 ? -0.06f : 0.06f), 0.02f, z), 90f);
                yield return null;
                bool now = DriftTrack.Instance != null && DriftTrack.Instance.Shown;
                if (now != was) flips++;
                was = now;
            }
            Log($"gate bob: {flips} track switches in 120 frames");
        }

        private static IEnumerator WaitLobby()
        {
            while (MatchManager.Instance == null || MatchManager.Instance.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || !MatchManager.InLobbyScene)
                yield return null;
        }

        private IEnumerator Map(MatchManager mm, int world, string scene, string tag, bool onlyScreen)
        {
            if (!MatchManager.InLobbyScene)
            {
                Log("back to the lobby: " + mm.ServerConsoleWorld(0));
                yield return WaitLobby();
                yield return new WaitForSeconds(2f);
            }
            Log(tag + ": " + mm.ServerConsoleWorld(world));
            for (int i = 0; i < 6; i++)
            {
                yield return new WaitForSecondsRealtime(i == 0 ? 0.25f : 0.9f);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(_dir, $"screen_{tag}_{i}.png"));
            }
            while (SceneManager.GetActiveScene().name != scene || NetPlayer.Local == null || LoadingScreen.Visible) yield return null;
            yield return new WaitForSeconds(3f);
            if (onlyScreen) yield break;

            _torch = tag == "parking"; // the garage is pitch black: shoot it the way players see it, by torchlight
            var spawns = GameObject.FindGameObjectsWithTag("Respawn");
            Log($"{tag}: {spawns.Length} spawns");
            int n = 0;
            for (int i = 0; i < spawns.Length && n < 16; i += Mathf.Max(1, spawns.Length / 16), n++)
            {
                var s = spawns[i].transform;
                Vector3 eye = s.position + Vector3.up * 1.65f;
                Vector3 f = s.forward; f.y = 0f;
                if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
                f.Normalize();
                yield return Shot($"cand_{tag}_{n:00}a", eye, eye + f * 10f - Vector3.up * 0.9f, 66f);
                yield return Shot($"cand_{tag}_{n:00}b", eye, eye - f * 10f - Vector3.up * 0.9f, 66f);
            }
            _torch = false;
        }

        /// <summary>Renders from the player's own camera (its post effects included) into DIR/NAME.png.</summary>
        private IEnumerator Shot(string name, Vector3 eye, Vector3 at, float fov)
        {
            yield return new WaitForEndOfFrame();
            var me = NetPlayer.Local;
            var cam = me != null && me.Camera != null ? me.Camera : Camera.main;
            if (cam == null) { Log("no camera for " + name); yield break; }
            var t = cam.transform;
            Vector3 pos = t.position; Quaternion rot = t.rotation;
            float fovWas = cam.fieldOfView, farWas = cam.farClipPlane;
            var rt = new RenderTexture(W, H, 24, cam.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default) { antiAliasing = 4 };
            var ldr = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
            Light torch = null;
            try
            {
                if (_torch)
                {
                    torch = new GameObject("ShotTorch").AddComponent<Light>();
                    torch.type = LightType.Spot;
                    torch.spotAngle = 62f;
                    torch.innerSpotAngle = 30f;
                    torch.range = 30f;
                    torch.intensity = 2.6f;
                    torch.color = new Color(1f, 0.93f, 0.8f);
                    torch.shadows = LightShadows.Soft;
                    torch.transform.SetPositionAndRotation(eye + new Vector3(0.25f, -0.25f, 0f), Quaternion.LookRotation(at - eye));
                }
                t.position = eye;
                t.rotation = Quaternion.LookRotation(at - eye);
                cam.fieldOfView = fov;
                cam.farClipPlane = Mathf.Max(farWas, 1000f);
                cam.targetTexture = rt;
                cam.Render();
                Graphics.Blit(rt, ldr);
                var prev = RenderTexture.active;
                RenderTexture.active = ldr;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                RenderTexture.active = prev;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(_dir, name + ".png"), tex.EncodeToPNG());
                Destroy(tex);
            }
            finally
            {
                if (torch != null) Destroy(torch.gameObject);
                cam.targetTexture = null;
                t.position = pos;
                t.rotation = rot;
                cam.fieldOfView = fovWas;
                cam.farClipPlane = farWas;
                rt.Release(); Destroy(rt);
                ldr.Release(); Destroy(ldr);
            }
            Log("shot " + name);
        }
    }
}
