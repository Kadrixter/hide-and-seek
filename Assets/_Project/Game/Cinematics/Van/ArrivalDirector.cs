using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Plays the arrival film on this copy (<see cref="ArrivalTimeline"/>, <see cref="ArrivalStage"/>): the map's
    /// minibus (<see cref="MapVan"/>) drives in with everybody's stand-ins in their seats, stops, the engine dies,
    /// the doors open and they get out; from the first-person shot on, the camera is this player's own stand-in's
    /// eyes (head hidden, arms and hands in view): out of the door, a look at the gate, the walk up to it with the
    /// others, and the gate opened together. The van stays parked; the map's intro (or the round) follows.
    /// </summary>
    public sealed partial class ArrivalDirector : MonoBehaviour
    {
        public static ArrivalDirector Current { get; private set; }
        public static bool Recording;
        /// <summary>When the last film ended (Time.time) and its last camera: the garage's break-in goes on from that frame.</summary>
        public static float EndedAt = -10f;
        public static Vector3 LastCamPos;
        public static Quaternion LastCamRot = Quaternion.identity;

        public float T => _t;
        public bool Done => _done;

        ArrivalPack _pack;
        System.Func<double> _clock;
        float _t, _prevT = -1f;
        bool _done;
        MapVan _van;
        VanRig _rig;
        ArrivalStage _stage;
        CineCamera _cam;
        readonly List<Rider> _riders = new();
        Rider _me;
        readonly List<Renderer> _hiddenR = new();
        readonly List<Canvas> _hiddenC = new();
        System.Random _rng;
        float[] _cum;
        float _pathLen;
        /// <summary>The garage: the killer is not on the van, more hiders wait at the gate, it ends at the shutter (the break-in follows).</summary>
        bool _garage;
        float _len;

        sealed class Rider
        {
            public CinePuppet P;
            public int Seat, Slot;
            public bool Local;
            public float ExitAt, WalkFrom, Speed, Phase;
            public Vector3 Sill, Ground, Way;
            public VanSeating.Look Look;
            public Vector3 Pos;
            public float Yaw;
            public int Mode; // 0 seated, 1 climbing out, 2 walking, 3 at the gate
            public float Arrived = -1f;
            /// <summary>The garage: waited at the gate (no seat), watching the van come.</summary>
            public bool Waiter;
            public bool SpeedSet;
        }

        public static ArrivalDirector Play(ArrivalPack pack, System.Func<double> clock, MapVan van)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("ArrivalDirector");
            var d = go.AddComponent<ArrivalDirector>();
            d._pack = pack;
            d._clock = clock;
            d._van = van;
            d._t = (float)(clock() - pack.StartAt);
            Current = d;
            d.Begin();
            return d;
        }

        void Begin()
        {
            _rig = _van.Rig;
            _stage = _van.Stage;
            _rng = new System.Random(_pack.Seed);
            _garage = _stage.Map == ArrivalMap.Garage && ExitGate.Instance != null;
            _len = ArrivalTimeline.LengthOf(_garage ? ArrivalMap.Garage : _stage.Map);
            _stage.Begin();
            _van.SetCollider(false);
            HideRealPlayers();
            _cam = CineCamera.Create("ArrivalCamera", transform);
            _cam.Fade = 1f;
            _cam.Cam.nearClipPlane = 0.04f;
            // the road
            var path = _stage.Path;
            _cum = new float[path.Count];
            for (int i = 1; i < path.Count; i++) _cum[i] = _cum[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            _pathLen = _cum[path.Count - 1];
            // stand-ins in their seats, slots at the gate by the side they get out on
            var local = NetPlayer.Local;
            int n = Mathf.Min(VanTestFlags.Seats(_pack.Seats.Length), VanModel.SeatCount);
            var cast = _garage ? BreakInCast.Build(_pack.Seats, _pack.Killer) : null;
            if (cast != null)
            {
                n = 0;
                foreach (var m in cast) if (m.Seat >= 0) n++;
            }
            // left door (the driver) takes the left end of the gate, the right-hand doors the rest, front first
            for (int s = 0; s < n; s++)
            {
                var pl = s < _pack.Seats.Length ? NetPlayer.Find(_pack.Seats[s]) : null;
                var seat = _van.Parts.Seats[s];
                var p = pl != null ? CinePuppet.Of(pl, transform, seat.position, seat.eulerAngles.y, 0)
                    : CinePuppet.Create("Puppet_Seat" + s, transform, seat.position, seat.eulerAngles.y, BotAt(cast, s) ? BreakInCast.BotSkin(_pack.Seed) : s % 6, "", null, 0);
                p.Actions.SetHeldItem(HeldItem.None);
                var r = new Rider { P = p, Seat = s, Slot = s, Local = pl != null && pl == local, Phase = (float)_rng.NextDouble() * 9f };
                SetupExit(r, n);
                var rr = r;
                p.Pose = cur => RiderPose(rr, cur);
                p.PoseWeight = 1f;
                if (r.Local)
                {
                    _me = r;
                    p.Body.SetHeadHidden(true);
                }
                _riders.Add(r);
            }
            if (cast != null) AddWaiters(cast, n, local);
            BuildLights();
            PlaceVan(0f);
            Debug.Log($"[Van] arrival film ({_stage.Map}) start t={_t:0.00} riders={_riders.Count} local seat={(_me != null ? _me.Seat : -1)}");
        }

        /// <summary>The garage: the cast's extra one (the killer's victim in the break-in) sits / stands here.</summary>
        static bool BotAt(List<BreakInCast.Member> cast, int i) => cast != null && i < cast.Count && cast[i].Bot;

        /// <summary>Which door, when, and the way to the gate.</summary>
        void SetupExit(Rider r, int n)
        {
            int s = r.Seat;
            bool left = s == 0;
            Vector3 sill, ground;
            if (s == 0) { sill = new Vector3(-0.98f, VanModel.YFloor, 0.95f); ground = new Vector3(-1.5f, 0f, 0.92f); }
            else if (s == 1) { sill = new Vector3(0.98f, VanModel.YFloor, 0.95f); ground = new Vector3(1.5f, 0f, 0.92f); }
            else { sill = new Vector3(0.96f, VanModel.YFloor, -0.32f); ground = new Vector3(1.55f, 0f, -0.35f); }
            r.Sill = sill;
            r.Ground = ground;
            // in front of the van's nose, on the side it got out
            r.Way = new Vector3(left ? -1.45f : 1.45f, 0f, VanModel.BumperF + 0.6f);
            r.ExitAt = s == 0 ? 7.3f : s == 1 ? 7.42f : 7.5f + (s - 2) * 0.19f;
            // slots: the driver the far left, the front passenger next, then the sliding door people left to right
            r.Slot = s == 0 ? 0 : s;
            if (r.Local) r.ExitAt = ArrivalTimeline.ShotD;
            r.Speed = 2.05f;
        }

        void LateUpdate()
        {
            if (_done)
            {
                // the garage holds its last frame until the break-in has its first one
                if (BreakInDirector.Current != null || Time.time - EndedAt > 2f) Destroy(gameObject);
                return;
            }
            float dt = Time.deltaTime;
            _t += dt;
            if (!Recording && _clock != null)
            {
                float server = (float)(_clock() - _pack.StartAt);
                float err = server - _t;
                if (err > 0.35f) _t = server;
                else _t += Mathf.Max(err, -dt) * Mathf.Min(1f, err > 0f ? dt * 2f : 1f);
            }
            float t = Mathf.Max(0f, _t);
            Events(_prevT, _t);
            _prevT = _t;
            PlaceVan(t);
            UpdateVan(t);
            foreach (var r in _riders) UpdateRider(r, t, dt);
            _stage.SetGate(_garage ? 0f : ArrivalTimeline.Gate(t));
            UpdateCamera(t, dt);
            UpdateLights(t);
            UpdateEngineSound(t);
            if (_t >= _len) Finish();
        }

        // ================================================================ the van

        Vector3 PointAt(float d)
        {
            var path = _stage.Path;
            d = Mathf.Clamp(d, 0f, _pathLen);
            int i = System.Array.BinarySearch(_cum, d);
            if (i < 0) i = ~i - 1;
            i = Mathf.Clamp(i, 0, path.Count - 2);
            float seg = Mathf.Max(1e-4f, _cum[i + 1] - _cum[i]);
            return Vector3.Lerp(path[i], path[i + 1], Mathf.Clamp01((d - _cum[i]) / seg));
        }

        /// <summary>The point <paramref name="d"/> m along the road and the heading there: the chord between the points
        /// <paramref name="half"/> m behind and ahead (both axles on the road), so it turns smoothly, not segment by segment.</summary>
        Vector3 PathAt(float d, out Vector3 dir, float half = 0.8f)
        {
            Vector3 c = PointAt(d + half) - PointAt(d - half);
            c.y = 0f;
            dir = c.sqrMagnitude > 1e-6f ? c.normalized : Vector3.forward;
            return PointAt(d);
        }

        float _lastDist, _shownSpeed;

        void PlaceVan(float t)
        {
            float d = ArrivalTimeline.Drive(t) * _pathLen;
            // the car's origin is between the axles; steer from the path ahead of the front axle
            Vector3 pos = PathAt(d, out var dir, VanModel.AxleF);
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            // the last metres straighten it out into the parked heading (no snap when it stops)
            yaw = Mathf.LerpAngle(yaw, _stage.ParkYaw, CineKit.S(d, _pathLen - 3.5f, _pathLen));
            if (t >= ArrivalTimeline.Stop) { pos = _stage.ParkPos; yaw = _stage.ParkYaw; }
            if (Recording && _lastDist > 0f && Mathf.Abs(Mathf.DeltaAngle(_van.transform.eulerAngles.y, yaw)) > 2.5f)
                Debug.Log($"[VanTest] yaw jump {Mathf.DeltaAngle(_van.transform.eulerAngles.y, yaw):0.0} at t={t:0.00}");
            _van.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            PathAt(d + VanModel.AxleF * 1.6f, out var ahead);
            float steer = Mathf.DeltaAngle(yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg) * 1.15f;
            if (t < ArrivalTimeline.Stop) _rig.Steer = Mathf.Clamp(Mathf.Lerp(_rig.Steer, steer, 1f - Mathf.Exp(-Time.deltaTime * 8f)), -32f, 32f);
            float moved = d - _lastDist;
            _lastDist = d;
            _rig.Spin += moved / VanModel.WheelR * Mathf.Rad2Deg;
            float dt = Mathf.Max(1e-4f, Time.deltaTime);
            _shownSpeed = Mathf.Lerp(_shownSpeed, moved / dt, 0.2f);
            _rig.Speed = _shownSpeed;
        }

        void UpdateVan(float t)
        {
            bool driving = t < ArrivalTimeline.Stop;
            _rig.Head = true;
            _rig.Tail = true;
            _rig.Brake = t >= ArrivalTimeline.Brake && t < ArrivalTimeline.Handbrake + 0.1f;
            _rig.Rumble = t < ArrivalTimeline.KeyOff ? (driving ? 1.2f : 1f) : 0f;
            _rig.Dash = t < ArrivalTimeline.KeyOff ? 1f : 0f;
            _rig.KeyTurn = t < ArrivalTimeline.KeyOff ? 1f : 0f;
            _rig.HeadPower = 1f;
            // the nose dives as it brakes to the stop
            _rig.Dome = t >= ArrivalTimeline.DoorsOpen ? 0.8f : 0f;
            _rig.DoorL = Door(t, ArrivalTimeline.DoorsOpen);
            _rig.DoorR = Door(t, ArrivalTimeline.DoorsOpen + 0.15f);
            _rig.Slide = CineKit.S(t, ArrivalTimeline.SlideOpen, ArrivalTimeline.SlideOpen + 0.75f);
        }

        static float Door(float t, float at)
        {
            if (t < at) return 0f;
            float k = Mathf.Clamp01((t - at) / 0.5f);
            float b = Mathf.Max(0f, t - at - 0.5f);
            return VanLobbyTimeline.Open * (1f - (1f - k) * (1f - k) * (1f - k)) + 0.05f * Mathf.Exp(-b * 7f) * Mathf.Sin(b * 22f) * (k >= 1f ? 1f : 0f);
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
            EndedAt = Time.time;
            if (_cam != null) { LastCamPos = _cam.transform.position; LastCamRot = _cam.transform.rotation; }
            Debug.Log("[Van] arrival film done");
            if (!_garage) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            StopEngine();
            var next = BreakInDirector.Current;
            if (next != null) next.TakeHidden(_hiddenR, _hiddenC);
            else ShowRealPlayers();
            if (_cam != null) _cam.Release();
            if (_stage != null)
            {
                _stage.SetGate(_garage ? 0f : 1f);
                if (next == null) _stage.End();
            }
            if (_van != null)
            {
                // parked where it stopped; doors left open and the lamps on through the map's own intro
                _van.transform.SetPositionAndRotation(_stage.ParkPos, Quaternion.Euler(0f, _stage.ParkYaw, 0f));
                _rig.Rumble = 0f;
                _rig.Speed = 0f;
                _rig.Brake = false;
                _van.SetCollider(true);
            }
        }
    }
}
