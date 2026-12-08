using HideAndSeek.Characters;
using Unity.Netcode;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Player model (<see cref="CharacterModels"/>): 0 = blocky character (default), 1..3 = low poly human looks
    /// (<see cref="LowPolyHumanSkin"/>), 4 = Klocek 2.0 (<see cref="KlocekSkin"/>). Written by the server (console
    /// command switchmodel), applied on every copy, also for players joining later (NetworkVariable). The local
    /// player's first-person arms follow the Klocek 2.0 shape.
    /// </summary>
    public partial class NetPlayer
    {
        public readonly NetworkVariable<byte> ModelVar = new();

        private int _appliedModel;

        /// <summary>Server: sets the model (0..4, wraps).</summary>
        public void ServerSetModel(int variant)
        {
            if (!IsServer) return;
            int n = CharacterModels.Count;
            ModelVar.Value = (byte)(((variant % n) + n) % n);
        }

        /// <summary>Called from Update on every copy.</summary>
        private void UpdateModel()
        {
            int want = ModelVar.Value;
            if (Character == null) return;
            if (ViewModel is FirstPersonViewModel vm && vm.Klocek != (want == CharacterModels.Klocek))
                vm.SetKlocek(want == CharacterModels.Klocek);
            // The nick may arrive (or change) after the model: keep the by-nick note current, checked once a second.
            if (UnityEngine.Time.unscaledTime >= _modelNickCheck)
            {
                _modelNickCheck = UnityEngine.Time.unscaledTime + 1f;
                string nick = Nick;
                if (nick != _modelNick || want != _modelNickModel)
                {
                    CharacterModels.Remember(_modelNick, CharacterModels.Blocky);
                    CharacterModels.Remember(nick, want);
                    _modelNick = nick;
                    _modelNickModel = want;
                }
            }
            if (want == _appliedModel && CharacterModels.Of(Character) == want) return;
            CharacterModels.Apply(Character, want);
            _appliedModel = want;
            _modelNickCheck = 0f;
        }

        private string _modelNick;
        private int _modelNickModel;
        private float _modelNickCheck;

        /// <summary>The player is gone: bodies built for his nick later are blocky again.</summary>
        private void ForgetModel() => CharacterModels.Remember(_modelNick, CharacterModels.Blocky);
    }
}
