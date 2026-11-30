using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Server side of the group emotes. A group: the emote, the formation (centre + yaw, fixed when the leader started),
    /// the shared start time and the members in joining order (slot 0 = leader). Starting: the leader dances at once on
    /// the spot they stand. Joining (E near a dancer, no question asked): the newcomer gets the next slot and walks in.
    /// Whenever the members change every pack is written again (slots move up, neighbours change, the circle grows),
    /// the clock stays - everybody keeps the beat. A member drops out when they stop (WASD / another emote), get busy
    /// or hurt, leave, walk away, or the phase changes; the next one in line becomes the leader. A group that had
    /// two or more and comes down to one ends.
    /// </summary>
    public static class GroupDances
    {
        public sealed class Group
        {
            public ushort Num;
            public EmoteId Id;
            public Vector3 Center;
            public float Yaw;
            public double StartAt;
            public MatchPhase Phase;
            public int Peak;
            public readonly List<NetPlayer> Members = new();
            public readonly Dictionary<NetPlayer, double> JoinedAt = new();
        }

        /// <summary>How far from a dancer one can join (metres, on the floor plan).</summary>
        public const float JoinRange = 6f;

        static readonly List<Group> All = new();
        static ushort _next = 1;
        static int _tickFrame = -1;

        static double Now => MatchManager.Instance != null ? MatchManager.Instance.Now : 0d;

        public static Group Of(NetPlayer p)
        {
            if (p == null) return null;
            foreach (var g in All)
                if (g.Members.Contains(p)) return g;
            return null;
        }

        /// <summary>Server: <paramref name="leader"/> starts group emote <paramref name="id"/> where they stand.</summary>
        public static void Start(NetPlayer leader, EmoteId id)
        {
            var mm = MatchManager.Instance;
            if (leader == null || mm == null || !Emotes.IsGroup(id)) return;
            Leave(leader, "new group");
            float yaw = leader.transform.eulerAngles.y;
            var g = new Group
            {
                Num = _next++,
                Id = id,
                Yaw = yaw,
                Center = GroupFormation.CenterFor(id, leader.transform.position, yaw),
                StartAt = Now,
                Phase = mm.Phase.Value,
                Peak = 1,
            };
            if (_next == 0) _next = 1;
            g.Members.Add(leader);
            g.JoinedAt[leader] = Now;
            All.Add(g);
            Write(g);
            Debug.Log($"[GroupEmote] {leader.Nick} starts {id} (group {g.Num})");
        }

        /// <summary>Server: <paramref name="p"/> joins the group <paramref name="member"/> dances in.</summary>
        public static bool Join(NetPlayer p, NetPlayer member, out string why)
        {
            why = null;
            var g = Of(member);
            if (g == null) { why = "Ten taniec już się skończył."; return false; }
            if (g.Members.Contains(p)) return true;
            if (g.Members.Count >= GroupFormation.Max(g.Id)) { why = "Brak miejsca - już komplet."; return false; }
            if (!CanJoin(p, member, 0.6f, out why)) return false;
            Leave(p, "joins another");
            g.Members.Add(p);
            g.JoinedAt[p] = Now;
            g.Peak = Mathf.Max(g.Peak, g.Members.Count);
            Write(g);
            Debug.Log($"[GroupEmote] {p.Nick} joins {g.Id} of {g.Members[0].Nick} (slot {g.Members.Count - 1}, group {g.Num})");
            return true;
        }

        /// <summary>Same checks on the owner (prompt) and the server: free, close, same floor.</summary>
        public static bool CanJoin(NetPlayer p, NetPlayer member, float slack, out string why)
        {
            why = null;
            if (p == null || member == null || p == member) { why = ""; return false; }
            if (!EmoteRules.Free(p, out why)) return false;
            Vector3 d = member.transform.position - p.transform.position;
            if (Mathf.Abs(d.y) > 0.8f || new Vector2(d.x, d.z).magnitude > JoinRange + slack) { why = "Podejdź bliżej."; return false; }
            return true;
        }

        /// <summary>Server: <paramref name="p"/> drops out of its group (if any).</summary>
        public static void Leave(NetPlayer p, string why)
        {
            var g = Of(p);
            if (g == null) return;
            g.Members.Remove(p);
            g.JoinedAt.Remove(p);
            if (p != null && p.IsSpawned && p.GroupVar.Value.Group == g.Num) p.GroupVar.Value = default;
            Debug.Log($"[GroupEmote] {(p != null ? p.Nick : "?")} leaves {g.Id} ({why}), {g.Members.Count} left");
            if (g.Members.Count == 0 || (g.Peak >= 2 && g.Members.Count == 1)) End(g, "alone");
            else Write(g);
        }

        static void End(Group g, string why)
        {
            foreach (var m in g.Members)
                if (m != null && m.IsSpawned && m.GroupVar.Value.Group == g.Num) m.GroupVar.Value = default;
            g.Members.Clear();
            All.Remove(g);
            Debug.Log($"[GroupEmote] group {g.Num} ({g.Id}) ends: {why}");
        }

        /// <summary>Server, once a frame (called from every player's update, runs once).</summary>
        public static void Tick()
        {
            if (_tickFrame == Time.frameCount) return;
            _tickFrame = Time.frameCount;
            var mm = MatchManager.Instance;
            for (int gi = All.Count - 1; gi >= 0; gi--)
            {
                if (gi >= All.Count) continue;
                var g = All[gi];
                if (mm == null || mm.Phase.Value != g.Phase) { End(g, "phase"); continue; }
                for (int i = g.Members.Count - 1; i >= 0 && i < g.Members.Count; i--)
                {
                    var m = g.Members[i];
                    if (m == null || !m.IsSpawned || m.GroupVar.Value.Group != g.Num) { DropDead(g, m, "gone"); break; }
                    if (!EmoteRules.Free(m, out _)) { Leave(m, "busy"); break; }
                    GroupFormation.Spot(g.Id, i, g.Members.Count, g.Center, g.Yaw, out var spot, out _);
                    Vector3 d = spot - m.transform.position;
                    float far = Now - g.JoinedAt[m] < 6.0 ? JoinRange + 2.5f : 2.2f; // walking in / then on the spot
                    if (Mathf.Abs(d.y) > 1.2f || new Vector2(d.x, d.z).magnitude > far) { Leave(m, "apart"); break; }
                }
            }
        }

        static void DropDead(Group g, NetPlayer m, string why)
        {
            g.Members.Remove(m);
            if (m != null) g.JoinedAt.Remove(m);
            var dead = new List<NetPlayer>();
            foreach (var k in g.JoinedAt.Keys) if (k == null) dead.Add(k);
            foreach (var k in dead) g.JoinedAt.Remove(k);
            Debug.Log($"[GroupEmote] member {why} in group {g.Num}, {g.Members.Count} left");
            if (g.Members.Count == 0 || (g.Peak >= 2 && g.Members.Count == 1)) End(g, "alone");
            else Write(g);
        }

        /// <summary>Writes the pack of every member (slots, neighbours, count, leader).</summary>
        static void Write(Group g)
        {
            int n = g.Members.Count;
            ulong leader = g.Members[0].NetworkObjectId;
            for (int i = 0; i < n; i++)
            {
                GroupFormation.Neighbours(g.Id, i, n, out int l, out int r);
                g.Members[i].GroupVar.Value = new GroupEmotePack
                {
                    Id = (byte)g.Id,
                    Slot = (byte)i,
                    Count = (byte)n,
                    Group = g.Num,
                    Leader = leader,
                    Left = l >= 0 ? g.Members[l].NetworkObjectId : 0,
                    Right = r >= 0 ? g.Members[r].NetworkObjectId : 0,
                    StartAt = g.StartAt,
                    Center = g.Center,
                    Yaw = g.Yaw,
                };
            }
        }
    }
}
