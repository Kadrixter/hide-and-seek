using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The Klocek 2.0 wardrobe in the lobby (model <see cref="LobbyWardrobeModel"/>, server state
    /// MatchManager.Wardrobe.cs, editor <see cref="WardrobeEditor"/>). Built once per lobby by the per-frame update
    /// (<see cref="Ensure"/>); gives the world points the prompt, the server and the editor camera use.
    /// </summary>
    public class LobbyWardrobe : MonoBehaviour
    {
        public static LobbyWardrobe Instance { get; private set; }

        /// <summary>E prompt distance (flat, from the stand spot) - the server allows a little more.</summary>
        public const float UseRange = 1.6f;
        /// <summary>Where the player stands in the editor: on the mat, his back to the open doors.</summary>
        public static readonly Vector3 StandLocal = new Vector3(0.02f, 0f, LobbyWardrobeModel.D * 0.5f + 0.42f);

        private LobbyWardrobeModel.Parts _model;

        public Transform Root => _model.Root;
        public Vector3 StandWorld => _model.Root.TransformPoint(StandLocal);
        /// <summary>Yaw of a player standing on the mat facing the room (= the wardrobe's front).</summary>
        public float StandYaw => _model.Root.eulerAngles.y;
        /// <summary>Where the E prompt sits (the shut door's handle).</summary>
        public Vector3 AimPoint => _model.Root.TransformPoint(new Vector3(0.1f, 1.2f, LobbyWardrobeModel.D * 0.5f));
        public Vector3 Forward => _model.Root.forward;

        public static void Ensure()
        {
            if (Instance != null) return;
            var go = new GameObject("LobbyWardrobeSystem");
            Instance = go.AddComponent<LobbyWardrobe>();
            Instance._model = LobbyWardrobeModel.Build(go.transform, LobbyLayout.Wardrobe.pos, LobbyLayout.Wardrobe.yaw);
            go.AddComponent<WardrobeEditor>(); // opens itself for the local player the server lets in
            Debug.Log($"[Wardrobe] built at {LobbyLayout.Wardrobe.pos}, stand {Instance.StandWorld}");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
