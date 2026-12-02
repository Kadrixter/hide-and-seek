using System;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Check shots of the built garage scene from given camera poses (LiveView mark format: position, yaw, pitch, fov)
    /// with a flashlight-like spot at the camera (the garage is dark as in the game). Batch mode, without -nographics:
    /// -executeMethod HideAndSeek.Map.Editor.GarageMarkShots.RenderFromCommandLine -markshots &lt;folder&gt; -shotlist &lt;file&gt;
    /// Shot list: one line per shot "name px py pz yaw pitch fov".
    /// </summary>
    public static class GarageMarkShots
    {
        public static void RenderFromCommandLine()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                string Arg(string k, string def) { int i = Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : def; }
                string dir = Arg("-markshots", "Logs/markshots");
                string list = Arg("-shotlist", null);
                Render(dir, File.ReadAllLines(list));
                Debug.Log("[MarkShots] done");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void Render(string dir, string[] lines)
        {
            Directory.CreateDirectory(dir);
            EditorSceneManager.OpenScene(ParkingGarageBuilderMenu.ScenePath, OpenSceneMode.Single);
            var camGo = new GameObject("ShotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.03f;
            cam.farClipPlane = 250f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.allowHDR = false;
            cam.cullingMask = ~0;
            var spot = new GameObject("ShotSpot").AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 130f;
            spot.range = 45f;
            spot.intensity = 2.2f;
            spot.shadows = LightShadows.Soft;
            spot.cullingMask = ~0;
            spot.transform.SetParent(camGo.transform, false);
            spot.transform.localPosition = new Vector3(0.15f, 0.1f, 0f);
            var fill = new GameObject("ShotFill").AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 70f;
            fill.intensity = 1.2f;
            fill.shadows = LightShadows.None;
            fill.cullingMask = ~0;
            fill.transform.SetParent(camGo.transform, false);
            var rt = new RenderTexture(1280, 893, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            foreach (var line in lines)
            {
                var p = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (p.Length < 7 || p[0].StartsWith("#")) continue;
                float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                camGo.transform.SetPositionAndRotation(new Vector3(F(1), F(2), F(3)), Quaternion.Euler(F(5), F(4), 0f));
                cam.fieldOfView = F(6);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(dir, p[0] + ".png"), tex.EncodeToPNG());
                Debug.Log("[MarkShots] " + p[0]);
            }
        }
    }
}
