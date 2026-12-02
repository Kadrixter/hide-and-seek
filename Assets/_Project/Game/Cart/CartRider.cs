using HideAndSeek.Characters;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// The rider's body in a shopping cart, on every client (after the character animator, like the go-kart's
    /// KartRider): anchored to the basket's seat point, not the player root. Sits on the basket floor leaning back
    /// against the gate, the legs up over the front rim with the feet sticking out (they kick a little), the arms
    /// hanging out over the side rims - and up in the air when the cart goes fast. The head turns with the rider's
    /// look. Blends in / out over ~0.35 s; remote riders' footsteps are muted meanwhile.
    /// </summary>
    [DefaultExecutionOrder(106)]
    public sealed class CartRider : MonoBehaviour
    {
        private const float BlendTime = 0.35f;
        private ShoppingCart _cart;
        private NetPlayer _p;
        private BlockyCharacter _c;
        private float _w, _wheee, _look;
        private bool _wanted = true;
        private FootstepAudio _steps;
        private float _stepsVolume = -1f;

        public float Weight => _w;

        public void Init(ShoppingCart cart, NetPlayer p)
        {
            _cart = cart;
            _p = p;
            _c = GetComponent<BlockyCharacter>();
            if (!p.IsOwner)
            {
                _steps = p.GetComponent<FootstepAudio>();
                if (_steps != null) { _stepsVolume = _steps.MasterVolume; _steps.MasterVolume = 0f; }
            }
        }

        public void Release() => _wanted = false;

        private void Finish()
        {
            if (_steps != null && _stepsVolume >= 0f) _steps.MasterVolume = _stepsVolume;
            _steps = null;
            Destroy(this);
        }

        private void LateUpdate()
        {
            if (_cart == null || _cart.Parts == null || _c == null || _p == null || !_c.IsBuilt || _c.IsRagdoll) { Finish(); return; }
            float dt = Time.deltaTime;
            _w = Mathf.MoveTowards(_w, _wanted ? 1f : 0f, dt / BlendTime);
            if (!_wanted && _w <= 0f) { Finish(); return; }

            var seat = _cart.Parts.Seat;
            var pose = SeatPose(seat, dt);
            var root = _c.transform;
            Quaternion toRoot = Quaternion.Inverse(root.rotation) * seat.rotation;
            pose.PelvisPos = root.InverseTransformPoint(seat.position) + toRoot * pose.PelvisPos;
            pose.Pelvis = toRoot * pose.Pelvis;
            var cur = CharacterPose.Capture(_c);
            pose.PropR = cur.PropR;
            float k = _w * _w * (3f - 2f * _w);
            CharacterPose.Lerp(cur, pose, k).Apply(_c);
        }

        /// <summary>The sitting pose in seat space (origin on the basket floor, +Z = the front of the cart).</summary>
        private CharacterPose SeatPose(Transform seat, float dt)
        {
            float speed = _cart.Speed;
            _wheee = Mathf.Lerp(_wheee, Mathf.Clamp01((speed - 1.5f) / 2.5f), 1f - Mathf.Exp(-3f * dt));
            // Head follows the player's look (root yaw vs the cart), within what a neck does.
            float look = Mathf.Clamp(Mathf.DeltaAngle(seat.eulerAngles.y, _p.transform.eulerAngles.y), -75f, 75f);
            _look = Mathf.LerpAngle(_look, look, 1f - Mathf.Exp(-8f * dt));
            float t = Time.time + _p.NetworkObjectId * 1.7f;

            var p = CharacterPose.Identity;
            p.PelvisPos = new Vector3(0f, 0.12f, 0.03f);
            p.Pelvis = Quaternion.Euler(-24f + _wheee * 6f, 0f, 0f);
            p.Torso = Quaternion.Euler(4f + 2f * Mathf.Sin(t * 1.3f), _look * 0.2f, 2.5f * Mathf.Sin(t * 0.9f));
            p.Head = Quaternion.Euler(10f - _wheee * 14f, _look * 0.8f, 0f);

            // Legs up over the front rim, the feet out past it, kicking a little (more when it goes fast).
            float rimY = CartModel.RimY - CartModel.FloorY;
            for (int leg = 0; leg < 2; leg++)
            {
                float side = leg == 0 ? 1f : -1f;
                float kick = Mathf.Sin(t * (2.2f + _wheee * 5f) + leg * 2.4f) * (0.025f + _wheee * 0.05f);
                p.SolveLeg(leg, new Vector3(side * 0.13f, rimY - 0.01f + kick, 0.6f), new Vector3(side * 0.3f, 1f, 0.2f));
            }
            // Arms out over the side rims, up in the air at speed.
            for (int arm = 0; arm < 2; arm++)
            {
                float side = arm == 0 ? 1f : -1f;
                float swing = Mathf.Sin(t * 1.6f + arm * 1.9f) * 0.03f;
                Vector3 hang = new(side * 0.5f, rimY - 0.12f + swing, -0.02f + swing);
                Vector3 up = new(side * 0.42f, 1.05f + Mathf.Sin(t * 7f + arm) * 0.05f * _wheee, 0.12f);
                Vector3 hand = Vector3.Lerp(hang, up, _wheee);
                p.SolveArm(arm, hand, Vector3.Lerp(new Vector3(side * 1f, 0.2f, -0.6f), new Vector3(side * 1f, -0.3f, -0.3f), _wheee));
            }
            return p;
        }
    }

    /// <summary>
    /// The pusher's arms, on every client: both hands on the cart's handle grip, the upper body leaning in a little;
    /// the legs keep walking (the animator's). Blends in / out over 0.25 s.
    /// </summary>
    [DefaultExecutionOrder(106)]
    public sealed class CartPusherPose : MonoBehaviour
    {
        private ShoppingCart _cart;
        private BlockyCharacter _c;
        private float _w;
        private bool _wanted = true;

        public float Weight => _w;

        public void Init(ShoppingCart cart)
        {
            _cart = cart;
            _c = GetComponent<BlockyCharacter>();
        }

        public void Release() => _wanted = false;

        private void LateUpdate()
        {
            if (_cart == null || _cart.Parts == null || _c == null || !_c.IsBuilt || _c.IsRagdoll) { Destroy(this); return; }
            _w = Mathf.MoveTowards(_w, _wanted ? 1f : 0f, Time.deltaTime / 0.25f);
            if (!_wanted && _w <= 0f) { Destroy(this); return; }
            var cur = CharacterPose.Capture(_c);
            var p = cur;
            p.Torso = cur.Torso * Quaternion.Euler(9f, 0f, 0f);
            var root = _c.transform;
            var h = _cart.Parts.Handle;
            for (int arm = 0; arm < 2; arm++)
            {
                float side = arm == 0 ? 1f : -1f;
                Vector3 grip = root.InverseTransformPoint(h.TransformPoint(new Vector3(side * CartModel.GripHalf, -0.012f, 0f)));
                p.SolveArm(arm, grip, new Vector3(side * 0.8f, -1f, -0.3f));
            }
            float k = _w * _w * (3f - 2f * _w);
            CharacterPose.Lerp(cur, p, k).Apply(_c);
        }
    }

    /// <summary>
    /// Local rider's camera (after the poses, before the shoulder lamp and the view model - like SeatedView): the eye
    /// sits in the posed head, the look stays the player's own (the mouse turns it); the body is drawn, the head hidden.
    /// </summary>
    [DefaultExecutionOrder(121)]
    public sealed class CartRideView : MonoBehaviour
    {
        private NetPlayer _p;
        private HeadBob _bob;
        private Transform _pivot;
        private bool _ended;

        private void Awake() => _p = GetComponent<NetPlayer>();

        public void End()
        {
            _ended = true;
            if (_bob != null) _bob.EyeAnchorWeight = 0f;
            Destroy(this);
        }

        private void LateUpdate()
        {
            if (_ended || _p == null || !_p.IsOwner) return;
            if (ShoppingCart.LocalRide == null) { End(); return; }
            if (_bob == null)
            {
                _bob = GetComponentInChildren<HeadBob>();
                _pivot = _bob != null ? _bob.transform : null;
            }
            if (_bob == null || _p.Character == null || _p.Character.Head == null) return;
            _p.SetSeatBodyShown(true);
            Vector3 eye = _p.Character.Head.position + _pivot.rotation * SeatPoses.EyeOffset;
            _pivot.position = eye;
            _bob.EyeAnchorWorld = eye;
            _bob.EyeAnchorWeight = 1f;
        }
    }
}
