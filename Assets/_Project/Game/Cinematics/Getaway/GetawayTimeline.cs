using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Clock of the getaway film (1.12; seconds from <see cref="GetawayPack.StartAt"/>), played when the round ends
    /// because the hiders got out: A the ones already out wave the last one on, everybody sprints to the minibus
    /// parked on the garage's driveway and piles in (the driver at his door, the rest through the sliding door), the
    /// last one dives in and the door is slammed; B inside: the driver fumbles the key, misses, gets it, the dash
    /// lights; C the starter grinds for <see cref="GetawayPack.Crank"/> seconds (a long crank has a pause, a slap on
    /// the wheel and a second try) - everybody shakes with it, looking round nervously at the gate, the windows, each
    /// other; D through the windscreen: something moves in the dark garage; E it catches - the headlamps flare up and
    /// the killer stands in the gate, he runs at them; F the gear crunches into reverse, the van backs out of the
    /// driveway in a hurry, the killer stops at the boundary line; G it stops on the street, first gear, the throttle
    /// floored - the tired engine screams and the old van gathers speed slowly; H the killer left at the line, the van
    /// goes off down the street; fade to black (the lobby outro follows, in front of the same van next to the lobby).
    /// </summary>
    public static class GetawayTimeline
    {
        public const float FadeIn = 0.35f;
        /// <summary>The sliding door slammed shut behind the last one.</summary>
        public const float SlideShut = 3.55f;
        public const float ShotB = 3.7f, KeyReach = 3.85f, KeyMiss = 4.15f, KeyIn = 4.5f, KeyOn = 4.75f, CrankStart = 5.05f;

        /// <summary>The engine catches.</summary>
        public static float CatchAt(float crank) => CrankStart + crank;
        /// <summary>Shot D (through the windscreen into the dark gate) starts this long before the catch.</summary>
        public static float ShotD(float crank) => CatchAt(crank) - Mathf.Min(1.9f, crank * 0.42f);
        public static float Grind(float crank) => CatchAt(crank) + 0.55f;
        public static float ReverseAt(float crank) => CatchAt(crank) + 0.85f;
        public const float ReverseTime = 3.7f;
        public static float ReverseEnd(float crank) => ReverseAt(crank) + ReverseTime;
        public static float ShotF(float crank) => CatchAt(crank) + 0.95f;
        public static float FirstGear(float crank) => ReverseEnd(crank) + 0.3f;
        public static float FloorIt(float crank) => ReverseEnd(crank) + 0.6f;
        public static float ShotG(float crank) => ReverseEnd(crank) - 0.25f;
        public static float ShotH(float crank) => FloorIt(crank) + 3.0f;
        public static float ShotI(float crank) => FloorIt(crank) + 6.0f;
        /// <summary>Second gear: the revs drop, a little lurch.</summary>
        public static float SecondGear(float crank) => FloorIt(crank) + 5.2f;
        public static float FadeAt(float crank) => FloorIt(crank) + 8.4f;
        public static float Length(float crank) => FloorIt(crank) + 9.2f;

        /// <summary>A long crank has a pause in the middle (the key back, a slap on the wheel, a second try).</summary>
        public static bool Paused(float crank, float t, out float from, out float to)
        {
            from = to = -1f;
            if (crank < 4.2f) return false;
            from = CrankStart + crank * 0.47f;
            to = from + 0.7f;
            return t >= from && t < to;
        }

        public static bool Cranking(float crank, float t) => t >= CrankStart && t < CatchAt(crank) && !Paused(crank, t, out _, out _);

        /// <summary>Distance backed along the reverse path (0..1): a hard start, a dab of the brake at the end.</summary>
        public static float Reverse(float crank, float t)
        {
            float u = Mathf.Clamp01((t - ReverseAt(crank)) / ReverseTime);
            // speed ramps up over the first 55 %, holds, falls to zero over the last 25 %
            return Integral(u, 0.55f, 0.75f);
        }

        /// <summary>The weak engine floored: distance (m) driven forward <paramref name="s"/> seconds after the throttle went down.</summary>
        public static float Forward(float s)
        {
            if (s <= 0f) return 0f;
            // first gear: 1.55 m/s2 falling off with the revs (~23 km/h after 5 s); the change to second loses 0.45 s of pull
            const float a0 = 1.55f, shift = 5.2f, lost = 0.45f;
            float d;
            if (s < shift) d = Pull(s, a0);
            else
            {
                float v = Speed(shift, a0);
                float during = Mathf.Min(s - shift, lost);
                d = Pull(shift, a0) + v * during;
                if (s > shift + lost) d += v * (s - shift - lost) + 0.5f * 0.95f * (s - shift - lost) * (s - shift - lost);
            }
            return d;
        }

        static float Pull(float s, float a) => 0.5f * a * s * s - a * s * s * s / 72f;
        static float Speed(float s, float a) => a * s - a * s * s / 24f;

        /// <summary>Area under a trapezoid speed profile (ramp up to <paramref name="up"/>, down from <paramref name="down"/>), normalised.</summary>
        static float Integral(float u, float up, float down)
        {
            float total = up * 0.5f + (down - up) + (1f - down) * 0.5f;
            float a;
            if (u < up) a = 0.5f * u * u / up;
            else if (u < down) a = up * 0.5f + (u - up);
            else
            {
                float r = (u - down) / (1f - down);
                a = up * 0.5f + (down - up) + (1f - down) * (r - 0.5f * r * r);
            }
            return a / total;
        }
    }

    /// <summary>What the server sends for the getaway film (once, at the end of the round).</summary>
    public struct GetawayPack : INetworkSerializable
    {
        public double StartAt;
        public float Crank;
        public int Seed;
        /// <summary>The escaped hiders: [0] drives, the last one is the last out of the garage; NetworkObjectIds.</summary>
        public ulong[] Riders;
        /// <summary>The seeker in the gate (ulong.MaxValue = none left).</summary>
        public ulong Killer;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref StartAt);
            s.SerializeValue(ref Crank);
            s.SerializeValue(ref Seed);
            s.SerializeValue(ref Killer);
            int n = Riders?.Length ?? 0;
            s.SerializeValue(ref n);
            if (s.IsReader) Riders = new ulong[n];
            for (int i = 0; i < n; i++) s.SerializeValue(ref Riders[i]);
        }
    }
}

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>Test switch -getawayfill N: the film gets N runners (stand-ins after the real ones) and a stand-in killer if none.</summary>
    public static class GetawayTestFlags
    {
        public static readonly int Fill = ReadFill();

        static int ReadFill()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-getawayfill");
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int n) ? Mathf.Clamp(n, 0, 15) : 0;
        }
    }
}
