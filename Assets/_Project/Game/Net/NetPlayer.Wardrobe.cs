using HideAndSeek.Characters;
using HideAndSeek.Game.Voice;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Klocek 2.0 look of a player (lobby wardrobe): the owner loads his saved look (<see cref="KlocekLookStore"/>)
    /// and sends it to the server as a few hundred deflated bytes (<see cref="KlocekLook.Serialize"/>); the server
    /// keeps them and passes them to everyone, late joiners get them from NetSession on connect (like the skin
    /// file). Every copy shows it with a <see cref="KlocekDresser"/> while the model is Klocek 2.0, and feeds the
    /// dresser the voice level so the mouth moves (own microphone for the local player, received packets for others).
    /// </summary>
    public partial class NetPlayer
    {
        private byte[] _lookBytes;   // server copy, re-sent to late joiners
        private KlocekLook _look;
        private bool _lookSent;
        private KlocekDresser _dresser;
        private int _lookShownVersion = -1, _lookVersion;
        private VoicePlayback _lookVoice;
        private float _lookVoiceSearch;

        /// <summary>The look this player wears (null = nothing chosen yet).</summary>
        public KlocekLook Look => _look;

        /// <summary>The wardrobe editor shows its own working copy on the local body meanwhile.</summary>
        public bool LookPreviewing { get; set; }

        /// <summary>Test hook: forces the "talking" level of this copy (negative = off).</summary>
        public float TestTalk { get; set; } = -1f;

        /// <summary>Server: E at the wardrobe (enter) / the editor closed (leave).</summary>
        [Rpc(SendTo.Server)]
        public void RequestWardrobeRpc(bool enter, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;
            MatchManager.Instance?.ServerWardrobe(this, enter);
        }

        [Rpc(SendTo.Server)]
        public void WardrobeFocusRpc(sbyte focus, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;
            MatchManager.Instance?.ServerWardrobeFocus(this, focus);
        }

        /// <summary>Times the server said the wardrobe is taken (tests).</summary>
        public static int DeniedCount { get; private set; }

        /// <summary>The wardrobe is taken.</summary>
        [Rpc(SendTo.Owner)]
        public void WardrobeDeniedRpc(string nick)
        {
            DeniedCount++;
            string text = "Szafa zajęta przez " + nick;
            GameHud.Toast(text, 2.5f);
            Debug.Log("[Wardrobe] " + text);
        }

        /// <summary>Owner: wear <paramref name="look"/> and send it to everybody.</summary>
        public void PublishLook(KlocekLook look)
        {
            if (!IsOwner || look == null) return;
            _look = look.Clone();
            _lookVersion++;
            byte[] bytes = _look.Serialize();
            if (bytes.Length > KlocekLook.MaxBytes)
            {
                Debug.LogWarning($"[Wardrobe] look too big to send ({bytes.Length} B)");
                return;
            }
            if (IsSpawned) SubmitLookRpc(bytes);
            _lookSent = IsSpawned;
            Debug.Log($"[Wardrobe] {Nick}: look published ({bytes.Length} B): {_look}");
        }

        [Rpc(SendTo.Server)]
        private void SubmitLookRpc(byte[] data, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId || data == null || data.Length > KlocekLook.MaxBytes) return;
            if (KlocekLook.Deserialize(data) == null) return;
            _lookBytes = data;
            LookRpc(data, RpcTarget.Everyone);
        }

        /// <summary>Server: sends the stored look to one newly connected client.</summary>
        public void SendLookTo(ulong clientId)
        {
            if (_lookBytes != null) LookRpc(_lookBytes, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void LookRpc(byte[] data, RpcParams rpcParams)
        {
            if (IsOwner) return;
            var look = KlocekLook.Deserialize(data);
            if (look == null) return;
            _look = look;
            _lookVersion++;
            Debug.Log($"[Wardrobe] {Nick}: look received ({data.Length} B): {look}");
        }

        /// <summary>Called from Update on every copy.</summary>
        private void UpdateLook()
        {
            if (Character == null) return;
            if (IsOwner && !_lookSent)
            {
                _lookSent = true;
                var saved = KlocekLookStore.Load();
                if (saved != null) PublishLook(saved);
            }
            bool klocek = ModelVar.Value == CharacterModels.Klocek;
            if (_dresser == null)
            {
                if (!klocek) return;
                _dresser = KlocekDresser.For(Character);
                _lookShownVersion = -1;
            }
            if (!LookPreviewing && _lookShownVersion != _lookVersion)
            {
                _lookShownVersion = _lookVersion;
                _dresser.SetLook(_look);
            }
            if (LookPreviewing) _lookShownVersion = -1;

            // Mouth: own microphone / the voice heard from this player.
            float level = 0f;
            if (IsOwner)
            {
                var vc = VoiceChat.Instance;
                if (vc != null && vc.Transmitting) level = Mathf.Max(0.1f, vc.MicLevel);
            }
            else
            {
                if (_lookVoice == null && Time.unscaledTime >= _lookVoiceSearch)
                {
                    _lookVoiceSearch = Time.unscaledTime + 1f;
                    _lookVoice = GetComponentInChildren<VoicePlayback>();
                }
                var vp = _lookVoice;
                if (vp != null && vp.IsSpeaking && Time.time - vp.LastPacketTime < 0.15f) level = Mathf.Max(0.1f, vp.LastLevel);
            }
            if (TestTalk >= 0f) level = TestTalk;
            if (level > 0f) _dresser.Talk = Mathf.Max(_dresser.Talk, level);
        }

        /// <summary>The dresser of this player's body (null until he wears Klocek 2.0 once).</summary>
        public KlocekDresser Dresser => _dresser;
    }
}
