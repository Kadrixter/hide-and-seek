using HideAndSeek.Core;
using HideAndSeek.Game.UI;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Pushing: the pusher's arms on every client (<see cref="CartPusherPose"/>) and, on the pusher's own client, the
    /// cart held in front of him - it swings round after his yaw (a little late), sits <see cref="CartTuning.PushDist"/>
    /// in front of him, never goes through a wall, a car or another cart and never over an edge; when it is stopped the
    /// pusher is held back behind the handle (so neither goes through). Walking and running are not slowed. The pose
    /// goes out ~20 times a second (<see cref="NetPlayer.SendCartPack"/>). E lets go: the cart keeps rolling with the
    /// pusher's speed (the server takes over).
    /// </summary>
    public partial class ShoppingCart
    {
        /// <summary>The cart the local player pushes (null = none).</summary>
        public static ShoppingCart LocalPush { get; private set; }

        private CartPusherPose _pusherPose;
        private NetPlayer _pusherPlayer, _localPusher;
        private byte _pushEpoch;
        private int _releasedEpoch = -1;
        private Vector3 _pushVel;
        private bool _holdRelease;

        private void TickPusher(CartState st)
        {
            var pusher = st.Pushed ? NetPlayer.Find(st.Pusher) : null;
            if (pusher != null && !pusher.IsSpawned) pusher = null;
            if (!(pusher == _pusherPlayer && (_pusherPose != null || pusher == null)))
            {
                if (_pusherPose != null) _pusherPose.Release();
                _pusherPose = null;
                _pusherPlayer = pusher;
                if (pusher != null && pusher.Character != null)
                {
                    _pusherPose = pusher.Character.gameObject.AddComponent<CartPusherPose>();
                    _pusherPose.Init(this);
                }
            }
            bool mine = pusher != null && pusher.IsOwner && st.Epoch != _releasedEpoch;
            if (mine && _localPusher == null) BeginPush(pusher, st.Epoch);
            else if (!mine && _localPusher != null) EndPush(false);
        }

        private void BeginPush(NetPlayer me, byte epoch)
        {
            _localPusher = me;
            LocalPush = this;
            _pushEpoch = epoch;
            _pushVel = Vector3.zero;
            var cc = me.GetComponent<CharacterController>();
            if (cc != null && Box != null) Physics.IgnoreCollision(cc, Box, true);
            GameHud.Toast("Pchasz wózek   E - puść (rozpędzony pojedzie dalej sam)", 3.5f);
            Debug.Log($"[Cart] {me.Nick} pushes cart {Id} (epoch {epoch})");
        }

        private void EndPush(bool released)
        {
            var me = _localPusher;
            _localPusher = null;
            if (LocalPush == this) LocalPush = null;
            if (me == null) return;
            var cc = me.GetComponent<CharacterController>();
            if (cc != null && Box != null) Physics.IgnoreCollision(cc, Box, false);
            if (me.IsSpawned && me.IsOwner) me.SendCartPack(default, true);
            if (released) Debug.Log($"[Cart] {me.Nick} lets go of cart {Id} at {Pos} ({_pushVel.magnitude:0.0} m/s)");
        }

        /// <summary>E while pushing: let go; it rolls on with the speed it had.</summary>
        public void RequestRelease()
        {
            var me = _localPusher;
            if (me == null) return;
            _releasedEpoch = _pushEpoch;
            _holdRelease = true;
            me.RequestCartRpc((byte)Id, (byte)CartAction.Release, Pos, Yaw, _pushVel);
            EndPush(true);
        }

        /// <summary>Right after letting go: the local pose stays until the server's state has the cart free again.</summary>
        private bool HoldingRelease(CartState st)
        {
            if (!_holdRelease) return false;
            if (!st.Pushed || st.Epoch != _releasedEpoch) { _holdRelease = false; _stateAt = Time.time; return false; }
            return true;
        }

        /// <summary>The local pusher's step (LateUpdate, after the motor moved him this frame).</summary>
        private void PushStep(CartState st, float dt)
        {
            var me = _localPusher;
            if (me == null || dt <= 0f) return;
            bool can = me.Life.Value == LifeState.Alive && !me.Busy.Value && !me.Motor.IsProne && !me.BodyCarryBusy && LocalRide == null;
            if (!can) { RequestRelease(); return; }

            // Yaw swings round after the pusher's body yaw.
            float want = me.transform.eulerAngles.y;
            float yaw = Mathf.MoveTowardsAngle(Yaw, want, CartTuning.PushTurnRate * dt);
            Vector3 from = Pos;
            Vector3 player = me.transform.position;
            Vector3 target = player + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * CartTuning.PushDist;
            target.y = from.y;
            if (CartPhysics.Blocked(from, yaw, Box)) yaw = Yaw; // the turn alone would push it into something
            Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            target = player + fwd * CartTuning.PushDist;
            target.y = from.y;

            bool free = CartPhysics.Move(from, target, yaw, Box, out var reached, out _);
            if (!free)
            {
                // Try sliding along the wall (the part of the move that does not go into it).
                Vector3 d = target - from;
                d.y = 0f;
                Vector3 side = Vector3.Project(d, Quaternion.Euler(0f, yaw, 0f) * Vector3.right);
                if (side.sqrMagnitude > 1e-6f && CartPhysics.Move(reached, reached + side, yaw, Box, out var slid, out _)) reached = slid;
            }
            Vector3 pos = reached;
            var box = Box;
            if (CartPhysics.Depenetrate(ref pos, yaw, box) && CartPhysics.Ground(pos, box, out float gy, out _)) pos.y = gy;

            // The pusher stays behind the handle: where the cart could not follow, he is held back.
            Vector3 behind = pos - fwd * CartTuning.PushDist;
            Vector3 corr = behind - player;
            corr.y = 0f;
            if (corr.magnitude > 0.9f) { RequestRelease(); return; } // something tore them apart (teleport, elevator...)
            float ahead = Vector3.Dot(-corr, fwd);
            if (ahead > 0.02f || corr.magnitude > 0.25f)
            {
                var cc = me.GetComponent<CharacterController>();
                if (cc != null && cc.enabled) cc.Move(Vector3.ClampMagnitude(corr, 0.5f));
            }

            Vector3 v = (pos - from) / dt;
            v.y = 0f;
            _pushVel = Vector3.Lerp(_pushVel, v, 1f - Mathf.Exp(-12f * dt));
            SetPose(pos, yaw, false);
            me.SendCartPack(new CartPack { Cart = (byte)(Id + 1), Epoch = _pushEpoch, Pos = pos, Yaw = Yaw, Vel = _pushVel });
        }

        private void PushDestroyed()
        {
            if (_localPusher != null) EndPush(false);
            if (_pusherPose != null) _pusherPose.Release();
        }
    }
}
