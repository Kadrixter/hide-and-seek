using System;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Group emote set by the server on every member (<see cref="GroupDances"/>): which emote, the group number, this
    /// member's slot and the count, the leader and both neighbours (network ids, 0 = none), the shared start time and the
    /// formation (centre, yaw). Each peer works out every spot from it (<see cref="Characters.GroupFormation"/>).
    /// </summary>
    public struct GroupEmotePack : INetworkSerializable, IEquatable<GroupEmotePack>
    {
        public byte Id;
        public byte Slot;
        public byte Count;
        public ushort Group;
        public ulong Leader, Left, Right;
        public double StartAt;
        public Vector3 Center;
        public float Yaw;

        public bool Active => Id != 0;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Id);
            s.SerializeValue(ref Slot);
            s.SerializeValue(ref Count);
            s.SerializeValue(ref Group);
            s.SerializeValue(ref Leader);
            s.SerializeValue(ref Left);
            s.SerializeValue(ref Right);
            s.SerializeValue(ref StartAt);
            s.SerializeValue(ref Center);
            s.SerializeValue(ref Yaw);
        }

        public bool Equals(GroupEmotePack o) =>
            Id == o.Id && Slot == o.Slot && Count == o.Count && Group == o.Group && Leader == o.Leader && Left == o.Left
            && Right == o.Right && StartAt.Equals(o.StartAt) && Center == o.Center && Yaw.Equals(o.Yaw);
    }
}
