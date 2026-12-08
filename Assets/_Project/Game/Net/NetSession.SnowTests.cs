using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Snow on the lobby track (-testsnow &lt;dir&gt;, host alone; TrackSnow): pictures from the garage through the gate,
    /// on foot on the pad, from a kart at speed, under a viaduct, in the helix, the clouds from above and the sky from
    /// below, with the flashlight; flakes counted (the shader's placement repeated on the CPU) in covered volumes
    /// (garage, passage, under a deck, a lower helix lap: must be 0) and in the open (must be &gt; 0); steps on the snow
    /// (recordings, level vs the concrete steps in the passage, ListenerTap); the wind level in the garage / passage /
    /// out; frame time with the snow on and off (uncapped); the clean-up when the track is destroyed and its rebuild
    /// (as on the way to a round and back); no exceptions. -testsnowfilm &lt;dir&gt;: ~20 s of frames at 30 fps (garage to
    /// the pad on foot, then a kart lap). Logs: [SnowTest] ... PASS / FAIL, a RESULT line, then quits.
    /// </summary>
    public partial class NetSession
    {
        private static int _snowFails, _snowErrors;

        private static void SnowLog(string s) => Debug.Log("[SnowTest] " + s);
        private static string Sf(bool ok) { if (!ok) _snowFails++; return Pf(ok); }

        private static void SnowErr(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || (type == LogType.Error && !msg.Contains("[SnowTest]"))) _snowErrors++;
        }

        private IEnumerator SnowTest(string dir)
        {
            yield return WaitKartLobby(1);
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
            _snowFails = 0;
            _snowErrors = 0;
            Application.logMessageReceived += SnowErr;
            var me = NetPlayer.Local;
            var snow = TrackSnow.Instance;
            float az = DriftTrackLayout.ArchZ;
            SnowLog($"built: {(snow != null ? snow.Info() : "none")} -> {Sf(snow != null && snow.On)}");
            if (snow == null) { Application.logMessageReceived -= SnowErr; Application.Quit(); yield break; }

            // 1. The garage, looking out through the gate.
            Vector3 spot = new(-3.6f, 0.02f, az - 0.4f);
            Vector3 to = new Vector3(DriftTrackLayout.PadEast - 6f, 2.2f, az) - (spot + Vector3.up * 1.62f);
            me.TeleportLocal(spot, YawTo(to));
            me.Motor.SetLook(YawTo(to), PitchTo(to));
            yield return new WaitForSeconds(1.5f);
            Shot(dir, "snow_00_garage_gate");
            yield return null;
            Vector3 room = new(0f, 1.6f, 0f);
            var lobbyBox = new Bounds(new Vector3(0f, 1.5f, 0f), new Vector3(LobbyLayout.HalfW * 2f - 0.2f, 2.8f, LobbyLayout.HalfD * 2f - 0.2f));
            var passBox = new Bounds(new Vector3(DriftTrackLayout.PassageMid, 1.4f, az), new Vector3(Mathf.Abs(DriftTrackLayout.PadEast - DriftTrackLayout.PassageStart) - 0.2f, 2.6f, DriftTrackLayout.PassageWidth - 0.2f));
            int inRoom = snow.CountVisibleIn(lobbyBox, room, out int roomAll);
            int inPass = snow.CountVisibleIn(passBox, passBox.center, out int passAll);
            SnowLog($"flakes indoors: garage {inRoom} of {roomAll} placed there, passage {inPass} of {passAll} -> {Sf(inRoom == 0 && inPass == 0 && roomAll + passAll > 0)}");
            SnowLog($"wind level in the garage {snow.WindLevel:0.00} -> {Sf(snow.WindLevel < 0.01f)}");
            CamShot(dir, "snow_01_passage_out", new Vector3(DriftTrackLayout.PassageMid + 1.2f, 1.6f, az + 0.3f), new Vector3(DriftTrackLayout.PadEast - 12f, 2.5f, az - 1f));

            // 2. Walk out (concrete steps in the passage, snow steps outside).
            var tap = SnowTap();
            yield return WalkTo(me, new Vector3(DriftTrackLayout.PassageMid + 1.4f, 0f, az), 5f);
            int st0 = TrackSnow.StepsPlayed;
            tap?.BeginWindow();
            yield return WalkTo(me, new Vector3(DriftTrackLayout.PassageMid - 1.4f, 0f, az), 3f);
            float concreteDb = tap != null ? tap.WindowPeakDb() : 0f;
            int concreteSnow = TrackSnow.StepsPlayed - st0;
            SnowLog($"wind level in the passage {snow.WindLevel:0.00} -> {Sf(snow.WindLevel > 0f && snow.WindLevel < 0.3f)}");
            yield return WalkTo(me, new Vector3(DriftTrackLayout.PadEast - 4f, 0f, az - 1f), 4f);
            yield return new WaitForSeconds(0.5f);
            st0 = TrackSnow.StepsPlayed;
            tap?.BeginWindow();
            tap?.StartRecording(4f);
            yield return WalkTo(me, new Vector3(DriftTrackLayout.PadEast - 14f, 0f, az - 6f), 4f);
            float snowDb = tap != null ? tap.WindowPeakDb() : 0f;
            tap?.SaveRecording(System.IO.Path.Combine(dir, "snow_steps.wav"));
            int snowSteps = TrackSnow.StepsPlayed - st0;
            SnowLog($"steps: passage {concreteSnow} snow steps, peak {concreteDb:0.0} dBFS; on the pad {snowSteps} snow steps, peak {snowDb:0.0} dBFS (wind included) -> {Sf(concreteSnow == 0 && snowSteps >= 3 && (tap == null || Mathf.Abs(snowDb - concreteDb) < 6f))}");
            SnowLog($"wind level on the pad {snow.WindLevel:0.00} -> {Sf(snow.WindLevel > 0.5f)}");
            Shot(dir, "snow_02_pad_walk");
            yield return null;
            Vector3 eye = me.transform.position + Vector3.up * 1.6f;
            int open = snow.CountVisibleIn(new Bounds(eye + new Vector3(-6f, 0f, 0f), new Vector3(8f, 3f, 8f)), eye, out int openAll);
            SnowLog($"flakes in the open in front of me: {open} of {openAll} -> {Sf(open > 50)}");

            // 3. Frame time on the pad, snow on / off (uncapped).
            DriftTrack.ForceVisible = true;
            int fpsWas = Application.targetFrameRate, vsWas = QualitySettings.vSyncCount;
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            me.Motor.SetLook(250f, 2f);
            yield return new WaitForSeconds(0.5f);
            Shot(dir, "snow_03_pad_on");
            // alternate on / off three times (the machine is shared: averages out the noise)
            float msOn = 0f, msOff = 0f;
            for (int k = 0; k < 3; k++)
            {
                float a = 0f, b = 0f;
                yield return FrameMs(v => a = v);
                TrackSnow.Toggle(false);
                yield return new WaitForSeconds(0.4f);
                yield return FrameMs(v => b = v);
                if (k == 0) { Shot(dir, "snow_03b_pad_off"); yield return null; } // the capture is made at the end of this frame
                TrackSnow.Toggle(true);
                yield return new WaitForSeconds(0.4f);
                msOn += a / 3f;
                msOff += b / 3f;
            }
            float msSurf = 0f, msFx = 0f;
            for (int k = 0; k < 2; k++)
            {
                float a = 0f, b = 0f;
                snow.SetParts(true, false);
                yield return new WaitForSeconds(0.3f);
                yield return FrameMs(v => a = v);
                snow.SetParts(false, true);
                yield return new WaitForSeconds(0.3f);
                yield return FrameMs(v => b = v);
                msSurf += a / 2f;
                msFx += b / 2f;
            }
            snow.SetParts(true, true);
            Application.targetFrameRate = fpsWas;
            QualitySettings.vSyncCount = vsWas;
            SnowLog($"cost split: surfaces only {msSurf:0.00} ms, flakes + clouds only {msFx:0.00} ms (all off {msOff:0.00})");
            float cost = msOn - msOff;
            SnowLog($"frame time on the pad (uncapped, 3 x 2 s each): snow on {msOn:0.00} ms, off {msOff:0.00} ms, cost {cost:0.00} ms (budget ~1 ms) -> {Sf(cost < 1.2f)}");

            // 4. Covered places: under a viaduct, a lower helix lap.
            var c = DriftTrackCircuit.Center;
            int n = c.Length, under = -1, helix = -1;
            float bestTop = 0f;
            for (int r = 0; r < n; r++)
            {
                float top = MinTop(c[r], 2.5f);
                if (top - c[r].y < 3.5f) continue;
                if (under < 0 && top - c[r].y < 7f) under = r;
                if (top - c[r].y > bestTop && c[r].x < -250f) { bestTop = top - c[r].y; helix = r; }
            }
            foreach (var (row, name) in new[] { (under, "under_viaduct"), (helix, "helix") })
            {
                if (row < 0) { SnowLog($"{name}: no covered row found -> {Sf(false)}"); continue; }
                Vector3 p = c[row];
                float top = MinTop(p, 2.5f);
                var box = new Bounds(new Vector3(p.x, (p.y + top) * 0.5f - 0.2f, p.z), new Vector3(4.5f, top - p.y - 0.9f, 4.5f));
                Vector3 cam = p + Vector3.up * 1.5f;
                int k = snow.CountVisibleIn(box, cam, out int all);
                SnowLog($"{name}: row {row} at {p}, deck {top - p.y:0.0} m over the road; flakes in the covered box {k} of {all} -> {Sf(k == 0 && all > 0)}");
                Vector3 f = DriftTrackRoad.Flat(DriftTrackCircuit.Fwd[row]);
                CamShot(dir, "snow_04_" + name, p - f * 9f + Vector3.up * 1.7f, p + f * 8f + Vector3.up * 1.2f);
            }
            SnowLog(DriftTrackCircuit.Tunnel != null && System.Array.IndexOf(DriftTrackCircuit.Tunnel, true) >= 0 ? "tunnel: present (see the pictures)" : "tunnel: none on the circuit since 27.11 (skipped)");

            // 5. Sky: the clouds from above, the sky and the moon from the pad.
            Vector3 mid = DriftTrackLayout.PadCenter;
            CamShot(dir, "snow_05_clouds_above", mid + new Vector3(160f, 115f, -120f), mid + new Vector3(-80f, 55f, 20f));
            CamShot(dir, "snow_06_sky_moon", new Vector3(DriftTrackLayout.PadEast - 20f, 1.7f, az), new Vector3(DriftTrackLayout.PadEast - 20f, 1.7f, az) + DriftTrackMoon.Dir * 100f);
            CamShot(dir, "snow_07_overview", new Vector3(DriftTrackLayout.PadEast - 4f, 12f, az - 10f), mid + new Vector3(-6f, 0f, 0f));
            CamShot(dir, "snow_08_floodlight", new Vector3(-120f, 1.7f, -60f), new Vector3(-150f, 8f, -146f));

            // 6. The flashlight on the pad, looking at a dark corner.
            DriftTrack.ForceVisible = false;
            me.TeleportLocal(new Vector3(DriftTrackLayout.PadEast - 30f, 0.02f, az - 40f), 250f);
            me.Motor.SetLook(250f, 0f);
            if (me.Flashlight != null) me.Flashlight.SetOn(true, false);
            yield return new WaitForSeconds(1.2f);
            Shot(dir, "snow_09_flashlight");
            yield return null;
            if (me.Flashlight != null) me.Flashlight.SetOn(false, false);

            // 7. A kart at speed down the west run.
            yield return EnterKart(me, 0, dir, null);
            var kart = LobbyKart.Get(0);
            int west = -1;
            for (int r = 0; r < n && west < 0; r++) if (Mathf.Abs(c[r].z - 70f) < 0.5f && c[r].x < -162f && c[r].x > -168f && c[r].y < 0.5f) west = r;
            if (kart != null && kart.View == LobbyKart.Mode.Local && west >= 0)
            {
                PlaceKart(kart, west);
                yield return new WaitForSeconds(0.6f);
                LocalPlayerController.TestKartActive = true;
                LocalPlayerController.TestKartThrottle = 1f;
                float tg = 0f, vmax = 0f;
                bool shot = false;
                while (tg < 14f && kart.Phys.Pos.x > -320f)
                {
                    int wi = DriftTrackCircuit.Nearest(kart.Phys.Pos, west, 200);
                    LocalPlayerController.TestKartSteer = Mathf.Clamp(-DriftTrackCircuit.Lateral(kart.Phys.Pos, wi) * 0.15f, -0.3f, 0.3f);
                    vmax = Mathf.Max(vmax, kart.Phys.Speed * 3.6f);
                    if (!shot && kart.Phys.Speed * 3.6f > 85f) { Shot(dir, "snow_10_kart_speed"); shot = true; SnowLog($"kart picture at {kart.Phys.Speed * 3.6f:0} km/h"); }
                    yield return null;
                    tg += Time.deltaTime;
                }
                if (!shot) Shot(dir, "snow_10_kart_speed");
                LocalPlayerController.TestKartThrottle = -1f;
                yield return new WaitForSeconds(1.5f);
                LocalPlayerController.TestKartActive = false;
                SnowLog($"kart run: top {vmax:0} km/h -> {Sf(vmax > 60f)}");
                LocalPlayerController.TestKartE = true;
                yield return new WaitForSeconds(1.5f);
            }
            else SnowLog($"kart: could not drive (kart {(kart != null ? kart.View.ToString() : "none")}, west row {west}) -> {Sf(false)}");

            // 8. Clean-up when the track goes (the way to a round) and the rebuild (back in the lobby).
            var track = DriftTrack.Instance;
            DestroyImmediate(track.gameObject); // checked in this frame: the lobby builds the track again on the next one
            var concrete = TrackMats.Get("TrackConcrete", Color.grey, 0.1f);
            bool clean = TrackSnow.Instance == null && HideAndSeek.Player.FootstepAudio.StepOverride == null && concrete.shader.name == "Standard";
            SnowLog($"track destroyed: snow gone {TrackSnow.Instance == null}, steps hook cleared {HideAndSeek.Player.FootstepAudio.StepOverride == null}, materials back on '{concrete.shader.name}' -> {Sf(clean)}");
            float tw = Time.time;
            while (TrackSnow.Instance == null && Time.time - tw < 5f) yield return null;
            yield return null;
            bool again = TrackSnow.Instance != null && TrackSnow.Instance.On && concrete.shader.name == "HideAndSeek/SnowSurface";
            SnowLog($"track rebuilt: snow {(TrackSnow.Instance != null ? TrackSnow.Instance.On.ToString() : "none")}, concrete on '{concrete.shader.name}' -> {Sf(again)}");

            Application.logMessageReceived -= SnowErr;
            SnowLog($"errors / exceptions during the test: {_snowErrors} -> {Sf(_snowErrors == 0)}");
            SnowLog(_snowFails == 0 ? "RESULT: all checks PASS" : $"RESULT: {_snowFails} check(s) FAIL");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        /// <summary>Lowest top surface (SnowCover) over a square of half size <paramref name="half"/> round <paramref name="p"/>.</summary>
        private static float MinTop(Vector3 p, float half)
        {
            float m = float.MaxValue;
            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                m = Mathf.Min(m, SnowCover.TopAt(p.x + i * half, p.z + j * half));
            return m;
        }

        private static ListenerTap SnowTap()
        {
            AudioListener l = null;
            foreach (var a in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude)) if (a.isActiveAndEnabled) l = a;
            if (l == null) return null;
            var tap = l.GetComponent<ListenerTap>();
            return tap != null ? tap : l.gameObject.AddComponent<ListenerTap>();
        }
    }
}
