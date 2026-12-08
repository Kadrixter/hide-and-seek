using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Sounds of the lobby rotary phone. The recordings a caller says are the mp3 / wav / ogg files in
    /// <c>Assets/_Project/Game/Resources/LobbyPhone/</c> (sorted by name, so the index means the same file on every peer).
    /// Synthesised once (fixed seeds): the electromechanical bell (hammer between two gongs, Polish cadence), the dial
    /// tone and the busy tone (425 Hz), line hiss, the handset lifted off the hook switch and put back (the gongs ting).
    /// The line sounds are played through <see cref="AddPhoneFilters"/> (300-3400 Hz band, a little grit).
    /// </summary>
    public static class LobbyPhoneAudio
    {
        public const string Folder = "LobbyPhone";
        /// <summary>Clicks and hiss after lifting before the caller speaks (s).</summary>
        public const float PickupGap = 0.75f;
        /// <summary>Dial tone length before it turns into the busy tone (handset lifted while not ringing).</summary>
        public const float DialToneTime = 20f;
        /// <summary>Loudness of everything the phone plays (bell, hook clicks, the line): 70% quieter than it used to be.</summary>
        public const float Master = 0.3f;

        private const int Rate = 44100;
        private static AudioClip[] _clips;
        private static AudioClip _ring, _dial, _busy, _hiss, _pickUp, _hangUp;

        public static AudioClip[] Clips
        {
            get
            {
                if (_clips != null) return _clips;
                var list = new List<AudioClip>(Resources.LoadAll<AudioClip>(Folder));
                list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                _clips = list.ToArray();
                Debug.Log($"[Phone] {_clips.Length} recordings in Resources/{Folder}");
                return _clips;
            }
        }

        public static int ClipCount => Clips.Length;
        public static AudioClip Clip(int i) => i >= 0 && i < Clips.Length ? Clips[i] : null;
        public static string ClipName(int i) => Clip(i) != null ? Clip(i).name : "-";

        /// <summary>Seconds after lifting when the line turns busy (the caller hung up / nobody / dial tone over).</summary>
        public static double BusyFrom(short clip)
        {
            if (clip == -1) return DialToneTime;
            var c = Clip(clip);
            return c != null ? PickupGap + c.length + 0.35f : PickupGap + 1.1f;
        }

        public static AudioClip Ring => _ring != null ? _ring : _ring = Resources.Load<AudioClip>("PhoneSfx/phone_ring") ?? MakeRing();
        public static AudioClip DialTone => _dial != null ? _dial : _dial = MakeTone("PhoneDial", 1f, 1f);
        public static AudioClip Busy => _busy != null ? _busy : _busy = MakeTone("PhoneBusy", 1f, 0.5f);
        public static AudioClip Hiss => _hiss != null ? _hiss : _hiss = Resources.Load<AudioClip>("PhoneSfx/phone_hiss_loop") ?? MakeHiss();
        public static AudioClip PickUp => _pickUp != null ? _pickUp : _pickUp = Resources.Load<AudioClip>("PhoneSfx/phone_pickup") ?? MakeClack("PhonePickUp", 11, false);
        public static AudioClip HangUp => _hangUp != null ? _hangUp : _hangUp = Resources.Load<AudioClip>("PhoneSfx/phone_hangup") ?? MakeClack("PhoneHangUp", 23, true);

        /// <summary>Old telephone line: band 300-3400 Hz, a bit of distortion (the carbon mic / tiny earpiece).</summary>
        public static void AddPhoneFilters(GameObject go)
        {
            go.AddComponent<AudioHighPassFilter>().cutoffFrequency = 320f;
            var lp = go.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 3300f;
            lp.lowpassResonanceQ = 1.6f;
            go.AddComponent<AudioDistortionFilter>().distortionLevel = 0.42f;
        }

        // ================================================================ synthesis

        /// <summary>One ring cycle: <see cref="Net.MatchManager.LobbyPhoneRingOn"/> s of bell, then silence up to the cycle length.</summary>
        private static AudioClip MakeRing()
        {
            float on = Net.MatchManager.LobbyPhoneRingOn, cycle = Net.MatchManager.LobbyPhoneRingCycle;
            int n = (int)(Rate * cycle);
            var d = new float[n];
            var rng = new System.Random(4242);
            // Two gongs, each with a few inharmonic partials; the hammer hits them in turn 50 times a second.
            float[] fa = { 1046f, 2731f, 5390f }, fb = { 1318f, 3420f, 6620f };
            float[] amp = { 1f, 0.45f, 0.2f };
            var phA = new double[3];
            var phB = new double[3];
            float envA = 0f, envB = 0f;
            float hitEvery = 1f / 50f;
            int nextHit = 0, hitIdx = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                if (i >= nextHit && t < on)
                {
                    float force = 0.85f + 0.15f * (float)rng.NextDouble();
                    if ((hitIdx & 1) == 0) envA = Mathf.Max(envA, force); else envB = Mathf.Max(envB, force);
                    hitIdx++;
                    nextHit = (int)((hitIdx * hitEvery) * Rate);
                }
                float s = 0f;
                for (int k = 0; k < 3; k++)
                {
                    phA[k] += fa[k] / Rate;
                    phB[k] += fb[k] / Rate;
                    s += Mathf.Sin((float)(phA[k] * 2.0 * System.Math.PI)) * amp[k] * Mathf.Pow(envA, 1f + k * 0.6f);
                    s += Mathf.Sin((float)(phB[k] * 2.0 * System.Math.PI)) * amp[k] * Mathf.Pow(envB, 1f + k * 0.6f);
                }
                // Metallic rattle of the hammer while it runs.
                if (t < on) s += ((float)rng.NextDouble() * 2f - 1f) * 0.05f;
                // While the hammer runs the gongs pulse (it damps the one it leaves); afterwards they ring out.
                float dec = t < on ? 12f : 4.5f;
                envA *= Mathf.Exp(-dec / Rate);
                envB *= Mathf.Exp(-dec / Rate);
                float fade = Mathf.Min(1f, t / 0.01f);
                d[i] = s * 0.28f * fade;
            }
            return Make("PhoneRing", d);
        }

        /// <summary>425 Hz tone (Polish exchange), on for <paramref name="onPart"/> of every period.</summary>
        private static AudioClip MakeTone(string name, float period, float onPart)
        {
            int n = (int)(Rate * period);
            var d = new float[n];
            int onN = (int)(n * onPart);
            for (int i = 0; i < n; i++)
            {
                float env = onPart >= 1f ? 1f : Mathf.Clamp01(Mathf.Min(i, onN - i) / (0.004f * Rate));
                d[i] = i < onN ? Mathf.Sin(i * 425f * 2f * Mathf.PI / Rate) * 0.32f * env : 0f;
            }
            return Make(name, d);
        }

        private static AudioClip MakeHiss()
        {
            var rng = new System.Random(77);
            int n = Rate * 2;
            var d = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                lp += (w - lp) * 0.35f;
                float crackle = rng.NextDouble() < 0.0009 ? ((float)rng.NextDouble() * 2f - 1f) * 0.5f : 0f;
                d[i] = lp * 0.06f + crackle;
            }
            // Loop seam: cross-fade the ends.
            int f = Rate / 20;
            for (int i = 0; i < f; i++)
            {
                float k = i / (float)f;
                d[n - f + i] = Mathf.Lerp(d[n - f + i], d[i], k);
            }
            return Make("PhoneHiss", d);
        }

        /// <summary>Handset on / off the hook switch: plastic knock, spring click; putting it back makes the gongs ting.</summary>
        private static AudioClip MakeClack(string name, int seed, bool ting)
        {
            var rng = new System.Random(seed);
            int n = (int)(Rate * (ting ? 0.9f : 0.35f));
            var d = new float[n];
            void Knock(float at, float amp, float freq, float len)
            {
                int s0 = (int)(at * Rate), s1 = Mathf.Min(n, s0 + (int)(len * Rate));
                for (int i = s0; i < s1; i++)
                {
                    float t = (i - s0) / (float)Rate;
                    float env = Mathf.Exp(-t / (len * 0.25f));
                    d[i] += (Mathf.Sin(t * freq * 2f * Mathf.PI) * 0.6f + ((float)rng.NextDouble() * 2f - 1f) * 0.5f) * amp * env;
                }
            }
            Knock(0f, ting ? 0.9f : 0.55f, ting ? 210f : 340f, 0.06f);
            Knock(ting ? 0.012f : 0.03f, 0.45f, 1800f, 0.03f);
            Knock(ting ? 0.05f : 0.07f, 0.25f, 2600f, 0.02f);
            if (ting)
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate - 0.01f;
                    if (t < 0f) continue;
                    float env = Mathf.Exp(-t * 4.5f) * 0.11f;
                    d[i] += (Mathf.Sin(t * 1046f * 2f * Mathf.PI) + 0.6f * Mathf.Sin(t * 1318f * 2f * Mathf.PI + 1f) + 0.25f * Mathf.Sin(t * 2731f * 2f * Mathf.PI)) * env;
                }
            return Make(name, d);
        }

        private static AudioClip Make(string name, float[] d)
        {
            var c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
