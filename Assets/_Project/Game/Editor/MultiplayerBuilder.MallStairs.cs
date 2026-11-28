using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Mall scene: the ways up. Staircases (<see cref="MallPlan.Wells"/>): per storey two flights with a half landing; the
    /// player walks on a smooth slope (a tilted box), the steps are only looks. Escalators
    /// (<see cref="MallPlan.Escalators"/>): standing, one slope across the atrium with balustrades and step ridges.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const int MallSteps = 14;

        /// <summary>A tilted box whose top surface runs from <paramref name="a"/> to <paramref name="b"/>.</summary>
        private static GameObject MallSlope(string name, Transform parent, Vector3 a, Vector3 b, float width, float thick, Material m)
        {
            var dir = b - a;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            var go = Box(name, parent, (a + b) * 0.5f - rot * Vector3.up * (thick * 0.5f), new Vector3(width, thick, dir.magnitude), m);
            go.transform.rotation = rot;
            return go;
        }

        private static void NoCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
        }

        private static void MallStairs(Transform root)
        {
            var t = new GameObject("Stairs").transform;
            t.SetParent(root, false);
            foreach (var w in MallPlan.Wells)
            {
                bool alongX = w.Dir == 'E' || w.Dir == 'W';
                float len = alongX ? w.R.width : w.R.height, wid = alongX ? w.R.height : w.R.width, half = wid * 0.5f;
                // Plan point at u (from the door end) and v (across the well).
                Vector2 P(float u, float v) => w.Dir switch
                {
                    'E' => new Vector2(w.R.xMin + u, w.R.yMin + v),
                    'W' => new Vector2(w.R.xMax - u, w.R.yMin + v),
                    'N' => new Vector2(w.R.xMin + v, w.R.yMax - u),
                    _ => new Vector2(w.R.xMin + v, w.R.yMin + u),
                };
                Vector3 At(float u, float v, float y) { var p = P(u, v); return MallPlan.ToWorld(p.x, p.y, y); }
                float u0 = MallWell.Strip, u1 = len - 1.4f, rise = MallPlan.FloorH * 0.5f / MallSteps, run = (u1 - u0) / MallSteps, fw = half - 0.06f;

                for (int f = 0; f < MallPlan.Floors - 1; f++)
                {
                    float y = MallPlan.FloorY(f), mid = y + MallPlan.FloorH * 0.5f, top = y + MallPlan.FloorH;
                    // The slope starts half a step up (feet sit between the tread and the nosing), the looks are the steps.
                    MallSlope("FlightA", t, At(u0, half * 0.5f, y + rise * 0.5f), At(u1, half * 0.5f, mid), fw, 0.25f, _mallStair);
                    MallSlope("FlightB", t, At(u1, half * 1.5f, mid + rise * 0.5f), At(u0, half * 1.5f, top), fw, 0.25f, _mallStair);
                    var a = P(u1, 0f);
                    var b = P(len, wid);
                    MallBox("Landing", t, a.x, a.y, b.x, b.y, mid - 0.2f, mid, _mallStair);
                    for (int i = 0; i < MallSteps; i++)
                    {
                        Step(At(u0 + (i + 0.5f) * run, half * 0.5f, y + (i + 0.5f) * rise));
                        Step(At(u1 - (i + 0.5f) * run, half * 1.5f, mid + (i + 0.5f) * rise));
                    }
                }

                void Step(Vector3 centre)
                {
                    var s = Box("Step", t, centre, alongX ? new Vector3(run, rise, fw) : new Vector3(fw, rise, run), _mallStair);
                    NoCollider(s);
                }
            }
        }

        private static void MallEscalators(Transform root)
        {
            var t = new GameObject("Escalators").transform;
            t.SetParent(root, false);
            foreach (var e in MallPlan.Escalators)
            {
                float y0 = MallPlan.FloorY(e.Floor), y1 = y0 + MallPlan.FloorH;
                Vector3 a = MallPlan.ToWorld(e.XBottom, e.Y, y0), b = MallPlan.ToWorld(e.XTop, e.Y, y1);
                var ramp = MallSlope("Escalator", t, a, b, 1.6f, 0.45f, _mallStep);
                var rot = ramp.transform.rotation;
                foreach (float side in new[] { -0.86f, 0.86f })
                {
                    var off = new Vector3(0f, 0.95f, side);
                    MallSlope("Balustrade", t, a + off, b + off, 0.1f, 1.4f, _mallRail);
                }
                // Step edges across the ramp (looks only).
                int n = Mathf.RoundToInt((b - a).magnitude / 0.4f);
                for (int i = 0; i < n; i++)
                {
                    var ridge = Box("Ridge", t, Vector3.Lerp(a, b, (i + 0.5f) / n) + rot * Vector3.up * 0.012f, new Vector3(1.56f, 0.03f, 0.05f), _mallRail);
                    ridge.transform.rotation = rot;
                    NoCollider(ridge);
                }
            }
        }
    }
}
