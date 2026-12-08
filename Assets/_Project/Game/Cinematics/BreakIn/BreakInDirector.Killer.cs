using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The killer: crouched in the dark corner by the gate while they come in, the creep up behind the last one
    /// in, the run and the leap, the knife (BreakInDirector.Kill.cs), up off the body and to the plank, the kick,
    /// a look at the shut gate, the walk to the electrical box, the old intro's lever (torn handle) and laugh.
    /// </summary>
    public sealed partial class BreakInDirector
    {
        /// <summary>Gate space: his corner, where he kicks from (inside, facing the street), his place at the box.</summary>
        Vector3 Lurk => new(_side * 6.4f, 0f, 1.1f);
        Vector3 KickStand => new(_plankX + 0.1f, 0f, 0.42f);
        static Vector3 BoxStand => new(ExitGate.BoxPos.x + ExitGate.LeverPivotInBox.x + 0.4f, 0f, 0.58f);
        /// <summary>He leaves the corner; the last metres of the way to the bot are a run.</summary>
        const float CreepFrom = 12.9f, RushDist = 1.5f;
        /// <summary>From the body to the plank: sets off, stands at it (a breath before the kick).</summary>
        const float PlankWalk = BreakInTimeline.KillerUp + 0.25f, PlankArrive = BreakInTimeline.Kick - 0.55f;
        /// <summary>The walk to the box: a steady brisk pace (m/s), easing in and out over <see cref="WalkEase"/> s, arriving
        /// just as the hand goes for the lever (no standing about), the last steps turning him to the box.</summary>
        const float WalkSpeed = 1.9f, WalkEase = 0.35f;
        static float ArriveAt => BreakInTimeline.LeverBase + IntroTimeline.Reach - 0.25f;
        float WalkDist => new Vector2(BoxStand.x - KickStand.x, BoxStand.z - KickStand.z).magnitude;
        /// <summary>He sets off for the box (watches the shutter come down first).</summary>
        float BoxWalk => Mathf.Max(BreakInTimeline.Impact + 0.45f, ArriveAt - (WalkDist / WalkSpeed + WalkEase));

        /// <summary>A walk of <paramref name="d"/> m from t0 to t1: distance and speed at <paramref name="t"/> (a trapezoid of speed, so the legs match).</summary>
        static void Trapezoid(float t, float t0, float t1, float d, float ease, out float s, out float v)
        {
            float T = Mathf.Max(0.1f, t1 - t0), e = Mathf.Min(ease, T * 0.4f);
            float vmax = d / (T - e);
            float u = Mathf.Clamp(t - t0, 0f, T);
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
            float want, turn = 160f;
            _killer.Crouch = 0f;
            _killer.Running = false;
            Vector3 a = KillA;
            if (t < CreepFrom)
            {
                pos = Lurk;
                want = YawOf(new Vector3(0f, 0f, -0.5f) - Lurk) + 6f * Mathf.Sin(t * 0.3f);
                _killer.Crouch = 1f;
            }
            else if (t < BreakInTimeline.Leap)
            {
                // out of the corner straight at the bot's back: careful steps (a pause in the middle of each), then the run
                float creep = Vector3.Distance(Lurk, KillK) - RushDist, s;
                if (t < BreakInTimeline.Rush)
                {
                    float k = Mathf.InverseLerp(CreepFrom, BreakInTimeline.Rush, t);
                    s = creep * Mathf.Clamp01(k + 0.02f * Mathf.Sin(k * Mathf.PI * 2f * 6f));
                    vel = a * creep / (BreakInTimeline.Rush - CreepFrom) * (1f + 0.6f * Mathf.Cos(k * Mathf.PI * 2f * 6f));
                    _killer.Crouch = 1f;
                }
                else
                {
                    s = creep + RushDist * Mathf.InverseLerp(BreakInTimeline.Rush, BreakInTimeline.Leap, t);
                    vel = a * RushDist / (BreakInTimeline.Leap - BreakInTimeline.Rush);
                    _killer.Crouch = 1f - CineKit.S(t, BreakInTimeline.Rush, BreakInTimeline.Rush + 0.12f);
                    _killer.Running = true;
                }
                pos = Lurk + a * s;
                want = YawOf(a);
                turn = 300f;
            }
            else if (t < BreakInTimeline.KillerUp)
            {
                // the kill: his root stays where he leapt from, the pose carries him onto the bot
                pos = KillK;
                want = _killerYaw = YawOf(a);
            }
            else if (t < BoxWalk)
            {
                // off the body, round to the gate, to the plank; facing the street, the plank in front of him
                Vector3 from = KillStand, d = KickStand - from;
                float len = d.magnitude;
                Trapezoid(t, PlankWalk, PlankArrive, len, WalkEase, out float s, out float v);
                pos = from + d / len * s;
                vel = d / len * v;
                want = t < PlankArrive - 0.3f ? YawOf(d) : 180f;
                turn = 340f;
            }
            else if (t < ArriveAt)
            {
                Trapezoid(t, BoxWalk, ArriveAt, WalkDist, WalkEase, out float s, out float v);
                Vector3 dir = (BoxStand - KickStand).normalized;
                pos = KickStand + dir * s;
                vel = dir * v;
                // the last steps swing him round to face the box
                want = t < ArriveAt - 0.45f ? YawOf(dir) : 180f;
                turn = 300f;
            }
            else
            {
                pos = BoxStand;
                want = 180f;
                turn = 300f;
                if (tau >= IntroTimeline.TurnToCamera) want = YawOf(_g.transform.InverseTransformPoint(LaughCamPos) - pos);
                if (tau >= IntroTimeline.ShotD) want = YawOf(new Vector3(0f, 0f, 0.6f) - pos);
            }
            _killerYaw = t < 0.05f ? want : Mathf.MoveTowardsAngle(_killerYaw, want, turn * dt);
            _killer.Drive(_g.Local(pos), WorldYaw(_killerYaw), _g.LocalDir(vel));
            _killerT = t;
            _bladeW = 0f;
            _killer.Tick(dt);
            UpdateKnife(t);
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
            if (t < BreakInTimeline.Leap)
            {
                // lurking and creeping: low, the chest forward, watching; breathing. The run: the knife drawn back
                float rush = CineKit.S(t, BreakInTimeline.Rush, BreakInTimeline.Rush + 0.14f);
                if (rush < 1f) p = BreakInPoses.Sneak(p, 1f - rush, t);
                if (rush > 0f)
                {
                    p.Torso = p.Torso * Quaternion.Euler(15f * rush, 0f, 0f);
                    var k = p;
                    k.SolveArm(0, p.TorsoPoint(new Vector3(0.32f, 0.52f, -0.1f)), new Vector3(1f, -0.3f, -0.8f));
                    CharacterPose.LerpArm(ref p, k, 0, rush);
                }
                return p;
            }
            if (t < BreakInTimeline.KillerUp)
                return _killer.Actions.PounceSeekerPose(cur, t - BreakInTimeline.Leap, _bot != null ? _bot.P.Body : null, out _blade, out _bladeW);
            // a slow tilt of the head at the plank before the kick, then the kick
            if (t > PlankArrive - 0.1f && t < BoxWalk)
            {
                float tilt = CineKit.S(t, PlankArrive - 0.1f, PlankArrive + 0.2f);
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
