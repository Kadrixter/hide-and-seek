using System.Collections.Generic;
using System.Text;
using HideAndSeek.Game.Cinematics;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Start gate of a round (server side): after the map load every copy builds its map parts, warms its shaders
    /// and settles (<see cref="MapReadyReporter"/>), then reports "ready" for this load (<see cref="LoadGen"/>). The
    /// server keeps the hiding clock stopped and sets the intro start only once every player reported (or after
    /// <see cref="GateTimeout"/> s, so one frozen copy does not hold the others forever) - the loading screens of all
    /// copies then go off at the same server time and the intro starts for everybody together. Without an intro
    /// (-nointro, walk-around) the hiding time starts at that moment.
    /// </summary>
    public partial class MatchManager
    {
        public const float GateTimeout = 40f;

        /// <summary>Number of the current map load (a ready report of an older load is ignored).</summary>
        public readonly NetworkVariable<int> LoadGen = new();
        /// <summary>True while nobody waits (outside a map load, or everybody is ready).</summary>
        public readonly NetworkVariable<bool> GateOpen = new(true);
        public readonly NetworkVariable<byte> GateReady = new(), GateTotal = new();
        /// <summary>Nicks still loading (for the loading screen), cut to fit.</summary>
        public readonly NetworkVariable<Unity.Collections.FixedString128Bytes> GateWaiting = new();

        private readonly HashSet<ulong> _gateReady = new();
        private bool _gateArmed;
        private float _gateSince, _gateHide;
        /// <summary>A walk-around map: the gate opens straight into the arrival film (no hiding clock, no intro).</summary>
        private ArrivalMap? _gateShell;

        /// <summary>StartMatch: a new load begins.</summary>
        private void ResetGate()
        {
            LoadGen.Value++;
            _gateReady.Clear();
            _gateArmed = false;
            GateOpen.Value = true;
        }

        /// <summary>OnSceneLoaded (garage round): stop the hiding clock until everybody is ready.</summary>
        private void ArmGate(float hideTime, ArrivalMap? shell = null)
        {
            _gateArmed = true;
            _gateSince = Time.realtimeSinceStartup;
            _gateHide = hideTime;
            _gateShell = shell;
            if (shell == null) PhaseEnd.Value = Now + 1e5; // frozen: set for real when the gate opens
            GateOpen.Value = false;
            Debug.Log($"[Gate] server: waiting for every player to be ready (load {LoadGen.Value})");
            UpdateGate();
        }

        /// <summary>RPC target: <paramref name="p"/> finished loading map load <paramref name="gen"/>.</summary>
        public void ServerMapReady(NetPlayer p, int gen)
        {
            if (!IsServer || p == null || gen != LoadGen.Value) return;
            if (_gateReady.Add(p.OwnerClientId)) Debug.Log($"[Gate] server: {p.Nick} ready ({Time.realtimeSinceStartup - _gateSince:0.0} s after the load)");
        }

        /// <summary>Server, every frame.</summary>
        private void UpdateGate()
        {
            if (!IsServer || !_gateArmed) return;
            int total = 0, ready = 0;
            var waiting = new StringBuilder();
            foreach (var p in NetPlayer.All)
            {
                if (p == null || !p.IsSpawned) continue;
                total++;
                if (_gateReady.Contains(p.OwnerClientId)) ready++;
                else if (waiting.Length < 100) waiting.Append(waiting.Length > 0 ? ", " : "").Append(p.Nick);
            }
            if (GateReady.Value != ready) GateReady.Value = (byte)Mathf.Min(255, ready);
            if (GateTotal.Value != total) GateTotal.Value = (byte)Mathf.Min(255, total);
            string ws = waiting.Length > 100 ? waiting.ToString(0, 100) + "..." : waiting.ToString();
            var w = new Unity.Collections.FixedString128Bytes(ws);
            if (!GateWaiting.Value.Equals(w)) GateWaiting.Value = w;
            float waited = Time.realtimeSinceStartup - _gateSince;
            if (ready < total && waited < GateTimeout) return;
            _gateArmed = false;
            if (ready < total) Debug.LogWarning($"[Gate] server: {waited:0.0} s and still loading: {ws} - starting without them");
            else Debug.Log($"[Gate] server: all {total} ready after {waited:0.0} s - intro / round starts");
            if (_gateShell is ArrivalMap shellMap) BeginArrival(Now + IntroTimeline.Lead, shellMap); // MatchManager.Arrival.cs
            else
            {
                PhaseEnd.Value = Now + _gateHide;
                BeginIntro(); // MatchManager.Cinematics.cs: the arrival and the intro get their lead, the hiding time moves after them
            }
            GateOpen.Value = true;
        }
    }
}
