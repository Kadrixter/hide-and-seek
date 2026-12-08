using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Who is in the garage break-in and where they stand (the same on every copy, and the same for the arrival
    /// film that walks them there): the hiders who rode the minibus (in seat order; the driver picks the lock on the
    /// left rail, the front passenger fetches the plank on the right), then the hiders who waited at the gate, at most <see cref="MaxCast"/>
    /// (more players are simply not in the film), and last one more who is nobody's player: the bot (7.12), a
    /// stand-in with a skin none of the players wears, who goes in last and is the killer's first victim. The bot
    /// rides the van when a seat is left, else it waits at the gate. The killer never rides: he waits inside.
    /// Places in gate space (<see cref="ExitGate"/>: +Z into the garage, the street at z &lt; 0).
    /// </summary>
    public static class BreakInCast
    {
        /// <summary>The most players in the film (the bot comes on top of them).</summary>
        public const int MaxCast = 16;
        /// <summary>The plank and the killer's corner: right of the gate for a group, left (by the lock) for one alone.</summary>
        public static float PlankSide(int n) => n > 1 ? 1f : -1f;
        public static float PlankX(int n) => 2.65f * PlankSide(n);
        /// <summary>Test switch -breakinfill N: the cast filled up to N with stand-ins.</summary>
        public static readonly int Fill = ArgInt("-breakinfill");

        public struct Member
        {
            public ulong Id;   // ulong.MaxValue = a stand-in
            public int Seat;   // -1 = waited at the gate
            public bool Bot;   // the extra one the killer takes
        }

        /// <summary>Where they stand before the lock is picked (front ones nearest the lock).</summary>
        static readonly Vector2[] Spots =
        {
            new(-3.3f, -1.05f), new(3.0f, -1.0f), new(-2.35f, -1.15f), new(1.95f, -1.6f), new(-1.2f, -1.2f), new(-2.7f, -1.9f),
            new(0.0f, -1.15f), new(-1.6f, -1.95f), new(1.15f, -1.2f), new(-0.45f, -1.95f), new(-2.25f, -2.6f), new(0.6f, -2.0f),
            new(-1.05f, -2.65f), new(1.45f, -2.6f), new(0.15f, -2.75f), new(2.15f, -0.95f),
            new(2.6f, -2.3f),
        };

        /// <summary>The front row heaves the shutter with the lock picker (indices into the cast).</summary>
        public static bool Lifter(int i, int n) => i == 0 || (n > 1 && i != 1 && Spots[i].y > -1.5f);

        /// <summary>The one who fetches and wedges the plank.</summary>
        public static int Propper(int n) => n > 1 ? 1 : 0;

        public static Vector3 Stand(int i) => new(Spots[i].x, 0f, Spots[i].y);

        /// <summary>The order of the cast (see the class summary). <paramref name="seats"/> = the arrival's seats (may be null).</summary>
        public static List<Member> Build(ulong[] seats, ulong killer)
        {
            var list = new List<Member>();
            var used = new HashSet<ulong>();
            int seatN = seats?.Length ?? 0;
            if (Fill > 0 || VanTestFlags.Fill) seatN = Mathf.Max(seatN, Mathf.Min(VanModel.SeatCount, Fill > 0 ? Fill : VanModel.SeatCount));
            for (int s = 0; s < seatN && list.Count < MaxCast; s++)
            {
                ulong id = seats != null && s < seats.Length ? seats[s] : ulong.MaxValue;
                if (id == killer && id != ulong.MaxValue) continue;
                list.Add(new Member { Id = id, Seat = s });
                used.Add(id);
            }
            var rest = new List<NetPlayer>();
            foreach (var p in NetPlayer.All)
                if (p != null && p.IsHider && p.NetworkObjectId != killer && !used.Contains(p.NetworkObjectId)) rest.Add(p);
            rest.Sort((a, b) => a.NetworkObjectId.CompareTo(b.NetworkObjectId));
            foreach (var p in rest)
                if (list.Count < MaxCast) list.Add(new Member { Id = p.NetworkObjectId, Seat = -1 });
            while (list.Count < Mathf.Min(Fill, MaxCast)) list.Add(new Member { Id = ulong.MaxValue, Seat = -1 });
            // the bot: the next seat when the van has one left (then nobody waited at the gate), else at the gate
            int seated = 0;
            foreach (var m in list) if (m.Seat >= 0) seated++;
            bool free = seated == list.Count && seatN < VanModel.SeatCount;
            list.Add(new Member { Id = ulong.MaxValue, Seat = free ? seatN : -1, Bot = true });
            return list;
        }

        /// <summary>
        /// The bot's skin: one of the library's that no player wears, picked by <paramref name="seed"/> (the same on
        /// every copy and in both films: the arrival's seed).
        /// </summary>
        public static int BotSkin(int seed)
        {
            int count = Mathf.Max(1, SkinLibrary.Count);
            var worn = new HashSet<int>();
            foreach (var p in NetPlayer.All) if (p != null) worn.Add(p.SkinVar.Value);
            var free = new List<int>();
            for (int i = 0; i < count; i++) if (!worn.Contains(i)) free.Add(i);
            int k = seed & 0x7fffffff;
            return free.Count > 0 ? free[k % free.Count] : k % count;
        }

        static int ArgInt(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int v) ? v : 0;
        }
    }
}
