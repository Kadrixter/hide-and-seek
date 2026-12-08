using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>Where each of the group is at a moment of the film (gate space), and what they look at.</summary>
    public sealed partial class BreakInDirector
    {
        float WorldYaw(float gateYaw) => _g.transform.eulerAngles.y + gateYaw;
        static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        void UpdateHider(Hider h, float t, float dt)
        {
            int n = _cast.Count;
            var p = h.P;
            p.Running = false;
            p.Crouch = 0f;
            Vector3 pos, vel = Vector3.zero;
            float want;
            float turn = 300f;
            if (t < h.WalkStart)
            {
                Before(h, t, n, out pos, out want, out vel);
                turn = 420f;
            }
            else if (t < h.StartleAt)
            {
                pos = Walk(h, t, out vel, out want, out bool there);
                if (there) turn = 90f;
                if (h.Bot && t >= BreakInTimeline.Hear)
                {
                    // he hears it behind him and turns round: face to face with the killer for the leap
                    pos = KillV;
                    vel = Vector3.zero;
                    want = YawOf(KillK - KillV);
                    turn = 560f;
                    if (t >= BreakInTimeline.Leap) h.Yaw = want;
                }
            }
            else
            {
                // the scream: spin round to it where they are, back away from it, then run
                if (!h.Froze)
                {
                    h.Froze = true;
                    h.RunFrom = Walk(h, h.StartleAt, out _, out _, out _);
                }
                Vector3 away = h.RunFrom - KillBody;
                away.y = 0f;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                float b0 = h.StartleAt + 0.75f;
                float back = 0.42f * Mathf.Max(0f, Mathf.Min(t, h.RunAt) - b0);
                Vector3 from = h.RunFrom + away * back;
                if (t < h.RunAt)
                {
                    pos = from;
                    if (t > b0) vel = away * 0.42f * CineKit.S(t, b0, b0 + 0.3f);
                    want = YawOf(KillBody - pos);
                    turn = 620f;
                }
                else
                {
                    Vector3 to = h.RunTo - h.Deep + from;
                    Vector3 d = to - from;
                    float len = d.magnitude;
                    float u = t - h.RunAt;
                    float run = h.RunSpeed * (u - 0.12f * (1f - Mathf.Exp(-u / 0.12f)));
                    if (len < 0.1f || run >= len) { pos = to; want = h.Yaw; }
                    else
                    {
                        pos = from + d * (run / len);
                        vel = d / len * h.RunSpeed * Mathf.Min(1f, u / 0.25f);
                        want = YawOf(d);
                        turn = 900f;
                        p.Running = true;
                    }
                }
            }
            h.Yaw = t < 0.05f ? want : Mathf.MoveTowardsAngle(h.Yaw, want, turn * dt);
            h.Pos = pos;
            h.Vel = vel;
            h.Focus = Focus(h, t, n);
            p.Drive(_g.Local(pos), WorldYaw(h.Yaw), _g.LocalDir(vel));
            p.Tick(dt);
        }

        /// <summary>The walk in at <paramref name="t"/>: along the path, then standing at the place (<paramref name="there"/>).</summary>
        Vector3 Walk(Hider h, float t, out Vector3 vel, out float yaw, out bool there)
        {
            float d = (t - h.WalkStart) * h.Speed * CineKit.S(t, h.WalkStart, h.WalkStart + 0.5f);
            there = d >= h.PathLen;
            if (!there)
            {
                Vector3 pos = Along(h, d, out var dir);
                vel = dir * h.Speed;
                yaw = YawOf(dir);
                return pos;
            }
            vel = Vector3.zero;
            yaw = h.DeepYaw + (h.Bot ? 10f : 25f) * Mathf.Sin(t * 0.5f + h.Phase);
            return h.Deep;
        }

        Vector3 Along(Hider h, float d, out Vector3 dir)
        {
            int i = System.Array.BinarySearch(h.Cum, d);
            if (i < 0) i = ~i - 1;
            i = Mathf.Clamp(i, 0, h.Path.Count - 2);
            float seg = Mathf.Max(1e-4f, h.Cum[i + 1] - h.Cum[i]);
            dir = (h.Path[i + 1] - h.Path[i]).normalized;
            Vector3 p = Vector3.Lerp(h.Path[i], h.Path[i + 1], Mathf.Clamp01((d - h.Cum[i]) / seg));
            // round the corners: blend into the next leg's direction near its start
            if (i + 2 < h.Path.Count && h.Cum[i + 1] - d < 0.6f)
                dir = Vector3.Slerp(dir, (h.Path[i + 2] - h.Path[i + 1]).normalized, 0.5f * (1f - (h.Cum[i + 1] - d) / 0.6f));
            return p;
        }

        /// <summary>Before the walk in: the lock, the heave, the plank (by role).</summary>
        void Before(Hider h, float t, int n, out Vector3 pos, out float yaw, out Vector3 vel)
        {
            vel = Vector3.zero;
            yaw = 3f * Mathf.Sin(t * 0.4f + h.Phase);
            pos = h.Stand;
            if (h.Propper)
            {
                PlankTimes(out var from, out float walk, out float grab, out float carry, out float held);
                if (t >= walk)
                {
                    float wall = 90f * _side;
                    if (t < grab) { pos = Vector3.Lerp(from, GrabSpot, CineKit.S(t, walk, grab)); yaw = Mathf.LerpAngle(0f, wall, CineKit.S(t, walk, walk + 0.3f)); vel = (GrabSpot - from) / Mathf.Max(0.2f, grab - walk); return; }
                    if (t < carry) { pos = GrabSpot; yaw = wall; return; }
                    if (t < held) { pos = Vector3.Lerp(GrabSpot, HoldSpot, CineKit.S(t, carry, held)); yaw = Mathf.LerpAngle(wall, 0f, CineKit.S(t, carry, held)); vel = (HoldSpot - GrabSpot) / (held - carry) * 0.6f; return; }
                    pos = HoldSpot;
                    yaw = 0f;
                    return;
                }
            }
            if (h.Picker)
            {
                if (t < BreakInTimeline.LockOut)
                {
                    pos = Vector3.Lerp(h.Stand, KneelSpot, CineKit.S(t, 0.1f, 0.5f));
                    yaw = 0f;
                    return;
                }
                pos = Vector3.Lerp(KneelSpot, h.Lift, CineKit.S(t, BreakInTimeline.LockOut, BreakInTimeline.Grab));
                yaw = 0f;
                // the others behind: he turns round to wave them in
                if (n > 1) yaw = Mathf.LerpAngle(0f, 125f, CineKit.S(t, 5.85f, 6.15f));
                return;
            }
            if (h.Lifter)
            {
                // up to the bar, the heave, then a step back off it once it is up (room for the plank and the rest)
                float k = CineKit.S(t, BreakInTimeline.Grab - 0.5f, BreakInTimeline.Grab - 0.1f) * (1f - CineKit.S(t, BreakInTimeline.HeaveTop + 0.35f, BreakInTimeline.HeaveTop + 0.95f));
                pos = Vector3.Lerp(h.Stand, h.Lift, k);
                if (k > 0.02f && k < 0.98f) vel = (h.Lift - h.Stand) / 0.5f * (t > BreakInTimeline.HeaveTop ? -1f : 1f);
                yaw = 0f;
            }
        }

        /// <summary>What they look at (world): the lock, the bar going up, the plank, then the dark inside.</summary>
        Vector3 Focus(Hider h, float t, int n)
        {
            Vector3 f;
            float noise = Mathf.Sin(t * 1.3f + h.Phase) * 0.05f;
            if (h.Propper && t < BreakInTimeline.WedgeAt(n) && t > 0.6f && (n > 1 || t > BreakInTimeline.HeaveTop + 0.1f))
            {
                PlankTimes(out _, out float walk, out _, out float carry, out float held);
                PlankAt(t, out var foot, out var top);
                f = t < held ? Vector3.Lerp(foot, top, 0.45f) : BreakInProps.LockPos;
                if (t >= held && t > BreakInTimeline.Heave) f = new Vector3(_plankX, BreakInTimeline.Bar(t, n) + 0.05f, -0.2f);
            }
            else if (t < BreakInTimeline.PickEnd + 0.4f)
            {
                f = BreakInProps.LockPos + new Vector3(noise, 0.02f, 0f);
                // a nervous look back at the street now and then
                if (!h.Picker && h.Index % 3 == 2 && t > 1.2f && t < 1.9f) f = h.Stand + new Vector3(2f, 1.4f, -7f);
            }
            else if (t < BreakInTimeline.Heave) f = new Vector3(h.Lift.x, 0.1f, -0.2f);
            else if (t < BreakInTimeline.SpringTop + 0.1f)
            {
                // the bar up to the chest, then the eyes go under it: the dark garage opening up in front of them
                float bar = BreakInTimeline.Bar(t, n);
                Vector3 onBar = new Vector3(Mathf.Lerp(h.Stand.x, h.Lift.x, 0.7f), bar + 0.05f, -0.2f);
                f = Vector3.Lerp(onBar, new Vector3(h.Lift.x * 0.6f, 1.3f, 4f), CineKit.S(bar, 0.7f, 1.4f));
            }
            else if (t < BreakInTimeline.Settle(n) + 0.35f) f = new Vector3(_plankX, 1.5f, -0.3f);
            else if (t < h.WalkStart) f = h.Picker && n > 1 ? new Vector3(0.6f, 1.65f, -3.4f) : new Vector3(h.Stand.x * 0.4f, 1.3f, 6f);
            else if (t >= h.StartleAt) f = KillBody + Vector3.up * 0.5f;
            else if (h.Bot && t >= BreakInTimeline.Hear) f = KillK + Vector3.up * 1.4f;
            else f = h.Pos + Quaternion.Euler(0f, h.Yaw, 0f) * new Vector3(0f, 1.35f, 4f);
            return _g.Local(f);
        }
    }
}
