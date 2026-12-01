using System.Collections.Generic;
using HideAndSeek.Core;
using HideAndSeek.Game.Cinematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// The getaway (1.12): a round the hiders win by escaping ends with the film of them piling into the minibus on
    /// the garage's driveway and driving off (<see cref="GetawayDirector"/>); the Ended phase lasts as long as the
    /// film. The usual outro (the winners' row, the awards) is kept on the server and sent once every copy has the
    /// lobby: it plays there in front of the lobby's minibus (<see cref="OutroDirector.InLobby"/>) and holds everybody
    /// still until it is over. Server: <see cref="_escOrder"/> remembers who got out when (the first one drives, the
    /// room owner if he got out; the last one is the last out of the garage in the film). Host switch: -nogetaway.
    /// </summary>
    public partial class MatchManager
    {
        static readonly bool NoGetaway = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nogetaway") >= 0;

        readonly List<ulong> _escOrder = new();
        OutroPack _lobbyOutro;
        bool _lobbyOutroPending;
        double _lobbyOutroEnd;
        float _lobbyOutroSince = -1f;

        /// <summary>The lobby outro is on: nobody moves, the van cannot be started.</summary>
        public static bool LobbyOutroHolds => OutroDirector.Current != null && OutroDirector.Current.InLobby && !OutroDirector.Current.Done;

        /// <summary>Server: a lobby outro is still to come or running (the van start waits).</summary>
        bool LobbyOutroBusy => _lobbyOutroPending || Now < _lobbyOutroEnd;

        /// <summary>Server (ServerEscape): one more out, in this order.</summary>
        void NoteEscape(NetPlayer p)
        {
            if (p != null && !_escOrder.Contains(p.NetworkObjectId)) _escOrder.Add(p.NetworkObjectId);
        }

        /// <summary>Server, StartMatch: a new round, nobody out yet.</summary>
        void ResetGetaway()
        {
            _escOrder.Clear();
            _lobbyOutroPending = false;
        }

        /// <summary>
        /// Server, BeginOutro of a hiders' win: when somebody escaped, the getaway film now and the outro later in the
        /// lobby. Returns false when there is no getaway (nobody out, -nogetaway) - the outro plays in the garage.
        /// </summary>
        bool TryGetaway(OutroPack outro, out float length)
        {
            length = 0f;
            if (NoGetaway || !AnyEscaped()) return false;
            var riders = new List<ulong>();
            foreach (var id in _escOrder)
            {
                var p = NetPlayer.Find(id);
                if (p != null && p.IsSpawned && p.IsHider && p.Escaped.Value && p.Life.Value != LifeState.Dead) riders.Add(id);
            }
            foreach (var p in NetPlayer.All) // escaped without passing ServerEscape (should not happen)
                if (p != null && p.IsHider && p.Escaped.Value && p.Life.Value != LifeState.Dead && !riders.Contains(p.NetworkObjectId)) riders.Add(p.NetworkObjectId);
            if (riders.Count == 0) return false;
            // the room owner drives if he got out; the rest keep their order (the last one out stays last)
            var owner = NetPlayer.FindByClient(NetworkManager.ServerClientId);
            int oi = owner != null ? riders.IndexOf(owner.NetworkObjectId) : -1;
            if (oi > 0 && oi < riders.Count - 1) { riders.RemoveAt(oi); riders.Insert(0, owner.NetworkObjectId); }
            ulong killer = ulong.MaxValue;
            var k = NetPlayer.Find(IntroKiller.Value);
            if (k != null && k.IsSpawned && k.IsSeeker) killer = k.NetworkObjectId;
            else foreach (var p in NetPlayer.All) if (p != null && p.IsSpawned && p.IsSeeker) { killer = p.NetworkObjectId; break; }
            var pack = new GetawayPack
            {
                StartAt = Now + 0.15,
                Crank = Random.Range(3.4f, 5.8f),
                Seed = Random.Range(0, 1 << 20),
                Riders = riders.ToArray(),
                Killer = killer,
            };
            outro.Lobby = true;
            _lobbyOutro = outro;
            _lobbyOutroPending = true;
            _lobbyOutroSince = -1f;
            GetawayRpc(pack);
            length = GetawayTimeline.Length(pack.Crank) + 0.15f + 0.25f + (GetawayStay ? 90f : 0f);
            Debug.Log($"[Getaway] server: film, {riders.Count} in the van, crank {pack.Crank:0.00} s, killer {killer}, ended phase {length:0.0} s; outro in the lobby after the load");
            return true;
        }

        [Rpc(SendTo.Everyone)]
        void GetawayRpc(GetawayPack pack)
        {
            if (SceneManager.GetActiveScene().name != NetSession.GameScene) return;
            GetawayDirector.Play(pack, () => Now);
        }

        /// <summary>Server: the lobby is loaded everywhere (or the wait is over) - the outro by the van.</summary>
        void SendLobbyOutro(string why)
        {
            if (!_lobbyOutroPending) return;
            _lobbyOutroPending = false;
            var pack = _lobbyOutro;
            pack.StartAt = Now + 0.6;
            _lobbyOutroEnd = pack.StartAt + OutroTimeline.End + 0.2;
            Debug.Log($"[Getaway] server: lobby outro ({why}), row={pack.Row?.Length ?? 0}");
            OutroRpc(pack);
        }

        /// <summary>Server, every frame: the lobby outro once the lobby is up on every copy (at most 12 s after the load began).</summary>
        void UpdateLobbyOutro()
        {
            if (!_lobbyOutroPending) return;
            if (Phase.Value != MatchPhase.Lobby || !InLobbyScene) { _lobbyOutroSince = -1f; return; }
            if (_lobbyOutroSince < 0f) _lobbyOutroSince = RealNow;
            if (RealNow - _lobbyOutroSince > 12f) SendLobbyOutro("waited 12 s");
        }
    }
}
