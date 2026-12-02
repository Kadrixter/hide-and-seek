using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Shopping carts on the local player (<see cref="ShoppingCart"/>): "E  wejdź do wózka" looking at a free basket,
    /// "E  pchaj wózek" at the handle from behind. Sitting in one: no walking (the mouse still looks round), E or Space
    /// gets out. Pushing: everything as usual (walk, run, look), E lets go.
    /// </summary>
    public partial class LocalPlayerController
    {
        // test hooks: scripted tests go through the same code as the keyboard
        public static bool TestCartE;

        private int _cartPrompt = -1;
        private float _cartNextRequest;

        /// <summary>FindPrompt: the basket or the handle of the nearest cart in view.</summary>
        private bool TryCartPrompt(Vector3 eye, Vector3 fwd, MatchPhase phase, out PromptKind kind, out Vector3 pos, out string text, out float dist)
        {
            kind = PromptKind.None;
            pos = default;
            text = null;
            dist = float.MaxValue;
            _cartPrompt = -1;
            var mm = MatchManager.Instance;
            if (mm == null || (phase != MatchPhase.Hiding && phase != MatchPhase.Seeking) || ShoppingCart.LocalPush != null || ShoppingCart.LocalRide != null) return false;
            if (_p.Motor.IsProne || mm.CartRefusal(_p) != null) return false;
            foreach (var c in ShoppingCart.All)
            {
                if (c == null || c.Id >= mm.Carts.Count) continue;
                var st = mm.Carts[c.Id];
                // Basket: free, nearly standing.
                if (!st.Ridden && c.Speed < 1.5f)
                {
                    Vector3 basket = c.Point(new Vector3(0f, 0.78f, 0.02f));
                    float d = Vector3.Distance(eye, basket);
                    if (d <= CartTuning.EnterRange && d < dist && InView(eye, fwd, basket, 40f, c.transform))
                    {
                        dist = d;
                        pos = basket + Vector3.up * 0.25f;
                        kind = PromptKind.CartRide;
                        _cartPrompt = c.Id;
                    }
                }
                // Handle: nobody pushes it and the player stands behind it.
                if (!st.Pushed)
                {
                    Vector3 handle = c.Point(CartModel.HandlePos);
                    float d = Vector3.Distance(eye, handle);
                    Vector3 rel = transform.position - c.Pos;
                    bool behind = Vector3.Dot(rel, c.Forward) < -0.2f;
                    if (behind && d <= CartTuning.GrabRange && d - 0.3f < dist && InView(eye, fwd, handle, 50f, c.transform))
                    {
                        dist = d - 0.3f;
                        pos = handle + Vector3.up * 0.15f;
                        kind = PromptKind.CartPush;
                        _cartPrompt = c.Id;
                    }
                }
            }
            if (_cartPrompt < 0) return false;
            text = kind == PromptKind.CartRide ? "E  wejdź do wózka" : "E  pchaj wózek";
            return true;
        }

        private void CartPromptE(PromptKind kind)
        {
            if (_cartPrompt < 0 || Time.time < _cartNextRequest) return;
            _cartNextRequest = Time.time + 0.6f;
            _ignoreEThisFrame = true;
            var c = ShoppingCart.Get(_cartPrompt);
            if (c == null) return;
            _p.RequestCartRpc((byte)c.Id, (byte)(kind == PromptKind.CartRide ? CartAction.Enter : CartAction.Grab), c.Pos, c.Yaw, Vector3.zero);
        }

        /// <summary>Update: true while sitting in a cart (everything else is skipped); pushing only takes E.</summary>
        private bool CartTick(Keyboard kb)
        {
            var ride = ShoppingCart.LocalRide;
            if (ride != null)
            {
                _p.Motor.MovementEnabled = false;
                var cc = _p.GetComponent<CharacterController>();
                if (cc != null && cc.enabled) cc.enabled = false;
                if (((KeyOrPad.Down(Key.E) || KeyOrPad.Down(Key.Space)) && !_ignoreEThisFrame) || TestCartE)
                {
                    TestCartE = false;
                    _ignoreEThisFrame = true;
                    ride.RequestRideExit();
                }
                return true;
            }
            var push = ShoppingCart.LocalPush;
            if (push != null && ((KeyOrPad.Down(Key.E) && !_ignoreEThisFrame) || TestCartE))
            {
                TestCartE = false;
                _ignoreEThisFrame = true;
                push.RequestRelease();
            }
            return false;
        }
    }
}
