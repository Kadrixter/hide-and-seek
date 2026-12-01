using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>
    /// Picking without colliders: ray against renderer bounds, then the mesh triangles (procedural meshes are readable).
    /// Objects are named by their hierarchy path ("Van/Body/Wheel[2]", [i] only when siblings share a name).
    /// </summary>
    static class LiveViewPick
    {
        public sealed class Hit
        {
            public GameObject Go;
            public Vector3 Point, Normal;
            public float Distance;
            public string Material;

            public string ToJson(string chosenPath)
            {
                var target = !string.IsNullOrEmpty(chosenPath) ? Find(chosenPath) ?? Go : Go;
                var sb = new StringBuilder("{\"hit\":true");
                sb.Append(",\"path\":").Append(J.S(PathOf(Go)));
                sb.Append(",\"target\":").Append(J.S(PathOf(target)));
                sb.Append(",\"point\":").Append(J.V(Point));
                sb.Append(",\"normal\":").Append(J.V(Normal));
                sb.Append(",\"distance\":").Append(Distance.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture));
                sb.Append(",\"material\":").Append(J.S(Material));
                sb.Append(",\"chain\":[");
                bool first = true;
                for (var t = Go.transform; t != null; t = t.parent)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append("{\"path\":").Append(J.S(PathOf(t.gameObject))).Append(",\"name\":").Append(J.S(t.name)).Append('}');
                }
                sb.Append("],\"info\":").Append(Info(target)).Append('}');
                return sb.ToString();
            }
        }

        public static string Info(GameObject go)
        {
            var b = BoundsOf(go);
            var comps = go.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c => c.GetType().Name);
            var sb = new StringBuilder("{");
            sb.Append("\"path\":").Append(J.S(PathOf(go)));
            sb.Append(",\"scene\":").Append(J.S(go.scene.name));
            sb.Append(",\"components\":[").Append(string.Join(",", comps.Select(J.S))).Append(']');
            sb.Append(",\"children\":").Append(go.transform.childCount);
            sb.Append(",\"position\":").Append(J.V(go.transform.position));
            sb.Append(",\"boundsMin\":").Append(J.V(b.min));
            sb.Append(",\"boundsMax\":").Append(J.V(b.max));
            return sb.Append('}').ToString();
        }

        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 0.2f);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        public static Hit Pick(Ray ray)
        {
            var cands = new List<(Renderer r, float d)>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!r.enabled || (r.gameObject.hideFlags & HideFlags.HideInHierarchy) != 0) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer) continue;
                if (r.bounds.IntersectRay(ray, out float d)) cands.Add((r, d));
            }
            cands.Sort((a, b) => a.d.CompareTo(b.d));
            Hit best = null;
            var baked = new Mesh();
            foreach (var (r, bd) in cands)
            {
                if (best != null && bd > best.Distance) break;
                Mesh mesh = null;
                Matrix4x4 m = r.transform.localToWorldMatrix;
                if (r is MeshRenderer) mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
                else if (r is SkinnedMeshRenderer smr)
                {
                    smr.BakeMesh(baked, true);
                    mesh = baked;
                    m = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one);
                }
                if (mesh == null || !mesh.isReadable)
                {
                    if (best == null || bd < best.Distance)
                        best = new Hit { Go = r.gameObject, Point = ray.GetPoint(bd), Normal = -ray.direction, Distance = bd, Material = r.sharedMaterial ? r.sharedMaterial.name : null };
                    continue;
                }
                var h = RayMesh(ray, mesh, m, out Vector3 n, out int sub);
                if (h >= 0f && (best == null || h < best.Distance))
                {
                    var mats = r.sharedMaterials;
                    var mat = sub >= 0 && sub < mats.Length ? mats[sub] : r.sharedMaterial;
                    best = new Hit { Go = r.gameObject, Point = ray.GetPoint(h), Normal = n, Distance = h, Material = mat ? mat.name : null };
                }
            }
            Object.DestroyImmediate(baked);
            return best;
        }

        static float RayMesh(Ray ray, Mesh mesh, Matrix4x4 l2w, out Vector3 normal, out int submesh)
        {
            normal = Vector3.up;
            submesh = -1;
            var w2l = l2w.inverse;
            Vector3 o = w2l.MultiplyPoint3x4(ray.origin), dir = w2l.MultiplyVector(ray.direction);
            var v = mesh.vertices;
            float best = float.MaxValue;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                if (mesh.GetTopology(s) != MeshTopology.Triangles) continue;
                var t = mesh.GetTriangles(s);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                    Vector3 e1 = b - a, e2 = c - a, p = Vector3.Cross(dir, e2);
                    float det = Vector3.Dot(e1, p);
                    if (det > -1e-9f && det < 1e-9f) continue;
                    float inv = 1f / det;
                    Vector3 tv = o - a;
                    float u = Vector3.Dot(tv, p) * inv;
                    if (u < 0f || u > 1f) continue;
                    Vector3 qv = Vector3.Cross(tv, e1);
                    float vv = Vector3.Dot(dir, qv) * inv;
                    if (vv < 0f || u + vv > 1f) continue;
                    float k = Vector3.Dot(e2, qv) * inv;
                    if (k > 1e-5f && k < best) { best = k; normal = Vector3.Cross(e1, e2); submesh = s; }
                }
            }
            if (best == float.MaxValue) return -1f;
            var hitW = l2w.MultiplyPoint3x4(o + dir * best);
            normal = l2w.inverse.transpose.MultiplyVector(normal).normalized;
            if (Vector3.Dot(normal, ray.direction) > 0f) normal = -normal;
            return Vector3.Distance(ray.origin, hitW);
        }

        public static string PathOf(GameObject go)
        {
            var parts = new List<string>();
            for (var t = go.transform; t != null; t = t.parent) parts.Add(Segment(t));
            parts.Reverse();
            return string.Join("/", parts);
        }

        static string Segment(Transform t)
        {
            var sibs = t.parent != null ? Enumerable.Range(0, t.parent.childCount).Select(t.parent.GetChild)
                : t.gameObject.scene.GetRootGameObjects().Select(g => g.transform);
            var same = sibs.Where(s => s.name == t.name).ToList();
            return same.Count > 1 ? $"{t.name}[{same.IndexOf(t)}]" : t.name;
        }

        public static GameObject Find(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var segs = path.Split('/');
            for (int si = 0; si < SceneManager.sceneCount; si++)
            {
                var sc = SceneManager.GetSceneAt(si);
                if (!sc.isLoaded) continue;
                IEnumerable<Transform> level = sc.GetRootGameObjects().Select(g => g.transform);
                Transform cur = null;
                foreach (var seg in segs)
                {
                    cur = level.FirstOrDefault(t => Segment(t) == seg);
                    if (cur == null) break;
                    var c = cur;
                    level = Enumerable.Range(0, c.childCount).Select(c.GetChild);
                }
                if (cur != null) return cur.gameObject;
            }
            return null;
        }
    }
}
