using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Shopping carts on the player (2.12): the pusher writes the pose of the cart he pushes here (owner-authoritative,
    /// like the go-kart's <see cref="KartDrive"/>), everybody else shows it (<see cref="ShoppingCart"/>). Requests go to
    /// the server, which keeps who sits in / pushes which cart (<see cref="MatchManager.Carts"/>).
    /// </summary>
    public partial class NetPlayer
    {
        public readonly NetworkVariable<CartPack> CartPush = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

        private float _nextCartSend;

        /// <summary>Owner: publishes the pushed cart's pose (at most ~20 times a second, only when it changed).</summary>
        public void SendCartPack(CartPack pack, bool force = false)
        {
            if (!IsOwner || !IsSpawned) return;
            if (!force && Time.unscaledTime < _nextCartSend) return;
            _nextCartSend = Time.unscaledTime + 1f / 20f;
            if (!pack.Equals(CartPush.Value)) CartPush.Value = pack;
        }

        /// <summary>Owner -> server: get in / out of, grab / let go of cart <paramref name="cart"/> (pose and speed for a release).</summary>
        [Rpc(SendTo.Server)]
        public void RequestCartRpc(byte cart, byte action, Vector3 pos, float yaw, Vector3 vel) =>
            MatchManager.Instance?.ServerCart(this, cart, (CartAction)action, pos, yaw, vel);

    }
}
