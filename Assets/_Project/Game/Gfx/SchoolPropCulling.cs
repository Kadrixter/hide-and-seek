using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Gfx
{
    /// <summary>
    /// School map: the furniture placed indoors (the floors' *_Props objects, ~3800 pieces) goes on its own layer
    /// <see cref="Layer"/> - every camera draws it only up to <see cref="Distance"/> m (in the night fog it is barely
    /// visible farther away, and from the yard the windows otherwise show the inside of every room: ~15k set-pass
    /// calls a frame) and the moonlight neither lights it nor counts it as a shadow caster (indoors the roof shades it
    /// anyway). Yard props keep their layer. -noschoolpropcull = off (tests).
    /// </summary>
    public sealed class SchoolPropCulling : MonoBehaviour
    {
        public const int Layer = 14;
        public const float Distance = 32f;
        private static SchoolPropCulling _instance;
        private static readonly bool Off = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noschoolpropcull") >= 0;
        private Scene _done;
        private float _nextCams;

        public static void Ensure()
        {
            if (_instance != null || Off) return;
            var go = new GameObject("[SchoolPropCulling]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SchoolPropCulling>();
        }

        private void Update()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.name != Net.NetSession.SchoolScene) return;
            if (_done != scene)
            {
                _done = scene;
                int moved = 0;
                foreach (var root in scene.GetRootGameObjects())
                    foreach (Transform floor in root.transform)
                    {
                        if (!floor.name.EndsWith("_Props") || floor.name.StartsWith("Yard")) continue;
                        foreach (var r in floor.GetComponentsInChildren<Renderer>(true))
                        {
                            if (r is MeshRenderer && r.GetComponent<TextMesh>() == null) { r.gameObject.layer = Layer; moved++; }
                        }
                    }
                foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.type == LightType.Directional && l.gameObject.scene == scene) l.cullingMask &= ~(1 << Layer);
                Debug.Log($"[SchoolCull] {moved} indoor pieces on layer {Layer}, drawn up to {Distance} m, no moon shadows");
                _nextCams = 0f;
            }
            if (Time.unscaledTime < _nextCams) return;
            _nextCams = Time.unscaledTime + 1f;
            foreach (var cam in Camera.allCameras)
            {
                var d = cam.layerCullDistances;
                if (Mathf.Approximately(d[Layer], Distance)) continue;
                d[Layer] = Distance;
                cam.layerCullDistances = d;
                cam.layerCullSpherical = true;
            }
        }
    }
}
