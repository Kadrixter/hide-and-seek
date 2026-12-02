using System.Collections.Generic;
using System.Linq;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// switchmodel [@a / kto] [0-3 / nazwa] - the look of the player model (preliminary low poly human, NetPlayer.Model.cs):
    /// without a number it steps to the next look (klocki -> Dres -> Robotnik -> Kurtka -> klocki).
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static IEnumerable<string> ModelArgs()
        {
            for (int i = 0; i <= LowPolyHumanData.VariantCount; i++) yield return i.ToString();
            foreach (var n in LowPolyHumanData.Names) yield return n.ToLowerInvariant();
        }

        private static bool TryModel(string s, out int v)
        {
            if (int.TryParse(s, out v)) return v >= 0 && v <= LowPolyHumanData.VariantCount;
            string p = Plain(s);
            for (int i = 0; i < LowPolyHumanData.Names.Length; i++)
                if (Plain(LowPolyHumanData.Names[i]) == p) { v = i; return true; }
            return false;
        }

        private static void SwitchModel(string[] a)
        {
            if (!Server(out _, out var me)) return;
            List<NetPlayer> who = new List<NetPlayer> { me };
            int? want = null;
            for (int i = 1; i < a.Length; i++)
            {
                if (TryModel(a[i], out int v)) { want = v; continue; }
                var list = Many(a[i], me);
                if (list == null) return;
                who = list;
            }
            if (!LowPolyHumanData.Available) { Err("Brak danych modelu (Resources/LowPolyHuman)."); return; }
            // No number: one player steps to his next look; a group all take the look after the host's one.
            int groupNext = me.ModelVar.Value + 1;
            foreach (var p in who)
                p.ServerSetModel(want ?? (who.Count > 1 ? groupNext : p.ModelVar.Value + 1));
            Out(string.Join(", ", who.Select(p => $"{p.Nick}: {LowPolyHumanData.Names[p.ModelVar.Value]}")));
        }
    }
}
