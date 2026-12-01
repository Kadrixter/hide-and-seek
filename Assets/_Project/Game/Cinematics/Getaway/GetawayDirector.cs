using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Plays the getaway film on this copy (<see cref="GetawayTimeline"/>): the hiders who got out of the garage run
    /// to the map's minibus (<see cref="MapVan"/>, parked on the driveway behind the east gate since the arrival),
    /// pile in, the tired engine cranks while they look round nervously, it catches as the killer walks out of the
    /// dark, the van backs out in a hurry and crawls off down the street with the throttle floored. Then black until
    /// the lobby outro (<see cref="OutroDirector"/> in front of the lobby's van). The real players are hidden meanwhile.
    /// Runs on local frame time kept on the server clock.
    /// </summary>
    public sealed partial class GetawayDirector : MonoBehaviour
    {
        public static GetawayDirector Current { get; private set; }
        /// <summary>Tests: fixed frame time recording, no resync to the server clock.</summary>
        public static bool Recording;

        public float T => _t;
        public float Length => GetawayTimeline.Length(_pack.Crank);
        public bool Done => _done;

        GetawayPack _pack;
        System.Func<double> _clock;
        float _t, _prevT = -1f;
        bool _done;
        MapVan _van;
        VanRig _rig;
        ExitGate _g;
        CineCamera _cam;
        System.Random _rng;
        readonly List<Renderer> _hiddenR = new();
        readonly List<Canvas> _hiddenC = new();
        float C => _pack.Crank;
        float _gateOpen;

        // the road out: backing out of the driveway onto the street, then off along it (gate-local, smoothed)
        static readonly Vector3[] RevPts = { GarageStage.ParkLocal, new(1.6f, 0f, -8.0f), new(0.7f, 0f, -11.0f), new(-1.5f, 0f, -13.6f), new(-4.5f, 0f, -15.0f), new(-7.6f, 0f, -15.35f) };
        static readonly Vector3[] FwdPts = { new(-7.6f, 0f, -15.35f), new(-2f, 0f, -15.5f), new(14f, 0f, -15.6f), new(59f, 0f, -15.6f) };
        readonly List<Vector3> _rev = new(), _fwd = new();
        float[] _revCum, _fwdCum;

        public static GetawayDirector Play(GetawayPack pack, System.Func<double> clock)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("GetawayDirector");
            var d = go.AddComponent<GetawayDirector>();
            d._pack = pack;
            d._clock = clock;
            d._t = (float)(clock() - pack.StartAt);
            Current = d;
            if (!d.Begin()) { Destroy(go); return null; }
            return d;
        }

        bool Begin()
        {
            _g = ExitGate.Instance;
            _van = MapVan.Instance != null ? MapVan.Instance : MapVan.Ensure(NetSession.GameScene);
            if (_g == null || _van == null)
            {
                Debug.LogWarning("[Getaway] no gate / no van on this map - no film");
                return false;
            }
            _rig = _van.Rig;
            _rng = new System.Random(_pack.Seed);
            _van.Park();
            _van.SetCollider(false);
            // as the arrival left it: the doors open, the dome lamp on; the headlamps off (the battery is weak enough)
            _rig.DoorL = VanLobbyTimeline.Open;
            _rig.DoorR = VanLobbyTimeline.Open;
            _rig.Slide = 1f;
            _rig.Dome = 0.7f;
            _rig.HeadPower = 0f;
            // the east gate as the escape left it, at least up to standing height (the last one comes out under it)
            var mm = MatchManager.Instance;
            float frac = 0f;
            if (mm != null && mm.EscapeGateAtOf(0).Value > 0d) frac = HideAndSeek.Game.Escape.EscapeTimeline.Fraction(mm.Now - mm.EscapeGateAtOf(0).Value);
            _gateOpen = Mathf.Max(frac, (HideAndSeek.Game.Escape.EscapeTimeline.StandClear + 0.3f) / ExitGate.OpenH);
            BuildPath(RevPts, _rev, out _revCum);
            BuildPath(FwdPts, _fwd, out _fwdCum);
            HideRealPlayers();
            _cam = CineCamera.Create("GetawayCamera", transform);
            _cam.Fade = 1f;
            _cam.Cam.nearClipPlane = 0.04f;
            BuildRiders();
            BuildKiller();
            BuildLights();
            _crankClip = VanSounds.Crank(_pack.Crank, _pack.Seed);
            PlaceVan(0f, 0f);
            Debug.Log($"[Getaway] film start t={_t:0.00} crank={C:0.00} riders={_riders.Count} killer={(_killer != null ? _killer.Nick : "-")} length={Length:0.00}");
            return true;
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
            float t = Mathf.Max(0f, _t);
            Events(_prevT, _t);
            _prevT = _t;
            _g.SetOpen(_gateOpen);
            PlaceVan(t, dt);
            UpdateVan(t);
            foreach (var r in _riders) UpdateRider(r, t, dt);
            UpdateKiller(t, dt);
            UpdateCamera(t, dt);
            UpdateLights(t);
            UpdateEngineSound(t, dt);
            if (_t >= Length) Finish();
        }

        // ================================================================ the road

        static void BuildPath(Vector3[] pts, List<Vector3> o, out float[] cum)
        {
            var g = ExitGate.Instance;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / 0.3f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    o.Add(g.Local(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3)));
                }
            }
            o.Add(g.Local(pts[pts.Length - 1]));
            cum = new float[o.Count];
            for (int i = 1; i < o.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(o[i - 1], o[i]);
        }

        static Vector3 PointAt(List<Vector3> path, float[] cum, float d)
        {
            float len = cum[cum.Length - 1];
            d = Mathf.Clamp(d, 0f, len);
            int i = System.Array.BinarySearch(cum, d);
            if (i < 0) i = ~i - 1;
            i = Mathf.Clamp(i, 0, path.Count - 2);
            float seg = Mathf.Max(1e-4f, cum[i + 1] - cum[i]);
            return Vector3.Lerp(path[i], path[i + 1], Mathf.Clamp01((d - cum[i]) / seg));
        }

        /// <summary>The point <paramref name="d"/> m along the road and the heading there (the chord <paramref name="half"/> m
        /// behind to ahead: both axles on the road, a smooth turn instead of one segment after another).</summary>
        static Vector3 PathAt(List<Vector3> path, float[] cum, float d, out Vector3 dir, float half = 0.8f)
        {
            Vector3 c = PointAt(path, cum, d + half) - PointAt(path, cum, d - half);
            c.y = 0f;
            dir = c.sqrMagnitude > 1e-6f ? c.normalized : Vector3.forward;
            return PointAt(path, cum, d);
        }

        float _lastOdo, _speed, _prevSpeed, _accel, _yawRate, _lastYaw;
        bool _placed;

        /// <summary>Signed speed (m/s, + forward), its change and the turn rate - for the passengers' sway.</summary>
        public float Speed => _speed;

        void PlaceVan(float t, float dt)
        {
            float revAt = GetawayTimeline.ReverseAt(C), floor = GetawayTimeline.FloorIt(C);
            float revLen = _revCum[_revCum.Length - 1];
            Vector3 pos, dir;
            float yaw, odo, steer;
            if (t < floor)
            {
                float d = GetawayTimeline.Reverse(C, t) * revLen;
                pos = PathAt(_rev, _revCum, d, out dir, VanModel.AxleF);
                yaw = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg; // backing: the nose points against the motion
                yaw = Mathf.LerpAngle(_van.Stage.ParkYaw, yaw, CineKit.S(d, 0f, 1.5f));
                if (t < revAt) { pos = _van.Stage.ParkPos; yaw = _van.Stage.ParkYaw; }
                odo = -d;
                PathAt(_rev, _revCum, d + 1.8f, out var ahead);
                float aheadYaw = Mathf.Atan2(-ahead.x, -ahead.z) * Mathf.Rad2Deg;
                steer = -Mathf.DeltaAngle(yaw, aheadYaw) * 1.3f; // backing round a bend: the front wheels turn the other way
                if (t > GetawayTimeline.ReverseEnd(C) - 0.5f) steer = Mathf.Lerp(steer, 0f, CineKit.S(t, GetawayTimeline.ReverseEnd(C) - 0.5f, floor));
            }
            else
            {
                float d = GetawayTimeline.Forward(t - floor);
                pos = PathAt(_fwd, _fwdCum, d, out dir, VanModel.AxleF);
                yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                // pulls away from where the backing left the nose (the two roads' headings differ a few degrees)
                PathAt(_rev, _revCum, revLen, out var backDir, VanModel.AxleF);
                yaw = Mathf.LerpAngle(Mathf.Atan2(-backDir.x, -backDir.z) * Mathf.Rad2Deg, yaw, CineKit.S(d, 0f, 3f));
                odo = -revLen + d;
                PathAt(_fwd, _fwdCum, d + VanModel.AxleF * 1.6f, out var ahead);
                steer = Mathf.DeltaAngle(yaw, Mathf.Atan2(ahead.x, ahead.z) * Mathf.Rad2Deg) * 1.15f;
            }
            _van.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            _rig.Steer = Mathf.Clamp(Mathf.Lerp(_rig.Steer, steer, 1f - Mathf.Exp(-dt * 8f)), -34f, 34f);
            if (!_placed) { _placed = true; _lastOdo = odo; _lastYaw = yaw; }
            float moved = odo - _lastOdo;
            _lastOdo = odo;
            _rig.Spin += moved / VanModel.WheelR * Mathf.Rad2Deg;
            if (dt > 1e-4f)
            {
                _prevSpeed = _speed;
                _speed = Mathf.Lerp(_speed, moved / dt, 0.35f);
                _accel = Mathf.Lerp(_accel, (_speed - _prevSpeed) / dt, 0.2f);
                _yawRate = Mathf.Lerp(_yawRate, Mathf.DeltaAngle(_lastYaw, yaw) / dt, 0.2f);
            }
            if (Recording && Mathf.Abs(Mathf.DeltaAngle(_lastYaw, yaw)) > 2.5f) Debug.Log($"[GetawayTest] yaw jump {Mathf.DeltaAngle(_lastYaw, yaw):0.0} at t={t:0.00}");
            _lastYaw = yaw;
            _rig.Speed = Mathf.Abs(_speed);
        }

        void UpdateVan(float t)
        {
            float crank = C, caught = GetawayTimeline.CatchAt(crank);
            bool cranking = GetawayTimeline.Cranking(crank, t);
            bool running = t >= caught;
            _rig.Crank = cranking ? Mathf.Clamp01((t - GetawayTimeline.CrankStart) / 0.2f) : 0f;
            float floor = GetawayTimeline.FloorIt(crank);
            float rum = 0f;
            if (running)
            {
                rum = Mathf.Lerp(1.9f, 1.15f, Mathf.Clamp01((t - caught) / 0.9f));
                if (t >= GetawayTimeline.ReverseAt(crank) && t < GetawayTimeline.ReverseEnd(crank)) rum = 1.45f;
                if (t >= floor) rum = 1.85f - 0.3f * CineKit.S(t, floor + 4f, floor + 8f);
            }
            _rig.Rumble = rum;
            float key = 0f;
            if (t >= GetawayTimeline.KeyIn) key = 0.15f;
            if (t >= GetawayTimeline.KeyOn) key = 1f;
            if (cranking) key = 1.3f;
            _rig.KeyTurn = Mathf.MoveTowards(_rig.KeyTurn, key, Time.deltaTime * 7f);
            float pulse = cranking ? Pulse(t) : 1f;
            _rig.Dash = t >= GetawayTimeline.KeyOn ? (cranking ? 0.4f + 0.4f * pulse : 1f) : 0f;
            // the dome lamp: on while the doors are open, dimming with every compression; off once they are away
            float doors = Mathf.Max(_rig.DoorL, Mathf.Max(_rig.DoorR, _rig.Slide));
            _rig.Dome = cranking ? 0.2f + 0.45f * pulse : doors > 0.05f ? 0.75f : t < floor ? 0.45f : 0f;
            // the headlamps flare up when it catches (an old relay: a flicker first)
            if (running)
            {
                float a = t - caught;
                float flick = a < 0.07f ? 0.6f : a < 0.13f ? 0.1f : a < 0.2f ? 0.9f : a < 0.24f ? 0.35f : 1f;
                _rig.Head = true;
                _rig.HeadPower = flick;
                _rig.Tail = true;
            }
            else { _rig.Head = false; _rig.Tail = false; }
            float revEnd = GetawayTimeline.ReverseEnd(crank);
            _rig.Brake = (t > revEnd - 0.95f && t < GetawayTimeline.FirstGear(crank) + 0.15f) || (t > GetawayTimeline.Grind(crank) - 0.1f && t < GetawayTimeline.ReverseAt(crank));
            UpdateDoors(t);
        }

        /// <summary>The lamps' brightness with the starter's compression rhythm (0 at a compression, 1 between).</summary>
        static float Pulse(float t) => 1f - Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 4.6f * Mathf.PI)), 5f);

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
            Debug.Log("[Getaway] film done");
            // black over the end of the round and the lobby load, until the lobby outro has its first frame
            LobbyOutroCurtain.Show();
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            StopEngine();
            ShowRealPlayers();
            if (_cam != null) _cam.Release();
            if (_g != null) _g.StreetLightOverride = -1f;
            if (_van != null)
            {
                _van.Park();
                _rig.Steer = 0f;
                _rig.HeadPower = 1f;
            }
        }
    }
}
