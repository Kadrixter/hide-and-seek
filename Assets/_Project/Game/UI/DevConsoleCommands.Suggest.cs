using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Console suggestions, as in Minecraft's chat: for the word being typed (also an empty one, right after a space)
    /// every option that fits there - commands, sub-commands, nicks and selectors, item and object names, maps, TV
    /// queue numbers and qualities, usual numbers - narrowed to those starting with what is typed. Where anything can be
    /// typed (a link, coordinates) a grey hint says what is expected. <see cref="DevConsole"/> shows the list under the
    /// input line and Tab walks through it.
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static readonly string[] Selectors = { "wszyscy", "@a", "@s", "@p", "@r" };
        private static readonly string[] TvSubs = { "add", "play", "next", "prev", "pause", "stop", "move", "remove", "jakosc", "list" };
        private static readonly string[] TvQualities = { "auto", "144", "240", "360", "480", "720", "1080" };
        private static readonly string[] None = new string[0];

        /// <summary>The command a typed first word means (aliases, a leading slash).</summary>
        private static string Canon(string cmd)
        {
            switch (cmd.ToLowerInvariant().TrimStart('/'))
            {
                case "teleport": return "tp";
                case "daj": return "give";
                case "postaw": return "spawn";
                case "cam": case "freecam": return "cam0";
                case "telewizor": return "tv";
                case "phone": return "telefon";
                case "players": case "gracze": return "list";
                case "pomoc": case "?": return "help";
                case "cls": return "clear";
                case "model": return "switchmodel";
                case "graphics": return "grafika";
                default: return cmd.ToLowerInvariant().TrimStart('/');
            }
        }

        /// <summary>
        /// Options for the last word of <paramref name="line"/>. <paramref name="head"/> = the line up to that word (a
        /// chosen option is appended to it), <paramref name="hint"/> = what is expected there when it is free text.
        /// </summary>
        public static List<string> Suggest(string line, out string head, out string hint)
        {
            line ??= "";
            int sp = line.LastIndexOf(' ');
            head = sp >= 0 ? line.Substring(0, sp + 1) : "";
            string word = sp >= 0 ? line.Substring(sp + 1) : line;
            var parts = head.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            var pool = Options(parts, out hint);
            var hits = pool.Where(n => n.StartsWith(word, System.StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
            if (hits.Count > 0 && word.Length > 0) hint = null;
            return hits;
        }

        /// <summary>Everything that may stand after the already typed words <paramref name="p"/> (p[0] = the command).</summary>
        private static IEnumerable<string> Options(string[] p, out string hint)
        {
            hint = null;
            int arg = p.Length;
            if (arg == 0) return Names;
            string a1 = arg > 1 ? Plain(p[1]) : "";
            IEnumerable<string> nicks = NetPlayer.All.Where(x => x != null).Select(x => x.Nick).Concat(Selectors);
            switch (Canon(p[0]))
            {
                case "tp":
                    if (arg == 1) { hint = "[kto / cel]"; return nicks; }
                    if (arg == 2) { hint = "[cel albo x y z]"; return nicks.Concat(new[] { "~" }); }
                    if (arg <= 4) { hint = arg == 3 ? "[y]" : "[z]"; return new[] { "~" }; }
                    return None;
                case "give":
                    if (arg == 1) { hint = "[przedmiot]"; return ItemNames(); }
                    if (arg == 2) { hint = "[użycia / ilość]"; return new[] { "1", "2", "3", "5", "10", "20", "100" }; }
                    if (arg == 3) { hint = "[kto]"; return nicks; }
                    return None;
                case "spawn":
                    if (arg == 1) { hint = "[przedmiot / obiekt]"; return ItemNames().Concat(ObjectNames); }
                    if (arg == 2) { hint = "[ilość]"; return new[] { "1", "2", "3", "5", "10" }; }
                    return None;
                case "world":
                    if (arg == 1) return new[] { "tp" };
                    if (arg == 2) { hint = "[mapa]"; return new[] { "lobby", "garaz", "galeria", "szkola" }; }
                    if (arg <= 4 && a1 == "tp") return new[] { "@a", "runda" }.Where(o => !p.Skip(3).Contains(o));
                    return None;
                case "tv":
                    if (arg == 1) return TvSubs;
                    if (arg == 2) return TvArg(a1, out hint);
                    if (arg == 3 && (a1 == "move" || a1 == "przenies")) { hint = "[na które miejsce]"; return TvNumbers(); }
                    return None;
                case "grafika":
                    return GraphicsArgs(arg, a1, out hint); // DevConsoleCommands.Graphics.cs
                case "telefon":
                    if (arg == 1) return PhoneSubs;
                    return None;
                case "fps":
                    if (arg == 1) { hint = "[limit klatek, 0 = bez limitu]"; return new[] { "30", "60", "120", "144", "165", "240", "0" }; }
                    return None;
                case "switchmodel":
                    if (arg == 1) { hint = "[kto albo 0-4]"; return new[] { "@a", "@s" }.Concat(nicks).Concat(ModelArgs()); }
                    if (arg == 2) { hint = "[0-4 / nazwa]"; return ModelArgs(); }
                    return None;
                default:
                    return None;
            }
        }

        private static IEnumerable<string> TvArg(string sub, out string hint)
        {
            hint = null;
            switch (sub)
            {
                case "add": case "dodaj": case "play": case "graj":
                    hint = "[link z YouTube]";
                    // A YouTube link waiting in the clipboard is offered as it is.
                    return TvLink.TryNormalize(GUIUtility.systemCopyBuffer, out string link, out _) ? new[] { link } : None;
                case "move": case "przenies": hint = "[który film]"; return TvNumbers();
                case "remove": case "usun": hint = "[który film]"; return TvNumbers();
                case "jakosc": case "quality": case "q": return TvQualities;
                default: return None;
            }
        }

        /// <summary>"1" .. the length of the TV queue.</summary>
        private static IEnumerable<string> TvNumbers()
        {
            var mm = MatchManager.Instance;
            int n = mm != null && mm.LobbyTv != null ? mm.LobbyTv.Count : 0;
            return Enumerable.Range(1, n).Select(i => i.ToString(CultureInfo.InvariantCulture));
        }
    }
}
