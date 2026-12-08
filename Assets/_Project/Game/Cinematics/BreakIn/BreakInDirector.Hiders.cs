using System.Collections.Generic;
using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>The group: who does what, their ways in (round small obstacles), their places deep inside, their run.</summary>
    public sealed partial class BreakInDirector
    {
        sealed class Hider
        {
            public CinePuppet P;
            public int Index, Rank;
            public bool Local, Lifter, Picker, Propper;
            /// <summary>Nobody's player: the last one in, the killer's victim (BreakInDirector.Kill.cs).</summary>
            public bool Bot;
            /// <summary>Stopped at the scream (<see cref="RunFrom"/> is where).</summary>
            public bool Froze;
            public Vector3 Stand, Lift, Entry, Deep; // gate space
            public float DeepYaw;                     // gate space
            public readonly List<Vector3> Path = new();
            public float[] Cum;
            public float PathLen, WalkStart, Speed, Phase;
            public float LampAt;
            public ShoulderLamp Lamp;
            public Light Beam;
            public Renderer Cone;
            public int Gesture;
            public float GestureAt, GestureLen;
            public Vector3 GestureDir; // gate space
            public float StartleAt, RunAt, RunSpeed;
            public Vector3 RunFrom, RunTo; // gate space
            // this frame (gate space)
            public Vector3 Pos, Vel, Focus;
            public float Yaw;
            public bool Kneeling;
        }

        const int GNone = 0, GBeckon = 1, GPoint = 2, GShh = 3, GShrug = 4;
        /// <summary>Where the plank is grabbed from (facing the wall) and where it is held upright before the wedge (gate space).</summary>
        Vector3 GrabSpot => new(_side * 2.95f, 0f, -1.42f);
        Vector3 HoldSpot => new(_plankX, 0f, -0.95f);
        /// <summary>Where the picker works: in front of the lock on the left rail.</summary>
        static readonly Vector3 KneelSpot = new(-3.3f, 0f, -1.02f);

        void SetupHiders()
        {
            int n = _cast.Count;
            var byFront = new List<Hider>(_cast);
            byFront.Sort((a, b) => b.Stand.z.CompareTo(a.Stand.z));
            for (int i = 0; i < byFront.Count; i++) byFront[i].Rank = i;
            foreach (var h in _cast)
            {
                h.Picker = h.Index == 0;
                h.Propper = h.Index == BreakInCast.Propper(n);
                h.Lifter = BreakInCast.Lifter(h.Index, n);
                h.Lift = new Vector3(Mathf.Clamp(h.Stand.x, -3.1f, 3.1f), 0f, -0.62f);
                h.Phase = (float)_rng.NextDouble() * 20f;
                Vector3 start = h.Propper ? HoldSpot : h.Picker ? h.Lift : h.Stand;
                h.Entry = new Vector3(Mathf.Clamp(start.x + 0.25f, -2.05f, 3.0f), 0f, 0.95f);
                h.WalkStart = h.Picker ? (n > 1 ? 6.75f : 6.55f) : BreakInTimeline.WalkIn + h.Rank * 0.11f + (float)_rng.NextDouble() * 0.08f;
                h.LampAt = BreakInTimeline.LampsFrom + h.Rank * 0.13f + (float)_rng.NextDouble() * 0.12f;
                // the scream behind them: they spin round, stare, then one after another they run
                h.StartleAt = BreakInTimeline.Startle + (float)_rng.NextDouble() * 0.4f;
                h.RunAt = BreakInTimeline.Scatter + h.Rank * 0.03f + (float)_rng.NextDouble() * 0.3f;
                h.RunSpeed = 4.7f + (float)_rng.NextDouble() * 0.8f;
            }
            // places deep inside, handed out left to right so the ways in do not cross (the bot stays by the gate)
            var group = _cast.FindAll(h => !h.Bot);
            // (the quickest of them turns right at the scream: one alone does not wait)
            float first = float.MaxValue;
            foreach (var h in group) first = Mathf.Min(first, h.StartleAt);
            foreach (var h in group) h.StartleAt -= first - BreakInTimeline.Startle;
            var deep = DeepSpots(group.Count);
            deep.Sort((a, b) => a.x.CompareTo(b.x));
            var byX = new List<Hider>(group);
            byX.Sort((a, b) => a.Entry.x.CompareTo(b.Entry.x));
            for (int i = 0; i < byX.Count; i++)
            {
                var h = byX[i];
                h.Deep = deep[i];
                h.DeepYaw = (float)(_rng.NextDouble() * 2.0 - 1.0) * 55f + (h.Deep.x - DeepCentre.x) * 12f;
                Route(h);
                h.Speed = Mathf.Clamp(h.PathLen / Mathf.Max(0.5f, 12.8f + h.Rank * 0.07f - h.WalkStart), 1.2f, 2.7f);
            }
            if (_bot != null)
            {
                // the last one in, a few steps behind the rest; no further than the spot where the killer takes him
                var b = _bot;
                float last = 0f;
                foreach (var h in group) last = Mathf.Max(last, h.WalkStart);
                if (group.Count > 0) b.WalkStart = last + 0.55f;
                b.LampAt = Mathf.Max(b.LampAt, b.WalkStart + 0.9f);
                b.StartleAt = b.RunAt = float.MaxValue;
                b.Deep = KillV;
                b.DeepYaw = YawOf(DeepCentre - KillV);
                Route(b);
                b.Speed = Mathf.Clamp(b.PathLen / Mathf.Max(0.5f, 11.4f - b.WalkStart), 1.0f, 2.1f);
            }
            Gestures();
            RunWays();
        }

        /// <summary>The way in: from where they stand after the heave, under the shutter, to their place inside.</summary>
        void Route(Hider h)
        {
            h.Path.Clear();
            Vector3 start = h.Propper ? HoldSpot : h.Picker ? h.Lift : h.Stand;
            h.Path.Add(start);
            Leg(h.Path, start, h.Entry);
            Leg(h.Path, h.Entry, h.Deep);
            h.Cum = new float[h.Path.Count];
            for (int k = 1; k < h.Path.Count; k++) h.Cum[k] = h.Cum[k - 1] + Vector3.Distance(h.Path[k - 1], h.Path[k]);
            h.PathLen = h.Cum[h.Path.Count - 1];
        }

        static readonly Vector3 DeepCentre = new(-0.25f, 0f, 12.0f);

        /// <summary>A loose bunch around <see cref="DeepCentre"/> on free floor (tighter for many).</summary>
        List<Vector3> DeepSpots(int n)
        {
            float sp = n <= 4 ? 1.3f : n <= 9 ? 1.12f : 1.0f;
            var cands = new List<Vector3>();
            for (int r = -4; r <= 4; r++)
                for (int q = -5; q <= 5; q++)
                    cands.Add(DeepCentre + new Vector3((q + (r & 1) * 0.5f) * sp, 0f, r * sp * 0.87f));
            cands.Sort((a, b) => (a - DeepCentre).sqrMagnitude.CompareTo((b - DeepCentre).sqrMagnitude));
            var o = new List<Vector3>();
            foreach (var c in cands)
            {
                if (o.Count >= n) break;
                Vector3 p = c + new Vector3((float)(_rng.NextDouble() - 0.5) * 0.24f, 0f, (float)(_rng.NextDouble() - 0.5) * 0.24f);
                if (Free(p)) o.Add(p);
            }
            while (o.Count < n) o.Add(DeepCentre + new Vector3(o.Count * 0.4f, 0f, -o.Count * 0.3f));
            return o;
        }

        /// <summary>Room for a standing body at gate-space point <paramref name="p"/> (map colliders only).</summary>
        bool Free(Vector3 p)
        {
            Vector3 w = _g.Local(p);
            int n = Physics.OverlapCapsuleNonAlloc(w + Vector3.up * 0.35f, w + Vector3.up * 1.5f, 0.3f, _hits, ~(1 << 9), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (_hits[i].GetComponentInParent<Net.NetPlayer>() == null && _hits[i].GetComponentInParent<ExitGate>() == null) return false;
            return true;
        }

        readonly Collider[] _hits = new Collider[12];

        /// <summary>Adds the way from a to b to the path, stepping round the first thing in the way.</summary>
        void Leg(List<Vector3> path, Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len > 0.9f && a.z > 0.3f)
            {
                Vector3 side = new Vector3(d.z, 0f, -d.x).normalized;
                for (float s = 0.5f; s < len - 0.4f; s += 0.3f)
                {
                    Vector3 p = a + d * (s / len);
                    if (Free(p)) continue;
                    foreach (float off in new[] { 0.8f, -0.8f, 1.4f, -1.4f })
                    {
                        Vector3 q = p + side * off;
                        if (Free(q) && Free(Vector3.Lerp(a, q, 0.5f)) && Free(Vector3.Lerp(q, b, 0.5f))) { path.Add(q); break; }
                    }
                    break;
                }
            }
            path.Add(b);
        }

        /// <summary>Who signs what, when (the picker leads; a few others point, shush, shrug).</summary>
        void Gestures()
        {
            foreach (var h in _cast)
            {
                h.Gesture = GNone;
                int i = h.Index;
                if (h.Bot) continue;
                if (h.Picker) { h.Gesture = GPoint; h.GestureAt = 13.3f; h.GestureLen = 1.3f; h.GestureDir = new Vector3(0.15f, 0.05f, 1f); }
                else if (h.Propper) { h.Gesture = GShrug; h.GestureAt = 13.1f; h.GestureLen = 1.1f; }
                else if (i == 2) { h.Gesture = GShh; h.GestureAt = 10.5f; h.GestureLen = 1.1f; }
                else if (i == 3) { h.Gesture = GPoint; h.GestureAt = 13.8f; h.GestureLen = 1.1f; h.GestureDir = new Vector3(-1f, 0.1f, 0.4f); }
                else if (i == 4) { h.Gesture = GPoint; h.GestureAt = 11.5f; h.GestureLen = 1.0f; h.GestureDir = new Vector3(1f, 0.05f, 0.6f); }
                else if (i % 4 == 1) { h.Gesture = GShh; h.GestureAt = 12.9f + (i % 3) * 0.3f; h.GestureLen = 1.0f; }
                else if (i % 4 == 2) { h.Gesture = GShrug; h.GestureAt = 13.4f + (i % 3) * 0.25f; h.GestureLen = 1.0f; }
                else if (i % 4 == 3) { h.Gesture = GPoint; h.GestureAt = 14.0f; h.GestureLen = 0.9f; h.GestureDir = new Vector3((i % 2 == 0 ? 1f : -1f), 0.1f, 0.7f); }
            }
        }

        /// <summary>The scatter: everybody away from the gate and the killer, deeper in, the ones on the left to the left, on clear floor.</summary>
        void RunWays()
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            foreach (var h in _cast) if (!h.Bot) { minX = Mathf.Min(minX, h.Deep.x); maxX = Mathf.Max(maxX, h.Deep.x); }
            foreach (var h in _cast)
            {
                if (h.Bot) continue;
                float u = maxX - minX < 0.1f ? 0.5f : (h.Deep.x - minX) / (maxX - minX);
                float ang = Mathf.Lerp(-78f, 78f, u) + (float)(_rng.NextDouble() - 0.5) * 24f;
                h.RunFrom = h.Deep;
                h.RunTo = h.Deep;
                float best = 0f;
                foreach (float da in new[] { 0f, 22f, -22f, 45f, -45f })
                {
                    Vector3 dir = Quaternion.Euler(0f, ang + da, 0f) * Vector3.forward;
                    Vector3 w = _g.Local(h.Deep + Vector3.up * 1.0f);
                    float free = Physics.SphereCast(w, 0.3f, _g.LocalDir(dir), out var hit, 14f, ~(1 << 9), QueryTriggerInteraction.Ignore) ? hit.distance - 0.5f : 14f;
                    if (free > best) { best = free; h.RunTo = h.Deep + dir * Mathf.Max(0f, free); }
                    if (free > 9f) break;
                }
            }
        }

        // ================================================================ the plank's carrier

        /// <summary>Times of the plank routine: the walk to it, the grip, the carry, held upright until the wedge.</summary>
        void PlankTimes(out Vector3 from, out float walk, out float grab, out float carry, out float held)
        {
            if (_cast.Count > 1) { from = BreakInCast.Stand(1); walk = 0.75f; grab = 1.15f; carry = 1.4f; held = 2.2f; }
            else { from = new Vector3(-3.1f, 0f, -0.62f); walk = 4.55f; grab = 5.0f; carry = 5.25f; held = 5.85f; }
        }

        /// <summary>The plank (gate space foot and top) at <paramref name="t"/>.</summary>
        void PlankAt(float t, out Vector3 foot, out Vector3 top)
        {
            PlankTimes(out _, out _, out _, out float carry, out float held);
            int n = _cast.Count;
            Vector3 heldFoot = new Vector3(_plankX, 0.03f, -0.5f), heldTop = heldFoot + Vector3.up * BreakInTimeline.PlankLen;
            Vector3 wedgeFoot = new Vector3(_plankX, 0f, -0.34f);
            Vector3 wedgeTop = wedgeFoot + new Vector3(0f, BreakInTimeline.PropH, 0.14f).normalized * BreakInTimeline.PlankLen;
            if (t < carry) { foot = _props.LeanBase; top = _props.LeanTop; return; }
            if (t < held)
            {
                // off the wall, swung upright and carried to the gate in front of him
                float k = CineKit.S(t, carry, held);
                Vector3 carrier = Vector3.Lerp(GrabSpot, HoldSpot, k);
                Vector3 f = carrier + Vector3.Lerp(new Vector3(_side * 0.4f, 0f, 0f), new Vector3(0f, 0f, 0.45f), k) + Vector3.up * (0.03f + 0.1f * Mathf.Sin(k * Mathf.PI));
                Vector3 up = Vector3.Slerp((_props.LeanTop - _props.LeanBase).normalized, Vector3.up, CineKit.S(k, 0f, 0.6f));
                foot = Vector3.Lerp(_props.LeanBase, f, CineKit.S(k, 0f, 0.35f));
                top = foot + up * BreakInTimeline.PlankLen;
                return;
            }
            if (t < BreakInTimeline.WedgeAt(n))
            {
                foot = heldFoot + new Vector3(0f, 0.008f * Mathf.Sin(t * 3.1f), 0f);
                top = heldTop + new Vector3(0.01f * Mathf.Sin(t * 1.7f), 0f, 0.012f * Mathf.Sin(t * 2.3f));
                return;
            }
            if (t < BreakInTimeline.Kick)
            {
                float k = CineKit.S(t, BreakInTimeline.WedgeAt(n), BreakInTimeline.WedgeEnd(n));
                foot = Vector3.Lerp(heldFoot, wedgeFoot, k);
                top = Vector3.Lerp(heldTop, wedgeTop, k);
                return;
            }
            // kicked out from the inside: the foot skids out to the street, the top slips off the bar, it falls flat
            float u = t - BreakInTimeline.Kick;
            float fall = Mathf.Clamp01(u / 0.5f);
            float ang = Mathf.Lerp(4f, 88f, fall * fall) + (u > 0.5f ? 3f * Mathf.Exp(-(u - 0.5f) * 9f) * Mathf.Abs(Mathf.Sin((u - 0.5f) * 30f)) : 0f);
            foot = wedgeFoot + new Vector3(0.05f * fall, 0f, -0.85f * CineKit.S(u, 0f, 0.4f) - 0.25f * CineKit.S(u, 0.5f, 0.9f));
            Vector3 dir = Quaternion.Euler(-ang, 0f, 0f) * Vector3.up;
            dir = Quaternion.Euler(0f, 0f, 6f * fall) * dir;
            top = foot + dir * BreakInTimeline.PlankLen;
        }
    }
}
