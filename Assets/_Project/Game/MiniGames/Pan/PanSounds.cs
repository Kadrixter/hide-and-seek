using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pan
{
    /// <summary>
    /// Card sounds of the card table, synthesised once (no recorded card sounds exist in the project; the selection
    /// tick, the "no" knock and the end chord come from <see cref="MiniGameSounds"/>): a card slapped on the felt (a
    /// soft papery burst with a dull thump), a card flicked / slid off the pile (a short band of high noise) and the
    /// riffle shuffle before the deal (a fast run of tiny ticks, slowing down at the end).
    /// </summary>
    public static class PanSounds
    {
        const int Rate = 44100;
        static AudioClip _slap, _flick, _shuffle;

        static AudioClip Clip(string name, float seconds, System.Func<float, float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            var rnd = new System.Random(name.GetHashCode());
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)rnd.NextDouble() * 2f - 1f;
                data[i] = f(i / (float)Rate, white);
                lp += (data[i] - lp) * 0.6f; // gentle smoothing: paper, not hiss
                data[i] = lp;
            }
            float peak = 0f;
            foreach (float v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            if (peak > 0.0001f) for (int i = 0; i < n; i++) data[i] *= 0.9f / peak;
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static AudioClip SlapClip => _slap != null ? _slap : (_slap = Clip("PanSlap", 0.14f, (t, w) =>
            w * Mathf.Exp(-t * 70f) * Mathf.Clamp01(t * 2500f) * 0.8f
            + Mathf.Sin(t * 2f * Mathf.PI * 150f) * Mathf.Exp(-t * 45f) * 0.35f
            + Mathf.Sin(t * 2f * Mathf.PI * 620f) * Mathf.Exp(-t * 90f) * 0.12f));

        static AudioClip FlickClip => _flick != null ? _flick : (_flick = Clip("PanFlick", 0.12f, (t, w) =>
        {
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.11f));
            return w * env * env * (0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 37f));
        }));

        static AudioClip ShuffleClip => _shuffle != null ? _shuffle : (_shuffle = Clip("PanShuffle", 0.95f, (t, w) =>
        {
            // Riffle: ticks every ~14 ms speeding into a blur, then the "bridge" (a soft burr) at the end.
            float rate = Mathf.Lerp(55f, 85f, Mathf.Clamp01(t / 0.6f));
            float ph = Mathf.Repeat(t * rate, 1f);
            float tick = Mathf.Exp(-ph * 9f) * (t < 0.7f ? 1f : 0f);
            float bridge = t > 0.7f ? Mathf.Exp(-(t - 0.7f) * 14f) * 0.7f : 0f;
            return w * (tick * 0.8f + bridge) * Mathf.Clamp01(t * 30f);
        }));

        public static void Slap(MiniTable t) => t?.PlaySfx(SlapClip, 0.55f, Random.Range(0.9f, 1.1f));
        public static void Flick(MiniTable t, float volume = 1f) => t?.PlaySfx(FlickClip, 0.4f * volume, Random.Range(0.92f, 1.12f));
        public static void Shuffle(MiniTable t) => t?.PlaySfx(ShuffleClip, 0.5f, 1f);
    }
}
