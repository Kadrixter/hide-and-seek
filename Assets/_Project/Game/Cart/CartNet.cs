using System;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>Tuning of the shopping carts on the map.</summary>
    public static class CartTuning
    {
        /// <summary>Pusher's root -> cart origin (the hands on the handle, arms a little bent).</summary>
        public const float PushDist = 0.98f;
        public const float EnterRange = 2.3f, GrabRange = 1.7f;
        /// <summary>Rolling resistance (m/s^2) of a free cart; with a rider a bit more.</summary>
        public const float Rolling = 0.85f, RollingRider = 1.05f;
        public const float MaxSpeed = 8.5f;
        /// <summary>Speed kept along a wall's normal after a hit (the rest bounces off).</summary>
        public const float Bounce = 0.35f;
        /// <summary>A free cart standing on less than this slope pull (m/s^2) stays put.</summary>
        public const float StaticPull = 0.45f;
        /// <summary>Highest step up / down the cart rolls over (kerbs, slab joints); more = a wall / an edge.</summary>
        public const float StepUp = 0.12f, StepDown = 0.3f;
        /// <summary>Most the cart turns while pushed (deg/s) - it swings round after the pusher, a little late.</summary>
        public const float PushTurnRate = 260f;
        /// <summary>Server writes of a moving free cart (per second).</summary>
        public const float SendRate = 15f;
    }

    /// <summary>A shopping cart on the map (server-written).</summary>
    public struct CartState : INetworkSerializable, IEquatable<CartState>
    {
        public const ulong Free = ulong.MaxValue;
        public byte Id;
        public Vector3 Pos;
        public float Yaw;
        /// <summary>Velocity of a free (rolling) cart, for the clients' extrapolation.</summary>
        public Vector3 Vel;
        public ulong Pusher, Rider;
        /// <summary>+1 at every grab: a pusher's pack from an older grab is ignored.</summary>
        public byte Epoch;

        public bool Pushed => Pusher != Free;
        public bool Ridden => Rider != Free;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Id);
            s.SerializeValue(ref Pos);
            s.SerializeValue(ref Yaw);
            s.SerializeValue(ref Vel);
            s.SerializeValue(ref Pusher);
            s.SerializeValue(ref Rider);
            s.SerializeValue(ref Epoch);
        }

        public bool Equals(CartState o) => Id == o.Id && Pos == o.Pos && Yaw == o.Yaw && Vel == o.Vel && Pusher == o.Pusher && Rider == o.Rider && Epoch == o.Epoch;
    }

    /// <summary>Pose of the cart a player pushes, written by the pusher ~20 times a second (owner-authoritative).</summary>
    public struct CartPack : INetworkSerializable, IEquatable<CartPack>
    {
        /// <summary>0 = pushes nothing, else the cart id + 1.</summary>
        public byte Cart;
        public byte Epoch;
        public Vector3 Pos;
        public float Yaw;
        public Vector3 Vel;

        public bool Valid => Cart != 0;
        public int Index => Cart - 1;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Cart);
            s.SerializeValue(ref Epoch);
            s.SerializeValue(ref Pos);
            s.SerializeValue(ref Yaw);
            s.SerializeValue(ref Vel);
        }

        public bool Equals(CartPack o) => Cart == o.Cart && Epoch == o.Epoch && (Pos - o.Pos).sqrMagnitude < 1e-6f && Mathf.Abs(Yaw - o.Yaw) < 0.01f && (Vel - o.Vel).sqrMagnitude < 1e-4f;
    }

    /// <summary>What a player asks the server about a cart.</summary>
    public enum CartAction : byte { Enter = 1, Exit = 2, Grab = 3, Release = 4 }
}
