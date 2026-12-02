using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School previews from world-space camera poses (as the LiveView marks store them): rebuilds the school (skip with
    /// -schoolnobuild), then renders every line of -schoolmarkviews FILE: <c>name px py pz yaw pitch fov</c> into
    /// -schoolshotdir (default Logs/schoolmarks), lit by a point lamp at the camera like LiveView's "bright" mode.
    /// Batch: -executeMethod HideAndSeek.Game.Editor.MultiplayerBuilder.SchoolMarkShotsFromCommandLine
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public static void SchoolMarkShotsFromCommandLine() => RunBatch(() =>
        {
            Directory.CreateDirectory(LobbyArtDir);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-schoolnobuild") < 0)
            {
                BuildSchoolScene();
                AssetDatabase.SaveAssets();
            }
            else EditorSceneManager.OpenScene(SchoolScenePath, OpenSceneMode.Single);
            string dir = CmdArg("-schoolshotdir") ?? Path.Combine(Directory.GetCurrentDirectory(), "Logs", "schoolmarks");
            Directory.CreateDirectory(dir);
            string views = CmdArg("-schoolmarkviews");
            int n = 0;
            if (views != null && File.Exists(views))
                foreach (string line in File.ReadAllLines(views))
                {
                    var p = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length < 7 || p[0].StartsWith("#")) continue;
                    float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                    SchoolMarkView(Path.Combine(dir, p[0] + ".png"), new Vector3(F(1), F(2), F(3)), Quaternion.Euler(F(5), F(4), 0f), F(6));
                    n++;
                }
            Debug.Log($"[SchoolMarkShots] {n} views in {dir}");
        });

        private static void SchoolMarkView(string path, Vector3 pos, Quaternion rot, float fov)
        {
            const int w = 1280, h = 893;
            var go = new GameObject("MarkCam");
            go.transform.SetPositionAndRotation(pos, rot);
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.09f, 0.1f, 0.12f);
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = fov;
            cam.useOcclusionCulling = false;
            var lamp = new GameObject("MarkLamp").AddComponent<Light>();
            lamp.transform.SetParent(go.transform, false);
            lamp.type = LightType.Point;
            lamp.range = 70f;
            lamp.intensity = 2.4f;
            lamp.shadows = LightShadows.None;
            lamp.color = new Color(1f, 0.95f, 0.88f);
            var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.47f);
            RenderSettings.fog = false;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
        }
    }
}
