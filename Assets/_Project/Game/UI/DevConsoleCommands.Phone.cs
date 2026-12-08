using HideAndSeek.Game.Net;

namespace HideAndSeek.Game.UI
{
    /// <summary>telefon dzwon | cisza | info - the rotary phone in the lobby.</summary>
    public static partial class DevConsoleCommands
    {
        private static readonly string[] PhoneSubs = { "dzwon", "cisza", "info" };

        private static void Phone(string[] a)
        {
            if (!Server(out var mm, out _)) return;
            if (!mm.LobbyPhonePhase) { Err("Telefon działa tylko w lobby."); return; }
            string sub = a.Length > 1 ? Plain(a[1]) : "info";
            switch (sub)
            {
                case "dzwon": case "ring":
                    if (mm.LobbyPhoneHolder.Value != MatchManager.NoLobbyPhoneHolder) { Err("Ktoś właśnie rozmawia."); return; }
                    mm.ServerRingLobbyPhone();
                    Out("telefon dzwoni");
                    break;
                case "cisza": case "stop":
                    mm.LobbyPhoneRinging.Value = false;
                    Out("telefon przestał dzwonić");
                    break;
                default:
                    var h = mm.LobbyPhoneHolderPlayer;
                    Out($"nagrania: {LobbyPhoneAudio.ClipCount} (Resources/{LobbyPhoneAudio.Folder}), dzwoni: {(mm.LobbyPhoneRinging.Value ? "tak" : "nie")}, słuchawka: {(h != null ? h.Nick : "na widełkach")}, oddzwoni: {(mm.LobbyPhoneCallbackIn >= 0f ? "za " + mm.LobbyPhoneCallbackIn.ToString("0") + " s" : "nie (podnieś i odłóż słuchawkę)")}");
                    break;
            }
        }
    }
}
