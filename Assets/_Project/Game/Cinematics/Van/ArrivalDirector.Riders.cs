using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    public sealed partial class ArrivalDirector
    {
        const float ClimbOut = 0.6f;

        int N => _riders.Count;
        Vector3 W(Vector3 carPoint) => _van.ToWorld(carPoint);

        /// <summary>Where a rider ends up: the gate slot, or (the garage) its place in the break-in's group.</summary>
        Vector3 SlotOf(Rider r) => _garage ? ExitGate.Instance.Local(BreakInCast.Stand(r.Slot)) : _stage.Slot(r.Slot, N);

        /// <summary>The garage: the hiders who did not fit on the van stand at the shutter already, watching it come.</summary>
        void AddWaiters(System.Collections.Generic.List<BreakInCast.Member> cast, int seated, HideAndSeek.Game.Net.NetPlayer local)
        {
            var g = ExitGate.Instance;
            for (int i = seated; i < cast.Count; i++)
            {
                var pl = cast[i].Id != ulong.MaxValue ? HideAndSeek.Game.Net.NetPlayer.Find(cast[i].Id) : null;
                Vector3 at = g.Local(BreakInCast.Stand(i));
                var p = pl != null ? CinePuppet.Of(pl, transform, at, _stage.GateYaw, 0)
                    : CinePuppet.Create("Puppet_Wait" + i, transform, at, _stage.GateYaw, cast[i].Bot ? BreakInCast.BotSkin(_pack.Seed) : i % 6, "", null, 0);
                p.Actions.SetHeldItem(HideAndSeek.Core.HeldItem.None);
                var r = new Rider { P = p, Seat = -1, Slot = i, Waiter = true, Local = pl != null && pl == local, Phase = (float)_rng.NextDouble() * 9f, Mode = 3, Arrived = 0f, Yaw = _stage.GateYaw };
                var rr = r;
                p.Pose = cur => RiderPose(rr, cur);
                p.PoseWeight = 1f;
                if (r.Local) { _me = r; p.Body.SetHeadHidden(true); }
                _riders.Add(r);
            }
        }

        /// <summary>A waiter: turned to the van coming in and the others getting out, back to the shutter as they come up.</summary>
        void UpdateWaiter(Rider r, float t, float dt)
        {
            Vector3 at = SlotOf(r);
            Vector3 van = _van.transform.position - at;
            float toVan = Mathf.Atan2(van.x, van.z) * Mathf.Rad2Deg;
            float k = CineKit.S(t, ArrivalTimeline.ShotB, ArrivalTimeline.ShotB + 1.2f) * (1f - CineKit.S(t, 10.4f + (r.Slot % 3) * 0.3f, 11.3f + (r.Slot % 3) * 0.2f));
            float want = Mathf.LerpAngle(_stage.GateYaw, toVan, 0.8f * k) + 4f * Mathf.Sin(t * 0.5f + r.Phase);
            r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, want, 160f * dt);
            r.P.Drive(at, r.Yaw, Vector3.zero);
            r.P.Tick(dt);
        }

        /// <summary>The way from the door to the gate slot: down the van's side, round its nose, to the slot.</summary>
        float WalkLength(Rider r, out Vector3 a, out Vector3 b, out Vector3 c)
        {
            a = W(r.Ground);
            b = W(r.Way);
            c = SlotOf(r);
            return Vector3.Distance(a, b) + Vector3.Distance(b, c);
        }

        Vector3 WalkPoint(Rider r, float dist, out Vector3 dir)
        {
            float l1 = WalkLength(r, out var a, out var b, out var c);
            float ab = Vector3.Distance(a, b);
            if (dist < ab)
            {
                dir = (b - a).normalized;
                return Vector3.Lerp(a, b, dist / Mathf.Max(1e-3f, ab));
            }
            dir = (c - b).normalized;
            return Vector3.Lerp(b, c, Mathf.Clamp01((dist - ab) / Mathf.Max(1e-3f, l1 - ab)));
        }

        void UpdateRider(Rider r, float t, float dt)
        {
            if (r.Waiter) { UpdateWaiter(r, t, dt); return; }
            var seat = _van.Parts.Seats[r.Seat];
            var p = r.P;
            float exitEnd = r.ExitAt + (r.Local ? ArrivalTimeline.StepDownEnd - ArrivalTimeline.ShotD : ClimbOut);
            float walkFrom = r.Local ? ArrivalTimeline.TurnEnd : exitEnd;
            float len = WalkLength(r, out _, out _, out var slot);
            if (_garage && !r.Local && !r.SpeedSet && t >= walkFrom)
            {
                // everybody at the shutter before the break-in starts
                r.SpeedSet = true;
                r.Speed = Mathf.Max(r.Speed, len / Mathf.Max(0.8f, ArrivalTimeline.GarageLength - 0.35f - walkFrom));
            }
            float speed = r.Local ? Mathf.Clamp(len / (ArrivalTimeline.WalkEnd - ArrivalTimeline.TurnEnd), 1.1f, 3.2f) : r.Speed;
            float walked = (t - walkFrom) * speed;
            if (t < r.ExitAt)
            {
                r.Mode = 0;
                SeatedLook(r, t);
                p.Drive(seat.position, seat.eulerAngles.y, Vector3.zero);
            }
            else if (t < exitEnd)
            {
                // up off the seat, ducking through the door, a step down to the ground
                r.Mode = 1;
                float k = Mathf.InverseLerp(r.ExitAt, exitEnd, t);
                Vector3 sill = W(r.Sill), ground = W(r.Ground);
                float side = r.Seat == 0 ? -1f : 1f;
                float outYaw = _van.transform.eulerAngles.y + 90f * side;
                Vector3 at;
                if (r.Local)
                {
                    at = Vector3.Lerp(sill, ground, CineKit.S(k, 0.1f, 0.85f));
                    at.y = Mathf.Lerp(sill.y, 0f, CineKit.S(k, 0.25f, 0.8f));
                }
                else if (k < 0.45f)
                {
                    float u = CineKit.S(k, 0f, 0.45f);
                    at = Vector3.Lerp(seat.position, sill, u);
                }
                else
                {
                    float u = CineKit.S(k, 0.45f, 1f);
                    at = Vector3.Lerp(sill, ground, u);
                    at.y = Mathf.Lerp(sill.y, 0f, CineKit.S(u, 0.2f, 0.85f));
                }
                p.Drive(at, outYaw, Vector3.zero);
                r.Pos = at;
                r.Yaw = outYaw;
            }
            else if (t < walkFrom)
            {
                // (the local stand-in) on the ground, turning to the gate
                r.Mode = 2;
                Vector3 g = W(r.Ground);
                float k = Mathf.InverseLerp(exitEnd, walkFrom, t);
                WalkPoint(r, 0.01f, out var dir);
                float yaw = Mathf.LerpAngle(r.Yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, CineKit.S(k, 0f, 1f));
                p.Drive(g, yaw, Vector3.zero);
            }
            else if (walked < len)
            {
                r.Mode = 2;
                Vector3 at = WalkPoint(r, walked, out var dir);
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, yaw, 300f * dt);
                p.Drive(at, r.Yaw, dir * speed);
                if (r.Local) StepSounds(t);
            }
            else
            {
                if (r.Arrived < 0f) r.Arrived = t;
                r.Mode = 3;
                r.Yaw = Mathf.MoveTowardsAngle(r.Yaw, _stage.GateYaw, 240f * dt);
                p.Drive(slot, r.Yaw, Vector3.zero);
            }
            p.Tick(dt);
        }

        float _nextStep;

        void StepSounds(float t)
        {
            if (t < _nextStep) return;
            _nextStep = t + 0.42f;
            Snd(VanSounds.Step, 0.3f, t);
        }

        void SeatedLook(Rider r, float t)
        {
            var l = new VanSeating.Look
            {
                Yaw = 18f * Mathf.Sin(t * 0.45f + r.Phase) + (t > ArrivalTimeline.ShotB ? 12f : 0f),
                Pitch = 3f * Mathf.Sin(t * 0.7f + r.Phase),
            };
            if (r.Seat == 0)
            {
                // the driver: handbrake, then the key off, then the door handle
                float hb = CineKit.S(t, ArrivalTimeline.Handbrake - 0.25f, ArrivalTimeline.Handbrake) * (1f - CineKit.S(t, ArrivalTimeline.Handbrake + 0.1f, ArrivalTimeline.KeyOff - 0.15f));
                float key = CineKit.S(t, ArrivalTimeline.KeyOff - 0.2f, ArrivalTimeline.KeyOff) * (1f - CineKit.S(t, ArrivalTimeline.KeyOff + 0.15f, ArrivalTimeline.KeyOff + 0.4f));
                var seat = _van.Parts.Seats[0];
                if (hb > 0f) { l.ReachRW = hb; l.ReachR = seat.InverseTransformPoint(W(new Vector3(-0.02f, VanModel.YFloor + 0.24f, 0.86f))); l.Pitch += 20f * hb; l.Lean += 8f * hb; }
                if (key > 0f) { l.ReachRW = key; l.ReachR = seat.InverseTransformPoint(_van.Parts.Key.TransformPoint(new Vector3(0.01f, 0f, -0.035f))); l.Pitch += 12f * key; l.Yaw += 12f * key; }
                float door = CineKit.S(t, ArrivalTimeline.DoorsOpen - 0.3f, ArrivalTimeline.DoorsOpen) * (1f - CineKit.S(t, ArrivalTimeline.DoorsOpen + 0.3f, r.ExitAt));
                if (door > 0f) { l.ReachLW = door; l.ReachL = seat.InverseTransformPoint(_rig.DoorInnerPull(true)); l.Yaw -= 40f * door; }
            }
            if (t >= ArrivalTimeline.Stop && t < ArrivalTimeline.ShotC2)
            {
                // everybody looks out at the gate in the headlamps
                l.Yaw = r.Seat % 2 == 0 ? 10f : -10f;
                l.Pitch = 2f;
            }
            r.Look = l;
        }

        CharacterPose RiderPose(Rider r, CharacterPose cur)
        {
            var root = r.P.transform;
            float t = Mathf.Max(0f, _t);
            var seat = _van.Parts.Seats[Mathf.Max(0, r.Seat)];
            if (r.Mode == 0)
                return VanSeating.ToRoot(VanSeating.SeatPose(r.Seat, seat, r.Seat == 0 ? _van.Parts.SteeringWheel : null, r.Look), seat, root);
            var p = cur;
            if (r.Mode == 1)
            {
                // ducked under the door frame, one hand on the frame, coming down off the step
                float exitEnd = r.ExitAt + (r.Local ? ArrivalTimeline.StepDownEnd - ArrivalTimeline.ShotD : ClimbOut);
                float k = Mathf.InverseLerp(r.ExitAt, exitEnd, t);
                if (!r.Local && k < 0.45f)
                {
                    var sp = VanSeating.ToRoot(VanSeating.SeatPose(r.Seat, seat, null, r.Look), seat, root);
                    p = CharacterPose.Lerp(p, sp, 1f - CineKit.S(k, 0.05f, 0.45f));
                }
                float duck = Mathf.Sin(Mathf.Clamp01(k * 1.1f) * Mathf.PI);
                p.Pelvis = Quaternion.Slerp(p.Pelvis, Quaternion.Euler(24f, 0f, 0f), duck);
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(18f, 0f, 0f), duck);
                p.PelvisPos += new Vector3(0f, -0.12f * duck, 0f);
                var q = p;
                q.SolveArm(r.Seat == 0 ? 1 : 0, root.InverseTransformPoint(W(new Vector3(r.Seat == 0 ? -0.95f : 0.95f, 1.75f - VanModel.RoofDrop, r.Seat >= 2 ? 0.25f : 0.5f))), new Vector3(r.Seat == 0 ? -1f : 1f, -0.3f, 0f));
                CharacterPose.LerpArm(ref p, q, r.Seat == 0 ? 1 : 0, duck);
                return p;
            }
            if (r.Mode == 3 && _garage)
            {
                // at the shutter: eyes on the padlock (or on the van while it comes, for those who waited)
                Vector3 lockAt = ExitGate.Instance.Local(BreakInProps.LockPos);
                p.Head = Quaternion.Slerp(p.Head, BreakInPoses.LookRot(p, root.InverseTransformPoint(r.Waiter && t < 10.6f ? _van.transform.position + Vector3.up * 1.3f : lockAt)), 0.85f);
                return p;
            }
            if (r.Mode == 3) return GatePose(r, p, root, t);
            return p;
        }

        /// <summary>At the gate: a squat with both hands on the shutter's bottom bar, the heave up as it rises, hands off when it rolls up by itself.</summary>
        CharacterPose GatePose(Rider r, CharacterPose p, Transform root, float t)
        {
            float open = ArrivalTimeline.Gate(t);
            float ready = CineKit.S(t, Mathf.Max(r.Arrived, ArrivalTimeline.Grab - 0.35f), Mathf.Max(r.Arrived, ArrivalTimeline.Grab - 0.35f) + 0.4f);
            if (_stage.GateStyle == 0)
            {
                // squat depth follows the bar: deep while it is on the floor, standing once it is above the waist
                float bar = open * ExitGate.OpenH;
                float squat = ready * (1f - CineKit.S(bar, 0.15f, 1.05f));
                var q = p;
                q.PelvisPos = new Vector3(0f, Mathf.Lerp(BlockyCharacter.HipHeight, 0.4f, squat), -0.08f * squat);
                q.Pelvis = Quaternion.Euler(26f * squat, 0f, 0f);
                q.Torso = Quaternion.Euler(12f * squat - 6f * CineKit.S(bar, 1.2f, 2f), 0f, 0f);
                q.Head = Quaternion.Euler(18f * squat - 22f * CineKit.S(bar, 1.0f, 2.1f), 0f, 0f);
                for (int leg = 0; leg < 2; leg++)
                {
                    float side = leg == 0 ? 1f : -1f;
                    q.SolveLeg(leg, new Vector3(side * 0.15f, 0.01f, leg == 0 ? 0.08f : -0.06f), new Vector3(side * 0.4f, 0.2f, 1f));
                }
                p = CharacterPose.Lerp(p, q, ready);
                float hold = ready * (1f - CineKit.S(t, ArrivalTimeline.HeaveEnd - 0.45f, ArrivalTimeline.HeaveEnd));
                for (int hand = 0; hand < 2; hand++)
                {
                    if (!_stage.Grip(r.Slot, N, hand, open, out var g)) continue;
                    var a = p;
                    a.SolveArm(hand, root.InverseTransformPoint(g), new Vector3(hand == 0 ? 1f : -1f, -0.4f, -0.6f));
                    CharacterPose.LerpArm(ref p, a, hand, hold);
                }
                return p;
            }
            // push forward: both hands on the leaf / door at chest height, a lean into it
            {
                float push = ready * (1f - CineKit.S(t, ArrivalTimeline.HeaveEnd - 0.2f, ArrivalTimeline.HeaveEnd + 0.3f));
                var q = p;
                q.Pelvis = Quaternion.Euler(10f * push, 0f, 0f);
                q.Torso = Quaternion.Euler(8f * push, 0f, 0f);
                p = CharacterPose.Lerp(p, q, push);
                for (int hand = 0; hand < 2; hand++)
                {
                    if (!_stage.Grip(r.Slot, N, hand, open, out var g)) continue;
                    var a = p;
                    a.SolveArm(hand, root.InverseTransformPoint(g), new Vector3(hand == 0 ? 1f : -1f, -0.6f, -0.3f));
                    CharacterPose.LerpArm(ref p, a, hand, push);
                }
                return p;
            }
        }
    }
}
