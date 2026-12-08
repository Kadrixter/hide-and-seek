using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Wardrobe editor, autosave: every change of the working look (wearable, colour, face pixel, Domyślne, undo /
    /// redo) marks it dirty; it is saved to the player's file (<see cref="KlocekLookStore"/>) and sent to everybody
    /// (<see cref="Net.NetPlayer.PublishLook"/>) at most <see cref="SaveDelay"/> s after the first unsaved change, so a
    /// colour drag or a face stroke saves ~3 times a second and a single click within 0.3 s. Closing the editor (Wyjdź,
    /// Esc, the server, the object destroyed) flushes at once. The owner keeps showing the working copy meanwhile
    /// (<see cref="Net.NetPlayer.LookPreviewing"/>), so publishing never makes his body blink back to an older look.
    /// </summary>
    public partial class WardrobeEditor
    {
        public const float SaveDelay = 0.3f;

        private bool _dirty;
        private float _dirtySince, _savedAt = -10f;
        private int _saves;
        private Text _saveLabel;

        /// <summary>Unsaved changes are waiting (tests).</summary>
        public bool Dirty => _dirty;
        /// <summary>Autosaves since the editor opened (tests).</summary>
        public int SaveCount => _saves;

        private void ResetAutosave()
        {
            _dirty = false;
            _saves = 0;
            _savedAt = -10f;
        }

        private void MarkDirty()
        {
            if (!_open || _work == null) return;
            if (!_dirty) _dirtySince = Time.unscaledTime;
            _dirty = true;
        }

        private void TickAutosave()
        {
            if (_dirty && Time.unscaledTime - _dirtySince >= SaveDelay) SaveNow("auto");
            RefreshSaveLabel();
        }

        /// <summary>Saves now if anything changed (closing the editor).</summary>
        private void FlushSave(string why)
        {
            if (_dirty) SaveNow(why);
        }

        private void SaveNow(string why)
        {
            _dirty = false;
            if (_work == null) return;
            KlocekLookStore.Save(_work);
            if (_me != null) _me.PublishLook(_work);
            _saves++;
            _savedAt = Time.unscaledTime;
            if (why != "auto") Debug.Log($"[Wardrobe] look saved on close ({why})");
        }

        private void RefreshSaveLabel()
        {
            if (_saveLabel == null) return;
            float since = Time.unscaledTime - _savedAt;
            string text;
            Color c = UiKit.TextDim;
            if (_dirty) text = "Zapisuję...";
            else if (since < 2.2f)
            {
                text = "Zapisano";
                c = Color.Lerp(UiKit.Accent, UiKit.TextDim, Mathf.Clamp01((since - 1.2f) / 1f));
            }
            else text = "Wygląd zapisuje się sam";
            if (_saveLabel.text != text) _saveLabel.text = text;
            _saveLabel.color = c;
        }
    }
}
