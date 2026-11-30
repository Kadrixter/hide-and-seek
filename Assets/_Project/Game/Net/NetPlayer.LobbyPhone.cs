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
    }
}
