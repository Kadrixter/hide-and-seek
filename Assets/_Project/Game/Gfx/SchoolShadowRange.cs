using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Gfx
{
    /// <summary>
    /// On the school map the moonlight's shadows reach no farther than <see cref="Limit"/> m (the player's own
    /// setting goes up to 150 m: the whole 110 m building in every cascade, ~15k shadow casters a frame; in the night
    /// fog nothing past ~50 m shows anyway). Leaving the map puts the player's setting back. -noschoolshadowlimit = off (tests).
    /// </summary>
    public sealed class SchoolShadowRange : MonoBehaviour
    {
        public const float Limit = 45f;
        private static SchoolShadowRange _instance;
        private static readonly bool Off = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-noschoolshadowlimit") >= 0;
        private bool _applied;

        public static void Ensure()
        {
            if (_instance != null || Off) return;
            var go = new GameObject("[SchoolShadowRange]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SchoolShadowRange>();
        }

        private void OnEnable() => GfxSettings.Changed += Reapply;
        private void OnDisable() => GfxSettings.Changed -= Reapply;
        private void Reapply() => _applied = false; // the settings screen wrote the player's value back

        private void Update()
        {
            bool school = SceneManager.GetActiveScene().name == Net.NetSession.SchoolScene;
            if (school && !_applied)
            {
                QualitySettings.shadowDistance = Mathf.Min(GfxSettings.ShadowDistance, Limit);
                _applied = true;
            }
            else if (!school && _applied)
            {
                _applied = false;
                QualitySettings.shadowDistance = GfxSettings.ShadowDistance;
            }
        }
    }
}
