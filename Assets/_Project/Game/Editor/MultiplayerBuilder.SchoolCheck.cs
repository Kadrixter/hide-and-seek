using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene check (logs only, run at the end of the school build): placed furniture prototypes that float
    /// (nothing under them and nothing they lean on / hang from) or that stick into a wall / another piece (their box
    /// colliders overlap static colliders by more than a few centimetres). Log lines start with [SchoolCheck].
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public static int SchoolCheckFloating, SchoolCheckPoking;

        private static void SchoolCheckProps(Transform root)
        {
            Physics.SyncTransforms();
            var protos = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith("School_")).ToList();
            var floating = new Dictionary<string, List<string>>();
            var poking = new Dictionary<string, List<string>>();
            var hits = new RaycastHit[16];
            var over = new Collider[32];
            foreach (var mf in protos)
            {
                var go = mf.gameObject;
                var r = go.GetComponent<MeshRenderer>();
                if (r == null) continue;
                var own = go.GetComponents<Collider>();
                bool Own(Collider c) => c != null && (c.transform == go.transform || c.transform.IsChildOf(go.transform));
                var b = r.bounds;
                // ---- floating: rays down from 5 points of the bottom
                float best = float.MaxValue;
                foreach (var o in new[] { Vector2.zero, new Vector2(0.3f, 0.3f), new Vector2(-0.3f, 0.3f), new Vector2(0.3f, -0.3f), new Vector2(-0.3f, -0.3f) })
                {
                    var from = new Vector3(b.center.x + b.extents.x * o.x, b.min.y + 0.03f, b.center.z + b.extents.z * o.y);
                    int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, 6f, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) if (!Own(hits[i].collider)) best = Mathf.Min(best, hits[i].distance - 0.03f);
                }
                if (best > 0.06f)
                {
                    // leaning on / hanging from something?
                    int n = Physics.OverlapBoxNonAlloc(b.center, b.extents + Vector3.one * 0.05f, over, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    bool touches = false;
                    for (int i = 0; i < n; i++) if (!Own(over[i])) { touches = true; break; }
                    if (!touches) Add(floating, mf.sharedMesh.name, $"{Fmt(b.center)} gap {(best > 5f ? "none" : best.ToString("0.00"))}");
                }
                // ---- poking: own box colliders deep inside static colliders that are not furniture
                foreach (var oc in own)
                {
                    if (!(oc is BoxCollider bc)) continue;
                    var t = bc.transform;
                    Vector3 c = t.TransformPoint(bc.center), half = Vector3.Scale(bc.size * 0.5f, t.lossyScale);
                    int n = Physics.OverlapBoxNonAlloc(c, half - Vector3.one * 0.02f, over, t.rotation, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var other = over[i];
                        if (Own(other) || other.GetComponent<MeshFilter>() != null && other.GetComponent<MeshFilter>().sharedMesh != null && other.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("School_")) continue;
                        if (!Physics.ComputePenetration(bc, c, t.rotation, other, other.transform.position, other.transform.rotation, out var dir, out float dist)) continue;
                        if (dist > 0.07f && Mathf.Abs(dir.y) < 0.5f) { Add(poking, mf.sharedMesh.name, $"{Fmt(c)} into {other.name} {dist:0.00} m"); break; }
                    }
                }
            }
            SchoolCheckFloating = floating.Values.Sum(l => l.Count);
            SchoolCheckPoking = poking.Values.Sum(l => l.Count);
            Debug.Log($"[SchoolCheck] {protos.Count} pieces: {SchoolCheckFloating} floating, {SchoolCheckPoking} poking into walls");
            foreach (var kv in floating.OrderByDescending(k => k.Value.Count)) Debug.Log($"[SchoolCheck] floating {kv.Key} x{kv.Value.Count}: {string.Join(" | ", kv.Value.Take(6))}");
            foreach (var kv in poking.OrderByDescending(k => k.Value.Count)) Debug.Log($"[SchoolCheck] poking {kv.Key} x{kv.Value.Count}: {string.Join(" | ", kv.Value.Take(6))}");
        }

        private static void Add(Dictionary<string, List<string>> d, string k, string v)
        {
            if (!d.TryGetValue(k, out var l)) d[k] = l = new List<string>();
            l.Add(v);
        }

        private static string Fmt(Vector3 p) => $"({p.x:0.0}, {p.y:0.00}, {p.z:0.0})";
    }
}

namespace HideAndSeek.Game.Editor
{
    public static partial class MultiplayerBuilder
    {
        private static readonly List<GameObject> _sPlaced = new();
        private static int _sUnsupported, _sNoWall;

        /// <summary>Is there a wall (a collider) right behind a point of a wall-hung thing (<paramref name="outward"/> = out of the wall)?</summary>
        private static bool SchoolWallBehind(Vector3 world, Vector3 outward)
        {
            foreach (float d in new[] { 0.06f, 0.15f, 0.3f })
            {
                var p = world - outward.normalized * d;
                foreach (var list in _sCols.Values) foreach (var b in list) if (b.Contains(p)) return true;
            }
            return false;
        }

        /// <summary>
        /// Is there a top to stand on at <paramref name="world"/>: a placed piece or a collider whose top is within a
        /// few centimetres below it (things put "on top" of a table that was skipped would otherwise float).
        /// </summary>
        private static bool SchoolSupported(Vector3 world)
        {
            bool Top(Bounds b) => world.x >= b.min.x - 0.05f && world.x <= b.max.x + 0.05f && world.z >= b.min.z - 0.05f && world.z <= b.max.z + 0.05f &&
                                  world.y >= b.max.y - 0.3f && world.y <= b.max.y + 0.1f;
            foreach (var go in _sPlaced)
            {
                if (go == null) continue;
                var mf = go.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var lb = mf.sharedMesh.bounds;
                var wb = new Bounds(go.transform.TransformPoint(lb.center), Vector3.zero);
                foreach (var cx in new[] { -1f, 1f }) foreach (var cy in new[] { -1f, 1f }) foreach (var cz in new[] { -1f, 1f })
                    wb.Encapsulate(go.transform.TransformPoint(lb.center + Vector3.Scale(lb.extents, new Vector3(cx, cy, cz))));
                if (Top(wb)) return true;
            }
            foreach (var list in _sCols.Values) foreach (var b in list) if (Top(b)) return true;
            foreach (var (c, s, r) in _sColsRot)
            {
                var b = new Bounds(c, Vector3.zero);
                foreach (var cx in new[] { -0.5f, 0.5f }) foreach (var cy in new[] { -0.5f, 0.5f }) foreach (var cz in new[] { -0.5f, 0.5f })
                    b.Encapsulate(c + r * Vector3.Scale(s, new Vector3(cx, cy, cz)));
                if (Top(b)) return true;
            }
            return false;
        }

        /// <summary>After the colliders exist: pushes placed pieces that stick into walls back out (horizontally).</summary>
        private static int SchoolPushOut(Transform root)
        {
            Physics.SyncTransforms();
            int moved = 0;
            var over = new Collider[32];
            foreach (var go in _sPlaced)
            {
                if (go == null) continue;
                foreach (var oc in go.GetComponents<BoxCollider>())
                {
                    var t = oc.transform;
                    Vector3 c = t.TransformPoint(oc.center), half = Vector3.Scale(oc.size * 0.5f, t.lossyScale);
                    int n = Physics.OverlapBoxNonAlloc(c, half - Vector3.one * 0.02f, over, t.rotation, ~0, QueryTriggerInteraction.Ignore);
                    Vector3 push = Vector3.zero;
                    for (int i = 0; i < n; i++)
                    {
                        var other = over[i];
                        if (other.transform == go.transform || other.transform.IsChildOf(go.transform)) continue;
                        if (other.GetComponent<MeshFilter>() != null) continue; // another piece of furniture: leave it
                        if (!Physics.ComputePenetration(oc, c, t.rotation, other, other.transform.position, other.transform.rotation, out var dir, out float dist)) continue;
                        if (dist < 0.03f || Mathf.Abs(dir.y) > 0.5f) continue;
                        dir.y = 0f;
                        var p = dir.normalized * (dist + 0.01f);
                        if (p.sqrMagnitude > push.sqrMagnitude) push = p;
                    }
                    if (push.sqrMagnitude > 0f && push.magnitude < 0.7f)
                    {
                        go.transform.position += push;
                        Physics.SyncTransforms();
                        moved++;
                        break;
                    }
                }
            }
            Debug.Log($"[SchoolCheck] pushed {moved} pieces out of walls, skipped {_sUnsupported} things with nothing under them, {_sNoWall} wall things with no wall behind");
            return moved;
        }

        /// <summary>Deepest overlap (m) of a piece's box colliders with static colliders that are not furniture.</summary>
        private static float SchoolStuck(GameObject go)
        {
            var over = new Collider[32];
            float worst = 0f;
            foreach (var oc in go.GetComponents<BoxCollider>())
            {
                var t = oc.transform;
                Vector3 c = t.TransformPoint(oc.center), half = Vector3.Scale(oc.size * 0.5f, t.lossyScale);
                int n = Physics.OverlapBoxNonAlloc(c, half - Vector3.one * 0.02f, over, t.rotation, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++)
                {
                    var other = over[i];
                    if (other.transform == go.transform || other.transform.IsChildOf(go.transform) || other.GetComponent<MeshFilter>() != null) continue;
                    if (Physics.ComputePenetration(oc, c, t.rotation, other, other.transform.position, other.transform.rotation, out var dir, out float dist) && Mathf.Abs(dir.y) < 0.5f)
                        worst = Mathf.Max(worst, dist);
                }
            }
            return worst;
        }

        /// <summary>
        /// Pieces still stuck after the push-outs (squeezed between two walls / a tilted collider): try spots around
        /// (up to 0.9 m, 16 directions) and keep the first one where nothing overlaps; none = the piece is removed.
        /// </summary>
        private static void SchoolUnstick()
        {
            Physics.SyncTransforms();
            int moved = 0, removed = 0;
            foreach (var go in _sPlaced)
            {
                if (go == null || SchoolStuck(go) < 0.07f) continue;
                Vector3 home = go.transform.position;
                bool ok = false;
                for (float r = 0.15f; r <= 0.9f && !ok; r += 0.15f)
                for (int a = 0; a < 16 && !ok; a++)
                {
                    go.transform.position = home + Quaternion.Euler(0f, a * 22.5f, 0f) * Vector3.forward * r;
                    Physics.SyncTransforms();
                    ok = SchoolStuck(go) < 0.03f;
                }
                if (ok) { moved++; Debug.Log($"[SchoolCheck] moved stuck {go.name} by {Vector3.Distance(home, go.transform.position):0.00} m"); }
                else { removed++; Debug.Log($"[SchoolCheck] removed stuck {go.name} at {Fmt(home)}"); Object.DestroyImmediate(go); }
            }
            Physics.SyncTransforms();
            Debug.Log($"[SchoolCheck] unstuck: {moved} moved, {removed} removed");
        }
    }
}
