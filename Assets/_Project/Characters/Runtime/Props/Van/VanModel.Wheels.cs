using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Wheels (origin = hub centre, axle along X, outer face towards +X * side): 205/65 R15 tyres with three grooves
    /// and shoulder blocks on Japanese eight-spoke alloys (one curbed, its centre cap lost), and the wipers.
    /// </summary>
    public static partial class VanModel
    {
        static Mesh BuildWheel(float side, bool hubcap)
        {
            var m = new VanMesh(Slots);
            float r = WheelR, hw = WheelW * 0.5f;
            const int seg = 36;
            m.Lathe(new[]
            {
                new Vector2(-hw, 0.2f), new Vector2(-hw - 0.007f, 0.25f), new Vector2(-hw + 0.001f, 0.305f),
                new Vector2(-hw + 0.018f, 0.334f), new Vector2(-hw + 0.04f, r), new Vector2(hw - 0.04f, r),
                new Vector2(hw - 0.018f, 0.334f), new Vector2(hw - 0.001f, 0.305f), new Vector2(hw + 0.007f, 0.25f), new Vector2(hw, 0.2f),
            }, seg, MTyre, Vector3.zero, side);
            foreach (float gx in new[] { -0.045f, 0f, 0.045f })
                m.Lathe(new[] { new Vector2(gx - 0.005f, r + 0.0008f), new Vector2(gx + 0.005f, r + 0.0008f) }, seg, MInk, Vector3.zero, side, false);
            // shoulder blocks: slits across both shoulders
            for (int k = 0; k < 44; k++)
            {
                var rot = Quaternion.Euler(k * 360f / 44f, 0f, 0f);
                foreach (float sx in new[] { -1f, 1f })
                    m.Box(rot * new Vector3(side * sx * (hw - 0.03f), r - 0.002f, 0f), new Vector3(0.035f, 0.006f, 0.006f), rot, MInk, 0.2f);
            }
            JdmRim(m, side, hubcap);
            return m.ToMesh(side > 0f ? "Van_WheelR" : hubcap ? "Van_WheelL" : "Van_WheelBare");
        }

        /// <summary>
        /// The Japanese eight-spoke alloys somebody fitted to the old van (the only thing on it worth money): a deep
        /// polished stepped lip with rivets, bronze spokes curving back from a raised hub (concave), red tuner lug nuts,
        /// a small centre cap; the dark barrel and the brake drum behind the windows. <paramref name="cap"/> false =
        /// the curbed one (scraped lip, the centre cap lost).
        /// </summary>
        static void JdmRim(VanMesh m, float side, bool cap)
        {
            float hw = WheelW * 0.5f;
            const int seg = 48;
            // lip: bead seat, the polished flange, the deep dish wall down to the spoke ring
            m.Lathe(new[]
            {
                new Vector2(hw - 0.004f, 0.214f), new Vector2(hw + 0.005f, 0.212f), new Vector2(hw + 0.0095f, 0.206f),
                new Vector2(hw + 0.008f, 0.2f), new Vector2(hw + 0.002f, 0.197f), new Vector2(hw - 0.012f, 0.194f),
                new Vector2(hw - 0.03f, 0.19f), new Vector2(hw - 0.036f, 0.186f), new Vector2(hw - 0.038f, 0.18f),
            }, seg, MPolish, Vector3.zero, side);
            // spoke ring (bronze) and the barrel going in, dark
            m.Lathe(new[] { new Vector2(hw - 0.038f, 0.18f), new Vector2(hw - 0.04f, 0.172f), new Vector2(hw - 0.046f, 0.166f) }, seg, MAlloy, Vector3.zero, side);
            m.Lathe(new[] { new Vector2(hw - 0.046f, 0.166f), new Vector2(hw - 0.06f, 0.17f), new Vector2(-hw + 0.012f, 0.172f) }, seg, MDark, Vector3.zero, side);
            // brake drum behind, rusty, with its cooling ribs
            m.Cyl(new Vector3(side * (hw - 0.07f), 0f, 0f), new Vector3(side * (-hw + 0.03f), 0f, 0f), 0.15f, MRust, 28);
            for (int k = 0; k < 12; k++)
            {
                var rot = Quaternion.Euler(k * 30f, 0f, 0f);
                m.Box(rot * new Vector3(side * (hw - 0.072f), 0.12f, 0f), new Vector3(0.004f, 0.05f, 0.008f), rot, MDark, 0.3f);
            }
            // rivets round the step of the lip
            for (int k = 0; k < 20; k++)
            {
                var rot = Quaternion.Euler(k * 18f + 9f, 0f, 0f);
                Vector3 c = rot * new Vector3(side * (hw - 0.0335f), 0.184f, 0f);
                m.Cyl(c, c + new Vector3(side * 0.003f, 0f, 0f), 0.0032f, MChrome, 6);
            }
            // eight spokes: each a lofted rounded bar from the hub (proud) out to the ring (set back), flaring into it
            for (int k = 0; k < 8; k++) Spoke(m, side, k * 45f + 22.5f, hw);
            // hub boss, the lug nuts on it, the centre cap
            m.Lathe(new[]
            {
                new Vector2(hw - 0.03f, 0.074f), new Vector2(hw - 0.016f, 0.07f), new Vector2(hw - 0.011f, 0.062f),
                new Vector2(hw - 0.01f, 0.04f), new Vector2(hw - 0.01f, 0.0f),
            }, 32, MAlloy, Vector3.zero, side);
            for (int k = 0; k < 4; k++)
            {
                var rot = Quaternion.Euler(k * 90f + 45f, 0f, 0f);
                Vector3 c = rot * new Vector3(side * (hw - 0.01f), 0.052f, 0f);
                m.Cyl(c, c + new Vector3(side * 0.016f, 0f, 0f), 0.0085f, MLug, 6);
                m.Cyl(c + new Vector3(side * 0.016f, 0f, 0f), c + new Vector3(side * 0.0175f, 0f, 0f), 0.006f, MInk, 6);
            }
            if (cap)
            {
                m.Lathe(new[] { new Vector2(hw - 0.01f, 0.031f), new Vector2(hw - 0.004f, 0.03f), new Vector2(hw + 0.001f, 0.024f), new Vector2(hw + 0.003f, 0.012f), new Vector2(hw + 0.0035f, 0f) }, 24, MPolish, Vector3.zero, side);
                m.Cyl(new Vector3(side * (hw + 0.0035f), 0f, 0f), new Vector3(side * (hw + 0.0045f), 0f, 0f), 0.013f, MLug, 16);
            }
            else
            {
                // the cap is gone: the hub nut and the grease
                m.Cyl(new Vector3(side * (hw - 0.012f), 0f, 0f), new Vector3(side * (hw - 0.002f), 0f, 0f), 0.017f, MDark, 6);
                m.Cyl(new Vector3(side * (hw - 0.002f), 0f, 0f), new Vector3(side * (hw - 0.001f), 0f, 0f), 0.009f, MRust, 8);
                // kerb rash on the flange
                for (int k = 0; k < 9; k++)
                {
                    var rot = Quaternion.Euler(k * 9f + 140f, 0f, 0f);
                    m.Box(rot * new Vector3(side * (hw + 0.009f), 0.205f, 0f), new Vector3(0.0025f, 0.006f, 0.012f + (k % 3) * 0.006f), rot, MSeam, 0.2f);
                }
            }
        }

        static void Spoke(VanMesh m, float side, float ang, float hw)
        {
            const int st = 7, ring = 7;
            var rot = Quaternion.Euler(ang, 0f, 0f);
            Vector3 Pt(int i, int j, out Vector3 n)
            {
                float t = i / (float)(st - 1);
                float r = Mathf.Lerp(0.064f, 0.176f, t);
                float w = 0.026f + 0.012f * t + 0.03f * Mathf.SmoothStep(0.72f, 1f, t) + 0.016f * Mathf.SmoothStep(0.25f, 0f, t);
                float face = Mathf.Lerp(hw - 0.013f, hw - 0.04f, Mathf.SmoothStep(0f, 1f, t));
                float a = Mathf.PI * j / (ring - 1);                       // 0..pi across the spoke, rounded top
                float tc = -Mathf.Cos(a) * 0.5f * w, h = Mathf.Sin(a) * 0.009f;
                n = rot * new Vector3(side * Mathf.Sin(a), 0f, -Mathf.Cos(a)).normalized;
                return rot * new Vector3(side * (face - 0.009f + h), r, tc);
            }
            for (int i = 0; i < st - 1; i++)
            for (int j = 0; j < ring - 1; j++)
            {
                Vector3 a = Pt(i, j, out var na), b = Pt(i + 1, j, out var nb), c = Pt(i + 1, j + 1, out var nc), d = Pt(i, j + 1, out var nd);
                Vector3 f = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(f, na + nc) > 0f) m.Quad(a, b, c, d, na, nb, nc, nd, MAlloy);
                else m.Quad(a, d, c, b, na, nd, nc, nb, MAlloy);
            }
        }

        /// <summary>Wiper in its own frame: the arm runs along +X from the pivot, the blade under it on the glass.</summary>
        static Mesh BuildWiper()
        {
            var m = new VanMesh(Slots);
            m.Cyl(new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0.012f, 0f), 0.016f, MTrim, 10);
            m.Box(new Vector3(0.24f, 0.02f, 0f), new Vector3(0.48f, 0.012f, 0.018f), Quaternion.Euler(0f, 0f, 3f), MTrim, 0.5f);
            m.Box(new Vector3(0.26f, 0.008f, -0.012f), new Vector3(0.5f, 0.016f, 0.012f), Quaternion.Euler(0f, 0f, 3f), MTrim, 0.5f);
            m.Box(new Vector3(0.26f, 0.0f, -0.012f), new Vector3(0.49f, 0.006f, 0.004f), Quaternion.Euler(0f, 0f, 3f), MInk, 0.2f);
            return m.ToMesh("Van_Wiper");
        }
    }
}
