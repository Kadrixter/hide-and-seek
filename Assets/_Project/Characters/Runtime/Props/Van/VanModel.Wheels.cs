using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Wheels (origin = hub centre, axle along X, outer face towards +X * side): 205/65 R15 tyres with three grooves
    /// and shoulder blocks, black steel rims with vent holes and five nuts, a silver plastic hubcap (or none - the
    /// rusty bare rim), the wipers, and the lamp glow sheets (separate small meshes with their own unlit material so
    /// each van switches its own lamps).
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
            // steel rim: lip, barrel, the dish with vent holes, the hub and five nuts
            m.Lathe(new[] { new Vector2(hw - 0.004f, 0.203f), new Vector2(hw + 0.002f, 0.198f), new Vector2(hw - 0.006f, 0.19f), new Vector2(hw - 0.03f, 0.188f) }, seg, MSteel, Vector3.zero, side);
            m.Lathe(new[] { new Vector2(hw - 0.03f, 0.188f), new Vector2(-hw + 0.01f, 0.188f) }, seg, MSteel, Vector3.zero, side, false);
            m.Lathe(new[] { new Vector2(hw - 0.03f, 0.188f), new Vector2(hw - 0.045f, 0.15f), new Vector2(hw - 0.05f, 0.08f), new Vector2(hw - 0.036f, 0.06f), new Vector2(hw - 0.034f, 0.0f) }, seg, MSteel, Vector3.zero, side);
            for (int k = 0; k < 6; k++)
            {
                var rot = Quaternion.Euler(k * 60f + 30f, 0f, 0f);
                m.Box(rot * new Vector3(side * (hw - 0.046f), 0.115f, 0f), new Vector3(0.004f, 0.045f, 0.03f), rot, MInk, 0.3f);
            }
            for (int k = 0; k < 5; k++)
            {
                var rot = Quaternion.Euler(k * 72f, 0f, 0f);
                Vector3 c = rot * new Vector3(side * (hw - 0.03f), 0.045f, 0f);
                m.Cyl(c, c + new Vector3(side * 0.018f, 0f, 0f), 0.0095f, hubcap ? MDark : MRust, 6);
            }
            m.Cyl(new Vector3(side * (hw - 0.034f), 0f, 0f), new Vector3(side * (hw - 0.012f), 0f, 0f), 0.028f, hubcap ? MDark : MRust, 12);
            if (hubcap)
            {
                m.Lathe(new[]
                {
                    new Vector2(hw - 0.006f, 0.192f), new Vector2(hw + 0.003f, 0.185f), new Vector2(hw + 0.01f, 0.15f),
                    new Vector2(hw + 0.014f, 0.09f), new Vector2(hw + 0.018f, 0.04f), new Vector2(hw + 0.019f, 0.0f),
                }, seg, MHubcap, Vector3.zero, side);
                for (int k = 0; k < 8; k++)
                {
                    var rot = Quaternion.Euler(k * 45f + 10f, 0f, 0f);
                    m.Box(rot * new Vector3(side * (hw + 0.012f), 0.125f, 0f), new Vector3(0.006f, 0.05f, 0.022f), rot * Quaternion.Euler(0f, 0f, 0f), MInk, 0.2f);
                }
                m.Cyl(new Vector3(side * (hw + 0.017f), 0f, 0f), new Vector3(side * (hw + 0.021f), 0f, 0f), 0.035f, MDark, 14);
            }
            else
            {
                // rust blooms on the bare rim
                for (int k = 0; k < 7; k++)
                {
                    var rot = Quaternion.Euler(k * 51f + 13f, 0f, 0f);
                    m.Box(rot * new Vector3(side * (hw - 0.045f), 0.165f - (k % 3) * 0.03f, 0f), new Vector3(0.003f, 0.025f, 0.04f), rot, MRust, 0.6f);
                }
            }
            return m.ToMesh(side > 0f ? "Van_WheelR" : hubcap ? "Van_WheelL" : "Van_WheelBare");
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

        static void BuildGlows(VanLoft L, out Mesh head, out Mesh tail, out Mesh brake, out Mesh dome, out Mesh dash)
        {
            var h = new VanMesh(1);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = new Vector3(s * 0.67f, 0.74f, ZF + 0.0505f);
                h.FlatQuadAuto(c + new Vector3(-0.175f, -0.095f, 0f), c + new Vector3(0.175f, -0.095f, 0f), c + new Vector3(0.175f, 0.095f, 0f), c + new Vector3(-0.175f, 0.095f, 0f), Vector3.forward, 0);
            }
            head = h.ToMesh("Van_GlowHead");
            Mesh Tail(float dz, string name)
            {
                var t = new VanMesh(1);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 c = new Vector3(s * 0.885f, 0.84f, ZR - 0.0222f - dz);
                    t.FlatQuadAuto(c + new Vector3(-0.052f, -0.115f, 0f), c + new Vector3(0.052f, -0.115f, 0f), c + new Vector3(0.052f, 0.115f, 0f), c + new Vector3(-0.052f, 0.115f, 0f), Vector3.back, 0);
                }
                return t.ToMesh(name);
            }
            tail = Tail(0f, "Van_GlowTail");
            brake = Tail(0.0006f, "Van_GlowBrake");
            var d = new VanMesh(1);
            Vector3 dc = new Vector3(0f, YRoof(-0.45f) - 0.0835f, -0.45f);
            d.FlatQuadAuto(dc + new Vector3(-0.095f, 0f, -0.05f), dc + new Vector3(0.095f, 0f, -0.05f), dc + new Vector3(0.095f, 0f, 0.05f), dc + new Vector3(-0.095f, 0f, 0.05f), Vector3.down, 0);
            dome = d.ToMesh("Van_GlowDome");
            var g = new VanMesh(1);
            Vector3 gc = new Vector3(-SeatX, 1.13f, 1.33f);
            g.FlatQuadAuto(gc + new Vector3(-0.2f, -0.07f, 0.083f), gc + new Vector3(0.2f, -0.07f, 0.083f), gc + new Vector3(0.2f, 0.07f, 0.113f), gc + new Vector3(-0.2f, 0.07f, 0.113f), new Vector3(0f, 0.2f, -1f), 0);
            dash = g.ToMesh("Van_GlowDash");
        }
    }
}
