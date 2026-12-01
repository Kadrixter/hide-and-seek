using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Game.Escape;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The killer in the getaway film: walks out of the dark of the garage while the starter grinds (unseen until the
    /// end of it), stands in the gate when the headlamps flare up, points the knife and runs at the van as it backs
    /// off; slaps the bonnet if he reaches it, stops at the boundary line (the seekers' wall) and stands there, the
    /// knife on them, breathing hard, until the van is gone - then turns his head to the camera.
    /// </summary>
    public sealed partial class GetawayDirector
    {
        CinePuppet _killer;
        Light _killerLight;
        float _kYaw, _kSpeed, _slapAt = -1f;
        int _kMode; // 0 hidden, 1 walking out, 2 in the lamps, 3 running, 4 at the line
        Vector3 _kPos;

        static readonly Vector3 KillerFrom = new(0.9f, 0f, 13.5f), KillerStop = new(1.35f, 0f, 1.7f);
        const float KillerWalkFrom = 1.5f, LineStopZ = EscapeTimeline.SeekerWallZ + 0.12f;

        void BuildKiller()
        {
            var pl = _pack.Killer != ulong.MaxValue ? NetPlayer.Find(_pack.Killer) : null;
            if (pl == null && GetawayTestFlags.Fill > 0)
                _killer = CinePuppet.Create("Puppet_Killer", transform, G(KillerFrom), 180f, 3, "", null, 0);
            else if (pl != null) _killer = CinePuppet.Of(pl, transform, G(KillerFrom), 180f, 0);
            if (_killer == null) return;
            _killer.Actions.SetHeldItem(HeldItem.Knife);
            _killer.Pose = KillerPose;
            _killer.PoseWeight = 1f;
            _killer.gameObject.SetActive(false);
            _kPos = G(KillerFrom);
            _kYaw = _g.transform.eulerAngles.y + 180f;
            // a faint cold light on him: a shape in the dark, then the lamps do the rest
            _killerLight = new GameObject("KillerRim").AddComponent<Light>();
            _killerLight.transform.SetParent(transform, false);
            _killerLight.type = LightType.Point;
            _killerLight.range = 3.2f;
            _killerLight.color = new Color(0.55f, 0.65f, 1f);
            _killerLight.shadows = LightShadows.None;
            _killerLight.intensity = 0f;
        }

        Vector3 NosePoint => V(new Vector3(-0.2f, 0f, VanModel.BumperF + 0.32f));

        void UpdateKiller(float t, float dt)
        {
            if (_killer == null) return;
            float caught = GetawayTimeline.CatchAt(C);
            if (t < KillerWalkFrom) { _kMode = 0; return; }
            if (!_killer.gameObject.activeSelf) _killer.gameObject.SetActive(true);
            if (t < caught - 0.12f)
            {
                // a slow, sure walk out of the dark towards the gate
                _kMode = 1;
                float k = Mathf.InverseLerp(KillerWalkFrom, caught - 0.12f, t);
                Vector3 a = G(KillerFrom), b = G(KillerStop);
                _kPos = Vector3.Lerp(a, b, k);
                float v = Vector3.Distance(a, b) / Mathf.Max(0.5f, caught - 0.12f - KillerWalkFrom);
                _kYaw = Mathf.Atan2((b - a).x, (b - a).z) * Mathf.Rad2Deg;
                _killer.Running = false;
                _killer.Drive(_kPos, _kYaw, (b - a).normalized * v);
            }
            else if (t < caught + 0.42f)
            {
                // caught in the lamps: stops dead, then the knife comes up at them
                _kMode = 2;
                _kPos = G(KillerStop);
                _kYaw = Mathf.MoveTowardsAngle(_kYaw, YawTo(_kPos, _van.transform.position), 200f * dt);
                _killer.Running = false;
                _killer.Drive(_kPos, _kYaw, Vector3.zero);
            }
            else
            {
                // runs at the van; slaps the bonnet if he gets there; the line stops him
                Vector3 nose = NosePoint;
                Vector3 to = nose - _kPos;
                to.y = 0f;
                Vector3 local = _g.transform.InverseTransformPoint(_kPos);
                bool atLine = local.z <= LineStopZ + 0.02f;
                float want = atLine ? 0f : _slapAt > 0f && t < _slapAt + 0.3f ? 1.2f : 5.6f;
                _kSpeed = Mathf.MoveTowards(_kSpeed, want, (want > _kSpeed ? 14f : 9f) * dt);
                if (_slapAt < 0f && to.magnitude < 0.6f && t < GetawayTimeline.ReverseEnd(C)) Slap(t);
                Vector3 dir = to.magnitude > 0.05f ? to.normalized : -_g.transform.forward;
                Vector3 next = _kPos + dir * _kSpeed * dt;
                Vector3 nl = _g.transform.InverseTransformPoint(next);
                nl.z = Mathf.Max(nl.z, LineStopZ);
                nl.x = Mathf.Clamp(nl.x, -EscapeTimeline.DriveHalfW + 0.5f, EscapeTimeline.DriveHalfW - 0.5f);
                nl.y = 0f;
                next = _g.transform.TransformPoint(nl);
                Vector3 vel = (next - _kPos) / Mathf.Max(1e-4f, dt);
                _kPos = next;
                _kMode = atLine && _kSpeed < 0.3f ? 4 : 3;
                float face = YawTo(_kPos, _van.transform.position);
                _kYaw = Mathf.MoveTowardsAngle(_kYaw, face, (_kMode == 4 ? 120f : 400f) * dt);
                _killer.Running = _kSpeed > 2.5f;
                _killer.Drive(_kPos, _kYaw, vel);
            }
            _killer.Tick(dt);
            // the cold light rides with him once he is near the gate, stronger in the lamps
            _killerLight.transform.position = _kPos + Vector3.up * 2.0f - _g.transform.forward * 0.8f;
            float near = CineKit.S(t, caught - 1.6f, caught - 0.4f);
            _killerLight.intensity = t >= caught ? 0.2f : 0.45f * near;
        }

        void Slap(float t)
        {
            _slapAt = t;
            Snd(GetawaySounds.Thump, 0.95f, t);
            _rig.Kick(new Vector3(-0.3f, 1.0f, VanModel.BumperF - 0.4f), new Vector3(0f, -0.9f, -0.3f));
            foreach (var r in _riders) if (r.Mode == 4) r.Flinch = Mathf.Max(r.Flinch, 0.85f);
            Debug.Log($"[Getaway] killer slaps the bonnet at t={t:0.00}");
        }

        static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        CharacterPose KillerPose(CharacterPose cur)
        {
            float t = Mathf.Max(0f, _t), caught = GetawayTimeline.CatchAt(C);
            var root = _killer.transform;
            var p = cur;
            if (_kMode == 1)
            {
                // the slow walk: head down a little, shoulders loose, the knife low at the side
                p.Torso = p.Torso * Quaternion.Euler(8f, 0f, 0f);
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(12f, 3f * Mathf.Sin(t * 0.8f), 0f), 0.7f);
                return p;
            }
            Vector3 vanDir = root.InverseTransformDirection(_van.transform.position + Vector3.up * 1.1f - (root.position + Vector3.up * 1.5f));
            if (_kMode == 2)
            {
                // the head comes up into the light, a tilt, the knife points
                float up = CineKit.S(t, caught, caught + 0.2f);
                p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(-4f, 0f, 9f), up);
                return BreakInPoses.Point(p, 0, vanDir, CineKit.S(t, caught + 0.12f, caught + 0.36f));
            }
            if (_kMode == 3)
            {
                p.Torso = p.Torso * Quaternion.Euler(14f, 0f, 0f);
                if (_slapAt > 0f && t < _slapAt + 0.45f)
                {
                    // the left palm comes down flat on the bonnet
                    float k = Mathf.Sin(Mathf.Clamp01((t - _slapAt + 0.12f) / 0.55f) * Mathf.PI);
                    var a = p;
                    a.SolveArm(1, root.InverseTransformPoint(V(new Vector3(-0.3f, 1.02f, VanModel.BumperF - 0.35f))), new Vector3(-1f, -0.4f, -0.3f));
                    CharacterPose.LerpArm(ref p, a, 1, k);
                    p.Torso = p.Torso * Quaternion.Euler(18f * k, 0f, 0f);
                }
                return p;
            }
            // at the line: chest heaving, the knife held out at them, then lowered; a slow look back at the camera at the end
            float heave = Mathf.Sin(t * 6.5f);
            p.PelvisPos += new Vector3(0f, 0.012f * heave, 0f);
            p.Torso = p.Torso * Quaternion.Euler(6f + 3f * heave, 0f, 0f);
            float fade = GetawayTimeline.FadeAt(C);
            float lower = CineKit.S(t, GetawayTimeline.ShotI(C) + 1.2f, GetawayTimeline.ShotI(C) + 2.4f);
            p = BreakInPoses.Point(p, 0, vanDir, 1f - 0.85f * lower);
            p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(-2f, 0f, 14f), lower * 0.6f);
            float look = CineKit.S(t, fade - 1.3f, fade - 0.6f);
            if (look > 0f && _cam != null)
                p.Head = Quaternion.Slerp(p.Head, BreakInPoses.LookRot(p, root.InverseTransformPoint(_cam.transform.position)), look);
            return p;
        }
    }
}
