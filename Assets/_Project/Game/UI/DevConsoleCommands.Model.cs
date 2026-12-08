using System.Collections.Generic;
using System.Linq;
using HideAndSeek.Characters;
using HideAndSeek.Game.Net;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// switchmodel [@a / kto] [0-4 / nazwa] - the player model (<see cref="CharacterModels"/>, NetPlayer.Model.cs):
    /// without a number it steps to the next one (klocki -> Dres -> Robotnik -> Kurtka -> Klocek -> klocki).
    /// </summary>
    public static partial class DevConsoleCommands
    {
        private static IEnumerable<string> ModelArgs()
        {
            for (int i = 0; i < CharacterModels.Count; i++) yield return i.ToString();
            foreach (var n in CharacterModels.Names) yield return n.ToLowerInvariant();
        }

        private static bool TryModel(string s, out int v)
        {
            if (int.TryParse(s, out v)) return v >= 0 && v < CharacterModels.Count;
            string p = Plain(s);
            for (int i = 0; i < CharacterModels.Names.Length; i++)
                if (Plain(CharacterModels.Names[i]) == p) { v = i; return true; }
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
            if (want.HasValue && !CharacterModels.Available(want.Value)) { Err("Brak danych modelu (Resources/LowPolyHuman)."); return; }
            // No number: one player steps to his next model; a group all take the one after the host's.
            int groupNext = me.ModelVar.Value + 1;
            foreach (var p in who)
            {
                int next = want ?? (who.Count > 1 ? groupNext : p.ModelVar.Value + 1);
                // Stepping skips models whose data is missing.
                for (int k = 0; k < CharacterModels.Count && !want.HasValue && !CharacterModels.Available(((next % CharacterModels.Count) + CharacterModels.Count) % CharacterModels.Count); k++) next++;
                p.ServerSetModel(next);
            }
            Out(string.Join(", ", who.Select(p => $"{p.Nick}: {CharacterModels.Names[p.ModelVar.Value]}")));
        }
    }
}
