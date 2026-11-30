using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Mesh builder of the old minibus (<see cref="VanModel"/>): one sub-mesh per material slot, explicit normals, and
    /// UVs from <see cref="VanAtlas"/> (a box projection chosen by the face normal, so the baked paint / rust / dirt
    /// atlas lands on the panels in car space). Every quad keeps its own vertices.
    /// </summary>
    internal sealed class VanMesh
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector3> N = new List<Vector3>();
        public readonly List<Vector2> U = new List<Vector2>();
        /// <summary>Tangents straight from the box projection (the paint's bump map; never degenerate, unlike RecalculateTangents on clamped UVs).</summary>
        public readonly List<Vector4> T = new List<Vector4>();
        private readonly List<int>[] _t;

        /// <summary>Car-space transform applied to every vertex added (parts built in their own frame).</summary>
        public Matrix4x4 Xf = Matrix4x4.identity;
        /// <summary>Extra rotation for normals (kept in step with <see cref="Xf"/>).</summary>
        private bool _xf;

        public VanMesh(int slots)
        {
            _t = new List<int>[slots];
            for (int i = 0; i < slots; i++) _t[i] = new List<int>();
        }

        public void SetFrame(Vector3 pos, Quaternion rot)
        {
            Xf = Matrix4x4.TRS(pos, rot, Vector3.one);
            _xf = true;
        }

        public void ClearFrame()
        {
            Xf = Matrix4x4.identity;
            _xf = false;
        }

        private Vector3 P(Vector3 p) => _xf ? Xf.MultiplyPoint3x4(p) : p;
        private Vector3 Nr(Vector3 n) => _xf ? Xf.MultiplyVector(n) : n;

        /// <summary>When set, the UV projection uses this face direction (both faces of glass map alike).</summary>
        public Vector3? FaceHint;

        private void Add(Vector3 p, Vector3 n, Vector3 face)
        {
            if (FaceHint.HasValue) face = FaceHint.Value;
            p = P(p);
            n = Nr(n).normalized;
            V.Add(p);
            N.Add(n);
            Vector3 fw = Nr(face);
            U.Add(VanAtlas.Uv(p, fw));
            T.Add(VanAtlas.Tangent(fw, n));
        }

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, int slot)
        {
            Vector3 f = Vector3.Cross(b - a, c - a);
            if (f.sqrMagnitude < 1e-16f) f = na;
            int i = V.Count;
            Add(a, na, f); Add(b, nb, f); Add(c, nc, f);
            var t = _t[slot];
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Quad a-b-c-d, clockwise seen from the visible side (Unity front face).</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, int slot)
        {
            Vector3 f = Vector3.Cross(b - a, d - a) + Vector3.Cross(c - b, a - b);
            if (f.sqrMagnitude < 1e-16f) f = na + nc;
            int i = V.Count;
            Add(a, na, f); Add(b, nb, f); Add(c, nc, f); Add(d, nd, f);
            var t = _t[slot];
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        public void FlatQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int slot)
        {
            Vector3 n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-16f) n = Vector3.Cross(c - b, a - b);
            Quad(a, b, c, d, n, n, n, n, slot);
        }

        /// <summary>Flat quad facing <paramref name="towards"/> (winding picked to match).</summary>
        public void FlatQuadAuto(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards, int slot)
        {
            // Unity (left-handed): clockwise from the visible side gives Cross(b-a, c-a) towards the viewer.
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-16f) n = Vector3.Cross(c - a, d - a);
            if (Vector3.Dot(n, towards) < 0f) { n = -n; Quad(a, d, c, b, n, n, n, n, slot); }
            else Quad(a, b, c, d, n, n, n, n, slot);
        }

        /// <summary>Flat quad with explicit UVs (decals: plates, gauges), facing <paramref name="towards"/>.</summary>
        public void DecalQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards, int slot, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, towards) < 0f)
            {
                (b, d) = (d, b);
                (ub, ud) = (ud, ub);
            }
            n = Vector3.Cross(b - a, c - a).normalized;
            int i = V.Count;
            V.Add(P(a)); V.Add(P(b)); V.Add(P(c)); V.Add(P(d));
            for (int k = 0; k < 4; k++) N.Add(Nr(n).normalized);
            U.Add(ua); U.Add(ub); U.Add(uc); U.Add(ud);
            Vector3 ta = P(b) - P(a);
            Vector3 tn = Nr(n).normalized;
            ta = (ta - tn * Vector3.Dot(tn, ta)).normalized;
            if (ta.sqrMagnitude < 0.5f) ta = Vector3.Cross(tn, Vector3.up).sqrMagnitude > 0.01f ? Vector3.Cross(tn, Vector3.up).normalized : Vector3.right;
            for (int k = 0; k < 4; k++) T.Add(new Vector4(ta.x, ta.y, ta.z, 1f));
            var t = _t[slot];
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        /// <summary>Both faces of a thin sheet (glass, tape, fabric).</summary>
        public void TwoSided(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int slot)
        {
            var keep = FaceHint;
            FaceHint = n;
            Quad(a, b, c, d, n, n, n, n, slot);
            Quad(a, d, c, b, -n, -n, -n, -n, slot);
            FaceHint = keep;
        }

        /// <summary>Box with soft (bevel-shaded) edges, oriented by <paramref name="rot"/>.</summary>
        public void Box(Vector3 c, Vector3 size, Quaternion rot, int slot, float soft = 0.35f, int skipFaces = 0)
        {
            Vector3 h = size * 0.5f;
            for (int f = 0; f < 6; f++)
            {
                if ((skipFaces & (1 << f)) != 0) continue;
                int axis = f / 2;
                float s = (f % 2 == 0) ? 1f : -1f;
                Vector3 n = Vector3.zero;
                n[axis] = s;
                Vector3 u = Vector3.zero, v = Vector3.zero;
                u[(axis + 1) % 3] = 1f;
                v[(axis + 2) % 3] = 1f;
                if (s > 0f) { var tmp = u; u = v; v = tmp; }
                Vector3 fc = Vector3.Scale(n, h);
                Vector3 hu = Vector3.Scale(u, h), hv = Vector3.Scale(v, h);
                Vector3 p0 = fc - hu - hv, p1 = fc - hu + hv, p2 = fc + hu + hv, p3 = fc + hu - hv;
                Vector3 N0 = n + soft * (p0 - fc).normalized, N1 = n + soft * (p1 - fc).normalized;
                Vector3 N2 = n + soft * (p2 - fc).normalized, N3 = n + soft * (p3 - fc).normalized;
                Quad(c + rot * p0, c + rot * p1, c + rot * p2, c + rot * p3, rot * N0, rot * N1, rot * N2, rot * N3, slot);
            }
        }

        /// <summary>Box between two corners (axis aligned).</summary>
        public void BoxMinMax(Vector3 a, Vector3 b, int slot, float soft = 0.35f) =>
            Box((a + b) * 0.5f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), Mathf.Abs(b.z - a.z)), Quaternion.identity, slot, soft);

        /// <summary>Rounded slab: a box whose four edges round the local Z axis are rounded with radius r.</summary>
        public void RoundSlab(Vector3 c, Vector3 size, Quaternion rot, float r, int slot, int seg = 3)
        {
            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            r = Mathf.Min(r, Mathf.Min(hx, hy) * 0.98f);
            var ring = new List<Vector2>();
            var rn = new List<Vector2>();
            Vector2[] corners = { new(hx - r, hy - r), new(-(hx - r), hy - r), new(-(hx - r), -(hy - r)), new(hx - r, -(hy - r)) };
            for (int k = 0; k < 4; k++)
            for (int s = 0; s <= seg; s++)
            {
                float a = (k * 90f + s * 90f / seg) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                ring.Add(corners[k] + d * r);
                rn.Add(d);
            }
            int n = ring.Count;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 a0 = c + rot * new Vector3(ring[i].x, ring[i].y, hz), b0 = c + rot * new Vector3(ring[j].x, ring[j].y, hz);
                Vector3 a1 = c + rot * new Vector3(ring[i].x, ring[i].y, -hz), b1 = c + rot * new Vector3(ring[j].x, ring[j].y, -hz);
                Vector3 na = rot * new Vector3(rn[i].x, rn[i].y, 0f), nb = rot * new Vector3(rn[j].x, rn[j].y, 0f);
                Quad(a0, a1, b1, b0, na, na, nb, nb, slot);
            }
            Vector3 fz = rot * Vector3.forward, bz = -fz;
            Vector3 cf = c + rot * new Vector3(0f, 0f, hz), cb = c + rot * new Vector3(0f, 0f, -hz);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 a0 = c + rot * new Vector3(ring[i].x, ring[i].y, hz), b0 = c + rot * new Vector3(ring[j].x, ring[j].y, hz);
                Vector3 a1 = c + rot * new Vector3(ring[i].x, ring[i].y, -hz), b1 = c + rot * new Vector3(ring[j].x, ring[j].y, -hz);
                Tri(cf, a0, b0, fz, fz, fz, slot);
                Tri(cb, b1, a1, bz, bz, bz, slot);
            }
        }

        /// <summary>Cylinder from a to b (radius r), capped.</summary>
        public void Cyl(Vector3 a, Vector3 b, float r, int slot, int seg = 10, bool caps = true, float r2 = -1f)
        {
            if (r2 < 0f) r2 = r;
            Vector3 ax = b - a;
            if (ax.sqrMagnitude < 1e-12f) return;
            Vector3 d = ax.normalized;
            Vector3 u = Vector3.Cross(d, Mathf.Abs(d.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 v = Vector3.Cross(d, u);
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Vector3 n0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0), n1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                Quad(a + n0 * r, a + n1 * r, b + n1 * r2, b + n0 * r2, n0, n1, n1, n0, slot);
                if (!caps) continue;
                Tri(a, a + n1 * r, a + n0 * r, -d, -d, -d, slot);
                Tri(b, b + n0 * r2, b + n1 * r2, d, d, d, slot);
            }
        }

        /// <summary>Tube along a polyline (radius r), open ends.</summary>
        public void Tube(IList<Vector3> pts, float r, int slot, int seg = 8)
        {
            for (int k = 0; k < pts.Count - 1; k++) Cyl(pts[k], pts[k + 1], r, slot, seg, k == 0 || k == pts.Count - 2);
        }

        /// <summary>
        /// Surface of revolution round the local X axis (wheels): <paramref name="prof"/> = (x, radius) in order, normals
        /// away from the axis when the profile runs to +x. <paramref name="side"/> mirrors x.
        /// </summary>
        public void Lathe(IList<Vector2> prof, int seg, int slot, Vector3 at, float side, bool smooth = true)
        {
            for (int k = 0; k < prof.Count - 1; k++)
            {
                Vector2 a = prof[k], b = prof[k + 1];
                Vector2 dd = b - a;
                Vector2 pn = new Vector2(-dd.y, dd.x).normalized;
                Vector2 na2 = pn, nb2 = pn;
                if (smooth)
                {
                    if (k > 0) { var dp = a - prof[k - 1]; var pp = new Vector2(-dp.y, dp.x).normalized; if (Vector2.Dot(pp, pn) > 0.75f) na2 = (pp + pn).normalized; }
                    if (k < prof.Count - 2) { var dn = prof[k + 2] - b; var pq = new Vector2(-dn.y, dn.x).normalized; if (Vector2.Dot(pq, pn) > 0.75f) nb2 = (pq + pn).normalized; }
                }
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                    Vector3 r0 = new Vector3(0f, Mathf.Cos(a0), Mathf.Sin(a0)), r1 = new Vector3(0f, Mathf.Cos(a1), Mathf.Sin(a1));
                    Vector3 A = at + new Vector3(a.x * side, 0f, 0f) + r0 * a.y;
                    Vector3 B = at + new Vector3(b.x * side, 0f, 0f) + r0 * b.y;
                    Vector3 C = at + new Vector3(b.x * side, 0f, 0f) + r1 * b.y;
                    Vector3 D = at + new Vector3(a.x * side, 0f, 0f) + r1 * a.y;
                    Vector3 nA = new Vector3(na2.x * side, 0f, 0f) + r0 * na2.y, nD = new Vector3(na2.x * side, 0f, 0f) + r1 * na2.y;
                    Vector3 nB = new Vector3(nb2.x * side, 0f, 0f) + r0 * nb2.y, nC = new Vector3(nb2.x * side, 0f, 0f) + r1 * nb2.y;
                    if (side > 0f) Quad(A, D, C, B, nA, nD, nC, nB, slot);
                    else Quad(A, B, C, D, nA, nB, nC, nD, slot);
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (V.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(V);
            m.SetNormals(N);
            m.SetUVs(0, U);
            m.subMeshCount = _t.Length;
            for (int i = 0; i < _t.Length; i++) m.SetTriangles(_t[i], i, false);
            m.SetTangents(T);
            m.RecalculateBounds();
            HideAndSeek.Core.MeshNormalFix.Repair(m);
            m.UploadMeshData(false);
            return m;
        }
    }
}
