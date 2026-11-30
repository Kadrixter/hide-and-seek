using System.Globalization;
using HideAndSeek.Game.Net;
using Unity.Collections;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Lobby TV panel tricks (2026-11-30): keyboard shortcuts while the panel is open and the link field is not being
    /// typed in - Space play / pause, arrows left / right -10 / +10 s (Shift: 30 s), up / down volume, N / P next /
    /// previous, M mute, Home from the start, Ctrl+V pastes a YouTube link straight into the queue - plus the skip and
    /// mute helpers the buttons use.
    /// </summary>
    public partial class LobbyTvVideo
    {
        private const string KeysHint = "Spacja pauza   strzałki: przewijanie / głośność   N / P następny / poprzedni   M wycisz   Ctrl+V wklej do kolejki";
        private float _unmuteVol = 60f;

        private void Keys(NetPlayer me, RadioChannel ch, in RadioState r, string url)
        {
            var ev = Event.current;
            if (ev.type != EventType.KeyDown || GUI.GetNameOfFocusedControl() == "TvUrl") return;
            bool used = true;
            switch (ev.keyCode)
            {
                case KeyCode.Space: if (url != null) ch.Request(me, RadioOp.Toggle, default); break;
                case KeyCode.LeftArrow: SeekBy(me, ch, ev.shift ? -30f : -10f); break;
                case KeyCode.RightArrow: SeekBy(me, ch, ev.shift ? 30f : 10f); break;
                case KeyCode.Home: SeekBy(me, ch, float.NegativeInfinity); break;
                case KeyCode.UpArrow: SetVolume(me, ch, CurrentVolume(r) + 5f, true); break;
                case KeyCode.DownArrow: SetVolume(me, ch, CurrentVolume(r) - 5f, true); break;
                case KeyCode.N: if (r.Index >= 0 && r.Index < ch.Count - 1) ch.Request(me, RadioOp.Next, default); break;
                case KeyCode.P: if (url != null && r.Index > 0) ch.Request(me, RadioOp.Prev, default); break;
                case KeyCode.M: ToggleMute(me, ch, r); break;
                case KeyCode.V when ev.control || ev.command: PasteToQueue(me, ch); break;
                default: used = false; break;
            }
            if (used) ev.Use();
        }

        private float CurrentVolume(in RadioState r) => Time.unscaledTime < _volHoldUntil ? _volValue : r.Volume;

        /// <summary>Everybody jumps <paramref name="by"/> seconds (negative infinity: to the start).</summary>
        private void SeekBy(NetPlayer me, RadioChannel ch, float by)
        {
            float dur = _prepared ? (float)_vp.length : 0f;
            if (ch.Current == null || dur <= 1f) return;
            float from = Time.unscaledTime < _seekUntil ? _seekShown : _shownPos;
            float to = float.IsNegativeInfinity(by) ? 0f : Mathf.Clamp(from + by, 0f, dur - 1f);
            ch.Request(me, RadioOp.Seek, new FixedString128Bytes(to.ToString("0.00", CultureInfo.InvariantCulture)));
            _seekShown = to;
            _seekUntil = Time.unscaledTime + 2f;
            Note(float.IsNegativeInfinity(by) ? "Od początku" : (by > 0 ? "+" : "") + by.ToString("0", CultureInfo.InvariantCulture) + " s");
        }

        private void ToggleMute(NetPlayer me, RadioChannel ch, in RadioState r)
        {
            float v = CurrentVolume(r);
            if (v >= 0.5f) { _unmuteVol = v; SetVolume(me, ch, 0f, true); Note("Wyciszone (M - przywróć)"); }
            else { SetVolume(me, ch, _unmuteVol > 0.5f ? _unmuteVol : 60f, true); Note("Dźwięk przywrócony"); }
        }

        /// <summary>Ctrl+V outside the link field: a YouTube link from the clipboard goes straight to the end of the queue.</summary>
        private void PasteToQueue(NetPlayer me, RadioChannel ch)
        {
            string u = GUIUtility.systemCopyBuffer?.Trim() ?? "";
            if (!TvLink.TryNormalize(u, out string link, out _)) { Note("W schowku nie ma linku do filmu z YouTube."); return; }
            if (ch.Count >= MatchManager.RadioMaxQueue) { Note($"Kolejka jest pełna ({MatchManager.RadioMaxQueue})."); return; }
            ch.Request(me, RadioOp.Add, new FixedString128Bytes(link));
            _scrollToEnd = true;
            Note(ch.Current == null ? "Dodane - zaraz leci" : "Dodane na koniec kolejki");
        }
    }
}
