using HideAndSeek.Core;
using HideAndSeek.Game.UI;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// The rider in the basket: his sitting pose on every client (<see cref="CartRider"/>: legs over the front, arms over
    /// the sides) and, on his own client, the ride - controller off, seated, the root kept under the basket, the camera
    /// in the posed head (<see cref="CartRideView"/>), the mouse still looks round; E / Space gets out beside the cart
    /// (the server frees the basket). Put out by the server (dead, downed, busy) he lands beside it too.
    /// </summary>
    public partial class ShoppingCart
    {
        /// <summary>The cart the local player sits in (null = none).</summary>
        public static ShoppingCart LocalRide { get; private set; }

        private CartRider _riderPose;
        private NetPlayer _riderPlayer, _localRider;
        private float _rideLeftUntil;

        private void TickRider(CartState st)
        {
            var rider = st.Ridden ? NetPlayer.Find(st.Rider) : null;
            if (rider != null && !rider.IsSpawned) rider = null;
            if (!(rider == _riderPlayer && (_riderPose != null || rider == null)))
            {
                if (_riderPose != null) _riderPose.Release();
                _riderPose = null;
                _riderPlayer = rider;
                if (rider != null && rider.Character != null)
                {
                    _riderPose = rider.Character.gameObject.AddComponent<CartRider>();
                    _riderPose.Init(this, rider);
                }
            }
            bool mine = rider != null && rider.IsOwner && Time.time >= _rideLeftUntil;
            if (mine && _localRider == null) BeginRide(rider);
            else if (!mine && _localRider != null) EndRide(true);
        }

        private void BeginRide(NetPlayer me)
        {
            _localRider = me;
            LocalRide = this;
            var cc = me.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.enabled = false;
                if (Box != null) Physics.IgnoreCollision(cc, Box, true);
            }
            me.Motor.Seated = true;
            if (me.GetComponent<CartRideView>() == null) me.gameObject.AddComponent<CartRideView>();
            GameHud.Toast("Siedzisz w wózku :D   E / Spacja - wysiądź", 4f);
            Debug.Log($"[Cart] {me.Nick} sits in cart {Id}");
        }

        private void EndRide(bool placeOutside)
        {
            var me = _localRider;
            _localRider = null;
            if (LocalRide == this) LocalRide = null;
            if (me == null) return;
            me.Motor.Seated = false;
            var view = me.GetComponent<CartRideView>();
            if (view != null) view.End();
            var cc = me.GetComponent<CharacterController>();
            bool free = me.Life.Value != LifeState.Dead && !me.Busy.Value;
            if (placeOutside && free)
            {
                Vector3 exit = FindExit(me);
                me.TeleportLocal(exit, me.transform.eulerAngles.y);
                Debug.Log($"[Cart] {me.Nick} gets out of cart {Id} at {exit}");
            }
            if (cc != null)
            {
                if (Box != null) Physics.IgnoreCollision(cc, Box, false);
                if (free) cc.enabled = true;
            }
        }

        /// <summary>E / Space as the rider: get out (the server frees the basket).</summary>
        public void RequestRideExit()
        {
            if (_localRider == null) return;
            var me = _localRider;
            _rideLeftUntil = Time.time + 1.2f;
            me.RequestCartRpc((byte)Id, (byte)CartAction.Exit, Pos, Yaw, Vector3.zero);
            EndRide(true);
        }

        /// <summary>After the cart moved this frame: the local rider's root under the basket.</summary>
        private void RideLateUpdate()
        {
            var me = _localRider;
            if (me == null) return;
            var cc = me.GetComponent<CharacterController>();
            if (cc != null && cc.enabled) cc.enabled = false;
            // Root on the floor under the basket; the body hangs on the seat, the camera on the head (CartRideView).
            me.transform.position = Point(new Vector3(0f, 0f, -0.05f));
        }

        /// <summary>A free spot beside the cart to step out to (sides, back, front), else just behind it.</summary>
        private Vector3 FindExit(NetPlayer me)
        {
            Vector3[] spots = { new(0.85f, 0f, -0.1f), new(-0.85f, 0f, -0.1f), new(0f, 0f, -1.3f), new(0f, 0f, 1.15f), new(1.0f, 0f, 0.6f), new(-1.0f, 0f, 0.6f) };
            var cc = me.GetComponent<CharacterController>();
            float r = cc != null ? cc.radius : 0.3f;
            foreach (var s in spots)
            {
                Vector3 p = Point(s);
                if (!CartPhysics.Ground(p, Box, out float y, out _) || Mathf.Abs(y - Pos.y) > 0.4f) continue;
                p.y = y + 0.02f;
                if (Physics.CheckCapsule(p + Vector3.up * (r + 0.05f), p + Vector3.up * (1.75f - r), r, CartPhysics.Mask, QueryTriggerInteraction.Ignore)) continue;
                return p;
            }
            return Point(new Vector3(0f, 0.05f, -1.3f));
        }

        private void RideDestroyed()
        {
            if (_localRider != null) EndRide(false);
            if (_riderPose != null) _riderPose.Release();
        }
    }
}
