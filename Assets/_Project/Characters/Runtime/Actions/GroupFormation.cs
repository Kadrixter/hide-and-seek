using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Where everybody stands in a group emote. A formation has a centre and a yaw (set once by the server when the
    /// leader starts; the leader's own spot is where they stood) and a spot + facing per slot (0 = leader). Slots are
    /// in joining order; when somebody leaves the rest move up, so the shape stays closed. Same code on the server
    /// (spots, neighbours), the owners (walking in) and the preview stage.
    ///  Conga: one behind the other (leader in front). Cancan / wave: side by side in a row, the leader in the middle,
    ///  the next ones right, left, right... Circle: on a ring facing the middle (radius grows with the count).
    ///  Toss: the leader lies in the middle (head towards -Z), the others stand in pairs along both sides (chest, thighs, head).
    /// </summary>
    public static class GroupFormation
    {
        public const int MaxCount = 8, MaxToss = 7;
        public const float CongaGap = 0.64f, CancanGap = 0.74f, WaveGap = 0.86f, CircleChord = 0.92f, CircleFront = 0.62f;

        public static int Max(EmoteId id) => id == EmoteId.Toss ? MaxToss : MaxCount;

        /// <summary>Formation centre for a leader standing at <paramref name="leaderPos"/> facing <paramref name="yaw"/>.</summary>
        public static Vector3 CenterFor(EmoteId id, Vector3 leaderPos, float yaw)
        {
            if (id != EmoteId.Circle) return leaderPos;
            return leaderPos + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * CircleFront;
        }

        /// <summary>Position in the row (0 leader, +1 right, -1 left, +2, -2...).</summary>
        public static int RowPos(int slot) => slot == 0 ? 0 : (slot % 2 == 1 ? (slot + 1) / 2 : -slot / 2);

        /// <summary>Place counted from the left end of the row (0 = leftmost) - the wave runs left to right.</summary>
        public static int RowRank(int slot, int count)
        {
            int min = 0;
            for (int i = 0; i < count; i++) min = Mathf.Min(min, RowPos(i));
            return RowPos(slot) - min;
        }

        public static float CircleRadius(int count)
        {
            if (count <= 2) return CircleFront;
            return Mathf.Max(0.7f, CircleChord / (2f * Mathf.Sin(Mathf.PI / count)));
        }

        static readonly Vector3[] TossSpots =
        {
            new(0.62f, 0f, -0.15f), new(-0.62f, 0f, -0.15f), new(0.62f, 0f, 0.6f), new(-0.62f, 0f, 0.6f),
            new(0.62f, 0f, -0.85f), new(-0.62f, 0f, -0.85f),
        };

        /// <summary>Spot (world, on the floor) and facing yaw of <paramref name="slot"/> of <paramref name="count"/>.</summary>
        public static void Spot(EmoteId id, int slot, int count, Vector3 center, float yaw, out Vector3 pos, out float faceYaw)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 local;
            float face = 0f;
            switch (id)
            {
                case EmoteId.Conga:
                    local = new Vector3(0f, 0f, -CongaGap * slot);
                    break;
                case EmoteId.Cancan:
                    local = new Vector3(CancanGap * RowPos(slot), 0f, 0f);
                    break;
                case EmoteId.StadiumWave:
                    local = new Vector3(WaveGap * RowPos(slot), 0f, 0f);
                    break;
                case EmoteId.Circle:
                {
                    int n = Mathf.Max(1, count);
                    float a = 180f + slot * 360f / n; // slot 0 on the near side (where the leader stood)
                    local = Quaternion.Euler(0f, a, 0f) * Vector3.forward * CircleRadius(n);
                    face = a + 180f;
                    break;
                }
                case EmoteId.Toss:
                {
                    if (slot == 0) { local = Vector3.zero; break; }
                    local = TossSpots[Mathf.Clamp(slot - 1, 0, TossSpots.Length - 1)];
                    face = local.x > 0f ? -90f : 90f; // facing the leader's body axis
                    break;
                }
                default:
                    local = Vector3.zero;
                    break;
            }
            pos = center + q * local;
            faceYaw = yaw + face;
        }

        /// <summary>
        /// Neighbours of <paramref name="slot"/> (slot indices, -1 = none): conga - the one in front (left) and behind
        /// (right); rows / circle - the own left and right hand side; toss - left = the leader.
        /// </summary>
        public static void Neighbours(EmoteId id, int slot, int count, out int left, out int right)
        {
            left = right = -1;
            switch (id)
            {
                case EmoteId.Conga:
                    left = slot > 0 ? slot - 1 : -1;
                    right = slot + 1 < count ? slot + 1 : -1;
                    return;
                case EmoteId.Cancan:
                case EmoteId.StadiumWave:
                {
                    int me = RowPos(slot);
                    for (int i = 0; i < count; i++)
                    {
                        if (RowPos(i) == me - 1) left = i;
                        if (RowPos(i) == me + 1) right = i;
                    }
                    return;
                }
                case EmoteId.Circle:
                    if (count < 2) return;
                    if (count == 2) { left = right = 1 - slot; return; } // face to face: both hands with the other
                    // Facing the middle, the ring runs clockwise (seen from above) with the slot: the next slot is on the left.
                    left = (slot + 1) % count;
                    right = (slot + count - 1) % count;
                    return;
                case EmoteId.Toss:
                    if (slot > 0) left = 0;
                    return;
            }
        }
    }
}
