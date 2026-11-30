using Unity.Netcode;

namespace HideAndSeek.Game.Net
{
    /// <summary>Lobby rotary phone: the owner's request to lift / hang up the handset.</summary>
    public partial class NetPlayer
    {
        /// <summary>This player holds the lobby phone's handset.</summary>
        public bool HoldsLobbyPhone => MatchManager.Instance != null && MatchManager.Instance.LobbyPhoneHolder.Value == NetworkObjectId;

        [Rpc(SendTo.Server)]
        public void RequestLobbyPhoneRpc(bool take) => MatchManager.Instance?.ServerLobbyPhone(this, take);

        /// <summary>Owner: this copy finished map load <paramref name="gen"/> (MapReadyReporter -> MatchManager.StartGate.cs).</summary>
        [Rpc(SendTo.Server)]
        public void ReportMapReadyRpc(int gen, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;
            MatchManager.Instance?.ServerMapReady(this, gen);
        }
    }
}
