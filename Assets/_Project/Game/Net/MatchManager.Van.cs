using System.Collections;
using System.Collections.Generic;
using HideAndSeek.Core;
using HideAndSeek.Game.Cinematics;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Round start at the minibus (30.11, replaces the big lever): the room owner presses E at the van's driver door
    /// (same rules as before: everyone else ready - took a flashlight -, enough players, the mode ready; else the
    /// reason as a toast). Allowed -&gt; the server rolls how many 2 s tries the old engine needs (3-9, pauses of 1.4-2 s between them) and seats everybody
    /// (the owner drives, the rest in join order, eight seats), every copy plays the lobby film from the same server
    /// time (<see cref="VanLobbyDirector"/>), and when it is over the round loads; the arrival film on the map follows
    /// (MatchManager.Arrival.cs). Test switch: -vanstay = play the film but do not start the round.
    /// </summary>
    public partial class MatchManager
    {
        static readonly bool VanStay = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-vanstay") >= 0;

        bool _vanBusy;

        /// <summary>A minibus film is on (lobby start or the arrival): nobody moves.</summary>
        public bool VanFilmHolds => VanLobbyDirector.Running || ArrivalHolds || LobbyOutroHolds;

        [Rpc(SendTo.Server)]
        public void RequestVanStartRpc(RpcParams p = default)
        {
            if (Phase.Value != MatchPhase.Lobby || _vanBusy || !InLobbyScene || LobbyOutroBusy) return;
            ulong sender = p.Receive.SenderClientId;
            var owner = NetPlayer.FindByClient(sender);
            if (owner == null || owner.Busy.Value || owner.Life.Value != LifeState.Alive || owner.Seat.Value >= 0) return;
            if (!CanStartFrom(sender)) return;
            _vanBusy = true;
            var seats = new List<ulong> { owner.NetworkObjectId };
            var others = new List<NetPlayer>(NetPlayer.All);
            others.RemoveAll(x => x == null || x == owner);
            others.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            foreach (var o in others) if (seats.Count < HideAndSeek.Characters.VanModel.SeatCount) seats.Add(o.NetworkObjectId);
            var pack = new VanLobbyPack
            {
                StartAt = Now + 0.35,
                Crank = Random.Range(3, 10), // tries of the starter (2 s each, pauses 1.4-2 s)
                Seed = Random.Range(0, 1 << 20),
                Seats = seats.ToArray(),
                OwnerPos = owner.transform.position,
                OwnerYaw = owner.transform.eulerAngles.y,
            };
            _vanSeats = seats.ToArray(); // the arrival film seats them the same (MatchManager.Arrival.cs)
            Debug.Log($"[Van] server: {owner.Nick} starts the van, tries {pack.Crank:0}, {seats.Count} aboard");
            VanLobbyRpc(pack);
            StartCoroutine(VanThenStart(pack));
        }

        IEnumerator VanThenStart(VanLobbyPack pack)
        {
            double end = pack.StartAt + VanLobbyTimeline.Length(pack.Crank);
            while (Now < end)
            {
                if (Phase.Value != MatchPhase.Lobby) { _vanBusy = false; yield break; }
                yield return null;
            }
            _vanBusy = false;
            if (VanStay)
            {
                Debug.Log("[Van] film over (test: round not started)");
                yield break;
            }
            Debug.Log("[Van] film over - starting the round");
            StartMatch();
        }

        [Rpc(SendTo.Everyone)]
        void VanLobbyRpc(VanLobbyPack pack)
        {
            if (LobbyVan.Instance == null) { Debug.LogWarning("[Van] no lobby van here - no film"); return; }
            VanLobbyDirector.Play(pack, () => Now);
        }
    }
}
