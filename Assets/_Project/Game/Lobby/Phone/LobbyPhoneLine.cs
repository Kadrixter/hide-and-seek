using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// What comes out of the lobby phone's earpiece while the handset is off the hook, timed from the server
    /// (<see cref="MatchManager.LobbyPhoneCallAt"/>): line hiss and clicks, then the caller's recording, the dial tone (picked
    /// up while it did not ring) or nothing, and the busy tone after that. Three sources (voice, tone, hiss) follow the
    /// ear cap, each through the telephone filters. The holder hears it close to the ear (mostly 2D, loud), everybody
    /// else as a tinny little voice from the handset (3D, a few metres).
    /// </summary>
    public sealed class LobbyPhoneLine : MonoBehaviour
    {
        private AudioSource _voice, _tone, _hiss;
        private AudioSource[] _all;
        private int _voiceClip = int.MinValue;
        private double _callAt = -1;

        public static LobbyPhoneLine Create(Transform parent)
        {
            var go = new GameObject("PhoneLine");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LobbyPhoneLine>();
            l._voice = Source(go.transform, "Voice", false);
            l._tone = Source(go.transform, "Tone", true);
            l._hiss = Source(go.transform, "Hiss", true);
            l._hiss.clip = LobbyPhoneAudio.Hiss;
            l._all = new[] { l._voice, l._tone, l._hiss };
            return l;
        }

        private static AudioSource Source(Transform parent, string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.dopplerLevel = 0f;
            s.rolloffMode = AudioRolloffMode.Linear;
            LobbyPhoneAudio.AddPhoneFilters(go);
            return s;
        }

        /// <summary>Every frame from <see cref="LobbyPhone"/>.</summary>
        public void Tick(MatchManager mm, NetPlayer holder, Vector3 ear)
        {
            transform.position = ear;
            if (mm == null || holder == null)
            {
                Stop();
                return;
            }
            double callAt = mm.LobbyPhoneCallAt.Value;
            if (callAt != _callAt)
            {
                _callAt = callAt;
                _voiceClip = int.MinValue;
                _voice.Stop();
                _tone.Stop();
            }
            short clip = mm.LobbyPhoneClip.Value;
            float t = (float)(mm.Now - callAt);
            double busyFrom = LobbyPhoneAudio.BusyFrom(clip);

            bool local = holder.IsOwner;
            float vol = local ? 1f : 0.75f;
            foreach (var s in _all)
            {
                s.spatialBlend = local ? 0.35f : 1f;
                s.minDistance = local ? 1f : 0.35f;
                s.maxDistance = local ? 10f : 6.5f;
            }
            _hiss.volume = GameAudioVolume.Voice * vol * 0.6f;
            if (!_hiss.isPlaying) _hiss.Play();

            // The caller's recording.
            var rec = clip >= 0 ? LobbyPhoneAudio.Clip(clip) : null;
            float vt = t - LobbyPhoneAudio.PickupGap;
            if (rec != null && vt >= 0f && vt < rec.length)
            {
                if (_voiceClip != clip || !_voice.isPlaying)
                {
                    _voiceClip = clip;
                    _voice.clip = rec;
                    _voice.time = Mathf.Clamp(vt, 0f, rec.length - 0.05f);
                    _voice.Play();
                }
                else if (Mathf.Abs(_voice.time - vt) > 0.3f) _voice.time = vt;
                _voice.volume = GameAudioVolume.Voice * vol * 1.15f;
            }
            else if (_voice.isPlaying && (rec == null || vt >= rec.length)) _voice.Stop();

            // Dial tone / busy tone.
            AudioClip want = null;
            if (t >= busyFrom) want = LobbyPhoneAudio.Busy;
            else if (clip == -1 && t >= 0.25f) want = LobbyPhoneAudio.DialTone;
            if (want == null) { if (_tone.isPlaying) _tone.Stop(); }
            else
            {
                if (_tone.clip != want || !_tone.isPlaying)
                {
                    _tone.clip = want;
                    _tone.time = 0f;
                    _tone.Play();
                }
                _tone.volume = GameAudioVolume.Voice * vol * 0.55f;
            }
        }

        private void Stop()
        {
            if (_voice.isPlaying) _voice.Stop();
            if (_tone.isPlaying) _tone.Stop();
            if (_hiss.isPlaying) _hiss.Stop();
            _callAt = -1;
        }
    }
}
