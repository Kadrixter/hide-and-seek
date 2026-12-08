namespace HideAndSeek.Game.MiniGames.Thousand
{
    /// <summary>The local player's own TYSIĄC cards, as the server last sent them (NetPlayer.ThousandHandRpc).</summary>
    public static class ThousandHand
    {
        /// <summary>Bit mask of card ids in the local player's hand.</summary>
        public static int Mask { get; private set; }
        /// <summary>Public state sequence this hand belongs to.</summary>
        public static int Seq { get; private set; } = -1;
        /// <summary>Bumped on every change (the HUD rebuilds the fan).</summary>
        public static int Version { get; private set; }

        public static void Receive(int hand, int seq)
        {
            Seq = seq;
            if (hand == Mask) return;
            Mask = hand;
            Version++;
        }

        public static void Clear()
        {
            if (Mask == 0) return;
            Mask = 0;
            Version++;
        }
    }
}
