using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>The camera's first person at the lock, and the old intro's lever shots at the end.</summary>
    public sealed partial class BreakInDirector
    {
        float _fpYaw, _fpPitch;
        bool _fpInit;

        /// <summary>
        /// The eyes of a stand-in for a first-person view: above the neck and a little forward along the head's heading
        /// (not its pitch: a head bowed over the lock would put the lens inside the shutter).
        /// </summary>
        public static Vector3 CineEye(Transform head) => head.position + Quaternion.Euler(0f, head.eulerAngles.y, 0f) * new Vector3(0f, 0.25f, 0.1f);

        /// <summary>Through the eyes: the own stand-in's (its head hidden), or the killer's in the dark corner.</summary>
        void FirstPerson(float t, float dt, out Vector3 pos, out Quaternion rot, out float fov)
        {
            Transform head;
            Vector3 focus;
            if (_eyes != null)
            {
                head = _eyes.P.Body.Head;
                focus = _eyes.Focus;
                // the picker's eyes narrow onto the lock in his hands
                fov = _eyes.Picker ? Mathf.Lerp(74f, 52f, CineKit.S(t, 0.2f, 0.8f) * (1f - CineKit.S(t, BreakInTimeline.PickEnd + 0.2f, BreakInTimeline.LockOut + 0.2f))) : 74f;
            }
            else
            {
                head = _killer.Body.Head;
                // the strip of street light under the shutter, the legs, the bodies coming up; the plank
                int n = _cast.Count;
                float bar = BreakInTimeline.Bar(t, n);
                focus = _g.Local(new Vector3(-_side * 0.3f, Mathf.Clamp(bar * 0.6f + 0.25f, 0.25f, 1.3f), -0.3f));
                if (t > BreakInTimeline.WedgeAt(n) - 0.3f) focus = Vector3.Lerp(focus, _g.Local(new Vector3(_plankX, 1.2f, -0.25f)), CineKit.S(t, BreakInTimeline.WedgeAt(n) - 0.3f, BreakInTimeline.WedgeAt(n) + 0.2f));
                fov = 52f;
            }
            pos = CineEye(head);
            // the picker leans back from his hands a little: the fists, the picks and the lock all in view
            if (_eyes != null && _eyes.Picker && t < BreakInTimeline.LockOut + 0.2f)
                pos += Quaternion.Euler(0f, head.eulerAngles.y, 0f) * new Vector3(0f, 0.05f, -0.12f) * CineKit.S(t, 0.1f, 0.5f);
            Vector3 to = focus - pos;
            float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            if (!_fpInit)
            {
                _fpInit = true;
                _fpYaw = yaw;
                _fpPitch = pitch;
                if (!_fadeIn && _me != null)
                {
                    // straight on from the arrival's last frame
                    var e = ArrivalDirector.LastCamRot.eulerAngles;
                    _fpYaw = e.y;
                    _fpPitch = e.x > 180f ? e.x - 360f : e.x;
                }
            }
            float a = 1f - Mathf.Exp(-dt * (_eyes != null && _eyes.Picker ? 9f : 5.5f));
            _fpYaw = Mathf.LerpAngle(_fpYaw, yaw, a);
            _fpPitch = Mathf.Lerp(_fpPitch, pitch, a);
            // hands working / heaving shake the view; the killer breathes
            float strain = t > BreakInTimeline.Heave && t < BreakInTimeline.HeaveTop && _eyes != null && _eyes.Lifter ? 1f : 0f;
            float breathe = _eyes == null ? 0.6f * Mathf.Sin(t * 1.9f) : 0.25f * Mathf.Sin(t * 1.4f);
            float roll = strain * 1.1f * Mathf.Sin(t * 23f) + (_eyes == null ? 1.5f * Mathf.Sin(t * 0.7f) : 0f);
            rot = Quaternion.Euler(_fpPitch + breathe + strain * 0.6f * Mathf.Sin(t * 31f), _fpYaw, roll);
        }

        /// <summary>The old intro's lever close-up and the laugh, then the shut gate (tau = the old intro's clock).</summary>
        void LeverShots(float t, out Vector3 pos, out Vector3 look, out float fov)
        {
            float tau = BreakInTimeline.Tau(t);
            if (tau < IntroTimeline.ShotC)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tau - IntroTimeline.ShotB) / (IntroTimeline.Snap - IntroTimeline.ShotB)));
                float after = CineKit.S(tau, IntroTimeline.Snap + 0.02f, IntroTimeline.ShotC);
                float lx = ExitGate.BoxPos.x + ExitGate.LeverPivotInBox.x;
                Vector3 head = _killer.Body.Head.position;
                Vector3 pivot = _g.Local(new Vector3(lx, ExitGate.BoxPos.y + ExitGate.LeverPivotInBox.y, ExitGate.LeverPivotInBox.z));
                pos = _g.Local(Vector3.Lerp(new Vector3(lx - 1.3f, 1.42f, 0.52f), new Vector3(lx - 1.15f, 1.4f, 0.5f), k));
                pos = Vector3.Lerp(pos, _g.Local(new Vector3(lx - 1.5f, 1.55f, 0.8f)), after);
                look = Vector3.Lerp(pivot, head, 0.3f);
                look = Vector3.Lerp(look, Vector3.Lerp(FistWorld, head, 0.45f), after);
                fov = Mathf.Lerp(42f, 44f, after);
            }
            else if (tau < IntroTimeline.ShotD)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tau - IntroTimeline.ShotC) / (IntroTimeline.ShotD - IntroTimeline.ShotC)));
                Vector3 head = _killer.Body.Head.position + Vector3.up * 0.05f;
                pos = Vector3.Lerp(LaughCamPos, Vector3.Lerp(LaughCamPos, head, 0.12f), k);
                look = Vector3.Lerp(head + Vector3.down * 0.2f, FistWorld, 0.3f);
                fov = Mathf.Lerp(46f, 42f, k);
            }
            else
            {
                // the shut gate from further in, over the body left on the floor
                float k = CineKit.S(t, BreakInTimeline.ShotEnd, BreakInTimeline.Length);
                pos = _g.Local(Vector3.Lerp(new Vector3(_side * 0.2f, 1.7f, 7.6f), new Vector3(_side * 0.3f, 1.8f, 8.3f), k));
                look = _g.Local(new Vector3(-0.3f, 0.6f, 0f));
                fov = 50f;
            }
        }
    }
}
