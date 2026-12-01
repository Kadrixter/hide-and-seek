using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Clock of the arrival film on the map (seconds from <see cref="ArrivalPack.StartAt"/>): A the old minibus comes
    /// down the night street with its headlamps on, B it turns in towards the gate and stops with squeaky brakes,
    /// C1 inside: the handbrake, the key off, the engine shudders dead, C2 outside: the doors open, the driver gets
    /// out, D first person (each copy through its own stand-in's eyes): step out of the van, look at the gate in the
    /// headlamps, walk up to it with the others and open it together (the garage shutter heaved up; the school
    /// gate's chain pulled off and the leaves pushed open; the mall doors pushed open), a beat, fade - and the map's
    /// own intro follows (the garage killer) or the round goes on (the walk-around maps).
    /// </summary>
    public static class ArrivalTimeline
    {
        public const float FadeIn = 0.4f, ShotB = 3.2f, Brake = 4.9f, Stop = 5.9f, ShotC = 6.1f, Handbrake = 6.3f, KeyOff = 6.55f;
        public const float ShotC2 = 7.0f, DoorsOpen = 7.1f, SlideOpen = 7.3f;
        public const float ShotD = 8.0f, StepDownEnd = 8.6f, TurnEnd = 9.0f, WalkEnd = 11.6f, Grab = 12.0f, Heave = 12.1f, HeaveEnd = 13.35f;
        public const float FadeOut = 13.95f, Length = 14.3f;
        /// <summary>The garage's film ends with everybody at the shutter (no heave, no fade): the break-in goes on from there.</summary>
        public const float GarageLength = 11.9f;

        public static float LengthOf(ArrivalMap map) => map == ArrivalMap.Garage ? GarageLength : Length;

        /// <summary>Gate opening 0..1 at t (the garage shutter: a jerk off the floor, the heave, then it rolls up by itself).</summary>
        public static float Gate(float t)
        {
            if (t < Heave) return 0f;
            float k = (t - Heave) / (HeaveEnd - Heave);
            if (k >= 1f) return 1f;
            // a jerk off the floor, the heave to chest height (~1.25 m), then it rolls up on its spring by itself
            float jerk = 0.03f * CineKit.S(k, 0f, 0.08f);
            float heave = 0.42f * CineKit.S(k, 0.06f, 0.55f);
            float roll = 0.55f * CineKit.S(k, 0.5f, 1f);
            return Mathf.Clamp01(jerk + heave + roll);
        }

        /// <summary>The van along its path: 0..1 of the distance (fast at first, braking to a stop).</summary>
        public static float Drive(float t)
        {
            if (t >= Stop) return 1f;
            float u = Mathf.Clamp01(t / Stop);
            return 1f - Mathf.Pow(1f - u, 1.85f);
        }
    }

    public enum ArrivalMap : byte { Garage = 0, School = 1, Mall = 2 }

    /// <summary>What the server sends for the arrival film.</summary>
    public struct ArrivalPack : INetworkSerializable
    {
        public double StartAt;
        public int Seed;
        public byte Map;
        /// <summary>[0] = the driver (the room owner), then seats 1..7; NetworkObjectIds.</summary>
        public ulong[] Seats;
        /// <summary>The garage's killer (not on the van; the others who did not fit wait at the gate).</summary>
        public ulong Killer;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref StartAt);
            s.SerializeValue(ref Seed);
            s.SerializeValue(ref Map);
            s.SerializeValue(ref Killer);
            int n = Seats?.Length ?? 0;
            s.SerializeValue(ref n);
            if (s.IsReader) Seats = new ulong[n];
            for (int i = 0; i < n; i++) s.SerializeValue(ref Seats[i]);
        }
    }
}
