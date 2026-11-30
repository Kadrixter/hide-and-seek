using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: geometry is not one object per box. <see cref="SBox"/> (and the tubes, balls and cards of
    /// SchoolShapes) write into mesh buffers keyed by group, 16 m grid cell and material (UVs in metres, big faces cut
    /// into <see cref="SchoolTess"/> m quads so vertex lights reach them); <see cref="SchoolFlush"/> turns the buffers
    /// into one renderer per group and cell (a sub-mesh per material) and the colliders (<see cref="SCol"/>) into a few
    /// objects carrying many BoxColliders. Furniture that repeats is a prototype (<see cref="SchoolProto"/>): one
    /// shared mesh, placed many times.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const float SchoolCell = 16f, SchoolTess = 3.6f;

        private sealed class SchoolBuf
        {
            public Material Mat;
            public readonly List<Vector3> V = new(), N = new();
            public readonly List<Vector2> U = new();
            public readonly List<int> T = new();
        }

        private sealed class SchoolProtoMesh
        {
            public Mesh Mesh;
            public Material[] Mats;
            public readonly List<Bounds> Cols = new();
        }

        private static readonly Dictionary<string, SchoolBuf> _sBufs = new();
        private static readonly Dictionary<string, List<Bounds>> _sCols = new();
        private static readonly List<(Vector3 c, Vector3 s, Quaternion r)> _sColsRot = new();
        private static readonly Dictionary<string, SchoolProtoMesh> _sProtos = new();
        private static Dictionary<Material, SchoolBuf> _sCapture;   // set while a prototype is being recorded
        private static SchoolProtoMesh _sCaptureProto;
        private static Matrix4x4 _sXf = Matrix4x4.identity;
        private static Quaternion _sXfRot = Quaternion.identity;
        private static string _sGroup = "School";
        private static int _sVerts, _sProtoCount;
        private static readonly Dictionary<string, int> _sGroupVerts = new();

        private static SchoolBuf SBuf(Material m, Vector3 world)
        {
            if (_sCapture != null)
            {
                if (!_sCapture.TryGetValue(m, out var pb)) _sCapture[m] = pb = new SchoolBuf { Mat = m };
                return pb;
            }
            string key = _sGroup + "/" + Mathf.FloorToInt(world.x / SchoolCell) + "_" + Mathf.FloorToInt(world.z / SchoolCell) + "/" + m.name;
            if (!_sBufs.TryGetValue(key, out var b)) _sBufs[key] = b = new SchoolBuf { Mat = m };
            return b;
        }

        private static Vector2 SUv(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            return ay >= ax && ay >= az ? new Vector2(p.x, p.z) : ax > az ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y);
        }

        private static void SQuad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector3 la, Vector3 lb, Vector3 lc, Vector3 ld, Vector3 ln)
        {
            var buf = SBuf(m, (a + c) * 0.5f);
            int i = buf.V.Count;
            buf.V.Add(a); buf.V.Add(b); buf.V.Add(c); buf.V.Add(d);
            for (int k = 0; k < 4; k++) buf.N.Add(n);
            buf.U.Add(SUv(la, ln)); buf.U.Add(SUv(lb, ln)); buf.U.Add(SUv(lc, ln)); buf.U.Add(SUv(ld, ln));
            buf.T.Add(i); buf.T.Add(i + 1); buf.T.Add(i + 2); buf.T.Add(i); buf.T.Add(i + 2); buf.T.Add(i + 3);
        }

        /// <summary>Face bits for <see cref="SBox"/>: +X -X +Y -Y +Z -Z.</summary>
        private const int FaceAll = 63, FaceTop = 4, FaceBottom = 8, FaceSides = 51, FaceNoBottom = 55, FaceNoTop = 59;

        /// <summary>A box (centre, size, rotation in the current local frame); <paramref name="faces"/> picks its sides.</summary>
        private static void SBox(Material m, Vector3 c, Vector3 size, Quaternion? rot = null, int faces = FaceAll)
        {
            var q = rot ?? Quaternion.identity;
            bool proto = _sCapture != null;
            for (int f = 0; f < 6; f++)
            {
                if ((faces & (1 << f)) == 0) continue;
                int a = f / 2, ua = (a + 1) % 3, va = (a + 2) % 3;
                bool pos = f % 2 == 0;
                if (!pos) (ua, va) = (va, ua);
                Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                n[a] = pos ? 1f : -1f; u[ua] = 1f; v[va] = 1f;
                float lu = size[ua], lv = size[va];
                var o = n * (size[a] * 0.5f) - u * (lu * 0.5f) - v * (lv * 0.5f);
                int nu = proto ? 1 : Mathf.Max(1, Mathf.CeilToInt(lu / SchoolTess)), nv = proto ? 1 : Mathf.Max(1, Mathf.CeilToInt(lv / SchoolTess));
                var ln = q * n;
                var wn = _sXfRot * ln;
                for (int i = 0; i < nu; i++)
                for (int j = 0; j < nv; j++)
                {
                    Vector3 l0 = c + q * (o + u * (lu * i / nu) + v * (lv * j / nv)), l1 = c + q * (o + u * (lu * (i + 1) / nu) + v * (lv * j / nv));
                    Vector3 l2 = c + q * (o + u * (lu * (i + 1) / nu) + v * (lv * (j + 1) / nv)), l3 = c + q * (o + u * (lu * i / nu) + v * (lv * (j + 1) / nv));
                    if (proto) SQuad(m, l0, l1, l2, l3, ln, l0, l1, l2, l3, ln);
                    else
                    {
                        Vector3 w0 = _sXf.MultiplyPoint3x4(l0), w1 = _sXf.MultiplyPoint3x4(l1), w2 = _sXf.MultiplyPoint3x4(l2), w3 = _sXf.MultiplyPoint3x4(l3);
                        SQuad(m, w0, w1, w2, w3, wn, w0, w1, w2, w3, wn);
                    }
                }
            }
        }

        /// <summary>A box collider (local frame); in a prototype it must be axis aligned.</summary>
        private static void SCol(Vector3 c, Vector3 size, Quaternion? rot = null)
        {
            if (_sCaptureProto != null) { _sCaptureProto.Cols.Add(new Bounds(c, size)); return; }
            var wc = _sXf.MultiplyPoint3x4(c);
            var r = _sXfRot * (rot ?? Quaternion.identity);
            Vector3 x = r * Vector3.right, y = r * Vector3.up, z = r * Vector3.forward;
            bool aligned = Mathf.Max(Mathf.Abs(x.x), Mathf.Abs(x.y), Mathf.Abs(x.z)) > 0.9999f && Mathf.Max(Mathf.Abs(y.x), Mathf.Abs(y.y), Mathf.Abs(y.z)) > 0.9999f;
            if (!aligned) { _sColsRot.Add((wc, size, r)); return; }
            var ws = new Vector3(Mathf.Abs(x.x * size.x + y.x * size.y + z.x * size.z), Mathf.Abs(x.y * size.x + y.y * size.y + z.y * size.z), Mathf.Abs(x.z * size.x + y.z * size.y + z.z * size.z));
            string key = _sGroup + "/" + Mathf.FloorToInt(wc.x / (SchoolCell * 2f)) + "_" + Mathf.FloorToInt(wc.z / (SchoolCell * 2f));
            if (!_sCols.TryGetValue(key, out var list)) _sCols[key] = list = new List<Bounds>();
            list.Add(new Bounds(wc, ws));
        }

        /// <summary>A box with a collider of the same shape.</summary>
        private static void SSolid(Material m, Vector3 c, Vector3 size, Quaternion? rot = null, int faces = FaceAll)
        {
            SBox(m, c, size, rot, faces);
            SCol(c, size, rot);
        }

        /// <summary>
        /// One mesh from several buffers: a sub-mesh per buffer (per material). Plain float normals on purpose: static
        /// batching refuses packed ones ("unsupported vertex normal format") and the player then draws nothing.
        /// </summary>
        private static Mesh SchoolMesh(string name, List<SchoolBuf> parts)
        {
            var mesh = new Mesh { name = name };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var u = new List<Vector2>();
            foreach (var p in parts) { v.AddRange(p.V); n.AddRange(p.N); u.AddRange(p.U); }
            if (v.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, u);
            mesh.subMeshCount = parts.Count;
            int offset = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var t = parts[i].T;
                if (offset > 0) { t = new List<int>(t); for (int k = 0; k < t.Count; k++) t[k] += offset; }
                mesh.SetTriangles(t, i, false);
                offset += parts[i].V.Count;
            }
            mesh.RecalculateBounds();
            _sVerts += v.Count;
            return mesh;
        }

        /// <summary>Records <paramref name="build"/> (boxes and colliders in its own frame, origin on the floor) as a shared mesh.</summary>
        private static SchoolProtoMesh SchoolProto(string key, Action build)
        {
            if (_sProtos.TryGetValue(key, out var p)) return p;
            p = new SchoolProtoMesh();
            _sCapture = new Dictionary<Material, SchoolBuf>();
            _sCaptureProto = p;
            build();
            var parts = new List<SchoolBuf>(_sCapture.Values);
            _sCapture = null;
            _sCaptureProto = null;
            p.Mesh = SchoolMesh("School_" + key, parts);
            p.Mats = new Material[parts.Count];
            for (int i = 0; i < parts.Count; i++) p.Mats[i] = parts[i].Mat;
            _sProtos[key] = p;
            return p;
        }

        /// <summary>Places a prototype: one object with the shared mesh and its box colliders.</summary>
        private static GameObject SchoolPlace(string key, Action build, Transform parent, Vector3 pos, Quaternion rot)
        {
            var p = SchoolProto(key, build);
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            go.AddComponent<MeshFilter>().sharedMesh = p.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = p.Mats;
            foreach (var b in p.Cols)
            {
                var bc = go.AddComponent<BoxCollider>();
                bc.center = b.center;
                bc.size = b.size;
            }
            go.isStatic = true;
            _sProtoCount++;
            _sPlaced.Add(go);
            return go;
        }

        /// <summary>Runs <paramref name="build"/> at a place of its own (unique pieces go straight into the batches).</summary>
        private static void SchoolInline(Action build, Vector3 pos, Quaternion rot)
        {
            _sXf = Matrix4x4.TRS(pos, rot, Vector3.one);
            _sXfRot = rot;
            build();
            _sXf = Matrix4x4.identity;
            _sXfRot = Quaternion.identity;
        }

        /// <summary>Runs <paramref name="build"/> in a frame nested in the current one (a piece inside an inline group).</summary>
        private static void SSub(Action build, Vector3 pos, float yaw = 0f)
        {
            var m = _sXf;
            var q = _sXfRot;
            var r = Quaternion.Euler(0f, yaw, 0f);
            _sXf = m * Matrix4x4.TRS(pos, r, Vector3.one);
            _sXfRot = q * r;
            build();
            _sXf = m;
            _sXfRot = q;
        }

        private static void SchoolReset()
        {
            _sBufs.Clear(); _sCols.Clear(); _sColsRot.Clear(); _sProtos.Clear();
            _sCapture = null; _sCaptureProto = null;
            _sXf = Matrix4x4.identity; _sXfRot = Quaternion.identity;
            _sVerts = 0; _sProtoCount = 0; _sGroupVerts.Clear(); _sPlaced.Clear(); _sUnsupported = 0; _sNoWall = 0;
        }

        /// <summary>Turns everything batched so far into objects under <paramref name="root"/>.</summary>
        private static void SchoolFlush(Transform root)
        {
            var groups = new Dictionary<string, Transform>();
            Transform Group(string key)
            {
                string g = key.Substring(0, key.IndexOf('/'));
                if (groups.TryGetValue(g, out var t)) return t;
                t = new GameObject(g).transform;
                t.SetParent(root, false);
                t.gameObject.isStatic = true;
                return groups[g] = t;
            }
            // one object per group and cell: every opaque material a sub-mesh; the see-through ones apart (they cast no shadow)
            var cells = new Dictionary<string, List<SchoolBuf>>();
            foreach (var kv in _sBufs)
            {
                string cell = kv.Key.Substring(0, kv.Key.LastIndexOf('/')) + (kv.Value.Mat.renderQueue >= 3000 ? "_Clear" : "");
                if (!cells.TryGetValue(cell, out var list)) cells[cell] = list = new List<SchoolBuf>();
                list.Add(kv.Value);
            }
            foreach (var kv in cells)
            {
                var go = new GameObject(kv.Key.Substring(kv.Key.IndexOf('/') + 1));
                go.transform.SetParent(Group(kv.Key), false);
                go.AddComponent<MeshFilter>().sharedMesh = SchoolMesh(kv.Key, kv.Value);
                var mr = go.AddComponent<MeshRenderer>();
                var mats = new Material[kv.Value.Count];
                for (int i = 0; i < mats.Length; i++) mats[i] = kv.Value[i].Mat;
                mr.sharedMaterials = mats;
                if (kv.Key.EndsWith("_Clear")) mr.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
                string g = kv.Key.Substring(0, kv.Key.IndexOf('/'));
                int verts = 0;
                foreach (var b in kv.Value) verts += b.V.Count;
                _sGroupVerts[g] = (_sGroupVerts.TryGetValue(g, out int was) ? was : 0) + verts;
            }
            foreach (var kv in _sCols)
            {
                var go = new GameObject("Col_" + kv.Key.Substring(kv.Key.IndexOf('/') + 1));
                go.transform.SetParent(Group(kv.Key), false);
                foreach (var b in kv.Value)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = b.center;
                    bc.size = b.size;
                }
                go.isStatic = true;
            }
            if (_sColsRot.Count > 0)
            {
                var rt = new GameObject("TiltedColliders").transform;
                rt.SetParent(root, false);
                foreach (var (c, s, r) in _sColsRot)
                {
                    var go = new GameObject("Col");
                    go.transform.SetParent(rt, false);
                    go.transform.SetPositionAndRotation(c, r);
                    go.AddComponent<BoxCollider>().size = s;
                    go.isStatic = true;
                }
            }
            _sBufs.Clear(); _sCols.Clear(); _sColsRot.Clear();
        }
    }
}
