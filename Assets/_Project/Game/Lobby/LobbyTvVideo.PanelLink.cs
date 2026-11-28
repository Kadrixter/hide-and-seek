using System.Globalization;
using HideAndSeek.Game.Net;
using Unity.Collections;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Lobby TV panel, bottom left: the player's own picture quality (chips; only the heights the current video really
    /// offers can be picked, <see cref="TvInfo"/>) and the link row (paste a YouTube link: "Do kolejki" / Enter adds it
    /// to the end of the queue, "Odtwórz teraz" plays it at once and keeps the rest of the queue).
    /// </summary>
    public partial class LobbyTvVideo
    {
        private static readonly int[] QualitySteps = { 0, 144, 240, 360, 480, 720, 1080 };

        private void QualityRow(string url, Rect r, float s)
        {
            var meta = url != null ? TvInfo.Get(url) : null;
            int[] offered = meta != null && meta.Done ? meta.Heights : null;
            int wish = TvInfo.Quality;
            GUI.Label(new Rect(r.x, r.y, 220 * s, 28 * s), "Jakość u ciebie", _small);

            // ---- what this video has / what plays
            string info;
            Color ic = RadioUi.Dim;
            if (url == null) info = "Zapamiętana dla następnych filmów. Każdy gracz wybiera swoją.";
            else if (offered == null) info = "Sprawdzam, jakie jakości ma ten film...";
            else if (offered.Length == 0) info = "Nie udało się sprawdzić jakości tego filmu.";
            else
            {
                int got = wish == 0 ? 0 : TvInfo.HeightFor(url);
                int plays = PlayingHeight;
                info = $"Ten film: {offered[0]}p - {offered[offered.Length - 1]}p";
                if (wish != 0 && got > 0 && got != wish) { info = $"Ten film nie ma {wish}p - leci {got}p"; ic = RadioUi.Warn; }
                else if (plays > 0) info += $"   teraz: {plays}p";
            }
            _tinyRight.normal.textColor = ic;
            GUI.Label(new Rect(r.x + 220 * s, r.y, r.width - 220 * s, 28 * s), info, _tinyRight);
            _tinyRight.normal.textColor = RadioUi.Dim;

            // ---- chips
            float gap = 10 * s, cw = (r.width - gap * (QualitySteps.Length - 1)) / QualitySteps.Length, cy = r.y + 36 * s, chipH = 44 * s;
            for (int i = 0; i < QualitySteps.Length; i++)
            {
                int q = QualitySteps[i];
                bool has = q == 0 || offered == null || offered.Length == 0 || System.Array.IndexOf(offered, q) >= 0;
                bool on = q == wish;
                var cr = new Rect(r.x + i * (cw + gap), cy, cw, chipH);
                bool hover = has && cr.Contains(Event.current.mousePosition);
                RadioUi.Fill(cr, on ? RadioUi.Accent : hover ? RadioUi.CardHover : RadioUi.Card, 12 * s);
                var st = on ? _btnDark : _btnText;
                Color keep = st.normal.textColor;
                if (!has) st.normal.textColor = new Color(1f, 1f, 1f, 0.22f);
                GUI.Label(cr, q == 0 ? "Auto" : q + "p", st);
                st.normal.textColor = keep;
                if (!GUI.Button(cr, GUIContent.none, GUIStyle.none)) continue;
                if (!has) Note($"Ten film nie ma jakości {q}p.");
                else if (!on)
                {
                    TvInfo.Quality = q;
                    Note(q == 0 ? "Jakość automatyczna (szybki start, do 480p)." : $"Jakość {q}p - film wczyta się u ciebie od nowa.");
                }
            }
        }

        private void LinkRow(NetPlayer me, RadioChannel ch, Rect r, float s)
        {
            float pw = 104 * s, bw = 158 * s, gap = 10 * s;
            var field = new Rect(r.x, r.y, r.width - pw - 2 * bw - 3 * gap, r.height);
            bool focused = GUI.GetNameOfFocusedControl() == "TvUrl";
            RadioUi.Fill(field, focused ? new Color(RadioUi.Accent.r, RadioUi.Accent.g, RadioUi.Accent.b, 0.7f) : new Color(1f, 1f, 1f, 0.1f), 14 * s);
            RadioUi.Fill(new Rect(field.x + 1.5f * s, field.y + 1.5f * s, field.width - 3 * s, field.height - 3 * s), RadioUi.Card, 13 * s);
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            GUI.SetNextControlName("TvUrl");
            _urlField = UI.PadKeyboard.Field("TvUrl", field, _urlField, 200, "Link z YouTube"); // pad: on-screen keyboard
            _urlField = GUI.TextField(field, _urlField ?? "", 200, _field);
            // A valid link in the field is already looked up (title, qualities) and, on automatic quality, downloaded.
            if (_urlField != _prefetched && TvLink.TryNormalize(_urlField, out string pre, out _))
            {
                _prefetched = _urlField;
                TvInfo.Get(pre);
                if (TvInfo.Quality == 0) TvVideoCache.Get(pre);
            }
            if (string.IsNullOrEmpty(_urlField) && !focused)
                GUI.Label(new Rect(field.x + 16 * s, field.y, field.width - 32 * s, field.height), "Wklej link z YouTube, Enter - do kolejki", _small);
            if (TextButton(new Rect(field.xMax + gap, r.y, pw, r.height), "Wklej", false, s)) _urlField = GUIUtility.systemCopyBuffer?.Trim() ?? "";
            bool add = TextButton(new Rect(field.xMax + 2 * gap + pw, r.y, bw, r.height), "Do kolejki", false, s) || enter;
            bool now = TextButton(new Rect(field.xMax + 3 * gap + pw + bw, r.y, bw, r.height), "Odtwórz teraz", true, s);
            if (!add && !now) return;
            string u = (_urlField ?? "").Trim();
            if (!TvLink.TryNormalize(u, out string link, out float start))
            {
                if (u.Length > 0) Note("To nie jest link do filmu z YouTube.");
            }
            else if (ch.Count >= MatchManager.RadioMaxQueue) Note($"Kolejka jest pełna ({MatchManager.RadioMaxQueue}).");
            else if (now) Play(me, ch, link, start);
            else
            {
                ch.Request(me, RadioOp.Add, new FixedString128Bytes(link));
                _urlField = "";
                _scrollToEnd = true;
            }
            if (enter && Event.current.type == EventType.KeyDown) Event.current.Use();
        }

        /// <summary>Plays <paramref name="link"/> for everybody now (from <paramref name="start"/> s: a t= link); the queue stays.</summary>
        public static void Play(NetPlayer me, RadioChannel ch, string link, float start)
        {
            ch.Request(me, RadioOp.Replace, new FixedString128Bytes(link));
            if (start > 0.5f) ch.Request(me, RadioOp.Seek, new FixedString128Bytes(start.ToString("0.0", CultureInfo.InvariantCulture)));
            if (_panelOwner != null) _panelOwner._urlField = "";
        }
    }
}
