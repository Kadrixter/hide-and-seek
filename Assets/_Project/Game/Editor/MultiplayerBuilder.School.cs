using HideAndSeek.Core;
using HideAndSeek.Game.Net;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Scene of the abandoned school (map "szkola", console <c>world tp szkola</c>). PLACEHOLDER: a floor and one start
    /// point, so the scene exists in the build; the real map replaces this method.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public const string SchoolScenePath = SceneDir + "/" + NetSession.SchoolScene + ".unity";

        private static void BuildSchoolScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("School").transform;
            Box("Ground", root, new Vector3(0f, -0.25f, 0f), new Vector3(200f, 0.5f, 200f), MallMat("SchoolGround", new Color(0.2f, 0.22f, 0.2f)));
            var spawn = new GameObject("Spawn_00");
            spawn.transform.SetParent(root, false);
            spawn.transform.position = new Vector3(0f, 0.05f, 0f);
            spawn.tag = GameLayers.SpawnPointTag;
            EditorSceneManager.SaveScene(scene, SchoolScenePath);
        }
    }
}
