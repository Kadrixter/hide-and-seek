using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// The suggestion list under the console's input line (<see cref="DevConsoleCommands.Suggest"/>): Tab / Shift+Tab walk
    /// through it, a click takes one. A taken option replaces the word being typed and the caret goes to the end of the
    /// line (DevConsole.Focus.cs).
    /// </summary>
    public sealed partial class DevConsole
    {
        // Suggestions for the word being typed: the list belongs to the line it was made for (_sugFor); while Tab walks
        // through it the line changes but the list stays.
        private List<string> _sug = new();
        private string _sugFor, _sugHead = "", _sugHint;
        private int _sugAt = -1;
        private const int SugRows = 10;

        /// <summary>Tab / Shift+Tab: the next / previous option replaces the word being typed (the only one also gets a space).</summary>
        private void NextSuggestion(int dir)
        {
            RefreshSuggestions();
            if (_sug.Count == 0) return;
            if (_sug.Count == 1) { Take(0, true); return; }
            _sugAt = _sugAt < 0 ? (dir > 0 ? 0 : _sug.Count - 1) : (_sugAt + dir + _sug.Count) % _sug.Count;
            Take(_sugAt, false);
        }

        private void Take(int i, bool done)
        {
            _input = _sugHead + _sug[i] + (done ? " " : "");
            if (!done) _sugFor = _input; // keep walking the same list
            _caretEnd = true;
        }

        private void RefreshSuggestions()
        {
            if (_input == _sugFor) return;
            _sugFor = _input;
            _sugAt = -1;
            try { _sug = DevConsoleCommands.Suggest(_input, out _sugHead, out _sugHint); }
            catch (System.Exception) { _sug = new List<string>(); _sugHint = null; }
        }

        /// <summary>The list under the input line, starting under the word it belongs to; a grey hint when anything may be typed.</summary>
        private void Suggestions(float pad, float h, float lineH, float s)
        {
            RefreshSuggestions();
            SuggestionRect = default;
            bool hintOnly = _sug.Count == 0;
            if (hintOnly && string.IsNullOrEmpty(_sugHint)) return;
            float rowH = 26f * s, x = pad + _field.padding.left + (_sugHead.Length > 0 ? _text.CalcSize(new GUIContent(_sugHead.Replace(' ', '_'))).x : 0f);
            int rows = hintOnly ? 1 : Mathf.Min(SugRows, _sug.Count);
            int first = hintOnly ? 0 : Mathf.Clamp(_sugAt - SugRows / 2, 0, _sug.Count - rows);
            float w = 0f;
            _text.richText = false;
            if (hintOnly) w = _text.CalcSize(new GUIContent(_sugHint)).x;
            else for (int i = first; i < first + rows; i++) w = Mathf.Max(w, _text.CalcSize(new GUIContent(_sug[i])).x);
            bool more = !hintOnly && _sug.Count > rows;
            w += 24f * s;
            x = Mathf.Min(x, Screen.width - w - pad);
            var box = new Rect(x, h + 2f, w, rows * rowH + (more ? rowH * 0.8f : 0f) + 8f * s);
            GUI.color = new Color(0.03f, 0.035f, 0.045f, 0.94f);
            GUI.DrawTexture(box, _bg);
            GUI.color = Color.white;
            var keep = _text.normal.textColor;
            _text.wordWrap = false;
            if (hintOnly)
            {
                _text.normal.textColor = new Color(0.6f, 0.63f, 0.68f);
                GUI.Label(new Rect(x + 10f * s, h + 2f + 4f * s, w, rowH), _sugHint, _text);
            }
            else
            {
                for (int i = first; i < first + rows; i++)
                {
                    var row = new Rect(x, h + 2f + 4f * s + (i - first) * rowH, w, rowH);
                    if (i == first) SuggestionRect = row;
                    bool sel = i == _sugAt, hover = row.Contains(Event.current.mousePosition);
                    if (sel || hover)
                    {
                        GUI.color = new Color(0.3f, 0.75f, 1f, sel ? 0.28f : 0.14f);
                        GUI.DrawTexture(row, _bg);
                        GUI.color = Color.white;
                    }
                    _text.normal.textColor = sel ? new Color(1f, 0.92f, 0.35f) : new Color(0.85f, 0.88f, 0.92f);
                    GUI.Label(new Rect(row.x + 10f * s, row.y, w, rowH), _sug[i], _text);
                    if (GUI.Button(row, GUIContent.none, GUIStyle.none)) { Take(i, true); break; }
                }
                if (more)
                {
                    _text.normal.textColor = new Color(0.6f, 0.63f, 0.68f);
                    GUI.Label(new Rect(x + 10f * s, h + 2f + 4f * s + rows * rowH, w, rowH * 0.8f), $"{(_sugAt < 0 ? 0 : _sugAt + 1)} / {_sug.Count}", _text);
                }
            }
            _text.normal.textColor = keep;
            _text.wordWrap = true;
            _text.richText = true;
        }
    }
}
