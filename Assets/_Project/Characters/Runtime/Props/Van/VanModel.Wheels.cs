using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Wheels (origin = hub centre, axle along X, outer face towards +X * side): 205/65 R15 tyres with a 3D tread (sipe-cut centre rib,
    /// slanted blocks, shoulder blocks, grooves down to the darker floor) on black steel wheels without hubcaps (each rusting its own way), and the wipers.
    /// </summary>
    public static partial class VanModel
    {
        static Mesh BuildWheel(float side, int seed)
        {
            var m = new VanMesh(Slots);
            float r = WheelR, hw = WheelW * 0.5f;
            const int seg = 36;
            // the carcass: sidewalls and the crown at the bottom of the tread grooves
            const float depth = 0.0082f;
            float rg = r - depth;
            m.Lathe(new[]
            {
                new Vector2(-hw, 0.2f), new Vector2(-hw - 0.007f, 0.25f), new Vector2(-hw + 0.001f, 0.305f),
                new Vector2(-hw + 0.012f, 0.326f), new Vector2(-hw + 0.03f, rg),
            }, seg, MTyre, Vector3.zero, side);
            m.Lathe(new[] { new Vector2(-hw + 0.03f, rg), new Vector2(hw - 0.03f, rg) }, seg * 2, MInk, Vector3.zero, side, false);
            m.Lathe(new[]
            {
                new Vector2(hw - 0.03f, rg), new Vector2(hw - 0.012f, 0.326f), new Vector2(hw - 0.001f, 0.305f), new Vector2(hw + 0.007f, 0.25f), new Vector2(hw, 0.2f),
            }, seg, MTyre, Vector3.zero, side);
            // a rim protector ring and a few raised marks on both sidewalls
            foreach (float sx in new[] { -1f, 1f })
            {
                m.Lathe(sx > 0f ? new[] { new Vector2(hw + 0.0075f, 0.23f), new Vector2(hw + 0.0105f, 0.224f), new Vector2(hw + 0.0075f, 0.218f) }
                                : new[] { new Vector2(-hw - 0.0075f, 0.218f), new Vector2(-hw - 0.0105f, 0.224f), new Vector2(-hw - 0.0075f, 0.23f) }, seg, MTyre, Vector3.zero, side);
                for (int k = 0; k < 12; k++)
                {
                    if (k % 4 == 3) continue; // gaps between the "words"
                    var rot = Quaternion.Euler(k * 7.5f + (sx > 0f ? 0f : 180f), 0f, 0f);
                    m.Box(rot * new Vector3(side * sx * (hw + 0.0072f), 0.268f, 0f), new Vector3(0.003f, 0.016f, 0.009f), rot, MTyre, 0.3f);
                }
            }
            // the tread: a sipe-cut centre rib, slanted blocks either side, big shoulder blocks staggered half a pitch,
            // all standing proud of the groove floor (it reads as a real tyre in the flashlight, not a smooth ring)
            const int pitch = 36;
            float bh = depth + 0.003f, by = r - bh * 0.5f;
            for (int k = 0; k < pitch; k++)
            {
                float a0 = k * 360f / pitch;
                var rc = Quaternion.Euler(a0, 0f, 0f);
                m.Box(rc * new Vector3(0f, by, 0f), new Vector3(0.026f, bh, 0.0545f), rc, MTyre, 0.25f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var rm = Quaternion.Euler(a0 + 2.5f, 0f, 0f) * Quaternion.Euler(0f, 24f * sx * side, 0f);
                    m.Box(Quaternion.Euler(a0 + 2.5f, 0f, 0f) * new Vector3(side * sx * 0.038f, by, 0f), new Vector3(0.03f, bh, 0.046f), rm, MTyre, 0.25f);
                    var rs = Quaternion.Euler(a0 + 5f, 0f, 0f);
                    var tilt = rs * Quaternion.Euler(0f, 0f, -12f * sx * side);
                    m.Box(rs * new Vector3(side * sx * 0.084f, by - 0.0035f, 0f), new Vector3(0.042f, bh + 0.004f, 0.044f), tilt, MTyre, 0.25f);
                }
            }
            SteelRim(m, side, seed);
            return m.ToMesh("Van_Wheel" + seed);
        }

        /// <summary>
        /// A black-painted steel wheel without a hubcap, as on any old van: the flange worn to bare metal at its edge,
        /// a stepped dish with six windows cut right through it (the rusty brake drum behind), a raised mounting face with five conical nuts, the greasy hub cap
        /// in the middle, the valve stem and a lead balance weight; rust blooms round the bead seat, the nuts and
        /// under the slots, different on every wheel (<paramref name="seed"/>).
        /// </summary>
        static void SteelRim(VanMesh m, float side, int seed)
        {
            float hw = WheelW * 0.5f;
            const int seg = 40;
            Vector3 o = Vector3.zero;
            m.Lathe(new[]
            {
                new Vector2(hw - 0.004f, 0.206f), new Vector2(hw + 0.003f, 0.203f), new Vector2(hw + 0.004f, 0.197f),
                new Vector2(hw - 0.002f, 0.192f), new Vector2(hw - 0.012f, 0.19f),
            }, seg, MSteel, o, side);
            m.Lathe(new[] { new Vector2(hw + 0.0035f, 0.2046f), new Vector2(hw + 0.0047f, 0.1985f) }, seg, MDark, o, side, false);
            m.Lathe(new[] { new Vector2(hw - 0.012f, 0.19f), new Vector2(-hw + 0.01f, 0.19f) }, seg, MSteel, o, side, false);
            // the dish: solid outside and inside, six windows cut through the band between (r 0.1 .. 0.148)
            const float rIn = 0.1f, rOut = 0.148f, half = 13f, sheet = 0.0032f;
            Vector2 dOut = new Vector2(hw - 0.037f, rOut), dIn = new Vector2(hw - 0.041f, rIn);
            m.Lathe(new[] { new Vector2(hw - 0.012f, 0.19f), new Vector2(hw - 0.02f, 0.184f), new Vector2(hw - 0.033f, 0.168f), dOut }, seg, MSteel, o, side);
            m.Lathe(new[] { dIn, new Vector2(hw - 0.036f, 0.09f), new Vector2(hw - 0.03f, 0.085f), new Vector2(hw - 0.028f, 0.06f), new Vector2(hw - 0.024f, 0.03f), new Vector2(hw - 0.024f, 0f) }, seg, MSteel, o, side);
            Vector2 bOut = dOut - new Vector2(sheet, 0f), bIn = dIn - new Vector2(sheet, 0f);
            for (int k = 0; k < 6; k++)
            {
                float c = k * 60f + 30f, a0 = c + half, a1 = c + 60f - half;
                LatheArc(m, dOut, dIn, a0, a1, 8, MSteel, side);         // the spoke of metal between two windows
                LatheArc(m, bIn, bOut, a0, a1, 8, MSteel, side);         // its back
                // the window's cut edges: both sides and the arcs top and bottom (the sheet's thickness)
                foreach (float e in new[] { c - half, c + half })
                {
                    var rot = Quaternion.Euler(e, 0f, 0f);
                    Vector3 p0 = rot * new Vector3(side * dOut.x, dOut.y, 0f), p1 = rot * new Vector3(side * dIn.x, dIn.y, 0f);
                    Vector3 q0 = rot * new Vector3(side * bOut.x, bOut.y, 0f), q1 = rot * new Vector3(side * bIn.x, bIn.y, 0f);
                    Vector3 into = Quaternion.Euler(c, 0f, 0f) * Vector3.up - rot * Vector3.up;
                    m.FlatQuadAuto(p0, p1, q1, q0, into, MSteel);
                }
                LatheArc(m, dOut, bOut, c - half, c + half, 6, MSteel, side);
                LatheArc(m, bIn, dIn, c - half, c + half, 6, MSteel, side);
            }
            // the brake drum seen through the windows: rusty face, a turned ring, the backing plate behind
            m.Cyl(new Vector3(side * (hw - 0.068f), 0f, 0f), new Vector3(side * (-hw + 0.03f), 0f, 0f), 0.142f, MRust, 32);
            m.Cyl(new Vector3(side * (hw - 0.0675f), 0f, 0f), new Vector3(side * (hw - 0.067f), 0f, 0f), 0.118f, MDark, 32, false, 0.112f);
            m.Cyl(new Vector3(side * (-hw + 0.02f), 0f, 0f), new Vector3(side * (-hw + 0.012f), 0f, 0f), 0.18f, MUnder, 32);
            // five conical nuts with the studs showing, the greasy cap over the hub
            for (int k = 0; k < 5; k++)
            {
                var rot = Quaternion.Euler(k * 72f + 18f, 0f, 0f);
                Vector3 c = rot * new Vector3(side * (hw - 0.026f), 0.05f, 0f);
                m.Cyl(c, c + new Vector3(side * 0.012f, 0f, 0f), 0.0098f, MDark, 6, true, 0.0075f);
                m.Cyl(c + new Vector3(side * 0.012f, 0f, 0f), c + new Vector3(side * 0.016f, 0f, 0f), 0.005f, MRust, 8);
            }
            m.Lathe(new[] { new Vector2(hw - 0.026f, 0.024f), new Vector2(hw - 0.013f, 0.023f), new Vector2(hw - 0.009f, 0.014f), new Vector2(hw - 0.008f, 0f) }, 18, MDark, o, side);
            // valve stem, balance weight on the flange
            {
                var rot = Quaternion.Euler(200f + seed * 37f, 0f, 0f);
                Vector3 v0 = rot * new Vector3(side * (hw - 0.03f), 0.172f, 0f), v1 = rot * new Vector3(side * (hw - 0.006f), 0.165f, 0f);
                m.Cyl(v0, v1, 0.0045f, MInk, 8);
                m.Cyl(v1, v1 + (v1 - v0).normalized * 0.008f, 0.0042f, MDark, 8);
                var wr = Quaternion.Euler(70f + seed * 53f, 0f, 0f);
                m.Box(wr * new Vector3(side * (hw - 0.009f), 0.1875f, 0f), new Vector3(0.006f, 0.006f, 0.04f), wr, MDark, 0.4f);
            }
            // rust: arcs round the bead seat, blooms round some nuts, streaks under the slots
            var rnd = new System.Random(seed * 7919 + 13);
            int blooms = 6 + seed * 3;
            for (int k = 0; k < blooms; k++)
            {
                float ang = (float)rnd.NextDouble() * 360f;
                var rot = Quaternion.Euler(ang, 0f, 0f);
                float rr = 0.15f + (float)rnd.NextDouble() * 0.035f;
                float x = Mathf.Lerp(hw - 0.04f, hw - 0.024f, Mathf.InverseLerp(0.14f, 0.184f, rr)) + 0.0012f;
                // a cluster of small round blotches, not a dash
                int dots = 2 + rnd.Next(4);
                for (int d = 0; d < dots; d++)
                {
                    var dr = Quaternion.Euler(ang + ((float)rnd.NextDouble() - 0.5f) * 9f, 0f, 0f);
                    float r2 = rr + ((float)rnd.NextDouble() - 0.5f) * 0.008f, sz = 0.003f + (float)rnd.NextDouble() * 0.006f;
                    Vector3 c = dr * new Vector3(side * x, r2, 0f);
                    m.Cyl(c, c + new Vector3(side * 0.0008f, 0f, 0f), sz, MRust, 9);
                }
            }
            for (int k = 0; k < 6; k++)
            {
                if (rnd.NextDouble() < 0.45) continue;
                var rot = Quaternion.Euler(k * 60f + 30f + 6f, 0f, 0f);
                m.Box(rot * new Vector3(side * (hw - 0.0385f), 0.094f, 0f), new Vector3(0.0012f, 0.014f, 0.006f), rot, MRust, 0.6f);
            }
            for (int k = 0; k < 5; k++)
            {
                if (rnd.NextDouble() < 0.5) continue;
                var rot = Quaternion.Euler(k * 72f + 18f, 0f, 0f);
                m.Cyl(rot * new Vector3(side * (hw - 0.0255f), 0.05f, 0f), rot * new Vector3(side * (hw - 0.0248f), 0.05f, 0f), 0.016f, MRust, 10);
            }
        }

        /// <summary>A surface of revolution like <see cref="VanMesh.Lathe"/> from profile point a to b, only between the angles a0..a1 (degrees).</summary>
        static void LatheArc(VanMesh m, Vector2 a, Vector2 b, float a0, float a1, int steps, int slot, float side)
        {
            Vector2 dd = b - a;
            Vector2 pn = new Vector2(-dd.y, dd.x).normalized;
            for (int i = 0; i < steps; i++)
            {
                float t0 = Mathf.Lerp(a0, a1, i / (float)steps) * Mathf.Deg2Rad, t1 = Mathf.Lerp(a0, a1, (i + 1) / (float)steps) * Mathf.Deg2Rad;
                Vector3 r0 = new Vector3(0f, Mathf.Cos(t0), Mathf.Sin(t0)), r1 = new Vector3(0f, Mathf.Cos(t1), Mathf.Sin(t1));
                Vector3 A = new Vector3(a.x * side, 0f, 0f) + r0 * a.y, B = new Vector3(b.x * side, 0f, 0f) + r0 * b.y;
                Vector3 C = new Vector3(b.x * side, 0f, 0f) + r1 * b.y, D = new Vector3(a.x * side, 0f, 0f) + r1 * a.y;
                Vector3 n0 = new Vector3(pn.x * side, 0f, 0f) + r0 * pn.y, n1 = new Vector3(pn.x * side, 0f, 0f) + r1 * pn.y;
                if (side > 0f) m.Quad(A, D, C, B, n0, n1, n1, n0, slot);
                else m.Quad(A, B, C, D, n0, n0, n1, n1, slot);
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
