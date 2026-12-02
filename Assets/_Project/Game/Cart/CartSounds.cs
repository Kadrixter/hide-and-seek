using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Synthesised cart sounds (no recording of a shopping cart in the game's library): a seamless 2 s rattle loop -
    /// hard castor rumble on concrete plus the loose wire basket ticking and jingling - and a short metallic clank for
    /// a hit. Built once, on first use.
    /// </summary>
    public static class CartSounds
    {
        private const int Rate = 44100;
        private static AudioClip _rattle, _clank;

        public static AudioClip Rattle => _rattle != null ? _rattle : _rattle = MakeRattle();
        public static AudioClip Clank => _clank != null ? _clank : _clank = MakeClank();

        private static AudioClip MakeRattle()
        {
            int n = Rate * 2;
            var d = new float[n];
            var rnd = new System.Random(4242);
            // Rumble: low-passed noise with a slow wobble (the wheels' flat spots).
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rnd.NextDouble() * 2.0 - 1.0);
                lp += (noise - lp) * 0.06f;
                lp2 += (lp - lp2) * 0.12f;
                float wob = 0.75f + 0.25f * Mathf.Sin(t * Mathf.PI * 2f * 7f) * Mathf.Sin(t * Mathf.PI * 2f * 1.5f);
                d[i] = lp2 * 1.6f * wob;
            }
            // Wire ticks: short inharmonic pings, ~26 a second, random pitch and level.
            int ticks = 52;
            for (int k = 0; k < ticks; k++)
            {
                int at = (int)((k + (float)rnd.NextDouble() * 0.8f) / ticks * n);
                float f1 = 2100f + (float)rnd.NextDouble() * 2600f, f2 = f1 * 1.47f, f3 = f1 * 2.21f;
                float amp = 0.05f + (float)rnd.NextDouble() * 0.12f;
                int len = (int)(Rate * 0.05f);
                for (int j = 0; j < len; j++)
                {
                    float t = j / (float)Rate;
                    float env = Mathf.Exp(-t * 90f);
                    float s = Mathf.Sin(t * f1 * 6.2832f) + 0.6f * Mathf.Sin(t * f2 * 6.2832f) + 0.3f * Mathf.Sin(t * f3 * 6.2832f);
                    d[(at + j) % n] += s * env * amp;
                }
            }
            // A few heavier knocks (the gate swinging against the basket).
            for (int k = 0; k < 5; k++)
            {
                int at = (int)((k + (float)rnd.NextDouble()) / 5f * n);
                float f = 520f + (float)rnd.NextDouble() * 300f;
                for (int j = 0; j < Rate / 8; j++)
                {
                    float t = j / (float)Rate;
                    d[(at + j) % n] += (Mathf.Sin(t * f * 6.2832f) + 0.5f * Mathf.Sin(t * f * 2.7f * 6.2832f)) * Mathf.Exp(-t * 38f) * 0.16f;
                }
            }
            Normalize(d, 0.8f);
            var clip = AudioClip.Create("CartRattle", n, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        private static AudioClip MakeClank()
        {
            int n = (int)(Rate * 0.7f);
            var d = new float[n];
            var rnd = new System.Random(77);
            float[] f = { 340f, 812f, 1290f, 1915f, 2870f, 4210f };
            float[] decay = { 7f, 9f, 12f, 16f, 22f, 30f };
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float s = 0f;
                for (int k = 0; k < f.Length; k++) s += Mathf.Sin(t * f[k] * 6.2832f + k) * Mathf.Exp(-t * decay[k]) / (1f + k * 0.4f);
                // the hit itself: a burst of noise
                s += (float)(rnd.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 120f) * 0.9f;
                d[i] = s;
            }
            Normalize(d, 0.9f);
            var clip = AudioClip.Create("CartClank", n, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        private static void Normalize(float[] d, float peak)
        {
            float m = 1e-5f;
            foreach (float v in d) m = Mathf.Max(m, Mathf.Abs(v));
            for (int i = 0; i < d.Length; i++) d[i] *= peak / m;
        }
    }
}
