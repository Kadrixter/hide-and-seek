using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testschoolfly [dir] (host alone): a pass over the whole school looking for frame drops. The host goes to the
    /// school and visits every room / corridor of every storey (long corridors every 7 m) and a grid over the yard;
    /// at each stop it turns round in 1.6 s looking a bit down, then a bit up. Logs per stop ([SchoolFly]) mean / worst
    /// ms, set-pass calls, shadow casters, visible lights; every frame over 12 ms as a spike with the view; at the end
    /// the 15 worst stops (and screenshots of their worst view into dir).
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator SchoolFlyTest()
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(2f);
            Debug.Log("[SchoolFly] " + mm.ServerConsoleWorld(3));
            while (SceneManager.GetActiveScene().name != SchoolScene || NetPlayer.Local == null || UI.LoadingScreen.Visible) yield return null;
            yield return new WaitForSeconds(4f);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            string dir = ArgOr("-testschoolfly", "");
            if (dir.StartsWith("-")) dir = "";
            var me = NetPlayer.Local;

            var stops = new List<(string name, Vector3 pos)>();
            for (int f = SchoolPlan.Lowest; f <= SchoolPlan.Highest; f++)
                foreach (var r in SchoolPlan.Rooms(f))
                {
                    if (r.Kind == SchoolKind.Deck) continue;
                    var q = r.R;
                    float y = SchoolPlan.FloorY(f) + (r.Kind == SchoolKind.Roof ? 0f : 0.05f);
                    bool longX = q.width > 12f && q.width > q.height * 2f, longY = q.height > 12f && q.height > q.width * 2f;
                    if (longX) for (float x = q.xMin + 3f; x < q.xMax - 2f; x += 7f) stops.Add(($"{f}:{r.Name}@{x:0}", SchoolPlan.ToWorld(x, q.center.y, y)));
                    else if (longY) for (float yy = q.yMin + 3f; yy < q.yMax - 2f; yy += 7f) stops.Add(($"{f}:{r.Name}@{yy:0}", SchoolPlan.ToWorld(q.center.x, yy, y)));
                    else stops.Add(($"{f}:{r.Name}", SchoolPlan.ToWorld(q.center.x, q.center.y, y)));
                }
            for (float x = 30f; x <= 80f; x += 12f)
            for (float yy = 30f; yy <= 70f; yy += 12f)
                stops.Add(($"yard {x:0},{yy:0}", SchoolPlan.ToWorld(x, yy, 0.05f)));
            Debug.Log($"[SchoolFly] {stops.Count} stops");

            using var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var results = new List<(string name, Vector3 pos, float mean, float worst, float worstYaw, float worstPitch, long sp, long sc)>();
            int spikes = 0;
            var all = new List<float>();
            foreach (var (name, pos) in stops)
            {
                me.Motor.Teleport(pos, 0f);
                yield return new WaitForSeconds(0.3f);
                float t0 = Time.realtimeSinceStartup, worst = 0f, wYaw = 0f, wPitch = 0f, sum = 0f;
                long spMax = 0, scMax = 0;
                int n = 0;
                while (Time.realtimeSinceStartup - t0 < 1.6f)
                {
                    float k = (Time.realtimeSinceStartup - t0) / 1.6f;
                    float yaw = k * 720f, pitch = k < 0.5f ? -12f : 12f;
                    me.Motor.SetLook(yaw, pitch);
                    yield return null;
                    float ms = Time.unscaledDeltaTime * 1000f;
                    sum += ms; n++; all.Add(ms);
                    spMax = System.Math.Max(spMax, setPass.LastValue);
                    scMax = System.Math.Max(scMax, casters.LastValue);
                    if (ms > worst) { worst = ms; wYaw = yaw; wPitch = pitch; }
                    if (ms > 12f && spikes < 120)
                    {
                        spikes++;
                        Debug.Log($"[SchoolFly] spike {name} {ms:0.0} ms yaw {yaw % 360f:0} pitch {pitch:0} setpass {setPass.LastValue} casters {casters.LastValue} tris {tris.LastValue / 1000}k");
                    }
                }
                float mean = sum / Mathf.Max(1, n);
                results.Add((name, pos, mean, worst, wYaw, wPitch, spMax, scMax));
                Debug.Log($"[SchoolFly] {name,-34} mean {mean,5:0.00} ms  worst {worst,5:0.0} ms  setpass max {spMax}  casters max {scMax}");
            }
            all.Sort();
            Debug.Log($"[SchoolFly] total: {stops.Count} stops, {all.Count} frames, mean {all.Average():0.00} ms, 1% low {all[(int)(all.Count * 0.99f)]:0.00} ms, 0.1% low {all[(int)(all.Count * 0.999f)]:0.00} ms, max {all[all.Count - 1]:0.0} ms, spikes>12ms {all.Count(x => x > 12f)}");
            int shot = 0;
            foreach (var r in results.OrderByDescending(x => x.worst).Take(15))
            {
                Debug.Log($"[SchoolFly] worst: {r.name} worst {r.worst:0.0} ms (yaw {r.worstYaw % 360f:0}, pitch {r.worstPitch:0}) mean {r.mean:0.00} setpass {r.sp} casters {r.sc}");
                if (string.IsNullOrEmpty(dir) || shot >= 10) continue;
                me.Motor.Teleport(r.pos, 0f);
                me.Motor.SetLook(r.worstYaw, r.worstPitch);
                yield return new WaitForSeconds(0.4f);
                System.IO.Directory.CreateDirectory(dir);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"{shot++:00}_{r.name.Replace(':', '_').Replace(' ', '_').Replace('@', '_')}.png"));
                yield return null;
            }
            Debug.Log("[SchoolFly] done");
        }
    }
}
