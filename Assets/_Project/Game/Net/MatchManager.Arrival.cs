using System.Collections.Generic;
using HideAndSeek.Game.Cinematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// The arrival film on the map (30.11, <see cref="ArrivalDirector"/>): once every copy reported its map ready
    /// (MatchManager.StartGate.cs) the server sets <see cref="ArriveAt"/> and sends who sits where (the same seats as
    /// the lobby film; the room owner drives); every copy drives the map's minibus (<see cref="MapVan"/>) in from the
    /// same server time. In the garage the killer intro starts right after it (<see cref="IntroAt"/> = arrival end);
    /// on the walk-around maps (school, mall) the round just goes on. The van stays parked by the gate.
    /// </summary>
    public partial class MatchManager
    {
        /// <summary>Server time of the arrival film; -1 = one will play once everybody loaded, 0 = none.</summary>
        public readonly NetworkVariable<double> ArriveAt = new();

        ulong[] _vanSeats;
        ArrivalPack _arrival;
        bool _arrivalKnown, _arrivalStarted, _vanParkPending;

        /// <summary>The arrival is ahead or running on a map: nobody moves.</summary>
        public bool ArrivalHolds => !RaceMode && Phase.Value != MatchPhase.Lobby && Phase.Value != MatchPhase.Loading
                                    && (ArriveAt.Value < 0d || (ArriveAt.Value > 0d && Now < ArriveAt.Value + ArrivalTimeline.Length));

        /// <summary>Server, StartMatch: an arrival film after the load (not for the garage walk-around, the race, -nointro).</summary>
        void PrepareArrival(bool freeRoam, string scene)
        {
            bool garageWalk = freeRoam && (scene == null || scene == NetSession.GameScene);
            ArriveAt.Value = NoIntro || RaceMode || garageWalk ? 0d : -1d;
        }

        /// <summary>
        /// Server: the seats of the film (the lobby film's, or the room owner first and the rest in join order).
        /// <paramref name="hidersOnly"/> (the garage): the seekers do not ride - the killer waits inside.
        /// </summary>
        ulong[] ArrivalSeats(bool hidersOnly)
        {
            var seats = new List<ulong>();
            if (_vanSeats != null)
                foreach (var id in _vanSeats)
                {
                    var p = NetPlayer.Find(id);
                    if (p != null && (!hidersOnly || p.IsHider)) seats.Add(id);
                }
            var all = new List<NetPlayer>(NetPlayer.All);
            all.RemoveAll(x => x == null || (hidersOnly && !x.IsHider));
            all.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            foreach (var p in all)
                if (!seats.Contains(p.NetworkObjectId) && seats.Count < HideAndSeek.Characters.VanModel.SeatCount) seats.Add(p.NetworkObjectId);
            return seats.ToArray();
        }

        /// <summary>Server: start the arrival at <paramref name="at"/> (returns its length, 0 when there is none).</summary>
        float BeginArrival(double at, ArrivalMap map, ulong killer = ulong.MaxValue)
        {
            if (ArriveAt.Value >= 0d) return 0f;
            ArriveAt.Value = at;
            var pack = new ArrivalPack { StartAt = at, Seed = Random.Range(0, 1 << 20), Map = (byte)map, Seats = ArrivalSeats(map == ArrivalMap.Garage), Killer = killer };
            ArrivalRpc(pack);
            Debug.Log($"[Van] server: arrival ({map}) at {at:0.00}, {pack.Seats.Length} aboard");
            return ArrivalTimeline.LengthOf(map);
        }

        /// <summary>The arrival's seats as this copy got them (null before the pack came): the break-in's cast order.</summary>
        public ulong[] ArrivalSeatIds => _arrivalKnown ? _arrival.Seats : null;
        /// <summary>The seed both films pick the bot's skin with (the arrival's; the intro's own for a copy that never got the pack).</summary>
        public int CastSeed => _arrivalKnown ? _arrival.Seed : IntroSeed.Value;

        [Rpc(SendTo.Everyone)]
        void ArrivalRpc(ArrivalPack pack)
        {
            _arrival = pack;
            _arrivalKnown = true;
            _arrivalStarted = false;
        }

        /// <summary>Every copy, every frame (from UpdateCinematics): the map's van, the film start, parking after the intro.</summary>
        void UpdateArrival()
        {
            var ph = Phase.Value;
            if (ph == MatchPhase.Lobby || ph == MatchPhase.Loading)
            {
                if (ph == MatchPhase.Lobby) { _arrivalKnown = false; _arrivalStarted = false; _vanParkPending = false; }
                return;
            }
            if (RaceMode) return;
            string scene = SceneManager.GetActiveScene().name;
            if (!NetSession.IsMapScene(scene)) return;
            bool garageWalk = FreeRoam.Value && scene == NetSession.GameScene;
            if (garageWalk) return;
            var van = MapVan.Ensure(scene);
            if (van == null) return;
            if (_arrivalKnown && !_arrivalStarted && ArrivalDirector.Current == null)
            {
                double t = Now - _arrival.StartAt;
                if (t > -IntroTimeline.Lead - 0.5 && t < ArrivalTimeline.LengthOf((ArrivalMap)_arrival.Map) - 0.6)
                {
                    _arrivalStarted = true;
                    _vanParkPending = true;
                    ArrivalDirector.Play(_arrival, () => Now, van);
                }
            }
            // after the map's own intro the van is parked for the round: doors shut, lamps off
            if (_vanParkPending && ArrivalDirector.Current == null && BreakInDirector.Current == null
                && (IntroAt.Value <= 0d || Now > IntroAt.Value + IntroLength))
            {
                _vanParkPending = false;
                van.Park();
            }
        }
    }
}
