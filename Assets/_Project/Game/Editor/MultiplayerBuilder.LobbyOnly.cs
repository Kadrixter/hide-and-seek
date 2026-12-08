using UnityEditor;

namespace HideAndSeek.Game.Editor
{
    /// <summary>Rebuilds only the lobby scene and its dead-lobby copy (after a lobby model fix), without the maps.</summary>
    public static partial class MultiplayerBuilder
    {
        [MenuItem("HideAndSeek/Multiplayer/Build Lobby Only")]
        public static void BuildLobbyOnlyMenu() => BuildLobbyScene();

        public static void BuildLobbyOnlyFromCommandLine() => RunBatch(BuildLobbyScene);
    }
}
