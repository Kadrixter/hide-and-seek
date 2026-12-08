using System.Collections;
using UnityEngine;
using HideAndSeek.Player;
using UnityEngine.InputSystem;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testsnowfilm &lt;dir&gt; (host alone): frames for a short film of the snow (Time.captureFramerate 30, one PNG a
    /// frame, f_0000.png ...): ~8 s from the garage through the passage onto the pad on foot, then ~12 s in a kart on
    /// the circuit (autopilot, chase camera). ffmpeg makes the MP4 from them. Logs [SnowTest] film ..., then quits.
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator SnowFilm(string dir)
        {
            yield return WaitKartLobby(1);
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();
            System.IO.Directory.CreateDirectory(dir);
            var me = NetPlayer.Local;
            float az = DriftTrackLayout.ArchZ;
            // the kart first (out of the picture), so the film can cut straight to it
            Vector3 spot = new(-2.6f, 0.02f, az - 0.3f);
            me.TeleportLocal(spot, 270f);
            me.Motor.SetLook(270f, 3f);
            yield return new WaitForSeconds(2f);
            int frame = 0;
            Time.captureFramerate = 30;
            void Grab() => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"f_{frame++:0000}.png"));

            // 1. On foot: garage -> passage -> pad (scripted walk, ~8 s).
            Vector3[] path = { new(-6.5f, 0f, az), new(DriftTrackLayout.PassageMid, 0f, az), new(DriftTrackLayout.PadEast - 3f, 0f, az - 0.5f), new(DriftTrackLayout.PadEast - 9f, 0f, az - 4f) };
            int leg = 0;
            me.Motor.CommandProvider = () =>
            {
                Vector3 d = path[Mathf.Min(leg, path.Length - 1)] - me.transform.position;
                d.y = 0f;
                float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float turn = Mathf.Clamp(Mathf.DeltaAngle(me.transform.eulerAngles.y, want), -3f, 3f);
                return new MotorCommand { Move = new Vector2(0f, leg < path.Length ? 1f : 0f), Look = new Vector2(turn, 0f) };
            };
            while (frame < 240)
            {
                Vector3 d = path[Mathf.Min(leg, path.Length - 1)] - me.transform.position;
                d.y = 0f;
                if (leg < path.Length && d.magnitude < 0.5f) leg++;
                Grab();
                yield return null;
            }
            me.Motor.CommandProvider = null;

            // 2. A kart on the circuit (~12 s).
            Time.captureFramerate = 0;
            yield return EnterKart(me, 0, null, null);
            var kart = LobbyKart.Get(0);
            if (kart != null && kart.View == LobbyKart.Mode.Local)
            {
                int row = DriftTrackCircuit.Wrap(DriftTrackCircuit.StartRow - 60);
                PlaceKart(kart, row);
                yield return new WaitForSeconds(0.8f);
                LocalPlayerController.TestKartActive = true;
                kart.ResetRide();
                float maxDt = Time.maximumDeltaTime;
                Time.maximumDeltaTime = 0.05f;
                Time.captureFramerate = 30;
                int idx = row;
                int start = frame;
                while (frame < start + 360)
                {
                    idx = DriftTrackCircuit.Nearest(kart.Phys.Pos, idx, 25);
                    AutoDrive(kart, idx, 30f);
                    Grab();
                    yield return null;
                }
                Time.captureFramerate = 0;
                Time.maximumDeltaTime = maxDt;
                LocalPlayerController.TestKartThrottle = -1f;
                yield return new WaitForSeconds(1f);
                LocalPlayerController.TestKartActive = false;
            }
            Time.captureFramerate = 0;
            Debug.Log($"[SnowTest] film: {frame} frames in {dir}");
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
