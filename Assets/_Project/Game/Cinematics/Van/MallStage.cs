using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The mall: the minibus comes along the service road south of the building and parks along the facade beside
    /// the street entrance (cut into the south wall, MallPlan.Entrance*); the players walk up onto the landing and
    /// push the two glass doors open. The doors, the landing, the lit sign and the lamps are built at runtime
    /// (<see cref="MallEntranceProp"/>). Outside, the ground is 0.3 m below the mall floor.
    /// </summary>
    public sealed class MallStage : ArrivalStage
    {
        readonly MallEntranceProp _doors;
        public override ArrivalMap Map => ArrivalMap.Mall;
        public override int GateStyle => 1;
        public const float Ground = -0.3f;

        static Vector3 P(float x, float y, float h = 0f) => MallPlan.ToWorld(x, y, h);

        public static ArrivalStage Make() => new MallStage(MallEntranceProp.Ensure());

        MallStage(MallEntranceProp doors)
        {
            _doors = doors;
            ParkPos = P(93.6f, 93.8f, Ground);
            ParkYaw = 270f;
            GateYaw = 0f;
            GateCenter = P(84f, 90f, 1.3f);
            var raw = new List<Vector3> { P(175f, 98f, Ground), P(130f, 98f, Ground), P(114f, 97.6f, Ground), P(104f, 95.6f, Ground), P(98f, 94.1f, Ground), ParkPos };
            Path = Smooth(raw);
        }

        public override void SetGate(float open) => _doors.SetOpen(open);

        static float SlotX(int i, int n) => n <= 1 ? 84f : Mathf.Lerp(81.85f, 86.15f, i / (float)(n - 1));

        public override Vector3 Slot(int i, int n) => P(SlotX(i, n), 90.75f, 0f);

        public override bool Grip(int i, int n, int hand, float open, out Vector3 at)
        {
            float x = SlotX(i, n) + (hand == 0 ? 0.16f : -0.16f);
            at = _doors.LeafPoint(x, 1.05f, open);
            return open < 0.45f && Vector3.Distance(at, Slot(i, n) + Vector3.up * 1.1f) < 0.85f;
        }

        public override void Shot(int shot, float k, Vector3 van, out Vector3 pos, out Vector3 look, out float fov)
        {
            switch (shot)
            {
                case 0:
                    pos = Vector3.Lerp(P(122f, 106f, Ground + 1.0f), P(120f, 105.6f, Ground + 1.1f), k);
                    look = van + Vector3.up * 0.9f;
                    fov = 42f;
                    break;
                case 1:
                    pos = Vector3.Lerp(P(78.8f, 92.6f, 1.2f), P(79f, 92.8f, 1.2f), k);
                    look = van + Vector3.up * 1.0f;
                    fov = 46f;
                    break;
                default:
                    pos = Vector3.Lerp(P(99.5f, 100f, Ground + 1.5f), P(99f, 99.6f, Ground + 1.5f), k);
                    look = P(86f, 91.2f, 1.0f);
                    fov = 44f;
                    break;
            }
        }

        public override void Begin() => _doors.SetOpen(0f);
    }

    /// <summary>
    /// The mall's street entrance at runtime: a steel frame with two tall glass doors (push bars, they swing in),
    /// a concrete landing with a step down to the road, a lit "GALERIA" sign over the doors and two lamps.
    /// </summary>
    public sealed class MallEntranceProp : MonoBehaviour
    {
        static MallEntranceProp _inst;
        Transform _left, _right;
        float _open = -1f;
        static readonly Vector3 HingeL = MallPlan.ToWorld(MallPlan.EntranceX0, 90f, 0f), HingeR = MallPlan.ToWorld(MallPlan.EntranceX1, 90f, 0f);
        const float LeafW = (MallPlan.EntranceX1 - MallPlan.EntranceX0) * 0.5f;

        public static MallEntranceProp Ensure()
        {
            if (_inst != null) return _inst;
            _inst = new GameObject("MallEntrance").AddComponent<MallEntranceProp>();
            _inst.Build();
            return _inst;
        }

        void OnDestroy() { if (_inst == this) _inst = null; }

        Material _steel, _glass, _concrete, _road, _sign, _dark, _lamp;

        void Build()
        {
            _steel = CineKit.Mat("MallDoorSteel", new Color(0.32f, 0.33f, 0.35f), 0.55f, 0.6f);
            var gs = Shader.Find("Hns/Glass");
            _glass = gs != null ? new Material(gs) { name = "MallDoorGlass" } : CineKit.Mat("MallDoorGlass", new Color(0.2f, 0.25f, 0.27f), 0.9f, 0.3f);
            _concrete = CineKit.Mat("MallLanding", new Color(0.36f, 0.36f, 0.35f), 0.1f, 0f);
            _road = CineKit.Mat("MallRoad", new Color(0.07f, 0.07f, 0.075f), 0f, 0.55f);
            _sign = CineKit.Glow("MallSign", new Color(0.55f, 0.9f, 1f), 3f);
            _dark = CineKit.Mat("MallLampPole", new Color(0.09f, 0.09f, 0.1f), 0.5f, 0.4f);
            _lamp = CineKit.Glow("MallLampHead", new Color(0.85f, 0.92f, 1f), 3f);
            float x0 = MallPlan.EntranceX0, x1 = MallPlan.EntranceX1, h = MallPlan.EntranceH;
            // frame round the opening, the landing and the road
            CineKit.BoxMinMax("FrameTop", transform, MallPlan.ToWorld(x0 - 0.12f, 89.9f, h - 0.02f), MallPlan.ToWorld(x1 + 0.12f, 90.3f, h + 0.14f), _steel);
            CineKit.BoxMinMax("FrameL", transform, MallPlan.ToWorld(x0 - 0.14f, 89.9f, 0f), MallPlan.ToWorld(x0 - 0.01f, 90.3f, h), _steel);
            CineKit.BoxMinMax("FrameR", transform, MallPlan.ToWorld(x1 + 0.01f, 89.9f, 0f), MallPlan.ToWorld(x1 + 0.14f, 90.3f, h), _steel);
            CineKit.BoxMinMax("Landing", transform, MallPlan.ToWorld(x0 - 3f, 93f, MallStage.Ground), MallPlan.ToWorld(x1 + 3f, 90.05f, 0f), _concrete, 0.01f);
            var road = CineKit.BoxMinMax("Road", transform, MallPlan.ToWorld(-40f, 101f, MallStage.Ground - 0.03f), MallPlan.ToWorld(190f, 93f, MallStage.Ground + 0.01f), _road, 0.002f);
            road.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _left = CineKit.Node("DoorL", transform, HingeL);
            Leaf(_left, 1f);
            _right = CineKit.Node("DoorR", transform, HingeR);
            Leaf(_right, -1f);
            Sign("GALERIA", MallPlan.ToWorld((x0 + x1) * 0.5f, 90.35f, h + 0.75f));
            Lamp(MallPlan.ToWorld(x0 - 2.6f, 92.6f, MallStage.Ground));
            Lamp(MallPlan.ToWorld(x1 + 9f, 92.6f, MallStage.Ground));
            SetOpen(0f);
        }

        void Leaf(Transform hinge, float dir)
        {
            float h = MallPlan.EntranceH - 0.04f;
            var t = CineKit.Node("Leaf", hinge, Vector3.zero, Quaternion.Euler(0f, dir > 0f ? 0f : 180f, 0f));
            CineKit.BoxMinMax("Stile0", t, new Vector3(0f, 0.02f, -0.03f), new Vector3(0.07f, h, 0.03f), _steel);
            CineKit.BoxMinMax("Stile1", t, new Vector3(LeafW - 0.07f, 0.02f, -0.03f), new Vector3(LeafW, h, 0.03f), _steel);
            CineKit.BoxMinMax("RailLow", t, new Vector3(0f, 0.02f, -0.03f), new Vector3(LeafW, 0.22f, 0.03f), _steel);
            CineKit.BoxMinMax("RailTop", t, new Vector3(0f, h - 0.08f, -0.03f), new Vector3(LeafW, h, 0.03f), _steel);
            var g = CineKit.Quad("Glass", t, new Vector3(LeafW * 0.5f, (h + 0.22f) * 0.5f, 0f), new Vector2(LeafW - 0.14f, h - 0.3f), _glass, Quaternion.Euler(0f, 180f, 0f));
            CineKit.Quad("GlassIn", t, new Vector3(LeafW * 0.5f, (h + 0.22f) * 0.5f, 0f), new Vector2(LeafW - 0.14f, h - 0.3f), _glass);
            // push bar on the street side and the "PCHAJ" sticker plate
            CineKit.Cyl("PushBar", t, new Vector3(LeafW * 0.55f, 1.05f, -0.07f), 0.035f, LeafW * 0.7f, 0, _steel);
            foreach (float x in new[] { LeafW * 0.22f, LeafW * 0.88f }) CineKit.Box("BarFoot", t, new Vector3(x, 1.05f, -0.05f), new Vector3(0.03f, 0.03f, 0.05f), _steel, 0.004f);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static readonly Dictionary<char, string[]> Glyphs = new()
        {
            ['G'] = new[] { ".XXX.", "X....", "X....", "X.XXX", "X...X", "X...X", ".XXX." },
            ['A'] = new[] { ".XXX.", "X...X", "X...X", "XXXXX", "X...X", "X...X", "X...X" },
            ['L'] = new[] { "X....", "X....", "X....", "X....", "X....", "X....", "XXXXX" },
            ['E'] = new[] { "XXXXX", "X....", "X....", "XXXX.", "X....", "X....", "XXXXX" },
            ['R'] = new[] { "XXXX.", "X...X", "X...X", "XXXX.", "X.X..", "X..X.", "X...X" },
            ['I'] = new[] { ".XXX.", "..X..", "..X..", "..X..", "..X..", "..X..", ".XXX." },
        };

        void Sign(string text, Vector3 centre)
        {
            const float cell = 0.075f, gap = 0.12f;
            float w = text.Length * (5 * cell + gap) - gap;
            var t = CineKit.Node("Sign", transform, centre);
            CineKit.Box("SignBack", t, new Vector3(0f, 0f, 0.02f), new Vector3(w + 0.4f, 7 * cell + 0.3f, 0.06f), _dark, 0.01f);
            for (int c = 0; c < text.Length; c++)
            {
                if (!Glyphs.TryGetValue(text[c], out var g)) continue;
                float cx = -w * 0.5f + c * (5 * cell + gap);
                for (int gy = 0; gy < 7; gy++)
                for (int gx = 0; gx < 5; gx++)
                    if (g[gy][gx] == 'X')
                        CineKit.Box("Px", t, new Vector3(cx + (gx + 0.5f) * cell, (3 - gy) * cell, -0.015f), new Vector3(cell * 0.9f, cell * 0.9f, 0.02f), _sign, 0.002f, null, false);
            }
            var l = CineKit.Node("SignLight", t, new Vector3(0f, -0.3f, -0.6f)).gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 6f;
            l.intensity = 1.1f;
            l.color = new Color(0.6f, 0.9f, 1f);
            l.shadows = LightShadows.None;
        }

        void Lamp(Vector3 foot)
        {
            var t = CineKit.Node("Lamp", transform, foot, Quaternion.Euler(0f, 180f, 0f));
            CineKit.Cyl("Pole", t, new Vector3(0f, 3f, 0f), 0.12f, 6f, 1, _dark);
            CineKit.Box("Head", t, new Vector3(0f, 5.95f, 0.4f), new Vector3(0.36f, 0.12f, 0.6f), _lamp, 0.03f);
            var l = CineKit.Node("Light", t, new Vector3(0f, 5.8f, 0.4f), Quaternion.Euler(80f, 0f, 0f)).gameObject.AddComponent<Light>();
            l.type = LightType.Spot;
            l.spotAngle = 115f;
            l.range = 20f;
            l.intensity = 2.6f;
            l.color = new Color(0.85f, 0.92f, 1f);
            l.shadows = LightShadows.Soft;
        }

        /// <summary>0 shut .. 1 both glass doors swung in.</summary>
        public void SetOpen(float f)
        {
            f = Mathf.Clamp01(f);
            if (Mathf.Approximately(f, _open)) return;
            _open = f;
            float a = 80f * f;
            // inside = world +z (plan y &lt; 90)
            _left.rotation = Quaternion.Euler(0f, -a, 0f);
            _right.rotation = Quaternion.Euler(0f, a, 0f);
        }

        public Vector3 LeafPoint(float planX, float y, float open)
        {
            bool left = planX < (MallPlan.EntranceX0 + MallPlan.EntranceX1) * 0.5f;
            float d = left ? planX - MallPlan.EntranceX0 : MallPlan.EntranceX1 - planX;
            float a = 80f * Mathf.Clamp01(open) * Mathf.Deg2Rad;
            Vector3 hinge = left ? HingeL : HingeR;
            Vector3 along = left ? new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) : new Vector3(-Mathf.Cos(a), 0f, Mathf.Sin(a));
            return hinge + along * d + Vector3.up * y + Vector3.back * 0.07f;
        }
    }
}
