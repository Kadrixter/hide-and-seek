using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Gfx
{
    /// <summary>
    /// Lobby scene: out on the go-kart circuit (up to ~450 m away) the ~2000 renderers of the lobby room were still
    /// drawn whenever the camera faced that way (no occlusion data for the runtime-built track; ~10k set-pass calls,
    /// frames up to 30-40 ms) although nothing of the room can be seen from there. Farther than <see cref="Far"/> m from
    /// the room the room's renderers get <c>forceRenderingOff</c> (their own enabled state is left alone); back
    /// within <see cref="Near"/> m they draw again. -nolobbycull = off (tests).
    /// </summary>
    public sealed class LobbyRoomCulling : MonoBehaviour
    {
        public const float Far = 70f, Near = 62f;
        private static LobbyRoomCulling _instance;
        private static readonly bool Off = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-nolobbycull") >= 0;
        private readonly List<Renderer> _room = new();
        private Bounds _bounds;
        private Scene _scene;
        private bool _hidden;
        private float _nextScan;
        private bool _logged;

        public static void Ensure()
        {
            if (_instance != null || Off) return;
            var go = new GameObject("[LobbyRoomCulling]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<LobbyRoomCulling>();
        }

        private Scene _named;
        private bool _isLobby;

        private void LateUpdate()
        {
            var scene = SceneManager.GetActiveScene();
            // 7.12 (performance): Scene.name allocates a string - read once per scene
            if (scene != _named) { _named = scene; _isLobby = scene.name == Net.NetSession.LobbyScene; }
            if (!_isLobby) { if (_hidden) Show(true); _room.Clear(); return; }
            if (_scene != scene || Time.unscaledTime >= _nextScan)
            {
                // rescan now and then: room props built at runtime (bricks, phone, boombox...) appear later
                _scene = scene;
                _nextScan = Time.unscaledTime + 5f;
                if (_hidden) Show(true);
                _room.Clear();
                var root = GameObject.Find("LobbyRoom");
                if (root == null) return;
                _bounds = new Bounds(root.transform.position, Vector3.zero);
                _bounds.Encapsulate(new Vector3(-LobbyLayout.HalfW, 0f, -LobbyLayout.HalfD));
                _bounds.Encapsulate(new Vector3(LobbyLayout.HalfW, LobbyLayout.H, LobbyLayout.HalfD));
                var track = DriftTrack.Instance != null ? DriftTrack.Instance.transform : null;
                foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    if (r.gameObject.scene != scene || r is ParticleSystemRenderer) continue;
                    var c = r.bounds.center;
                    if (!_bounds.Contains(c) || (track != null ? r.transform.root == track : r.transform.root.name == "DriftTrack")) continue;
                    _room.Add(r);
                }
            }
            var cam = Camera.main;
            if (cam == null || _room.Count == 0) return;
            float d = Mathf.Sqrt(_bounds.SqrDistance(cam.transform.position));
            if (!_hidden && d > Far) Show(false);
            else if (_hidden && d < Near) Show(true);
        }

        private void Show(bool on)
        {
            _hidden = !on;
            foreach (var r in _room) if (r != null) r.forceRenderingOff = !on;
            if (!on && !_logged) { _logged = true; Debug.Log($"[LobbyCull] lobby room hidden ({_room.Count} renderers), camera far out on the track"); }
        }
    }
}
