using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    public sealed partial class GetawayDirector
    {
        sealed class Rider
        {
            public CinePuppet P;
            public string Nick;
            /// <summary>Seat 0..7; -1 = no seat left (squeezes in through the sliding door and is gone).</summary>
            public int Seat;
            /// <summary>0 = driver's door, 1 = front passenger's door, 2 = the sliding door.</summary>
            public int Door;
            public bool Last;
            public List<Vector3> Way = new();
            public float RunFrom, ArriveAt, InAt, SeatedAt, Speed, Phase;
            public int Mode; // 0 waiting, 1 running, 2 at the door, 3 climbing in, 4 seated, 5 gone inside
            public float Yaw;
            public VanSeating.Look Look;
            public float LookYaw, LookPitch, WantYaw, WantPitch, NextLook, Flinch, Cheer;
            /// <summary>What the hands do while waiting for the engine: 0 grip the seat in front, 1 a hand at the mouth, 2 arms hugged, 3 on the knees.</summary>
            public int Habit;
        }

        const float ClimbFront = 0.72f, ClimbSlide = 0.55f, Sprint = 5.3f;
        readonly List<Rider> _riders = new();
        Rider _driver;

        Vector3 G(Vector3 gateLocal) => _g.Local(gateLocal);
        Vector3 V(Vector3 carPoint) => _van.ToWorld(carPoint);

        static readonly Vector3 GroundL = new(-1.5f, 0f, 0.92f), GroundR = new(1.5f, 0f, 0.92f), GroundS = new(1.55f, 0f, -0.35f);
        static readonly Vector3 SillL = new(-0.98f, VanModel.YFloor, 0.95f), SillR = new(0.98f, VanModel.YFloor, 0.95f), SillS = new(0.96f, VanModel.YFloor, -0.32f);
        /// <summary>Where the ones already out wait behind the van (gate-local), nearest first.</summary>
        static readonly Vector3[] WaitSpots =
        {
            new(-0.7f, 0f, -9.5f), new(2.5f, 0f, -9.3f), new(1.2f, 0f, -10.0f), new(3.2f, 0f, -10.4f), new(0.1f, 0f, -10.7f),
            new(2.0f, 0f, -11.0f), new(-1.1f, 0f, -11.3f), new(1.0f, 0f, -11.7f), new(2.9f, 0f, -11.9f), new(-0.3f, 0f, -12.2f),
            new(1.8f, 0f, -12.6f), new(-1.6f, 0f, -12.4f), new(0.6f, 0f, -13.0f), new(2.6f, 0f, -13.2f), new(-0.8f, 0f, -13.4f),
        };

        static Vector3 Ground(int door) => door == 0 ? GroundL : door == 1 ? GroundR : GroundS;
        static Vector3 Sill(int door) => door == 0 ? SillL : door == 1 ? SillR : SillS;

        void BuildRiders()
        {
            var ids = _pack.Riders ?? System.Array.Empty<ulong>();
            int n = Mathf.Max(ids.Length, GetawayTestFlags.Fill);
            if (n == 0) return;
            int slideCount = 0;
            for (int i = 0; i < n; i++)
            {
                var pl = i < ids.Length ? NetPlayer.Find(ids[i]) : null;
                // [0] drives; the last escaper is the last one out of the garage (the stand-ins of a test fill come before him)
                bool last = n > 1 && i == n - 1;
                int seat = i < VanModel.SeatCount ? i : -1;
                int door = seat == 0 ? 0 : seat == 1 ? 1 : 2;
                var r = new Rider { Seat = seat, Door = door, Last = last || n == 1, Phase = (float)_rng.NextDouble() * 9f, Habit = _rng.Next(4) };
                Vector3 start = r.Last ? new Vector3(r.Door == 0 ? -0.4f : 0.9f, 0f, 3.8f) : WaitSpots[Mathf.Min(i, WaitSpots.Length - 1)];
                // the way: from behind the van round its side to the door, or out of the garage along the side
                r.Way.Add(start);
                if (r.Last) r.Way.Add(r.Door == 0 ? new Vector3(-0.15f, 0f, -1.4f) : new Vector3(3.05f, 0f, -1.4f));
                else r.Way.Add(r.Door == 0 ? new Vector3(-0.35f, 0f, -8.6f) : new Vector3(3.12f, 0f, -8.9f));
                Vector3 yawFrom = r.Way[r.Way.Count - 1];
                var p = pl != null ? CinePuppet.Of(pl, transform, G(start), 0f, 0)
                    : CinePuppet.Create("Puppet_Run" + i, transform, G(start), 0f, i % 6, "", null, 0);
                p.Actions.SetHeldItem(HideAndSeek.Core.HeldItem.None);
                r.P = p;
                r.Nick = pl != null ? pl.Nick : "";
                var rr = r;
                p.Pose = cur => RiderPose(rr, cur);
                p.PoseWeight = 1f;
                if (seat == 0) _driver = r;
                if (door == 2) slideCount++;
                _riders.Add(r);
            }
            Schedule(slideCount);
        }

        float WayLength(Rider r)
        {
            float len = 0f;
            Vector3 prev = G(r.Way[0]);
            for (int i = 1; i < r.Way.Count; i++) { len += Vector3.Distance(prev, G(r.Way[i])); prev = G(r.Way[i]); }
            return len + Vector3.Distance(prev, V(Ground(r.Door)));
        }

        Vector3 WayPoint(Rider r, float dist, out Vector3 dir)
        {
            Vector3 prev = G(r.Way[0]);
            dir = Vector3.forward;
            for (int i = 1; i <= r.Way.Count; i++)
            {
                Vector3 next = i < r.Way.Count ? G(r.Way[i]) : V(Ground(r.Door));
                float seg = Vector3.Distance(prev, next);
                dir = seg > 1e-3f ? (next - prev) / seg : dir;
                if (dist <= seg) return Vector3.Lerp(prev, next, dist / Mathf.Max(1e-3f, seg));
                dist -= seg;
                prev = next;
            }
            return prev;
        }

        /// <summary>Who reaches which door when, so they get in one after another and the last is in before the door is slammed.</summary>
        void Schedule(int slideCount)
        {
            float spacing = slideCount > 0 ? Mathf.Min(0.42f, 1.95f / slideCount) : 0.42f;
            float slideFree = 0.85f;
            int k = 0;
            foreach (var r in _riders)
            {
                float len = WayLength(r);
                if (r.Last)
                {
                    // out of the garage at a flat sprint, faster if the others are already in
                    r.RunFrom = 0.05f;
                    r.Speed = Mathf.Clamp(len / 2.7f, Sprint, 7.2f);
                }
                else
                {
                    r.RunFrom = r.Door == 0 ? 0.25f : r.Door == 1 ? 0.3f : 0.35f + k * 0.12f;
                    r.Speed = Mathf.Lerp(Sprint, 4.4f, (float)_rng.NextDouble() * 0.5f);
                }
                r.ArriveAt = r.RunFrom + len / r.Speed;
                if (r.Door == 2)
                {
                    r.InAt = Mathf.Max(r.ArriveAt, slideFree);
                    slideFree = r.InAt + spacing;
                    if (!r.Last) k++;
                }
                else r.InAt = r.ArriveAt + 0.04f;
                r.SeatedAt = r.InAt + (r.Door == 2 ? ClimbSlide : ClimbFront);
            }
            // the last one dives in through his door before it is slammed
            foreach (var r in _riders)
            {
                if (!r.Last || r.Door != 2) continue;
                float latest = GetawayTimeline.SlideShut - 0.2f - ClimbSlide;
                if (r.InAt > latest)
                {
                    r.InAt = latest;
                    r.ArriveAt = Mathf.Min(r.ArriveAt, latest);
                    r.Speed = WayLength(r) / Mathf.Max(0.5f, r.ArriveAt - r.RunFrom);
                    r.SeatedAt = r.InAt + ClimbSlide;
                }
            }
            // the front doors pulled shut by whoever sits behind them (no front passenger: the driver leans over for it)
            _doorL = _driver != null ? _driver.SeatedAt + 0.3f : 0.9f;
            _doorR = -1f;
            foreach (var r in _riders) if (r.Seat == 1) _doorR = r.SeatedAt + 0.3f;
            if (_doorR < 0f) _doorR = _doorL + 0.55f;
        }

        void UpdateRider(Rider r, float t, float dt)
        {
            var p = r.P;
            if (r.Mode == 5) return;
            float len = WayLength(r);
            if (t < r.RunFrom)
            {
                r.Mode = 0;
                Vector3 at = G(r.Way[0]);
                // the ones out already watch the gate for the last one, bouncing on their toes
                Vector3 to = G(new Vector3(1f, 0f, 1f)) - at;
                r.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                p.Running = false;
                p.Drive(at, r.Yaw, Vector3.zero);
            }
            else if (t < r.ArriveAt)
            {
                r.Mode = 1;
                float walked = (t - r.RunFrom) * r.Speed;
                Vector3 at = WayPoint(r, Mathf.Min(walked, len), out var dir);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, yaw, 540f * dt);
                p.Running = true;
                p.Drive(at, r.Yaw, dir * r.Speed);
            }
            else if (t < r.InAt)
            {
                // at the door, waiting for the one ahead: a glance back at the gate
                r.Mode = 2;
                p.Running = false;
                float into = _van.transform.eulerAngles.y + (r.Door == 0 ? 90f : -90f);
                r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, into + 25f * Mathf.Sin(t * 5f + r.Phase), 400f * dt);
                Vector3 q = V(Ground(r.Door) + new Vector3(r.Door == 0 ? -0.1f : -0.05f, 0f, -0.45f));
                p.Drive(q, r.Yaw, Vector3.zero);
            }
            else if (t < r.SeatedAt)
            {
                // up on the step, ducking in, dropping into the seat
                r.Mode = 3;
                p.Running = false;
                float k = Mathf.InverseLerp(r.InAt, r.SeatedAt, t);
                Vector3 ground = V(Ground(r.Door)), sill = V(Sill(r.Door));
                Vector3 seat = r.Seat >= 0 ? _van.Parts.Seats[r.Seat].position : V(new Vector3(0.3f, VanModel.YFloor, -0.6f));
                float into = _van.transform.eulerAngles.y + (r.Door == 0 ? 90f : -90f);
                Vector3 at;
                float yaw;
                if (k < 0.4f)
                {
                    float u = CineKit.S(k, 0f, 0.4f);
                    at = Vector3.Lerp(ground, sill, u);
                    at.y = Mathf.Lerp(0f, sill.y, CineKit.S(u, 0.1f, 0.8f)) + 0.05f * Mathf.Sin(u * Mathf.PI);
                    yaw = into;
                }
                else
                {
                    float u = CineKit.S(k, 0.4f, 1f);
                    at = Vector3.Lerp(sill, seat, u);
                    float seatYaw = r.Seat >= 0 ? _van.Parts.Seats[r.Seat].eulerAngles.y : into;
                    yaw = Mathf.LerpAngle(into, seatYaw, u);
                }
                r.Yaw = yaw;
                p.Drive(at, yaw, Vector3.zero);
                if (r.Seat < 0 && k > 0.95f) { r.Mode = 5; p.gameObject.SetActive(false); return; }
            }
            else
            {
                r.Mode = 4;
                p.Running = false;
                var seat = _van.Parts.Seats[r.Seat];
                if (r == _driver) DriverLook(r, t);
                else SeatedLook(r, t, dt);
                p.Drive(seat.position, seat.eulerAngles.y, Vector3.zero);
            }
            p.Tick(dt);
        }

        CharacterPose RiderPose(Rider r, CharacterPose cur)
        {
            var root = r.P.transform;
            float t = Mathf.Max(0f, _t);
            var p = cur;
            if (r.Mode == 0)
            {
                // waiting behind the van: shifting from foot to foot, looking round; the first one waves the last one on
                p = BreakInPoses.LookAround(p, t * 1.7f, r.Phase, 0.55f);
                if (r == FirstWaiter()) p = BreakInPoses.Beckon(p, t * 1.4f, CineKit.S(t, 0.02f, 0.2f));
                p.PelvisPos += new Vector3(0f, 0.025f * Mathf.Abs(Mathf.Sin(t * 7f + r.Phase)), 0f);
                return p;
            }
            if (r.Mode == 1)
            {
                // sprinting: leaning into it, the head turned back over the shoulder now and then
                p.Torso = p.Torso * Quaternion.Euler(10f, 0f, 0f);
                float back = r.Last ? 0f : Mathf.Max(0f, Mathf.Sin(t * 2.3f + r.Phase) - 0.6f) * 2.5f;
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(-5f, r.Door == 0 ? -70f : 70f, 0f), back);
                return p;
            }
            if (r.Mode == 2)
            {
                p = BreakInPoses.LookAround(p, t * 2.2f, r.Phase, 0.7f);
                return p;
            }
            var seatT = _van.Parts.Seats[Mathf.Max(0, r.Seat)];
            if (r.Mode == 3)
            {
                float k = Mathf.InverseLerp(r.InAt, r.SeatedAt, t);
                // a hand on the door frame / the grab handle, the head down under the roof, the seat pose taking over
                float duck = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI);
                p.Pelvis = Quaternion.Slerp(p.Pelvis, Quaternion.Euler(26f, 0f, 0f), duck);
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(22f, 0f, 0f), duck);
                p.PelvisPos += new Vector3(0f, -0.12f * duck, 0f);
                var q = p;
                int arm = r.Door == 0 ? 1 : 0;
                Vector3 grab = r.Door == 2 ? new Vector3(0.95f, 1.62f - VanModel.RoofDrop, 0.25f) : new Vector3(r.Door == 0 ? -0.86f : 0.86f, 1.82f - VanModel.RoofDrop, 0.98f);
                q.SolveArm(arm, root.InverseTransformPoint(V(grab)), new Vector3(arm == 0 ? 1f : -1f, -0.3f, -0.2f));
                CharacterPose.LerpArm(ref p, q, arm, duck);
                if (k < 0.4f)
                {
                    // the leading foot up on the sill
                    var lg = p;
                    Vector3 sole = root.InverseTransformPoint(V(Sill(r.Door)) + Vector3.up * 0.01f);
                    lg.SolveLeg(0, Vector3.Lerp(new Vector3(0.11f, 0.02f, 0.05f), sole, CineKit.S(k, 0f, 0.2f)), new Vector3(0.2f, 0.3f, 1f));
                    p = CharacterPose.Lerp(p, lg, 1f - CineKit.S(k, 0.3f, 0.4f));
                }
                if (r.Seat >= 0)
                {
                    float sit = CineKit.S(k, 0.55f, 1f);
                    var sp = VanSeating.ToRoot(VanSeating.SeatPose(r.Seat, seatT, r.Seat == 0 ? _van.Parts.SteeringWheel : null, r.Look), seatT, root);
                    p = CharacterPose.Lerp(p, sp, sit);
                }
                return p;
            }
            return VanSeating.ToRoot(VanSeating.SeatPose(r.Seat, seatT, r.Seat == 0 ? _van.Parts.SteeringWheel : null, r.Look), seatT, root);
        }

        Rider _firstWaiter;
        bool _firstWaiterSet;

        /// <summary>The waiter who beckons the last one out of the garage.</summary>
        Rider FirstWaiter()
        {
            if (_firstWaiterSet) return _firstWaiter;
            _firstWaiterSet = true;
            bool any = false;
            foreach (var r in _riders) if (r.Last) any = true;
            if (!any) return null;
            foreach (var r in _riders)
                if (!r.Last && r.Door == 2) { _firstWaiter = r; break; }
            return _firstWaiter;
        }
    }
}
