using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Sounds of the getaway film, synthesised in code (deterministic): the gearbox crunching into reverse (worn
    /// synchros: a grinding rasp with a metallic ring), a gear going in (a dull clunk through the floor), a palm
    /// slapped flat on the bonnet (a hollow sheet-metal boom), a palm slapped on the steering wheel, a heartbeat (a
    /// seamless loop for the cranking) and a low hit for the killer in the headlamps.
    /// </summary>
    public static class GetawaySounds
    {
        const int Rate = CineSounds.Rate;
        static AudioClip _grind, _clunk, _thump, _wheel, _heart, _hit;

        public static AudioClip Grind => _grind ??= CineSounds.Rec("ga_grind") ?? Make("GetawayGrind", GrindData());
        public static AudioClip Clunk => _clunk ??= CineSounds.Rec("ga_clunk") ?? Make("GetawayClunk", ClunkData());
        public static AudioClip Thump => _thump ??= CineSounds.Rec("ga_thump") ?? Make("GetawayThump", ThumpData());
        public static AudioClip WheelSlap => _wheel ??= CineSounds.Rec("ga_wheelslap") ?? Make("GetawayWheelSlap", WheelSlapData());
        public static AudioClip Heart => _heart ??= CineSounds.Rec("ga_heart_loop") ?? Make("GetawayHeart", HeartData(), false);
        public static AudioClip Hit => _hit ??= CineSounds.Rec("ga_hit") ?? Make("GetawayHit", HitData());

        static uint _rng = 0x51ED270Bu;
        static float Rnd()
        {
            _rng ^= _rng << 13; _rng ^= _rng >> 17; _rng ^= _rng << 5;
            return (_rng & 0xFFFFFF) / (float)0x1000000 * 2f - 1f;
        }

        static AudioClip Make(string name, float[] d, bool fadeEnds = true)
        {
            float peak = 0.001f;
            foreach (float v in d) peak = Mathf.Max(peak, Mathf.Abs(v));
            int fade = fadeEnds ? Mathf.Min(d.Length / 4, Rate / 100) : 0;
            for (int i = 0; i < d.Length; i++)
            {
                float k = 0.9f / peak;
                if (fadeEnds)
                {
                    int fromEnd = d.Length - 1 - i;
                    if (fromEnd < fade) k *= fromEnd / (float)fade;
                    if (i < 48) k *= i / 48f;
                }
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
            for (int i = 0; i < n; i++) if (at + i >= 0) d[at + i] += amp * Mathf.Sin(w * i) * Mathf.Exp(-i / (decay * Rate));
        }

        /// <summary>One-pole low-pass in place.</summary>
        static void Low(float[] d, float cut)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cut / Rate), y = 0f;
            for (int i = 0; i < d.Length; i++) { y += a * (d[i] - y); d[i] = y; }
        }

        static float[] GrindData()
        {
            // teeth chattering past each other: a rasp at ~70 Hz with gritty noise, two short bursts, then it bites
            int n = (int)(0.62f * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = (t < 0.2f ? Mathf.Sin(t / 0.2f * Mathf.PI) : t < 0.24f ? 0.15f : t < 0.46f ? Mathf.Sin((t - 0.24f) / 0.22f * Mathf.PI) * 0.8f : 0f);
                float tooth = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * (68f + 18f * t))), 6f);
                d[i] = env * (tooth * 0.8f + Rnd() * 0.45f * tooth + Rnd() * 0.12f);
            }
            Ring(d, (int)(0.02f * Rate), 1730f, 0.12f, 0.08f);
            Ring(d, (int)(0.26f * Rate), 2410f, 0.09f, 0.06f);
            Ring(d, (int)(0.47f * Rate), 140f, 0.7f, 0.05f); // it bites: the clunk
            return d;
        }

        static float[] ClunkData()
        {
            int n = (int)(0.3f * Rate);
            var d = new float[n];
            for (int i = 0; i < (int)(0.012f * Rate); i++) d[i] = Rnd() * (1f - i / (0.012f * Rate));
            Low(d, 900f);
            Ring(d, 0, 118f, 0.9f, 0.04f);
            Ring(d, 0, 410f, 0.25f, 0.02f);
            Ring(d, (int)(0.03f * Rate), 2200f, 0.05f, 0.03f);
            return d;
        }

        static float[] ThumpData()
        {
            // a flat palm on a big sheet of thin steel: a slap, a boom that wobbles, a rattle of the loose bonnet
            int n = (int)(0.9f * Rate);
            var d = new float[n];
            for (int i = 0; i < (int)(0.008f * Rate); i++) d[i] = Rnd();
            Low(d, 2600f);
            Ring(d, 0, 62f, 1.2f, 0.12f);
            Ring(d, 0, 97f, 0.7f, 0.09f);
            Ring(d, 0, 173f, 0.4f, 0.07f);
            Ring(d, 0, 640f, 0.12f, 0.05f);
            for (int k = 0; k < 4; k++)
            {
                int at = (int)((0.05f + k * 0.045f) * Rate);
                for (int i = 0; i < (int)(0.006f * Rate) && at + i < n; i++) d[at + i] += Rnd() * 0.25f * (1f - k * 0.2f);
            }
            return d;
        }

        static float[] WheelSlapData()
        {
            int n = (int)(0.22f * Rate);
            var d = new float[n];
            for (int i = 0; i < (int)(0.01f * Rate); i++) d[i] = Rnd() * (1f - i / (0.01f * Rate));
            Low(d, 1800f);
            Ring(d, 0, 210f, 0.5f, 0.03f);
            Ring(d, 0, 95f, 0.4f, 0.04f);
            return d;
        }

        static float[] HeartData()
        {
            // lub-dub at ~105 bpm, low and soft (a seamless loop of one beat)
            float beat = 60f / 105f;
            int n = (int)(beat * Rate);
            var d = new float[n];
            void Thud(float at, float amp, float f)
            {
                int s = (int)(at * Rate);
                for (int i = 0; i < (int)(0.16f * Rate) && s + i < n; i++)
                {
                    float t = i / (float)Rate;
                    float fr = f * (1f - 0.35f * t / 0.16f);
                    d[s + i] += amp * Mathf.Sin(2f * Mathf.PI * fr * t) * Mathf.Exp(-t * 26f) * Mathf.Min(1f, t * 400f);
                }
            }
            Thud(0.0f, 1f, 52f);
            Thud(0.17f, 0.7f, 64f);
            return d;
        }

        static float[] HitData()
        {
            // a low boom falling in pitch with a rough, dissonant top: the killer caught in the lamps
            int n = (int)(1.8f * Rate);
            var d = new float[n];
            float ph = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(92f, 34f, Mathf.Clamp01(t / 0.9f));
                ph += 2f * Mathf.PI * f / Rate;
                float env = Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 2.4f);
                float top = (Mathf.Sin(t * 2f * Mathf.PI * 466f) + Mathf.Sin(t * 2f * Mathf.PI * 494f) * 0.8f) * 0.08f * Mathf.Exp(-t * 3.2f);
                d[i] = env * (Mathf.Sin(ph) + 0.35f * Mathf.Sin(ph * 2.01f)) + top + Rnd() * 0.06f * Mathf.Exp(-t * 9f);
            }
            return d;
        }
    }
}
