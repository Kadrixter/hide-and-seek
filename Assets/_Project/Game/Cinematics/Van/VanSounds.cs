using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Sounds of the old minibus, synthesised in code (deterministic): the door latch, the rusty hinge squeak, the
    /// door slam (a dull thump, the panel ringing, loose bits rattling), the suspension squeak when someone climbs
    /// in, the key ring jingle and the ignition click, the starter cranking (built per film to the rolled length:
    /// a tired battery, the starter labouring over every compression, a cough or two, a pause and a second try on a
    /// long one), the engine catching, a clattering diesel idle (a seamless loop, pitched for revs), a throttle
    /// blip, the engine shutting off, squeaky brakes, the handbrake ratchet, the sliding door's roll and clunk, the
    /// roller shutter lifted by hand, the school gate's hinge and chain.
    /// </summary>
    public static class VanSounds
    {
        const int Rate = CineSounds.Rate;
        static AudioClip _latch, _creak, _slam, _squeak, _jingle, _click, _catch, _idle, _rev, _off, _brakes, _handbrake, _slide, _slideShut, _shutter, _gate, _chain, _step;

        public static AudioClip Latch => _latch ??= CineSounds.Rec("van_latch") ?? Make("VanLatch", LatchData());
        public static AudioClip Creak => _creak ??= CineSounds.Rec("van_creak") ?? Make("VanCreak", CreakData(0.6f, 11));
        public static AudioClip Slam => _slam ??= CineSounds.Rec("van_slam") ?? Make("VanSlam", SlamData(1.0f));
        public static AudioClip Squeak => _squeak ??= CineSounds.Rec("van_squeak") ?? Make("VanSqueak", SqueakData());
        public static AudioClip Jingle => _jingle ??= CineSounds.Rec("van_jingle") ?? Make("VanJingle", JingleData());
        public static AudioClip Click => _click ??= CineSounds.Rec("van_click") ?? Make("VanClick", ClickData());
        public static AudioClip Catch => _catch ??= CineSounds.Rec("van_catch") ?? Make("VanCatch", CatchData());
        public static AudioClip Idle => _idle ??= CineSounds.Rec("van_idle_loop") ?? Make("VanIdle", IdleData(), false);
        public static AudioClip Rev => _rev ??= CineSounds.Rec("van_rev") ?? Make("VanRev", RevData());
        public static AudioClip Off => _off ??= CineSounds.Rec("van_off") ?? Make("VanOff", OffData());
        public static AudioClip Brakes => _brakes ??= CineSounds.Rec("van_brakes") ?? Make("VanBrakes", BrakeData());
        public static AudioClip Handbrake => _handbrake ??= CineSounds.Rec("van_handbrake") ?? Make("VanHandbrake", HandbrakeData());
        public static AudioClip SlideOpen => _slide ??= CineSounds.Rec("van_slide_open") ?? Make("VanSlide", SlideData(false));
        public static AudioClip SlideShut => _slideShut ??= CineSounds.Rec("van_slide_shut") ?? Make("VanSlideShut", SlideData(true));
        public static AudioClip ShutterLift => _shutter ??= CineSounds.Rec("van_shutter") ?? Make("VanShutterLift", ShutterData());
        public static AudioClip GateCreak => _gate ??= CineSounds.Rec("van_gate_creak") ?? Make("VanGateCreak", CreakData(1.6f, 23, 0.55f));
        public static AudioClip Chain => _chain ??= CineSounds.Rec("van_chain") ?? Make("VanChain", ChainData());
        /// <summary>A footstep: the recorded concrete steps of the players (random take), the synthesis only without them.</summary>
        public static AudioClip Step => CineSounds.Footstep(false) ?? (_step ??= Make("VanStep", StepData()));
        /// <summary>The passengers cheering when the engine catches (recorded only; null = none).</summary>
        public static AudioClip Cheer => CineSounds.Rec("van_cheer");

        public static AudioSource Play(AudioClip c, float volume) => CineSounds.Play(c, volume);

        // ================================================================ helpers

        static uint _rng = 0x9E3779B9u;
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

        /// <summary>A decaying resonance (struck metal / body) added at sample <paramref name="at"/>.</summary>
        static void Ring(float[] d, int at, float freq, float amp, float decay, float phase = 0f)
        {
            float w = 2f * Mathf.PI * freq / Rate;
            int n = Mathf.Min(d.Length - at, (int)(decay * 6f * Rate));
            for (int i = 0; i < n; i++)
            {
                if (at + i < 0) continue;
                d[at + i] += amp * Mathf.Sin(w * i + phase) * Mathf.Exp(-i / (decay * Rate));
            }
        }

        /// <summary>A burst of filtered noise (a click, a tap) at <paramref name="at"/>.</summary>
        static void Tick(float[] d, int at, float amp, float len, float bright)
        {
            int n = (int)(len * Rate);
            float lp = 0f;
            for (int i = 0; i < n && at + i < d.Length; i++)
            {
                if (at + i < 0) continue;
                float x = Rnd();
                lp += (x - lp) * bright;
                d[at + i] += amp * (x - lp * 0.6f) * Mathf.Exp(-i / (len * 0.25f * Rate));
            }
        }

        static float[] LowPass(float[] d, float k)
        {
            float y = 0f;
            for (int i = 0; i < d.Length; i++) { y += (d[i] - y) * k; d[i] = y; }
            return d;
        }

        // ================================================================ doors

        static float[] LatchData()
        {
            var d = new float[(int)(0.25f * Rate)];
            Tick(d, 0, 0.8f, 0.02f, 0.6f);
            Ring(d, 0, 2300f, 0.25f, 0.02f);
            Tick(d, (int)(0.045f * Rate), 1f, 0.025f, 0.45f);
            Ring(d, (int)(0.045f * Rate), 1650f, 0.3f, 0.03f);
            Ring(d, (int)(0.045f * Rate), 3900f, 0.12f, 0.015f);
            return d;
        }

        /// <summary>Rusty hinge: stick-slip pulses whose pitch wanders up then down.</summary>
        static float[] CreakData(float seconds, int seed, float pitch = 1f)
        {
            _rng = (uint)(seed * 2654435761u + 7u);
            var d = new float[(int)(seconds * Rate)];
            float t = 0f;
            while (t < seconds - 0.02f)
            {
                float k = t / seconds;
                float rate = (45f + 40f * Mathf.Sin(k * Mathf.PI) + 8f * Rnd()) * pitch;
                float env = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI) * (0.7f + 0.3f * Rnd());
                int at = (int)(t * Rate);
                float f = (620f + 380f * Mathf.Sin(k * Mathf.PI * 1.3f) + 40f * Rnd()) * pitch;
                Ring(d, at, f, 0.5f * env, 0.006f);
                Ring(d, at, f * 2.03f, 0.22f * env, 0.004f);
                Ring(d, at, f * 3.1f, 0.1f * env, 0.003f);
                t += 1f / rate;
            }
            return d;
        }

        static float[] SlamData(float seconds)
        {
            _rng = 0xBADA55u;
            var d = new float[(int)(seconds * Rate)];
            // the body thump: low sine with a pitch drop, plus a pressure "whump"
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 72f + 50f * Mathf.Exp(-t * 30f);
                d[i] += 1.0f * Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Exp(-t * 11f);
                d[i] += 0.5f * Mathf.Sin(2f * Mathf.PI * 41f * t) * Mathf.Exp(-t * 7f);
            }
            Tick(d, 0, 1.3f, 0.03f, 0.25f);
            // the panel ringing (inharmonic), the latch catching, the window glass buzzing
            float[] fr = { 182f, 417f, 733f, 1166f, 1690f };
            for (int k = 0; k < fr.Length; k++) Ring(d, 0, fr[k], 0.32f / (1f + k * 0.5f), 0.09f + 0.05f * (fr.Length - k) / fr.Length);
            Tick(d, (int)(0.012f * Rate), 0.7f, 0.02f, 0.7f);
            Ring(d, (int)(0.012f * Rate), 2600f, 0.2f, 0.02f);
            for (int i = 0; i < (int)(0.25f * Rate); i++) d[i] += 0.08f * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 118f * i / Rate)) * Mathf.Exp(-i / (0.06f * Rate));
            // loose bits rattling afterwards (a trim clip, the jack in the back, the keys)
            for (int k = 0; k < 18; k++)
            {
                float at = 0.04f + Mathf.Pow(Mathf.Abs(Rnd()), 1.6f) * 0.55f;
                float a = 0.35f * Mathf.Exp(-at * 4f) * (0.5f + 0.5f * Mathf.Abs(Rnd()));
                Tick(d, (int)(at * Rate), a, 0.012f, 0.55f);
                Ring(d, (int)(at * Rate), 900f + 1500f * Mathf.Abs(Rnd()), a * 0.6f, 0.012f);
            }
            return d;
        }

        static float[] SqueakData()
        {
            var d = CreakData(0.42f, 5, 0.42f);
            // fabric rustle under it
            for (int i = 0; i < d.Length; i++) d[i] += 0.08f * Rnd() * Mathf.Sin(Mathf.PI * i / d.Length);
            return d;
        }

        static float[] JingleData()
        {
            _rng = 0x51ED27u;
            var d = new float[(int)(0.5f * Rate)];
            for (int k = 0; k < 22; k++)
            {
                float at = Mathf.Abs(Rnd()) * 0.36f;
                float a = 0.35f + 0.4f * Mathf.Abs(Rnd());
                Ring(d, (int)(at * Rate), 3200f + 2600f * Mathf.Abs(Rnd()), a * 0.4f, 0.01f + 0.02f * Mathf.Abs(Rnd()));
                Ring(d, (int)(at * Rate), 5600f + 2400f * Mathf.Abs(Rnd()), a * 0.2f, 0.008f);
                Tick(d, (int)(at * Rate), a * 0.25f, 0.004f, 0.9f);
            }
            return d;
        }

        static float[] ClickData()
        {
            var d = new float[(int)(0.3f * Rate)];
            Tick(d, 0, 0.9f, 0.015f, 0.5f);
            Ring(d, 0, 1900f, 0.3f, 0.015f);
            // the relay under the dash
            Tick(d, (int)(0.11f * Rate), 0.5f, 0.012f, 0.35f);
            Ring(d, (int)(0.11f * Rate), 820f, 0.2f, 0.02f);
            return d;
        }

        // ================================================================ engine

        /// <summary>Mono samples of a recorded loop at <see cref="Rate"/> (Audio/Resources/Cinematics), or null.</summary>
        static float[] RecordedLoop(string name)
        {
            var c = CineSounds.Rec(name);
            if (c == null || c.frequency != Rate) return null;
            var raw = new float[c.samples * c.channels];
            if (c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
            if (!c.GetData(raw, 0)) return null;
            if (c.channels == 1) return raw;
            var mono = new float[c.samples];
            for (int i = 0; i < mono.Length; i++) mono[i] = raw[i * c.channels];
            return mono;
        }

        /// <summary>
        /// The getaway starter: <paramref name="crank"/> seconds from the solenoid clunk to the catch, a long one (4.3 s+)
        /// has one pause (key back) at 45 %; the catch itself is <see cref="Catch"/>.
        /// </summary>
        public static AudioClip Crank(float crank, int seed)
        {
            if (crank < 4.3f) return Crank(crank, seed, new[] { 0f, crank });
            float p0 = crank * 0.45f;
            return Crank(crank, seed, new[] { 0f, p0, p0 + 0.55f, crank });
        }

        /// <summary>
        /// The starter for one film: <paramref name="total"/> seconds from the first solenoid clunk to the catch, turning
        /// only inside the tries <paramref name="tries"/> (start, end pairs in s; between them the key is back): a tired
        /// battery, the starter labouring over every compression, a cough now and then late in a try. A recorded starter
        /// loop (Audio/Resources/Cinematics/van_crank_loop.wav) replaces the synthesised whine when present.
        /// </summary>
        public static AudioClip Crank(float total, int seed, float[] tries)
        {
            _rng = (uint)(seed * 747796405u + 2891336453u);
            int n = (int)((total + 0.05f) * Rate);
            var d = new float[n];
            float[] loop = RecordedLoop("van_crank_loop");
            int ofs = loop != null ? (int)(((seed & 0xFFFF) / 65536f) * loop.Length) : 0;
            for (int k = 0; k + 1 < tries.Length; k += 2)
            {
                float a = tries[k], b = tries[k + 1], segLen = b - a;
                double phase = 0, comp = 0;
                float lp = 0f;
                int i0 = Mathf.Clamp((int)(a * Rate), 0, n), i1 = Mathf.Clamp((int)(b * Rate), 0, n);
                for (int i = i0; i < i1; i++)
                {
                    float seg = i / (float)Rate - a;
                    float env = Mathf.Clamp01((segLen - seg) / 0.05f);
                    if (loop != null)
                    {
                        d[i] = loop[(ofs + (int)(seg * Rate)) % loop.Length] * Mathf.Clamp01(seg / 0.12f) * env;
                        continue;
                    }
                    // starter spin-up, then labouring: each compression slows it (pitch dip) and loads it (louder groan)
                    float spin = Mathf.Clamp01(seg / 0.25f);
                    float tired = 1f - 0.12f * Mathf.Clamp01(seg / Mathf.Max(0.5f, segLen));
                    comp += (4.2f + 0.6f * spin) * tired / Rate;
                    float c = (float)(comp - System.Math.Floor(comp));
                    float load = Mathf.Pow(Mathf.Sin(c * Mathf.PI), 4f);
                    float f = (95f + 40f * spin) * (1f - 0.22f * load) * tired;
                    phase += f / Rate;
                    float ph = (float)(phase - System.Math.Floor(phase));
                    // gear whine: a buzzy saw, a hum two octaves up; the "rrr" of each compression on top
                    float saw = ph * 2f - 1f;
                    float s = 0.45f * saw + 0.25f * Mathf.Sin(2f * Mathf.PI * ph * 4f) + 0.18f * Mathf.Sin(2f * Mathf.PI * ph * 7f);
                    float noise = Rnd();
                    lp += (noise - lp) * 0.08f;
                    s += 0.35f * lp * (0.4f + load);
                    d[i] = s * (0.55f + 0.45f * load) * spin * env;
                }
                // solenoid clunk at the try, the key-back clack after it, a cough late in a longer try
                Tick(d, i0, loop != null ? 0.5f : 1.2f, 0.03f, 0.3f);
                if (loop == null) Ring(d, i0, 260f, 0.5f, 0.04f);
                if (k + 2 < tries.Length) Tick(d, i1, 0.6f, 0.02f, 0.5f);
                if (loop == null && segLen > 1.2f && Rnd() > -0.3f) Cough(d, (int)((a + segLen * (0.6f + 0.25f * Mathf.Abs(Rnd()))) * Rate), 0.6f + 0.3f * Mathf.Abs(Rnd()));
            }
            return Make("VanCrank", d);
        }

        /// <summary>One combustion: a hard pressure pulse, a low boom, the diesel knock ring.</summary>
        static void Cough(float[] d, int at, float amp)
        {
            Tick(d, at, amp * 1.1f, 0.03f, 0.18f);
            Ring(d, at, 58f, amp * 0.9f, 0.06f);
            Ring(d, at, 115f, amp * 0.5f, 0.04f);
            Ring(d, at, 1350f + 300f * Rnd(), amp * 0.25f, 0.008f);
        }

        /// <summary>Combustion pulses at the rpm curve <paramref name="rpm"/>(t) (4 cylinders: 2 fires per turn).</summary>
        static void Engine(float[] d, System.Func<float, float> rpm, System.Func<float, float> load, float from = 0f)
        {
            double cyc = 0;
            int lastFire = -1;
            for (int i = (int)(from * Rate); i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float r = rpm(t);
                cyc += r / 60f * 2f / Rate;
                int fire = (int)System.Math.Floor(cyc);
                if (fire != lastFire)
                {
                    lastFire = fire;
                    float l = load(t);
                    float amp = (0.55f + 0.45f * l) * (0.85f + 0.3f * Mathf.Abs(Rnd()));
                    if ((fire & 3) == 2) amp *= 0.82f; // one weak cylinder
                    Tick(d, i, amp * 0.55f, 0.012f, 0.22f);
                    Ring(d, i, 62f + r * 0.012f, amp * 0.5f, 0.035f);
                    Ring(d, i, 140f + r * 0.02f, amp * 0.28f, 0.02f);
                    Ring(d, i, 1100f + 400f * Mathf.Abs(Rnd()), amp * 0.22f * (0.6f + 0.4f * (1f - l)), 0.006f); // diesel clatter
                }
            }
        }

        static float[] CatchData()
        {
            _rng = 0xC47C4u;
            var d = new float[(int)(1.6f * Rate)];
            // two ragged fires, then it runs up to ~1700 rpm and settles to a lumpy idle
            Cough(d, 0, 1f);
            Cough(d, (int)(0.11f * Rate), 0.8f);
            Engine(d, t => t < 0.18f ? 300f : Mathf.Lerp(1700f, 820f, Mathf.Clamp01((t - 0.45f) / 0.9f)) * (t < 0.45f ? Mathf.Lerp(0.3f, 1f, (t - 0.18f) / 0.27f) : 1f),
                t => t < 0.6f ? 1f : 0.3f, 0.18f);
            // exhaust rumble bed
            float lp = 0f;
            for (int i = 0; i < d.Length; i++) { lp += (Rnd() - lp) * 0.02f; d[i] += 0.5f * lp * Mathf.Clamp01(i / (0.3f * Rate)); }
            return d;
        }

        /// <summary>A seamless idle loop: whole firing cycles at 820 rpm with a stumble.</summary>
        static float[] IdleData()
        {
            _rng = 0x1D1Eu;
            const float rpm = 820f;
            float firesPerSec = rpm / 60f * 2f;
            int fires = Mathf.RoundToInt(firesPerSec * 2.4f);
            float len = fires / firesPerSec;
            int n = Mathf.RoundToInt(len * Rate);
            var d = new float[n + Rate / 5];
            Engine(d, t => rpm * (1f + 0.025f * Mathf.Sin(t * 5.2f)), t => 0.25f);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++) { lp += (Rnd() - lp) * 0.015f; d[i] += 0.35f * lp; }
            // fold the tail onto the start so the loop has no seam
            var o = new float[n];
            int tail = d.Length - n;
            for (int i = 0; i < n; i++) o[i] = d[i];
            for (int i = 0; i < tail; i++) { float k = i / (float)tail; o[i] = o[i] * k + d[n + i] * (1f - k); }
            return o;
        }

        static float[] RevData()
        {
            _rng = 0x4E5u;
            var d = new float[(int)(1.3f * Rate)];
            Engine(d, t => 820f + 1900f * Mathf.Sin(Mathf.Clamp01(t / 0.95f) * Mathf.PI) * Mathf.Exp(-Mathf.Max(0f, t - 0.4f) * 1.5f), t => t < 0.35f ? 1f : 0.2f);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++) { lp += (Rnd() - lp) * 0.03f; d[i] += 0.6f * lp * Mathf.Sin(Mathf.PI * i / d.Length); }
            return d;
        }

        static float[] OffData()
        {
            _rng = 0x0FFu;
            var d = new float[(int)(1.4f * Rate)];
            Engine(d, t => Mathf.Lerp(820f, 160f, Mathf.Clamp01(t / 0.7f)), t => 0.2f);
            for (int i = (int)(0.75f * Rate); i < d.Length; i++) d[i] *= Mathf.Exp(-(i - 0.75f * Rate) / (0.05f * Rate));
            Cough(d, (int)(0.72f * Rate), 0.7f); // the last shudder
            Tick(d, (int)(0.9f * Rate), 0.3f, 0.02f, 0.4f);
            return d;
        }

        // ================================================================ driving bits

        static float[] BrakeData()
        {
            _rng = 0xB4A4Eu;
            var d = new float[(int)(1.1f * Rate)];
            double ph = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 2650f + 180f * Mathf.Sin(t * 13f) - 300f * t;
                ph += f / Rate;
                float env = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((1.0f - t) / 0.25f);
                d[i] = 0.35f * Mathf.Sin(2f * Mathf.PI * (float)ph) * env * (0.7f + 0.3f * Mathf.Sin(t * 41f)) + 0.08f * Rnd() * env;
            }
            Tick(d, (int)(1.0f * Rate), 0.5f, 0.03f, 0.3f); // settling on the springs
            return d;
        }

        static float[] HandbrakeData()
        {
            var d = new float[(int)(0.55f * Rate)];
            for (int k = 0; k < 7; k++)
            {
                int at = (int)((0.03f + k * 0.055f) * Rate);
                Tick(d, at, 0.7f, 0.01f, 0.6f);
                Ring(d, at, 3100f, 0.2f, 0.01f);
            }
            return d;
        }

        static float[] SlideData(bool shut)
        {
            _rng = shut ? 0x5A11u : 0x5A1Du;
            var d = new float[(int)(1.2f * Rate)];
            // the handle and the latch, the rollers rumbling along the rail, the stop (or the slam shut)
            Tick(d, 0, 0.8f, 0.02f, 0.5f);
            Ring(d, 0, 1500f, 0.25f, 0.02f);
            float lp = 0f;
            for (int i = (int)(0.12f * Rate); i < (int)(0.85f * Rate); i++)
            {
                float t = i / (float)Rate;
                lp += (Rnd() - lp) * 0.12f;
                float env = Mathf.Clamp01((t - 0.12f) / 0.1f) * Mathf.Clamp01((0.85f - t) / 0.1f);
                d[i] += 0.5f * lp * env * (0.7f + 0.3f * Mathf.Sin(t * 70f));
                d[i] += 0.12f * Mathf.Sin(2f * Mathf.PI * (150f + 60f * t) * t) * env;
            }
            int stop = (int)(0.86f * Rate);
            Tick(d, stop, shut ? 1.3f : 0.9f, 0.04f, 0.25f);
            Ring(d, stop, shut ? 95f : 140f, shut ? 0.8f : 0.5f, shut ? 0.12f : 0.06f);
            Ring(d, stop, 520f, 0.25f, 0.05f);
            Ring(d, stop, 1130f, 0.15f, 0.03f);
            return d;
        }

        static float[] ShutterData()
        {
            _rng = 0x5A07u;
            var d = new float[(int)(2.3f * Rate)];
            // the bottom bar jerked off the floor, then slat after slat rattling round the drum, a spring's groan
            Tick(d, 0, 1f, 0.03f, 0.3f);
            Ring(d, 0, 210f, 0.5f, 0.05f);
            float t = 0.15f;
            while (t < 2.05f)
            {
                float speed = Mathf.Lerp(9f, 16f, Mathf.Clamp01((t - 0.15f) / 0.8f)) * (t > 1.7f ? Mathf.Lerp(1f, 0.5f, (t - 1.7f) / 0.35f) : 1f);
                int at = (int)(t * Rate);
                float a = 0.45f + 0.25f * Mathf.Abs(Rnd());
                Tick(d, at, a, 0.018f, 0.35f);
                Ring(d, at, 480f + 260f * Mathf.Abs(Rnd()), a * 0.4f, 0.025f);
                Ring(d, at, 1900f + 500f * Rnd(), a * 0.18f, 0.01f);
                t += 1f / speed;
            }
            for (int i = 0; i < d.Length; i++)
            {
                float tt = i / (float)Rate;
                d[i] += 0.12f * Mathf.Sin(2f * Mathf.PI * (190f + 40f * tt) * tt) * Mathf.Clamp01(tt / 0.3f) * Mathf.Clamp01((2.1f - tt) / 0.3f);
            }
            Tick(d, (int)(2.08f * Rate), 1f, 0.04f, 0.25f);
            Ring(d, (int)(2.08f * Rate), 160f, 0.6f, 0.08f);
            return d;
        }

        static float[] ChainData()
        {
            _rng = 0xC4A1Bu;
            var d = new float[(int)(1.1f * Rate)];
            for (int k = 0; k < 30; k++)
            {
                float at = 0.02f + Mathf.Abs(Rnd()) * 0.85f;
                float a = 0.4f + 0.5f * Mathf.Abs(Rnd());
                Ring(d, (int)(at * Rate), 1700f + 1800f * Mathf.Abs(Rnd()), a * 0.35f, 0.02f);
                Ring(d, (int)(at * Rate), 640f + 300f * Mathf.Abs(Rnd()), a * 0.2f, 0.03f);
                Tick(d, (int)(at * Rate), a * 0.3f, 0.006f, 0.8f);
            }
            return d;
        }

        static float[] StepData()
        {
            _rng = 0x57E9u;
            var d = new float[(int)(0.25f * Rate)];
            Tick(d, 0, 0.9f, 0.05f, 0.08f);
            Ring(d, 0, 90f, 0.4f, 0.03f);
            float lp = 0f;
            for (int i = 0; i < d.Length; i++) { lp += (Rnd() - lp) * 0.3f; d[i] += 0.25f * lp * Mathf.Exp(-i / (0.04f * Rate)); }
            return d;
        }
    }
}
