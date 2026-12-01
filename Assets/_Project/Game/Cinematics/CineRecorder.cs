using System.Collections.Generic;
using System.IO;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Tests: records a cinematic as numbered PNG frames at a fixed rate (Time.captureFramerate, the clock of the
    /// directors follows local frame time) and the 2D sounds it played as a mono WAV, for ffmpeg.
    /// </summary>
    public static class CineRecorder
    {
        static readonly List<(AudioClip clip, float vol, float at)> _sounds = new();
        /// <summary>Pieces of looping sounds played at a changing pitch (an engine): from <c>offset</c> s into the clip, <c>len</c> s of output.</summary>
        static readonly List<(AudioClip clip, float vol, float at, float pitch, float offset, float len)> _slices = new();
        public static bool Logging;
        /// <summary>A recording across several films (real time): the sounds are placed by this clock, not by each film's own.</summary>
        public static System.Func<float> Clock;

        public static void LogSound(AudioClip c, float vol, float at)
        {
            if (Logging && c != null) _sounds.Add((c, vol, Clock != null ? Clock() : at));
        }

        /// <summary>A piece of a loop at a pitch (see <see cref="_slices"/>).</summary>
        public static void LogSlice(AudioClip c, float vol, float at, float pitch, float offset, float len)
        {
            if (Logging && c != null && len > 0f && vol > 0.001f) _slices.Add((c, vol, Clock != null ? Clock() : at, pitch, offset, len));
        }

        public static void Begin()
        {
            _sounds.Clear();
            _slices.Clear();
            Logging = true;
        }

        /// <summary>Writes the logged sounds (times relative to the cinematic start, shifted by <paramref name="lead"/>).</summary>
        public static void WriteWav(string path, float length, float lead)
        {
            Logging = false;
            int rate = CineSounds.Rate;
            var mix = new float[(int)(length * rate)];
            foreach (var (clip, vol, at) in _sounds)
            {
                var d = new float[clip.samples * clip.channels];
                if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
                if (!clip.GetData(d, 0)) continue;
                int ch = clip.channels;
                double step = clip.frequency / (double)rate;
                int o = (int)((at + lead) * rate);
                for (int i = 0; o + i < mix.Length; i++)
                {
                    int src = (int)(i * step) * ch;
                    if (src >= d.Length) break;
                    if (o + i >= 0) mix[o + i] += d[src] * vol;
                }
            }
            var cache = new Dictionary<AudioClip, float[]>();
            foreach (var (clip, vol, at, pitch, offset, len) in _slices)
            {
                if (!cache.TryGetValue(clip, out var d))
                {
                    d = new float[clip.samples * clip.channels];
                    if (clip.loadState != AudioDataLoadState.Loaded) clip.LoadAudioData();
                    if (!clip.GetData(d, 0)) continue;
                    cache[clip] = d;
                }
                int ch = clip.channels, frames = d.Length / ch;
                double step = clip.frequency / (double)rate * pitch;
                double src = offset * clip.frequency;
                int o = (int)((at + lead) * rate), n = (int)(len * rate);
                for (int i = 0; i < n && o + i < mix.Length; i++, src += step)
                {
                    int s0 = (int)(src % frames);
                    if (o + i >= 0) mix[o + i] += d[s0 * ch] * vol;
                }
            }
            float peak = 0.001f;
            foreach (float v in mix) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0.97f) for (int i = 0; i < mix.Length; i++) mix[i] *= 0.97f / peak;
            File.WriteAllBytes(path, CineSounds.Wav(mix));
            Debug.Log($"[CineTest] wav {path} ({_sounds.Count} sounds, peak {peak:0.00})");
        }
    }

    /// <summary>Black that fades away over the gameplay view once a cinematic gave the screen back.</summary>
    public sealed class CineFade : MonoBehaviour
    {
        Image _img;
        float _t, _len;

        public static void FromBlack(float seconds)
        {
            var canvas = UiKit.CreateCanvas("CineFade", 419);
            var f = canvas.gameObject.AddComponent<CineFade>();
            f._img = UiKit.Image("Black", canvas.transform, Color.black);
            f._img.rectTransform.Stretch();
            f._img.raycastTarget = false;
            f._len = Mathf.Max(0.05f, seconds);
        }

        void Update()
        {
            _t += Time.deltaTime;
            _img.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, _t / _len));
            if (_t >= _len) Destroy(gameObject);
        }
    }
}
