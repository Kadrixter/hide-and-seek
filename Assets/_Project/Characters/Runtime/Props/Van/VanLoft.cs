using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Lofted body of the minibus: half cross-sections (right side, bottom centre -&gt; top centre) at ascending z
    /// stations, mirrored to the left. Keeps the face normals and the smooth vertex normals (sharp across the listed
    /// rings) so the body can be split into parts (doors) and given an inner skin offset along the normals.
    /// </summary>
    internal sealed class VanLoft
    {
        public readonly float[] Z;
        public readonly Vector2[][] S;
        public readonly HashSet<int> SharpRing = new HashSet<int>();
        Vector3[,] _fn, _vn;

        public int Stations => Z.Length;
        public int Ring => S[0].Length;

        public VanLoft(List<float> z, List<Vector2[]> s)
        {
            Z = z.ToArray();
            S = s.ToArray();
        }

        /// <summary>Point of station j, ring i on the side <paramref name="side"/> (+1 right, -1 left).</summary>
        public Vector3 P(int j, int i, float side = 1f) => new Vector3(S[j][i].x * side, S[j][i].y, Z[j]);

        public void Prepare()
        {
            if (_fn != null) return;
            _fn = new Vector3[Stations - 1, Ring - 1];
            for (int j = 0; j < Stations - 1; j++)
            for (int i = 0; i < Ring - 1; i++)
            {
                Vector3 ds = P(j, i + 1) - P(j, i) + P(j + 1, i + 1) - P(j + 1, i);
                Vector3 dz = P(j + 1, i) - P(j, i) + P(j + 1, i + 1) - P(j, i + 1);
                _fn[j, i] = Vector3.Cross(ds, dz);
            }
            _vn = new Vector3[Stations, Ring];
            for (int j = 0; j < Stations; j++)
            for (int i = 0; i < Ring; i++)
            {
                Vector3 sum = Vector3.zero;
                for (int gj = j - 1; gj <= j; gj++)
                for (int gi = i - 1; gi <= i; gi++)
                    if (gj >= 0 && gi >= 0 && gj < Stations - 1 && gi < Ring - 1 && _fn[gj, gi].sqrMagnitude > 1e-14f) sum += _fn[gj, gi].normalized;
                if (S[j][i].x < 1e-4f) sum.x = 0f;
                _vn[j, i] = sum.sqrMagnitude > 1e-12f ? sum.normalized : Vector3.up;
            }
        }

        public bool Degenerate(int j, int i) => _fn[j, i].sqrMagnitude < 1e-14f;

        /// <summary>Normal of the corner (vj, vi) as seen by face (fj, fi): smooth, but not across sharp rings.</summary>
        public Vector3 CornerNormal(int fj, int fi, int vj, int vi, float side = 1f)
        {
            Vector3 sum = Vector3.zero;
            for (int gj = vj - 1; gj <= vj; gj++)
            for (int gi = vi - 1; gi <= vi; gi++)
            {
                if (gj < 0 || gi < 0 || gj >= Stations - 1 || gi >= Ring - 1) continue;
                if (gi != fi && SharpRing.Contains(vi)) continue;
                if (_fn[gj, gi].sqrMagnitude < 1e-14f) continue;
                sum += _fn[gj, gi].normalized;
            }
            if (S[vj][vi].x < 1e-4f) sum.x = 0f;
            if (sum.sqrMagnitude < 1e-12f) sum = _fn[fj, fi];
            sum.Normalize();
            return new Vector3(sum.x * side, sum.y, sum.z);
        }

        /// <summary>Fully smoothed vertex normal (for inner skins and offsets).</summary>
        public Vector3 VN(int j, int i, float side = 1f)
        {
            var n = _vn[j, i];
            return new Vector3(n.x * side, n.y, n.z);
        }

        /// <summary>Height-to-half-width of the outline at station j: x where the side (rings from..to) has height y.</summary>
        public float XAt(int j, float y, int from, int to)
        {
            for (int i = from; i < to; i++)
            {
                float y0 = S[j][i].y, y1 = S[j][i + 1].y;
                if ((y >= y0 && y <= y1) || (y <= y0 && y >= y1))
                {
                    float t = Mathf.Abs(y1 - y0) < 1e-6f ? 0f : (y - y0) / (y1 - y0);
                    return Mathf.Lerp(S[j][i].x, S[j][i + 1].x, t);
                }
            }
            return y < S[j][from].y ? S[j][from].x : S[j][to].x;
        }

        public int StationAt(float z)
        {
            int best = 0;
            float d = float.MaxValue;
            for (int j = 0; j < Stations; j++)
            {
                float e = Mathf.Abs(Z[j] - z);
                if (e < d) { d = e; best = j; }
            }
            return best;
        }

        /// <summary>Point and smooth normal at z and fractional ring u (right side).</summary>
        public void Sample(float z, float u, out Vector3 p, out Vector3 n)
        {
            int j = System.Array.BinarySearch(Z, z);
            if (j < 0) j = ~j - 1;
            j = Mathf.Clamp(j, 0, Stations - 2);
            float t = Mathf.Clamp01((z - Z[j]) / Mathf.Max(1e-6f, Z[j + 1] - Z[j]));
            u = Mathf.Clamp(u, 0f, Ring - 1.0001f);
            int i = Mathf.FloorToInt(u);
            float s = u - i;
            Vector3 p0 = Vector3.Lerp(P(j, i), P(j, i + 1), s), p1 = Vector3.Lerp(P(j + 1, i), P(j + 1, i + 1), s);
            p = Vector3.Lerp(p0, p1, t);
            Vector3 n0 = Vector3.Lerp(_vn[j, i], _vn[j, i + 1], s), n1 = Vector3.Lerp(_vn[j + 1, i], _vn[j + 1, i + 1], s);
            n = Vector3.Lerp(n0, n1, t).normalized;
        }

        /// <summary>Fractional ring index on the side (rings from..to) where the section at z has height y.</summary>
        public float USide(float z, float y, int from, int to)
        {
            int j = System.Array.BinarySearch(Z, z);
            if (j < 0) j = ~j - 1;
            j = Mathf.Clamp(j, 0, Stations - 2);
            float t = Mathf.Clamp01((z - Z[j]) / Mathf.Max(1e-6f, Z[j + 1] - Z[j]));
            for (int i = from; i < to; i++)
            {
                float y0 = Mathf.Lerp(S[j][i].y, S[j + 1][i].y, t), y1 = Mathf.Lerp(S[j][i + 1].y, S[j + 1][i + 1].y, t);
                if ((y >= y0 && y <= y1) || (y <= y0 && y >= y1)) return i + (Mathf.Abs(y1 - y0) < 1e-6f ? 0f : (y - y0) / (y1 - y0));
            }
            float yf = Mathf.Lerp(S[j][from].y, S[j + 1][from].y, t);
            return y < yf ? from : to;
        }

        /// <summary>Surface point on the right side at (z, y) between rings from..to, with its normal.</summary>
        public Vector3 OnSide(float z, float y, int from, int to, out Vector3 n)
        {
            Sample(z, USide(z, y, from, to), out var p, out n);
            return p;
        }
    }
}
