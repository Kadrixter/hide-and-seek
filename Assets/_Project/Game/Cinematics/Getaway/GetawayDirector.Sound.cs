using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The getaway film's one-off moments (doors, the key, the starter, the catch, the gears, the van rocking on its
    /// springs) and the engine loop: its pitch follows the revs (racing as it catches, whining in reverse, screaming
    /// in first with the throttle floored, dropping for the change to second), louder close to the camera; a
    /// heartbeat under the cranking. The recorder gets the loops as pitched slices (tests).
    /// </summary>
    public sealed partial class GetawayDirector
    {
        AudioClip _crankClip;
        AudioSource _engine, _heart;
        float _enginePhase, _heartPhase, _nextStep;

        void Events(float from, float to)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank);
            bool At(float x) => from < x && to >= x && to - x < 0.5f;
            if (from < 0f && to >= 0f) StartHeart();
            // the sprint: feet on the concrete
            bool anyRunning = false;
            foreach (var r in _riders) if (r.Mode == 1) anyRunning = true;
            if (anyRunning && to >= _nextStep) { _nextStep = to + 0.13f; Snd(VanSounds.Step, 0.2f, to); }
            foreach (var r in _riders)
            {
                if (At(r.InAt + 0.12f))
                {
                    Snd(VanSounds.Squeak, 0.4f, r.InAt + 0.12f);
                    _rig.Kick(Ground(r.Door) * 0.6f + Vector3.up * 0.5f, new Vector3(0f, -0.5f, 0f));
                }
                if (r.Mode >= 3 && At(r.SeatedAt - 0.1f)) _rig.Kick(VanModel.SeatPoint(Mathf.Max(0, r.Seat)), new Vector3(0f, -0.35f, 0f));
            }
            if (At(_doorL)) { Snd(VanSounds.Slam, 0.85f, _doorL); _rig.Kick(new Vector3(-1f, 1f, 1f), new Vector3(1.3f, -0.3f, 0f)); }
            if (At(_doorR)) { Snd(VanSounds.Slam, 0.7f, _doorR); _rig.Kick(new Vector3(1f, 1f, 1f), new Vector3(-1.2f, -0.3f, 0f)); }
            if (At(GetawayTimeline.SlideShut - 0.3f)) Snd(VanSounds.SlideShut, 1f, GetawayTimeline.SlideShut - 0.3f);
            if (At(GetawayTimeline.SlideShut))
            {
                _rig.Kick(new Vector3(1f, 1f, -0.3f), new Vector3(-1.6f, -0.3f, 0f));
                VanFx.RustFlakes(V(new Vector3(1.02f, 0.4f, -0.4f)), _van.ToWorldDir(Vector3.right), 22);
                foreach (var r in _riders) if (r.Mode == 4) r.Flinch = Mathf.Max(r.Flinch, 0.35f);
            }
            if (At(GetawayTimeline.KeyReach - 0.1f)) Snd(VanSounds.Jingle, 0.55f, GetawayTimeline.KeyReach - 0.1f);
            if (At(GetawayTimeline.KeyMiss)) Snd(VanSounds.Click, 0.25f, GetawayTimeline.KeyMiss);
            if (At(GetawayTimeline.KeyIn)) Snd(VanSounds.Jingle, 0.4f, GetawayTimeline.KeyIn);
            if (At(GetawayTimeline.KeyOn)) Snd(VanSounds.Click, 0.8f, GetawayTimeline.KeyOn);
            if (At(GetawayTimeline.CrankStart)) Snd(_crankClip, 1f, GetawayTimeline.CrankStart);
            if (GetawayTimeline.Paused(crank, (to + from) * 0.5f, out float pf, out _))
            {
                if (At(pf + 0.175f)) Snd(GetawaySounds.WheelSlap, 0.7f, pf + 0.175f);
                if (At(pf + 0.525f)) Snd(GetawaySounds.WheelSlap, 0.8f, pf + 0.525f);
            }
            if (At(caught))
            {
                Snd(VanSounds.Catch, 1f, caught);
                _rig.Kick(new Vector3(0f, 0.6f, 1.6f), new Vector3(-0.5f, 0.35f, 0f));
                VanFx.Exhaust(_rig).Burst(1f);
                StartEngine(caught + 1.0f);
            }
            if (At(caught + 0.18f))
            {
                // the lamps are up: him in the gate
                if (_killer != null) Snd(GetawaySounds.Hit, 0.8f, caught + 0.18f);
                foreach (var r in _riders) if (r.Mode == 4) r.Flinch = 1f;
            }
            if (At(GetawayTimeline.Grind(crank))) Snd(GetawaySounds.Grind, 0.85f, GetawayTimeline.Grind(crank));
            if (At(GetawayTimeline.ReverseAt(crank)))
            {
                Snd(VanSounds.Rev, 0.75f, GetawayTimeline.ReverseAt(crank));
                VanFx.Exhaust(_rig).Burst(0.7f);
                _rig.Kick(new Vector3(0f, 0.8f, -1.6f), new Vector3(0f, 0.25f, -0.9f));
            }
            float revEnd = GetawayTimeline.ReverseEnd(crank);
            if (At(revEnd - 0.95f)) Snd(VanSounds.Brakes, 0.5f, revEnd - 0.95f);
            if (At(revEnd)) _rig.Kick(new Vector3(0f, 1.1f, -1.6f), new Vector3(0f, -0.2f, 1.1f));
            if (At(GetawayTimeline.FirstGear(crank))) Snd(GetawaySounds.Clunk, 0.8f, GetawayTimeline.FirstGear(crank));
            float floor = GetawayTimeline.FloorIt(crank);
            if (At(floor))
            {
                Snd(VanSounds.Rev, 1f, floor);
                VanFx.Exhaust(_rig).Burst(1f);
                _rig.Kick(new Vector3(0f, 0.8f, -1.8f), new Vector3(0f, -0.45f, -0.8f));
            }
            float g2 = GetawayTimeline.SecondGear(crank);
            if (At(g2 + 0.2f)) { Snd(GetawaySounds.Clunk, 0.6f, g2 + 0.2f); _rig.Kick(new Vector3(0f, 0.8f, 1.6f), new Vector3(0f, 0f, 0.7f)); }
            if (At(g2 + 0.45f)) VanFx.Exhaust(_rig).Burst(0.6f);
            float cheer = GetawayTimeline.ShotI(crank) + 1.3f;
            if (At(cheer))
            {
                int a = _rng.Next(_riders.Count), b = _rng.Next(_riders.Count);
                foreach (var r in _riders)
                    if (r.Mode == 4 && r != _driver && (_riders.IndexOf(r) == a || _riders.IndexOf(r) == b || _riders.Count <= 3)) r.Cheer = 1f;
            }
        }

        void Snd(AudioClip c, float vol, float at)
        {
            CineSounds.Play(c, vol);
            CineRecorder.LogSound(c, vol, at);
        }

        // ---------------------------------------------------------------- loops

        void StartEngine(float at)
        {
            if (_engine != null) return;
            _engine = gameObject.AddComponent<AudioSource>();
            _engine.clip = VanSounds.Idle;
            _engine.loop = true;
            _engine.spatialBlend = 0f;
            _engine.volume = 0f;
            _engine.Play();
        }

        void StartHeart()
        {
            if (_heart != null) return;
            _heart = gameObject.AddComponent<AudioSource>();
            _heart.clip = GetawaySounds.Heart;
            _heart.loop = true;
            _heart.spatialBlend = 0f;
            _heart.volume = 0f;
            _heart.Play();
        }

        /// <summary>The engine's pitch for the moment (1 = idle).</summary>
        float EnginePitch(float t)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank), floor = GetawayTimeline.FloorIt(crank);
            float v = Mathf.Abs(_speed);
            if (t < GetawayTimeline.ReverseAt(crank)) return Mathf.Lerp(1.45f, 1.08f, Mathf.Clamp01((t - caught) / 0.9f));
            if (t < GetawayTimeline.ReverseEnd(crank) - 0.9f) return 1.25f + 0.13f * v;
            if (t < floor) return 1.02f;
            float g2 = GetawayTimeline.SecondGear(crank);
            if (t < g2) return Mathf.Lerp(1.3f, 1.62f, Mathf.Clamp01((t - floor) / 0.35f)) + 0.1f * v;
            if (t < g2 + 0.45f) return Mathf.Lerp(2.2f, 1.15f, Mathf.Clamp01((t - g2) / 0.25f));
            return 1.2f + 0.085f * v;
        }

        void UpdateEngineSound(float t, float dt)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank);
            if (_heart != null)
            {
                // the heartbeat rises while it cranks and dies once it catches
                float h = CineKit.S(t, GetawayTimeline.CrankStart - 0.5f, caught - 0.3f) * (1f - CineKit.S(t, caught + 0.6f, caught + 1.6f));
                _heart.volume = 0.55f * h;
                if (CineRecorder.Logging) CineRecorder.LogSlice(GetawaySounds.Heart, _heart.volume, t, 1f, _heartPhase, dt);
                _heartPhase = (_heartPhase + dt) % GetawaySounds.Heart.length;
            }
            if (_engine == null) return;
            float pitch = EnginePitch(t);
            _engine.pitch = Mathf.Lerp(_engine.pitch, pitch, 1f - Mathf.Exp(-dt * 9f));
            bool inside = (t < GetawayTimeline.ShotF(crank)) || (t >= GetawayTimeline.ShotH(crank) && t < GetawayTimeline.ShotI(crank));
            float dist = Vector3.Distance(_cam.transform.position, _van.transform.position);
            float vol = inside ? 0.8f : Mathf.Clamp(1.8f / Mathf.Max(1f, dist * 0.32f), 0.16f, 0.9f);
            float since = t - caught;
            vol *= Mathf.Clamp01((since - 0.85f) / 0.35f);
            vol *= 1f - CineKit.S(t, GetawayTimeline.FadeAt(crank), Length);
            _engine.volume = Mathf.Lerp(_engine.volume, vol, 1f - Mathf.Exp(-dt * 8f));
            if (CineRecorder.Logging) CineRecorder.LogSlice(VanSounds.Idle, _engine.volume, t, _engine.pitch, _enginePhase, dt);
            _enginePhase = (_enginePhase + dt * _engine.pitch) % VanSounds.Idle.length;
        }

        void StopEngine()
        {
            if (_engine != null) _engine.Stop();
            if (_heart != null) _heart.Stop();
        }
    }
}
