using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Clock of the lobby start film (seconds from <see cref="VanLobbyPack.StartAt"/>): A the owner walks up to the
    /// driver's door and opens it (the others already sit inside), B from the passenger seat: he climbs in, sits,
    /// leans out for the door and slams it - the whole van rocks, C outside: the van still rocking on its tired
    /// springs, rust flakes off the sill, D the key: on (dash lights), then to start, E the starter cranks in
    /// <see cref="VanLobbyPack.Crank"/> tries (3-9, rolled by the server) of <see cref="TryLen"/> s each, with a pause of
    /// 1.4-2 s between them (key back, a look round; seeded by the count, the same on every copy)
    /// - the lights dim with every compression, everybody shakes, F it catches: a black puff from the exhaust, the
    /// van shudders, G two seconds of a rough idle with the headlamps on, one blip of the throttle, fade to black
    /// (the round loads, then the arrival film on the map).
    /// </summary>
    public static class VanLobbyTimeline
    {
        /// <summary>How far the driver's door is opened (0..1 of its swing).</summary>
        public const float Open = 0.62f;
        public const float WalkEnd = 1.15f, Reach = 1.2f, DoorOpen = 1.45f, DoorOpenTime = 0.55f;
        public const float WalkIn = 2.0f, ShotB = 2.2f, StepIn = 2.45f, Seated = 3.45f, GrabDoor = 3.55f, SlamPull = 3.86f, SlamHit = 4.03f;
        public const float ShotC = 4.2f, ShotD = 5.05f, KeyOn = 5.4f, KeyStart = 5.8f, CrankStart = 5.85f;
        public const float ShotE = 6.6f;
        /// <summary>Each try of the starter lasts this long; the pauses between tries are 1.4-2 s.</summary>
        public const float TryLen = 2f, PauseMin = 1.4f, PauseMax = 2f;
        public static int Tries(float crank) => Mathf.Clamp(Mathf.RoundToInt(crank), 1, 12);
        /// <summary>Pause after try <paramref name="i"/> (deterministic from the count and the index).</summary>
        public static float PauseAfter(float crank, int i)
        {
            float h = Mathf.Sin((i + 1) * 12.9898f + Tries(crank) * 78.233f) * 43758.5453f;
            return Mathf.Lerp(PauseMin, PauseMax, h - Mathf.Floor(h));
        }
        /// <summary>Start and end of every try, seconds from <see cref="CrankStart"/>: [s0, e0, s1, e1, ...].</summary>
        public static float[] TrySegments(float crank)
        {
            int n = Tries(crank);
            var seg = new float[n * 2];
            float t = 0f;
            for (int i = 0; i < n; i++)
            {
                seg[i * 2] = t;
                seg[i * 2 + 1] = t + TryLen;
                t += TryLen + (i + 1 < n ? PauseAfter(crank, i) : 0f);
            }
            return seg;
        }
        /// <summary>Starter time from the first clunk to the catch (all the tries and the pauses).</summary>
        public static float CrankTotal(float crank)
        {
            var s = TrySegments(crank);
            return s[s.Length - 1];
        }
        /// <summary>The engine catches at the end of the last try.</summary>
        public static float CatchAt(float crank) => CrankStart + CrankTotal(crank);
        public static float ShotF(float crank) => CatchAt(crank) - 0.12f;
        public static float RevAt(float crank) => CatchAt(crank) + 0.95f;
        public static float ShotG(float crank) => CatchAt(crank) + 0.75f;
        public static float FadeAt(float crank) => CatchAt(crank) + 1.6f;
        public static float Length(float crank) => CatchAt(crank) + 2.0f;

        /// <summary>A pause between two tries (key back, a sigh, a look round, then the next try).</summary>
        public static bool Paused(float crank, float t, out float pauseFrom, out float pauseTo)
        {
            pauseFrom = pauseTo = -1f;
            var s = TrySegments(crank);
            for (int i = 1; i + 1 < s.Length; i += 2)
            {
                float a = CrankStart + s[i], b = CrankStart + s[i + 1];
                if (t >= a && t < b) { pauseFrom = a; pauseTo = b; return true; }
            }
            return false;
        }

        /// <summary>Starter turning (0/1) at <paramref name="t"/>.</summary>
        public static bool Cranking(float crank, float t)
        {
            if (t < CrankStart || t >= CatchAt(crank)) return false;
            return !Paused(crank, t, out _, out _);
        }

        /// <summary>Driver's door: 0 shut .. 1 open (it bounces on the check strap when opened, slammed at the end).</summary>
        public static float Door(float t)
        {
            if (t < DoorOpen) return 0f;
            if (t < DoorOpen + DoorOpenTime)
            {
                float k = (t - DoorOpen) / DoorOpenTime;
                return Open * (1f - (1f - k) * (1f - k) * (1f - k));
            }
            if (t < SlamPull)
            {
                float b = t - DoorOpen - DoorOpenTime;
                // a bounce on the check strap, then pulled in a little as he takes hold of it
                return Open + 0.05f * Mathf.Exp(-b * 7f) * Mathf.Sin(b * 22f) - 0.05f * CineKit.S(t, GrabDoor, SlamPull);
            }
            if (t < SlamHit)
            {
                float k = (t - SlamPull) / (SlamHit - SlamPull);
                return (Open - 0.05f) * (1f - k * k);
            }
            float a = t - SlamHit;
            return Mathf.Max(0f, 0.012f * Mathf.Exp(-a * 18f) * Mathf.Sin(a * 60f));
        }
    }

    /// <summary>Test switch -vanfill: empty seats get stand-ins (to judge the shots with a full van).</summary>
    public static class VanTestFlags
    {
        public static readonly bool Fill = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-vanfill") >= 0;
        public static int Seats(int real) => Fill ? HideAndSeek.Characters.VanModel.SeatCount : real;
    }

    /// <summary>What the server sends for the lobby start film.</summary>
    public struct VanLobbyPack : INetworkSerializable
    {
        public double StartAt;
        public float Crank;
        public int Seed;
        /// <summary>Who sits where: [0] = the owner (driver), then seats 1..7; NetworkObjectIds, ulong.MaxValue = empty.</summary>
        public ulong[] Seats;
        public Vector3 OwnerPos;
        public float OwnerYaw;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref StartAt);
            s.SerializeValue(ref Crank);
            s.SerializeValue(ref Seed);
            s.SerializeValue(ref OwnerPos);
            s.SerializeValue(ref OwnerYaw);
            int n = Seats?.Length ?? 0;
            s.SerializeValue(ref n);
            if (s.IsReader) Seats = new ulong[n];
            for (int i = 0; i < n; i++) s.SerializeValue(ref Seats[i]);
        }
    }
}
