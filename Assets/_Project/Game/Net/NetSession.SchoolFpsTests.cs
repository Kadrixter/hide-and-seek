using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testschoolfps [dir] (host alone): frame cost on the school map. The host goes to the school (world tp szkola),
    /// then stands on every spawn point plus a few extra spots (courtyard, gym middle, the hall), turns round in 4 s
    /// and logs per point: mean ms, 1% low (99th percentile ms), worst ms, batches, set-pass calls, draw calls,
    /// triangles and shadow casters (ProfilerRecorder). Frame cap and vSync are off while measuring. The summary line
    /// "[SchoolFps] total" gives the means over all points. Optional dir: a screenshot per point (the worst view).
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator SchoolFpsTest()
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(2f);
            Debug.Log("[SchoolFps] " + mm.ServerConsoleWorld(3));
            while (SceneManager.GetActiveScene().name != SchoolScene || NetPlayer.Local == null || UI.LoadingScreen.Visible) yield return null;
            yield return new WaitForSeconds(4f);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            string dir = ArgOr("-testschoolfps", "");
            if (dir.StartsWith("-")) dir = "";
            var me = NetPlayer.Local;
            bool noOcclusion = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noocclusion") >= 0;
            if (me.Camera != null && noOcclusion) me.Camera.useOcclusionCulling = false;
            Debug.Log($"[SchoolFps] occlusion {(noOcclusion ? "OFF" : "on")}, shadow distance {QualitySettings.shadowDistance:0} m, pixel lights {QualitySettings.pixelLightCount}, shadows {QualitySettings.shadows} {QualitySettings.shadowResolution} cascades {QualitySettings.shadowCascades}, AA {QualitySettings.antiAliasing}");

            var points = new List<(string name, Vector3 pos)>();
            foreach (var s in GameObject.FindGameObjectsWithTag(Core.GameLayers.SpawnPointTag)) points.Add((s.name, s.transform.position));
            var seeker = GameObject.Find("SeekerSpawn");
            if (seeker != null) points.Add(("Hall", seeker.transform.position));
            points.Add(("Courtyard", SchoolPlan.ToWorld(50f, 44f, 0.05f)));
            points.Add(("GymMid", SchoolPlan.ToWorld(95f, 61f, 0.05f)));
            points.Add(("CanteenMid", SchoolPlan.ToWorld(12f, 34f, 0.05f)));
            points.Add(("Roof2", SchoolPlan.ToWorld(54f, 6f, SchoolPlan.FloorY(2) + 0.05f)));

            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            using var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var mainT = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread");
            using var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var gcCount = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Collect Count");
            int spikesLogged = 0;

            double sumMean = 0, sumLow = 0;
            float worstMean = 0f;
            string worstName = "";
            var log = new StringBuilder();
            foreach (var (name, pos) in points)
            {
                me.Motor.Teleport(pos, 0f);
                yield return new WaitForSeconds(0.6f);
                var ms = new List<float>();
                long b = 0, sp = 0, dc = 0, tr = 0, sc = 0;
                int n = 0;
                float t0 = Time.realtimeSinceStartup, worstFrame = 0f, worstYaw = 0f;
                while (Time.realtimeSinceStartup - t0 < 4f)
                {
                    float k = (Time.realtimeSinceStartup - t0) / 4f;
                    float yaw = k * 360f;
                    me.Motor.SetLook(yaw, -5f);
                    yield return null;
                    float f = Time.unscaledDeltaTime * 1000f;
                    ms.Add(f);
                    if (f > worstFrame) { worstFrame = f; worstYaw = yaw; }
                    if (f > 18f && spikesLogged < 40)
                    {
                        spikesLogged++;
                        Debug.Log($"[SchoolFps] spike {name} t={Time.realtimeSinceStartup:0.000} {f:0.0} ms yaw {yaw:0} main {mainT.LastValue / 1e6:0.0} ms gcAlloc {gcAlloc.LastValue / 1024} kB gcCount {gcCount.LastValue} setpass {setPass.LastValue} casters {casters.LastValue}");
                    }
                    b += batches.LastValue; sp += setPass.LastValue; dc += draws.LastValue; tr += tris.LastValue; sc += casters.LastValue;
                    n++;
                }
                ms.Sort();
                float mean = 0f;
                foreach (float f in ms) mean += f;
                mean /= Mathf.Max(1, ms.Count);
                float low = ms[Mathf.Clamp((int)(ms.Count * 0.99f), 0, ms.Count - 1)];
                sumMean += mean; sumLow += low;
                if (mean > worstMean) { worstMean = mean; worstName = name; }
                n = Mathf.Max(1, n);
                string line = $"[SchoolFps] {name,-12} mean {mean,6:0.00} ms ({1000f / mean,5:0} fps)  1%low {low,6:0.00} ms  max {worstFrame,6:0.0}  batches {b / n}  setpass {sp / n}  draws {dc / n}  tris {tr / n / 1000}k  casters {sc / n}";
                Debug.Log(line);
                log.AppendLine(line);
                if (!string.IsNullOrEmpty(dir))
                {
                    me.Motor.SetLook(worstYaw, -5f);
                    yield return null;
                    System.IO.Directory.CreateDirectory(dir);
                    ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"));
                    yield return null;
                }
            }
            string total = $"[SchoolFps] total: {points.Count} points, mean {sumMean / points.Count:0.00} ms, mean 1%low {sumLow / points.Count:0.00} ms, worst point {worstName} {worstMean:0.00} ms";
            Debug.Log(total);
            if (!string.IsNullOrEmpty(dir)) System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "fps.txt"), log + total + "\n");
            Debug.Log("[SchoolFps] done");
        }
    }
}
