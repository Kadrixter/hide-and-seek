using System.Globalization;
using HideAndSeek.Game.Net;
using Unity.Collections;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Lobby TV panel, right column: the queue. Each row: number (a play mark on the current one), thumbnail, title,
    /// length; a click plays it (<see cref="RadioOp.Jump"/>), the X under the mouse removes it
    /// (<see cref="RadioOp.Remove"/>), dragging a row up / down moves it (<see cref="RadioOp.Move"/>: the other rows make
    /// room while it is held, the list scrolls at its edges). The mouse wheel scrolls.
    /// </summary>
    public partial class LobbyTvVideo
    {
        private float _scroll, _dragStartY, _dragGrab, _optUntil;
        private bool _scrollToCurrent, _scrollToEnd, _dragMoved;
        private int _dragRow = -1, _dragTo = -1, _optFrom = -1, _optTo = -1, _optCount;
        private GUIStyle _qTitle, _num;

        /// <summary>Queue index shown in list slot <paramref name="slot"/> when row <paramref name="from"/> is moved to <paramref name="to"/>.</summary>
        public static int Moved(int slot, int from, int to)
        {
            if (from < 0 || to < 0 || from == to) return slot;
            if (slot == to) return from;
            if (from < to) return slot >= from && slot < to ? slot + 1 : slot;
            return slot > to && slot <= from ? slot - 1 : slot;
        }

        private void QueueList(NetPlayer me, RadioChannel ch, Rect col, float s)
        {
            var ev = Event.current;
            var r = ch.State.Value;
            int n = ch.Count;
            int titleSize = Mathf.Max(8, Mathf.RoundToInt(19 * s));
            if (_qTitle == null || _qTitle.fontSize != titleSize)
            {
                _qTitle = RadioUi.Label(titleSize, RadioUi.Text, FontStyle.Bold);
                _num = RadioUi.Label(Mathf.Max(8, Mathf.RoundToInt(17 * s)), RadioUi.Dim, FontStyle.Bold, TextAnchor.MiddleCenter);
            }

            // ---- header: count and total length
            GUI.Label(new Rect(col.x, col.y, 300 * s, 34 * s), "Kolejka", _song);
            float total = 0f;
            int known = 0;
            for (int i = 0; i < n; i++)
            {
                var m = TvInfo.Get(ch.At(i));
                if (m != null && m.Duration > 0f) { total += m.Duration; known++; }
            }
            GUI.Label(new Rect(col.xMax - 260 * s, col.y, 260 * s, 34 * s), $"{n} / {MatchManager.RadioMaxQueue}" + (known > 0 ? $"   {RadioUi.Time(total)}" : ""), _tinyRight);

            var list = new Rect(col.x, col.y + 46 * s, col.width, col.height - 46 * s - 26 * s);
            GUI.Label(new Rect(col.x, list.yMax + 4 * s, col.width, 22 * s), "Klik - odtwórz, przeciągnij - zmień kolejność, X - usuń", _tiny);
            float rowH = 66 * s, content = n * rowH, maxScroll = Mathf.Max(0f, content - list.height);
            if (_scrollToCurrent && n > 0) { _scroll = Mathf.Max(0, r.Index - 1) * rowH; _scrollToCurrent = false; }
            if (_scrollToEnd && ev.type == EventType.Repaint) { _scroll = maxScroll + rowH; _scrollToEnd = false; }
            if (ev.type == EventType.ScrollWheel && list.Contains(ev.mousePosition)) { _scroll += ev.delta.y * 22f * s; ev.Use(); }
            _scroll = Mathf.Clamp(_scroll, 0f, maxScroll);

            if (n == 0)
            {
                _dragRow = -1;
                RadioUi.Fill(list, new Color(1f, 1f, 1f, 0.025f), 16 * s);
                _small.alignment = TextAnchor.MiddleCenter;
                GUI.Label(new Rect(list.x, list.center.y - 30 * s, list.width, 30 * s), "Kolejka jest pusta", _small);
                GUI.Label(new Rect(list.x, list.center.y, list.width, 26 * s), "Wklej link na dole i dodaj film.", _small);
                _small.alignment = TextAnchor.MiddleLeft;
                return;
            }
            if (_dragRow >= n) _dragRow = -1;

            GUI.BeginGroup(list);
            var my = ev.mousePosition; // list space
            bool inside = new Rect(0, 0, list.width, list.height).Contains(my);
            float sbw = maxScroll > 0f ? 10 * s : 0f, rw = list.width - sbw;
            int hoverRow = inside && _dragRow < 0 ? Mathf.FloorToInt((my.y + _scroll) / rowH) : -1;
            if (hoverRow >= n) hoverRow = -1;

            // ---- mouse: press, drag, release
            if (ev.type == EventType.MouseDown && ev.button == 0 && hoverRow >= 0)
            {
                float rowY = hoverRow * rowH - _scroll;
                var xr = new Rect(rw - 42 * s, rowY + (rowH - 6 * s) * 0.5f - 17 * s, 34 * s, 34 * s);
                if (xr.Contains(my)) ch.Request(me, RadioOp.Remove, new FixedString128Bytes(hoverRow.ToString(CultureInfo.InvariantCulture)));
                else
                {
                    _dragRow = _dragTo = hoverRow;
                    _dragStartY = my.y;
                    _dragGrab = my.y - rowY;
                    _dragMoved = false;
                }
                ev.Use();
            }
            else if (_dragRow >= 0 && ev.type == EventType.MouseDrag)
            {
                if (Mathf.Abs(my.y - _dragStartY) > 7 * s) _dragMoved = true;
                ev.Use();
            }
            else if (_dragRow >= 0 && ev.rawType == EventType.MouseUp)
            {
                if (!_dragMoved)
                {
                    if (_dragRow != r.Index) ch.Request(me, RadioOp.Jump, new FixedString128Bytes(_dragRow.ToString(CultureInfo.InvariantCulture)));
                }
                else if (_dragTo != _dragRow)
                {
                    ch.Request(me, RadioOp.Move, new FixedString128Bytes($"{_dragRow},{_dragTo}"));
                    // Shown in the new order at once, until the server's list arrives.
                    _optFrom = _dragRow;
                    _optTo = _dragTo;
                    _optCount = n;
                    _optUntil = Time.unscaledTime + 0.6f;
                }
                _dragRow = -1;
                ev.Use();
            }
            bool dragging = _dragRow >= 0 && _dragMoved;
            if (dragging)
            {
                _dragTo = Mathf.Clamp(Mathf.FloorToInt((my.y - _dragGrab + rowH * 0.5f + _scroll) / rowH), 0, n - 1);
                if (ev.type == EventType.Repaint)
                {
                    // Held at the top / bottom edge: the list scrolls.
                    float edge = 40 * s, v = my.y < edge ? -(edge - my.y) : my.y > list.height - edge ? my.y - (list.height - edge) : 0f;
                    _scroll = Mathf.Clamp(_scroll + v * 9f * Time.unscaledDeltaTime, 0f, maxScroll);
                }
            }
            if (Time.unscaledTime > _optUntil || _optCount != n) _optFrom = -1;
            int from = dragging ? _dragRow : _optFrom, to = dragging ? _dragTo : _optTo;
            int curSlot = -1;
            for (int k = 0; k < n && curSlot < 0; k++) if (Moved(k, from, to) == r.Index) curSlot = k;

            int first = Mathf.Max(0, Mathf.FloorToInt(_scroll / rowH)), last = Mathf.Min(n - 1, Mathf.CeilToInt((_scroll + list.height) / rowH));
            for (int slot = first; slot <= last; slot++)
            {
                if (dragging && slot == to) continue; // the gap the held row will drop into
                int i = Moved(slot, from, to);
                Row(ch, r, i, slot, curSlot, new Rect(0, slot * rowH - _scroll, rw, rowH - 6 * s), slot == hoverRow, false, s);
            }
            if (dragging)
            {
                float yy = Mathf.Clamp(my.y - _dragGrab, -rowH * 0.4f, list.height - rowH * 0.6f);
                Row(ch, r, _dragRow, to, curSlot, new Rect(6 * s, yy, rw - 6 * s, rowH - 6 * s), false, true, s);
            }
            if (sbw > 0f)
            {
                float vh = list.height * list.height / content, vy = (list.height - vh) * (_scroll / maxScroll);
                RadioUi.Fill(new Rect(list.width - 5 * s, vy, 4 * s, vh), new Color(1f, 1f, 1f, 0.18f), 2 * s);
            }
            GUI.EndGroup();
        }

        /// <summary>One queue row (<paramref name="i"/> = queue index, <paramref name="slot"/> = where it is shown).</summary>
        private void Row(RadioChannel ch, in RadioState r, int i, int slot, int curSlot, Rect row, bool hover, bool held, float s)
        {
            var ev = Event.current;
            bool cur = i == r.Index, past = curSlot >= 0 && slot < curSlot;
            if (held)
            {
                RadioUi.Fill(new Rect(row.x - 2 * s, row.y + 4 * s, row.width + 4 * s, row.height + 4 * s), new Color(0f, 0f, 0f, 0.45f), 14 * s);
                RadioUi.Fill(row, RadioUi.CardHover, 12 * s);
            }
            else if (cur) RadioUi.Fill(row, RadioUi.AccentDim, 12 * s);
            else if (hover) RadioUi.Fill(row, new Color(1f, 1f, 1f, 0.05f), 12 * s);
            if (cur) RadioUi.Fill(new Rect(row.x, row.y + 10 * s, 4 * s, row.height - 20 * s), RadioUi.Accent, 2 * s);

            var numR = new Rect(row.x + 6 * s, row.y, 38 * s, row.height);
            if (cur)
            {
                float iw = 20 * s;
                RadioUi.Draw(new Rect(numR.center.x - iw * 0.5f, numR.center.y - iw * 0.5f, iw, iw), RadioUi.Icon(r.Playing ? "play" : "pause"), RadioUi.Accent);
            }
            else
            {
                _num.normal.textColor = past ? new Color(1f, 1f, 1f, 0.35f) : RadioUi.Dim;
                GUI.Label(numR, (slot + 1).ToString(CultureInfo.InvariantCulture), _num);
            }

            string u = ch.At(i);
            var th = new Rect(numR.xMax + 6 * s, row.y + 6 * s, (row.height - 12 * s) * 16f / 9f, row.height - 12 * s);
            RadioUi.Fill(th, RadioUi.Card, 6 * s);
            var tex = RadioThumbs.Get(u);
            if (tex != null && ev.type == EventType.Repaint) GUI.DrawTextureWithTexCoords(th, tex, RadioThumbs.Crop);
            if (past && !cur) RadioUi.Draw(th, RadioUi.White, new Color(0.07f, 0.075f, 0.09f, 0.45f));

            float tx = th.xMax + 14 * s, tw = row.xMax - tx - (hover ? 48 * s : 12 * s);
            var meta = TvInfo.Get(u);
            string title = meta != null && !string.IsNullOrEmpty(meta.Title) ? meta.Title : meta != null && meta.Done ? u : "Wczytywanie tytułu...";
            _qTitle.normal.textColor = cur ? Color.white : past ? new Color(1f, 1f, 1f, 0.55f) : RadioUi.Text;
            GUI.Label(new Rect(tx, row.y + 6 * s, tw, 28 * s), RadioUi.Fit(title, _qTitle, tw), _qTitle);
            _qTitle.normal.textColor = RadioUi.Text;
            string second = meta != null && meta.Duration > 0f ? RadioUi.Time(meta.Duration) : "";
            if (cur) second += (second.Length > 0 ? "   " : "") + (r.Loading ? "wczytywanie" : r.Playing ? "teraz leci" : "pauza");
            _tiny.normal.textColor = cur ? RadioUi.Accent : RadioUi.Dim;
            GUI.Label(new Rect(tx, row.y + 32 * s, tw, 22 * s), second, _tiny);
            _tiny.normal.textColor = RadioUi.Dim;

            if (!hover || held) return;
            var x = new Rect(row.xMax - 42 * s, row.center.y - 17 * s, 34 * s, 34 * s);
            bool xh = x.Contains(ev.mousePosition);
            if (xh) RadioUi.Fill(x, new Color(1f, 1f, 1f, 0.08f), x.width * 0.5f);
            float cw = x.width * 0.5f;
            RadioUi.Draw(new Rect(x.center.x - cw * 0.5f, x.center.y - cw * 0.5f, cw, cw), RadioUi.Icon("close"), xh ? Color.white : RadioUi.Dim);
        }
    }
}
