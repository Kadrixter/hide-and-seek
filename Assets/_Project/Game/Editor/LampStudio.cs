using System;
using System.IO;
using HideAndSeek.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Renders the shoulder flashlight (<see cref="LampModel"/>) without play mode: the lamp alone off and on from
    /// several sides, and on a blocky character (front, three quarters, side, back, a close-up of the shoulder).
    /// Batch (no -nographics): HNS_LAMP_OUT=C:\out; -executeMethod HideAndSeek.Game.Editor.LampStudio.Shots
    /// </summary>
    public static class LampStudio
    {
        const int W = 1280, H = 720;

        [MenuItem("Hide and Seek/Lamp studio shots")]
        public static void Shots()
        {
            bool ok = false;
            bool prev = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Run();
                ok = true;
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { ShaderUtil.allowAsyncCompilation = prev; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("HNS_LAMP_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "lampstudio");
            Directory.CreateDirectory(outDir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.34f, 0.38f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.22f, 0.23f);
            RenderSettings.ambientGroundColor = new Color(0.1f, 0.1f, 0.1f);
            var key = new GameObject("Key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.intensity = 1.0f;
            key.shadows = LightShadows.Soft;
            key.transform.rotation = Quaternion.Euler(38f, 150f, 0f);
            var rim = new GameObject("Rim").AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.intensity = 0.45f;
            rim.color = new Color(0.8f, 0.86f, 1f);
            rim.transform.rotation = Quaternion.Euler(20f, -30f, 0f);

            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.nearClipPlane = 0.01f;
            cam.allowHDR = true;
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.085f, 0.095f);

            // the lamp alone, off then on
            var lone = new GameObject("Lone").transform;
            lone.position = new Vector3(5f, 1f, 0f);
            var lens = LampModel.Build(lone, true, 0);
            Vector3 lc = lone.position + new Vector3(0f, 0.04f, -0.02f);
            void Around(string tag)
            {
                Shot($"{tag}_a_front34", cam, lc + new Vector3(0.22f, 0.12f, 0.3f), lc, 30f, outDir);
                Shot($"{tag}_b_side", cam, lc + new Vector3(0.38f, 0.04f, 0f), lc, 30f, outDir);
                Shot($"{tag}_c_top_back", cam, lc + new Vector3(-0.2f, 0.3f, -0.28f), lc, 30f, outDir);
                Shot($"{tag}_d_lens", cam, lc + new Vector3(0.05f, 0.03f, 0.3f), lc + new Vector3(0f, -0.04f, 0.1f), 22f, outDir);
            }
            Around("10_off");
            var mpb = new MaterialPropertyBlock();
            lens.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.8f) * 3f);
            lens.SetPropertyBlock(mpb);
            Around("20_on");

            // on a character
            var go = new GameObject("Wearer");
            var body = BlockyCharacterFactory.Create(go.transform, 1, "Ola");
            body.SetFirstPersonMode(false);
            var lamp = ShoulderLamp.Attach(body);
            lamp.SetOn(true);
            Vector3 chest = go.transform.position + new Vector3(0f, 1.35f, 0f);
            Shot("30_char_front", cam, chest + new Vector3(0f, 0.15f, 2.6f), chest, 30f, outDir);
            Shot("31_char_34", cam, chest + new Vector3(1.6f, 0.3f, 1.9f), chest, 30f, outDir);
            Shot("32_char_side", cam, chest + new Vector3(2.5f, 0.1f, 0f), chest, 30f, outDir);
            Shot("33_char_back", cam, chest + new Vector3(0.8f, 0.4f, -2.4f), chest, 30f, outDir);
            Vector3 sh = lamp.transform.position;
            Shot("34_shoulder_close", cam, sh + new Vector3(0.3f, 0.12f, 0.45f), sh, 30f, outDir);
            Shot("35_shoulder_top", cam, sh + new Vector3(0.1f, 0.5f, -0.25f), sh + new Vector3(0f, 0f, -0.05f), 30f, outDir);
            lamp.SetOn(false);
            Shot("36_shoulder_off", cam, sh + new Vector3(0.3f, 0.12f, 0.45f), sh, 30f, outDir);
            Debug.Log($"[LampStudio] shots in {outDir}");
        }

        static void Shot(string name, Camera cam, Vector3 pos, Vector3 look, float fov, string dir)
        {
            cam.fieldOfView = fov;
            cam.transform.position = pos;
            cam.transform.LookAt(look);
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
