using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    public sealed partial class ArrivalDirector
    {
        Light _fill, _gateFill, _key;
        AudioSource _engine;
        Vector3 _smoothLook;
        float _fpYaw, _fpPitch;
        bool _fpInit;
        float _engineLogAt;
        readonly System.Collections.Generic.List<Renderer> _lensHidden = new();
        bool _lensClear;

        /// <summary>
        /// The shot from the driveway (ShotB..ShotC): with a big group a waiter stands right in front of the lens. He is
        /// out of the picture for that shot only (it cuts in and out of it, nobody sees him go).
        /// </summary>
        void ClearLens(bool shot, Vector3 lens)
        {
            if (shot == _lensClear) return;
            _lensClear = shot;
            foreach (var r in _lensHidden) if (r != null) r.enabled = true;
            _lensHidden.Clear();
            if (!shot) return;
            foreach (var w in _riders)
            {
                Vector3 d = w.P.transform.position - lens;
                if (!w.Waiter || d.x * d.x + d.z * d.z > 1.5f * 1.5f) continue;
                foreach (var r in w.P.GetComponentsInChildren<Renderer>())
                    if (r.enabled) { r.enabled = false; _lensHidden.Add(r); }
            }
        }

        void UpdateCamera(float t, float dt)
        {
            Vector3 pos, look;
            float fov, shake = 0f;
            Vector3 van = _van.transform.position;
            bool drive = t >= ArrivalTimeline.ShotB && t < ArrivalTimeline.ShotC;
            if (drive != _lensClear)
            {
                _stage.Shot(1, 0.5f, van, out var lens, out _, out _);
                ClearLens(drive, lens);
            }
            if (t < ArrivalTimeline.ShotB)
            {
                _stage.Shot(0, CineKit.S(t, 0f, ArrivalTimeline.ShotB), van, out pos, out look, out fov);
                look = Track(look, dt, t < 0.05f);
                shake = 0.05f;
            }
            else if (t < ArrivalTimeline.ShotC)
            {
                _stage.Shot(1, CineKit.S(t, ArrivalTimeline.ShotB, ArrivalTimeline.ShotC), van, out pos, out look, out fov);
                look = Track(look, dt, Mathf.Abs(t - ArrivalTimeline.ShotB) < 0.05f);
            }
            else if (t < ArrivalTimeline.ShotC2)
            {
                // C1: from the hood through the cracked windscreen: everyone inside looking out at the gate, the
                // engine dies (the van shudders), the dash goes dark
                float k = CineKit.S(t, ArrivalTimeline.ShotC, ArrivalTimeline.ShotC2);
                pos = W(Vector3.Lerp(new Vector3(0.25f, 1.72f, 2.35f), new Vector3(0.2f, 1.7f, 2.25f), k));
                look = W(new Vector3(-0.05f, 1.42f, 0.3f));
                fov = 48f;
                shake = t > ArrivalTimeline.KeyOff && t < ArrivalTimeline.KeyOff + 0.6f ? 0.35f : 0f;
            }
            else if (t < ArrivalTimeline.ShotD || _me == null)
            {
                if (_me == null && t >= ArrivalTimeline.ShotD)
                {
                    // not in the van (more than eight players): behind the group at the gate
                    Vector3 fwd = Quaternion.Euler(0f, _stage.GateYaw, 0f) * Vector3.forward;
                    pos = _stage.GateCenter - fwd * 6.5f + Vector3.up * 0.7f;
                    look = _stage.GateCenter;
                    fov = 48f;
                }
                else _stage.Shot(2, CineKit.S(t, ArrivalTimeline.ShotC2, ArrivalTimeline.ShotD), van, out pos, out look, out fov);
            }
            else
            {
                FirstPerson(t, dt, out pos, out var rot, out fov);
                _cam.Set(pos, rot, fov);
                Finish(t, 0f);
                return;
            }
            _cam.LookAt(pos, look, fov);
            Finish(t, shake);
        }

        void Finish(float t, float shake)
        {
            _cam.ShakeAmount = shake;
            _cam.Bars = Mathf.Clamp01(t / 0.5f) * (1f - 0.6f * CineKit.S(t, ArrivalTimeline.ShotD, ArrivalTimeline.ShotD + 0.4f));
            float fadeIn = 1f - Mathf.Clamp01(_t / ArrivalTimeline.FadeIn);
            float fadeOut = Mathf.Clamp01((t - ArrivalTimeline.FadeOut) / (ArrivalTimeline.Length - ArrivalTimeline.FadeOut - 0.05f));
            _cam.Fade = Mathf.Max(fadeIn, fadeOut);
        }

        /// <summary>A panning look that follows the van smoothly (snaps on a cut).</summary>
        Vector3 Track(Vector3 want, float dt, bool snap)
        {
            if (snap || _smoothLook == Vector3.zero) _smoothLook = want;
            else _smoothLook = Vector3.Lerp(_smoothLook, want, 1f - Mathf.Exp(-dt * 6f));
            return _smoothLook;
        }

        /// <summary>Through this player's own stand-in's eyes (its head hidden): out of the door, the look, the walk, the gate.</summary>
        void FirstPerson(float t, float dt, out Vector3 pos, out Quaternion rot, out float fov)
        {
            var body = _me.P.Body;
            var head = body.Head;
            pos = _garage ? BreakInDirector.CineEye(head) : head.position + head.rotation * new Vector3(0f, 0.26f, 0.14f);
            Vector3 eye = pos;
            float yaw, pitch;
            if (t < ArrivalTimeline.StepDownEnd && !_me.Waiter)
            {
                // looking down at the step and the ground, the open door and the van's side at the edge of the view
                float k = CineKit.S(t, ArrivalTimeline.ShotD, ArrivalTimeline.StepDownEnd);
                Vector3 gate = _stage.GateCenter - eye;
                float toGate = Mathf.Atan2(gate.x, gate.z) * Mathf.Rad2Deg;
                yaw = Mathf.LerpAngle(_me.Yaw, toGate, 0.35f + 0.3f * k);
                pitch = Mathf.Lerp(24f, 6f, k);
            }
            else if ((t < ArrivalTimeline.TurnEnd || _me.Mode == 2) && !_me.Waiter)
            {
                Vector3 to = _stage.GateCenter - eye;
                yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                if (_me.Mode == 2 && t > ArrivalTimeline.TurnEnd) yaw = Mathf.LerpAngle(_me.Yaw, yaw, 0.55f);
                pitch = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg * 0.6f;
            }
            else if (_garage)
            {
                // at the shutter: down at the padlock (a waiter first watches the van and the others come)
                Vector3 at = _me.Waiter && t < 10.6f ? _van.transform.position + Vector3.up * 1.1f : ExitGate.Instance.Local(BreakInProps.LockPos);
                Vector3 to = at - eye;
                yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                pitch = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
            }
            else
            {
                yaw = _stage.GateYaw;
                float open = ArrivalTimeline.Gate(t);
                if (_stage.GateStyle == 0)
                {
                    // eyes on the bar and the hands, up with it as it rises, then into the dark beyond
                    float barY = open * ExitGate.OpenH;
                    Vector3 bar = _stage.Slot(_me.Slot, N) + Quaternion.Euler(0f, _stage.GateYaw, 0f) * new Vector3(0f, barY, 0.5f);
                    Vector3 to = bar - eye;
                    float atBar = Mathf.Atan2(-to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
                    float after = CineKit.S(t, ArrivalTimeline.HeaveEnd - 0.2f, ArrivalTimeline.HeaveEnd + 0.4f);
                    pitch = Mathf.Lerp(Mathf.Clamp(atBar, -40f, 50f), 2f, after);
                }
                else pitch = Mathf.Lerp(30f, 2f, CineKit.S(t, ArrivalTimeline.Heave + 0.3f, ArrivalTimeline.HeaveEnd));
            }
            if (!_fpInit) { _fpYaw = yaw; _fpPitch = pitch; _fpInit = true; }
            float a = 1f - Mathf.Exp(-dt * 7f);
            _fpYaw = Mathf.LerpAngle(_fpYaw, yaw, a);
            _fpPitch = Mathf.Lerp(_fpPitch, pitch, a);
            float strain = t > ArrivalTimeline.Heave && t < ArrivalTimeline.HeaveEnd - 0.4f ? 1f : 0f;
            float roll = strain * 1.2f * Mathf.Sin(t * 23f) + (t < ArrivalTimeline.StepDownEnd && !_me.Waiter ? 3f * Mathf.Sin(CineKit.S(t, ArrivalTimeline.ShotD, ArrivalTimeline.StepDownEnd) * Mathf.PI) : 0f);
            rot = Quaternion.Euler(_fpPitch + strain * 0.6f * Mathf.Sin(t * 31f), _fpYaw, roll);
            fov = 74f;
        }

        // ================================================================ lights

        void BuildLights()
        {
            _fill = new GameObject("ArrivalFill").AddComponent<Light>();
            _fill.transform.SetParent(transform, false);
            _fill.type = LightType.Point;
            _fill.range = 3.6f;
            _fill.color = new Color(1f, 0.83f, 0.62f);
            _fill.shadows = LightShadows.None;
            _gateFill = new GameObject("ArrivalGateFill").AddComponent<Light>();
            _gateFill.transform.SetParent(transform, false);
            _gateFill.type = LightType.Point;
            _gateFill.range = 9f;
            _gateFill.color = new Color(0.75f, 0.8f, 1f);
            _gateFill.shadows = LightShadows.None;
            // from the side of the gate, low: lights the hands and the bar without the bodies' shadows on them
            Quaternion gy = Quaternion.Euler(0f, _stage.GateYaw, 0f);
            _gateFill.transform.position = _stage.GateCenter + gy * new Vector3(-4.2f, 0.2f, -1.4f);
            _key = new GameObject("ArrivalKey").AddComponent<Light>();
            _key.transform.SetParent(transform, false);
            _key.type = LightType.Point;
            _key.range = 9f;
            _key.color = new Color(1f, 0.82f, 0.62f);
            _key.shadows = LightShadows.None;
        }

        void UpdateLights(float t)
        {
            bool inside = t >= ArrivalTimeline.ShotC && t < ArrivalTimeline.ShotC2;
            _fill.transform.position = W(new Vector3(0.05f, 1.75f - VanModel.RoofDrop, 0.2f));
            _fill.intensity = inside ? 0.8f : 0.0f;
            _fill.enabled = inside;
            _gateFill.intensity = t >= ArrivalTimeline.ShotC2 ? 0.7f : 0f;
            // a soft warm light riding with the van in the road shot (the street lamps alone leave its side black)
            bool road = t < ArrivalTimeline.ShotB;
            _key.enabled = road;
            if (road) _key.transform.position = _van.transform.position + (_cam.transform.position - _van.transform.position).normalized * 3.2f + Vector3.up * 2.4f;
            _key.intensity = road ? 1.6f : 0f;
        }

        // ================================================================ sounds

        void Events(float from, float to)
        {
            bool At(float x) => from < x && to >= x && to - x < 0.5f;
            if (At(ArrivalTimeline.Brake)) Snd(VanSounds.Brakes, 0.55f, ArrivalTimeline.Brake);
            if (At(ArrivalTimeline.Stop)) _rig.Kick(new Vector3(0f, 1.2f, 1.6f), new Vector3(0f, -0.2f, 1.1f));
            if (At(ArrivalTimeline.Handbrake)) Snd(VanSounds.Handbrake, 0.7f, ArrivalTimeline.Handbrake);
            if (At(ArrivalTimeline.KeyOff))
            {
                Snd(VanSounds.Off, 0.9f, ArrivalTimeline.KeyOff);
                _rig.Kick(new Vector3(0f, 0.6f, 1.6f), new Vector3(0.4f, -0.2f, 0f));
            }
            if (At(ArrivalTimeline.DoorsOpen - 0.04f)) { Snd(VanSounds.Latch, 0.7f, ArrivalTimeline.DoorsOpen - 0.04f); Snd(VanSounds.Creak, 0.6f, ArrivalTimeline.DoorsOpen); }
            if (At(ArrivalTimeline.DoorsOpen + 0.12f)) { Snd(VanSounds.Latch, 0.5f, ArrivalTimeline.DoorsOpen + 0.12f); Snd(VanSounds.Creak, 0.35f, ArrivalTimeline.DoorsOpen + 0.15f); }
            if (At(ArrivalTimeline.SlideOpen)) Snd(VanSounds.SlideOpen, 0.75f, ArrivalTimeline.SlideOpen);
            foreach (var r in _riders)
                if (!r.Local && !r.Waiter && At(r.ExitAt + ClimbOut * 0.8f)) Snd(VanSounds.Step, 0.25f, r.ExitAt + ClimbOut * 0.8f);
            if (At(ArrivalTimeline.StepDownEnd - 0.15f)) Snd(VanSounds.Step, 0.45f, ArrivalTimeline.StepDownEnd - 0.15f);
            if (At(ArrivalTimeline.Heave)) Snd(_stage.Map == ArrivalMap.Garage ? VanSounds.ShutterLift : VanSounds.GateCreak, 0.95f, ArrivalTimeline.Heave);
            if (_stage.Map == ArrivalMap.School && At(ArrivalTimeline.Grab - 0.2f)) Snd(VanSounds.Chain, 0.8f, ArrivalTimeline.Grab - 0.2f);
            if (At(0f) || (from < 0f && to >= 0f)) StartEngine();
        }

        void Snd(AudioClip c, float vol, float at)
        {
            CineSounds.Play(c, vol);
            CineRecorder.LogSound(c, vol, at);
        }

        void StartEngine()
        {
            if (_engine != null) return;
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = VanSounds.Idle;
            _engine.loop = true;
            _engine.spatialBlend = 0f;
            _engine.volume = 0.7f;
            _engine.Play();
            _engineLogAt = 0f;
        }

        void UpdateEngineSound(float t)
        {
            if (_engine == null) return;
            if (t >= ArrivalTimeline.KeyOff) { _engine.Stop(); return; }
            float speed = Mathf.Abs(_rig.Speed);
            _engine.pitch = Mathf.Lerp(_engine.pitch, 1f + Mathf.Min(1.1f, speed * 0.11f), 0.1f);
            // farther from the van in the street shot: quieter
            float dist = Vector3.Distance(_cam.transform.position, _van.transform.position);
            _engine.volume = Mathf.Clamp(1.4f / Mathf.Max(1f, dist * 0.35f), 0.25f, 0.8f);
            if (CineRecorder.Logging && t >= _engineLogAt)
            {
                CineRecorder.LogSound(VanSounds.Idle, 0.6f, _engineLogAt);
                _engineLogAt += VanSounds.Idle.length / Mathf.Max(0.5f, _engine.pitch);
            }
        }

        void StopEngine()
        {
            if (_engine != null) _engine.Stop();
        }
    }
}
