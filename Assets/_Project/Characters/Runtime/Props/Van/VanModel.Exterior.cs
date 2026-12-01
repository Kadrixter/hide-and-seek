using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Outside details of the minibus: grey plastic bumpers (the rear one sagging on its left bracket), the black slat
    /// grille with a blank badge, square headlamps with chrome reflectors and amber corner indicators, tall tail lamps
    /// (the left one cracked and patched with red tape), PL plates, the hood seam, wipers, gutters, a rusty roof rack,
    /// the fuel flap, a bent antenna, mud flaps, the rusty exhaust, the chassis seen from low; on the doors: handles,
    /// lock barrels, rubbing strips, the big van mirrors (the left one held on with duct tape).
    /// </summary>
    public static partial class VanModel
    {
        static Vector3 X(Vector3 v) => new Vector3(-v.x, v.y, v.z);

        /// <summary>Height of the black rubbing strip along the sides: clear above the wheel arches (it used to run across them).</summary>
        internal const float StripY = 0.805f;

        static void AddExterior(VanLoft L, VanMesh m)
        {
            Bumpers(m);
            HoodSeam(L, m);
            RoofKit(L, m);
            SideBits(L, m);
            Chassis(m);
        }

        // ---------------------------------------------------------------- bumpers, grille, lamps

        static void Bumpers(VanMesh m)
        {
            // front: a deep grey bar wrapping round the corners, a black rubbing strip, the plate in the middle
            m.RoundSlab(new Vector3(0f, 0.43f, 2.51f), new Vector3(1.9f, 0.28f, 0.14f), Quaternion.Euler(0f, 0f, 0f), 0.05f, MGrey, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                var rot = Quaternion.Euler(0f, s * 58f, 0f);
                m.RoundSlab(new Vector3(s * 0.94f, 0.43f, 2.38f), new Vector3(0.3f, 0.28f, 0.12f), rot, 0.05f, MGrey, 3);
            }
            m.Box(new Vector3(0f, 0.47f, 2.585f), new Vector3(1.7f, 0.05f, 0.012f), Quaternion.identity, MTrim, 0.5f);
            Plate(m, new Vector3(0f, 0.385f, 2.594f), true);
            // scrape marks: a darker scuff on the front right corner
            m.Box(new Vector3(0.86f, 0.36f, 2.578f), new Vector3(0.12f, 0.05f, 0.008f), Quaternion.Euler(0f, 0f, 6f), MDark, 0.2f);

            // rear: sagging on the left (the bracket rusted through), a black step on top, the plate on the tailgate
            var sag = Quaternion.Euler(0f, 0f, -1.6f);
            Vector3 rc = new Vector3(0f, 0.44f, -2.53f);
            m.SetFrame(rc, sag);
            m.RoundSlab(Vector3.zero, new Vector3(1.94f, 0.26f, 0.13f), Quaternion.identity, 0.05f, MGrey, 3);
            for (int s = -1; s <= 1; s += 2)
                m.RoundSlab(new Vector3(s * 0.95f, 0f, 0.13f), new Vector3(0.28f, 0.26f, 0.11f), Quaternion.Euler(0f, -s * 58f, 0f), 0.05f, MGrey, 3);
            m.Box(new Vector3(0f, 0.132f, 0.01f), new Vector3(1.5f, 0.012f, 0.12f), Quaternion.identity, MTrim, 0.3f);
            for (float x = -0.7f; x <= 0.71f; x += 0.1f) m.Box(new Vector3(x, 0.14f, 0.01f), new Vector3(0.04f, 0.006f, 0.11f), Quaternion.identity, MDark, 0.4f);
            m.ClearFrame();
            Plate(m, new Vector3(0f, 0.69f, ZR - 0.0015f), false);
        }

        /// <summary>A fake number plate (VanArt.Plate) on a dark backing with two rusty screws; <paramref name="c"/> = back face centre.</summary>
        static void Plate(VanMesh m, Vector3 c, bool front)
        {
            const float hw = 0.18f, hh = 0.09f;
            float dir = front ? 1f : -1f;
            m.Box(c + new Vector3(0f, 0f, dir * 0.0015f), new Vector3(hw * 2f + 0.012f, hh * 2f + 0.012f, 0.003f), Quaternion.identity, MDark, 0.3f);
            float z = c.z + dir * 0.0034f;
            if (front)
                m.DecalQuad(new Vector3(hw, c.y - hh, z), new Vector3(-hw, c.y - hh, z), new Vector3(-hw, c.y + hh, z), new Vector3(hw, c.y + hh, z), Vector3.forward, MPlate, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            else
                m.DecalQuad(new Vector3(-hw, c.y - hh, z), new Vector3(hw, c.y - hh, z), new Vector3(hw, c.y + hh, z), new Vector3(-hw, c.y + hh, z), Vector3.back, MPlate, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 b = new Vector3(s * 0.13f, c.y + hh * 0.7f, z);
                m.Cyl(b, b + new Vector3(0f, 0f, dir * 0.004f), 0.0075f, MRust, 8);
            }
        }

        // ---------------------------------------------------------------- hood, roof

        static void HoodSeam(VanLoft L, VanMesh m)
        {
            // the hood's outline: along both fender lines and across the cowl end
            const int n = 24;
            float u = RGB + 0.55f;
            for (int k = 0; k < n; k++)
            {
                float z0 = Mathf.Lerp(ZCowlF + 0.005f, ZF - 0.012f, k / (float)n), z1 = Mathf.Lerp(ZCowlF + 0.005f, ZF - 0.012f, (k + 1) / (float)n);
                L.Sample(z0, u, out var p0, out var n0);
                L.Sample(z1, u, out var p1, out var n1);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = new Vector3(p0.x * s, p0.y, p0.z), b = new Vector3(p1.x * s, p1.y, p1.z), na = new Vector3(n0.x * s, n0.y, n0.z);
                    Band(m, a, b, new Vector3(-s, 0f, 0f), na, 0.006f, 0.0008f, MSeam);
                }
            }
            // the hood's front edge rolled over the nose, and the shut line under it on the front panel
            {
                var lip = new System.Collections.Generic.List<Vector3>();
                const int nl = 12;
                for (int k = -nl; k <= nl; k++)
                {
                    float uu = Mathf.Lerp(RC, RGB + 0.2f, Mathf.Abs(k) / (float)nl);
                    L.Sample(ZF - 0.008f, uu, out var p, out _);
                    lip.Add(new Vector3(k < 0 ? -p.x : p.x, p.y - 0.006f, ZF - 0.004f));
                }
                m.Tube(lip, 0.0105f, MPaint, 8);
                for (int k = 0; k < lip.Count - 1; k++)
                {
                    Vector3 a0 = lip[k] + new Vector3(0f, -0.016f, 0.0045f), a1 = lip[k + 1] + new Vector3(0f, -0.016f, 0.0045f);
                    m.FlatQuadAuto(a0, a1, a1 + Vector3.down * 0.004f, a0 + Vector3.down * 0.004f, Vector3.forward, MSeam);
                }
            }
            for (int k = 0; k < 10; k++)
            {
                float u0 = Mathf.Lerp(u, RC, k / 10f), u1 = Mathf.Lerp(u, RC, (k + 1) / 10f);
                L.Sample(ZCowlF + 0.005f, u0, out var p0, out var n0);
                L.Sample(ZCowlF + 0.005f, u1, out var p1, out _);
                for (int s = -1; s <= 1; s += 2)
                    Band(m, new Vector3(p0.x * s, p0.y, p0.z), new Vector3(p1.x * s, p1.y, p1.z), Vector3.forward, new Vector3(n0.x * s, n0.y, n0.z), 0.006f, 0.0008f, MSeam);
            }
        }

        static void RoofKit(VanLoft L, VanMesh m)
        {
            // drip rails (gutters) along the roof edges
            for (int s = -1; s <= 1; s += 2)
            {
                var pts = new System.Collections.Generic.List<Vector3>();
                for (float z = ZRoofF + 0.02f; z > ZRoofR + 0.02f; z -= 0.25f)
                {
                    L.Sample(z, RGT + 0.15f, out var p, out var n);
                    pts.Add(new Vector3((p.x + n.x * 0.008f) * s, p.y + n.y * 0.008f, z));
                }
                m.Tube(pts, 0.009f, MTrim, 6);
            }
            // roof rack: three feet per side (rusty), two rails, three cross bars; a bent rail end at the back
            float yr = YRoof(0f);
            float[] feet = { 0.35f, -1.25f, -2.15f };
            for (int s = -1; s <= 1; s += 2)
            {
                foreach (float z in feet)
                {
                    float y = YRoof(z);
                    m.Box(new Vector3(s * 0.82f, y + 0.025f, z), new Vector3(0.06f, 0.05f, 0.1f), Quaternion.identity, MRust, 0.4f);
                    m.Box(new Vector3(s * 0.82f, y + 0.003f, z), new Vector3(0.09f, 0.008f, 0.14f), Quaternion.identity, MDark, 0.3f);
                }
                m.Cyl(new Vector3(s * 0.82f, yr + 0.06f, 0.45f), new Vector3(s * 0.82f, YRoof(-2.2f) + 0.06f, -2.22f), 0.016f, MDark, 8);
            }
            foreach (float z in feet)
                m.Cyl(new Vector3(-0.82f, YRoof(z) + 0.065f, z), new Vector3(0.82f, YRoof(z) + 0.065f, z), 0.014f, MRust, 8);
            // antenna on the front left fender, bent back
            Vector3 ab = new Vector3(-0.88f, YBelt(1.95f) + 0.005f, 1.95f);
            m.Cyl(ab, ab + new Vector3(0f, 0.02f, 0f), 0.012f, MTrim, 8);
            m.Tube(new[] { ab, ab + new Vector3(0f, 0.35f, -0.03f), ab + new Vector3(0.02f, 0.62f, -0.16f), ab + new Vector3(0.03f, 0.74f, -0.3f) }, 0.0025f, MChrome, 5);
        }

        // ---------------------------------------------------------------- body sides, under

        static void SideBits(VanLoft L, VanMesh m)
        {
            // rubbing strip on the body panels between the doors (doors carry their own pieces)
            void Strip(float z0, float z1, float side)
            {
                if (z1 < z0) (z0, z1) = (z1, z0);
                var p = L.OnSide((z0 + z1) * 0.5f, StripY, RRk, RSh, out var n);
                Vector3 c = p + n * 0.008f;
                c.x *= side;
                m.Box(c, new Vector3(0.016f, 0.045f, z1 - z0), Quaternion.identity, MTrim, 0.15f);
            }
            Strip(ZDoorF + 0.01f, 2.25f, 1f); Strip(ZDoorF + 0.01f, 2.25f, -1f);
            Strip(ZDpF - 0.2f, ZCpR, 1f);
            Strip(-2.35f, ZDoorR - 0.01f, -1f);
            Strip(ZSlideR + 0.01f, -2.35f, 1f);
            Strip(ZBpR, ZDoorR - 0.005f, 1f);

            // sliding door: upper rail channel behind the door, the lower step in the opening
            for (float z = ZSlideR - 0.02f; z > ZDpF; z -= 0.2f)
            {
                var p = L.OnSide(z - 0.1f, 1.085f, RSh, RGT, out var n);
                m.Box(p + n * 0.012f, new Vector3(0.025f, 0.03f, 0.2f), Quaternion.identity, MTrim, 0.4f);
            }
            m.BoxMinMax(new Vector3(0.72f, 0.3f, ZSlideR + 0.01f), new Vector3(0.985f, YFloor - 0.02f, ZSlideF - 0.01f), MRust, 0.3f);
            m.BoxMinMax(new Vector3(0.72f, YFloor - 0.025f, ZSlideR + 0.02f), new Vector3(0.975f, YFloor - 0.012f, ZSlideF - 0.02f), MFloor, 0.3f);
            // front door sills (seen with a door open)
            for (int s = -1; s <= 1; s += 2)
                m.BoxMinMax(new Vector3(s * 0.74f, 0.3f, ZDoorR + 0.01f), new Vector3(s * 0.985f, YFloor + 0.02f, AxleF - ArchR - 0.03f), MPaint, 0.3f);

            // rolled lips round the wheel arches (painted, rusting with the arch)
            foreach (float ax in new[] { AxleF, AxleR })
            for (int sd = -1; sd <= 1; sd += 2)
            {
                var pts = new System.Collections.Generic.List<Vector3>();
                for (int k = 0; k <= 28; k++)
                {
                    float a = Mathf.Lerp(-12f, 192f, k / 28f) * Mathf.Deg2Rad;
                    float z = ax + Mathf.Cos(a) * (ArchR + 0.003f), y = WheelR + Mathf.Sin(a) * (ArchR + 0.003f);
                    if (y < YBot(z) + 0.012f) continue;
                    pts.Add(new Vector3(sd * (W(z) + 0.002f), y, z));
                }
                if (pts.Count > 1) m.Tube(pts, 0.011f, MPaint, 8);
            }

            // fuel flap on the left behind the rear arch
            var fp = L.OnSide(-2.12f, 0.98f, RRk, RSh, out var fnn);
            Vector3 fc = new Vector3(-fp.x - 0.002f, fp.y, fp.z);
            m.Cyl(fc, fc + new Vector3(-0.004f, 0f, 0f), 0.075f, MPaint, 16);
            m.Cyl(fc + new Vector3(-0.0042f, 0f, 0f), fc + new Vector3(-0.0045f, 0f, 0f), 0.077f, MSeam, 16, false);
            // mud flaps behind the rear wheels
            for (int s = -1; s <= 1; s += 2)
                m.Box(new Vector3(s * TrackX, 0.2f, AxleR - ArchR - 0.03f), new Vector3(0.24f, 0.28f, 0.008f), Quaternion.Euler(4f, 0f, 0f), MTrim, 0.2f);
        }

        static void Chassis(VanMesh m)
        {
            // two rails, cross members, the fuel tank, the rear beam and leaf springs, the exhaust with its silencer
            for (int s = -1; s <= 1; s += 2)
            {
                m.BoxMinMax(new Vector3(s * 0.48f, 0.24f, -2.35f), new Vector3(s * 0.58f, 0.31f, 2.3f), MUnder, 0.3f);
                m.Box(new Vector3(s * 0.72f, 0.3f, AxleR), new Vector3(0.07f, 0.05f, 1.2f), Quaternion.identity, MRust, 0.4f);
            }
            foreach (float z in new[] { -2.0f, -0.6f, 0.9f, 2.1f })
                m.BoxMinMax(new Vector3(-0.58f, 0.25f, z - 0.04f), new Vector3(0.58f, 0.3f, z + 0.04f), MUnder, 0.3f);
            m.Cyl(new Vector3(-TrackX + 0.06f, WheelR, AxleR), new Vector3(TrackX - 0.06f, WheelR, AxleR), 0.045f, MDark, 10);
            m.BoxMinMax(new Vector3(0.1f, 0.2f, -1.0f), new Vector3(0.55f, 0.3f, -0.1f), MDark, 0.3f);
            var exh = new[]
            {
                new Vector3(-0.2f, 0.22f, 1.4f), new Vector3(-0.3f, 0.21f, 0.6f), new Vector3(-0.35f, 0.21f, -0.6f),
                new Vector3(-0.45f, 0.22f, -1.2f), new Vector3(-0.5f, 0.24f, -2.0f), new Vector3(-0.55f, 0.26f, -2.4f), ExhaustTipPoint,
            };
            m.Tube(exh, 0.024f, MRust, 8);
            m.RoundSlab(new Vector3(-0.35f, 0.22f, -0.1f), new Vector3(0.22f, 0.13f, 0.7f), Quaternion.identity, 0.05f, MRust, 3);
            m.Cyl(ExhaustTipPoint, ExhaustTipPoint + new Vector3(0f, 0f, -0.002f), 0.019f, MInk, 10, false);
        }

        // ---------------------------------------------------------------- doors

        static void AddDoorDetails(VanLoft L, VanMesh fl, VanMesh fr, VanMesh sl)
        {
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0;
                var m = left ? fl : fr;
                float s = left ? -1f : 1f;
                // outer pull handle and lock barrel at the rear of the door, just under the belt
                var hp = L.OnSide(ZDoorR + 0.16f, 0.98f, RRk, RSh, out var hn);
                Vector3 h = new Vector3(hp.x * s, hp.y, hp.z) + new Vector3(hn.x * s, 0f, 0f) * 0.012f;
                m.Box(h, new Vector3(0.025f, 0.035f, 0.16f), Quaternion.identity, MTrim, 0.5f);
                m.Cyl(h + new Vector3(s * 0.004f, 0f, -0.12f), h + new Vector3(s * 0.016f, 0f, -0.12f), 0.012f, MChrome, 10);
                // rubbing strip piece
                {
                    var pa = L.OnSide((ZDoorR + ZDoorF) * 0.5f, StripY, RRk, RSh, out var na);
                    m.Box(new Vector3((pa.x + na.x * 0.008f) * s, pa.y, pa.z), new Vector3(0.016f, 0.045f, ZDoorF - ZDoorR - 0.03f), Quaternion.identity, MTrim, 0.15f);
                }
                // big van mirror on an arm at the front top corner of the door
                var mp = L.OnSide(ZDoorF - 0.13f, YBelt(1.4f) + 0.05f, RSh, RGT, out _);
                Vector3 root = new Vector3(mp.x * s, mp.y, mp.z);
                Vector3 head = root + new Vector3(s * 0.2f, 0.13f, -0.02f);
                m.Tube(new[] { root, root + new Vector3(s * 0.12f, 0.0f, 0f), head }, 0.012f, MTrim, 6);
                m.Tube(new[] { root + new Vector3(0f, 0.1f, 0f), head + new Vector3(0f, 0.08f, 0f) }, 0.01f, MTrim, 6);
                m.RoundSlab(head + new Vector3(0f, 0.04f, 0f), new Vector3(0.16f, 0.24f, 0.05f), Quaternion.Euler(0f, s * 12f, 0f), 0.025f, MTrim, 3);
                m.Box(head + new Vector3(s * 0.005f, 0.04f, -0.026f), new Vector3(0.14f, 0.21f, 0.002f), Quaternion.Euler(0f, s * 12f, 0f), MMirror, 0.1f);
                if (left)
                {
                    // duct tape round the cracked arm and the housing
                    for (int t = 0; t < 3; t++)
                        m.Box(root + new Vector3(s * (0.05f + t * 0.025f), 0f, 0f), new Vector3(0.022f, 0.032f, 0.032f), Quaternion.Euler(t * 25f, 0f, 0f), MTape, 0.6f);
                    m.Box(head + new Vector3(0f, 0.12f, 0f), new Vector3(0.17f, 0.035f, 0.058f), Quaternion.Euler(0f, s * 12f, 8f), MTape, 0.6f);
                    m.Box(head + new Vector3(0f, -0.06f, 0f), new Vector3(0.17f, 0.03f, 0.058f), Quaternion.Euler(0f, s * 12f, -5f), MTape, 0.6f);
                }
                InnerDoor(L, m, s, ZDoorR, ZDoorF, true);
            }
            // sliding door: handle near the front, the rubbing strip, the rear roller arm
            var sp = L.OnSide(ZSlideF - 0.14f, 0.98f, RRk, RSh, out var sn);
            sl.Box(sp + sn * 0.014f, new Vector3(0.025f, 0.035f, 0.2f), Quaternion.identity, MTrim, 0.5f);
            sl.Cyl(sp + sn * 0.006f + new Vector3(0f, 0f, 0.14f), sp + sn * 0.02f + new Vector3(0f, 0f, 0.14f), 0.012f, MChrome, 10);
            {
                var pa = L.OnSide((ZSlideR + ZSlideF) * 0.5f, StripY, RRk, RSh, out var na);
                sl.Box(pa + na * 0.008f, new Vector3(0.016f, 0.045f, ZSlideF - ZSlideR - 0.03f), Quaternion.identity, MTrim, 0.15f);
            }
            var rp = L.OnSide(ZSlideR + 0.05f, 1.085f, RSh, RGT, out var rn);
            sl.Box(rp - rn * 0.05f, new Vector3(0.07f, 0.03f, 0.08f), Quaternion.identity, MDark, 0.4f);
            InnerDoor(L, sl, 1f, ZSlideR, ZSlideF, false);
        }

        /// <summary>Inside of a door: armrest, pull handle, window crank or lever, lock knob, a map pocket.</summary>
        static void InnerDoor(VanLoft L, VanMesh m, float s, float z0, float z1, bool front)
        {
            float zm = (z0 + z1) * 0.5f;
            var p = L.OnSide(zm, 0.9f, RRk, RSh, out var n);
            Vector3 inner = new Vector3((p.x - 0.075f - 0.03f) * s, 0.9f, zm);
            Vector3 iv = new Vector3(-s, 0f, 0f);
            m.Box(inner + new Vector3(0f, 0f, front ? -0.05f : 0f), new Vector3(0.06f, 0.05f, 0.42f), Quaternion.identity, MPanel, 0.6f);
            m.Box(inner + new Vector3(s * 0.01f, -0.25f, 0f), new Vector3(0.03f, 0.14f, (z1 - z0) * 0.6f), Quaternion.identity, MDash, 0.4f);
            m.Box(inner + new Vector3(s * 0.005f, 0.1f, front ? -0.28f : 0.22f), new Vector3(0.025f, 0.03f, 0.12f), Quaternion.identity, MChrome, 0.5f);
            if (front)
            {
                Vector3 crank = inner + new Vector3(0f, -0.08f, 0.16f);
                m.Cyl(crank, crank + iv * 0.03f, 0.022f, MDash, 10);
                m.Box(crank + iv * 0.032f + new Vector3(0f, 0.04f, 0f), new Vector3(0.012f, 0.1f, 0.018f), Quaternion.identity, MDash, 0.5f);
                m.Cyl(crank + iv * 0.032f + new Vector3(0f, 0.085f, 0f), crank + iv * 0.07f + new Vector3(0f, 0.085f, 0f), 0.012f, MDash, 8);
                var kp = L.OnSide(z0 + 0.1f, YBelt(z0 + 0.1f), RSh, RGB, out _);
                Vector3 knob = new Vector3((kp.x - 0.06f) * s, kp.y + 0.03f, kp.z);
                m.Cyl(knob - new Vector3(0f, 0.04f, 0f), knob, 0.007f, MDash, 6);
                m.Sphere(knob, 0.012f, MDash);
                // a round speaker low at the front of the door card, a bottle in the pocket
                Vector3 spk = new Vector3(inner.x + s * 0.012f, 0.69f, z1 - 0.13f);
                m.Cyl(spk, spk + iv * 0.008f, 0.062f, MDash, 20);
                m.Cyl(spk + iv * 0.008f, spk + iv * 0.009f, 0.052f, MInk, 20);
                for (int k = -3; k <= 3; k++) m.Box(spk + iv * 0.0095f + new Vector3(0f, k * 0.013f, 0f), new Vector3(0.001f, 0.004f, 0.095f * Mathf.Sqrt(1f - k * k / 12.5f)), Quaternion.identity, MDash, 0.1f);
                if (s < 0f)
                {
                    Vector3 bt = inner + new Vector3(s * 0.005f, -0.24f, -0.22f);
                    m.Cyl(bt, bt + new Vector3(0f, 0.2f, 0f), 0.032f, MLens, 12);
                    m.Cyl(bt + new Vector3(0f, 0.2f, 0f), bt + new Vector3(0f, 0.25f, 0f), 0.032f, MLens, 12, true, 0.014f);
                    m.Cyl(bt + new Vector3(0f, 0.25f, 0f), bt + new Vector3(0f, 0.265f, 0f), 0.0145f, MRed, 10);
                }
            }
        }
    }

    internal static class VanMeshExt
    {
        public static void Sphere(this VanMesh m, Vector3 c, float r, int slot, int seg = 10, int rings = 6)
        {
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < seg; i++)
            {
                Vector3 P(int ii, int jj)
                {
                    float th = Mathf.PI * jj / rings, ph = Mathf.PI * 2f * ii / seg;
                    return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                }
                Vector3 a = P(i, j), b = P(i + 1, j), cc = P(i + 1, j + 1), d = P(i, j + 1);
                m.Quad(c + a * r, c + b * r, c + cc * r, c + d * r, a, b, cc, d, slot);
            }
        }
    }
}
