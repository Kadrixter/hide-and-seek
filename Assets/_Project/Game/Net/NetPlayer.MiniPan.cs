using HideAndSeek.Game.MiniGames.Pan;
using Unity.Netcode;

namespace HideAndSeek.Game.Net
{
    /// <summary>Card table (PAN): owner -> server moves, server -> owner the own hand (nobody else ever gets it).</summary>
    public partial class NetPlayer
    {
        /// <summary>"Połóż" with the selected cards (bit mask of card ids).</summary>
        [Rpc(SendTo.Server)]
        public void PanPlayRpc(int mask) => MatchManager.Instance?.ServerPanPlay(this, mask);

        /// <summary>"Biorę 3".</summary>
        [Rpc(SendTo.Server)]
        public void PanTakeRpc() => MatchManager.Instance?.ServerPanTake(this);

        /// <summary>"Gotowy" on / off.</summary>
        [Rpc(SendTo.Server)]
        public void PanReadyRpc(bool ready) => MatchManager.Instance?.ServerPanReady(this, ready);

        /// <summary>Server -> this player only: the cards in his hand after public state <paramref name="seq"/>.</summary>
        [Rpc(SendTo.Owner)]
        public void PanHandRpc(int hand, int seq) => PanHand.Receive(hand, seq);
    }
}
