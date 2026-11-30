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

        static void AddExterior(VanLoft L, VanMesh m)
        {
            Bumpers(m);
            FrontEnd(m);
            TailLamps(m);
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
            m.Box(new Vector3(0f, 0.36f, 2.584f), new Vector3(0.53f, 0.12f, 0.006f), Quaternion.identity, MDark, 0.2f);
            m.DecalQuad(new Vector3(0.26f, 0.307f, 2.589f), new Vector3(-0.26f, 0.307f, 2.589f), new Vector3(-0.26f, 0.413f, 2.589f), new Vector3(0.26f, 0.413f, 2.589f), Vector3.forward, MPlate, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            // scrape marks: a darker scuff on the front right corner
            m.Box(new Vector3(0.78f, 0.35f, 2.58f), new Vector3(0.22f, 0.06f, 0.008f), Quaternion.Euler(0f, 0f, 6f), MDark, 0.2f);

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
            m.DecalQuad(new Vector3(-0.26f, 0.62f, ZR - 0.006f), new Vector3(0.26f, 0.62f, ZR - 0.006f), new Vector3(0.26f, 0.726f, ZR - 0.006f), new Vector3(-0.26f, 0.726f, ZR - 0.006f), Vector3.back, MPlate, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            m.Box(new Vector3(0f, 0.74f, ZR - 0.02f), new Vector3(0.14f, 0.03f, 0.04f), Quaternion.identity, MTrim, 0.4f); // plate lamp
            for (int s = -1; s <= 1; s += 2) m.Cyl(new Vector3(s * 0.24f, 0.673f, ZR - 0.003f), new Vector3(s * 0.24f, 0.673f, ZR - 0.012f), 0.008f, MRust, 6);
        }

        static void FrontEnd(VanMesh m)
        {
            float z = ZF;
            // grille: frame, five slats, a blank round badge
            m.Box(new Vector3(0f, 0.74f, z + 0.012f), new Vector3(0.86f, 0.26f, 0.025f), Quaternion.identity, MTrim, 0.3f);
            for (int k = 0; k < 5; k++)
                m.Box(new Vector3(0f, 0.645f + k * 0.047f, z + 0.03f), new Vector3(0.8f, 0.018f, 0.02f), Quaternion.Euler(-12f, 0f, 0f), MTrim, 0.5f);
            m.Cyl(new Vector3(0f, 0.74f, z + 0.035f), new Vector3(0f, 0.74f, z + 0.05f), 0.055f, MChrome, 16);
            m.Cyl(new Vector3(0f, 0.74f, z + 0.05f), new Vector3(0f, 0.74f, z + 0.054f), 0.043f, MInk, 16);
            // headlamps: housing, reflector bowl, lens; amber indicator round the corner
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 c = new Vector3(s * 0.67f, 0.74f, z + 0.01f);
                m.Box(c, new Vector3(0.4f, 0.24f, 0.03f), Quaternion.identity, MTrim, 0.3f);
                m.Box(c + new Vector3(0f, 0f, 0.012f), new Vector3(0.36f, 0.2f, 0.012f), Quaternion.identity, MReflector, 0.2f);
                m.Cyl(c + new Vector3(-s * 0.02f, 0f, 0.016f), c + new Vector3(-s * 0.02f, 0f, 0.03f), 0.05f, MChrome, 14);
                m.Box(c + new Vector3(0f, 0f, 0.034f), new Vector3(0.37f, 0.21f, 0.008f), Quaternion.identity, MLens, 0.5f);
                // lens ribs
                for (int k = -3; k <= 3; k++) m.Box(c + new Vector3(k * 0.045f, 0f, 0.039f), new Vector3(0.004f, 0.19f, 0.003f), Quaternion.identity, MLens, 0.2f);
                Vector3 ind = new Vector3(s * 0.905f, 0.74f, z - 0.02f);
                m.Box(ind, new Vector3(0.09f, 0.22f, 0.07f), Quaternion.Euler(0f, s * 30f, 0f), MAmber, 0.5f);
            }
            // front plate bracket bolts, a dent in the grille frame (one slat pushed in)
            m.Box(new Vector3(0.22f, 0.692f, z + 0.024f), new Vector3(0.18f, 0.02f, 0.02f), Quaternion.Euler(-30f, 0f, 4f), MTrim, 0.4f);
        }

        static void TailLamps(VanMesh m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * 0.885f, z = ZR - 0.012f;
                m.Box(new Vector3(x, 0.86f, z + 0.006f), new Vector3(0.13f, 0.5f, 0.03f), Quaternion.identity, MTrim, 0.3f);
                m.Box(new Vector3(x, 1.03f, z - 0.004f), new Vector3(0.11f, 0.13f, 0.012f), Quaternion.identity, MAmber, 0.4f);
                m.Box(new Vector3(x, 0.84f, z - 0.004f), new Vector3(0.11f, 0.24f, 0.012f), Quaternion.identity, MTail, 0.4f);
                m.Box(new Vector3(x, 0.675f, z - 0.004f), new Vector3(0.11f, 0.08f, 0.012f), Quaternion.identity, MLens, 0.4f);
                if (s < 0)
                {
                    // the cracked lens patched with red tape (and the crack showing as a dark line)
                    m.Box(new Vector3(x + 0.005f, 0.86f, z - 0.0115f), new Vector3(0.12f, 0.035f, 0.002f), Quaternion.Euler(0f, 0f, 24f), MRedTape, 0.1f);
                    m.Box(new Vector3(x - 0.01f, 0.8f, z - 0.0118f), new Vector3(0.11f, 0.03f, 0.002f), Quaternion.Euler(0f, 0f, -14f), MRedTape, 0.1f);
                    m.Box(new Vector3(x + 0.02f, 0.93f, z - 0.011f), new Vector3(0.002f, 0.06f, 0.002f), Quaternion.Euler(0f, 0f, 30f), MInk, 0.1f);
                }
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
                float z0 = Mathf.Lerp(ZCowlF + 0.005f, ZF - 0.03f, k / (float)n), z1 = Mathf.Lerp(ZCowlF + 0.005f, ZF - 0.03f, (k + 1) / (float)n);
                L.Sample(z0, u, out var p0, out var n0);
                L.Sample(z1, u, out var p1, out var n1);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = new Vector3(p0.x * s, p0.y, p0.z), b = new Vector3(p1.x * s, p1.y, p1.z), na = new Vector3(n0.x * s, n0.y, n0.z);
                    Band(m, a, b, new Vector3(-s, 0f, 0f), na, 0.006f, 0.0008f, MSeam);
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
                var p = L.OnSide((z0 + z1) * 0.5f, 0.74f, RRk, RSh, out var n);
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

            // fuel flap on the left behind the rear arch
            var fp = L.OnSide(-2.12f, 0.98f, RRk, RSh, out var fnn);
            Vector3 fc = new Vector3(-fp.x - 0.002f, fp.y, fp.z);
            m.Cyl(fc, fc + new Vector3(-0.004f, 0f, 0f), 0.075f, MPaint, 16);
            m.Cyl(fc + new Vector3(-0.0042f, 0f, 0f), fc + new Vector3(-0.0045f, 0f, 0f), 0.077f, MSeam, 16, false);
            // mud flaps behind the rear wheels
            for (int s = -1; s <= 1; s += 2)
                m.Box(new Vector3(s * 0.86f, 0.2f, AxleR - ArchR - 0.03f), new Vector3(0.24f, 0.28f, 0.008f), Quaternion.Euler(4f, 0f, 0f), MTrim, 0.2f);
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
            m.Cyl(new Vector3(-0.8f, WheelR, AxleR), new Vector3(0.8f, WheelR, AxleR), 0.045f, MDark, 10);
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
                    var pa = L.OnSide((ZDoorR + ZDoorF) * 0.5f, 0.74f, RRk, RSh, out var na);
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
                var pa = L.OnSide((ZSlideR + ZSlideF) * 0.5f, 0.74f, RRk, RSh, out var na);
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
