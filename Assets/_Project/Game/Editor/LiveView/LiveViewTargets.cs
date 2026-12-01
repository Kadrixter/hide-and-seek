using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>
    /// What the live view shows: a map scene (opened read-only, never saved) or a model on a studio floor.
    /// After a recompile the model is built again with the new code; a scene is reopened when its file changes.
    /// </summary>
    static class LiveViewTargets
    {
        const string ScenesDir = "Assets/_Project/Game/Scenes";
        const string Key = "LiveView.Target";
        static string _current;
        public static string Current => _current;
        static int _version;
        static DateTime _sceneStamp;
        static double _nextCheck;
        static string _error;

        static FileSystemWatcher _watch;
        static volatile bool _dirty;
        static double _dirtyAt;

        public static void Init()
        {
            // the editor only notices code changes when its window gets focus; the viewer usually has it
            _watch = new FileSystemWatcher(Application.dataPath) { IncludeSubdirectories = true, NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName };
            FileSystemEventHandler h = (s, e) =>
            {
                if (e.FullPath.EndsWith(".cs") || e.FullPath.EndsWith(".wav") || e.FullPath.EndsWith(".png")) { _dirty = true; LiveViewServer.WantTick = true; }
            };
            _watch.Changed += h; _watch.Created += h; _watch.Renamed += (s, e) => h(s, e);
            _watch.EnableRaisingEvents = true;
            AssemblyReloadEvents.beforeAssemblyReload += () => { _watch.EnableRaisingEvents = false; _watch.Dispose(); };
            _current = SessionState.GetString(Key, "");
            _version = SessionState.GetInt(Key + ".v", 0);
            if (_current.StartsWith("model:")) Open(_current);
            else if (_current.StartsWith("scene:"))
            {
                string p = _current.Substring(6);
                if (EditorSceneManager.GetActiveScene().path != p) Open(_current);
                else _sceneStamp = File.GetLastWriteTimeUtc(p);
            }
        }

        public static void Tick()
        {
            if (_dirty)
            {
                if (_dirtyAt == 0) _dirtyAt = EditorApplication.timeSinceStartup + 0.6;
                else if (EditorApplication.timeSinceStartup > _dirtyAt && !EditorApplication.isCompiling)
                {
                    _dirty = false;
                    _dirtyAt = 0;
                    LiveViewServer.WantTick = false;
                    AssetDatabase.Refresh();
                    if (!EditorApplication.isCompiling) Reload();
                }
            }
            if (EditorApplication.timeSinceStartup < _nextCheck) return;
            _nextCheck = EditorApplication.timeSinceStartup + 1.0;
            if (_current == null || !_current.StartsWith("scene:") || EditorApplication.isPlayingOrWillChangePlaymode) return;
            string p = _current.Substring(6);
            if (File.Exists(p) && File.GetLastWriteTimeUtc(p) != _sceneStamp)
            {
                AssetDatabase.Refresh();
                Open(_current);
            }
        }

        static string[] Scenes() => Directory.GetFiles(ScenesDir, "*.unity")
            .Select(p => p.Replace('\\', '/'))
            .Where(p => !Path.GetFileName(p).StartsWith("Beta_"))
            .OrderBy(p => p).ToArray();

        public static string ListJson()
        {
            var sb = new StringBuilder("{\"current\":").Append(J.S(_current)).Append(",\"items\":[");
            bool first = true;
            foreach (var p in Scenes())
            {
                if (!first) sb.Append(',');
                first = false;
                sb.Append("{\"id\":").Append(J.S("scene:" + p)).Append(",\"name\":").Append(J.S(Path.GetFileNameWithoutExtension(p))).Append(",\"group\":\"Mapy\"}");
            }
            foreach (var m in LiveViewModels.All)
                sb.Append(",{\"id\":").Append(J.S(m.Id)).Append(",\"name\":").Append(J.S(m.Name)).Append(",\"group\":\"Modele\"}");
            return sb.Append("]}").ToString();
        }

        public static string StatusJson()
        {
            var sb = new StringBuilder("{");
            sb.Append("\"target\":").Append(J.S(_current));
            sb.Append(",\"version\":").Append(_version);
            sb.Append(",\"compiling\":").Append(EditorApplication.isCompiling || EditorApplication.isUpdating ? "true" : "false");
            sb.Append(",\"scene\":").Append(J.S(EditorSceneManager.GetActiveScene().name));
            sb.Append(",\"error\":").Append(J.S(_error));
            sb.Append(",\"home\":").Append(Home().ToJson());
            return sb.Append('}').ToString();
        }

        public static void Reload() { if (!string.IsNullOrEmpty(_current)) Open(_current); }

        public static void Open(string id)
        {
            if (string.IsNullOrEmpty(id) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            _error = null;
            LiveViewRender.Dispose();
            try
            {
                if (id.StartsWith("scene:"))
                {
                    string p = id.Substring(6);
                    EditorSceneManager.OpenScene(p, OpenSceneMode.Single);
                    _sceneStamp = File.GetLastWriteTimeUtc(p);
                }
                else
                {
                    var m = LiveViewModels.All.FirstOrDefault(e => e.Id == id) ?? throw new Exception("Nie ma modelu " + id);
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    LiveViewModels.Studio();
                    var root = new GameObject(m.Name.Split(',')[0].Trim()).transform;
                    m.Build(root);
                }
            }
            catch (Exception e)
            {
                _error = e.GetType().Name + ": " + e.Message;
                Debug.LogException(e);
            }
            _current = id;
            _version++;
            SessionState.SetString(Key, id);
            SessionState.SetInt(Key + ".v", _version);
        }

        /// <summary>A starting camera: looking at the model from the front-left, or from a spawn point on a map.</summary>
        static CamPose Home()
        {
            if (_current != null && _current.StartsWith("scene:"))
            {
                GameObject spawn = null;
                try { spawn = GameObject.FindGameObjectsWithTag("Respawn").FirstOrDefault(); } catch { }
                if (spawn != null)
                    return new CamPose { Pos = spawn.transform.position + Vector3.up * 1.7f, Yaw = spawn.transform.eulerAngles.y, Pitch = 5f, Fov = 70f };
            }
            var rs = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .Where(r => r.enabled && !r.name.StartsWith(" ") && (r.gameObject.hideFlags & HideFlags.HideInHierarchy) == 0).ToArray();
            if (rs.Length == 0) return new CamPose { Pos = new Vector3(0f, 1.6f, -4f), Fov = 60f };
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            float size = Mathf.Max(b.extents.magnitude, 0.15f);
            if (size > 60f) return new CamPose { Pos = b.center + Vector3.up * 2f, Pitch = 10f, Fov = 70f };
            var dir = Quaternion.Euler(18f, 215f, 0f) * Vector3.forward;
            return new CamPose { Pos = b.center - dir * size * 2.4f, Yaw = 215f, Pitch = 18f, Fov = 50f };
        }
    }
}
