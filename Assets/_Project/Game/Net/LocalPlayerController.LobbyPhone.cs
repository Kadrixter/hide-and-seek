using UnityEngine;
using UnityEngine.InputSystem;
using HideAndSeek.Player;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Local input of the lobby rotary phone. At the phone table: E lifts the handset (while it rings = answer the
    /// call, otherwise the dial tone). With the handset at the ear: E hangs up; lying down or walking farther than the
    /// coiled cord reaches hangs up as well (the server checks the same); items and other prompts wait meanwhile.
    /// </summary>
    public partial class LocalPlayerController
    {
        private float _phoneNextRequest;
        private bool _phoneBusyPrompt, _phoneFarPrompt;

        /// <summary>Called before the other actions; true while the handset is in the hand (the rest is skipped).</summary>
        private bool LobbyPhoneTick()
        {
            var phone = LobbyPhone.Instance;
            if (!_p.HoldsLobbyPhone) return false;
            bool leave = (KeyOrPad.Down(Key.E) && !_ignoreEThisFrame) || _p.Motor.IsProne;
            if (phone != null && Vector3.Distance(transform.position + Vector3.up * 1.2f, phone.GlandWorld) > LobbyPhone.MaxReach) leave = true;
            if (leave)
            {
                _ignoreEThisFrame = true;
                if (Time.time >= _phoneNextRequest)
                {
                    _phoneNextRequest = Time.time + 0.4f;
                    _p.RequestLobbyPhoneRpc(false);
                }
            }
            return true;
        }

        /// <summary>Prompt at the phone (lobby phase).</summary>
        private bool TryLobbyPhonePrompt(Vector3 eye, Vector3 fwd, out Vector3 pos, out string text, out float dist)
        {
            pos = default;
            text = null;
            dist = 0f;
            var mm = MatchManager.Instance;
            var phone = LobbyPhone.Instance;
            if (mm == null || phone == null || !mm.LobbyPhoneCanHold(_p) || _p.HoldsLobbyPhone || _p.Motor.IsProne || mm.ForkHolder.Value == _p.NetworkObjectId) return false;
            Vector3 aim = phone.AimPoint;
            dist = Vector3.Distance(eye, aim);
            if (dist > 2.4f || !InView(eye, fwd, aim, 38f, phone.BodyTransform)) return false;
            Vector3 d = transform.position - phone.CradleWorld;
            _phoneBusyPrompt = mm.LobbyPhoneHolder.Value != MatchManager.NoLobbyPhoneHolder;
            _phoneFarPrompt = new Vector2(d.x, d.z).magnitude > LobbyPhone.TakeRange;
            pos = aim + Vector3.up * 0.15f;
            text = _phoneBusyPrompt ? "Ktoś rozmawia przez telefon"
                : _phoneFarPrompt ? "E  telefon (podejdź bliżej)"
                : mm.LobbyPhoneRinging.Value ? "E  odbierz telefon"
                : "E  podnieś słuchawkę";
            return true;
        }

        private void LobbyPhonePromptE()
        {
            if (_phoneBusyPrompt || _phoneFarPrompt) return;
            _ignoreEThisFrame = true;
            if (Time.time < _phoneNextRequest) return;
            _phoneNextRequest = Time.time + 0.4f;
            _p.RequestLobbyPhoneRpc(true);
            GameHud.Toast("E - odłóż słuchawkę", 2.5f);
        }
    }
}
