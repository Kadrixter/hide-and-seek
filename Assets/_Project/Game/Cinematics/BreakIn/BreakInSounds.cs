using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Synthesised sounds of the garage break-in (no files): the rake working the pins (two seconds of little ticks
    /// and scrapes), the padlock giving way, its jingle as it comes out of the staple, the plank knocked against the
    /// wall and jammed under the bar, the shutter settling on it, the shoulder lamps' clicks, the kick, the plank
    /// clattering down the driveway and a dozen feet running off.
    /// </summary>
    public static class BreakInSounds
    {
        const int Rate = CineSounds.Rate;
        static AudioClip _pick, _open, _jingle, _knock, _wedge, _settle, _click, _kick, _clatter, _run, _creep;

        public static AudioClip Picking => _pick ??= CineSounds.Rec("bi_picking") ?? Make("BI_Pick", PickData());
        public static AudioClip LockOpen => _open ??= CineSounds.Rec("bi_lockopen") ?? Make("BI_LockOpen", OpenData());
        public static AudioClip Jingle => _jingle ??= CineSounds.Rec("van_jingle") ?? Make("BI_Jingle", JingleData());
        public static AudioClip Knock => _knock ??= CineSounds.Rec("bi_knock") ?? Make("BI_Knock", KnockData());
        public static AudioClip Wedge => _wedge ??= CineSounds.Rec("bi_wedge") ?? Make("BI_Wedge", WedgeData());
        public static AudioClip Settle => _settle ??= CineSounds.Rec("bi_settle") ?? Make("BI_Settle", SettleData());
        public static AudioClip LampClick => CineSounds.Lib(HideAndSeek.Audio.GameSfx.FlashlightClick) ?? (_click ??= Make("BI_LampClick", ClickData()));
        public static AudioClip Kick => _kick ??= CineSounds.Rec("bi_kick") ?? Make("BI_Kick", KickData());
        public static AudioClip Clatter => _clatter ??= CineSounds.Rec("bi_clatter") ?? Make("BI_Clatter", ClatterData());
        public static AudioClip Run => _run ??= Make("BI_Run", RunData());
        public static AudioClip Creep => _creep ??= Make("BI_Creep", CreepData());

        // ================================================================ helpers

        static uint _rng = 0x51ED270Bu;
        static float Rnd()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / (float)0x1000000 * 2f - 1f;
        }

        static AudioClip Make(string name, float[] d)
        {
            float peak = 0.001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            int fade = Mathf.Min(d.Length / 4, Rate / 100);
            for (int i = 0; i < d.Length; i++)
            {
                float k = 0.9f / peak;
                int fromEnd = d.Length - 1 - i;
                if (fromEnd < fade) k *= fromEnd / (float)fade;
                if (i < 48) k *= i / 48f;
                d[i] *= k;
            }
            var clip = AudioClip.Create(name, d.Length, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        static void Ring(float[] d, int at, float freq, float amp, float decay)
        {
            float w = 2f * Mathf.PI * freq / Rate;
            int n = Mathf.Min(d.Length - at, (int)(decay * 6f * Rate));
            for (int i = 0; i < n; i++)
                if (at + i >= 0) d[at + i] += amp * Mathf.Sin(w * i) * Mathf.Exp(-i / (decay * Rate));
        }

        static void Noise(float[] d, int at, float amp, float len, float bright)
        {
            int n = (int)(len * Rate);
            float lp = 0f;
            for (int i = 0; i < n && at + i < d.Length; i++)
            {
                if (at + i < 0) continue;
                float x = Rnd();
                lp += (x - lp) * bright;
                d[at + i] += amp * (bright > 0.5f ? x - lp * 0.6f : lp) * Mathf.Exp(-i / (len * 0.25f * Rate));
            }
        }

        static int S(float sec) => (int)(sec * Rate);

        /// <summary>A short knock of wood: low hollow body modes and a dull noise transient.</summary>
        static void Wood(float[] d, int at, float amp, float pitch)
        {
            Noise(d, at, amp * 0.8f, 0.03f, 0.25f);
            Ring(d, at, 190f * pitch, amp * 0.7f, 0.035f);
            Ring(d, at, 410f * pitch, amp * 0.4f, 0.02f);
            Ring(d, at, 830f * pitch, amp * 0.18f, 0.012f);
        }

        // ================================================================ the lock

        static float[] PickData()
        {
            _rng = 0x1234567u;
            var d = new float[S(2.0f)];
            float t = 0.05f;
            while (t < 1.95f)
            {
                // rake strokes: a scrape with a ripple of pin ticks, then a few single probing ticks
                bool stroke = Rnd() > -0.2f;
                if (stroke)
                {
                    float len = 0.12f + 0.06f * Rnd();
                    Noise(d, S(t), 0.06f, len, 0.9f);
                    for (int k = 0; k < 5; k++) Ring(d, S(t + k * len / 5f + 0.004f * Rnd()), 3400f + 900f * Rnd(), 0.22f + 0.1f * Rnd(), 0.004f);
                    t += len + 0.05f + 0.05f * Mathf.Abs(Rnd());
                }
                else
                {
                    Noise(d, S(t), 0.3f, 0.006f, 0.95f);
                    Ring(d, S(t), 2600f + 600f * Rnd(), 0.35f, 0.006f);
                    t += 0.08f + 0.06f * Mathf.Abs(Rnd());
                }
            }
            // a pin sets with a firmer click near the end
            Ring(d, S(1.62f), 2100f, 0.5f, 0.012f);
            Noise(d, S(1.62f), 0.4f, 0.01f, 0.9f);
            return d;
        }

        static float[] OpenData()
        {
            _rng = 0x77u;
            var d = new float[S(0.45f)];
            Noise(d, 0, 0.9f, 0.012f, 0.9f);
            Ring(d, 0, 1850f, 0.7f, 0.02f);
            Ring(d, 0, 4300f, 0.35f, 0.01f);
            // the shackle springs up and rings
            Noise(d, S(0.03f), 0.5f, 0.01f, 0.9f);
            Ring(d, S(0.03f), 2950f, 0.4f, 0.09f);
            Ring(d, S(0.03f), 6100f, 0.15f, 0.05f);
            return d;
        }

        static float[] JingleData()
        {
            _rng = 0x99u;
            var d = new float[S(0.55f)];
            for (int k = 0; k < 6; k++)
            {
                float at = 0.02f + k * 0.07f + 0.02f * Rnd();
                Noise(d, S(at), 0.3f, 0.01f, 0.9f);
                Ring(d, S(at), 2400f + 1400f * Rnd(), 0.35f * (1f - k * 0.1f), 0.03f);
                Ring(d, S(at), 5200f + 900f * Rnd(), 0.12f, 0.02f);
            }
            return d;
        }

        // ================================================================ the plank and the shutter

        static float[] KnockData()
        {
            _rng = 0xA1u;
            var d = new float[S(0.35f)];
            Wood(d, 0, 1f, 1f);
            Wood(d, S(0.09f), 0.45f, 1.1f);
            return d;
        }

        static float[] WedgeData()
        {
            _rng = 0xB2u;
            var d = new float[S(0.6f)];
            // the foot scraping on the concrete, then the top jammed against the bar (wood on steel)
            Noise(d, 0, 0.25f, 0.28f, 0.6f);
            Wood(d, S(0.3f), 1f, 0.9f);
            Ring(d, S(0.3f), 620f, 0.25f, 0.05f);
            Ring(d, S(0.3f), 1320f, 0.12f, 0.04f);
            return d;
        }

        static float[] SettleData()
        {
            _rng = 0xC3u;
            var d = new float[S(0.9f)];
            // the shutter's weight drops onto the plank: a clank, the wood groans
            Noise(d, 0, 0.6f, 0.04f, 0.4f);
            Ring(d, 0, 140f, 0.8f, 0.09f);
            Ring(d, 0, 310f, 0.4f, 0.06f);
            Ring(d, 0, 980f, 0.2f, 0.03f);
            float t = 0.08f;
            while (t < 0.8f)
            {
                float k = (t - 0.08f) / 0.72f;
                Ring(d, S(t), 240f + 120f * Mathf.Sin(k * 3f) + 15f * Rnd(), 0.22f * (1f - k), 0.008f);
                Ring(d, S(t), 520f + 60f * Rnd(), 0.08f * (1f - k), 0.006f);
                t += 1f / (38f + 10f * Rnd());
            }
            return d;
        }

        static float[] ClickData()
        {
            _rng = 0xD4u;
            var d = new float[S(0.09f)];
            Noise(d, 0, 0.6f, 0.004f, 0.95f);
            Ring(d, 0, 3100f, 0.5f, 0.006f);
            Noise(d, S(0.028f), 0.35f, 0.004f, 0.95f);
            Ring(d, S(0.028f), 2500f, 0.3f, 0.005f);
            return d;
        }

        // ================================================================ the killer

        static float[] KickData()
        {
            _rng = 0xE5u;
            var d = new float[S(0.4f)];
            // the boot on the wood: a dull thump with the plank ringing
            Noise(d, 0, 1f, 0.05f, 0.18f);
            Ring(d, 0, 85f, 0.9f, 0.06f);
            Wood(d, S(0.004f), 0.9f, 0.85f);
            Ring(d, S(0.004f), 260f, 0.3f, 0.08f);
            return d;
        }

        static float[] ClatterData()
        {
            _rng = 0xF6u;
            var d = new float[S(1.2f)];
            // it hits the asphalt end first, bounces, flaps down flat and skids
            float[] at = { 0.38f, 0.52f, 0.6f, 0.7f, 0.76f };
            float[] amp = { 1f, 0.7f, 0.55f, 0.35f, 0.25f };
            for (int k = 0; k < at.Length; k++)
            {
                Wood(d, S(at[k]), amp[k], 0.8f + 0.1f * k);
                Noise(d, S(at[k]), 0.3f * amp[k], 0.05f, 0.7f);
            }
            Noise(d, S(0.8f), 0.12f, 0.3f, 0.6f);
            return d;
        }

        static float[] RunData()
        {
            _rng = 0x5151u;
            var d = new float[S(2.4f)];
            // many feet: sharp scuffs and slaps on concrete, thinning out as they get away
            for (int f = 0; f < 70; f++)
            {
                float t = Mathf.Abs(Rnd()) * 2.3f;
                float fall = 1f - t / 2.4f;
                Noise(d, S(t), 0.5f * fall * (0.6f + 0.4f * Mathf.Abs(Rnd())), 0.03f, 0.55f);
                Ring(d, S(t), 120f + 40f * Rnd(), 0.35f * fall, 0.02f);
            }
            return d;
        }

        static float[] CreepData()
        {
            _rng = 0x6262u;
            var d = new float[S(1.6f)];
            // slow, careful steps: a soft heel, a roll, grit under the sole
            for (int k = 0; k < 3; k++)
            {
                float t = 0.1f + k * 0.52f;
                Noise(d, S(t), 0.25f, 0.06f, 0.3f);
                Noise(d, S(t + 0.08f), 0.12f, 0.1f, 0.75f);
                Ring(d, S(t), 95f, 0.25f, 0.03f);
            }
            return d;
        }
    }
}
