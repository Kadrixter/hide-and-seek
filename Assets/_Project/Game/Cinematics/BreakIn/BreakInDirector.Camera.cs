using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The camera: first person for everybody at the lock (each through the own stand-in's eyes; the killer, and
    /// anybody not in the group, through the killer's eyes from his dark corner inside), then the shots. The group
    /// shots are fitted to the figures: the camera sits as close as the shot allows with every one of them in the
    /// frame (sixteen fill a wide shot), but never closer than a medium shot (one or two do not end up in a close-up).
    /// The first person and the lever shots: BreakInDirector.CameraEyes.cs.
    /// </summary>
    public sealed partial class BreakInDirector
    {
        float _fitDist = -1f;
        Vector3 _fitAim;
        int _shot = -1;
        readonly List<Vector3> _pts = new();

        /// <summary>The shots (see <see cref="BreakInTimeline"/>).</summary>
        const int SFp = 0, SE1 = 1, SE2 = 2, SE3 = 3, SB1 = 4, SR1 = 5, SC1 = 6, SS = 7, SK0 = 8, SK2 = 9, SH1 = 10, SH2 = 11, SL0 = 12, SL0b = 13, SLever = 14, SB2 = 15;

        void UpdateCamera(float t, float dt)
        {
            int shot = ShotOf(t);
            bool cut = shot != _shot;
            _shot = shot;
            Vector3 pos, look;
            float fov;
            if (shot == SFp)
            {
                FirstPerson(t, dt, out pos, out var rot, out fov);
                _cam.Set(pos, rot, fov);
                Frame(t, 0.35f);
                return;
            }
            Vector3 L(Vector3 p) => _g.Local(p);
            switch (shot)
            {
                case SH1: // high behind the van: the front row heaves the shutter up, the street light under it
                    Fitted(t, dt, cut, new Vector3(-_side * 0.12f, -0.47f, 1f), 54f, 3.6f, 1f, out pos, out look, out fov, false, false, false, true);
                    break;
                case SH2: // the plank swung up and jammed under the bar, the shutter sinks onto it
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotH2, BreakInTimeline.FirstPersonEnd + 3.45f);
                    // high behind him over the van's roof: the plank's top swung up under the bar (over his head), the shutter sinking onto it
                    pos = L(Vector3.Lerp(new Vector3(_plankX - _side * 0.5f, 2.95f, -3.7f), new Vector3(_plankX - _side * 0.45f, 2.8f, -3.3f), k));
                    look = L(new Vector3(_plankX, Mathf.Lerp(1.2f, 1.5f, k), -0.3f));
                    fov = 46f;
                    break;
                }
                case SE1: // inside, low, on the killer's side (his corner stays out of the frame): they come in under the propped shutter, black against the street
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotE1, BreakInTimeline.ShotE2);
                    // beside their way in (nobody walks through the lens)
                    pos = L(Vector3.Lerp(new Vector3(_side * 4.7f, 0.95f, 3.5f), new Vector3(_side * 4.5f, 1.0f, 3.1f), k));
                    look = Vector3.Lerp(L(new Vector3(-_side * 0.3f, 1.2f, 0f)), GroupCentre(false) + Vector3.up * 1.1f, 0.4f);
                    fov = 50f;
                    break;
                }
                case SE2: // alongside them as they go deep, the beams sweeping
                    Fitted(t, dt, cut, new Vector3(_side, -0.3f, 0.42f), 46f, 4.4f, 1f, out pos, out look, out fov);
                    break;
                case SE3: // in front of them deep inside, the light of the street far behind them (and the last one, left there)
                    Fitted(t, dt, cut, new Vector3(0.28f, -0.16f, -1f), 44f, 4.8f, Mathf.Lerp(1.08f, 1f, CineKit.S(t, BreakInTimeline.ShotE3, BreakInTimeline.ShotB1)), out pos, out look, out fov, false, true);
                    break;
                case SB1: // the bot alone by the gate, busy with his lamp; the dark corner behind him moves
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotB1, BreakInTimeline.ShotB2);
                    Vector3 v = KillV, a = KillA, d = KillDeep;
                    pos = L(Vector3.Lerp(v + a * 3.55f + d * 1.3f, v + a * 3.3f + d * 1.15f, k) + Vector3.up * 1.2f);
                    look = L(v - a * 0.35f + Vector3.up * 1.12f);
                    fov = 40f;
                    break;
                }
                case SB2: // from the side, against the street: he turns round, the run, the leap, the two of them down on the floor
                {
                    float fall = CineKit.S(t, BreakInTimeline.KillTackle - 0.1f, BreakInTimeline.KillLand);
                    Vector3 v = KillV, a = KillA, d = KillDeep;
                    pos = L(v + a * Mathf.Lerp(0.9f, 1.15f, fall) + d * 3.0f + Vector3.up * Mathf.Lerp(0.85f, 0.7f, fall));
                    look = L(Vector3.Lerp(v + a * 0.05f + Vector3.up * 0.98f, v + a * 0.75f + Vector3.up * 0.45f, fall));
                    fov = 50f;
                    break;
                }
                case SR1: // the group from the gate side: they spin round at the scream (the lens stays clear of the kill)
                    Fitted(t, dt, cut, new Vector3(-0.12f, -0.13f, 1f), 46f, 4.2f, 1f, out pos, out look, out fov, false, false, true, false, KillV.z + 2.8f);
                    break;
                case SC1: // the kill from close, low beside them on his knife side: the blade up and down, the street behind
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotC1, BreakInTimeline.ShotS);
                    pos = L(KillBody + KillDeep * Mathf.Lerp(2.8f, 2.55f, k) + KillA * 0.8f + Vector3.up * 0.42f);
                    look = L(KillBody - KillA * 0.1f + Vector3.up * 0.7f);
                    fov = 42f;
                    break;
                }
                case SS: // over the killer on the body: the others run for the dark
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotS, BreakInTimeline.ShotK0);
                    Vector3 m = KillMount, away = m - DeepCentre;
                    away.y = 0f;
                    away.Normalize();
                    pos = L(m + away * Mathf.Lerp(2.8f, 3.05f, k) + new Vector3(_side * 0.95f, 1.65f, 0f));
                    look = L(Vector3.Lerp(m + Vector3.up * 0.9f, DeepCentre + Vector3.up * 0.9f, 0.78f));
                    fov = 42f;
                    break;
                }
                case SK0: // low by the dead one's head: he gets up over him against the street, turns and goes for the plank
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotK0, BreakInTimeline.ShotK2);
                    pos = L(KillV + KillA * 1.9f + KillDeep * 2.2f + Vector3.up * 0.3f);
                    look = Vector3.Lerp(KillerChest, L(new Vector3(_plankX, 1.1f, -0.2f)), 0.2f + 0.2f * k);
                    fov = 46f;
                    break;
                }
                case SK2: // him in profile at the plank: the wind-up, the kick, the shutter crashing down behind it
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotK2, BreakInTimeline.Kick);
                    float sx = -_side; // from the side of the gate's middle (his other side is the wall's corner)
                    pos = L(Vector3.Lerp(new Vector3(_plankX + sx * 2.9f, 1.05f, 1.3f), new Vector3(_plankX + sx * 2.6f, 0.95f, 1.05f), k));
                    look = L(new Vector3(_plankX + sx * 0.1f, Mathf.Lerp(1.1f, 0.95f, k), 0.0f));
                    fov = 54f;
                    break;
                }
                case SL0: // from inside, high: the shut gate, the body on the floor, he walks along the shutter to the box
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotL0, BreakInTimeline.ShotL0b);
                    pos = L(Vector3.Lerp(new Vector3(_side * 1.9f, 2.0f, 8.1f), new Vector3(_side * 1.6f, 1.95f, 7.6f), k));
                    Vector3 on = Vector3.Lerp(_killer.transform.position, L(new Vector3(-0.6f, 0f, 0f)), 0.5f);
                    look = new Vector3(on.x, _g.transform.position.y + 0.7f, on.z);
                    fov = 50f;
                    break;
                }
                case SL0b: // the killer comes along the shut gate to the box
                {
                    float k = CineKit.S(t, BreakInTimeline.ShotL0b, BreakInTimeline.ShotL1);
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

        static int ShotOf(float t)
        {
            if (t < BreakInTimeline.FirstPersonEnd) return SFp;
            if (t < BreakInTimeline.ShotH2) return SH1;
            if (t < BreakInTimeline.ShotE1) return SH2;
            if (t < BreakInTimeline.ShotE2) return SE1;
            if (t < BreakInTimeline.ShotE3) return SE2;
            if (t < BreakInTimeline.ShotB1) return SE3;
            if (t < BreakInTimeline.ShotB2) return SB1;
            if (t < BreakInTimeline.ShotR1) return SB2;
            if (t < BreakInTimeline.ShotC1) return SR1;
            if (t < BreakInTimeline.ShotS) return SC1;
            if (t < BreakInTimeline.ShotK0) return SS;
            if (t < BreakInTimeline.ShotK2) return SK0;
            if (t < BreakInTimeline.ShotL0) return SK2;
            if (t < BreakInTimeline.ShotL0b) return SL0;
            if (t < BreakInTimeline.ShotL1) return SL0b;
            return SLever;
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

        /// <summary>The middle of the group (world; the bot left behind does not count unless he is all there is).</summary>
        Vector3 GroupCentre(bool deep)
        {
            Vector3 c = Vector3.zero;
            int n = 0;
            foreach (var h in _cast)
                if (!h.Bot || _cast.Count == 1) { c += h.P.transform.position; n++; }
            return n > 0 ? c / n : _g.Local(deep ? DeepCentre : Vector3.zero);
        }

        /// <summary>
        /// A group shot from direction <paramref name="viewLocal"/> (gate space): aimed at the middle of the figures, as
        /// close as it can be with all of them inside the frame (heads and feet, under the bars), never closer than
        /// <paramref name="minDist"/>; eased between frames, snapped on the cut. <paramref name="freeze"/> keeps the
        /// framing of the cut (they run out of it), <paramref name="places"/> frames their places deep inside,
        /// <paramref name="bot"/> counts the bot in (outside the gate he is one of them; inside he is left behind),
        /// <paramref name="nearZ"/> keeps the lens that deep in the garage (gate space; the view widens instead).
        /// </summary>
        void Fitted(float t, float dt, bool cut, Vector3 viewLocal, float vfov, float minDist, float scale, out Vector3 pos, out Vector3 look, out float fov,
            bool freeze = false, bool places = false, bool inside = true, bool bot = false, float nearZ = float.NegativeInfinity)
        {
            Quaternion rot = Quaternion.LookRotation(_g.LocalDir(viewLocal.normalized));
            _pts.Clear();
            Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
            foreach (var h in _cast)
            {
                if (h.Bot && !bot && _cast.Count > 1) continue;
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
            // no nearer the gate than nearZ: stay there and open the lens up
            Vector3 aimG = _g.transform.InverseTransformPoint(aim), fwG = _g.transform.InverseTransformDirection(fw);
            if (fwG.z > 0.2f && aimG.z - fwG.z * want < nearZ)
            {
                float room = Mathf.Max(2.5f, (aimG.z - nearZ) / fwG.z);
                if (room < want)
                {
                    vfov = Mathf.Min(72f, 2f * Mathf.Atan(Mathf.Tan(vfov * 0.5f * Mathf.Deg2Rad) * want / room) * Mathf.Rad2Deg);
                    want = room;
                }
            }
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
    }
}
