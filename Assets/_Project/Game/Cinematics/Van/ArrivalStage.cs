using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Where the arrival film happens on one map (world space): the van's path in and where it parks (and stays
    /// for the round - behind the garage's shutter, next to the school gate, by the mall entrance), the gate the
    /// players open, where each of them stands at it and grips it, and the outside camera positions.
    /// </summary>
    public abstract class ArrivalStage
    {
        public abstract ArrivalMap Map { get; }
        public Vector3 ParkPos { get; protected set; }
        public float ParkYaw { get; protected set; }
        /// <summary>The road in (world, smoothed), ending at <see cref="ParkPos"/>.</summary>
        public List<Vector3> Path { get; protected set; }
        /// <summary>The direction the players face at the gate (yaw) and the middle of the gate.</summary>
        public float GateYaw { get; protected set; }
        public Vector3 GateCenter { get; protected set; }
        public abstract void SetGate(float open);
        /// <summary>Where player <paramref name="i"/> of <paramref name="n"/> stands at the gate (feet).</summary>
        public abstract Vector3 Slot(int i, int n);
        /// <summary>The grip of hand 0 (right) / 1 (left) of player i at gate opening <paramref name="open"/>; false = no grip (hands free).</summary>
        public abstract bool Grip(int i, int n, int hand, float open, out Vector3 at);
        /// <summary>Camera of the outside shots: 0 = A (the road), 1 = B (the turn in), 2 = C2 (the doors).</summary>
        public abstract void Shot(int shot, float k, Vector3 van, out Vector3 pos, out Vector3 look, out float fov);
        /// <summary>Lights / props on for the film; the end puts the map back for the round.</summary>
        public virtual void Begin() { }
        public virtual void End() { }
        /// <summary>How the body works the gate: 0 = lift from a squat (shutter), 1 = push forward (leaves / doors).</summary>
        public virtual int GateStyle => 0;

        /// <summary>The stage of the scene that is loaded now (null = none).</summary>
        public static ArrivalStage ForScene(string scene)
        {
            if (scene == Net.NetSession.GameScene) return ExitGate.Ensure() != null ? new GarageStage(ExitGate.Instance) : null;
            if (scene == Net.NetSession.SchoolScene) return SchoolStage.Make();
            if (scene == Net.NetSession.MallScene) return MallStage.Make();
            return null;
        }

        /// <summary>A smooth path (Catmull-Rom) through <paramref name="pts"/>, sampled every ~0.4 m.</summary>
        protected static List<Vector3> Smooth(IList<Vector3> pts)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.4f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(pts[pts.Count - 1]);
            return o;
        }
    }

    /// <summary>
    /// The parking garage: the van comes along the night street behind the east exit, turns into the short
    /// driveway and stops a few metres before the roller shutter (it stays parked there for the round - seen
    /// through the gate when it opens for the escape); the players heave the shutter up together.
    /// Gate local space: +Z into the garage, +X = world +Z, the street at z -12..-24.
    /// </summary>
    public sealed class GarageStage : ArrivalStage
    {
        readonly ExitGate _g;
        public override ArrivalMap Map => ArrivalMap.Garage;
        public static readonly Vector3 ParkLocal = new(1.7f, 0f, -5.6f);

        public GarageStage(ExitGate g)
        {
            _g = g;
            ParkPos = g.Local(ParkLocal);
            ParkYaw = Quaternion.LookRotation(g.LocalDir(Vector3.forward)).eulerAngles.y;
            GateYaw = ParkYaw;
            GateCenter = g.Local(new Vector3(0f, 1.2f, -0.2f));
            var raw = new List<Vector3>();
            foreach (var p in new[] { new Vector3(-26f, 0f, -15.6f), new Vector3(-14f, 0f, -15.6f), new Vector3(-7f, 0f, -15.3f), new Vector3(-2.8f, 0f, -13.6f),
                         new Vector3(0.3f, 0f, -10.8f), new Vector3(1.45f, 0f, -8.1f), ParkLocal })
                raw.Add(g.Local(p));
            Path = Smooth(raw);
        }

        public override void SetGate(float open) => _g.SetOpen(open);

        static float SlotX(int i, int n) => n <= 1 ? 0f : Mathf.Lerp(-2.6f, 2.6f, i / (float)(n - 1));

        public override Vector3 Slot(int i, int n) => _g.Local(new Vector3(SlotX(i, n), 0f, -0.72f));

        public override bool Grip(int i, int n, int hand, float open, out Vector3 at)
        {
            float bottom = open * ExitGate.OpenH + 0.045f;
            at = _g.Local(new Vector3(SlotX(i, n) + (hand == 0 ? -0.24f : 0.24f), bottom + 0.01f, ExitGate.CurtainZ - 0.045f));
            return bottom < 1.26f; // let go at chest height, it rolls up by itself
        }

        public override void Shot(int shot, float k, Vector3 van, out Vector3 pos, out Vector3 look, out float fov)
        {
            switch (shot)
            {
                case 0: // low on the far pavement by the street lamp, panning with the van as it passes
                    pos = _g.Local(Vector3.Lerp(new Vector3(7.2f, 1.05f, -22.3f), new Vector3(6.4f, 1.1f, -22.0f), k));
                    look = van + Vector3.up * 0.95f;
                    fov = 40f;
                    break;
                case 1: // in the driveway by the shutter: it turns in towards us, headlamps in the lens, and stops
                    pos = _g.Local(Vector3.Lerp(new Vector3(-2.7f, 1.12f, -1.5f), new Vector3(-2.55f, 1.1f, -1.75f), k));
                    look = van + Vector3.up * 1.0f;
                    fov = 46f;
                    break;
                default: // behind on the left: the driver's door opens, the shutter in the headlamps beyond
                    pos = _g.Local(Vector3.Lerp(new Vector3(-3.0f, 1.45f, -11.0f), new Vector3(-2.8f, 1.5f, -10.5f), k));
                    look = _g.Local(new Vector3(0.6f, 1.05f, -4.2f));
                    fov = 44f;
                    break;
            }
        }

        public override void Begin()
        {
            _g.SetOpen(0f);
            _g.StreetLightOverride = 1f;
        }

        public override void End() => _g.StreetLightOverride = -1f;
    }
}
