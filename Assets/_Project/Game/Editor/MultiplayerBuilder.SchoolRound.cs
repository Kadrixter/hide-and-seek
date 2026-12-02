using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: rounded shapes for the mesh buffers of SchoolMesh - a box with rounded edges and corners (a box
    /// grown by a sphere: padded mats, cushions) and a sphere whose UVs wrap one texture round it once (balls).
    /// Both in the current local frame, like <see cref="SBox"/>.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>
        /// A box of <paramref name="size"/> with every edge rounded to <paramref name="radius"/> (<paramref name="steps"/>
        /// segments per quarter round). UVs in metres projected along the normal, as the boxes have.
        /// </summary>
        private static void SRoundBox(Material m, Vector3 c, Vector3 size, float radius, int steps = 3, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            bool proto = _sCapture != null;
            radius = Mathf.Min(radius, size.x * 0.5f, Mathf.Min(size.y * 0.5f, size.z * 0.5f));
            var core = size * 0.5f - Vector3.one * radius;
            var buf = SBuf(m, proto ? c : _sXf.MultiplyPoint3x4(c));
            int cols = 4 * (steps + 1), rows = 2 * (steps + 1), s0 = buf.V.Count;
            for (int j = 0; j < rows; j++)
            {
                bool top = j <= steps;
                float th = (top ? j : j - 1) * Mathf.PI * 0.5f / steps; // 0..pi, the equator twice
                for (int i = 0; i < cols; i++)
                {
                    int quad = i / (steps + 1);
                    float ph = (quad * steps + i % (steps + 1)) * Mathf.PI * 0.5f / steps;
                    var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                    var sign = new Vector3(quad == 0 || quad == 3 ? 1f : -1f, top ? 1f : -1f, quad < 2 ? 1f : -1f);
                    var l = c + q * (Vector3.Scale(core, sign) + d * radius);
                    var n = q * d;
                    var w = proto ? l : _sXf.MultiplyPoint3x4(l);
                    var wn = proto ? n : _sXfRot * n;
                    buf.V.Add(w); buf.N.Add(wn); buf.U.Add(SUv(l, n));
                }
            }
            for (int j = 0; j < rows - 1; j++)
            for (int i = 0; i < cols; i++)
            {
                int a = s0 + j * cols + i, b = s0 + j * cols + (i + 1) % cols, a2 = a + cols, b2 = b + cols;
                buf.T.Add(a); buf.T.Add(b); buf.T.Add(a2); buf.T.Add(b); buf.T.Add(b2); buf.T.Add(a2);
            }
            // the flat middles of the top and the bottom: the corner vertices of the pole rows
            int t0 = s0, b0 = s0 + (rows - 1) * cols, k = steps + 1;
            buf.T.Add(t0); buf.T.Add(t0 + 3 * k); buf.T.Add(t0 + k); buf.T.Add(t0 + k); buf.T.Add(t0 + 3 * k); buf.T.Add(t0 + 2 * k);
            buf.T.Add(b0); buf.T.Add(b0 + k); buf.T.Add(b0 + 3 * k); buf.T.Add(b0 + k); buf.T.Add(b0 + 2 * k); buf.T.Add(b0 + 3 * k);
        }

        /// <summary>A sphere with UVs 0..1 round it (u = longitude, v = latitude): one texture wraps the whole ball.</summary>
        private static void SBallUv(Material m, Vector3 c, float radius, int seg = 16, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            bool proto = _sCapture != null;
            var buf = SBuf(m, proto ? c : _sXf.MultiplyPoint3x4(c));
            int rings = seg / 2, s0 = buf.V.Count;
            for (int j = 0; j <= rings; j++)
            for (int i = 0; i <= seg; i++)
            {
                float th = j * Mathf.PI / rings, ph = i * Mathf.PI * 2f / seg;
                var d = q * new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                var l = c + d * radius;
                buf.V.Add(proto ? l : _sXf.MultiplyPoint3x4(l));
                buf.N.Add(proto ? d : _sXfRot * d);
                buf.U.Add(new Vector2(i / (float)seg, 1f - j / (float)rings));
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < seg; i++)
            {
                int k = s0 + j * (seg + 1) + i;
                buf.T.Add(k); buf.T.Add(k + 1); buf.T.Add(k + seg + 1); buf.T.Add(k + 1); buf.T.Add(k + seg + 2); buf.T.Add(k + seg + 1);
            }
        }
    }
}
