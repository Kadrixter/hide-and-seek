using System;
using HideAndSeek.Game.MiniGames;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Rules tests of PAN at the card table (batchmode: -executeMethod HideAndSeek.Game.Editor.PanRulesTests.RunFromCommandLine):
    /// <see cref="PanRulesCheck"/> - fixed situations and many random 2-6 player games. Logs "[PanTest]"; exit code 0 = all passed.
    /// </summary>
    public static class PanRulesTests
    {
        [MenuItem("HideAndSeek/Mini games/Run PAN rules tests")]
        public static void RunMenu() => Run();

        public static void RunFromCommandLine()
        {
            bool ok = false;
            try { ok = Run(); }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Run()
        {
            int pass = 0;
            int fail = PanRulesCheck.Run((name, ok, detail) =>
            {
                if (ok) pass++;
                Debug.Log($"[PanTest] {(ok ? "OK  " : "FAIL")} {name} {detail}");
            }, 20000);
            Debug.Log($"[PanTest] SUMMARY passed={pass} failed={fail}");
            return fail == 0;
        }
    }
}
