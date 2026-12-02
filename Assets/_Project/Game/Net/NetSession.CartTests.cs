using System;
using System.Collections;
using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Shopping cart tests (2.12, no -autostart: the host starts the garage walk-around itself):
    ///  -testcart &lt;dir&gt; (host): carts on the map, close-ups of the model, waits for the client to sit in cart 0,
    ///      pushes it (walk + run: speed not slowed), lets go running (it rolls on), a free cart down the ramp from P 0
    ///      to P -1 (never under the floor), then pushes into whatever is ahead (never into a wall). [CartTest] PASS / FAIL.
    ///  -testcartride &lt;dir&gt; (client): sits in cart 0 once the host has put it out (pose check, own view), rides,
    ///      gets out after the ride (outside the cart, controller on).
    /// </summary>
    public partial class NetSession
    {
        private static void CLog(string s) => Debug.Log("[CartTest] " + s);

        private void StartCartTests(Func<string, bool> has)
        {
            if (has("-testcart")) StartCoroutine(CartHostTest(ArgOr("-testcart", "")));
            if (has("-testcartride")) StartCoroutine(CartRideTest(ArgOr("-testcartride", "")));
        }

        private static readonly Vector3 CartTestSpot = new(-20f, 0f, -11.75f); // the aisle south of the middle, free far to the east

        private static IEnumerator WaitCartRound()
        {
            while (true)
            {
                var mm = MatchManager.Instance;
                if (mm != null && mm.Phase.Value == MatchPhase.Seeking && mm.Carts.Count > 0 && ShoppingCart.Get(0) != null &&
                    NetPlayer.Local != null && !NetPlayer.Local.Busy.Value) break;
                yield return null;
            }
            yield return new WaitForSeconds(3f);
        }

        /// <summary>A temporary lamp so the dark garage shows in the close-ups.</summary>
        private static GameObject CartLamp(Vector3 at)
        {
            var go = new GameObject("CartTestLamp");
            go.transform.position = at;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 9f;
            l.intensity = 2.2f;
            l.color = new Color(1f, 0.95f, 0.88f);
            l.shadows = LightShadows.Soft;
            return go;
        }

        private static void CartShots(string dir, string name, ShoppingCart c, params Vector3[] camLocal)
        {
            for (int i = 0; i < camLocal.Length; i++)
                CamShot(dir, $"{name}_{i}", c.transform.TransformPoint(camLocal[i]), c.transform.TransformPoint(new Vector3(0f, 0.6f, 0f)));
        }

        /// <summary>Free floor near <paramref name="want"/> where the cart fits (searched on a grid).</summary>
        private static Vector3 CartFreeSpot(Vector3 want, float yaw, Collider self)
        {
            for (float r = 0f; r < 8f; r += 1f)
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = want + Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * r;
                    if (!CartPhysics.Ground(p, self, out float y, out _) || Mathf.Abs(y - want.y) > 0.3f) continue;
                    p.y = y;
                    if (!CartPhysics.Blocked(p, yaw, self) && !CartPhysics.Blocked(p + Quaternion.Euler(0f, yaw, 0f) * Vector3.back * 1.2f, yaw, self)) return p;
                    if (r == 0f) break;
                }
            return want;
        }

        private static IEnumerator WalkFor(NetPlayer me, float seconds, bool run, Action<float> each = null)
        {
            me.Motor.CommandProvider = () => new MotorCommand { Move = new Vector2(0f, 1f), Run = run };
            float t = 0f;
            while (t < seconds) { t += Time.deltaTime; each?.Invoke(t); yield return null; }
            me.Motor.CommandProvider = () => new MotorCommand();
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator CartHostTest(string dir)
        {
            float t0 = Time.time;
            while (MatchManager.Instance == null || MatchManager.Instance.Phase.Value != MatchPhase.Lobby || NetPlayer.All.Count < 2)
            {
                if (Time.time - t0 > 60f) break;
                yield return null;
            }
            yield return new WaitForSeconds(4f);
            var mm = MatchManager.Instance;
            CLog("walk-around: " + mm.ServerConsoleWorld(1));
            yield return WaitCartRound();
            var me = NetPlayer.Local;
            CLog($"carts on the map: {mm.Carts.Count} (expected 9)" + (mm.Carts.Count >= 6 ? " PASS" : " FAIL"));
            for (int i = 0; i < mm.Carts.Count; i++)
            {
                var s = mm.Carts[i];
                var v = ShoppingCart.Get(i);
                bool under = v != null && CartPhysics.Ground(s.Pos, v.Box, out float gy, out _) && Mathf.Abs(gy - s.Pos.y) < 0.05f;
                CLog($"cart {i} at {s.Pos} yaw {s.Yaw:0} level {HideAndSeek.Map.MapInfo.LevelOf(s.Pos.y)} on the floor {under} blocked {(v != null && CartPhysics.Blocked(s.Pos, s.Yaw, v.Box))}");
            }

            // ---- cart 0 out into the lane next to the ramp top, close-ups
            var c = ShoppingCart.Get(0);
            Vector3 spot = CartFreeSpot(CartTestSpot, 90f, c.Box);
            mm.ServerPlaceCart(0, spot, 90f);
            CLog($"cart 0 placed at {spot}");
            yield return new WaitForSeconds(1f);
            var lamp = CartLamp(c.transform.TransformPoint(new Vector3(1.2f, 2.2f, 1.5f)));
            me.SetCinematicBody(true);
            CartShots(dir, "model", c, new Vector3(1.4f, 1.2f, 1.6f), new Vector3(-1.6f, 0.9f, -0.2f), new Vector3(0.9f, 1.5f, -1.8f),
                new Vector3(0f, 2.2f, 0.25f), new Vector3(0.55f, 0.25f, 0.9f));
            yield return null;

            // ---- wait for the client in the basket
            t0 = Time.time;
            while (!mm.Carts[0].Ridden && Time.time - t0 < 40f) yield return null;
            CLog($"rider in cart 0: {mm.Carts[0].Ridden}" + (mm.Carts[0].Ridden ? " PASS" : " FAIL"));
            yield return new WaitForSeconds(1.5f);
            lamp.transform.position = c.transform.TransformPoint(new Vector3(1.2f, 2.2f, 1.5f));
            CartShots(dir, "rider", c, new Vector3(1.5f, 1.3f, 1.5f), new Vector3(-1.7f, 1.1f, 0.3f), new Vector3(0f, 1.4f, 2.2f));
            var rp = NetPlayer.Find(mm.Carts[0].Rider);
            var cr = rp != null && rp.Character != null ? rp.Character.GetComponent<CartRider>() : null;
            if (rp != null && rp.Character != null)
            {
                float pel = Vector3.Distance(rp.Character.Pelvis.position, c.Parts.Seat.position);
                CLog($"rider pose weight {(cr != null ? cr.Weight : -1f):0.00}, pelvis-seat {pel:0.00} m" + (cr != null && cr.Weight > 0.99f && pel < 0.25f ? " PASS" : " FAIL"));
            }

            // ---- grab the handle: walk behind, E
            me.TeleportLocal(c.Pos - c.Forward * (CartTuning.PushDist + 0.15f), c.Yaw);
            yield return new WaitForSeconds(0.5f);
            LookAt(me, c.Point(CartModel.HandlePos));
            yield return new WaitForSeconds(0.8f);
            var lpc = LocalPlayerController.Instance;
            CLog($"prompt behind the handle: {lpc.Prompt} '{lpc.PromptText}'");
            LocalPlayerController.TestCartE = true;
            yield return new WaitForSeconds(0.8f);
            CLog($"pushing: {ShoppingCart.LocalPush == c}" + (ShoppingCart.LocalPush == c ? " PASS" : " FAIL"));
            me.Motor.SetLook(c.Yaw, -10f);

            // ---- walk, then run: the pusher keeps his speed
            Vector3 a0 = me.transform.position;
            float tw = 0f;
            yield return WalkFor(me, 2.5f, false, t => tw = t);
            float walk = Vector3.Distance(a0, me.transform.position) / tw;
            a0 = me.transform.position;
            int shot = 0;
            yield return WalkFor(me, 2.2f, true, t =>
            {
                tw = t;
                if (shot < 3 && t > 0.5f + shot * 0.6f)
                {
                    lamp.transform.position = c.transform.TransformPoint(new Vector3(0f, 2.4f, 0f));
                    CamShot(dir, $"push_{shot++}", c.transform.TransformPoint(new Vector3(2.2f, 1.3f, 0.2f)), c.transform.TransformPoint(new Vector3(0f, 0.8f, -0.6f)));
                }
            });
            float run = Vector3.Distance(a0, me.transform.position) / tw;
            CLog($"pushing speed: walk {walk:0.00} m/s, run {run:0.00} m/s (player 3.0 / 5.8)" + (walk > 2.6f && run > 4.8f ? " PASS" : " FAIL"));

            // ---- let go running: it rolls on with the rider
            me.Motor.CommandProvider = () => new MotorCommand { Move = new Vector2(0f, 1f), Run = true };
            yield return new WaitForSeconds(0.8f);
            Vector3 rel = c.Pos;
            LocalPlayerController.TestCartE = true;
            yield return null;
            me.Motor.CommandProvider = () => new MotorCommand();
            yield return new WaitForSeconds(0.3f);
            CLog($"let go: pushing {ShoppingCart.LocalPush != null} state pushed {mm.Carts[0].Pushed} vel {mm.Carts[0].Vel.magnitude:0.0} m/s");
            t0 = Time.time;
            while (Time.time - t0 < 10f && (mm.Carts[0].Vel.sqrMagnitude > 1e-4f || Time.time - t0 < 0.5f)) yield return null;
            CLog($"rolled on {Vector3.Distance(rel, c.Pos):0.0} m after the release in {Time.time - t0:0.0} s" + (Vector3.Distance(rel, c.Pos) > 1.5f ? " PASS" : " FAIL"));
            me.Motor.CommandProvider = null;

            // ---- wait for the client to get out, then the ramp
            t0 = Time.time;
            while (mm.Carts[0].Ridden && Time.time - t0 < 20f) yield return null;
            yield return new WaitForSeconds(1f);
            CLog($"rider out: {!mm.Carts[0].Ridden}");
            yield return RampRun(dir, mm, c, lamp);

            // ---- push it into whatever is ahead: never into the wall
            me.TeleportLocal(c.Pos - c.Forward * (CartTuning.PushDist + 0.15f), c.Yaw);
            yield return new WaitForSeconds(0.5f);
            LookAt(me, c.Point(CartModel.HandlePos));
            yield return new WaitForSeconds(0.6f);
            LocalPlayerController.TestCartE = true;
            yield return new WaitForSeconds(0.6f);
            me.Motor.SetLook(c.Yaw, -5f);
            int inWall = 0;
            float moved = 0f;
            Vector3 last = c.Pos;
            yield return WalkFor(me, 9f, true, t =>
            {
                if (CartPhysics.Blocked(c.Pos, c.Yaw, c.Box)) inWall++;
                moved += Vector3.Distance(last, c.Pos);
                last = c.Pos;
            });
            lamp.transform.position = c.transform.TransformPoint(new Vector3(0f, 2.2f, -1.5f));
            CamShot(dir, "wall", c.transform.TransformPoint(new Vector3(-1.6f, 1.6f, -2.2f)), c.transform.TransformPoint(new Vector3(0f, 0.6f, 0.4f)));
            CLog($"pushed into whatever is ahead: moved {moved:0.0} m, frames inside something {inWall}" + (inWall == 0 ? " PASS" : " FAIL"));
            LocalPlayerController.TestCartE = true;
            yield return new WaitForSeconds(0.5f);
            me.SetCinematicBody(false);
            Destroy(lamp);
            CLog("DONE");
        }

        /// <summary>A free cart from the top of the west ramp on P 0, nudged down: it has to end up on P -1, never under a floor.</summary>
        private IEnumerator RampRun(string dir, MatchManager mm, ShoppingCart c, GameObject lamp)
        {
            // West ramp (ParkingGarageBuilder.Ramps[0]): top x -44 at P 0, foot x -66 at P -1, z -7.5..-0.5.
            Vector3 top = CartFreeSpot(new Vector3(-45.5f, 0f, -4f), -90f, c.Box);
            mm.ServerPlaceCart(0, top, -90f, new Vector3(-0.8f, 0f, 0f));
            CLog($"ramp: cart 0 at {top}, nudged down the ramp");
            float t0 = Time.time, minY = 99f;
            int lost = 0, sample = 0;
            var cam = new Vector3(-55f, -0.6f, -10.5f);
            while (Time.time - t0 < 16f)
            {
                var s = mm.Carts[0];
                if (!CartPhysics.Ground(c.Pos, c.Box, out float gy, out _) || c.Pos.y < gy - 0.1f) lost++;
                minY = Mathf.Min(minY, c.Pos.y);
                if (Time.time - t0 > sample * 1.0f)
                {
                    CLog($"ramp t={Time.time - t0:0.0} pos {c.Pos} speed {s.Vel.magnitude:0.00}");
                    if (sample % 2 == 0 && sample <= 10)
                    {
                        lamp.transform.position = c.Pos + new Vector3(1.5f, 2.0f, 0.5f);
                        CamShot(dir, $"ramp_{sample:00}", c.Pos + new Vector3(3.2f, 1.5f, 1.4f), c.Pos + Vector3.up * 0.45f);
                    }
                    sample++;
                }
                if (Time.time - t0 > 3f && s.Vel.sqrMagnitude < 1e-4f) break;
                yield return null;
            }
            bool down = HideAndSeek.Map.MapInfo.LevelOf(c.Pos.y) == 1;
            CLog($"ramp: ended at {c.Pos} (level {HideAndSeek.Map.MapInfo.LevelOf(c.Pos.y)}), lowest y {minY:0.00}, frames off the floor {lost}" + (down && lost == 0 ? " PASS" : " FAIL"));
        }

        private IEnumerator CartRideTest(string dir)
        {
            yield return WaitCartRound();
            var mm = MatchManager.Instance;
            var me = NetPlayer.Local;
            var c = ShoppingCart.Get(0);
            // Wait for the host to put cart 0 out into the aisle and leave it standing.
            float t0 = Time.time, still = 0f;
            while (Time.time - t0 < 60f)
            {
                var s = mm.Carts[0];
                still = (s.Pos - CartTestSpot).sqrMagnitude < 36f && s.Vel.sqrMagnitude < 1e-4f && !s.Pushed ? still + Time.deltaTime : 0f;
                if (still > 3f) break;
                yield return null;
            }
            me.TeleportLocal(c.Point(new Vector3(0.95f, 0f, 0.1f)), c.Yaw - 90f);
            yield return new WaitForSeconds(0.6f);
            LookAt(me, c.Point(new Vector3(0f, 0.78f, 0.02f)));
            yield return new WaitForSeconds(0.8f);
            var lpc = LocalPlayerController.Instance;
            CLog($"rider prompt: {lpc.Prompt} '{lpc.PromptText}'");
            LocalPlayerController.TestCartE = true;
            yield return new WaitForSeconds(1.2f);
            var cc = me.GetComponent<CharacterController>();
            CLog($"riding: {ShoppingCart.LocalRide == c} cc {(cc != null && cc.enabled)} seated {me.Motor.Seated} body shown {me.SeatBodyShown}" + (ShoppingCart.LocalRide == c && (cc == null || !cc.enabled) ? " PASS" : " FAIL"));
            me.Motor.SetLook(c.Yaw, -12f);
            yield return new WaitForSeconds(0.6f);
            Shot(dir, "ride_fp_front");
            me.Motor.SetLook(c.Yaw + 70f, -25f);
            yield return new WaitForSeconds(0.6f);
            Shot(dir, "ride_fp_side");
            me.Motor.SetLook(c.Yaw, -12f);

            // Ride: pushed, let go, stopped.
            bool pushed = false;
            t0 = Time.time;
            int shots = 0;
            while (Time.time - t0 < 60f)
            {
                var s = mm.Carts[0];
                if (s.Pushed) pushed = true;
                if (pushed && shots < 2 && c.Speed > 2f) { Shot(dir, $"ride_fp_moving_{shots++}"); yield return new WaitForSeconds(0.4f); }
                if (pushed && !s.Pushed && s.Vel.sqrMagnitude < 1e-4f) break;
                yield return null;
            }
            CLog($"ride: pushed {pushed}, max shots {shots}");
            yield return new WaitForSeconds(1.5f);
            LocalPlayerController.TestCartE = true;
            yield return new WaitForSeconds(1.2f);
            float off = Vector3.Distance(new Vector3(me.transform.position.x, 0f, me.transform.position.z), new Vector3(c.Pos.x, 0f, c.Pos.z));
            CLog($"got out: riding {ShoppingCart.LocalRide != null} cc {(cc != null && cc.enabled)} {off:0.00} m from the cart" + (ShoppingCart.LocalRide == null && off > 0.6f && cc != null && cc.enabled ? " PASS" : " FAIL"));
            CLog("DONE");
        }
    }
}
