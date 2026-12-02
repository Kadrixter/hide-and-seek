using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>The moving parts of a built shopping cart (<see cref="CartModel.Build"/>).</summary>
    public sealed class CartParts
    {
        /// <summary>Everything above the castors (frame, basket, handle): tilts with the floor and rattles.</summary>
        public Transform Body;
        /// <summary>Castor swivels: [0] front left, [1] front right (turn round Y), [2] rear left, [3] rear right (fixed).</summary>
        public readonly Transform[] Swivel = new Transform[4];
        /// <summary>Castor wheels (spin round their local X), children of <see cref="Swivel"/>.</summary>
        public readonly Transform[] Wheel = new Transform[4];
        /// <summary>Seat point the rider's pose hangs on: on the basket floor, +Z = the front of the cart.</summary>
        public Transform Seat;
        /// <summary>Middle of the handle grip (the pusher's hands hold it at +-<see cref="CartModel.GripHalf"/> along X).</summary>
        public Transform Handle;
    }

    /// <summary>
    /// Old supermarket wire shopping cart (2.12, replaces the baked map prop): galvanised wire basket (rim tubes and a
    /// real wire grid on every side, the floor and the swinging back gate), a red plastic fold-down child seat on the
    /// gate, plastic corner bumpers and a front plate, the chassis with a lower wire tray, the rear uprights that run up
    /// into the handle with its red grip and a coin lock, and four castors (rubber wheels on pressed-steel forks; the
    /// front pair swivels). A little bigger than a real one, so a 1.8 m blocky player can sit in the basket with the legs
    /// hanging over the front and the arms over the sides.
    /// Cart space: origin on the floor between the castors, +Z = the front, the handle at -Z.
    /// </summary>
    public static partial class CartModel
    {
        public const float WheelR = 0.065f, WheelW = 0.032f;
        /// <summary>Castor swivel points (top plate) and the axle trail behind the swivel pin.</summary>
        public const float SwivelY = 0.175f, Trail = 0.045f;
        public static readonly Vector3[] CastorPos =
        {
            new(-0.2f, SwivelY, 0.34f), new(0.2f, SwivelY, 0.34f), new(-0.235f, SwivelY, -0.33f), new(0.235f, SwivelY, -0.33f),
        };

        // Basket corners (bottom / top, rear / front, left / right).
        public const float FloorY = 0.55f, RimY = 0.93f;
        public static readonly Vector3 Brl = new(-0.25f, FloorY, -0.42f), Brr = new(0.25f, FloorY, -0.42f);
        public static readonly Vector3 Bfl = new(-0.21f, FloorY, 0.42f), Bfr = new(0.21f, FloorY, 0.42f);
        public static readonly Vector3 Trl = new(-0.3f, RimY, -0.48f), Trr = new(0.3f, RimY, -0.48f);
        public static readonly Vector3 Tfl = new(-0.26f, RimY, 0.5f), Tfr = new(0.26f, RimY, 0.5f);

        /// <summary>Handle grip: centre and half length (cart space).</summary>
        public static readonly Vector3 HandlePos = new(0f, 1.02f, -0.62f);
        public const float GripHalf = 0.17f;
        /// <summary>Rider's seat point: on the basket floor, a little behind the middle.</summary>
        public static readonly Vector3 SeatPos = new(0f, FloorY, 0f);

        /// <summary>Collision box of the whole cart (cart space): basket, frame and handle.</summary>
        public static readonly Vector3 BoxCenter = new(0f, 0.6f, -0.06f), BoxSize = new(0.62f, 0.86f, 1.14f);

        private static Material _wire, _red, _grey, _tyre, _hub, _yellow, _white;

        private static Material Mat(ref Material m, string n, Color c, float gloss, float metal = 0f)
        {
            if (m != null) return m;
            m = new Material(Shader.Find("Standard")) { name = n, color = c };
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        /// <summary>Galvanised wire, a bit dull and dirty after years in the garage.</summary>
        internal static Material Wire => Mat(ref _wire, "CartWire", new Color(0.6f, 0.61f, 0.6f), 0.5f, 0.75f);
        internal static Material Red => Mat(ref _red, "CartRed", new Color(0.66f, 0.07f, 0.05f), 0.45f);
        internal static Material Grey => Mat(ref _grey, "CartGrey", new Color(0.26f, 0.27f, 0.29f), 0.35f);
        internal static Material Tyre => Mat(ref _tyre, "CartTyre", new Color(0.07f, 0.07f, 0.075f), 0.2f);
        internal static Material Hub => Mat(ref _hub, "CartHub", new Color(0.5f, 0.5f, 0.52f), 0.55f, 0.6f);
        internal static Material Yellow => Mat(ref _yellow, "CartYellow", new Color(0.85f, 0.68f, 0.1f), 0.5f);
        internal static Material White => Mat(ref _white, "CartWhite", new Color(0.82f, 0.82f, 0.78f), 0.3f);

        /// <summary>Builds the cart under <paramref name="root"/> (cart space = root space).</summary>
        public static CartParts Build(Transform root)
        {
            var parts = new CartParts();
            var body = Sub(root, "Body", Vector3.zero);
            parts.Body = body;
            BuildBasket(body);
            BuildFrame(body);
            BuildPlastic(body);
            for (int i = 0; i < 4; i++) BuildCastor(root, parts, i);
            parts.Seat = Sub(body, "SeatPoint", SeatPos);
            parts.Handle = Sub(body, "HandlePoint", HandlePos);
            return parts;
        }

        internal static Transform Sub(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        internal static void Piece(Transform parent, string name, ProcMesh m, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m.ToMesh("Cart" + name);
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        /// <summary>Frame: chassis rails, the lower wire tray, front legs, rear uprights running up into the handle.</summary>
        private static void BuildFrame(Transform body)
        {
            var m = new ProcMesh();
            m.At(Vector3.zero);
            const float r = 0.011f, y = 0.2f;
            for (int s = -1; s <= 1; s += 2)
            {
                // chassis rail, narrower at the front
                m.Tube(new[] { new Vector3(s * 0.235f, y, -0.42f), new Vector3(s * 0.2f, y, 0.4f) }, r, 7);
                // rear upright: rail -> basket rear corner -> handle, with a soft bend
                m.Tube(new[]
                {
                    new Vector3(s * 0.235f, y, -0.4f), new Vector3(s * 0.26f, 0.5f, -0.45f), new Vector3(s * 0.295f, RimY - 0.02f, -0.5f),
                    new Vector3(s * 0.295f, 0.99f, -0.56f), new Vector3(s * 0.27f, HandlePos.y, HandlePos.z),
                }, r, 7);
                // front leg up to the basket floor
                m.Tube(new[] { new Vector3(s * 0.2f, y, 0.38f), new Vector3(s * 0.205f, FloorY - 0.01f, 0.42f) }, r * 0.85f, 6);
                // diagonal brace rail -> basket floor
                m.Tube(new[] { new Vector3(s * 0.225f, y, -0.1f), new Vector3(s * 0.235f, FloorY - 0.01f, -0.3f) }, r * 0.7f, 6);
            }
            m.Tube(new[] { new Vector3(-0.2f, y, 0.4f), new Vector3(0.2f, y, 0.4f) }, r, 7);
            m.Tube(new[] { new Vector3(-0.235f, y, -0.42f), new Vector3(0.235f, y, -0.42f) }, r, 7);
            // handle bar inside the grip (ends show past the plastic)
            m.Tube(new[] { new Vector3(-0.27f, HandlePos.y, HandlePos.z), new Vector3(0.27f, HandlePos.y, HandlePos.z) }, 0.01f, 7);
            // lower tray: a wire grid between the rails
            const float ty = y + 0.03f;
            Vector3 a = new(-0.215f, ty, -0.34f), b = new(0.215f, ty, -0.34f), c = new(0.19f, ty, 0.33f), d = new(-0.19f, ty, 0.33f);
            Grid(m, a, b, c, d, 0.055f, 0.06f, 0.0032f);
            Frame(m, a, b, c, d, 0.006f);
            Piece(body, "Frame", m, Wire);
        }

        /// <summary>Red plastic: handle grip and coin lock, the child seat on the gate, corner bumpers, the front plate.</summary>
        private static void BuildPlastic(Transform body)
        {
            var red = new ProcMesh();
            // handle grip with flared ends
            red.At(HandlePos, Quaternion.Euler(0f, 0f, 90f)).Lathe(new[]
            {
                new Vector2(0.001f, -0.25f), new Vector2(0.021f, -0.25f), new Vector2(0.019f, -0.235f),
                new Vector2(0.017f, -0.2f), new Vector2(0.017f, 0.2f), new Vector2(0.019f, 0.235f), new Vector2(0.021f, 0.25f), new Vector2(0.001f, 0.25f),
            }, 12);
            // coin lock box on the left of the handle
            red.At(HandlePos + new Vector3(-0.2f, -0.035f, 0.035f)).RoundBox(new Vector3(0.075f, 0.06f, 0.065f), 0.01f, 2);
            // child seat folded up against the back gate (the gate hangs inside the rear of the basket)
            red.At(new Vector3(0f, 0.8f, -0.43f), Quaternion.Euler(-8f, 0f, 0f)).RoundBox(new Vector3(0.36f, 0.2f, 0.018f), 0.008f, 2);
            red.At(new Vector3(0f, 0.905f, -0.455f), Quaternion.Euler(-8f, 0f, 0f)).RoundBox(new Vector3(0.4f, 0.035f, 0.03f), 0.01f, 2);
            // corner bumpers at the front top and bottom
            foreach (var p in new[] { Tfl, Tfr })
                red.At(p + new Vector3(0f, -0.02f, 0.005f)).RoundBox(new Vector3(0.06f, 0.075f, 0.05f), 0.015f, 3);
            foreach (var p in new[] { Bfl, Bfr })
                red.At(p + new Vector3(0f, 0.015f, 0.01f)).RoundBox(new Vector3(0.05f, 0.05f, 0.045f), 0.012f, 3);
            // front plate (the shop's logo once)
            Vector3 fc = (Tfl + Tfr + Bfl + Bfr) * 0.25f + new Vector3(0f, 0.05f, 0.012f);
            float lean = Mathf.Atan2(Tfl.z - Bfl.z, Tfl.y - Bfl.y) * Mathf.Rad2Deg;
            red.At(fc, Quaternion.Euler(lean, 0f, 0f)).RoundBox(new Vector3(0.24f, 0.11f, 0.012f), 0.005f, 2);
            Piece(body, "Plastic", red, Red);

            var misc = new ProcMesh();
            // coin slot and the chain key hanging from the lock
            misc.At(HandlePos + new Vector3(-0.2f, -0.004f, 0.07f)).Box(Vector3.zero, new Vector3(0.03f, 0.012f, 0.004f));
            misc.At(Vector3.zero).Tube(new[]
            {
                HandlePos + new Vector3(-0.2f, -0.065f, 0.035f), HandlePos + new Vector3(-0.2f, -0.12f, 0.02f), HandlePos + new Vector3(-0.19f, -0.16f, 0.0f),
            }, 0.004f, 5);
            Piece(body, "LockSlot", misc, Yellow);

            var white = new ProcMesh();
            white.At(fc + Quaternion.Euler(lean, 0f, 0f) * new Vector3(0f, 0f, 0.007f), Quaternion.Euler(lean, 0f, 0f)).Box(Vector3.zero, new Vector3(0.18f, 0.05f, 0.004f));
            Piece(body, "PlateLabel", white, White);
        }
    }
}
