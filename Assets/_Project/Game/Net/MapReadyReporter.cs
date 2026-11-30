using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Every copy, step by step after a map load: the map parts ran (<see cref="MatchManager.MapReadyFrame"/>), the
    /// shaders are warmed up (no first-sight hitches in the intro), the frames are smooth again - then "ready" goes to
    /// the server (<see cref="MatchManager.ServerMapReady"/>, MatchManager.StartGate.cs). <see cref="Step"/> is what
    /// the loading screen shows meanwhile.
    /// </summary>
    public sealed class MapReadyReporter : MonoBehaviour
    {
        public enum Stage { Idle, Building, Graphics, Settling, Reported }

        private static MapReadyReporter _inst;
        public static Stage Step => _inst != null ? _inst._stage : Stage.Idle;

        private Stage _stage;
        private int _gen = -1, _warmFrame, _smooth;
        private float _since;

        /// <summary>Test: -gateslow N holds this copy's ready report N extra seconds (a slow computer).</summary>
        private static readonly float SlowTest = ReadSlow();

        private static float ReadSlow()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-gateslow");
            return i >= 0 && i + 1 < a.Length && float.TryParse(a[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : 0f;
        }

        public static void Ensure()
        {
            if (_inst != null) return;
            var go = new GameObject("[MapReadyReporter]");
            DontDestroyOnLoad(go);
            _inst = go.AddComponent<MapReadyReporter>();
        }

        private void Update()
        {
            var mm = MatchManager.Instance;
            var me = NetPlayer.Local;
            if (mm == null || !mm.IsSpawned || me == null || !me.IsSpawned) { _stage = Stage.Idle; return; }
            int gen = mm.LoadGen.Value;
            if (mm.Phase.Value == MatchPhase.Lobby) { _stage = Stage.Idle; return; }
            if (gen != _gen) { _gen = gen; _stage = Stage.Building; _since = Time.unscaledTime; }
            if (_stage == Stage.Reported || _stage == Stage.Idle) return;
            bool mapUp = NetSession.IsMapScene(SceneManager.GetActiveScene().name) && mm.Phase.Value != MatchPhase.Loading;
            switch (_stage)
            {
                case Stage.Building:
                    if (mapUp && MatchManager.MapReadyFrame >= Time.frameCount - 1) { _stage = Stage.Graphics; _warmFrame = Time.frameCount + 1; }
                    break;
                case Stage.Graphics:
                    if (Time.frameCount < _warmFrame) break; // the loading screen shows this step first
                    float t0 = Time.realtimeSinceStartup;
                    Shader.WarmupAllShaders();
                    Debug.Log($"[Gate] shaders warmed up in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
                    _stage = Stage.Settling;
                    _smooth = 0;
                    _since = Time.unscaledTime;
                    break;
                case Stage.Settling:
                    _smooth = Time.unscaledDeltaTime < 0.07f ? _smooth + 1 : 0;
                    if ((_smooth >= 10 || Time.unscaledTime - _since > 8f) && Time.unscaledTime - _since >= SlowTest)
                    {
                        _stage = Stage.Reported;
                        me.ReportMapReadyRpc(gen);
                        Debug.Log($"[Gate] {me.Nick}: ready for load {gen}");
                    }
                    break;
            }
        }
    }
}
