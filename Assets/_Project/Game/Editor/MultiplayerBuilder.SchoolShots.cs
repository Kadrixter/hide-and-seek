using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Quick look at the school without building the game: rebuilds only the school scene (skip with -schoolnobuild)
    /// and renders views from free cameras carrying a torch-like spot into Logs/schoolshots (or -schoolshotdir DIR),
    /// plus a top-down plan of every storey. Views come from a text file (-schoolviews FILE), one per line:
    /// <c>name floor eyeX eyeY eyeHeight atX atY atHeight</c> in plan metres (heights above that storey's floor).
    /// A trailing word "dark" on a line renders without the torch. -schoolbatch runs static batching first, as the
    /// player build does (it once refused the meshes: a picture of what the game will really draw).
    /// Batch: -executeMethod HideAndSeek.Game.Editor.MultiplayerBuilder.SchoolShotsFromCommandLine
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public static void SchoolShotsFromCommandLine() => RunBatch(() =>
        {
            Directory.CreateDirectory(LobbyArtDir);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-schoolnobuild") < 0)
            {
                BuildSchoolScene();
                AssetDatabase.SaveAssets();
            }
            else EditorSceneManager.OpenScene(SchoolScenePath, OpenSceneMode.Single);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-schoolbatch") >= 0) StaticBatchingUtility.Combine(GameObject.Find("School")); // as the player build does
            string dir = CmdArg("-schoolshotdir") ?? Path.Combine(Directory.GetCurrentDirectory(), "Logs", "schoolshots");
            Directory.CreateDirectory(dir);
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 100f;
            int n = 0;
            string views = CmdArg("-schoolviews");
            if (views != null && File.Exists(views))
                foreach (string line in File.ReadAllLines(views))
                {
                    var p = line.Split(new[] { ' ', '\t' }, System.StringSplitOptions.RemoveEmptyEntries);
                    if (p.Length < 8 || p[0].StartsWith("#")) continue;
                    float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                    float fy = SchoolPlan.FloorY((int)F(1));
                    SchoolView(Path.Combine(dir, p[0] + ".png"), SchoolPlan.ToWorld(F(2), F(3), fy + F(4)), SchoolPlan.ToWorld(F(5), F(6), fy + F(7)), false, p.Length > 8 && p[8] == "dark");
                    n++;
                }
            for (int f = SchoolPlan.Lowest; f <= SchoolPlan.Highest + 1; f++)
                SchoolView(Path.Combine(dir, $"plan_{(f < 0 ? "m1" : f.ToString())}.png"), new Vector3(0f, SchoolPlan.FloorY(f) + (f > SchoolPlan.Highest ? 6f : 2.7f), 0f), Vector3.zero, true, false);
            Debug.Log($"[SchoolShots] {n} views + plans in {dir}");
        });

        private static void SchoolView(string path, Vector3 eye, Vector3 at, bool plan, bool noTorch)
        {
            const int w = 1280, h = 720;
            var go = new GameObject("ShotCam");
            var cam = go.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 250f;
            cam.allowMSAA = true;
            Light extra = null;
            var ambient = RenderSettings.ambientLight;
            bool fog = RenderSettings.fog;
            if (plan)
            {
                cam.orthographic = true;
                cam.orthographicSize = 41f;
                go.transform.SetPositionAndRotation(eye, Quaternion.Euler(90f, 0f, 0f));
                RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.55f);
                RenderSettings.fog = false;
                extra = new GameObject("PlanSun").AddComponent<Light>();
                extra.type = LightType.Directional;
                extra.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
                extra.intensity = 0.7f;
                extra.shadows = LightShadows.None;
            }
            else
            {
                cam.fieldOfView = 68f;
                go.transform.position = eye;
                go.transform.LookAt(at);
                if (!noTorch)
                {
                    // stands in for the player's torch
                    extra = new GameObject("Torch").AddComponent<Light>();
                    extra.transform.SetParent(go.transform, false);
                    extra.transform.localPosition = new Vector3(0.25f, -0.2f, 0f);
                    extra.type = LightType.Spot;
                    extra.spotAngle = 58f;
                    extra.range = 30f;
                    extra.intensity = 3.8f;
                    extra.color = new Color(1f, 0.96f, 0.88f);
                    extra.shadows = LightShadows.Soft;
                    extra.renderMode = LightRenderMode.ForcePixel;
                }
            }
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
            if (extra != null) Object.DestroyImmediate(extra.gameObject);
            Object.DestroyImmediate(go);
            RenderSettings.ambientLight = ambient;
            RenderSettings.fog = fog;
        }
    }
}
