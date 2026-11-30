using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The school: the minibus comes along a cracked road south of the yard wall, pulls in along the wall and
    /// parks beside the barred gate (and stays there); the players pull the loose chain off and push the two leaves
    /// open into the yard. The gate (leaves, chain, padlock), the road and two lamps are built at runtime
    /// (<see cref="SchoolGateProp"/>); the map keeps only the posts and the collider in the opening.
    /// Plan: the gate at x 52..58 in the wall at y 76.0..76.4; outside = y &gt; 76.4 (world -z).
    /// </summary>
    public sealed class SchoolStage : ArrivalStage
    {
        readonly SchoolGateProp _gate;
        public override ArrivalMap Map => ArrivalMap.School;
        public override int GateStyle => 1;

        static Vector3 P(float x, float y, float h = 0f) => SchoolPlan.ToWorld(x, y, h);

        public static ArrivalStage Make() => new SchoolStage(SchoolGateProp.Ensure());

        SchoolStage(SchoolGateProp gate)
        {
            _gate = gate;
            // parked heading west along the wall, its nose just past the gate's east post, sliding door to the wall
            ParkPos = P(61.45f, 78.8f);
            ParkYaw = 270f;
            GateYaw = 0f;
            GateCenter = P(55f, 76.2f, 1.2f);
            var raw = new List<Vector3> { P(140f, 86f), P(100f, 86f), P(84f, 85.4f), P(73f, 82.6f), P(66.5f, 79.4f), ParkPos };
            Path = Smooth(raw);
        }

        public override void SetGate(float open) => _gate.SetOpen(open);

        static float SlotX(int i, int n) => n <= 1 ? 55f : Mathf.Lerp(52.85f, 57.15f, i / (float)(n - 1));

        public override Vector3 Slot(int i, int n) => P(SlotX(i, n), 76.95f);

        public override bool Grip(int i, int n, int hand, float open, out Vector3 at)
        {
            float x = SlotX(i, n) + (hand == 0 ? 0.17f : -0.17f);
            at = _gate.LeafPoint(x, 1.22f, open);
            return open < 0.42f && Vector3.Distance(at, Slot(i, n) + Vector3.up * 1.2f) < 0.85f;
        }

        public override void Shot(int shot, float k, Vector3 van, out Vector3 pos, out Vector3 look, out float fov)
        {
            switch (shot)
            {
                case 0: // across the road, low: it comes from the east with its headlamps on, the dark school beyond
                    pos = Vector3.Lerp(P(92f, 93.5f, 1.0f), P(90f, 93.2f, 1.1f), k);
                    look = van + Vector3.up * 0.9f;
                    fov = 42f;
                    break;
                case 1: // by the gate along the wall: it pulls in towards us and stops beside the gate
                    pos = Vector3.Lerp(P(49.2f, 78.4f, 1.15f), P(49.4f, 78.6f, 1.15f), k);
                    look = van + Vector3.up * 1.0f;
                    fov = 46f;
                    break;
                default: // behind on its left: the doors open, the barred gate in the lamp light beyond
                    pos = Vector3.Lerp(P(66.5f, 84.5f, 1.5f), P(66f, 84.2f, 1.5f), k);
                    look = P(56.5f, 77.6f, 1.1f);
                    fov = 44f;
                    break;
            }
        }

        public override void Begin() => _gate.SetOpen(0f);
    }

    /// <summary>
    /// The school's yard gate at runtime: two leaves of bars in welded frames hinged on the posts (they swing into
    /// the yard), a rusty chain looped round the middle stiles with an open padlock (it drops off when the players
    /// pull it), a cracked road with a gravel apron outside, and two street lamps.
    /// </summary>
    public sealed class SchoolGateProp : MonoBehaviour
    {
        static SchoolGateProp _inst;
        Transform _left, _right, _chain;
        float _open = -1f;
        Vector3 _chainHome;

        const float LeafW = 2.92f, Bottom = 0.12f, Top = 2.58f;
        static readonly Vector3 HingeL = SchoolPlan.ToWorld(52.05f, 76.2f, 0f), HingeR = SchoolPlan.ToWorld(57.95f, 76.2f, 0f);

        public static SchoolGateProp Ensure()
        {
            if (_inst != null) return _inst;
            _inst = new GameObject("SchoolGate").AddComponent<SchoolGateProp>();
            _inst.Build();
            return _inst;
        }

        void OnDestroy() { if (_inst == this) _inst = null; }

        Material _rail, _rust, _asphalt, _gravel, _dark, _lamp;

        void Build()
        {
            _rail = CineKit.Mat("GateRail", new Color(0.2f, 0.21f, 0.22f), 0.45f, 0.35f);
            _rust = CineKit.Mat("GateRust", new Color(0.33f, 0.14f, 0.06f), 0.25f, 0.1f);
            _asphalt = CineKit.Mat("SchoolRoad", new Color(0.07f, 0.07f, 0.075f), 0f, 0.6f);
            _gravel = CineKit.Mat("SchoolGravel", new Color(0.24f, 0.22f, 0.19f), 0f, 0.1f);
            _dark = CineKit.Mat("SchoolLampPole", new Color(0.09f, 0.09f, 0.1f), 0.5f, 0.4f);
            _lamp = CineKit.Glow("SchoolLampHead", new Color(1f, 0.72f, 0.4f), 3f);
            // hinge axes in world (yaw 0: +x along the wall, +z = into the yard)
            _left = CineKit.Node("LeafL", transform, HingeL);
            Leaf(_left, 1f);
            _right = CineKit.Node("LeafR", transform, HingeR);
            Leaf(_right, -1f);
            // the chain round the middle stiles and an open padlock hanging off it
            _chainHome = SchoolPlan.ToWorld(55f, 76.15f, 1.2f);
            _chain = CineKit.Node("Chain", transform, _chainHome);
            for (int k = 0; k < 14; k++)
            {
                float a = k / 14f * Mathf.PI * 2f;
                var link = CineKit.Box("Link", _chain, new Vector3(Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.05f - 0.02f * Mathf.Abs(Mathf.Cos(a)), Mathf.Sin(a) * 0.05f),
                    new Vector3(0.035f, 0.016f, 0.012f), _rust, 0.004f, Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg + (k % 2) * 90f));
                link.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            CineKit.Box("Padlock", _chain, new Vector3(0.02f, -0.14f, -0.06f), new Vector3(0.05f, 0.06f, 0.022f), _rail, 0.006f);
            CineKit.Cyl("Shackle", _chain, new Vector3(0.02f, -0.095f, -0.06f), 0.03f, 0.008f, 2, _rail);
            // the road outside: cracked asphalt along plan y 83.5..88.5 and a gravel apron up to the gate
            var road = CineKit.BoxMinMax("Road", transform, SchoolPlan.ToWorld(-30f, 88.5f, -0.035f), SchoolPlan.ToWorld(150f, 83.5f, 0.012f), _asphalt, 0.002f);
            road.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var apron = CineKit.BoxMinMax("Apron", transform, SchoolPlan.ToWorld(46f, 83.5f, -0.035f), SchoolPlan.ToWorld(70f, 76.5f, 0.008f), _gravel, 0.002f);
            apron.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Lamp(SchoolPlan.ToWorld(49.2f, 77.2f, 0f), 180f);
            Lamp(SchoolPlan.ToWorld(92f, 83.2f, 0f), 180f);
            SetOpen(0f);
        }

        void Leaf(Transform hinge, float dir)
        {
            // local: +x along the leaf away from the hinge (dir flips the right leaf), y up, bars between the rails
            var t = CineKit.Node("Frame", hinge, Vector3.zero, Quaternion.Euler(0f, dir > 0f ? 0f : 180f, 0f));
            CineKit.BoxMinMax("RailLow", t, new Vector3(0f, Bottom, -0.03f), new Vector3(LeafW, Bottom + 0.08f, 0.03f), _rail);
            CineKit.BoxMinMax("RailHigh", t, new Vector3(0f, Top - 0.08f, -0.03f), new Vector3(LeafW, Top, 0.03f), _rail);
            CineKit.BoxMinMax("StileHinge", t, new Vector3(0f, Bottom, -0.03f), new Vector3(0.07f, Top, 0.03f), _rail);
            CineKit.BoxMinMax("StileFree", t, new Vector3(LeafW - 0.07f, Bottom, -0.03f), new Vector3(LeafW, Top, 0.03f), _rail);
            CineKit.Box("Brace", t, new Vector3(LeafW * 0.5f, (Bottom + Top) * 0.5f, 0f), new Vector3(3.6f, 0.05f, 0.04f), _rail, 0.006f, Quaternion.Euler(0f, 0f, 38f));
            for (float x = 0.2f; x < LeafW - 0.1f; x += 0.15f)
                CineKit.Cyl("Bar", t, new Vector3(x, (Bottom + Top) * 0.5f, 0f), 0.024f, Top - Bottom - 0.12f, 1, _rail);
            // rust bleeding down from the welds, two hinge knuckles on the post
            for (int k = 0; k < 4; k++) CineKit.Box("RustRun", t, new Vector3(0.4f + k * 0.7f, Bottom + 0.3f, 0.032f), new Vector3(0.05f, 0.5f, 0.004f), _rust, 0.001f);
            foreach (float y in new[] { 0.5f, 2.2f }) CineKit.Cyl("Knuckle", t, new Vector3(-0.02f, y, 0f), 0.06f, 0.14f, 1, _rust);
        }

        void Lamp(Vector3 foot, float yaw)
        {
            var t = CineKit.Node("Lamp", transform, foot, Quaternion.Euler(0f, yaw, 0f));
            CineKit.Cyl("Pole", t, new Vector3(0f, 2.6f, 0f), 0.12f, 5.2f, 1, _dark);
            CineKit.Box("Arm", t, new Vector3(0f, 5.15f, 0.55f), new Vector3(0.08f, 0.08f, 1.2f), _dark, 0.01f);
            CineKit.Box("Head", t, new Vector3(0f, 5.05f, 1.1f), new Vector3(0.36f, 0.12f, 0.5f), _lamp, 0.03f);
            var l = CineKit.Node("Light", t, new Vector3(0f, 4.9f, 1.1f), Quaternion.Euler(88f, 0f, 0f)).gameObject.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 115f;
            l.range = 18f;
            l.intensity = 3.2f;
            l.color = new Color(1f, 0.68f, 0.36f);
            l.shadows = LightShadows.Soft;
        }

        /// <summary>0 shut (chained) .. 1 both leaves swung into the yard; the chain drops off as soon as it moves.</summary>
        public void SetOpen(float f)
        {
            f = Mathf.Clamp01(f);
            if (Mathf.Approximately(f, _open)) return;
            _open = f;
            float a = 82f * f;
            _left.rotation = Quaternion.Euler(0f, -a, 0f);
            _right.rotation = Quaternion.Euler(0f, a, 0f);
            // the chain: on the stiles while shut, then lying on the ground in front of the gate
            bool off = f > 0.001f;
            _chain.position = off ? _chainHome + new Vector3(0.25f, -1.15f, -0.45f) : _chainHome;
            _chain.rotation = off ? Quaternion.Euler(90f, 20f, 0f) : Quaternion.identity;
        }

        /// <summary>World point on a leaf at plan x (where a hand pushes it), at height y, with the gate at <paramref name="open"/>.</summary>
        public Vector3 LeafPoint(float planX, float y, float open)
        {
            bool left = planX < 55f;
            float d = left ? planX - 52.05f : 57.95f - planX;
            float a = 82f * Mathf.Clamp01(open) * Mathf.Deg2Rad;
            Vector3 hinge = left ? HingeL : HingeR;
            Vector3 along = left ? new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) : new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a));
            return hinge + along * d + Vector3.up * y + Vector3.back * 0.04f;
        }
    }
}
