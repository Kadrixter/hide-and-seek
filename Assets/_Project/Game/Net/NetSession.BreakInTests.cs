using System.Collections;
using System.Collections.Generic;
using System.Text;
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
    ///  -testbreakin (any copy; host -autostart, -breakinfill N for a bigger group): -breakinshots dir = screenshots at
    ///      the key moments of the break-in, -breakinframes dir = every frame at 30 fps + breakin.wav.
    /// </summary>
    public partial class NetSession
    {
        private void StartBreakInTests(System.Func<string, bool> has)
        {
            if (has("-testgatemap")) StartCoroutine(GateMapTest());
            if (has("-testbreakin")) StartCoroutine(BreakInTest());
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
                               15.4f, 16.5f, 17.6f, 18.5f, 18.8f, 19.1f, 19.4f, 19.8f, 20.4f, 21.0f, 21.7f, 22.6f, 23.4f, 24.3f, 24.9f, 25.2f,
                               26.2f, 27.0f, 28.0f, 28.8f };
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
