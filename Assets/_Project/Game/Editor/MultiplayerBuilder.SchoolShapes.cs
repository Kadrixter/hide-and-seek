using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the shapes besides the box that go into the mesh buffers of SchoolMesh - a tube between two
    /// points (pipes, legs, rails), an ellipsoid (balls, bushes, heaps) and a flat card carrying a whole texture
    /// (weeds, stains, glass on the floor). All in the current local frame, like <see cref="SBox"/>.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>A tube from <paramref name="a"/> to <paramref name="b"/> (local frame).</summary>
        private static void SCyl(Material m, Vector3 a, Vector3 b, float radius, int seg = 8, bool caps = true)
        {
            Vector3 wa = _sCapture != null ? a : _sXf.MultiplyPoint3x4(a), wb = _sCapture != null ? b : _sXf.MultiplyPoint3x4(b);
            var axis = (wb - wa).normalized;
            var side = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var up = Vector3.Cross(side, axis);
            var buf = SBuf(m, (wa + wb) * 0.5f);
            float len = (wb - wa).magnitude;
            int s0 = buf.V.Count;
            for (int i = 0; i <= seg; i++)
            {
                float ang = i * Mathf.PI * 2f / seg;
                var n = side * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                buf.V.Add(wa + n * radius); buf.V.Add(wb + n * radius);
                buf.N.Add(n); buf.N.Add(n);
                buf.U.Add(new Vector2(ang * radius, 0f)); buf.U.Add(new Vector2(ang * radius, len));
            }
            for (int i = 0; i < seg; i++)
            {
                int k = s0 + i * 2;
                buf.T.Add(k); buf.T.Add(k + 1); buf.T.Add(k + 2); buf.T.Add(k + 2); buf.T.Add(k + 1); buf.T.Add(k + 3);
            }
            if (!caps) return;
            for (int e = 0; e < 2; e++)
            {
                var centre = e == 0 ? wa : wb;
                var n = e == 0 ? -axis : axis;
                int c0 = buf.V.Count;
                buf.V.Add(centre); buf.N.Add(n); buf.U.Add(Vector2.zero);
                for (int i = 0; i <= seg; i++)
                {
                    float ang = i * Mathf.PI * 2f / seg;
                    var r = side * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                    buf.V.Add(centre + r * radius); buf.N.Add(n); buf.U.Add(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radius);
                }
                for (int i = 0; i < seg; i++)
                {
                    if (e == 0) { buf.T.Add(c0); buf.T.Add(c0 + i + 1); buf.T.Add(c0 + i + 2); }
                    else { buf.T.Add(c0); buf.T.Add(c0 + i + 2); buf.T.Add(c0 + i + 1); }
                }
            }
        }

        /// <summary>An ellipsoid (centre, radii) in the local frame.</summary>
        private static void SBall(Material m, Vector3 c, Vector3 radii, int seg = 8)
        {
            var buf = SBuf(m, _sCapture != null ? c : _sXf.MultiplyPoint3x4(c));
            int rings = Mathf.Max(3, seg / 2 + 1), s0 = buf.V.Count;
            for (int j = 0; j <= rings; j++)
            for (int i = 0; i <= seg; i++)
            {
                float th = j * Mathf.PI / rings, ph = i * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                var l = c + Vector3.Scale(d, radii);
                buf.V.Add(_sCapture != null ? l : _sXf.MultiplyPoint3x4(l));
                buf.N.Add(_sCapture != null ? d : _sXfRot * d);
                buf.U.Add(new Vector2(ph * radii.x, th * radii.y));
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < seg; i++)
            {
                int k = s0 + j * (seg + 1) + i;
                buf.T.Add(k); buf.T.Add(k + 1); buf.T.Add(k + seg + 1); buf.T.Add(k + 1); buf.T.Add(k + seg + 2); buf.T.Add(k + seg + 1);
            }
        }

        /// <summary>A flat card standing on <paramref name="c"/> (its bottom centre) with the whole texture on it - weeds, stains.</summary>
        private static void SCard(Material m, Vector3 c, Vector3 right, Vector3 up, bool twoSided = true)
        {
            bool proto = _sCapture != null;
            Vector3 X(Vector3 p) => proto ? p : _sXf.MultiplyPoint3x4(p);
            Vector3 a = X(c - right * 0.5f), b = X(c + right * 0.5f), d = X(c + right * 0.5f + up), e = X(c - right * 0.5f + up);
            var n = Vector3.Cross(b - a, e - a).normalized;
            var buf = SBuf(m, (a + d) * 0.5f);
            for (int side = 0; side < (twoSided ? 2 : 1); side++)
            {
                int i = buf.V.Count;
                buf.V.Add(a); buf.V.Add(b); buf.V.Add(d); buf.V.Add(e);
                for (int k = 0; k < 4; k++) buf.N.Add(side == 0 ? n : -n);
                buf.U.Add(new Vector2(0f, 0f)); buf.U.Add(new Vector2(1f, 0f)); buf.U.Add(new Vector2(1f, 1f)); buf.U.Add(new Vector2(0f, 1f));
                if (side == 0) { buf.T.Add(i); buf.T.Add(i + 1); buf.T.Add(i + 2); buf.T.Add(i); buf.T.Add(i + 2); buf.T.Add(i + 3); }
                else { buf.T.Add(i); buf.T.Add(i + 2); buf.T.Add(i + 1); buf.T.Add(i); buf.T.Add(i + 3); buf.T.Add(i + 2); }
            }
        }
    }
}
