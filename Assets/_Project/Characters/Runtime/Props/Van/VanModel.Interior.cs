using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Inside the minibus: a ribbed rubber floor, the dashboard (instrument hood with three round gauges, the radio
    /// with a cassette slot, heater sliders, vents, a glovebox, the dash-mounted gear stick), the steering column,
    /// three pedals, the handbrake, two front seats and three two-seat benches in fabric (the driver's seat mended
    /// with duct tape, a rear seat torn with the yellow foam showing), head rests, belts, the wheel tubs, a sagging
    /// headliner, the dome lamp, the rear-view mirror with a pine-tree air freshener, sun visors, grab handles and a
    /// little rubbish on the floor. Separate meshes: the steering wheel and the key with its key ring.
    /// </summary>
    public static partial class VanModel
    {
        static void AddInterior(VanLoft L, VanMesh m)
        {
            // floor (rubber), the front step up into the footwell, the toe board and the firewall
            m.BoxMinMax(new Vector3(-0.93f, YFloor - 0.03f, ZInR), new Vector3(0.93f, YFloor, ZDash), MFloor, 0.1f);
            m.BoxMinMax(new Vector3(-0.92f, YFloor, 1.42f), new Vector3(0.92f, YFloor + 0.06f, ZDash + 0.05f), MCarpet, 0.2f);
            m.Box(new Vector3(0f, YFloor + 0.2f, 1.5f), new Vector3(1.84f, 0.5f, 0.04f), Quaternion.Euler(-35f, 0f, 0f), MCarpet, 0.2f);
            Dashboard(m);
            for (int s = 0; s < SeatCount; s++) Seat(m, s);
            // wheel tubs over the rear wheels, carpeted
            for (int s = -1; s <= 1; s += 2)
                m.RoundSlab(new Vector3(s * 0.83f, (YFloor + 0.78f) * 0.5f, AxleR), new Vector3(0.24f, 0.78f - YFloor, 0.86f), Quaternion.identity, 0.08f, MCarpet, 3);
            Headliner(L, m);
            Mirror(m);
            Rubbish(m);
            // grab handles over the front doors and the sliding door
            foreach (var g in new[] { new Vector3(-0.86f, 1.83f - RoofDrop, 0.95f), new Vector3(0.86f, 1.83f - RoofDrop, 0.95f), new Vector3(0.86f, 1.8f - RoofDrop, -0.3f) })
            {
                float s = Mathf.Sign(g.x);
                m.Tube(new[] { g + new Vector3(0f, 0.04f, -0.11f), g + new Vector3(-s * 0.035f, -0.01f, -0.09f), g + new Vector3(-s * 0.04f, -0.02f, 0f),
                    g + new Vector3(-s * 0.035f, -0.01f, 0.09f), g + new Vector3(0f, 0.04f, 0.11f) }, 0.012f, MDash, 6);
            }
        }

        // ---------------------------------------------------------------- dashboard

        static void Dashboard(VanMesh m)
        {
            // main body: a long shelf under the windscreen, its face towards the cab
            m.Box(new Vector3(0f, 1.07f, 1.47f), new Vector3(1.86f, 0.26f, 0.3f), Quaternion.Euler(0f, 0f, 0f), MDash, 0.25f);
            m.Box(new Vector3(0f, 1.18f, 1.48f), new Vector3(1.84f, 0.04f, 0.34f), Quaternion.Euler(-8f, 0f, 0f), MDash, 0.3f);
            m.Box(new Vector3(0f, 0.84f, 1.5f), new Vector3(1.8f, 0.22f, 0.2f), Quaternion.identity, MDash, 0.25f);
            // instrument hood in front of the driver and the three gauges
            Vector3 g = new Vector3(-SeatX, 1.13f, 1.33f);
            m.RoundSlab(g + new Vector3(0f, 0.09f, 0.02f), new Vector3(0.46f, 0.05f, 0.22f), Quaternion.identity, 0.02f, MDash, 3);
            m.Box(g + new Vector3(0f, 0f, 0.1f), new Vector3(0.44f, 0.16f, 0.02f), Quaternion.Euler(-12f, 0f, 0f), MInk, 0.2f);
            m.DecalQuad(g + new Vector3(-0.2f, -0.07f, 0.085f), g + new Vector3(0.2f, -0.07f, 0.085f), g + new Vector3(0.2f, 0.07f, 0.115f), g + new Vector3(-0.2f, 0.07f, 0.115f), new Vector3(0f, 0.2f, -1f), MGauge, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            // radio (cassette) and heater sliders in the middle stack, vents at both ends and in the middle
            Vector3 r = new Vector3(0.02f, 1.02f, 1.315f);
            m.Box(r, new Vector3(0.19f, 0.055f, 0.02f), Quaternion.identity, MInk, 0.2f);
            m.Box(r + new Vector3(0f, 0.004f, -0.011f), new Vector3(0.11f, 0.012f, 0.004f), Quaternion.identity, MDark, 0.1f);
            for (int k = 0; k < 2; k++) m.Cyl(r + new Vector3(-0.075f + k * 0.15f, 0f, -0.01f), r + new Vector3(-0.075f + k * 0.15f, 0f, -0.025f), 0.011f, MChrome, 8);
            for (int k = 0; k < 3; k++) m.Box(new Vector3(-0.06f + k * 0.06f, 0.94f, 1.33f), new Vector3(0.012f, 0.03f, 0.02f), Quaternion.identity, MChrome, 0.4f);
            foreach (float x in new[] { -0.82f, -0.12f, 0.12f, 0.82f })
            {
                m.Box(new Vector3(x, 1.12f, 1.315f), new Vector3(0.11f, 0.06f, 0.02f), Quaternion.identity, MInk, 0.3f);
                for (int k = 0; k < 3; k++) m.Box(new Vector3(x, 1.1f + k * 0.02f, 1.305f), new Vector3(0.1f, 0.004f, 0.012f), Quaternion.Euler(-20f, 0f, 0f), MDash, 0.2f);
            }
            // glovebox, the gear stick on the dash, the steering column shroud, pedals, the handbrake
            m.Box(new Vector3(0.5f, 0.95f, 1.355f), new Vector3(0.42f, 0.18f, 0.01f), Quaternion.identity, MSeam, 0.1f);
            m.Box(new Vector3(0.5f, 0.95f, 1.35f), new Vector3(0.41f, 0.17f, 0.012f), Quaternion.identity, MDash, 0.3f);
            m.Box(new Vector3(0.6f, 1.02f, 1.34f), new Vector3(0.06f, 0.015f, 0.02f), Quaternion.identity, MChrome, 0.4f);
            Vector3 gb = new Vector3(-0.14f, 0.85f, 1.36f);
            m.Cyl(gb, gb + new Vector3(0.02f, 0.05f, -0.03f), 0.04f, MDark, 10, true, 0.03f);
            m.Cyl(gb + new Vector3(0.02f, 0.05f, -0.03f), gb + new Vector3(0.05f, 0.12f, -0.26f), 0.009f, MChrome, 6);
            m.Sphere(gb + new Vector3(0.05f, 0.13f, -0.27f), 0.028f, MWood, 14, 8);
            Vector3 col0 = WheelHub + new Vector3(0f, -0.07f, 0.11f), col1 = new Vector3(-SeatX, 0.99f, 1.45f);
            m.Cyl(col0, col1, 0.045f, MDash, 10, true, 0.06f);
            float[] px = { -0.58f, -0.44f, -0.32f };
            for (int k = 0; k < 3; k++)
            {
                Vector3 pd = new Vector3(px[k], YFloor + 0.12f, 1.38f);
                m.Cyl(pd + new Vector3(0f, 0.36f, 0.05f), pd, 0.009f, MDark, 6);
                m.Box(pd, new Vector3(k == 2 ? 0.05f : 0.07f, k == 2 ? 0.14f : 0.06f, 0.015f), Quaternion.Euler(-28f, 0f, 0f), MTrim, 0.4f);
            }
            Vector3 hb = new Vector3(-0.02f, YFloor + 0.2f, 0.72f);
            m.Box(hb + new Vector3(0f, -0.08f, 0f), new Vector3(0.06f, 0.08f, 0.14f), Quaternion.identity, MDark, 0.4f);
            m.Box(hb + new Vector3(0f, 0.02f, 0.08f), new Vector3(0.035f, 0.03f, 0.26f), Quaternion.Euler(-24f, 0f, 0f), MTrim, 0.5f);
            // a sticker of the patron of drivers on the dash, an old parking ticket under the wiper side
            m.Box(new Vector3(0.36f, 1.2f, 1.46f), new Vector3(0.06f, 0.003f, 0.08f), Quaternion.Euler(-8f, 15f, 0f), MAmber, 0.1f);
            m.Box(new Vector3(0.62f, 1.2f, 1.52f), new Vector3(0.12f, 0.003f, 0.09f), Quaternion.Euler(-8f, -10f, 0f), MPaper, 0.1f);
        }

        // ---------------------------------------------------------------- seats

        static void Seat(VanMesh m, int seat)
        {
            int row = seat / 2;
            bool left = seat % 2 == 0;
            Vector3 sp = SeatPoint(seat);
            float w = row == 0 ? 0.56f : 0.84f;
            float xc = row == 0 ? sp.x : (left ? -0.465f : 0.465f);
            float top = sp.y;
            // cushion and frame
            m.RoundSlab(new Vector3(xc, top - 0.065f, sp.z + 0.06f), new Vector3(0.5f, 0.13f, w), Quaternion.Euler(0f, 90f, 0f), 0.04f, MFabric, 3);
            // pleats down the cushion and a seat belt buckle at its inner side
            for (int k = -1; k <= 1; k += 2)
                m.Box(new Vector3(xc + k * w * 0.27f, top + 0.0012f, sp.z + 0.06f), new Vector3(0.006f, 0.002f, 0.42f), Quaternion.identity, MSeam, 0.1f);
            float bx = xc + (left ? w * 0.5f - 0.035f : -w * 0.5f + 0.035f);
            m.Box(new Vector3(bx, top + 0.02f, sp.z - 0.16f), new Vector3(0.022f, 0.05f, 0.03f), Quaternion.Euler(-20f, 0f, 0f), MInk, 0.4f);
            m.Box(new Vector3(bx, top + 0.046f, sp.z - 0.17f), new Vector3(0.012f, 0.006f, 0.016f), Quaternion.Euler(-20f, 0f, 0f), MRed, 0.3f);
            m.BoxMinMax(new Vector3(xc - w * 0.42f, YFloor, sp.z - 0.12f), new Vector3(xc + w * 0.42f, top - 0.13f, sp.z + 0.24f), MDark, 0.3f);
            // backrest, reclined, with its plastic back; head rest on two stems
            var rec = Quaternion.Euler(-12f, 0f, 0f);
            Vector3 bc = new Vector3(xc, top + 0.3f, sp.z - 0.2f);
            m.SetFrame(bc, rec);
            m.RoundSlab(Vector3.zero, new Vector3(w, 0.62f, 0.12f), Quaternion.identity, 0.05f, MFabric, 3);
            m.Box(new Vector3(0f, 0f, -0.064f), new Vector3(w - 0.04f, 0.58f, 0.01f), Quaternion.identity, MDash, 0.3f);
            for (int h = 0; h < (row == 0 ? 1 : 2); h++)
            {
                float hx = row == 0 ? 0f : (h == 0 ? -0.2f : 0.2f);
                for (int st = -1; st <= 1; st += 2) m.Cyl(new Vector3(hx + st * 0.07f, 0.3f, -0.02f), new Vector3(hx + st * 0.07f, 0.4f, -0.02f), 0.006f, MChrome, 6);
                m.RoundSlab(new Vector3(hx, 0.47f, -0.015f), new Vector3(0.28f, 0.17f, 0.09f), Quaternion.identity, 0.04f, MFabric, 3);
            }
            // pleats across the backrest, piping down the bolsters
            foreach (float py in new[] { -0.14f, 0.0f, 0.14f })
                m.Box(new Vector3(0f, py, 0.0612f), new Vector3(w - 0.14f, 0.005f, 0.002f), Quaternion.identity, MSeam, 0.1f);
            for (int k = -1; k <= 1; k += 2)
                m.Box(new Vector3(k * (w * 0.5f - 0.065f), 0f, 0.0612f), new Vector3(0.005f, 0.52f, 0.002f), Quaternion.identity, MSeam, 0.1f);
            if (row == 1 || row == 2)
            {
                // a chrome grab rail along the top of the bench back for the row behind
                float rx = w * 0.5f - 0.07f;
                m.Tube(new[] { new Vector3(-rx, 0.17f, -0.07f), new Vector3(-rx, 0.27f, -0.085f), new Vector3(-rx + 0.03f, 0.295f, -0.088f),
                    new Vector3(rx - 0.03f, 0.295f, -0.088f), new Vector3(rx, 0.27f, -0.085f), new Vector3(rx, 0.17f, -0.07f) }, 0.011f, MChrome, 8);
            }
            // belt from the shoulder down across the backrest
            m.Box(new Vector3(left ? -w * 0.4f : w * 0.4f, 0.12f, 0.064f), new Vector3(0.05f, 0.62f, 0.004f), Quaternion.Euler(0f, 0f, left ? -16f : 16f), MDark, 0.2f);
            if (seat == 0)
            {
                // the driver's seat mended with duct tape (two crossed strips on the side bolster)
                m.Box(new Vector3(-0.17f, -0.05f, 0.064f), new Vector3(0.05f, 0.24f, 0.006f), Quaternion.Euler(0f, 0f, 35f), MTape, 0.4f);
                m.Box(new Vector3(-0.17f, -0.05f, 0.065f), new Vector3(0.05f, 0.24f, 0.006f), Quaternion.Euler(0f, 0f, -35f), MTape, 0.4f);
            }
            if (seat == 7)
            {
                // a torn backrest: the yellow foam bulging out of the split fabric
                m.Box(new Vector3(0.12f, 0.08f, 0.062f), new Vector3(0.2f, 0.16f, 0.012f), Quaternion.Euler(0f, 0f, 12f), MFoam, 0.8f);
                m.Box(new Vector3(0.1f, 0.06f, 0.07f), new Vector3(0.13f, 0.1f, 0.02f), Quaternion.Euler(0f, 0f, 12f), MFoam, 0.9f);
            }
            m.ClearFrame();
            if (seat == 5)
            {
                // a split in the cushion too
                m.Box(new Vector3(xc + 0.1f, top + 0.003f, sp.z + 0.08f), new Vector3(0.18f, 0.012f, 0.1f), Quaternion.Euler(0f, 30f, 0f), MFoam, 0.8f);
            }
        }

        // ---------------------------------------------------------------- roof inside, mirror, rubbish

        static void Headliner(VanLoft L, VanMesh m)
        {
            // a sagging piece of headliner over rows three and four: a soft belly hanging off the roof bows
            const int nz = 10, nx = 8;
            float z0 = -2.1f, z1 = -0.9f, xh = 0.7f;
            float yTop = YRoof(-1.5f) - 0.065f;
            Vector3 P(int a, int b)
            {
                float u = a / (float)nz, v = b / (float)nx;
                float sag = Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) * 0.07f;
                return new Vector3(Mathf.Lerp(-xh, xh, v), yTop - sag, Mathf.Lerp(z0, z1, u));
            }
            for (int a = 0; a < nz; a++)
            for (int b = 0; b < nx; b++)
            {
                Vector3 p0 = P(a, b), p1 = P(a + 1, b), p2 = P(a + 1, b + 1), p3 = P(a, b + 1);
                m.FlatQuadAuto(p0, p1, p2, p3, Vector3.down, MHeadliner);
            }
            m.Sphere(new Vector3(0.68f, yTop - 0.005f, -1.2f), 0.008f, MChrome, 6, 4); // a drawing pin holding the edge
            // roof bows showing through: three faint ribs across the cabin
            foreach (float z in new[] { 0.2f, -0.6f, -2.25f })
                m.Box(new Vector3(0f, YRoof(z) - 0.068f, z), new Vector3(1.6f, 0.012f, 0.05f), Quaternion.identity, MHeadliner, 0.6f);
            // dome lamp housing
            m.RoundSlab(new Vector3(0f, YRoof(-0.45f) - 0.07f, -0.45f), new Vector3(0.22f, 0.025f, 0.12f), Quaternion.Euler(90f, 0f, 0f), 0.02f, MLens, 3);
            // sun visors
            for (int s = -1; s <= 1; s += 2)
                m.RoundSlab(new Vector3(s * 0.42f, YRoof(0.8f) - 0.08f, 0.8f), new Vector3(0.5f, 0.02f, 0.17f), Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 0f), 0.02f, MPanel, 3);
        }

        static void Mirror(VanMesh m)
        {
            Vector3 mp = new Vector3(0f, YRoof(0.9f) - 0.14f, 0.9f);
            m.Cyl(mp + new Vector3(0f, 0.11f, 0.03f), mp + new Vector3(0f, 0.02f, 0f), 0.008f, MDash, 6);
            m.RoundSlab(mp, new Vector3(0.24f, 0.07f, 0.03f), Quaternion.Euler(8f, 0f, 0f), 0.02f, MInk, 3);
            m.Box(mp + new Vector3(0f, 0f, -0.016f), new Vector3(0.22f, 0.055f, 0.002f), Quaternion.Euler(8f, 0f, 0f), MMirror, 0.1f);
        }

        static void Rubbish(VanMesh m)
        {
            // a crushed can by the front passenger's feet, a plastic bottle rolling at the back, a folded map
            m.Cyl(new Vector3(0.55f, YFloor + 0.035f, 1.15f), new Vector3(0.62f, YFloor + 0.03f, 1.2f), 0.033f, MChrome, 10, true, 0.025f);
            m.Box(new Vector3(-0.2f, YFloor + 0.012f, 0.3f), new Vector3(0.12f, 0.02f, 0.16f), Quaternion.Euler(4f, 30f, 8f), MAmber, 0.8f);   // a crushed crisp packet
            m.Cyl(new Vector3(-0.3f, YFloor + 0.04f, -2.25f), new Vector3(-0.05f, YFloor + 0.04f, -2.3f), 0.04f, MLens, 10);
            m.Cyl(new Vector3(-0.05f, YFloor + 0.04f, -2.3f), new Vector3(0.0f, YFloor + 0.04f, -2.31f), 0.014f, MAmber, 8);
            m.Box(new Vector3(0.62f, 1.215f, 1.4f), new Vector3(0.22f, 0.012f, 0.15f), Quaternion.Euler(-8f, 20f, 0f), MPaper, 0.2f);
            for (int k = 0; k < 3; k++) m.Box(new Vector3(0.62f, 1.222f, 1.4f) + Quaternion.Euler(-8f, 20f, 0f) * new Vector3(-0.07f + k * 0.07f, 0f, 0f), new Vector3(0.002f, 0.001f, 0.15f), Quaternion.Euler(-8f, 20f, 0f), MSeam, 0.1f);
        }

        /// <summary>The pine-tree air freshener on its string under the mirror (a separate node that swings).</summary>
        internal static Transform BuildFreshener(Transform body)
        {
            var pivot = Node("Freshener", body, body.gameObject.layer);
            pivot.localPosition = new Vector3(0.02f, YRoof(0.9f) - 0.17f, 0.885f);
            var m = new VanMesh(Slots);
            m.Cyl(Vector3.zero, new Vector3(0f, -0.1f, 0f), 0.0015f, MPlate, 4, false);
            // the tree: three stacked triangles of green card, flat, both faces
            Vector3 n = Vector3.forward;
            for (int k = 0; k < 3; k++)
            {
                float y = -0.1f - k * 0.025f, hw = 0.022f + k * 0.012f;
                m.TwoSided(new Vector3(0f, y, 0f), new Vector3(0f, y, 0f), new Vector3(hw, y - 0.035f, 0f), new Vector3(-hw, y - 0.035f, 0f), n, MFoam);
            }
            m.TwoSided(new Vector3(-0.006f, -0.185f, 0f), new Vector3(0.006f, -0.185f, 0f), new Vector3(0.006f, -0.2f, 0f), new Vector3(-0.006f, -0.2f, 0f), n, MFoam);
            var t = Node("Tree", pivot, body.gameObject.layer);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m.ToMesh("Van_Freshener");
            var r = t.gameObject.AddComponent<MeshRenderer>();
            var mats = (Material[])Materials.Clone();
            mats[MFoam] = new Material(Materials[MFoam]) { color = new Color(0.1f, 0.45f, 0.15f), name = "VanFreshener" };
            r.sharedMaterials = mats;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return pivot;
        }

        // ---------------------------------------------------------------- steering wheel, key

        /// <summary>Steering wheel in its own frame: rim in the local XY plane, the column along +Z (into the dash).</summary>
        static Mesh BuildSteeringWheel()
        {
            var m = new VanMesh(Slots);
            const int seg = 28;
            float R = WheelRim;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                m.Cyl(new Vector3(Mathf.Cos(a0) * R, Mathf.Sin(a0) * R, 0f), new Vector3(Mathf.Cos(a1) * R, Mathf.Sin(a1) * R, 0f), 0.017f, MTrim, 8, false);
            }
            // three spokes (left, right, down) and the hub with the horn pad
            foreach (float ang in new[] { 0f, 180f, 270f })
            {
                float a = ang * Mathf.Deg2Rad;
                m.Box(new Vector3(Mathf.Cos(a) * R * 0.55f, Mathf.Sin(a) * R * 0.55f, 0.02f), new Vector3(R * 0.9f, 0.045f, 0.018f),
                    Quaternion.Euler(0f, 0f, ang), MTrim, 0.5f);
            }
            m.RoundSlab(new Vector3(0f, 0f, 0.015f), new Vector3(0.13f, 0.1f, 0.05f), Quaternion.identity, 0.03f, MTrim, 3);
            m.Box(new Vector3(0f, 0f, -0.012f), new Vector3(0.05f, 0.025f, 0.004f), Quaternion.identity, MChrome, 0.3f);
            // the rim worn grey where the hands go
            foreach (float ang in new[] { 15f, 165f })
            {
                float a = ang * Mathf.Deg2Rad;
                m.Cyl(new Vector3(Mathf.Cos(a - 0.12f) * R, Mathf.Sin(a - 0.12f) * R, 0f), new Vector3(Mathf.Cos(a + 0.12f) * R, Mathf.Sin(a + 0.12f) * R, 0f), 0.0175f, MDash, 8, false);
            }
            // a spinner knob on the rim (lower right): chrome stem, red ball
            {
                float a = -40f * Mathf.Deg2Rad;
                Vector3 rp = new Vector3(Mathf.Cos(a) * R, Mathf.Sin(a) * R, 0f);
                m.Cyl(rp, rp + new Vector3(0f, 0f, -0.035f), 0.006f, MChrome, 8);
                m.Sphere(rp + new Vector3(0f, 0f, -0.045f), 0.016f, MRed, 12, 7);
            }
            return m.ToMesh("Van_SteeringWheel");
        }

        /// <summary>Key in its own frame: the blade along +Z into the lock, the head towards -Z; turns about Z.</summary>
        static Mesh BuildKey()
        {
            var m = new VanMesh(Slots);
            m.Cyl(new Vector3(0f, 0f, 0.012f), new Vector3(0f, 0f, -0.004f), 0.017f, MChrome, 12);      // lock barrel face
            m.Box(new Vector3(0f, 0f, -0.012f), new Vector3(0.006f, 0.014f, 0.02f), Quaternion.identity, MChrome, 0.3f);
            m.RoundSlab(new Vector3(0f, 0f, -0.036f), new Vector3(0.035f, 0.03f, 0.008f), Quaternion.Euler(0f, 90f, 0f), 0.01f, MInk, 3);
            // key ring with a second key and a little plastic fob hanging down
            m.Tube(new[] { new Vector3(0f, -0.01f, -0.05f), new Vector3(0f, -0.03f, -0.056f), new Vector3(0f, -0.045f, -0.05f), new Vector3(0f, -0.04f, -0.04f) }, 0.0018f, MChrome, 5);
            m.Box(new Vector3(0.002f, -0.07f, -0.046f), new Vector3(0.004f, 0.045f, 0.012f), Quaternion.Euler(0f, 0f, 8f), MChrome, 0.3f);
            m.RoundSlab(new Vector3(-0.004f, -0.08f, -0.058f), new Vector3(0.03f, 0.045f, 0.006f), Quaternion.Euler(0f, 90f, -10f), 0.01f, MAmber, 3);
            return m.ToMesh("Van_Key");
        }
    }
}
