using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Clock of the lobby start film (seconds from <see cref="VanLobbyPack.StartAt"/>): A the owner walks up to the
    /// driver's door and opens it (the others already sit inside), B from the passenger seat: he climbs in, sits,
    /// leans out for the door and slams it - the whole van rocks, C outside: the van still rocking on its tired
    /// springs, rust flakes off the sill, D the key: on (dash lights), then to start, E the starter cranks for
    /// <see cref="VanLobbyPack.Crank"/> seconds (3-6, rolled by the server; a long one has a pause and a second try)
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
        /// <summary>The engine catches this long after the starter begins.</summary>
        public static float CatchAt(float crank) => CrankStart + crank;
        public static float ShotF(float crank) => CatchAt(crank) - 0.12f;
        public static float RevAt(float crank) => CatchAt(crank) + 0.95f;
        public static float ShotG(float crank) => CatchAt(crank) + 0.75f;
        public static float FadeAt(float crank) => CatchAt(crank) + 1.6f;
        public static float Length(float crank) => CatchAt(crank) + 2.0f;

        /// <summary>A long crank has a pause in the middle (key back, a sigh, a second try).</summary>
        public static bool Paused(float crank, float t, out float pauseFrom, out float pauseTo)
        {
            pauseFrom = pauseTo = -1f;
            if (crank < 4.3f) return false;
            pauseFrom = CrankStart + crank * 0.45f;
            pauseTo = pauseFrom + 0.55f;
            return t >= pauseFrom && t < pauseTo;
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
