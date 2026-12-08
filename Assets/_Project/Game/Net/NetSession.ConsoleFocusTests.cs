using System;
using System.Collections;
using System.Runtime.InteropServices;
using System.Text;
using HideAndSeek.Game.UI;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testconsolefocus (host, alone in the lobby): the debug console keeps the keyboard. Everything is typed with real
    /// window messages (WM_CHAR, WM_KEYDOWN, mouse buttons, wheel) posted to the game's OWN window (found by its process
    /// id), so the keys arrive as the same IMGUI events as a player's typing and Enter goes through DevConsole.OnGUI -
    /// also while the window is in the background; nothing global is sent. After every command the input line has to
    /// hold the focus for 10 frames and take the text typed next; the same after a suggestion (Tab, click), the history
    /// arrows, a click on the output, a click / selection in the line, the wheel (only the command after it is judged) and closing + opening again. Closed,
    /// the console takes no keys and leaves no IMGUI focus behind. Not covered: the ` key itself (it is read through the
    /// Input System, which ignores a background window; the test opens / closes through the same Open / Close).
    /// Log: [ConsoleFocus] PASS / FAIL ..., the last line is "[ConsoleFocus] done".
    /// </summary>
    public partial class NetSession
    {
        private const int VkTab = 0x09, VkReturn = 0x0D, VkUp = 0x26, VkDown = 0x28;

        private delegate bool CfEnumProc(IntPtr hwnd, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "EnumWindows")] private static extern bool CfEnumWindows(CfEnumProc cb, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] private static extern uint CfWindowPid(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", EntryPoint = "GetClassNameW", CharSet = CharSet.Unicode)] private static extern int CfClassName(IntPtr hwnd, StringBuilder name, int max);
        [DllImport("user32.dll", EntryPoint = "IsWindowVisible")] private static extern bool CfVisible(IntPtr hwnd);
        [DllImport("user32.dll", EntryPoint = "PostMessageW")] private static extern bool CfPostMessage(IntPtr hwnd, uint msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "ClientToScreen")] private static extern bool CfClientToScreen(IntPtr hwnd, ref Vector2Int p);
        [DllImport("kernel32.dll", EntryPoint = "GetCurrentProcessId")] private static extern uint CfProcessId();

        private static IntPtr _cfWindow;
        private int _cfPass, _cfFail;

        /// <summary>Reads the IMGUI keyboard control from an OnGUI of its own (it can only be read there).</summary>
        private sealed class ConsoleFocusProbe : MonoBehaviour
        {
            public static int KeyboardControl;
            private void OnGUI() => KeyboardControl = GUIUtility.keyboardControl;
        }

        [AOT.MonoPInvokeCallback(typeof(CfEnumProc))]
        private static bool CfEnum(IntPtr hwnd, IntPtr l)
        {
            CfWindowPid(hwnd, out uint pid);
            if (pid != CfProcessId() || !CfVisible(hwnd)) return true;
            var name = new StringBuilder(64);
            CfClassName(hwnd, name, 64);
            if (name.ToString() != "UnityWndClass") return true;
            _cfWindow = hwnd; // the game window of THIS process, never another copy of the game
            return false;
        }

        private static void CfPost(uint msg, long w, long l) => CfPostMessage(_cfWindow, msg, (IntPtr)w, (IntPtr)l);
        private static long CfXy(Vector2 p) => ((long)Mathf.RoundToInt(p.y) << 16) | ((long)Mathf.RoundToInt(p.x) & 0xFFFF);

        private static void CfChars(string text)
        {
            foreach (char c in text) CfPost(0x0102, c, 1); // WM_CHAR
        }

        private static void CfKey(int vk, int scan, bool extended = false)
        {
            long l = 1 | ((long)scan << 16) | (extended ? 1L << 24 : 0L);
            CfPost(0x0100, vk, l);               // WM_KEYDOWN (the game's message loop adds the WM_CHAR of Enter / Tab)
            CfPost(0x0101, vk, l | 0xC0000000L); // WM_KEYUP
        }

        /// <summary>Left button pressed at <paramref name="from"/>, dragged to <paramref name="to"/> and released (GUI pixels = client pixels).</summary>
        private static void CfDrag(Vector2 from, Vector2 to)
        {
            CfPost(0x0200, 0, CfXy(from)); // WM_MOUSEMOVE
            CfPost(0x0201, 1, CfXy(from)); // WM_LBUTTONDOWN
            if (to != from)
                for (int i = 1; i <= 4; i++) CfPost(0x0200, 1, CfXy(Vector2.Lerp(from, to, i / 4f)));
            CfPost(0x0202, 0, CfXy(to));   // WM_LBUTTONUP
        }

        private static void CfWheel(Vector2 at, int delta)
        {
            CfPost(0x0200, 0, CfXy(at));
            var screen = new Vector2Int(Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.y));
            CfClientToScreen(_cfWindow, ref screen);
            CfPost(0x020A, (long)delta << 16, ((long)screen.y << 16) | ((long)screen.x & 0xFFFF)); // WM_MOUSEWHEEL (screen pixels)
        }

        private static IEnumerator CfFrames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private void CfCheck(bool ok, string what)
        {
            if (ok) _cfPass++;
            else _cfFail++;
            Debug.Log($"[ConsoleFocus] {(ok ? "PASS" : "FAIL")} {what}");
            if (!ok && DevConsole.IsOpen && DevConsole.InputText != "") DevConsole.TestType("", 0); // leftovers must not spoil the next step
        }

        /// <summary>Types a line and runs it with Enter: the text has to land in the field, then <see cref="CfEnter"/>.</summary>
        private IEnumerator CfCommand(string cmd, string label)
        {
            CfChars(cmd);
            yield return CfFrames(6);
            string typed = DevConsole.InputText;
            yield return CfEnter(cmd, $"{label}: typed text in the field '{typed}'", typed == cmd);
        }

        /// <summary>Enter: the line has to be run, the field stays focused for 10 frames and is empty again.</summary>
        private IEnumerator CfEnter(string expect, string what, bool okSoFar = true)
        {
            int ran = DevConsole.CommandCount;
            CfKey(VkReturn, 0x1C);
            yield return CfFrames(6);
            bool run = DevConsole.CommandCount == ran + 1 && DevConsole.LastCommand == expect;
            bool held = true;
            for (int i = 0; i < 10; i++)
            {
                yield return null;
                held &= DevConsole.InputFocused;
            }
            CfCheck(okSoFar && run && held && DevConsole.InputText == "", $"{what}; Enter ran '{expect}': {run}, focus for 10 frames after it: {held}, line empty: {DevConsole.InputText == ""}");
        }

        private IEnumerator ConsoleFocusTest()
        {
            yield return WaitLobby();
            yield return new WaitForSeconds(1.5f);
            CfEnumWindows(CfEnum, IntPtr.Zero);
            bool focusedAtStart = Application.isFocused;
            Debug.Log($"[ConsoleFocus] start: own window {(_cfWindow != IntPtr.Zero ? "found" : "MISSING")}, {Screen.width}x{Screen.height}, game window focused: {focusedAtStart}");
            if (_cfWindow == IntPtr.Zero)
            {
                CfCheck(false, "own game window found");
                Debug.Log("[ConsoleFocus] done");
                yield break;
            }
            var probe = new GameObject("ConsoleFocusProbe");
            DontDestroyOnLoad(probe);
            probe.AddComponent<ConsoleFocusProbe>();

            // 1. Opening gives the line the keyboard.
            DevConsole.TestSetOpen(true);
            yield return CfFrames(5);
            CfCheck(DevConsole.IsOpen && DevConsole.InputFocused, "opened: the input line has the focus");

            // 2. Commands of different kinds, an unknown one and one that throws.
            foreach (string cmd in new[] { "help", "list", "pos", "telefon info", "fps 60", "switchmodel", "switchmodel 0", "cam0", "cam0", "niematakiej" })
                yield return CfCommand(cmd, $"command '{cmd}'");
            DevConsole.TestThrowNext = true;
            yield return CfCommand("pos", "command that throws");

            // 3. Tab, one option: the word is completed and the next letter goes to the end of the line.
            CfChars("he");
            yield return CfFrames(6);
            CfKey(VkTab, 0x0F);
            yield return CfFrames(6);
            string tab = DevConsole.InputText;
            CfChars("x");
            yield return CfFrames(6);
            yield return CfEnter("help x", $"Tab, one option: 'he' -> '{tab}', then 'x' -> '{DevConsole.InputText}'", tab == "help " && DevConsole.InputText == "help x");

            // 4. Tab through several options (tp, tv, telefon).
            CfChars("t");
            yield return CfFrames(6);
            CfKey(VkTab, 0x0F);
            yield return CfFrames(6);
            string tab1 = DevConsole.InputText;
            CfKey(VkTab, 0x0F);
            yield return CfFrames(6);
            string tab2 = DevConsole.InputText;
            CfChars(" list");
            yield return CfFrames(6);
            yield return CfEnter("tv list", $"Tab twice: 't' -> '{tab1}' -> '{tab2}', then ' list' -> '{DevConsole.InputText}'", tab1 == "tp" && tab2 == "tv" && DevConsole.InputText == "tv list");

            // 5. History: Up brings the last line (typing continues at its end), Down empties the line.
            CfKey(VkUp, 0x48, true);
            yield return CfFrames(6);
            string up = DevConsole.InputText;
            CfChars("!");
            yield return CfFrames(6);
            string upTyped = DevConsole.InputText;
            CfKey(VkDown, 0x50, true);
            yield return CfFrames(6);
            CfCheck(up == "tv list" && upTyped == "tv list!" && DevConsole.InputText == "" && DevConsole.InputFocused,
                $"history: Up -> '{up}', then '!' -> '{upTyped}', Down -> '{DevConsole.InputText}', focus: {DevConsole.InputFocused}");
            yield return CfCommand("pos", "command after the history arrows");

            // 6. A click on a suggestion takes it; typing goes on without a click in the line.
            CfChars("he");
            yield return CfFrames(6);
            Rect row = DevConsole.SuggestionRect;
            CfDrag(row.center, row.center);
            yield return CfFrames(8);
            string clicked = DevConsole.InputText;
            bool clickFocus = DevConsole.InputFocused;
            CfChars("y");
            yield return CfFrames(6);
            yield return CfEnter("help y", $"click on a suggestion (row {row.width:0}x{row.height:0}): 'he' -> '{clicked}', focus: {clickFocus}, then 'y' -> '{DevConsole.InputText}'",
                row.width > 0f && clicked == "help " && clickFocus && DevConsole.InputText == "help y");

            // 7. A click on the output: IMGUI drops the keyboard focus, the console takes it back.
            CfChars("po");
            yield return CfFrames(6);
            int returns = DevConsole.FocusReturns;
            CfDrag(DevConsole.OutputRect.center, DevConsole.OutputRect.center);
            yield return CfFrames(8);
            bool outFocus = DevConsole.InputFocused;
            CfChars("s");
            yield return CfFrames(6);
            yield return CfEnter("pos", $"click on the output: focus after it: {outFocus} (taken back {DevConsole.FocusReturns - returns} time(s)), 'po' + 's' -> '{DevConsole.InputText}'",
                outFocus && DevConsole.InputText == "pos");

            // 8. The mouse still works inside the line: a click puts the caret there, a drag selects.
            Rect line = DevConsole.InputRect;
            CfChars("os");
            yield return CfFrames(6);
            CfDrag(new Vector2(line.x + 2f, line.center.y), new Vector2(line.x + 2f, line.center.y));
            yield return CfFrames(8);
            CfChars("p");
            yield return CfFrames(6);
            yield return CfEnter("pos", $"click at the start of the line: 'os' + 'p' -> '{DevConsole.InputText}'", DevConsole.InputText == "pos");
            CfChars("abcdef");
            yield return CfFrames(6);
            CfDrag(new Vector2(line.x + 2f, line.center.y), new Vector2(line.x + line.width * 0.5f, line.center.y));
            yield return CfFrames(8);
            CfChars("pos");
            yield return CfFrames(6);
            yield return CfEnter("pos", $"mouse selection in the line: 'abcdef' selected and replaced by 'pos' -> '{DevConsole.InputText}'", DevConsole.InputText == "pos");

            // 9. The wheel scrolls the output; the line keeps the focus.
            float scroll0 = DevConsole.ScrollY;
            CfWheel(DevConsole.OutputRect.center, 360);
            yield return CfFrames(8);
            float scroll1 = DevConsole.ScrollY;
            yield return CfCommand("list", $"wheel over the output: scroll {scroll0:0} -> {scroll1:0} (moved: {scroll1 < scroll0 - 1f}), command after it");
            // Info only: a posted WM_MOUSEWHEEL does not reach IMGUI as a ScrollWheel event in this harness (the build
            // before the fix behaves the same), so the scrolling itself cannot be judged here.
            Debug.Log($"[ConsoleFocus] INFO wheel over the output: scroll {scroll0:0} -> {scroll1:0} (posted wheel messages are not seen by IMGUI here)");

            // 10. Closed: no IMGUI focus left, no keys taken. Open again: the focus is back.
            int kbOpen = ConsoleFocusProbe.KeyboardControl;
            DevConsole.TestSetOpen(false);
            yield return CfFrames(5);
            int kbClosed = ConsoleFocusProbe.KeyboardControl;
            int ran = DevConsole.CommandCount;
            CfChars("pos");
            CfKey(VkReturn, 0x1C);
            yield return CfFrames(8);
            CfCheck(!DevConsole.IsOpen && kbOpen != 0 && kbClosed == 0 && !DevConsole.InputFocused, $"closed: no IMGUI keyboard focus left (keyboardControl {kbOpen} -> {kbClosed})");
            CfCheck(DevConsole.CommandCount == ran && DevConsole.InputText == "" && ConsoleFocusProbe.KeyboardControl == 0, "closed: typed keys and Enter are not taken");
            DevConsole.TestSetOpen(true);
            yield return CfFrames(5);
            CfCheck(DevConsole.InputFocused && DevConsole.InputText == "", $"opened again: focus {DevConsole.InputFocused}, line '{DevConsole.InputText}'");
            yield return CfCommand("pos", "command after opening again");
            DevConsole.TestSetOpen(false);
            DevConsole.TestSetOpen(true); // closed and opened within one frame
            yield return CfFrames(5);
            yield return CfCommand("list", "command after closing and opening within one frame");

            DevConsole.TestSetOpen(false);
            yield return CfFrames(5);
            Destroy(probe);
            Debug.Log($"[ConsoleFocus] result: {_cfPass} PASS, {_cfFail} FAIL; focus taken back {DevConsole.FocusReturns} time(s); game window focused: {focusedAtStart} at the start, {Application.isFocused} at the end");
            Debug.Log("[ConsoleFocus] done");
        }
    }
}
