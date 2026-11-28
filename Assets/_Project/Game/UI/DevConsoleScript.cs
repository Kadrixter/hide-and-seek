using System.Collections;
using System.Globalization;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Test switch <c>-consolecmd "8:world tp garaz;40:world tp lobby"</c>: runs console commands on the host at the given
    /// seconds after the session is up (the lobby is loaded and the local player exists). Each run is logged as
    /// <c>[ConsoleScript]</c> together with the match phase.
    /// </summary>
    public sealed class DevConsoleScript : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-consolecmd");
            if (i < 0 || i + 1 >= args.Length) return;
            var go = new GameObject("DevConsoleScript");
            DontDestroyOnLoad(go);
            go.AddComponent<DevConsoleScript>().StartCoroutine(Run(args[i + 1]));
        }

        private static IEnumerator Run(string script)
        {
            while (MatchManager.Instance == null || NetPlayer.Local == null) yield return null;
            float t0 = Time.realtimeSinceStartup;
            foreach (string part in script.Split(';'))
            {
                int colon = part.IndexOf(':');
                if (colon <= 0) continue;
                float at = float.Parse(part.Substring(0, colon).Trim(), CultureInfo.InvariantCulture);
                string cmd = part.Substring(colon + 1).Trim();
                while (Time.realtimeSinceStartup - t0 < at) yield return null;
                var mm = MatchManager.Instance;
                Debug.Log($"[ConsoleScript] t={at:0} run '{cmd}' (phase {(mm != null ? mm.Phase.Value.ToString() : "-")}, roam {(mm != null && mm.FreeRoam.Value)})");
                if (cmd.StartsWith("!type "))
                {
                    // "!type text|2": the text in the console's input line, then Tab twice (suggestions test).
                    string t = cmd.Substring(6);
                    int bar = t.LastIndexOf('|');
                    DevConsole.TestType(bar >= 0 ? t.Substring(0, bar) : t, bar >= 0 && int.TryParse(t.Substring(bar + 1), out int tabs) ? tabs : 0);
                }
                else if (cmd.Length > 0) DevConsoleCommands.Execute(cmd);
            }
        }
    }
}
