using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// One shopping cart on the map, on every client (2.12): the model (<see cref="CartModel"/>) with a box collider
    /// (players walk into it, other carts bump it), shown where the authority says - the server's free roll
    /// (<see cref="CartState"/>, extrapolated with its velocity), the pusher's pack (<see cref="NetPlayer.CartPush"/>)
    /// or, on the pusher's own client, the local simulation (ShoppingCart.Push.cs). Also the rider's pose and the
    /// local rider's ride (ShoppingCart.Ride.cs) and the castors, tilt, rattle and sounds (ShoppingCart.Fx.cs).
    /// Runs before the character animator (100) so the poses anchored to the cart read this frame's pose.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public partial class ShoppingCart : MonoBehaviour
    {
        private static readonly Dictionary<int, ShoppingCart> _all = new();
        public static IEnumerable<ShoppingCart> All => _all.Values;
        public static ShoppingCart Get(int id) => _all.TryGetValue(id, out var c) ? c : null;

        public int Id { get; private set; }
        public CartParts Parts { get; private set; }
        public BoxCollider Box { get; private set; }
        /// <summary>Shown pose (floor point between the castors, yaw).</summary>
        public Vector3 Pos { get; private set; }
        public float Yaw { get; private set; }
        /// <summary>Shown velocity (m/s, horizontal).</summary>
        public Vector3 Velocity { get; private set; }
        public float Speed => Velocity.magnitude;

        private Vector3 _target;
        private float _targetYaw;
        private Vector3 _targetVel;
        private CartState _lastState;
        private CartPack _lastPack;
        private float _stateAt, _packAt;
        private bool _placed;

        public static ShoppingCart Create(int id, CartState st)
        {
            var go = new GameObject($"ShoppingCart_{id}");
            var c = go.AddComponent<ShoppingCart>();
            c.Id = id;
            c.Parts = CartModel.Build(go.transform);
            c.Box = go.AddComponent<BoxCollider>();
            c.Box.center = CartModel.BoxCenter;
            c.Box.size = CartModel.BoxSize;
            c.Pos = c._target = st.Pos;
            c.Yaw = c._targetYaw = st.Yaw;
            go.transform.SetPositionAndRotation(st.Pos, Quaternion.Euler(0f, st.Yaw, 0f));
            _all[id] = c;
            return c;
        }

        /// <summary>Every client: one view per cart in the list while the garage is loaded, none otherwise.</summary>
        public static void Sync(MatchManager mm, bool show)
        {
            List<int> gone = null;
            foreach (var kv in _all)
                if (kv.Value == null || !show || kv.Key >= mm.Carts.Count) (gone ??= new List<int>()).Add(kv.Key);
            if (gone != null)
                foreach (int id in gone)
                {
                    if (_all.TryGetValue(id, out var c) && c != null) Destroy(c.gameObject);
                    _all.Remove(id);
                }
            if (!show) return;
            for (int i = 0; i < mm.Carts.Count; i++)
                if (!_all.ContainsKey(i)) Create(i, mm.Carts[i]);
        }

        private void OnDestroy()
        {
            if (_all.TryGetValue(Id, out var c) && c == this) _all.Remove(Id);
            RideDestroyed();
            PushDestroyed();
        }

        private CartState State
        {
            get
            {
                var mm = MatchManager.Instance;
                return mm != null && Id < mm.Carts.Count ? mm.Carts[Id] : _lastState;
            }
        }

        private void LateUpdate()
        {
            var mm = MatchManager.Instance;
            if (mm == null) return;
            var st = State;
            float dt = Time.deltaTime;
            if (!st.Equals(_lastState)) { _lastState = st; _stateAt = Time.time; }

            Vector3 prev = Pos;
            if (LocalPush == this) PushStep(st, dt);              // own simulation (ShoppingCart.Push.cs)
            else if (HoldingRelease(st)) { }                      // just let go: keep the local pose until the server has it
            else if (mm.IsServer && !st.Pushed && mm.ServerCartBody(Id, out var b)) SetPose(b.Pos, b.Yaw, false);
            else
            {
                Follow(st);
                float k = 1f - Mathf.Exp(-14f * dt);
                if (!_placed || (Pos - _target).sqrMagnitude > 9f) SetPose(_target, _targetYaw, false);
                else SetPose(Vector3.Lerp(Pos, _target, k), Mathf.LerpAngle(Yaw, _targetYaw, k), false);
            }
            Vector3 v = dt > 1e-5f ? (Pos - prev) / dt : Vector3.zero;
            v.y = 0f;
            Velocity = Vector3.Lerp(Velocity, v, 1f - Mathf.Exp(-10f * dt));
            _placed = true;

            TickFx(dt);       // tilt, castors, rattle (ShoppingCart.Fx.cs)
            TickRider(st);    // rider's pose, the local ride (ShoppingCart.Ride.cs)
            TickPusher(st);   // pusher's arms, the local push (ShoppingCart.Push.cs)
            RideLateUpdate();
        }

        /// <summary>Where the authority puts the cart now (server state or the pusher's pack), extrapolated a little.</summary>
        private void Follow(CartState st)
        {
            if (st.Pushed)
            {
                var pusher = NetPlayer.Find(st.Pusher);
                var pk = pusher != null ? pusher.CartPush.Value : default;
                if (pk.Valid && pk.Index == Id && pk.Epoch == st.Epoch)
                {
                    if (!pk.Equals(_lastPack)) { _lastPack = pk; _packAt = Time.time; }
                    float age = Mathf.Min(Time.time - _packAt, 0.12f);
                    _target = pk.Pos + pk.Vel * age;
                    _targetYaw = pk.Yaw;
                    _targetVel = pk.Vel;
                    return;
                }
            }
            float a = Mathf.Min(Time.time - _stateAt, 0.15f);
            _target = st.Pos + st.Vel * a;
            _targetYaw = st.Yaw;
            _targetVel = st.Vel;
        }

        private void SetPose(Vector3 pos, float yaw, bool _)
        {
            Pos = pos;
            Yaw = Mathf.Repeat(yaw, 360f);
        }

        /// <summary>World point in cart space at the shown pose (ignores the tilt; for prompts and placement).</summary>
        public Vector3 Point(Vector3 local) => Pos + Quaternion.Euler(0f, Yaw, 0f) * local;
        public Vector3 Forward => Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
    }
}
