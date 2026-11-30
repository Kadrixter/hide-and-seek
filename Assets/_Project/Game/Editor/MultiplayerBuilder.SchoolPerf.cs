using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: what keeps the frame cheap. Umbra occlusion data like the parking garage (4 storeys and closed
    /// rooms hide most of the building); see-through cells (glass, nets) and the small furniture prototypes never act
    /// as occluders (they only get culled), so the bake stays fast and holes stay open.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void SchoolBakeOcclusion(UnityEngine.SceneManagement.Scene scene, Transform root)
        {
            int clear = 0, props = 0;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var go = r.gameObject;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                if ((flags & StaticEditorFlags.OccluderStatic) == 0) continue;
                bool seeThrough = go.name.EndsWith("_Clear");
                bool small = r.bounds.size.x < 1.5f && r.bounds.size.y < 1.5f || r.bounds.size.z < 1.5f && r.bounds.size.y < 1.5f;
                bool proto = go.GetComponent<MeshFilter>() != null && !go.transform.parent.name.Contains("_Shell") && !go.transform.parent.name.Contains("_Detail");
                if (seeThrough || (proto && small))
                {
                    GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.OccluderStatic);
                    if (seeThrough) clear++; else props++;
                }
            }
            var t0 = System.DateTime.Now;
            StaticOcclusionCulling.smallestOccluder = 1.2f;
            StaticOcclusionCulling.smallestHole = 0.2f;
            StaticOcclusionCulling.backfaceThreshold = 100f;
            bool ok = StaticOcclusionCulling.Compute();
            Debug.Log($"[MultiplayerBuilder] School occlusion bake {(ok ? "OK" : "FAILED")} in {(System.DateTime.Now - t0).TotalSeconds:0.0} s ({clear} see-through and {props} small props not occluders)");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SchoolScenePath);
        }
    }
}
