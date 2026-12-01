using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The killer: crouched in the dark corner left of the gate while they come in, the creep to the plank, the kick,
    /// a look at the shut gate, the walk to the electrical box, the old intro's lever (torn handle) and laugh.
    /// </summary>
    public sealed partial class BreakInDirector
    {
        /// <summary>Gate space: his corner, where he kicks from (inside, facing the street), his place at the box.</summary>
        Vector3 Lurk => new(_side * 6.4f, 0f, 1.1f);
        Vector3 KickStand => new(_plankX + 0.1f, 0f, 0.42f);
        static Vector3 BoxStand => new(ExitGate.BoxPos.x + ExitGate.LeverPivotInBox.x + 0.4f, 0f, 0.58f);
        Vector3 CreepVia => new(_side * 4.0f, 0f, 1.0f);
        const float CreepFrom = 15.15f, CreepTo = 18.25f;
        /// <summary>The walk to the box: a steady brisk pace (m/s), easing in and out over <see cref="WalkEase"/> s, arriving
        /// just as the hand goes for the lever (no standing about), the last steps turning him to the box.</summary>
        const float WalkSpeed = 1.9f, WalkEase = 0.35f;
        static float ArriveAt => BreakInTimeline.LeverBase + IntroTimeline.Reach - 0.25f;
        float WalkDist => new Vector2(BoxStand.x - KickStand.x, BoxStand.z - KickStand.z).magnitude;
        /// <summary>He sets off for the box (watches the shutter come down first).</summary>
        float BoxWalk => Mathf.Max(BreakInTimeline.Impact + 0.6f, ArriveAt - (WalkDist / WalkSpeed + WalkEase));
        /// <summary>Distance walked (0..WalkDist) and the speed at <paramref name="t"/>: a trapezoid of speed, so the legs match.</summary>
        void WalkAt(float t, out float s, out float v)
        {
            float d = WalkDist, T = ArriveAt - BoxWalk, e = Mathf.Min(WalkEase, T * 0.4f);
            float vmax = d / (T - e);
            float u = Mathf.Clamp(t - BoxWalk, 0f, T);
            if (u < e) { v = vmax * u / e; s = 0.5f * vmax * u * u / e; }
            else if (u < T - e) { v = vmax; s = 0.5f * vmax * e + vmax * (u - e); }
            else { float r = T - u; v = vmax * r / e; s = d - 0.5f * vmax * r * r / e; }
        }

        CinePuppet _killer;
        float _killerYaw;
        Transform _handle;
        Vector3 _snapKnob;
        const float HandleScale = 1.8f;

        void UpdateKiller(float t, float dt)
        {
            float tau = BreakInTimeline.Tau(t);
            Vector3 pos, vel = Vector3.zero;
            float want;
            _killer.Crouch = 0f;
            if (t < CreepFrom)
            {
                pos = Lurk;
                want = YawOf(new Vector3(0f, 0f, -0.5f) - Lurk) + 6f * Mathf.Sin(t * 0.3f);
                _killer.Crouch = 1f;
            }
            else if (t < CreepTo)
            {
                float k = Mathf.InverseLerp(CreepFrom, CreepTo, t);
                float l1 = Vector3.Distance(Lurk, CreepVia), l2 = Vector3.Distance(CreepVia, KickStand);
                // careful steps: a slow start, the pace dropping each step (a pause in the middle of each)
                float s = (l1 + l2) * (k + 0.025f * Mathf.Sin(k * Mathf.PI * 2f * 5f));
                s = Mathf.Clamp(s, 0f, l1 + l2);
                Vector3 dir;
                if (s < l1) { pos = Vector3.Lerp(Lurk, CreepVia, s / l1); dir = (CreepVia - Lurk).normalized; }
                else { pos = Vector3.Lerp(CreepVia, KickStand, (s - l1) / l2); dir = (KickStand - CreepVia).normalized; }
                vel = dir * (l1 + l2) / (CreepTo - CreepFrom) * (1f + 0.6f * Mathf.Cos(k * Mathf.PI * 2f * 5f));
                want = YawOf(dir);
                _killer.Crouch = 1f - CineKit.S(t, CreepTo - 0.5f, CreepTo + 0.2f);
            }
            else if (t < BoxWalk)
            {
                pos = KickStand;
                want = 180f; // facing the street, the plank in front of him
                _killer.Crouch = 1f - CineKit.S(t, CreepTo - 0.5f, CreepTo + 0.2f);
            }
            else if (t < ArriveAt)
            {
                WalkAt(t, out float s, out float v);
                Vector3 dir = (BoxStand - KickStand).normalized;
                pos = KickStand + dir * s;
                vel = dir * v;
                // the last steps swing him round to face the box
                want = t < ArriveAt - 0.45f ? YawOf(dir) : 180f;
            }
            else
            {
                pos = BoxStand;
                want = 180f;
                if (tau >= IntroTimeline.TurnToCamera) want = YawOf(_g.transform.InverseTransformPoint(LaughCamPos) - pos);
                if (tau >= IntroTimeline.ShotD) want = YawOf(new Vector3(0f, 0f, 0.6f) - pos);
            }
            _killerYaw = t < 0.05f ? want : Mathf.MoveTowardsAngle(_killerYaw, want, (t > BoxWalk ? 300f : 160f) * dt);
            _killer.Drive(_g.Local(pos), WorldYaw(_killerYaw), _g.LocalDir(vel));
            _killerT = t;
            _killer.Tick(dt);
            bool torn = tau >= IntroTimeline.Snap;
            if (_handle.gameObject.activeSelf != torn) _handle.gameObject.SetActive(torn);
            if (torn) PlaceHandle(tau);
        }

        float _killerT;

        CharacterPose KillerPose(CharacterPose cur)
        {
            float t = _killerT;
            float tau = BreakInTimeline.Tau(t);
            var p = cur;
            // lurking and creeping: low, the chest forward, watching; breathing
            float sneak = 1f - CineKit.S(t, CreepTo - 0.3f, CreepTo + 0.3f);
            if (sneak > 0f) p = BreakInPoses.Sneak(p, sneak, t);
            // a slow tilt of the head at the plank before the kick, then the kick
            if (t > CreepTo && t < BoxWalk)
            {
                float tilt = CineKit.S(t, CreepTo + 0.05f, CreepTo + 0.3f);
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(18f, 0f, 14f), tilt * (1f - CineKit.S(t, BreakInTimeline.Kick - 0.3f, BreakInTimeline.Kick - 0.1f)));
                p = BreakInPoses.Kick(p, t - BreakInTimeline.Kick);
                // after it: squared up, watching the shutter come down
                float watch = CineKit.S(t, BreakInTimeline.Kick + 0.4f, BreakInTimeline.Kick + 0.8f);
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(-6f, 0f, 0f), watch);
            }
            if (t < ArriveAt - 0.3f) return p;
            // the old intro: the hand straight to the lever as he arrives, the handle torn off, the laugh with it raised
            float lw = CineKit.S(tau, IntroTimeline.Reach - 0.3f, IntroTimeline.Reach + 0.15f)
                       * (1f - CineKit.S(tau, IntroTimeline.LaughStart + 0.45f, IntroTimeline.LaughStart + 0.95f));
            if (lw > 0f)
            {
                Vector3 knob = _killer.Body.transform.InverseTransformPoint(_g.KnobWorld);
                if (tau < IntroTimeline.Snap) _snapKnob = knob;
                p = CharacterPose.Lerp(p, IntroPoses.Lever(p, tau, knob, _snapKnob), lw);
            }
            IntroPoses.LaughCurve(tau, out float body, out _, out _);
            if (body > 0f) p = CharacterPose.Lerp(p, IntroPoses.Laugh(p, tau), Mathf.Min(1f, body * 1.4f));
            return p;
        }

        void PlaceHandle(float tau)
        {
            float s = Mathf.Lerp(1.1f, HandleScale, CineKit.S(tau, IntroTimeline.Snap + 0.08f, IntroTimeline.Snap + 0.5f));
            _handle.localScale = Vector3.one * s;
            _handle.localPosition = CharacterPose.HandLocal + Vector3.down * (0.12f * s);
        }

        /// <summary>Where the laugh is filmed from: low, in front of the killer, towards the garage.</summary>
        Vector3 LaughCamPos => _g.Local(new Vector3(ExitGate.BoxPos.x + 0.75f, 0.7f, 3.15f));

        Vector3 FistWorld => _killer.Body.ElbowRight.TransformPoint(CharacterPose.HandLocal);
    }
}
