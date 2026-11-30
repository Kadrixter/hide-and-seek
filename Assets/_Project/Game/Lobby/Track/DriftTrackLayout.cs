using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Floor plan of the drift track behind the lobby - shared by the lobby builder (the arch in the west wall, the
    /// passage, the shutter: MultiplayerBuilder.LobbyArch.cs) and the runtime track (<see cref="DriftTrack"/>) and karts
    /// (<see cref="LobbyKart"/>). The arch is in the lobby's west wall at z = <see cref="ArchZ"/> (between the moon
    /// painting's sconce and the sofa); a 4 m passage runs west to the track's east wall at <see cref="PadEast"/>; the
    /// pad (300 x 200 m, night, floodlights) lies west of it, centred on the passage line: the paddock by the gate and the
    /// kart circuit (<see cref="DriftTrackCircuit"/>) round it. North = +Z.
    /// </summary>
    public static class DriftTrackLayout
    {
        // ---- arch in the lobby wall (x = -HalfW) and the passage
        public const float ArchZ = 2.25f, ArchWidth = 1.4f, ArchSpring = 2.05f;
        public static float ArchRadius => ArchWidth * 0.5f;
        public static float ArchTop => ArchSpring + ArchRadius;
        /// <summary>
        /// Garage look (<see cref="LobbyLayout.Garage"/>): a square opening instead of the arch, closed by a sectional
        /// garage door that stays half open - its bottom edge hangs at <see cref="GateDoorBottom"/> (head room for the
        /// 1.8 m player).
        /// </summary>
        public const float GateWidth = 2.0f, GateHeight = 2.6f, GateDoorBottom = 2.02f;
        /// <summary>Top of the opening in the current lobby style.</summary>
        public static float OpeningTop => LobbyLayout.Garage ? GateHeight : ArchTop;
        public static float OpeningWidth => LobbyLayout.Garage ? GateWidth : ArchWidth;
        public const float WallThick = 0.2f;
        public const float PassageWidth = 2.2f, PassageHeight = 3.0f;
        public static float PassageStart => -LobbyLayout.HalfW - WallThick;   // outer face of the lobby wall
        public const float PadEast = -12.2f;                                  // the track's east wall (gate plane)
        public static float PassageMid => (PassageStart + PadEast) * 0.5f;

        // ---- the asphalt pad
        public const float PadLength = 420f, PadDepth = 300f; // 27.11: was 300 x 200 (the new circuit is ~2.3 km)
        public static float PadWest => PadEast - PadLength;
        public static Vector3 PadCenter => new(PadEast - PadLength * 0.5f, 0f, ArchZ);
        public static float PadNorth => ArchZ + PadDepth * 0.5f;
        public static float PadSouth => ArchZ - PadDepth * 0.5f;
        /// <summary>Barriers stand this far inside the pad edge; the karts must stay inside them.</summary>
        public const float BarrierInset = 1.2f;

        // ---- the round-start minibus (30.11) stands where the single karts used to be, nose west, its driver's door
        // facing the gate; the single karts moved further north past it.
        public static readonly Vector3 VanSpot = new(PadEast - 4.9f, 0f, ArchZ + 7.3f);
        public const float VanYaw = 270f;

        // ---- karts: a row north of the minibus, noses west; the two-seaters (28.11) in a row south of the gate
        public const int KartCount = 8;
        /// <summary>Karts from this index on are two-seaters (driver left, passenger right).</summary>
        public const int DuoFrom = 5;
        public const float KartSlotYaw = 270f;
        public static bool IsDuo(int i) => i >= DuoFrom;
        public static Vector3 KartSlot(int i) => IsDuo(i)
            ? new(PadEast - 4.4f, 0f, ArchZ - 4.2f - (i - DuoFrom) * 3.0f)
            : new(PadEast - 4.2f, 0f, ArchZ + 12.4f + i * 2.4f);
        /// <summary>Parking box size across the kart (z, the karts stand noses west).</summary>
        public static float KartSlotWidth(int i) => IsDuo(i) ? 2.8f : 2.3f;

        /// <summary>Inside the barriers, from the ground up to the circuit's bridge (karts outside are put back on their slot).</summary>
        public static bool InsidePad(Vector3 p, float margin = 0.4f) =>
            p.x < PadEast - margin && p.x > PadWest + BarrierInset + margin && p.z < PadNorth - BarrierInset - margin && p.z > PadSouth + BarrierInset + margin
            && p.y > -0.5f && p.y < DriftTrackCircuit.MaxHeight + 2f && !float.IsNaN(p.x) && !float.IsNaN(p.z);

        /// <summary>On the track side of the gate or in the passage (the track is drawn from here).</summary>
        public static bool OnTrackSide(Vector3 p) => p.x < -LobbyLayout.HalfW + 0.05f;

        /// <summary>The arch opening seen from the lobby (for the visibility test).</summary>
        public static Bounds ArchBounds => new(new Vector3(-LobbyLayout.HalfW - WallThick * 0.5f, OpeningTop * 0.5f, ArchZ), new Vector3(WallThick + 0.1f, OpeningTop, OpeningWidth));
    }
}
