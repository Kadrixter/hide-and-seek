using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// The garage's own intro (1.12, <see cref="BreakInTimeline"/>), right after the arrival film: the group that
    /// walked up to the shutter picks its padlock, heaves it up and props it on a plank, goes in with the shoulder
    /// lamps, the killer leaps out of the dark on the last one in (the bot, nobody's player) and knifes him on the
    /// floor, the group runs, he kicks the plank away, the shutter slams, he tears the lever off and laughs.
    /// Every copy plays it from the server start time with local stand-ins (<see cref="CinePuppet"/>) of up to
    /// sixteen hiders and the bot (<see cref="BreakInCast"/>) and the killer; the real players are hidden meanwhile.
    /// </summary>
    public sealed partial class BreakInDirector : MonoBehaviour
    {
        public static BreakInDirector Current { get; private set; }
        /// <summary>Tests: fixed frame time recording, no resync to the server clock.</summary>
        public static bool Recording;

        public float T => _t;
        public bool Done { get; private set; }
        public int CastCount => _cast.Count;

        ExitGate _g;
        CineCamera _cam;
        BreakInProps _props;
        System.Func<double> _clock;
        double _startAt;
        float _t, _t0, _prevT = -1f;
        bool _seeker, _fadeIn, _headsBack;
        /// <summary>Whose eyes the first person looks through: the own stand-in, else the picker (the killer and watchers too).</summary>
        Hider _eyes;
        int _laughVariant, _castSeed;
        System.Random _rng;
        readonly List<Hider> _cast = new();
        Hider _me;
        HideAndSeek.Characters.VanRig _van;
        /// <summary>The plank's side (+1 right of the gate, -1 left) and its x (gate space).</summary>
        float _side, _plankX;
        readonly List<Renderer> _hiddenR = new();
        readonly List<Canvas> _hiddenC = new();

        public static BreakInDirector Play(double startAt, System.Func<double> clock, NetPlayer killer, int seed, bool localIsSeeker, ulong[] seats, int castSeed = -1)
        {
            if (Current != null) Destroy(Current.gameObject);
            var go = new GameObject("BreakInDirector");
            var d = go.AddComponent<BreakInDirector>();
            d._startAt = startAt;
            d._clock = clock;
            // (a recording runs on its own frame clock: from the first frame, whatever the server time is by then)
            d._t = Recording ? 0f : (float)(clock() - startAt);
            d._t0 = d._t;
            d._laughVariant = seed & 1;
            d._castSeed = castSeed >= 0 ? castSeed : seed;
            d._seeker = localIsSeeker;
            d._rng = new System.Random(seed);
            Current = d;
            d.Begin(killer, seats);
            return d;
        }

        void Begin(NetPlayer killer, ulong[] seats)
        {
            _g = ExitGate.Ensure();
            _cam = CineCamera.Create("BreakInCamera", transform);
            _cam.Cam.nearClipPlane = 0.04f;
            // straight on from the arrival's last frame (the same eyes at the same place); a late join fades in
            _fadeIn = Time.time - ArrivalDirector.EndedAt > 0.6f;
            _cam.Fade = _fadeIn ? 1f : 0f;
            int layer = HideAndSeek.Map.LevelLighting.LayerOf(0);
            ulong killerId = killer != null ? killer.NetworkObjectId : ulong.MaxValue;
            var members = BreakInCast.Build(seats, killerId);
            _side = BreakInCast.PlankSide(members.Count);
            _plankX = BreakInCast.PlankX(members.Count);
            var local = NetPlayer.Local;
            float gateYaw = _g.transform.eulerAngles.y;
            for (int i = 0; i < members.Count; i++)
            {
                var pl = members[i].Id != ulong.MaxValue ? NetPlayer.Find(members[i].Id) : null;
                Vector3 at = _g.Local(BreakInCast.Stand(i));
                var p = pl != null ? CinePuppet.Of(pl, transform, at, gateYaw, layer)
                    : CinePuppet.Create("Puppet_BreakIn" + i, transform, at, gateYaw, members[i].Bot ? BreakInCast.BotSkin(_castSeed) : i % 6, "", null, layer);
                p.Actions.SetHeldItem(HeldItem.None);
                var h = new Hider { P = p, Index = i, Stand = BreakInCast.Stand(i), Local = pl != null && pl == local, Pos = BreakInCast.Stand(i), Bot = members[i].Bot };
                if (h.Bot) _bot = h;
                var hh = h;
                p.Pose = cur => HiderPose(hh, cur);
                p.PoseWeight = 1f;
                if (h.Local) { _me = h; p.Body.SetHeadHidden(true); }
                _cast.Add(h);
            }
            Vector3 lurk = _g.Local(Lurk);
            if (MapVan.Instance != null) _van = MapVan.Instance.Rig;
            _killer = killer != null ? CinePuppet.Of(killer, transform, lurk, gateYaw + 70f, layer)
                : CinePuppet.Create("Puppet_Killer", transform, lurk, gateYaw + 70f, 1, "", null, layer);
            _killer.Actions.SetHeldItem(HeldItem.Knife);
            _killer.Pose = KillerPose;
            _killer.PoseWeight = 1f;
            _handle = _g.MakeLooseHandle(_killer.Body.ElbowRight);
            _handle.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            PlaceHandle(0f);
            _handle.gameObject.SetActive(false);

            _props = new BreakInProps(_g, transform, _side);
            SetupHiders();
            // first person at the lock: the own stand-in, or for the killer / a watcher the picker's eyes
            _eyes = _me ?? _cast.Find(c => c.Picker);
            if (_eyes != null) _eyes.P.Body.SetHeadHidden(true);
            else _killer.Body.SetHeadHidden(true);
            BuildLamps();
            BuildLights();
            _g.SetOpen(0f);
            _g.SetLever(0f);
            _g.SetBroken(false);
            _g.SetLamp(false);
            _g.StreetLightOverride = 1f;
            HideRealPlayers();
            Debug.Log($"[BreakIn] start t={_t:0.00} cast={_cast.Count} bot={(_bot != null ? _bot.Index : -1)} killer={(killer != null ? killer.Nick : "-")} local={(_me != null ? _me.Index : -1)} seeker={_seeker}");
        }

        void LateUpdate()
        {
            if (Done) return;
            float dt = Time.deltaTime;
            _t += dt;
            if (!Recording && _clock != null)
            {
                float server = (float)(_clock() - _startAt);
                float err = server - _t;
                if (err > 0.35f) _t = server;
                else _t += Mathf.Max(err, -dt) * Mathf.Min(1f, err > 0f ? dt * 2f : 1f);
            }
            float t = Mathf.Max(0f, _t);
            Events(_prevT, _t);
            _prevT = _t;
            if (!_headsBack && t >= BreakInTimeline.FirstPersonEnd)
            {
                _headsBack = true;
                if (_eyes != null) _eyes.P.Body.SetHeadHidden(false);
                if (_me != null && _me.Lamp != null) _me.Lamp.SetFirstPerson(false);
                _killer.Body.SetHeadHidden(false);
            }
            UpdateProps(t);
            foreach (var h in _cast) UpdateHider(h, t, dt);
            UpdateKiller(t, dt);
            UpdateLamps(t);
            UpdateCamera(t, dt);
            _camPos = _cam.transform.position;
            UpdateLights(t);
            if (t >= BreakInTimeline.Length) Finish();
        }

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

        /// <summary>The arrival film hands over the player models it hid (they stay hidden through this film).</summary>
        public void TakeHidden(List<Renderer> r, List<Canvas> c)
        {
            _hiddenR.AddRange(r);
            _hiddenC.AddRange(c);
            r.Clear();
            c.Clear();
        }

        void ShowRealPlayers()
        {
            foreach (var r in _hiddenR) if (r != null) r.enabled = true;
            foreach (var c in _hiddenC) if (c != null) c.enabled = true;
            _hiddenR.Clear();
            _hiddenC.Clear();
        }

        /// <summary>The gate as the round needs it: shut, the lever thrown and torn off, the lamp red.</summary>
        void GateForRound()
        {
            if (_g == null) return;
            _g.SetOpen(0f);
            _g.SetLever(1f);
            _g.SetBroken(true);
            _g.SetLamp(true);
            _g.StreetLightOverride = -1f;
        }

        void Finish()
        {
            if (Done) return;
            Done = true;
            GateForRound();
            CineFade.FromBlack(0.45f);
            Debug.Log("[BreakIn] done");
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (_cam != null) _cam.Release();
            if (!Done) GateForRound();
            if (_van != null) _van.HeadPower = 1f;
            _props?.Dispose();
            ShowRealPlayers();
        }
    }
}
