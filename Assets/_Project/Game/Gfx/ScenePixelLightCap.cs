using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Gfx
{
    /// <summary>
    /// Per-object pixel light limit in the lobby (the room has 26 point lamps, the track
    /// floodlights reach everything): at most <see cref="Cap"/> instead of the player's setting (up to 8). In forward
    /// rendering every extra pixel light is one more pass over each lit object - with 8 the lobby frame cost doubled
    /// and looking from the track at the lobby went to ~30 ms. The rest of the lamps still light per vertex /
    /// spherical harmonics. Leaving the scene puts the player's value back. -nolightcap = off (tests).
    /// </summary>
    public sealed class ScenePixelLightCap : MonoBehaviour
    {
        public const int Cap = 4;
        private static ScenePixelLightCap _instance;
        private static readonly bool Off = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nolightcap") >= 0;
        private string _applied;

        public static void Ensure()
        {
            if (_instance != null || Off) return;
            var go = new GameObject("[ScenePixelLightCap]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<ScenePixelLightCap>();
        }

        private void OnEnable() => GfxSettings.Changed += Reapply;
        private void OnDisable() => GfxSettings.Changed -= Reapply;
        private void Reapply() => _applied = null;

        private Scene _seen;

        private void Update()
        {
            // 7.12 (performance): Scene.name allocates - compared only when the active scene changed (or a reapply)
            var active = SceneManager.GetActiveScene();
            if (_applied != null && active == _seen) return;
            _seen = active;
            string scene = active.name;
            if (scene == _applied) return;
            _applied = scene;
            bool cap = scene == Net.NetSession.LobbyScene; // garage / school: measured, no gain
            int want = cap ? Mathf.Min(GfxSettings.PixelLights, Cap) : GfxSettings.PixelLights;
            if (QualitySettings.pixelLightCount != want)
            {
                QualitySettings.pixelLightCount = want;
                Debug.Log($"[LightCap] {scene}: pixel lights {want} (setting {GfxSettings.PixelLights})");
            }
        }
    }
}
