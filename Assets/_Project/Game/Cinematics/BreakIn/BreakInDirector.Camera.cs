using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The camera: first person for everybody at the lock (each through the own stand-in's eyes; the killer, and
    /// anybody not in the group, through the killer's eyes from his dark corner inside), then the shots. The group
    /// shots are fitted to the figures: the camera sits as close as the shot allows with every one of them in the
    /// frame (sixteen fill a wide shot), but never closer than a medium shot (one or two do not end up in a close-up).
    /// </summary>
    public sealed partial class BreakInDirector
    {
        float _fpYaw, _fpPitch;
        bool _fpInit;
        float _fitDist = -1f;
        Vector3 _fitAim;
        int _shot = -1;
        readonly List<Vector3> _pts = new();

        void UpdateCamera(float t, float dt)
        {
            int shot = ShotOf(t);
            bool cut = shot != _shot;
            _shot = shot;
            Vector3 pos, look;
            float fov;
            if (shot == 0)
            {
                FirstPerson(t, dt, out pos, out var rot, out fov);
                _cam.Set(pos, rot, fov);
                Frame(t, 0.35f);
                return;
            }
            Vector3 L(Vector3 p) => _g.Local(p);
            switch (shot)
            {
                case 10: // H1: high behind the van: the front row heaves the shutter up, the street light under it
                    Fitted(t, dt, cut, new Vector3(-_side * 0.12f, -0.47f, 1f), 54f, 3.6f, 1f, out pos, out look, out fov, false, false, false);
                    break;
                case 11: // H2: the plank swung up and jammed under the bar, the shutter sinks onto it
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotH2, BreakInTimeline.FirstPersonEnd + 3.45f);
                    // high behind him over the van's roof: the plank's top swung up under the bar (over his head), the shutter sinking onto it
                    pos = L(Vector3.Lerp(new Vector3(_plankX - _side * 0.5f, 2.95f, -3.7f), new Vector3(_plankX - _side * 0.45f, 2.8f, -3.3f), k));
                    look = L(new Vector3(_plankX, Mathf.Lerp(1.2f, 1.5f, k), -0.3f));
                    fov = 46f;
                    break;
                }
                case 1: // E1: inside, low, on the killer's side (his corner stays out of the frame): they come in under the propped shutter, black against the street
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotE1, BreakInTimeline.ShotE2);
                    // beside their way in (nobody walks through the lens)
                    pos = L(Vector3.Lerp(new Vector3(_side * 4.7f, 0.95f, 3.5f), new Vector3(_side * 4.5f, 1.0f, 3.1f), k));
                    look = Vector3.Lerp(L(new Vector3(-_side * 0.3f, 1.2f, 0f)), GroupCentre(false) + Vector3.up * 1.1f, 0.4f);
                    fov = 50f;
                    break;
                }
                case 2: // E2: alongside them as they go deep, the beams sweeping
                    Fitted(t, dt, cut, new Vector3(_side, -0.3f, 0.42f), 46f, 4.4f, 1f, out pos, out look, out fov);
                    break;
                case 3: // E3: in front of them deep inside, the light of the street far behind them
                    Fitted(t, dt, cut, new Vector3(0.28f, -0.16f, -1f), 44f, 4.8f, Mathf.Lerp(1.08f, 1f, CineKit.S(t, BreakInTimeline.ShotE3, BreakInTimeline.ShotK1)), out pos, out look, out fov, false, true);
                    break;
                case 4: // K1: low by the opening: something moves in the dark corner and creeps towards the plank
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotK1, BreakInTimeline.ShotK2);
                    pos = L(Vector3.Lerp(new Vector3(-_side * 1.4f, 0.6f, 3.0f), new Vector3(-_side * 1.0f, 0.62f, 2.6f), k));
                    Vector3 chest = _killer.transform.position + Vector3.up * 0.9f;
                    look = Vector3.Lerp(chest, L(new Vector3(_plankX, 0.9f, -0.2f)), 0.3f);
                    fov = 36f;
                    break;
                }
                case 5: // K2: him in profile at the plank: the wind-up, the kick, the shutter crashing down behind it
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotK2, BreakInTimeline.Kick);
                    float sx = -_side; // from the side of the gate's middle (his other side is the wall's corner)
                    pos = L(Vector3.Lerp(new Vector3(_plankX + sx * 2.9f, 1.05f, 1.3f), new Vector3(_plankX + sx * 2.6f, 0.95f, 1.05f), k));
                    look = L(new Vector3(_plankX + sx * 0.1f, Mathf.Lerp(1.1f, 0.95f, k), 0.0f));
                    fov = 54f;
                    break;
                }
                case 6: // S1: the group from the gate side: they spin round at the bang
                    Fitted(t, dt, cut, new Vector3(-0.12f, -0.13f, 1f), 46f, 4.2f, 1f, out pos, out look, out fov);
                    break;
                case 7: // S2: higher and wider: they scatter into the dark
                    Fitted(t, dt, cut, new Vector3(0.05f, -0.36f, 1f), 50f, 5.2f, Mathf.Lerp(1f, 1.12f, CineKit.S(t, BreakInTimeline.ShotS2, BreakInTimeline.ShotL0)), out pos, out look, out fov, true);
                    break;
                case 8: // L0: the killer turns from the shut gate and goes to the box
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotL0, BreakInTimeline.ShotL1);
                    pos = L(Vector3.Lerp(new Vector3(-1.2f, 1.5f, 4.6f), new Vector3(-2.0f, 1.45f, 4.0f), k));
                    look = Vector3.Lerp(_killer.transform.position + Vector3.up * 1.15f, _g.BoxWorld, 0.25f);
                    fov = 48f;
                    break;
                }
                default:
                    LeverShots(t, out pos, out look, out fov);
                    break;
            }
            _cam.LookAt(pos, look, fov);
            Frame(t, 1f);
        }

        int ShotOf(float t)
        {
            if (t < BreakInTimeline.FirstPersonEnd) return 0;
            if (t < BreakInTimeline.ShotH2) return 10;
            if (t < BreakInTimeline.ShotE1) return 11;
            if (t < BreakInTimeline.ShotE2) return 1;
            if (t < BreakInTimeline.ShotE3) return 2;
            if (t < BreakInTimeline.ShotK1) return 3;
            if (t < BreakInTimeline.ShotK2) return 4;
            if (t < BreakInTimeline.ShotS1) return 5;
            if (t < BreakInTimeline.ShotS2) return 6;
            if (t < BreakInTimeline.ShotL0) return 7;
            if (t < BreakInTimeline.ShotL1) return 8;
            return 9;
        }

        void Frame(float t, float bars)
        {
            _cam.ShakeAmount = BreakInTimeline.Shake(t);
            _cam.Bars = Mathf.Lerp(_cam.Bars, bars, 0.15f) * Mathf.Clamp01((BreakInTimeline.Length - t) / 0.45f);
            float fadeIn = _fadeIn ? 1f - Mathf.Clamp01((_t - _t0) / 0.45f) : 0f;
            float fadeOut = Mathf.Clamp01((t - BreakInTimeline.FadeOut) / (BreakInTimeline.Length - BreakInTimeline.FadeOut));
            _cam.Fade = Mathf.Max(fadeIn, fadeOut);
            float title = Mathf.Clamp01((t - BreakInTimeline.TitleIn) / 0.3f) * (1f - Mathf.Clamp01((t - BreakInTimeline.FadeOut - 0.1f) / 0.3f));
            _cam.TitleGroup.alpha = title;
            if (title > 0f && _cam.Title.text.Length == 0)
            {
                _cam.Title.text = "BRAMA ZAMKNIĘTA";
                _cam.Sub.text = _seeker ? "Nikt stąd nie wyjdzie." : "Schowaj się. Szybko.";
                if (_seeker) _cam.Sub.color = CineStyle.SeekerAccent;
            }
        }

        Vector3 GroupCentre(bool deep)
        {
            Vector3 c = Vector3.zero;
            foreach (var h in _cast) c += h.P.transform.position;
            return _cast.Count > 0 ? c / _cast.Count : _g.Local(deep ? DeepCentre : Vector3.zero);
        }

        /// <summary>
        /// A group shot from direction <paramref name="viewLocal"/> (gate space): aimed at the middle of the figures, as
        /// close as it can be with all of them inside the frame (heads and feet, under the bars), never closer than
        /// <paramref name="minDist"/>; eased between frames, snapped on the cut. <paramref name="freeze"/> keeps the
        /// framing of the cut (they run out of it), <paramref name="places"/> frames their places deep inside.
        /// </summary>
        void Fitted(float t, float dt, bool cut, Vector3 viewLocal, float vfov, float minDist, float scale, out Vector3 pos, out Vector3 look, out float fov, bool freeze = false, bool places = false, bool inside = true)
        {
            Quaternion rot = Quaternion.LookRotation(_g.LocalDir(viewLocal.normalized));
            _pts.Clear();
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            foreach (var h in _cast)
            {
                // (places: where they are going to stand, so the last ones still coming do not pull the lens back)
                Vector3 f = places ? _g.Local(h.Deep) : h.P.transform.position;
                foreach (var q in new[] { f, f + Vector3.up * 1.85f })
                {
                    _pts.Add(q + rot * Vector3.right * 0.32f);
                    _pts.Add(q - rot * Vector3.right * 0.32f);
                    lo = Vector3.Min(lo, q);
                    hi = Vector3.Max(hi, q);
                }
            }
            Vector3 aim = _pts.Count > 0 ? (lo + hi) * 0.5f : _g.Local(DeepCentre + Vector3.up);
            float aspect = Mathf.Max(1f, _cam.Cam.aspect);
            float tv = Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad) * (1f - 0.21f - 0.06f), th = Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad) * aspect * (1f - 0.08f);
            Vector3 r = rot * Vector3.right, u = rot * Vector3.up, fw = rot * Vector3.forward;
            float need = 0f;
            foreach (var q in _pts)
            {
                Vector3 v = q - aim;
                float z = Vector3.Dot(v, fw);
                need = Mathf.Max(need, Mathf.Abs(Vector3.Dot(v, r)) / th - z, Mathf.Abs(Vector3.Dot(v, u)) / tv - z);
            }
            float want = Mathf.Max(minDist, need) * scale;
            // never behind a wall, a column or a barrier: in front of whatever is between the group and the lens
            if (Physics.SphereCast(aim, 0.25f, -fw, out var block, want, ~(1 << 9), QueryTriggerInteraction.Ignore)
                && block.collider.GetComponentInParent<Net.NetPlayer>() == null)
                want = Mathf.Max(1.6f, block.distance - 0.2f);
            if (cut || _fitDist < 0f) { _fitDist = want; _fitAim = aim; }
            else if (!freeze)
            {
                float a = 1f - Mathf.Exp(-dt * 2.5f);
                _fitDist = Mathf.Lerp(_fitDist, want, a);
                _fitAim = Vector3.Lerp(_fitAim, aim, a);
            }
            else _fitDist = Mathf.Lerp(_fitDist, _fitDist * scale / Mathf.Max(0.01f, _lastScale), 1f);
            _lastScale = scale;
            look = _fitAim;
            pos = _fitAim - fw * _fitDist;
            // under the ceiling's beams (they hang to ~2.55 m)
            float ceiling = _g.transform.position.y + 2.2f;
            if (inside && pos.y > ceiling) pos.y = ceiling;
            fov = vfov;
        }

        float _lastScale = 1f;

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
                float k = CineKit.S(t, BreakInTimeline.ShotEnd, BreakInTimeline.Length);
                pos = _g.Local(Vector3.Lerp(new Vector3(0.9f, 1.05f, 4.9f), new Vector3(1.2f, 1.25f, 6.0f), k));
                look = _g.Local(new Vector3(-0.45f, 1.15f, 0f));
                fov = 54f;
            }
        }
    }
}
