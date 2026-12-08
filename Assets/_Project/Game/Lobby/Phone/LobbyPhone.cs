using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Game.Net;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Black rotary phone on a small table by the lobby exit door (model: <see cref="LobbyPhoneModel"/>, server:
    /// MatchManager.LobbyPhone.cs). Each frame it drives every player's hand (third person + own first person) from
    /// <see cref="MatchManager.LobbyPhoneHolder"/>, keeps the handset on the cradle (shaking while the bell rings) or hides
    /// it while it is in a hand, lays the coiled cord, and plays the bell, the clicks and the line (<see cref="LobbyPhoneLine"/>).
    /// </summary>
    [DefaultExecutionOrder(300)]
    public class LobbyPhone : MonoBehaviour
    {
        public static LobbyPhone Instance { get; private set; }

        /// <summary>E prompt / pick-up distance from the cradle (flat), and how far the coiled cord reaches from the base.</summary>
        public const float TakeRange = 1.5f, MaxReach = 2.5f;

        private LobbyPhoneModel.Parts _model;
        private RotaryHandsetModel.Parts _handset;
        private PaCord _cord;
        private AudioSource _bell;
        private LobbyPhoneLine _line;
        private Vector3 _baseRest;
        private ulong _lastHolder = MatchManager.NoLobbyPhoneHolder;
        private float _flyT = 99f;
        private Vector3 _flyFrom;
        private Quaternion _flyFromRot = Quaternion.identity;
        private bool _wasInHand;
        private Vector3 _lastHandPos;
        private Quaternion _lastHandRot = Quaternion.identity;
        private float _hangUpSoundAt = -1f;

        public Vector3 CradleWorld => _model.Base.TransformPoint(LobbyPhoneModel.CradleLocal);
        public Quaternion CradleWorldRot => _model.Base.rotation * LobbyPhoneModel.CradleRot;
        public Vector3 GlandWorld => _model.Base.TransformPoint(LobbyPhoneModel.GlandLocal);
        /// <summary>Where the E prompt sits.</summary>
        public Vector3 AimPoint => CradleWorld + Vector3.up * 0.05f;
        public Transform BodyTransform => _model.Root;

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("LobbyPhoneSystem");
            Instance = go.AddComponent<LobbyPhone>();
            Instance.Build();
        }

        private void Build()
        {
            _model = LobbyPhoneModel.Build(transform, LobbyLayout.PhoneTable, LobbyLayout.PhoneTableYaw);
            _baseRest = _model.Base.localPosition;
            _handset = RotaryHandsetModel.Create(transform, 0);
            _handset.Root.SetPositionAndRotation(CradleWorld, CradleWorldRot);
            _cord = PaCord.Create(transform, 0, RotaryHandsetModel.Bakelite);

            var bell = new GameObject("PhoneBell");
            bell.transform.SetParent(_model.Base, false);
            bell.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _bell = bell.AddComponent<AudioSource>();
            _bell.clip = LobbyPhoneAudio.Ring;
            _bell.loop = true;
            _bell.playOnAwake = false;
            _bell.spatialBlend = 1f;
            _bell.rolloffMode = AudioRolloffMode.Linear;
            _bell.minDistance = 1.5f;
            _bell.maxDistance = 30f;
            _bell.dopplerLevel = 0f;

            _line = LobbyPhoneLine.Create(transform);
            Debug.Log($"[Phone] lobby phone built at {LobbyLayout.PhoneTable}, {LobbyPhoneAudio.ClipCount} recordings");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            foreach (var p in NetPlayer.All)
            {
                if (p == null) continue;
                (p.Actions as BlockyCharacterActions)?.ClearHandset();
                if (p.IsOwner) (p.ViewModel as FirstPersonViewModel)?.SetHandset(false, Vector3.zero, Quaternion.identity, false);
            }
        }

        // ================================================================ per frame

        private void Update()
        {
            var mm = MatchManager.Instance;
            ulong holder = mm != null ? mm.LobbyPhoneHolder.Value : MatchManager.NoLobbyPhoneHolder;
            Vector3 cp = CradleWorld;
            Quaternion cr = CradleWorldRot;
            foreach (var p in NetPlayer.All)
            {
                if (p == null) continue;
                bool hold = p.NetworkObjectId == holder;
                (p.Actions as BlockyCharacterActions)?.SetHandset(hold, cp, cr);
                if (p.IsOwner)
                    (p.ViewModel as FirstPersonViewModel)?.SetHandset(hold, cp, cr, p.Life.Value == LifeState.Alive && !p.Busy.Value);
            }

            // Lifted / put back: the hook switch clicks (putting back: when the handset reaches the cradle).
            if (holder != _lastHolder)
            {
                if (_lastHolder == MatchManager.NoLobbyPhoneHolder) PlayAt(LobbyPhoneAudio.PickUp, cp, 0.8f);
                else if (holder == MatchManager.NoLobbyPhoneHolder) _hangUpSoundAt = Time.time + HandsetTimeline.Release - 0.05f;
                _lastHolder = holder;
            }
            if (_hangUpSoundAt > 0f && Time.time >= _hangUpSoundAt)
            {
                _hangUpSoundAt = -1f;
                PlayAt(LobbyPhoneAudio.HangUp, cp, 1f);
            }

            UpdateBell(mm);
            var holderPlayer = mm != null ? mm.LobbyPhoneHolderPlayer : null;
            _line.Tick(mm, holderPlayer, EarpieceWorld(holderPlayer));
        }

        private void UpdateBell(MatchManager mm)
        {
            bool ringing = mm != null && mm.LobbyPhoneRinging.Value;
            float ringT = ringing ? (float)(mm.Now - mm.LobbyPhoneRingAt.Value) : 0f;
            if (ringing && !_bell.isPlaying)
            {
                _bell.time = Mathf.Repeat(ringT, MatchManager.LobbyPhoneRingCycle);
                _bell.Play();
            }
            else if (!ringing && _bell.isPlaying)
            {
                // Let the gongs ring out instead of cutting them mid-hit.
                if (Mathf.Repeat(_bell.time, MatchManager.LobbyPhoneRingCycle) > MatchManager.LobbyPhoneRingOn + 0.6f || mm == null || mm.LobbyPhoneHolder.Value != MatchManager.NoLobbyPhoneHolder) _bell.Stop();
            }
            _bell.volume = GameAudioVolume.Sfx;
            // The whole phone buzzes on the table while the hammer runs.
            bool hammer = _bell.isPlaying && Mathf.Repeat(_bell.time, MatchManager.LobbyPhoneRingCycle) < MatchManager.LobbyPhoneRingOn;
            _model.Base.localPosition = _baseRest + (hammer ? new Vector3(Mathf.Sin(Time.time * 97f), 0f, Mathf.Sin(Time.time * 83f + 1f)) * 0.0012f : Vector3.zero);
        }

        /// <summary>Ear cap of the handset: in the hand or on the cradle.</summary>
        private Vector3 EarpieceWorld(NetPlayer holder)
        {
            var bca = holder != null ? holder.Actions as BlockyCharacterActions : null;
            var t = bca != null && bca.HandsetInHand ? bca.HandsetTransform : _handset.Root;
            return t != null ? t.TransformPoint(RotaryHandsetModel.EarLocal) : CradleWorld;
        }

        private void LateUpdate()
        {
            var mm = MatchManager.Instance;
            var holder = mm != null ? mm.LobbyPhoneHolderPlayer : null;
            var bca = holder != null ? holder.Actions as BlockyCharacterActions : null;
            Transform inHand = bca != null && bca.HandsetInHand ? bca.HandsetTransform : null;
            Vector3 gland = GlandWorld;
            Vector3 glandDir = _model.Base.rotation * LobbyPhoneModel.GlandDir;
            Vector3 end, endDir;
            if (inHand != null)
            {
                if (_handset.Root.gameObject.activeSelf) _handset.Root.gameObject.SetActive(false);
                _wasInHand = true;
                _lastHandPos = inHand.position;
                _lastHandRot = inHand.rotation;
                var fpv = holder.IsOwner ? holder.ViewModel as FirstPersonViewModel : null;
                if (fpv != null && fpv.HandsetVisible && holder.Character != null && holder.Character.IsFirstPerson && holder.Camera != null)
                {
                    end = fpv.HandsetCordScreenWorld;
                    endDir = holder.Camera.transform.rotation * new Vector3(0.1f, -1f, -0.2f);
                }
                else if (holder.Character != null && holder.Character.IsFirstPerson && holder.IsOwner && holder.Camera != null)
                {
                    // Own first person while the view-model handset is off screen: the cord goes down past the right cheek.
                    end = holder.Camera.transform.TransformPoint(new Vector3(0.2f, -0.32f, 0.05f));
                    endDir = Vector3.down;
                }
                else
                {
                    end = bca.HandsetCordWorld;
                    endDir = inHand.rotation * Vector3.down;
                }
            }
            else
            {
                if (!_handset.Root.gameObject.activeSelf) _handset.Root.gameObject.SetActive(true);
                if (_wasInHand)
                {
                    _wasInHand = false;
                    bool far = Vector3.Distance(_lastHandPos, CradleWorld) > 0.08f;
                    _flyT = far ? 0f : FlyTime;
                    _flyFrom = _lastHandPos;
                    _flyFromRot = _lastHandRot;
                }
                PoseCradleHandset();
                end = _handset.Root.TransformPoint(RotaryHandsetModel.CordLocal);
                endDir = _handset.Root.rotation * Vector3.down;
            }
            _cord.Set(gland, glandDir, end, endDir, LobbyLayout.PhoneTable.y + LobbyPhoneModel.TableTop, _model.Root.position - _model.Root.forward * LobbyPhoneModel.WallGap, _model.Root.forward);
        }

        private const float FlyTime = 0.32f;

        /// <summary>Handset on the cradle: pulled back by the cord when it left the hand far away, jumping while the bell rings.</summary>
        private void PoseCradleHandset()
        {
            Vector3 pos = CradleWorld;
            Quaternion rot = CradleWorldRot;
            if (_flyT < FlyTime)
            {
                _flyT += Time.deltaTime;
                float k = Mathf.Clamp01(_flyT / FlyTime);
                float e = 1f - (1f - k) * (1f - k) * (1f - k);
                pos = Vector3.Lerp(_flyFrom, pos, e) + Vector3.up * 0.15f * Mathf.Sin(Mathf.PI * k);
                rot = Quaternion.Slerp(_flyFromRot, rot, e);
            }
            else if (_bell.isPlaying && Mathf.Repeat(_bell.time, MatchManager.LobbyPhoneRingCycle) < MatchManager.LobbyPhoneRingOn)
                pos += Vector3.up * (0.0018f * Mathf.Abs(Mathf.Sin(Time.time * 157f)));
            _handset.Root.SetPositionAndRotation(pos, rot);
            _handset.Root.localScale = Vector3.one;
        }

        private static void PlayAt(AudioClip clip, Vector3 at, float volume) => HideAndSeek.Audio.GameAudio.PlayClipAt(clip, at, volume * LobbyPhoneAudio.Master, 14f);
    }

    /// <summary>Volume settings used by the phone's own audio sources.</summary>
    internal static class GameAudioVolume
    {
        public static float Sfx => HideAndSeek.Audio.GameAudio.SfxVolume * LobbyPhoneAudio.Master;
        public static float Voice => HideAndSeek.Audio.GameAudio.SfxVolume * HideAndSeek.Audio.GameAudio.VoiceVolume * LobbyPhoneAudio.Master;
    }
}
