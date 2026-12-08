using System.Collections.Generic;
using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// TrackSnow: sounds. Wind = a synthesised 8 s loop of soft noise (2D, low-passed, the cutoff and the level follow
    /// the gusts), full out on the track, quieter at the gate and under a deck, faint in the passage, silent in the
    /// garage. Steps on the snow (any player's, outdoors and uncovered): the recordings from
    /// Resources/SnowSfx (snow_step_N = walking / sneaking, snow_run_N = running; all that match are loaded), or a
    /// synthesised crunch when there are none (<see cref="FootstepAudio.StepOverride"/>).
    /// </summary>
    public sealed partial class TrackSnow
    {
        /// <summary>Step recordings vs the game's normal steps (they are normalised hot).</summary>
        public static float StepVolume = 0.8f, RunVolume = 0.7f;
        /// <summary>Steps (and landings) that sounded as snow (tests).</summary>
        public static int StepsPlayed;

        private static AudioClip[] _walk, _run;
        private static bool _synth;
        private static AudioClip _windClip;
        private AudioSource _wind;
        private AudioLowPassFilter _windLp;
        private float _windVol;
        private AudioListener _listener;
        private float _nextListener;

        /// <summary>Outdoor level 0..1 at the listener (tests).</summary>
        public float WindLevel { get; private set; }

        private void BuildAudio(Transform root)
        {
            LoadSteps();
            if (_windClip == null) _windClip = MakeWind();
            var go = new GameObject("Wind");
            go.transform.SetParent(root, false);
            _wind = go.AddComponent<AudioSource>();
            _wind.clip = _windClip;
            _wind.loop = true;
            _wind.spatialBlend = 0f;
            _wind.volume = 0f;
            _wind.priority = 200;
            _wind.playOnAwake = true;
            _windLp = go.AddComponent<AudioLowPassFilter>();
            _windLp.cutoffFrequency = 900f;
        }

        private void UpdateAudio(float dt)
        {
            if (_wind == null) return;
            if (!ActiveListener.Valid(_listener) && Time.unscaledTime >= _nextListener)
            {
                _nextListener = Time.unscaledTime + 0.5f;
                _listener = ActiveListener.Find();
            }
            float f = 0f;
            if (_listener != null)
            {
                Vector3 p = _listener.transform.position;
                float wall = -LobbyLayout.HalfW, gate = DriftTrackLayout.PadEast;
                if (p.x > wall) f = 0f;
                else if (p.x > gate) f = 0.22f * Mathf.InverseLerp(wall, gate, p.x);
                else
                {
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(gate, DriftTrackLayout.ArchZ));
                    f = Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(0.5f, 10f, d));
                    if (SnowCover.Covered(p + Vector3.up * 0.5f)) f *= 0.5f;
                }
            }
            WindLevel = f;
            float want = 0.14f * f * (0.5f + 0.75f * Gust);
            _windVol = Mathf.MoveTowards(_windVol, want, dt * 0.25f);
            _wind.volume = _windVol;
            _windLp.cutoffFrequency = Mathf.Lerp(650f, 2600f, Gust) * Mathf.Lerp(0.6f, 1f, f);
            _wind.pitch = 0.92f + 0.16f * Gust;
            if (_windVol > 0.0005f) { if (!_wind.isPlaying) _wind.Play(); }
            else if (_wind.isPlaying) _wind.Pause();
        }

        private void HookSteps(bool on)
        {
            if (on) FootstepAudio.StepOverride = SnowStep;
            else if (FootstepAudio.StepOverride == (FootstepAudio.StepOverrideFn)SnowStep) FootstepAudio.StepOverride = null;
        }

        private static bool SnowStep(Vector3 foot, FootstepGait gait, out AudioClip[] clips, out float volume)
        {
            clips = null;
            volume = 1f;
            var s = Instance;
            if (s == null || !s.On || foot.x > DriftTrackLayout.PadEast - 0.1f || SnowCover.Covered(foot + Vector3.up * 0.2f)) return false;
            bool run = gait == FootstepGait.Run && _run != null && _run.Length > 0;
            clips = run ? _run : _walk;
            volume = _synth ? 0.8f : run ? RunVolume : StepVolume;
            if (clips == null || clips.Length == 0) return false;
            StepsPlayed++;
            return true;
        }

        private static string StepInfo() => _synth ? $"syntetyczne ({_walk?.Length ?? 0})" : $"nagrania: chód {_walk?.Length ?? 0}, bieg {_run?.Length ?? 0}";

        private static void LoadSteps()
        {
            if (_walk != null) return;
            var walk = new List<AudioClip>();
            var run = new List<AudioClip>();
            foreach (var c in Resources.LoadAll<AudioClip>("SnowSfx"))
            {
                if (c == null) continue;
                if (c.name.StartsWith("snow_step_")) walk.Add(c);
                else if (c.name.StartsWith("snow_run_")) run.Add(c);
            }
            walk.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            run.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            _synth = walk.Count == 0;
            if (_synth) for (int i = 0; i < 6; i++) walk.Add(MakeCrunch(i));
            _walk = walk.ToArray();
            _run = run.Count > 0 ? run.ToArray() : null;
            Debug.Log($"[Snow] steps: {StepInfo()}");
        }

        /// <summary>A step in snow: a soft low thump and a dense burst of tiny crackles (heel, then the ball of the foot).</summary>
        private static AudioClip MakeCrunch(int seed)
        {
            const int Rate = 44100;
            int n = (int)(Rate * 0.32f);
            var d = new float[n];
            var rng = new System.Random(811 + seed * 31);
            float toe = 0.07f + 0.03f * (float)rng.NextDouble();
            for (int g = 0; g < 260; g++)
            {
                bool second = g > 150;
                float at = second ? toe + 0.09f * (float)rng.NextDouble() : 0.11f * (float)System.Math.Pow(rng.NextDouble(), 1.6);
                int s0 = (int)(at * Rate);
                float amp = (0.25f + 0.75f * (float)rng.NextDouble()) * (second ? 0.6f : 1f) * (1f - at * 2.2f);
                int len = 30 + rng.Next(140);
                float lp = 0f;
                for (int j = 0; j < len && s0 + j < n; j++)
                {
                    lp += 0.55f * ((float)(rng.NextDouble() * 2.0 - 1.0) - lp);
                    d[s0 + j] += amp * lp * Mathf.Exp(-j / (len * 0.3f));
                }
            }
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                d[i] += 0.35f * Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t / 0.035f);
            }
            float hp = 0f, prev = 0f, peak = 0f;
            for (int i = 0; i < n; i++) { hp = 0.97f * (hp + d[i] - prev); prev = d[i]; d[i] = hp + 0.3f * prev; peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
            for (int i = 0; i < n; i++) d[i] *= 0.7f / Mathf.Max(1e-4f, peak);
            var clip = AudioClip.Create("snow-step-synth-" + seed, n, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        /// <summary>8 s of soft wind: brown-ish noise with a slow hollow swell, seamless.</summary>
        private static AudioClip MakeWind()
        {
            const int Rate = 44100;
            int n = Rate * 8, fade = Rate / 2;
            var d = new float[n + fade];
            var rng = new System.Random(1207);
            float b = 0f, l1 = 0f, l2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float w = (float)(rng.NextDouble() * 2.0 - 1.0);
                b = 0.997f * b + 0.03f * w;
                l1 += 0.06f * (w - l1);
                l2 += 0.02f * (l1 - l2);
                float t = i / (float)Rate;
                float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * t / 8f * 3f + 1.1f) * Mathf.Sin(2f * Mathf.PI * t / 8f + 0.4f);
                d[i] = (b * 0.9f + (l1 - l2) * 1.4f) * swell;
            }
            var o = new float[n];
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; o[i] = d[i] * k + d[n + i] * (1f - k); }
            float peak = 0f;
            foreach (float x in o) peak = Mathf.Max(peak, Mathf.Abs(x));
            for (int i = 0; i < n; i++) o[i] *= 0.8f / Mathf.Max(1e-4f, peak);
            var clip = AudioClip.Create("snow-wind", n, 1, Rate, false);
            clip.SetData(o, 0);
            return clip;
        }
    }
}
