using System;
using HideAndSeek.Game.MiniGames;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Rules tests of TYSIĄC at the card table (batchmode: -executeMethod HideAndSeek.Game.Editor.ThousandRulesTests.RunFromCommandLine):
    /// <see cref="ThousandRulesCheck"/> - fixed situations and many random 2-4 player matches. Logs "[ThousandTest]"; exit code 0 = all passed.
    /// </summary>
    public static class ThousandRulesTests
    {
        [MenuItem("HideAndSeek/Mini games/Run TYSIĄC rules tests")]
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
            int fail = ThousandRulesCheck.Run((name, ok, detail) =>
            {
                if (ok) pass++;
                Debug.Log($"[ThousandTest] {(ok ? "OK  " : "FAIL")} {name} {detail}");
            }, 1000);
            Debug.Log($"[ThousandTest] SUMMARY passed={pass} failed={fail}");
            return fail == 0;
        }
    }
}
