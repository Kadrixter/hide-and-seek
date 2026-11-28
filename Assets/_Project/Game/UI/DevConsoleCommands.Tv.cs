using System.Globalization;
using HideAndSeek.Game.Net;
using Unity.Collections;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Console: the lobby TV without its panel. <c>tv add link</c> (to the queue), <c>tv play link</c> (now),
    /// <c>tv next / prev / stop / pause</c>, <c>tv move z na</c> and <c>tv remove nr</c> (numbers as in the queue list,
    /// from 1), <c>tv jakosc auto|144..1080</c> (the host's own picture quality), <c>tv list</c>.
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static void Tv(string[] a)
        {
            if (!Server(out var mm, out var me)) return;
            var ch = mm.LobbyTv;
            if (ch == null || mm.Phase.Value != MatchPhase.Lobby) { Err("Telewizor działa tylko w lobby."); return; }
            string sub = a.Length > 1 ? Plain(a[1]) : "list";
            FixedString128Bytes Num(int i) => new((i - 1).ToString(CultureInfo.InvariantCulture));
            switch (sub)
            {
                case "add": case "dodaj": case "play": case "graj":
                {
                    if (a.Length < 3 || !TvLink.TryNormalize(a[2], out string link, out float start)) { Err("Użycie: tv add|play link-z-YouTube"); return; }
                    if (ch.Count >= MatchManager.RadioMaxQueue) { Err("Kolejka jest pełna."); return; }
                    if (sub == "play" || sub == "graj") LobbyTvVideo.Play(me, ch, link, start);
                    else ch.Request(me, RadioOp.Add, new FixedString128Bytes(link));
                    Out((sub == "play" || sub == "graj" ? "odtwarzam: " : "do kolejki: ") + link);
                    break;
                }
                case "next": case "dalej": ch.Request(me, RadioOp.Next, default); Out("następny film"); break;
                case "prev": case "wstecz": ch.Request(me, RadioOp.Prev, default); Out("poprzedni film"); break;
                case "stop": ch.Request(me, RadioOp.Clear, default); Out("telewizor wyłączony, kolejka pusta"); break;
                case "pause": case "pauza": ch.Request(me, RadioOp.Toggle, default); Out("pauza / wznowienie"); break;
                case "move": case "przenies":
                {
                    if (a.Length < 4 || !int.TryParse(a[2], out int from) || !int.TryParse(a[3], out int to) || from < 1 || to < 1 || from > ch.Count || to > ch.Count)
                    {
                        Err($"Użycie: tv move z na (numery 1..{ch.Count})");
                        return;
                    }
                    ch.Request(me, RadioOp.Move, new FixedString128Bytes($"{from - 1},{to - 1}"));
                    Out($"film {from} przeniesiony na miejsce {to}");
                    break;
                }
                case "remove": case "usun":
                {
                    if (a.Length < 3 || !int.TryParse(a[2], out int del) || del < 1 || del > ch.Count) { Err($"Użycie: tv remove nr (1..{ch.Count})"); return; }
                    ch.Request(me, RadioOp.Remove, Num(del));
                    Out($"film {del} usunięty z kolejki");
                    break;
                }
                case "jakosc": case "quality": case "q":
                {
                    string v = a.Length > 2 ? Plain(a[2]).TrimEnd('p') : "";
                    int q = v == "auto" ? 0 : int.TryParse(v, out int h) ? h : -1;
                    if (q != 0 && System.Array.IndexOf(new[] { 144, 240, 360, 480, 720, 1080 }, q) < 0) { Err("Użycie: tv jakosc auto|144|240|360|480|720|1080"); return; }
                    TvInfo.Quality = q;
                    Out(q == 0 ? "jakość: automatyczna" : $"jakość: {q}p (gdy film jej nie ma - najbliższa niższa)");
                    break;
                }
                default:
                {
                    var r = ch.State.Value;
                    Out($"Telewizor: {ch.Count} w kolejce, jakość u ciebie {(TvInfo.Quality == 0 ? "auto" : TvInfo.Quality + "p")}");
                    for (int i = 0; i < ch.Count; i++)
                    {
                        var m = TvInfo.Get(ch.At(i));
                        string title = m != null && !string.IsNullOrEmpty(m.Title) ? m.Title : ch.At(i);
                        string hs = m != null && m.Done && m.Heights.Length > 0 ? "  [" + string.Join("/", m.Heights) + "]" : "";
                        Out($"  {(i == r.Index ? ">" : " ")} {i + 1}. {title}{hs}");
                    }
                    break;
                }
            }
        }
    }
}
