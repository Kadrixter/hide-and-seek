using HideAndSeek.Audio;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Go-kart sound on every client. The engine runs while somebody drives: with the recordings
    /// (<see cref="KartSounds.RecordedEngine"/>) an idle loop and a high-revs loop cross-fade with the revs, each bent
    /// a little in pitch so the gear changes are heard; the engine is started when the driver gets in
    /// (<see cref="KartSounds.StartUp"/>, the loops come up under it) and coughs out when he leaves
    /// (<see cref="KartSounds.ShutOff"/>). Without the recordings: the old synthesised one-second loop
    /// (<see cref="KartSounds.Engine"/>), its pitch following the revs. The volume follows the throttle; the tyre
    /// squeal loop fades in with the slide strength (pitch a little higher the faster it slides); bumps play a thud.
    /// 3D sources on the kart, scaled by the game's effects volume.
    /// </summary>
    public sealed class KartAudio : MonoBehaviour
    {
        /// <summary>The loops come up this long after the starter sound begins (the engine "catches" about a second
        /// into the recording), sooner when the driver already stands on the throttle.</summary>
        private const float CatchAfter = 0.9f, CatchEarly = 0.4f;

        private LobbyKart _kart;
        private AudioSource _engine, _high, _screech;
        private bool _recorded, _wasOn;
        private float _run, _onFor;

        public void Init(LobbyKart kart)
        {
            _kart = kart;
            _recorded = KartSounds.RecordedEngine;
            _engine = Source("Engine", _recorded ? KartSounds.Idle : KartSounds.Engine, 2.2f, 32f);
            if (_recorded) _high = Source("EngineHigh", KartSounds.High, 2.2f, 36f);
            _screech = Source("Screech", KartSounds.Screech, 2f, 30f);
        }

        private AudioSource Source(string name, AudioClip clip, float min, float max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.2f, 0.3f, -0.45f);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = false;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = min;
            s.maxDistance = max;
            s.dopplerLevel = 0f;
            s.volume = 0f;
            return s;
        }

        /// <summary>A bump of strength <paramref name="k"/> (0..1).</summary>
        public void Bump(float k)
        {
            if (k < 0.08f) return;
            GameAudio.PlayClipAt(KartSounds.Thud, transform.position + Vector3.up * 0.3f, 0.35f + 0.65f * k, 25f);
        }

        private void Update()
        {
            if (_kart == null) return;
            float dt = Time.deltaTime;
            bool on = _kart.View != LobbyKart.Mode.Parked;
            float sfx = GameAudio.SfxVolume;

            // Getting in starts the engine, getting out switches it off.
            if (on != _wasOn)
            {
                _wasOn = on;
                _onFor = 0f;
                var shot = on ? KartSounds.StartUp : KartSounds.ShutOff;
                if (shot != null && Time.timeSinceLevelLoad > 1f) GameAudio.PlayClipAttached(shot, transform, (on ? 0.45f : 0.3f), 28f);
            }
            if (on) _onFor += dt;
            float rpm = _kart.Rpm01, thr = Mathf.Abs(_kart.Throttle);
            bool caught = on && (KartSounds.StartUp == null || _onFor >= CatchAfter || (thr > 0.3f && _onFor >= CatchEarly));
            _run = Mathf.MoveTowards(_run, caught ? 1f : 0f, dt / (caught ? 0.6f : KartSounds.ShutOff != null ? 0.2f : 0.6f));

            float gain = sfx * _run * (0.22f + 0.28f * thr + 0.25f * rpm);
            float ease = 1f - Mathf.Exp(-12f * dt);
            if (_recorded)
            {
                Run(_engine, _run > 0f, 3.5f);
                Run(_high, _run > 0f, 3.5f);
                // Idle loop at the bottom, the high loop takes over from about a third of the revs.
                float mix = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.5f, rpm));
                _engine.pitch = Mathf.Lerp(_engine.pitch, 0.92f + 0.75f * rpm, ease);
                _high.pitch = Mathf.Lerp(_high.pitch, 0.58f + 0.62f * rpm, ease);
                _engine.volume = gain * Mathf.Cos(mix * Mathf.PI * 0.5f);
                _high.volume = gain * Mathf.Sin(mix * Mathf.PI * 0.5f) * 0.9f;
            }
            else
            {
                Run(_engine, _run > 0f, 0.9f);
                _engine.pitch = Mathf.Lerp(_engine.pitch, 0.75f + 2.1f * rpm, ease);
                _engine.volume = gain;
            }

            float slip = _kart.Slip01;
            float want = on ? Mathf.Clamp01((slip - 0.12f) / 0.6f) : 0f;
            if (want > 0.01f && !_screech.isPlaying) { _screech.time = Random.Range(0f, 1.8f); _screech.Play(); }
            float vol = Mathf.MoveTowards(_screech.volume / Mathf.Max(0.0001f, sfx), want * 0.55f, dt * 3f);
            _screech.volume = sfx * vol;
            _screech.pitch = 0.9f + 0.25f * Mathf.Clamp01(Mathf.Abs(_kart.ShownSpeed) / KartPhysics.MaxSpeed) + 0.05f * Mathf.Sin(Time.time * 2.3f);
            if (vol <= 0.001f && _screech.isPlaying) _screech.Stop();
        }

        /// <summary>Starts the loop at a random place (karts side by side do not phase) / stops it.</summary>
        private static void Run(AudioSource s, bool play, float startWithin)
        {
            if (play && !s.isPlaying)
            {
                s.time = Random.Range(0f, Mathf.Min(startWithin, s.clip != null ? s.clip.length * 0.9f : 0f));
                s.Play();
            }
            else if (!play && s.isPlaying) s.Stop();
        }
    }
}
