using HideAndSeek.Characters;
using Unity.Netcode;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Look of the player model (2026-12-02, preliminary): 0 = blocky character, 1..3 = low poly human looks
    /// (<see cref="LowPolyHumanSkin"/>, names in <see cref="LowPolyHumanData.Names"/>). Written by the server (console
    /// command switchmodel), applied on every copy, also for players joining later (NetworkVariable).
    /// </summary>
    public partial class NetPlayer
    {
        public readonly NetworkVariable<byte> ModelVar = new();

        private int _appliedModel;

        /// <summary>Server: sets the look (0..3, wraps).</summary>
        public void ServerSetModel(int variant)
        {
            if (!IsServer) return;
            int n = LowPolyHumanData.VariantCount + 1;
            ModelVar.Value = (byte)(((variant % n) + n) % n);
        }

        /// <summary>Called from Update on every copy.</summary>
        private void UpdateModel()
        {
            int want = ModelVar.Value;
            if (Character == null) return;
            if (want == _appliedModel && LowPolyHumanSkin.VariantOf(Character) == want) return;
            LowPolyHumanSkin.Apply(Character, want);
            _appliedModel = want;
        }
    }
}
