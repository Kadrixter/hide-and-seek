namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Console: the snow on the lobby drift track (<see cref="TrackSnow"/>; local to this game only).
    /// <c>snieg on</c> / <c>snieg off</c> (for the session), <c>snieg info</c>.
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static void Snow(string[] a)
        {
            string sub = a.Length > 1 ? a[1].ToLowerInvariant() : "info";
            switch (sub)
            {
                case "on": case "wl": case "włącz": case "1": Out(TrackSnow.Toggle(true)); break;
                case "off": case "wyl": case "wyłącz": case "0": Out(TrackSnow.Toggle(false)); break;
                case "info":
                    Out(TrackSnow.Instance != null ? TrackSnow.Instance.Info() : $"śnieg {(TrackSnow.Enabled ? "włączony" : "wyłączony")} (widać go na torze w lobby)");
                    break;
                default: Err("Użycie: snieg on|off|info"); break;
            }
        }
    }
}
