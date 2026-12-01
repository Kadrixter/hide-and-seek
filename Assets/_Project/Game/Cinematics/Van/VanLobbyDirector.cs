using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Plays the lobby start film on this copy (<see cref="VanLobbyTimeline"/>) with the real lobby minibus
    /// (<see cref="LobbyVan"/>): stand-ins of every player sit in it (their skins, the owner drives), the owner's
    /// stand-in walks from where he pressed E to the driver's door, opens it, climbs in, sits, leans out for the door
    /// and slams it (the van rocks, the passengers flinch), turns the key and cranks the tired engine until it
    /// catches; then the idle and a fade to black. The real players' bodies are hidden meanwhile and nobody moves.
    /// Started from the server's start time; runs on local frame time kept on the server clock.
    /// </summary>
    public sealed partial class VanLobbyDirector : MonoBehaviour
    {
        public static VanLobbyDirector Current { get; private set; }
        public static bool Running => Current != null && !Current._done;
        /// <summary>Tests: fixed frame time recording, no resync to the server clock.</summary>
        public static bool Recording;

        public float T => _t;
        public float Length => VanLobbyTimeline.Length(_pack.Crank);

        VanLobbyPack _pack;
        System.Func<double> _clock;
        float _t, _prevT = -1f;
        bool _done;
        LobbyVan _van;
        VanRig _rig;
        CineCamera _cam;
        readonly List<Rider> _riders = new();
        Rider _owner;
        readonly List<Renderer> _hiddenR = new();
        readonly List<Canvas> _hiddenC = new();
        System.Random _rng;

        sealed class Rider
        {
            public CinePuppet P;
            public int Seat;
            public VanSeating.Look Look;
            public float LookYaw, LookPitch, NextLook, WantYaw, WantPitch, Flinch, Cheer, Phase;
        }

        public static VanLobbyDirector Play(VanLobbyPack pack, System.Func<double> clock)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("VanLobbyDirector");
            var d = go.AddComponent<VanLobbyDirector>();
            d._pack = pack;
            d._clock = clock;
            d._t = (float)(clock() - pack.StartAt);
            Current = d;
            d.Begin();
            return d;
        }

        void Begin()
        {
            _van = LobbyVan.Instance;
            _rig = _van.Rig;
            _rng = new System.Random(_pack.Seed);
            HideRealPlayers();
            _cam = CineCamera.Create("VanCamera", transform);
            _cam.Fade = 1f;
            for (int s = 0; s < VanTestFlags.Seats(_pack.Seats.Length) && s < VanModel.SeatCount; s++)
            {
                var pl = s < _pack.Seats.Length ? NetPlayer.Find(_pack.Seats[s]) : null;
                var seat = _van.Parts.Seats[s];
                var p = pl != null ? CinePuppet.Of(pl, transform, seat.position, seat.eulerAngles.y, 0)
                    : CinePuppet.Create("Puppet_Seat" + s, transform, seat.position, seat.eulerAngles.y, s % 6, "", null, 0);
                p.Actions.SetHeldItem(HeldItem.None);
                var r = new Rider { P = p, Seat = s, Phase = (float)_rng.NextDouble() * 10f, NextLook = (float)_rng.NextDouble() * 1.5f };
                _riders.Add(r);
                if (s == 0)
                {
                    _owner = r;
                    p.Place(_pack.OwnerPos, _pack.OwnerYaw);
                    p.Pose = OwnerPose;
                }
                else
                {
                    var rr = r;
                    p.Pose = cur => VanSeating.ToRoot(VanSeating.SeatPose(rr.Seat, _van.Parts.Seats[rr.Seat], null, rr.Look), _van.Parts.Seats[rr.Seat], rr.P.transform);
                    p.PoseWeight = 1f;
                }
            }
            BuildLights();
            _crankClip = VanSounds.Crank(VanLobbyTimeline.CrankTotal(_pack.Crank), _pack.Seed, VanLobbyTimeline.TrySegments(_pack.Crank));
            _rig.DoorL = 0f;
            _rig.Dome = 0.75f;
            Debug.Log($"[Van] lobby film start t={_t:0.00} crank={_pack.Crank:0.00} riders={_riders.Count}");
        }

        void LateUpdate()
        {
            if (_done) return;
            float dt = Time.deltaTime;
            _t += dt;
            if (!Recording && _clock != null)
            {
                float server = (float)(_clock() - _pack.StartAt);
                float err = server - _t;
                if (err > 0.35f) _t = server;
                else _t += Mathf.Max(err, -dt) * Mathf.Min(1f, err > 0f ? dt * 2f : 1f);
            }
            float t = _t;
            Events(_prevT, t);
            _prevT = t;
            UpdateVan(t);
            UpdateOwner(t, dt);
            foreach (var r in _riders) if (r != _owner) UpdateRider(r, t, dt);
            UpdateCamera(t);
            UpdateLights(t);
            UpdateEngineSound(t);
            if (t >= Length) Finish();
        }

        // ================================================================ the van

        void UpdateVan(float t)
        {
            float crank = _pack.Crank;
            _rig.DoorL = VanLobbyTimeline.Door(t);
            bool cranking = VanLobbyTimeline.Cranking(crank, t);
            float caught = t >= VanLobbyTimeline.CatchAt(crank) ? 1f : 0f;
            _rig.Crank = cranking ? Mathf.Clamp01((t - VanLobbyTimeline.CrankStart) / 0.2f) : 0f;
            float rev = t > VanLobbyTimeline.RevAt(crank) ? Mathf.Sin(Mathf.Clamp01((t - VanLobbyTimeline.RevAt(crank)) / 0.9f) * Mathf.PI) : 0f;
            float settle = caught > 0f ? Mathf.Lerp(1.8f, 1f, Mathf.Clamp01((t - VanLobbyTimeline.CatchAt(crank)) / 0.8f)) : 0f;
            _rig.Rumble = caught * (settle + rev * 1.1f);
            // key: on, then held on the starter (back to "on" in the pause and after the catch)
            float key = 0f;
            if (t >= VanLobbyTimeline.KeyOn) key = Mathf.Lerp(0f, 1f, Mathf.Clamp01((t - VanLobbyTimeline.KeyOn) / 0.1f));
            if (cranking || (t >= VanLobbyTimeline.KeyStart && t < VanLobbyTimeline.CrankStart)) key = 1.3f;
            _rig.KeyTurn = Mathf.MoveTowards(_rig.KeyTurn, key, Time.deltaTime * 6f);
            _rig.Dash = t >= VanLobbyTimeline.KeyOn ? (cranking ? 0.45f + 0.35f * Pulse(t) : 1f) : 0f;
            // the dome lamp dims with every compression stroke (the battery is tired)
            float dome = 0.75f;
            if (cranking) dome = 0.25f + 0.4f * Pulse(t);
            _rig.Dome = dome;
            _rig.Head = caught > 0f;
            _rig.HeadPower = 1f;
            _rig.Tail = caught > 0f;
        }

        /// <summary>The lamps' brightness with the starter's compression rhythm (0 at a compression, 1 between).</summary>
        static float Pulse(float t) => 1f - Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 4.6f * Mathf.PI)), 5f);

        // ================================================================ the owner

        Vector3 V(Vector3 carPoint) => _van.ToWorld(carPoint);
        float CarYaw => _van.Yaw;
        Transform Seat0 => _van.Parts.Seats[0];

        static readonly Vector3 StandA = new(-1.36f, 0f, 0.26f), StandB = new(-1.55f, 0f, 0.14f), Wedge = new(-1.34f, 0f, 0.93f), FloorP = new(-0.9f, VanModel.YFloor, 0.86f);

        void UpdateOwner(float t, float dt)
        {
            var p = _owner.P;
            Vector3 handle = _rig.DoorHandle(true);
            if (t < VanLobbyTimeline.WalkEnd)
            {
                // walk from where E was pressed to the door, timed to arrive at WalkEnd
                Vector3 to = V(StandA);
                float left = Mathf.Max(0.05f, VanLobbyTimeline.WalkEnd - t);
                Vector3 d = to - p.transform.position;
                d.y = 0f;
                float yaw = d.magnitude > 0.2f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : YawTo(V(StandA), handle);
                Vector3 vel = d.magnitude > 0.02f ? d / left : Vector3.zero;
                if (vel.magnitude > 2.6f) vel = vel.normalized * 2.6f;
                float shownYaw = Mathf.MoveTowardsAngle(p.transform.eulerAngles.y, yaw, 420f * dt);
                p.Drive(p.transform.position + vel * dt, shownYaw, vel);
            }
            else if (t < VanLobbyTimeline.DoorOpen + VanLobbyTimeline.DoorOpenTime)
            {
                // hand on the handle, pull, half a step back as the door swings out
                float k = CineKit.S(t, VanLobbyTimeline.DoorOpen, VanLobbyTimeline.DoorOpen + VanLobbyTimeline.DoorOpenTime);
                Vector3 at = Vector3.Lerp(V(StandA), V(StandB), k);
                float yaw = Mathf.MoveTowardsAngle(p.transform.eulerAngles.y, YawTo(at, handle), 300f * dt);
                p.Drive(at, yaw, (V(StandB) - V(StandA)) * (k > 0f && k < 1f ? 1.5f : 0f));
            }
            else if (t < VanLobbyTimeline.StepIn)
            {
                // round the door's edge into the opening, turning to face the cab
                float k = CineKit.S(t, VanLobbyTimeline.DoorOpen + VanLobbyTimeline.DoorOpenTime, VanLobbyTimeline.StepIn);
                Vector3 a = V(StandB), b = V(Wedge);
                Vector3 at = Vector3.Lerp(a, b, k) + _van.ToWorldDir(new Vector3(-0.12f, 0f, 0f)) * Mathf.Sin(k * Mathf.PI);
                float yaw = Mathf.LerpAngle(YawTo(a, b), CarYaw + 90f, CineKit.S(k, 0.4f, 1f));
                p.Drive(at, yaw, (b - a) / Mathf.Max(0.1f, VanLobbyTimeline.StepIn - VanLobbyTimeline.DoorOpen - VanLobbyTimeline.DoorOpenTime) * Mathf.Sin(k * Mathf.PI));
            }
            else if (t < VanLobbyTimeline.Seated)
            {
                // step up onto the floor (0..0.45), then turn and drop into the seat (0.45..1)
                float k = Mathf.InverseLerp(VanLobbyTimeline.StepIn, VanLobbyTimeline.Seated, t);
                Vector3 at;
                float yaw;
                if (k < 0.45f)
                {
                    float u = CineKit.S(k, 0.05f, 0.45f);
                    at = Vector3.Lerp(V(Wedge), V(FloorP), u);
                    at.y += 0.06f * Mathf.Sin(u * Mathf.PI);
                    yaw = CarYaw + 90f;
                }
                else
                {
                    float u = CineKit.S(k, 0.45f, 1f);
                    at = Vector3.Lerp(V(FloorP), Seat0.position, u);
                    yaw = Mathf.LerpAngle(CarYaw + 90f, CarYaw, u);
                }
                p.Drive(at, yaw, Vector3.zero);
            }
            else p.Drive(Seat0.position, Seat0.eulerAngles.y, Vector3.zero);
            _ownerT = t;
            OwnerLook(t);
            p.PoseWeight = t >= VanLobbyTimeline.WalkEnd - 0.1f ? 1f : 0f;
            p.Tick(dt);
        }

        static float YawTo(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        float _ownerT;

        /// <summary>The driver's head, lean and hands over the film (seat space).</summary>
        void OwnerLook(float t)
        {
            float crank = _pack.Crank;
            var l = new VanSeating.Look();
            // lean out for the door, the left hand on the inner pull, follows the door as it slams
            float grab = CineKit.S(t, VanLobbyTimeline.GrabDoor - 0.05f, VanLobbyTimeline.SlamPull) * (1f - CineKit.S(t, VanLobbyTimeline.SlamHit + 0.05f, VanLobbyTimeline.SlamHit + 0.45f));
            if (grab > 0f)
            {
                l.Side = -18f * grab * (1f - CineKit.S(t, VanLobbyTimeline.SlamPull, VanLobbyTimeline.SlamHit));
                l.Yaw = -50f * grab;
                l.Pitch = 6f * grab;
                l.ReachLW = grab;
                l.ReachL = Seat0.InverseTransformPoint(_rig.DoorInnerPull(true));
            }
            // the key: reach, turn on, turn to start, hold while it cranks; a look back in the pause
            float key = CineKit.S(t, VanLobbyTimeline.KeyOn - 0.35f, VanLobbyTimeline.KeyOn - 0.02f) * (1f - CineKit.S(t, VanLobbyTimeline.CatchAt(crank) + 0.15f, VanLobbyTimeline.CatchAt(crank) + 0.55f));
            if (key > 0f)
            {
                l.ReachRW = key;
                l.ReachR = Seat0.InverseTransformPoint(_van.Parts.Key.TransformPoint(new Vector3(0.01f, 0f, -0.035f)));
                l.Lean += 9f * key;
                l.Yaw += 14f * key;
                l.Pitch += 16f * key;
            }
            if (VanLobbyTimeline.Paused(crank, t, out float pf, out float pt))
            {
                float k = Mathf.Sin(Mathf.InverseLerp(pf, pt, t) * Mathf.PI);
                l.Yaw += 55f * k;
                l.Pitch -= 10f * k;
                l.Roll = 8f * Mathf.Sin(t * 9f) * k;
            }
            if (t > VanLobbyTimeline.CatchAt(crank))
            {
                float a = t - VanLobbyTimeline.CatchAt(crank);
                l.Yaw += 30f * Mathf.Sin(Mathf.Clamp01((a - 0.2f) / 1.2f) * Mathf.PI); // a grin back at them
                float nod = t > VanLobbyTimeline.RevAt(crank) ? Mathf.Sin(Mathf.Clamp01((t - VanLobbyTimeline.RevAt(crank)) / 0.5f) * Mathf.PI) : 0f;
                l.Pitch += 6f * nod;
                l.Lean += 4f * nod;
            }
            if (VanLobbyTimeline.Cranking(crank, t)) l.Roll += 2.5f * Mathf.Sin(t * 29f);
            _owner.Look = l;
        }

        CharacterPose OwnerPose(CharacterPose cur)
        {
            float t = _ownerT;
            var root = _owner.P.transform;
            var p = cur;
            // standing: the right hand reaches for the handle and keeps it while the door swings out
            float reach = CineKit.S(t, VanLobbyTimeline.WalkEnd - 0.1f, VanLobbyTimeline.DoorOpen - 0.02f)
                          * (1f - CineKit.S(t, VanLobbyTimeline.DoorOpen + VanLobbyTimeline.DoorOpenTime - 0.05f, VanLobbyTimeline.DoorOpen + VanLobbyTimeline.DoorOpenTime + 0.25f));
            if (reach > 0f)
            {
                var q = p;
                q.SolveArm(0, root.InverseTransformPoint(_rig.DoorHandle(true)), new Vector3(0.9f, -0.6f, -0.5f));
                CharacterPose.LerpArm(ref p, q, 0, reach);
                p.Torso = Quaternion.Slerp(p.Torso, Quaternion.Euler(6f, -8f, 0f), reach * 0.6f);
            }
            // climbing in: the left hand on the A-pillar grab handle, the right foot up on the floor first
            float climb = CineKit.S(t, VanLobbyTimeline.StepIn - 0.2f, VanLobbyTimeline.StepIn + 0.1f) * (1f - CineKit.S(t, VanLobbyTimeline.Seated - 0.55f, VanLobbyTimeline.Seated - 0.15f));
            if (climb > 0f)
            {
                var q = p;
                q.SolveArm(1, root.InverseTransformPoint(V(new Vector3(-0.86f, 1.82f - VanModel.RoofDrop, 0.98f))), new Vector3(-1f, -0.3f, -0.4f));
                CharacterPose.LerpArm(ref p, q, 1, climb);
                float k = Mathf.InverseLerp(VanLobbyTimeline.StepIn, VanLobbyTimeline.Seated, t);
                if (k < 0.5f)
                {
                    var lg = p;
                    Vector3 sole = root.InverseTransformPoint(V(new Vector3(-0.92f, VanModel.YFloor + 0.01f, 1.02f)));
                    float lift = CineKit.S(k, 0f, 0.15f);
                    lg.SolveLeg(0, Vector3.Lerp(new Vector3(0.11f, 0.02f, 0.05f), sole, lift), new Vector3(0.2f, 0.3f, 1f));
                    lg.Pelvis = Quaternion.Slerp(lg.Pelvis, Quaternion.Euler(14f, 0f, 0f), lift);
                    p = CharacterPose.Lerp(p, lg, climb);
                }
            }
            // seated (blends in as he drops into the seat)
            float sit = CineKit.S(t, VanLobbyTimeline.StepIn + (VanLobbyTimeline.Seated - VanLobbyTimeline.StepIn) * 0.5f, VanLobbyTimeline.Seated);
            if (sit > 0f)
            {
                var sp = VanSeating.ToRoot(VanSeating.SeatPose(0, Seat0, _van.Parts.SteeringWheel, _owner.Look), Seat0, root);
                p = CharacterPose.Lerp(p, sp, sit);
            }
            return p;
        }

        // ================================================================ the passengers

        void UpdateRider(Rider r, float t, float dt)
        {
            var seat = _van.Parts.Seats[r.Seat];
            float crank = _pack.Crank;
            r.NextLook -= dt;
            if (r.NextLook <= 0f)
            {
                r.NextLook = 1.2f + (float)_rng.NextDouble() * 2.2f;
                double roll = _rng.NextDouble();
                if (roll < 0.35) { r.WantYaw = r.Seat % 2 == 0 ? 35f : -35f; r.WantPitch = 0f; }          // at the neighbour
                else if (roll < 0.6) { r.WantYaw = r.Seat % 2 == 0 ? -55f : 55f; r.WantPitch = -4f; }     // out of the window
                else if (roll < 0.8) { r.WantYaw = 0f; r.WantPitch = 6f; }                                // ahead / at the driver
                else { r.WantYaw = ((float)_rng.NextDouble() - 0.5f) * 50f; r.WantPitch = 10f; }        // down at the phone
            }
            // the front passenger watches the key (its eyes are the camera of shot D)
            if (r.Seat == 1 && t >= VanLobbyTimeline.ShotD - 0.3f && t < VanLobbyTimeline.ShotE) { r.WantYaw = -42f; r.WantPitch = 14f; }
            // during the cranking they all watch the driver, and react to the catch
            if (VanLobbyTimeline.Cranking(crank, t) && r.Seat < 4) { r.WantYaw = r.Seat == 1 ? -38f : (r.Seat % 2 == 0 ? 8f : -14f); r.WantPitch = 6f; }
            r.LookYaw = Mathf.MoveTowards(r.LookYaw, r.WantYaw, 140f * dt);
            r.LookPitch = Mathf.MoveTowards(r.LookPitch, r.WantPitch, 60f * dt);
            r.Flinch = Mathf.MoveTowards(r.Flinch, 0f, dt * 2.4f);
            r.Cheer = Mathf.MoveTowards(r.Cheer, 0f, dt * 0.9f);
            var l = new VanSeating.Look
            {
                Yaw = r.LookYaw + 4f * Mathf.Sin(t * 0.7f + r.Phase),
                Pitch = r.LookPitch - 12f * r.Flinch + 2f * Mathf.Sin(t * 0.9f + r.Phase * 2f),
                Roll = 5f * r.Flinch * Mathf.Sin(t * 30f) + (VanLobbyTimeline.Cranking(crank, t) ? 2f * Mathf.Sin(t * 29f + r.Phase) : 0f),
                Lean = -7f * r.Flinch,
            };
            if (r.Cheer > 0f)
            {
                float c = Mathf.Clamp01(r.Cheer * 2.5f) * Mathf.Clamp01((1f - r.Cheer) * 6f + 0.2f);
                l.ReachRW = l.ReachLW = c;
                float pump = 0.06f * Mathf.Sin(t * 14f + r.Phase);
                l.ReachR = new Vector3(0.24f, 0.98f + pump, 0.12f);
                l.ReachL = new Vector3(-0.24f, 0.98f - pump, 0.12f);
                l.Pitch -= 10f * c;
            }
            r.Look = l;
            r.P.Drive(seat.position, seat.eulerAngles.y, Vector3.zero);
            r.P.Tick(dt);
        }

        // ================================================================ end

        void HideRealPlayers()
        {
            foreach (var pl in NetPlayer.All)
            {
                if (pl == null) continue;
                foreach (var r in pl.GetComponentsInChildren<Renderer>(true))
                    if (r.enabled) { r.enabled = false; _hiddenR.Add(r); }
                foreach (var c in pl.GetComponentsInChildren<Canvas>(true))
                    if (c.enabled) { c.enabled = false; _hiddenC.Add(c); }
            }
        }

        void ShowRealPlayers()
        {
            foreach (var r in _hiddenR) if (r != null) r.enabled = true;
            foreach (var c in _hiddenC) if (c != null) c.enabled = true;
            _hiddenR.Clear();
            _hiddenC.Clear();
        }

        void Finish()
        {
            if (_done) return;
            _done = true;
            Debug.Log("[Van] lobby film done");
            // black until the loading screen is up (or a test that does not load comes back)
            CineHoldBlack.Show(4f);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            StopEngine();
            ShowRealPlayers();
            if (_cam != null) _cam.Release();
            if (_rig != null)
            {
                _rig.DoorL = 0f;
                _rig.Crank = 0f;
                _rig.Rumble = 0f;
                _rig.KeyTurn = 0f;
                _rig.Head = _rig.Tail = false;
                _rig.Dash = 0f;
                _rig.Dome = 0f;
            }
        }
    }
}
