using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testmapfly lobby|garaz [dir] (host alone): the same pass as -testschoolfly for the lobby (a 3 m grid over the
    /// room and a stop every 35 m along the go-kart circuit) or the parking garage (world tp garaz, a 20 m grid on all
    /// three levels; stops inside cars / columns are moved or skipped). Every stop: two turns in 1.6 s looking a bit
    /// down then up; spikes over 12 ms logged ([MapFly]), total + 15 worst stops at the end, screenshots into dir.
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator MapFlyTest()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i0 = System.Array.IndexOf(args, "-testmapfly");
            string map = i0 + 1 < args.Length ? args[i0 + 1].ToLowerInvariant() : "lobby";
            string dir = i0 + 2 < args.Length && !args[i0 + 2].StartsWith("-") ? args[i0 + 2] : "";
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(4f);
            bool garage = map.StartsWith("gar");
            if (garage)
            {
                Debug.Log("[MapFly] " + mm.ServerConsoleWorld(1));
                while (SceneManager.GetActiveScene().name != GameScene || NetPlayer.Local == null || UI.LoadingScreen.Visible) yield return null;
                yield return new WaitForSeconds(5f);
            }
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var me = NetPlayer.Local;

            var stops = new List<(string name, Vector3 pos)>();
            if (garage)
            {
                float[] levels = { 0f, -3.4f, -6.8f };
                for (int lv = 0; lv < 3; lv++)
                for (float x = -85f; x <= 85f; x += 20f)
                for (float z = -55f; z <= 55f; z += 20f)
                {
                    var p = FlyFree(new Vector3(x, levels[lv], z));
                    if (p.HasValue) stops.Add(($"L{lv} {x:0},{z:0}", p.Value));
                }
            }
            else
            {
                for (float x = -6.5f; x <= 6.6f; x += 3f)
                for (float z = -4.5f; z <= 4.6f; z += 3f)
                {
                    var p = FlyFree(new Vector3(x, 0f, z));
                    if (p.HasValue) stops.Add(($"room {x:0.0},{z:0.0}", p.Value));
                }
                var c = DriftTrackCircuit.Center;
                var s = DriftTrackCircuit.S;
                float next = 0f;
                for (int i = 0; i < c.Length; i++)
                {
                    if (s[i] < next) continue;
                    next = s[i] + 35f;
                    stops.Add(($"track {s[i]:0} m", c[i] + Vector3.up * 0.1f));
                }
            }
            Debug.Log($"[MapFly] {map}: {stops.Count} stops");
            {
                var rs = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
                var groups = rs.GroupBy(r => r.transform.root.name).OrderByDescending(g => g.Count()).Take(8).Select(g => $"{g.Key}={g.Count()}");
                var ls = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToList();
                Debug.Log($"[MapFly] renderers {rs.Length} ({string.Join(", ", groups)}); lights {ls.Count}: " +
                          string.Join(", ", ls.GroupBy(l => $"{l.type}/{l.renderMode}/{l.shadows}").Select(g => $"{g.Key} x{g.Count()}")) +
                          $"; pixel lights {QualitySettings.pixelLightCount}, shadows {QualitySettings.shadows} {QualitySettings.shadowDistance:0} m");
            }
            if (System.Array.IndexOf(args, "-flyexperiment") >= 0 && stops.Count > 0)
            {
                // the worst kind of spot first: try a few switches and measure set-pass / ms at the same view
                int pi = System.Array.IndexOf(args, "-flyprobe");
                var probe = pi >= 0 && pi + 1 < args.Length ? stops.FirstOrDefault(x => x.name.StartsWith(args[pi + 1].Replace('_', ' '))) : stops[stops.Count / 2];
                if (probe.name == null) probe = stops[stops.Count / 2];
                Debug.Log($"[MapFly] experiment at {probe.name}");
                me.Motor.Teleport(probe.pos, 0f);
                yield return new WaitForSeconds(0.5f);
                using var sp0 = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled).ToList();
                var modes = lights.Select(l => l.renderMode).ToList();
                var shads = lights.Select(l => l.shadows).ToList();
                int plc = QualitySettings.pixelLightCount;
                int yi = System.Array.IndexOf(args, "-flyyaw");
                float fixedYaw = yi >= 0 && yi + 1 < args.Length ? float.Parse(args[yi + 1], System.Globalization.CultureInfo.InvariantCulture) : -1000f;
                IEnumerator Measure(string what)
                {
                    float sum = 0f; long sp = 0; int n = 0;
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 1.6f)
                    {
                        if (fixedYaw > -999f) me.Motor.SetLook(fixedYaw, 12f); else me.Motor.SetLook((Time.realtimeSinceStartup - t0) / 1.6f * 720f, 0f);
                        yield return null;
                        sum += Time.unscaledDeltaTime * 1000f; sp += sp0.LastValue; n++;
                    }
                    Debug.Log($"[MapFly] experiment {what,-28} {sum / n:0.00} ms  setpass {sp / n}");
                }
                yield return Measure("as is");
                {
                    var cams = Camera.allCameras.Where(c => c != me.Camera).ToList();
                    Debug.Log($"[MapFly] other cameras: {string.Join(", ", cams.Select(c => c.name + (c.targetTexture != null ? "(RT)" : "")))}; probes {FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length}");
                    foreach (var c in cams) c.enabled = false;
                    yield return Measure("no other cameras");
                    foreach (var c in cams) c.enabled = true;
                    var probesRt = FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Where(p => p.enabled).ToList();
                    foreach (var p in probesRt) p.enabled = false;
                    yield return Measure("no reflection probes");
                    foreach (var p in probesRt) p.enabled = true;
                    var room = GameObject.Find("LobbyRoom");
                    if (room != null)
                    {
                        var rr = room.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToList();
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath, "fly_room_on.png"));
                        yield return null; yield return null;
                        foreach (var r in rr) r.enabled = false;
                        yield return null;
                        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(Application.persistentDataPath, "fly_room_off.png"));
                        yield return Measure("no LobbyRoom renderers");
                        Debug.Log("[MapFly] shots in " + Application.persistentDataPath + "; room centre distance " + Vector3.Distance(me.transform.position, room.transform.position).ToString("0"));
                        foreach (var r in rr) r.enabled = true;
                    }
                }
                for (int i = 0; i < lights.Count; i++) if (lights[i].type != LightType.Directional) lights[i].renderMode = LightRenderMode.Auto;
                yield return Measure("no ForcePixel");
                QualitySettings.pixelLightCount = 2;
                yield return Measure("+ pixel lights 2");
                for (int i = 0; i < lights.Count; i++) lights[i].shadows = LightShadows.None;
                yield return Measure("+ no shadows");
                QualitySettings.pixelLightCount = plc;
                for (int i = 0; i < lights.Count; i++) { lights[i].renderMode = modes[i]; }
                yield return Measure("only no shadows");
                for (int i = 0; i < lights.Count; i++) lights[i].shadows = shads[i];
                Debug.Log("[MapFly] done");
                yield break;
            }

            using var setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var casters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            var results = new List<(string name, Vector3 pos, float mean, float worst, float yaw, float pitch, long sp, long sc)>();
            var all = new List<float>();
            int spikes = 0;
            foreach (var (name, pos) in stops)
            {
                me.Motor.Teleport(pos, 0f);
                yield return new WaitForSeconds(0.3f);
                float t0 = Time.realtimeSinceStartup, worst = 0f, wy = 0f, wp = 0f, sum = 0f;
                long spMax = 0, scMax = 0;
                int n = 0;
                while (Time.realtimeSinceStartup - t0 < 1.6f)
                {
                    float k = (Time.realtimeSinceStartup - t0) / 1.6f, yaw = k * 720f, pitch = k < 0.5f ? -12f : 12f;
                    me.Motor.SetLook(yaw, pitch);
                    yield return null;
                    float ms = Time.unscaledDeltaTime * 1000f;
                    sum += ms; n++; all.Add(ms);
                    spMax = System.Math.Max(spMax, setPass.LastValue);
                    scMax = System.Math.Max(scMax, casters.LastValue);
                    if (ms > worst) { worst = ms; wy = yaw; wp = pitch; }
                    if (ms > 12f && spikes++ < 120) Debug.Log($"[MapFly] spike {name} {ms:0.0} ms yaw {yaw % 360f:0} pitch {pitch:0} setpass {setPass.LastValue} casters {casters.LastValue}");
                }
                float mean = sum / Mathf.Max(1, n);
                results.Add((name, pos, mean, worst, wy, wp, spMax, scMax));
                Debug.Log($"[MapFly] {name,-20} mean {mean,5:0.00} ms  worst {worst,5:0.0} ms  setpass max {spMax}  casters max {scMax}");
            }
            all.Sort();
            Debug.Log($"[MapFly] total {map}: {stops.Count} stops, {all.Count} frames, mean {all.Average():0.00} ms, 1% low {all[(int)(all.Count * 0.99f)]:0.00} ms, 0.1% low {all[(int)(all.Count * 0.999f)]:0.00} ms, max {all[all.Count - 1]:0.0} ms, spikes>12ms {all.Count(x => x > 12f)}");
            int shot = 0;
            foreach (var r in results.OrderByDescending(x => x.worst).Take(15))
            {
                Debug.Log($"[MapFly] worst: {r.name} worst {r.worst:0.0} ms (yaw {r.yaw % 360f:0}, pitch {r.pitch:0}) mean {r.mean:0.00} setpass {r.sp} casters {r.sc}");
                if (string.IsNullOrEmpty(dir) || shot >= 8) continue;
                me.Motor.Teleport(r.pos, 0f);
                me.Motor.SetLook(r.yaw, r.pitch);
                yield return new WaitForSeconds(0.4f);
                System.IO.Directory.CreateDirectory(dir);
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, $"{map}_{shot++:00}_{r.name.Replace(' ', '_').Replace(',', '_')}.png"));
                yield return null;
            }
            Debug.Log("[MapFly] done");
        }

        /// <summary>A standing spot near <paramref name="p"/>: floor within 1.2 m below, room for a player (null = none found).</summary>
        private static Vector3? FlyFree(Vector3 p)
        {
            int mask = ~((1 << 8) | (1 << 9) | (1 << 2));
            for (int t = 0; t < 6; t++)
            {
                var q = p + (t == 0 ? Vector3.zero : new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f)));
                if (!Physics.Raycast(q + Vector3.up * 1.0f, Vector3.down, out var hit, 2.2f, mask, QueryTriggerInteraction.Ignore)) continue;
                var feet = hit.point + Vector3.up * 0.05f;
                if (Physics.CheckCapsule(feet + Vector3.up * 0.4f, feet + Vector3.up * 1.5f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue;
                return feet;
            }
            return null;
        }
    }
}
