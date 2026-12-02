using System.Collections.Generic;
using HideAndSeek.Core;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Server side of the shopping carts (2.12, <see cref="ShoppingCart"/>): when a round / walk-around starts on the
    /// garage, one cart per marker the map builder left ("CartSpots" under the map root, 3 per level). Who sits in and
    /// who pushes each cart, the checks for E (alive, not busy / carrying / carried, close enough, the cart nearly
    /// standing), and the free carts' physics (<see cref="CartPhysics.Roll"/>: they roll down the ramps on their own
    /// and keep the speed they were let go with). A rider / pusher is put out when he leaves, dies, is downed, gets
    /// busy (a kill, the carry) or escapes.
    /// </summary>
    public partial class MatchManager
    {
        public NetworkList<CartState> Carts;

        private readonly Dictionary<int, CartPhysics.Body> _cartBodies = new();
        private readonly Dictionary<int, float> _cartSendAt = new(), _cartClankAt = new();
        private bool _cartsSpawned;
        private System.Action _stepCarts;

        private void InitCarts() => Carts = new NetworkList<CartState>();

        private bool CartPhase => (Phase.Value == MatchPhase.Hiding || Phase.Value == MatchPhase.Seeking) && !RaceMode &&
                                  SceneManager.GetActiveScene().name == NetSession.GameScene;

        /// <summary>MatchManager.Update hook (every instance).</summary>
        private void UpdateCarts()
        {
            bool inGame = SceneManager.GetActiveScene().name == NetSession.GameScene && Phase.Value != MatchPhase.Lobby && Phase.Value != MatchPhase.Loading;
            ShoppingCart.Sync(this, inGame && Carts.Count > 0);
            if (!IsServer) return;
            var ph = Phase.Value;
            if (ph == MatchPhase.Lobby || ph == MatchPhase.Loading)
            {
                _cartsSpawned = false;
                if (Carts.Count > 0) Carts.Clear();
                _cartBodies.Clear();
                return;
            }
            if (!_cartsSpawned && CartPhase)
            {
                _cartsSpawned = true;
                SpawnCarts();
            }
            if (Carts.Count > 0) ServerCartTick(Mathf.Min(Time.deltaTime, 0.05f));
        }

        private void SpawnCarts()
        {
            Carts.Clear();
            _cartBodies.Clear();
            var root = GameObject.Find("CartSpots");
            if (root == null) { Debug.Log("[Cart] no CartSpots on this map - no carts"); return; }
            foreach (Transform t in root.transform)
            {
                if (Carts.Count >= 250) break;
                int id = Carts.Count;
                Carts.Add(new CartState { Id = (byte)id, Pos = t.position, Yaw = t.eulerAngles.y, Pusher = CartState.Free, Rider = CartState.Free });
                _cartBodies[id] = new CartPhysics.Body { Pos = t.position, Yaw = t.eulerAngles.y };
            }
            Debug.Log($"[Cart] {Carts.Count} shopping carts on the map");
        }

        /// <summary>The server's free-roll body of cart <paramref name="id"/> (the host shows it as it is).</summary>
        public bool ServerCartBody(int id, out CartPhysics.Body b) => _cartBodies.TryGetValue(id, out b);

        /// <summary>Tests / server: puts cart <paramref name="id"/> (free, standing) at a pose.</summary>
        public void ServerPlaceCart(int id, Vector3 pos, float yaw, Vector3 vel = default)
        {
            if (!IsServer || id < 0 || id >= Carts.Count) return;
            var s = Carts[id];
            s.Pusher = CartState.Free;
            s.Pos = pos;
            s.Yaw = yaw;
            s.Vel = vel;
            Carts[id] = s;
            _cartBodies[id] = new CartPhysics.Body { Pos = pos, Yaw = yaw, Vel = vel, Laden = s.Ridden };
        }

        /// <summary>Why <paramref name="p"/> may not get into / push a cart now (null = he may).</summary>
        public string CartRefusal(NetPlayer p)
        {
            if (p == null || !p.IsSpawned) return "nobody";
            if (!CartPhase) return "not in a round";
            if (p.Life.Value != LifeState.Alive) return "not alive";
            if (p.Busy.Value) return "busy";
            if (p.BodyCarryBusy) return "carrying";
            if (p.Escaped.Value) return "escaped";
            for (int i = 0; i < Carts.Count; i++)
                if (Carts[i].Rider == p.NetworkObjectId || Carts[i].Pusher == p.NetworkObjectId) return "already at a cart";
            return null;
        }

        public void ServerCart(NetPlayer p, byte cart, CartAction action, Vector3 pos, float yaw, Vector3 vel)
        {
            if (!IsServer || p == null || cart >= Carts.Count) return;
            var s = Carts[cart];
            _cartBodies.TryGetValue(cart, out var b);
            switch (action)
            {
                case CartAction.Exit:
                    if (s.Rider != p.NetworkObjectId) return;
                    s.Rider = CartState.Free;
                    Carts[cart] = s;
                    Debug.Log($"[Cart] {p.Nick} got out of cart {cart}");
                    return;
                case CartAction.Release:
                    if (s.Pusher != p.NetworkObjectId) return;
                    if (Vector3.Distance(pos, p.transform.position) < 3f && !float.IsNaN(pos.x)) { b.Pos = pos; b.Yaw = yaw; }
                    vel.y = 0f;
                    b.Vel = float.IsNaN(vel.x) ? Vector3.zero : Vector3.ClampMagnitude(vel, CartTuning.MaxSpeed);
                    ServerFreeCart(cart, s, b, "let go by " + p.Nick);
                    return;
            }
            string why = CartRefusal(p);
            Vector3 at = CartPoseNow(cart, s, b, out float atYaw);
            var rot = Quaternion.Euler(0f, atYaw, 0f);
            if (action == CartAction.Enter)
            {
                if (why == null && s.Ridden) why = "taken";
                float d = Vector3.Distance(p.transform.position, at + rot * new Vector3(0f, 0f, 0f));
                if (why == null && (d > CartTuning.EnterRange + 0.8f || Mathf.Abs(p.transform.position.y - at.y) > 1.2f)) why = $"too far ({d:0.0} m)";
                if (why == null && !s.Pushed && b.Vel.magnitude > 2f) why = "rolling";
                if (why != null) { Debug.Log($"[Cart] {p.Nick} cannot get into cart {cart}: {why}"); return; }
                s.Rider = p.NetworkObjectId;
                Carts[cart] = s;
                b.Laden = true;
                _cartBodies[cart] = b;
                Debug.Log($"[Cart] {p.Nick} gets into cart {cart}");
            }
            else if (action == CartAction.Grab)
            {
                if (why == null && s.Pushed) why = "taken";
                float d = Vector3.Distance(p.transform.position, at + rot * CartModel.HandlePos);
                if (why == null && d > CartTuning.GrabRange + 1f) why = $"too far ({d:0.0} m)";
                if (why != null) { Debug.Log($"[Cart] {p.Nick} cannot push cart {cart}: {why}"); return; }
                b.Pos = at;
                b.Yaw = atYaw;
                b.Vel = Vector3.zero;
                _cartBodies[cart] = b;
                s.Pos = at;
                s.Yaw = atYaw;
                s.Vel = Vector3.zero;
                s.Pusher = p.NetworkObjectId;
                s.Epoch++;
                Carts[cart] = s;
                Debug.Log($"[Cart] {p.Nick} pushes cart {cart} (epoch {s.Epoch})");
            }
        }

        /// <summary>Where the cart is now: the pusher's live pack while pushed, else the free body.</summary>
        private static Vector3 CartPoseNow(int i, CartState s, CartPhysics.Body b, out float yaw)
        {
            if (s.Pushed)
            {
                var pu = NetPlayer.Find(s.Pusher);
                var pk = pu != null ? pu.CartPush.Value : default;
                if (pk.Valid && pk.Index == i && pk.Epoch == s.Epoch) { yaw = pk.Yaw; return pk.Pos; }
            }
            yaw = b.Yaw;
            return b.Pos;
        }

        private void ServerFreeCart(int i, CartState s, CartPhysics.Body b, string why)
        {
            b.Laden = s.Ridden;
            _cartBodies[i] = b;
            s.Pusher = CartState.Free;
            s.Pos = b.Pos;
            s.Yaw = b.Yaw;
            s.Vel = b.Vel;
            Carts[i] = s;
            _cartSendAt[i] = Time.time + 1f / CartTuning.SendRate;
            Debug.Log($"[Cart] cart {i} free at {b.Pos} ({b.Vel.magnitude:0.0} m/s): {why}");
        }

        private static string Unfit(NetPlayer p)
        {
            if (p == null || !p.IsSpawned) return "left";
            if (p.Life.Value != LifeState.Alive) return "not alive";
            if (p.Busy.Value) return "busy";
            if (p.BodyCarryBusy) return "carrying";
            if (p.Escaped.Value) return "escaped";
            return null;
        }

        private void ServerCartTick(float dt)
        {
            bool phaseOk = CartPhase;
            for (int i = 0; i < Carts.Count; i++)
            {
                var s = Carts[i];
                _cartBodies.TryGetValue(i, out var b);
                if (s.Ridden)
                {
                    string why = phaseOk ? Unfit(NetPlayer.Find(s.Rider)) : "round over";
                    if (why != null)
                    {
                        s.Rider = CartState.Free;
                        Carts[i] = s;
                        b.Laden = false;
                        Debug.Log($"[Cart] rider of cart {i} put out ({why})");
                    }
                }
                if (s.Pushed)
                {
                    var pu = NetPlayer.Find(s.Pusher);
                    string why = phaseOk ? Unfit(pu) : "round over";
                    var pk = pu != null ? pu.CartPush.Value : default;
                    bool live = pk.Valid && pk.Index == i && pk.Epoch == s.Epoch;
                    if (why == null && live && Vector3.Distance(pk.Pos, pu.transform.position) > 2.8f) why = "too far from the cart";
                    if (live) { b.Pos = pk.Pos; b.Yaw = pk.Yaw; }
                    if (why != null) { b.Vel = Vector3.zero; ServerFreeCart(i, s, b, why); continue; }
                    _cartBodies[i] = b;
                    continue;
                }
                // Free: roll (down a ramp, or with the speed it was let go with).
                var view = ShoppingCart.Get(i);
                if (view == null || view.Box == null) continue;
                bool wasMoving = b.Vel.sqrMagnitude > 1e-4f;
                b.Laden = s.Ridden;
                int steps = dt > 0.02f ? 2 : 1;
                float hit = 0f;
                for (int k = 0; k < steps; k++) hit = Mathf.Max(hit, CartPhysics.Roll(ref b, dt / steps, view.Box));
                _cartBodies[i] = b;
                if (hit > 0.6f && (!_cartClankAt.TryGetValue(i, out float ca) || Time.time >= ca))
                {
                    _cartClankAt[i] = Time.time + 0.3f;
                    CartClankRpc((byte)i, hit);
                }
                bool moving = b.Vel.sqrMagnitude > 1e-4f;
                bool due = !_cartSendAt.TryGetValue(i, out float at) || Time.time >= at;
                if ((moving && due) || (wasMoving && !moving) || (moving && hit > 0f))
                {
                    _cartSendAt[i] = Time.time + 1f / CartTuning.SendRate;
                    s.Pos = b.Pos;
                    s.Yaw = b.Yaw;
                    s.Vel = b.Vel;
                    Carts[i] = s;
                }
            }
        }

        /// <summary>Server -> everybody: cart <paramref name="cart"/> hit something (the clank).</summary>
        [Rpc(SendTo.Everyone)]
        public void CartClankRpc(byte cart, float speed) => ShoppingCart.Get(cart)?.Clank(speed);
    }
}
