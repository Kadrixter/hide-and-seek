using HideAndSeek.Game.MiniGames.Thousand;
using Unity.Netcode;

namespace HideAndSeek.Game.Net
{
    /// <summary>Card table, TYSIĄC: owner -> server moves, server -> owner the own hand (nobody else ever gets it).</summary>
    public partial class NetPlayer
    {
        /// <summary>Between games: the game at the card table (0 = Pan, 1 = Tysiąc).</summary>
        [Rpc(SendTo.Server)]
        public void PanModeRpc(byte mode) => MatchManager.Instance?.ServerPanMode(this, mode);

        /// <summary>Bidding: a bid (multiple of 10) or 0 = pas.</summary>
        [Rpc(SendTo.Server)]
        public void ThousandBidRpc(int value) => MatchManager.Instance?.ServerThousandBid(this, value);

        /// <summary>2 players: musik 0 or 1.</summary>
        [Rpc(SendTo.Server)]
        public void ThousandMusikRpc(int which) => MatchManager.Instance?.ServerThousandMusik(this, which);

        /// <summary>After the musik: card <paramref name="a"/> to the next player, <paramref name="b"/> to the one after (2 players: both laid aside).</summary>
        [Rpc(SendTo.Server)]
        public void ThousandGiveRpc(int a, int b) => MatchManager.Instance?.ServerThousandGive(this, a, b);

        /// <summary>The final declaration (the bid = keep it).</summary>
        [Rpc(SendTo.Server)]
        public void ThousandRaiseRpc(int value) => MatchManager.Instance?.ServerThousandRaise(this, value);

        /// <summary>A card into the trick; <paramref name="meld"/> = led as a meld (K + D).</summary>
        [Rpc(SendTo.Server)]
        public void ThousandPlayRpc(int card, bool meld) => MatchManager.Instance?.ServerThousandPlay(this, card, meld);

        /// <summary>Server -> this player only: his TYSIĄC cards after public state <paramref name="seq"/>.</summary>
        [Rpc(SendTo.Owner)]
        public void ThousandHandRpc(int hand, int seq) => ThousandHand.Receive(hand, seq);
    }
}
