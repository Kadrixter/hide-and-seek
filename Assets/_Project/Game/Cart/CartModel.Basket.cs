using UnityEngine;

namespace HideAndSeek.Game
{
    public static partial class CartModel
    {
        /// <summary>The wire basket: rim tubes, corner posts, a wire grid on the floor, both sides, the front and the gate.</summary>
        private static void BuildBasket(Transform body)
        {
            var m = new ProcMesh();
            m.At(Vector3.zero);
            const float w = 0.0034f;
            Grid(m, Brl, Brr, Bfr, Bfl, 0.05f, 0.05f, w);            // floor
            Grid(m, Brl, Bfl, Tfl, Trl, 0.045f, 0.095f, w);           // left side
            Grid(m, Brr, Bfr, Tfr, Trr, 0.045f, 0.095f, w);           // right side
            Grid(m, Bfl, Bfr, Tfr, Tfl, 0.045f, 0.095f, w);           // front
            // Back gate: hangs on the top rear rim, swings in when another cart is pushed into this one; a little inside.
            Vector3 gi = new(0f, 0f, 0.025f);
            Grid(m, Brl + gi + new Vector3(0.012f, 0.02f, 0f), Brr + gi + new Vector3(-0.012f, 0.02f, 0f),
                 Trr + gi + new Vector3(-0.015f, -0.03f, 0.01f), Trl + gi + new Vector3(0.015f, -0.03f, 0.01f), 0.045f, 0.095f, w);
            Frame(m, Brl + gi + new Vector3(0.012f, 0.02f, 0f), Brr + gi + new Vector3(-0.012f, 0.02f, 0f),
                  Trr + gi + new Vector3(-0.015f, -0.03f, 0.01f), Trl + gi + new Vector3(0.015f, -0.03f, 0.01f), 0.0055f);

            // Rim: a thick rolled tube round the top, thinner edges below.
            m.Tube(new[] { Trl, Trr, Tfr, Tfl, Trl }, 0.0095f, 8, false);
            m.Tube(new[] { Brl, Brr, Bfr, Bfl, Brl }, 0.0065f, 6, false);
            foreach (var (a, b) in new[] { (Brl, Trl), (Brr, Trr), (Bfl, Tfl), (Bfr, Tfr) })
                m.Tube(new[] { a, b }, 0.0075f, 6);
            // A second band half way up the sides (stiffener).
            Vector3 Mid(Vector3 bot, Vector3 top) => Vector3.Lerp(bot, top, 0.55f);
            m.Tube(new[] { Mid(Brl, Trl), Mid(Bfl, Tfl), Mid(Bfr, Tfr), Mid(Brr, Trr) }, 0.0055f, 6, false);
            // Gate hinge loops on the top rear rim.
            for (int s = -1; s <= 1; s += 2)
                m.At(new Vector3(s * 0.2f, RimY - 0.012f, -0.47f), Quaternion.Euler(0f, 0f, 90f)).Torus(0.013f, 0.004f, 10, 4);
            m.At(Vector3.zero);
            Piece(body, "Basket", m, Wire);
        }

        /// <summary>Wire grid on the quad a-b-c-d (a->b = u, a->d = v): wires along v every <paramref name="du"/> m and along u every <paramref name="dv"/> m.</summary>
        internal static void Grid(ProcMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float du, float dv, float r)
        {
            float lu = Mathf.Max(Vector3.Distance(a, b), Vector3.Distance(d, c));
            float lv = Mathf.Max(Vector3.Distance(a, d), Vector3.Distance(b, c));
            int nu = Mathf.Max(1, Mathf.RoundToInt(lu / du)), nv = Mathf.Max(1, Mathf.RoundToInt(lv / dv));
            for (int i = 1; i < nu; i++)
            {
                float f = i / (float)nu;
                m.Tube(new[] { Vector3.Lerp(a, b, f), Vector3.Lerp(d, c, f) }, r, 4, false);
            }
            for (int j = 1; j < nv; j++)
            {
                float f = j / (float)nv;
                m.Tube(new[] { Vector3.Lerp(a, d, f), Vector3.Lerp(b, c, f) }, r, 4, false);
            }
        }

        /// <summary>Closed tube round the quad a-b-c-d.</summary>
        internal static void Frame(ProcMesh m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, float r) =>
            m.Tube(new[] { a, b, c, d, a }, r, 6, false);

        /// <summary>
        /// One castor: a swivel (front pair turns round Y, rear pair fixed) with the top plate, kingpin and a pressed
        /// steel fork, and the wheel (grey rubber tyre on a steel hub) that spins round its local X.
        /// </summary>
        private static void BuildCastor(Transform root, CartParts parts, int i)
        {
            bool front = i < 2;
            var sw = Sub(root, i switch { 0 => "CastorFL", 1 => "CastorFR", 2 => "CastorRL", _ => "CastorRR" }, CastorPos[i]);
            parts.Swivel[i] = sw;
            float trail = front ? Trail : 0f;
            float axleY = WheelR - SwivelY; // axle height relative to the swivel point

            var steel = new ProcMesh();
            steel.Box(new Vector3(0f, 0.012f, 0f), new Vector3(0.06f, 0.008f, 0.06f));        // top plate under the rail
            steel.At(Vector3.zero).Lathe(new[] { new Vector2(0.001f, -0.012f), new Vector2(0.014f, -0.012f), new Vector2(0.014f, 0.006f), new Vector2(0.001f, 0.006f) }, 10); // swivel bearing
            for (int s = -1; s <= 1; s += 2)
            {
                // fork leg: from the bearing down and back to the axle
                steel.At(Vector3.zero).Tube(new[]
                {
                    new Vector3(s * 0.026f, -0.01f, 0f), new Vector3(s * 0.026f, axleY * 0.45f, -trail * 0.4f), new Vector3(s * 0.026f, axleY, -trail),
                }, 0.0045f, 5);
                steel.At(new Vector3(s * 0.026f, axleY, -trail), Quaternion.Euler(0f, 0f, 90f)).Lathe(new[] { new Vector2(0.001f, -0.004f), new Vector2(0.009f, -0.004f), new Vector2(0.009f, 0.004f), new Vector2(0.001f, 0.004f) }, 8); // axle nut
            }
            steel.At(Vector3.zero).Tube(new[] { new Vector3(-0.026f, -0.012f, 0f), new Vector3(0.026f, -0.012f, 0f) }, 0.006f, 6, false); // fork crown
            Piece(sw, "Fork", steel, Hub);

            var wheel = Sub(sw, "Wheel", new Vector3(0f, axleY, -trail));
            parts.Wheel[i] = wheel;
            var tyre = new ProcMesh();
            tyre.At(Vector3.zero, Quaternion.Euler(0f, 0f, 90f)).Lathe(new[]
            {
                new Vector2(0.03f, -WheelW * 0.5f), new Vector2(WheelR - 0.008f, -WheelW * 0.5f), new Vector2(WheelR, -WheelW * 0.3f),
                new Vector2(WheelR, WheelW * 0.3f), new Vector2(WheelR - 0.008f, WheelW * 0.5f), new Vector2(0.03f, WheelW * 0.5f),
            }, 16);
            Piece(wheel, "Tyre", tyre, Tyre);
            var hub = new ProcMesh();
            hub.At(Vector3.zero, Quaternion.Euler(0f, 0f, 90f)).Lathe(new[]
            {
                new Vector2(0.001f, -WheelW * 0.42f), new Vector2(0.03f, -WheelW * 0.42f), new Vector2(0.03f, WheelW * 0.42f), new Vector2(0.001f, WheelW * 0.42f),
            }, 12);
            // a spoke rib so the spin shows
            hub.At(Vector3.zero).Box(new Vector3(0f, 0f, 0f), new Vector3(WheelW * 1.1f, 0.052f, 0.012f));
            Piece(wheel, "Hub", hub, Grey);
        }
    }
}
