using System.Collections;
using System.Collections.Generic;
using System.IO;
using HideAndSeek.Game.Gfx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testgfxfx &lt;dir&gt; (host alone): the "Grafika" profiles and the "Efekty obrazu" in the lobby and in the parking
    /// garage (world tp garaz). Per place and setting: a screenshot (fx_{place}_{setting}.png) and the average / worst
    /// frame time over 4 s with the frame cap lifted for the measurement only ([GfxFx] lines). Settings: Niska, Wysoka
    /// (the default: no stylising effect), Ultra, and Wysoka with every image effect on; the player's own picture style
    /// and the experimental reflections are switched off for the test. The player's saved graphics
    /// values are put back in memory at the end and never saved by the test (the settings file is the player's own).
    /// </summary>
    public partial class NetSession
    {
        private static readonly string[] GfxKeys =
        {
            "hns.gfx.aa", "hns.gfx.aniso", "hns.gfx.tex", "hns.gfx.shadows", "hns.gfx.shadowDist", "hns.gfx.bloom", "hns.gfx.lights",
            "hns.gfx.lod", "hns.gfx.soft", "hns.gfx.vignette", "hns.gfx.sharpen", "hns.gfx.grain", "hns.gfx.tonemap", "hns.gfx.exposure",
        };

        private IEnumerator GfxFxTest(string dir)
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(4f);
            Directory.CreateDirectory(dir);
            var saved = new Dictionary<string, string>();
            foreach (var k in GfxKeys) if (Prefs.HasKey(k)) saved[k] = Prefs.GetString(k);
            int mirror = MirrorSettings.Quality;
            // The player's own extras (picture style, experimental reflections) stay out of the comparison.
            GfxSettings.TestLook = 0;
            GfxSettings.TestReflections = false;

            var me = NetPlayer.Local;
            me.Motor.SetLook(me.Motor.transform.eulerAngles.y, -6f);
            yield return GfxFxPlace(dir, "lobby");

            Debug.Log("[GfxFx] " + mm.ServerConsoleWorld(1));
            while (SceneManager.GetActiveScene().name != GameScene || NetPlayer.Local == null || UI.LoadingScreen.Visible) yield return null;
            yield return new WaitForSeconds(5f);
            me = NetPlayer.Local;
            me.Motor.Teleport(new Vector3(-30f, 0.05f, -28.25f), 90f, -4f);
            me.Motor.SetLook(90f, -4f);
            if (me.Flashlight != null) me.Flashlight.SetOn(true, false);
            yield return new WaitForSeconds(2f);
            yield return GfxFxPlace(dir, "parking");

            // Keys the player never saved go back to the defaults (Wysoka, no effects), the others to his values.
            GfxSettings.ApplyPreset(GfxSettings.DefaultPreset);
            GfxSettings.Sharpen = GfxSettings.Grain = 0;
            GfxSettings.Tonemap = false;
            GfxSettings.Exposure = 0f;
            foreach (var k in GfxKeys) if (saved.TryGetValue(k, out var v)) Prefs.SetString(k, v);
            MirrorSettings.Quality = mirror;
            GfxSettings.TestLook = null;
            GfxSettings.TestReflections = null;
            GfxSettings.Apply();
            Debug.Log($"[GfxFx] settings back to the player's own: {(GfxSettings.CurrentPreset() is int p && p >= 0 ? GfxSettings.Presets[p].Name : "własny")}");
            Debug.Log("[GfxFx] done");
        }

        private IEnumerator GfxFxPlace(string dir, string place)
        {
            var configs = new (string name, int preset, bool allFx)[]
            {
                ("niska", 0, false), ("wysoka", 2, false), ("ultra", 3, false), ("wysoka_wszystkie_efekty", 2, true),
            };
            foreach (var c in configs)
            {
                GfxSettings.ApplyPreset(c.preset);
                GfxSettings.Sharpen = c.allFx ? 1 : 0;
                GfxSettings.Grain = c.allFx ? 1 : 0;
                GfxSettings.Tonemap = c.allFx;
                GfxSettings.Exposure = 0f;
                if (c.allFx) GfxSettings.Vignette = 2;
                yield return new WaitForSeconds(1f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, $"fx_{place}_{c.name}.png"));
                yield return new WaitForSeconds(0.5f);
                // Uncapped for the measurement only (the test window runs with -fps 60 otherwise).
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                float avg = 0f, worst = 0f;
                yield return MeasureFrames(4f, (a, w) => { avg = a; worst = w; });
                GfxSettings.Apply();
                var cam = GfxPostDriver.FinalCamera;
                var post = cam != null ? cam.GetComponent<GfxPost>() : null;
                Debug.Log($"[GfxFx] {place} {c.name}: {avg:0.00} ms average ({1000f / Mathf.Max(avg, 0.01f):0} FPS), worst {worst:0.0} ms; " +
                          $"post on {(cam != null ? cam.name : "-")}: {(post != null && post.enabled)}, effects pass {GfxSettings.EffectsOn}, " +
                          $"AA {GfxSettings.AaName(GfxSettings.Aa)}, shadows {QualitySettings.shadows}, vignette {GfxSettings.Vignette}, bloom {GfxSettings.Bloom}");
            }
        }
    }
}
