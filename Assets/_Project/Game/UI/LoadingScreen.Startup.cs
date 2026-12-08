using System;
using System.Collections;
using System.Diagnostics;
using HideAndSeek.Audio;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// The loading screen at the game's start-up (<see cref="LoadingStage.Startup"/>): up in the very first frame over
    /// the main menu, it runs the one-off preparations a step per frame (each step's name is on screen while it
    /// stalls: shaders compiled once for the whole run, the sound library, the loading pictures), then waits for the
    /// security rooms' warm-up that runs in the menu and for the menu's frames to settle, and fades out. At least <see cref="StartupMin"/> s so it never just flashes.
    /// A session that starts meanwhile (command-line host / join, a Steam invite) takes the screen over with its own
    /// stage. No "Anuluj" here. -nobootscreen turns it off; scripted runs do not get it (as the whole screen) unless
    /// -loadscreen is given; -bootshots DIR saves pictures of it (first frame, each step, the menu afterwards).
    /// </summary>
    public sealed partial class LoadingScreen
    {
        public const float StartupMin = 2.5f, StartupMax = 30f;
        /// <summary>How long the screen waits for the security rooms' warm-up before it stops caring.</summary>
        private const float WarmWait = 12f;
        private Coroutine _startup;
        private string _bootShots;
        private int _bootShot;

        private struct StartupStep
        {
            public string Label;
            public Action Run;
        }

        private static readonly StartupStep[] StartupSteps =
        {
            new() { Label = "Przygotowanie grafiki…", Run = () => Shader.WarmupAllShaders() },
            new() { Label = "Wczytywanie dźwięków…", Run = () => { _ = GameAudio.Library; } },
            new() { Label = "Wczytywanie obrazów…", Run = () => { LoadingArt.Backdrop("parking"); LoadingArt.Backdrop("school"); } },
        };

        /// <summary>From <see cref="Boot"/>: the first frame the player sees is this screen.</summary>
        private void BeginStartup(string[] args)
        {
            if (Array.IndexOf(args, "-nobootscreen") >= 0) return;
            int i = Array.IndexOf(args, "-bootshots");
            _bootShots = i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
            if (_bootShots != null) System.IO.Directory.CreateDirectory(_bootShots);
            _status = "Uruchamianie gry…";
            _progress = 0.04f;
            BeginStage(LoadingStage.Startup, null, false);
            _startup = StartCoroutine(StartupRun());
        }

        private IEnumerator StartupRun()
        {
            var total = Stopwatch.StartNew();
            // The first frame with the screen reaches the display before anything heavy runs.
            yield return new WaitForEndOfFrame();
            BootShot("first");
            yield return null;
            _shownAt = Time.unscaledTime; // the minimum time counts from the first frame that was really seen
            for (int i = 0; i < StartupSteps.Length; i++)
            {
                if (_stage != LoadingStage.Startup) { _startup = null; yield break; }
                var step = StartupSteps[i];
                _status = step.Label;
                _progress = 0.1f + 0.6f * i / StartupSteps.Length;
                ApplyView();
                yield return new WaitForEndOfFrame(); // the step's name is drawn, then the stall
                BootShot("step" + (i + 1));
                var sw = Stopwatch.StartNew();
                try { step.Run(); }
                catch (Exception e) { Debug.LogException(e); }
                Debug.Log($"[Loading] startup step '{step.Label}' took {sw.ElapsedMilliseconds} ms");
                yield return null;
            }

            // The menu underneath finishes its own first frames (background scene, fonts) and the security rooms'
            // textures are baked a piece per frame (SecurityRooms.Warm.cs): wait for both, then for smooth frames.
            int smooth = 0;
            while (_stage == LoadingStage.Startup)
            {
                float shown = Time.unscaledTime - _shownAt;
                bool warm = SecurityRooms.WarmDone || shown >= WarmWait;
                _status = warm ? "Prawie gotowe…" : "Przygotowanie mapy…";
                smooth = Time.unscaledDeltaTime < SmoothFrame ? smooth + 1 : 0;
                _progress = !warm ? Mathf.Min(0.7f + 0.03f * shown, 0.85f)
                    : Mathf.Min(0.86f + 0.14f * Mathf.Clamp01(smooth / (float)SmoothNeeded), 0.7f + 0.3f * Mathf.Clamp01(shown / StartupMin));
                if ((warm && shown >= StartupMin && smooth >= SmoothNeeded) || shown >= StartupMax) break;
                yield return null;
            }
            _startup = null;
            if (_stage != LoadingStage.Startup) yield break;
            BootShot("ready");
            Debug.Log($"[Loading] startup done in {total.ElapsedMilliseconds} ms");
            HideNow("startup done", false);
            if (_bootShots != null)
            {
                yield return new WaitForSecondsRealtime(FadeOut + 0.4f);
                yield return new WaitForEndOfFrame();
                BootShot("menu");
            }
        }

        private void BootShot(string name)
        {
            if (_bootShots == null) return;
            string path = System.IO.Path.Combine(_bootShots, $"boot_{_bootShot++:00}_{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log($"[Loading] bootshot {path} at {Time.realtimeSinceStartup:0.00} s (frame {Time.frameCount})");
        }
    }
}
