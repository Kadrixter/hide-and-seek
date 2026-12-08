using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Keyboard focus of the console's input line. While the console is open the line owns the keyboard: every OnGUI pass
    /// checks it right after the field is drawn and takes the focus back when anything took it away (a command was run,
    /// a suggestion was taken, a click landed next to the field, the console was opened again), so the next key always
    /// lands in the line and nobody has to click it. Closed, the console gives the IMGUI focus back. Also the hooks the
    /// tests use (NetSession.ConsoleFocusTests.cs, DevConsoleScript).
    /// </summary>
    public sealed partial class DevConsole
    {
        private bool _caretEnd, _dropFocus;
        private int _fieldId;

        /// <summary>The input line had the keyboard focus in the last OnGUI pass that could tell (tests).</summary>
        public static bool InputFocused { get; private set; }
        /// <summary>How many times the focus had to be taken back since the start (tests / diagnostics).</summary>
        public static int FocusReturns { get; private set; }
        /// <summary>Text in the input line (tests).</summary>
        public static string InputText => _inst != null ? _inst._input : "";
        /// <summary>Lines run with Enter so far and the last of them (tests).</summary>
        public static int CommandCount { get; private set; }
        public static string LastCommand { get; private set; }
        /// <summary>Scroll offset of the output (tests).</summary>
        public static float ScrollY => _inst != null ? _inst._scroll.y : 0f;
        /// <summary>Screen rects (GUI pixels) of the output, the input line and the first suggestion row; the last one is empty without a list (tests).</summary>
        public static Rect OutputRect { get; private set; }
        public static Rect InputRect { get; private set; }
        public static Rect SuggestionRect { get; private set; }
        /// <summary>Tests: the next command throws (the console has to survive a failing command).</summary>
        public static bool TestThrowNext;

        /// <summary>The editor of the focused text field (only valid while the input line has the focus).</summary>
        private static TextEditor FieldEditor() => (TextEditor)GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl);

        /// <summary>
        /// Called in every pass right after the input field (IMGUI knows the field's name only from there on). Not in a
        /// pass whose event is already used: there the field cannot be told apart reliably, and the Layout pass that
        /// precedes every next event comes before any key anyway.
        /// </summary>
        private void KeepFocus(Event e)
        {
            if (e.type == EventType.Used) return;
            bool has = GUI.GetNameOfFocusedControl() == InputName;
            if (!has)
            {
                GUI.FocusControl(InputName);
                has = GUI.GetNameOfFocusedControl() == InputName;
                if (has)
                {
                    // Tell the field's editor now: on its own it notices the focus in the next pass and selects the
                    // whole line, so the next typed letter would replace everything that is in it.
                    FieldEditor().OnFocus();
                    _caretEnd = true;
                    FocusReturns++;
                }
            }
            if (has && _caretEnd)
            {
                // The line was changed from outside (suggestion, history) or got the focus back: caret at the end,
                // nothing selected.
                var te = FieldEditor();
                te.text = _input;
                te.MoveTextEnd();
                _caretEnd = false;
            }
            if (has) _fieldId = GUIUtility.keyboardControl;
            InputFocused = has;
        }

        /// <summary>First pass after closing: the keyboard focus must not stay on a field that is no longer drawn.</summary>
        private void DropFocus()
        {
            if (!_dropFocus) return;
            _dropFocus = false;
            if (_fieldId != 0 && GUIUtility.keyboardControl == _fieldId) GUIUtility.keyboardControl = 0;
        }

        /// <summary>Tests (-consolecmd "5:!type tv j|1"): opens the console with <paramref name="text"/> typed and Tab pressed <paramref name="tabs"/> times.</summary>
        public static void TestType(string text, int tabs)
        {
            if (_inst == null) return;
            if (!IsOpen) _inst.Open();
            _inst._input = text;
            _inst._caretEnd = true;
            for (int i = 0; i < tabs; i++) _inst.NextSuggestion(1);
            _inst.RefreshSuggestions();
            Debug.Log($"[ConsoleScript] typed '{text}' + {tabs} x Tab -> '{_inst._input}' ({_inst._sug.Count} options: {string.Join(" ", _inst._sug)})");
        }

        /// <summary>Tests: opens / closes the console the way the ` key does.</summary>
        public static void TestSetOpen(bool open)
        {
            if (_inst == null || open == IsOpen) return;
            if (open) _inst.Open();
            else _inst.Close();
        }
    }
}
