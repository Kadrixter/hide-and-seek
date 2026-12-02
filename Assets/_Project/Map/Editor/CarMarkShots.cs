using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Test hook: renders the built garage from LiveView mark cameras (one JSON object per line: id, px, py, pz, yaw,
    /// pitch, fov) with a light at the camera, plus close-ups of the first flat tyres. Batch mode (without -nographics):
    /// -executeMethod HideAndSeek.Map.Editor.CarMarkShots.Run -marks &lt;file.jsonl&gt; -out &lt;folder&gt; [-flats N] [-flatmat part of the material name]
    /// </summary>
    public static class CarMarkShots
    {
        [Serializable]
        private class Mark { public string id; public float px, py, pz, yaw, pitch, fov; }

        public static void Run()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                string Arg(string k) { int i = Array.IndexOf(args, k); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
                string dir = Arg("-out") ?? "Logs/markshots";
                Directory.CreateDirectory(dir);
                EditorSceneManager.OpenScene(ParkingGarageBuilderMenu.ScenePath, OpenSceneMode.Single);
                var cam = new GameObject("ShotCam").AddComponent<Camera>();
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 300f;
                var lamp = new GameObject("ShotLight").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 70f;
                lamp.intensity = 2.4f;
                lamp.shadows = LightShadows.None;
                lamp.transform.SetParent(cam.transform, false);
                string marks = Arg("-marks");
                if (marks != null)
                    foreach (var line in File.ReadAllLines(marks).Where(l => l.Trim().Length > 0))
                    {
                        var m = JsonUtility.FromJson<Mark>(line);
                        cam.fieldOfView = m.fov;
                        cam.transform.SetPositionAndRotation(new Vector3(m.px, m.py, m.pz), Quaternion.Euler(m.pitch, m.yaw, 0f));
                        Shot(cam, Path.Combine(dir, m.id + ".png"));
                    }
                int flats = int.TryParse(Arg("-flats"), out int f) ? f : 0;
                var tyres = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name == "FlatTyre" && (Arg("-flatmat") == null || r.sharedMaterial.name.Contains(Arg("-flatmat"))))
                    .OrderBy(r => r.transform.parent.name).Take(flats).ToList();
                foreach (var t in tyres)
                {
                    var b = t.bounds;
                    var car = t.transform.parent;
                    // look at the tyre from outside the car, a little ahead and above
                    Vector3 outward = (b.center - car.position);
                    outward.y = 0f;
                    outward = Vector3.Project(outward, car.right).normalized;
                    cam.fieldOfView = 50f;
                    cam.transform.position = b.center + outward * 1.6f + car.forward * 0.6f + Vector3.up * 0.7f;
                    cam.transform.LookAt(b.center + Vector3.up * 0.15f);
                    Shot(cam, Path.Combine(dir, "flat_" + car.name + ".png"));
                    Debug.Log($"[CarMarkShots] flat {car.name}: {t.sharedMaterial.name}");
                }
                Debug.Log("[CarMarkShots] done");
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        private static void Shot(Camera cam, string path)
        {
            const int w = 1280, h = 893;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
