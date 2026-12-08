using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HideAndSeek.Game.Net;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Commands of the debug console (<see cref="DevConsole"/>, host only). Player targets: @a / wszyscy (everybody),
    /// @s / ja (me), @p (the nearest other player), @r (a random other player), a nick (or its start, case ignored) or
    /// #id (NetworkObjectId). Items / spawning / world: DevConsoleCommands.Items.cs.
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static readonly string[] Names = { "help", "clear", "tp", "give", "spawn", "cam0", "world", "tv", "telefon", "list", "pos", "fps", "switchmodel", "grafika" };

        public static void Execute(string line)
        {
            var args = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string cmd = args[0].ToLowerInvariant().TrimStart('/');
            switch (cmd)
            {
                case "help": case "?": case "pomoc": Help(); break;
                case "clear": case "cls": DevConsole.Clear(); break;
                case "tp": case "teleport": Tp(args); break;
                case "give": case "daj": Give(args); break;
                case "spawn": case "postaw": Spawn(args); break;
                case "cam0": case "cam": case "freecam": Out(FreeCam.Toggle()); break;
                case "world": World(args); break;
                case "grafika": case "graphics": GraphicsCmd(args); break; // DevConsoleCommands.Graphics.cs
                case "tv": case "telewizor": Tv(args); break;
                case "telefon": case "phone": Phone(args); break;
                case "snieg": case "śnieg": case "snow": Snow(args); break;
                case "list": case "players": case "gracze": List(); break;
                case "pos": Pos(); break;
                case "fps": Fps(args); break;
                case "switchmodel": case "model": SwitchModel(args); break;
                default: Err($"Nie znam komendy '{cmd}'. Wpisz help."); break;
            }
        }

        private static void Help()
        {
            Out("<b>Komendy</b> (pod linią są podpowiedzi: Tab - następna, Shift+Tab - poprzednia, klik - wybierz; strzałki - historia):");
            Out("  <b>tp wszyscy</b> - wszyscy do mnie;  <b>tp [nick]</b> - ja do gracza");
            Out("  <b>tp [kto] [cel]</b> - np. tp wszyscy Kadrix, tp Ala Ola;  <b>tp [kto] x y z</b> (~ = obecna, ~2 = +2)");
            Out("  <b>give [przedmiot] [użycia] [kto]</b> - do ekwipunku, np. give apteczka 3, give pistolecik 5 Ala");
            Out("     użycia: ilość (apteczki, strzykawki, pręty, druty), strzały (pistolecik), paliwo s (piła), % (akumulator), naboje (glock)");
            Out("  <b>spawn [przedmiot/obiekt] [ilość]</b> - przed tobą: przedmioty (w rundzie), gokart / gokart2 (w lobby, na torze)");
            Out("  <b>cam0</b> - wolna kamera: latasz przez ściany i słyszysz tam, gdzie jest kamera; postać zostaje. cam0 - koniec");
            Out("  <b>grafika</b> - ustawienia grafiki;  <b>grafika niska|srednia|wysoka|ultra</b>;  <b>grafika [opcja] [wartość]</b>, np. grafika winieta 1, grafika cienie 2");
            Out("  <b>world tp [lobby/garaz/galeria/szkola] [@a]</b> - wszyscy do lobby albo na mapę (zwiedzanie bez rundy; garaz z dopiskiem <b>runda</b> startuje rundę)");
            Out("  <b>tv add|play link</b>, <b>tv next|prev|pause|stop</b>, <b>tv move z na</b>, <b>tv remove nr</b>, <b>tv jakosc auto|144..1080</b>, <b>tv list</b> - telewizor w lobby");
            Out("  <b>telefon dzwon|cisza|info</b> - telefon w lobby (nagrania: Resources/LobbyPhone)");
            Out("  <b>switchmodel [@a / kto] [0-4]</b> - wygląd postaci: 0 klocki, 1 Dres, 2 Robotnik, 3 Kurtka, 4 Klocek 2.0 (bez numeru: następny)");
            Out("  <b>list</b> - gracze;  <b>pos</b> - moja pozycja;  <b>fps [n]</b> - limit klatek;  <b>clear</b>");
            Out("Przedmioty: " + string.Join(", ", ItemNames()));
        }

        // ================================================================ tp

        private static void Tp(string[] a)
        {
            var me = NetPlayer.Local;
            if (me == null) { Err("Najpierw wejdź do gry."); return; }
            if (a.Length < 2) { Err("Użycie: tp wszyscy | tp [cel] | tp [kto] [cel] | tp [kto] x y z"); return; }

            if (a.Length == 4 && LooksLikeCoord(a[1]))
            {
                if (!Coords(a, 1, me.transform.position, out var at)) return;
                Move(new List<NetPlayer> { me }, at, me.transform.eulerAngles.y, false);
                return;
            }
            if (a.Length == 2)
            {
                if (IsAll(a[1]))
                {
                    var who = NetPlayer.All.Where(p => p != null && p.IsSpawned && p != me).ToList();
                    if (who.Count == 0) { Out("Nikogo poza tobą."); return; }
                    Move(who, me.transform.position, me.transform.eulerAngles.y, true);
                    return;
                }
                var dest = One(a[1], me);
                if (dest == null) return;
                if (dest == me) { Out("Już tu jesteś :p"); return; }
                Move(new List<NetPlayer> { me }, dest.transform.position, dest.transform.eulerAngles.y, false);
                return;
            }
            var targets = Many(a[1], me);
            if (targets == null) return;
            if (a.Length == 3)
            {
                var dest = One(a[2], me);
                if (dest == null) return;
                targets.Remove(dest);
                if (targets.Count == 0) { Out("Nie ma kogo przenieść."); return; }
                Move(targets, dest.transform.position, dest.transform.eulerAngles.y, true);
                return;
            }
            if (a.Length == 5)
            {
                if (!Coords(a, 2, targets[0].transform.position, out var at)) return;
                Move(targets, at, me.transform.eulerAngles.y, targets.Count > 1);
                return;
            }
            Err("Użycie: tp wszyscy | tp [cel] | tp [kto] [cel] | tp [kto] x y z");
        }

        /// <summary>Teleports through the owner (server -> owner RPC); a group is spread on a small ring round the spot.</summary>
        private static void Move(List<NetPlayer> who, Vector3 at, float yaw, bool ring)
        {
            for (int i = 0; i < who.Count; i++)
            {
                Vector3 pos = at;
                if (ring)
                {
                    float ang = (i / (float)Mathf.Max(1, who.Count)) * Mathf.PI * 2f;
                    float r = who.Count == 1 ? 1.1f : 1.2f + 0.08f * who.Count;
                    pos += new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * r;
                }
                var p = who[i];
                if (p.IsOwner) p.TeleportLocal(pos, yaw);
                else p.TeleportRpc(pos, yaw);
            }
            Out($"Przeniesiono: {string.Join(", ", who.Select(p => p.Nick))} -> ({at.x:0.0}, {at.y:0.0}, {at.z:0.0})");
        }

        // ================================================================ list / pos / fps

        private static void List()
        {
            if (NetPlayer.All.Count == 0) { Out("Brak graczy (nie jesteś w grze)."); return; }
            var mm = MatchManager.Instance;
            Out($"Gracze: {NetPlayer.All.Count}{(mm != null ? $", faza {mm.Phase.Value}" : "")}");
            foreach (var p in NetPlayer.All)
            {
                if (p == null) continue;
                bool host = p.OwnerClientId == NetworkManager.ServerClientId;
                Vector3 q = p.transform.position;
                Out($"  #{p.NetworkObjectId}  <b>{p.Nick}</b>{(p.IsOwner ? " (ty)" : "")}  {p.Role.Value} / {p.Life.Value}  " +
                    $"{(host ? "host" : p.PingMs.Value + " ms")}  ({q.x:0.0}, {q.y:0.0}, {q.z:0.0})");
            }
        }

        private static void Pos()
        {
            var me = NetPlayer.Local;
            if (me == null) { Err("Najpierw wejdź do gry."); return; }
            Vector3 q = FreeCam.Active ? FreeCam.Position : me.transform.position;
            Out($"Pozycja{(FreeCam.Active ? " kamery" : "")}: {q.x:0.00} {q.y:0.00} {q.z:0.00}, obrót {me.transform.eulerAngles.y:0}°");
        }

        private static void Fps(string[] a)
        {
            if (a.Length < 2 || !int.TryParse(a[1], out int n) || n < 0) { Out($"Limit: {(Application.targetFrameRate <= 0 ? "brak" : Application.targetFrameRate.ToString())}. Użycie: fps [n]"); return; }
            if (n > 0) QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = n == 0 ? -1 : Mathf.Max(10, n);
            Out(n == 0 ? "Bez limitu klatek." : $"Limit klatek: {Application.targetFrameRate}.");
        }

        // ================================================================ targets

        private static bool IsAll(string s) => s == "@a" || s == "@e" || s.ToLowerInvariant() == "wszyscy" || s.ToLowerInvariant() == "all";

        private static List<NetPlayer> Many(string sel, NetPlayer me)
        {
            if (IsAll(sel)) return NetPlayer.All.Where(p => p != null && p.IsSpawned).ToList();
            var one = One(sel, me);
            return one != null ? new List<NetPlayer> { one } : null;
        }

        private static NetPlayer One(string sel, NetPlayer me)
        {
            var all = NetPlayer.All.Where(p => p != null && p.IsSpawned).ToList();
            var others = all.Where(p => p != me).ToList();
            string low = sel.ToLowerInvariant();
            if (low == "@s" || low == "ja") return me;
            if (low == "@p" || low == "@r")
            {
                if (others.Count == 0) { Err("Nikogo poza tobą."); return null; }
                return low == "@p" ? others.OrderBy(p => (p.transform.position - me.transform.position).sqrMagnitude).First() : others[Random.Range(0, others.Count)];
            }
            if (IsAll(sel)) { Err("Tu potrzebny jeden gracz (nie wszyscy)."); return null; }
            if (sel.StartsWith("#") && ulong.TryParse(sel.Substring(1), out ulong id))
            {
                var byId = all.FirstOrDefault(p => p.NetworkObjectId == id);
                if (byId == null) Err($"Nie ma gracza #{id}.");
                return byId;
            }
            var exact = all.FirstOrDefault(p => string.Equals(p.Nick, sel, System.StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact;
            var starts = all.Where(p => p.Nick.StartsWith(sel, System.StringComparison.OrdinalIgnoreCase)).ToList();
            if (starts.Count == 1) return starts[0];
            if (starts.Count > 1) { Err($"Pasuje kilku: {string.Join(", ", starts.Select(p => p.Nick))}."); return null; }
            var contains = all.Where(p => p.Nick.IndexOf(sel, System.StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            if (contains.Count == 1) return contains[0];
            Err($"Nie ma gracza '{sel}'. Wpisz list.");
            return null;
        }

        private static bool LooksLikeCoord(string s) => s.StartsWith("~") || float.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _);

        private static bool Coords(string[] a, int from, Vector3 cur, out Vector3 v)
        {
            v = cur;
            for (int i = 0; i < 3; i++)
            {
                string s = a[from + i].Replace(',', '.');
                float val;
                if (s.StartsWith("~"))
                {
                    string rest = s.Substring(1);
                    if (rest.Length > 0 && !float.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) { Err($"Zła współrzędna '{a[from + i]}'."); return false; }
                    val = cur[i] + (rest.Length == 0 ? 0f : float.Parse(rest, NumberStyles.Float, CultureInfo.InvariantCulture));
                }
                else if (!float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out val))
                {
                    Err($"Zła współrzędna '{a[from + i]}'.");
                    return false;
                }
                v[i] = val;
            }
            return true;
        }

        private static void Out(string s) => DevConsole.Print(s);
        private static void Err(string s) => DevConsole.Print("<color=#ff7a70>" + s + "</color>");
    }
}
