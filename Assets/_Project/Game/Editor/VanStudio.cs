using System;
using System.IO;
using HideAndSeek.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Renders the round-start minibus (<see cref="VanModel"/>) without play mode: outside views, close-ups of the
    /// rust, lamps, wheels and mirrors, the doors open, the cabin from inside with eight blocky passengers seated.
    /// Batch (no -nographics): set HNS_VAN_OUT=C:\out (default Logs/vanstudio);
    /// -executeMethod HideAndSeek.Game.Editor.VanStudio.Shots [-vanonly name1,name2]
    /// </summary>
    public static class VanStudio
    {
        const int W = 1280, H = 720;

        [MenuItem("Hide and Seek/Van studio shots")]
        public static void Shots()
        {
            bool ok = false;
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            try
            {
                ShaderUtil.allowAsyncCompilation = false;
                Run();
                ok = true;
            }
            catch (Exception e) { Debug.LogException(e); }
            finally { ShaderUtil.allowAsyncCompilation = prevAsync; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static void Run()
        {
            string outDir = Environment.GetEnvironmentVariable("HNS_VAN_OUT");
            if (string.IsNullOrEmpty(outDir)) outDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "vanstudio");
            Directory.CreateDirectory(outDir);
            string only = null;
            var args = Environment.GetCommandLineArgs();
            int oi = Array.IndexOf(args, "-vanonly");
            if (oi >= 0 && oi + 1 < args.Length) only = "," + args[oi + 1] + ",";

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.38f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.26f, 0.26f, 0.27f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.12f);
            var sun = new GameObject("Key").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.0f;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 0.35f;
            fill.color = new Color(0.8f, 0.86f, 1f);
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(25f, 150f, 0f);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.transform.localScale = Vector3.one * 3f;
            var fm = new Material(Shader.Find("Standard")) { color = new Color(0.3f, 0.3f, 0.3f) };
            fm.SetFloat("_Glossiness", 0.15f);
            floor.GetComponent<Renderer>().sharedMaterial = fm;

            float t0 = Time.realtimeSinceStartup;
            var parts = VanModel.Create(null, 0);
            Debug.Log($"[VanStudio] van built in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms");
            var rig = parts.Root.GetComponent<VanRig>();
            if (Array.IndexOf(args, "-vandebug") >= 0) DebugNose(parts);

            var cam = new GameObject("StudioCam").AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 60f;
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.075f, 0.085f);

            Vector3 c = new Vector3(0f, 1.0f, 0f);
            void View(string name, float yaw, float pitch, float dist, Vector3? focus = null, float fov = 34f)
            {
                if (only != null && !only.Contains("," + name + ",")) return;
                Vector3 f = focus ?? c;
                cam.fieldOfView = fov;
                cam.transform.position = f + Quaternion.Euler(pitch, yaw, 0f) * new Vector3(0f, 0f, -dist);
                cam.transform.LookAt(f);
                Render(cam, Path.Combine(outDir, name + ".png"));
            }
            void Eye(string name, Vector3 pos, Vector3 look, float fov = 70f)
            {
                if (only != null && !only.Contains("," + name + ",")) return;
                cam.fieldOfView = fov;
                cam.transform.position = pos;
                cam.transform.LookAt(look);
                Render(cam, Path.Combine(outDir, name + ".png"));
            }
            void Pose()
            {
                rig.ApplyNow();
            }

            Pose();
            // yaw 180 = camera in front of the van, 0 = behind, 90 = on its left (-X side looking +X)... (camera at -dist along the yaw direction)
            View("01_front34", 145f, 12f, 8.5f);
            View("02_rear34", -35f, 14f, 8.5f);
            View("03_left", 90f, 3f, 9f);
            View("04_right", -90f, 3f, 9f);
            View("05_front", 180f, 5f, 7.5f);
            View("06_rear", 0f, 6f, 7.5f);
            View("07_top34", 130f, 40f, 9f);
            View("08_sill_rust", 70f, 8f, 2.2f, new Vector3(-1f, 0.5f, -0.4f), 30f);
            View("09_front_wheel", -70f, 5f, 2.2f, new Vector3(1f, 0.45f, 1.6f), 30f);
            View("10_bare_wheel", 110f, 5f, 2f, new Vector3(-1f, 0.4f, -1.6f), 30f);
            View("11_headlamp", 160f, 8f, 1.8f, new Vector3(0.6f, 0.7f, 2.5f), 30f);
            View("12_tail_tape", 20f, 6f, 1.6f, new Vector3(-0.85f, 0.85f, -2.5f), 30f);
            View("13_mirror_tape", 120f, 10f, 1.6f, new Vector3(-1.15f, 1.3f, 1.4f), 30f);
            View("14_windscreen", 175f, 22f, 3.2f, new Vector3(0f, 1.5f, 1.2f), 34f);
            View("15_rear_window", 0f, 8f, 3f, new Vector3(0f, 1.45f, -2.48f), 34f);
            View("16_hood_low", 175f, -2f, 2.4f, new Vector3(0f, 0.95f, 2.4f), 34f);
            View("17_hood_top", 170f, 35f, 2.2f, new Vector3(0f, 1.05f, 2.0f), 40f);
            View("16b_hood_lip", 155f, 4f, 0.75f, new Vector3(0.3f, 0.9f, 2.48f), 34f);
            View("16c_hood_side", 95f, 2f, 0.9f, new Vector3(-0.5f, 0.92f, 2.42f), 34f);
            View("18_arch_front", 95f, 4f, 1.6f, new Vector3(-1f, 0.5f, 1.6f), 40f);
            View("19_arch_rear_low", 60f, -4f, 1.7f, new Vector3(-1f, 0.45f, -1.6f), 40f);
            View("24_rim_close", -95f, 0f, 1.0f, new Vector3(1.0f, 0.34f, 1.6f), 34f);
            View("25_rim_curbed", 92f, 2f, 1.0f, new Vector3(-1.0f, 0.34f, -1.6f), 34f);
            View("26_tread", -155f, 6f, 1.15f, new Vector3(0.95f, 0.3f, 1.9f), 34f);
            View("27_tread_low", -120f, -2f, 1.3f, new Vector3(0.95f, 0.22f, 1.75f), 34f);
            View("26_headlamp3d", 150f, 10f, 1.0f, new Vector3(0.67f, 0.74f, 2.5f), 34f);
            View("27_fog_bumper", 165f, 5f, 1.4f, new Vector3(0.3f, 0.4f, 2.6f), 34f);
            View("28_tail3d", 25f, 8f, 0.9f, new Vector3(-0.88f, 0.86f, -2.5f), 34f);
            View("29_plate_rear", 0f, 5f, 1.2f, new Vector3(0f, 0.7f, -2.5f), 30f);
            View("39_plate_front", 180f, 5f, 1.2f, new Vector3(0f, 0.4f, 2.6f), 30f);
            View("51_wheels_side", -90f, 2f, 3.2f, new Vector3(1f, 0.4f, 0f), 50f);

            // doors open
            rig.DoorL = 1f; rig.DoorR = 1f; rig.Slide = 1f; rig.Dome = 1f; rig.Dash = 1f; rig.Head = true; rig.Tail = true;
            Pose();
            View("20_doors_left", 120f, 8f, 7f);
            View("21_doors_right", -60f, 8f, 7.5f);
            View("22_driver_door", 125f, 6f, 3.2f, new Vector3(-1.1f, 1.0f, 0.9f), 40f);
            View("23_slide_open", -75f, 6f, 3.6f, new Vector3(0.9f, 1.0f, -0.4f), 44f);
            Eye("43_dash_cat", new Vector3(0.0f, 1.45f, 0.95f), new Vector3(0.1f, 1.15f, 1.45f), 50f);
            Eye("44_visor", new Vector3(-0.2f, 1.45f, 0.4f), new Vector3(-0.42f, 1.72f, 0.8f), 55f);
            Eye("45_door_card", new Vector3(-1.75f, 1.25f, -0.25f), new Vector3(-1.45f, 0.85f, 0.95f), 50f);
            Eye("46_seats_row", new Vector3(0.0f, 1.5f, 1.1f), new Vector3(0f, 0.9f, -1.5f), 70f);
            Eye("47_cargo", new Vector3(0.0f, 1.4f, -1.3f), new Vector3(0f, 0.6f, -2.4f), 70f);
            Eye("48_cb_radio", new Vector3(0.35f, 1.05f, 0.9f), new Vector3(0.15f, 0.82f, 1.38f), 50f);
            Eye("49_ceiling", new Vector3(0f, 1.1f, 0.3f), new Vector3(0f, 1.9f, -0.6f), 70f);
            Eye("52_seat_rails", new Vector3(0.9f, 1.3f, 0.5f), new Vector3(0.2f, 0.9f, -1.0f), 60f);

            // passengers
            var nicks = new[] { "Kierowca", "Ola", "Bartek", "Zosia", "Kuba", "Ewa", "Tomek", "Ania" };
            for (int s = 0; s < VanModel.SeatCount; s++)
            {
                var go = new GameObject("P" + s);
                var body = BlockyCharacterFactory.Create(go.transform, s % 6, nicks[s]);
                body.SetFirstPersonMode(false);
                var seat = parts.Seats[s];
                go.transform.SetPositionAndRotation(seat.position, Quaternion.Euler(0f, seat.eulerAngles.y, 0f));
                var look = new VanSeating.Look { Yaw = s == 3 ? 35f : s == 4 ? -20f : 0f, Pitch = s == 6 ? -8f : 0f };
                var sp = VanSeating.SeatPose(s, seat, s == 0 ? parts.SteeringWheel : null, look);
                VanSeating.ToRoot(sp, seat, go.transform).Apply(body);
                float top = float.NegativeInfinity;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y);
                Debug.Log($"[VanStudio] seat {s} head top {top:0.000}, roof inside {VanModel.RoofInside(seat.localPosition.z):0.000}, clearance {VanModel.RoofInside(seat.localPosition.z) - top:0.000}");
            }
            // key shot candidates: the driver reaching the key (seat 0 again, the right hand on it)
            {
                var drv = GameObject.Find("P0");
                var body = drv.GetComponentInChildren<BlockyCharacter>();
                var seat = parts.Seats[0];
                parts.Key.localRotation = VanModel.KeyRest * Quaternion.Euler(0f, 0f, -70f);
                var look = new VanSeating.Look { ReachRW = 1f, ReachR = seat.InverseTransformPoint(parts.Key.TransformPoint(new Vector3(0.01f, 0f, -0.035f))), Lean = 9f, Yaw = 14f, Pitch = 16f };
                VanSeating.ToRoot(VanSeating.SeatPose(0, seat, parts.SteeringWheel, look), seat, drv.transform).Apply(body);
                Vector3 key = VanModel.KeyPoint;
                Vector3[] cams =
                {
                    new(-0.19f, 1.35f, 1.40f), new(0.05f, 1.32f, 1.25f), new(0.1f, 1.45f, 1.1f), new(-0.02f, 1.18f, 1.18f),
                    new(-1.25f, 1.3f, 1.15f), new(-0.6f, 1.55f, 1.25f), new(0.2f, 1.6f, 0.95f), new(-0.05f, 1.62f, 1.18f),
                };
                for (int i = 0; i < cams.Length; i++)
                    Eye($"50_key_{i}", cams[i], key + new Vector3(-0.01f, 0f, -0.02f), 44f);
            }
            View("30_seated_left", 100f, 4f, 7f);
            View("31_seated_right", -80f, 4f, 7f);
            View("32_seated_slide", -75f, 4f, 3.8f, new Vector3(0.9f, 1.1f, -0.6f), 50f);
            Eye("33_from_dash", new Vector3(0.2f, 1.62f, 1.25f), new Vector3(0f, 1.0f, -1.6f), 80f);
            Eye("34_driver_pov", new Vector3(-0.44f, 1.62f, 0.86f), new Vector3(-0.44f, 1.3f, 2.4f), 75f);
            Eye("35_rear_pov", new Vector3(0.44f, 1.6f, -1.9f), new Vector3(0f, 1.2f, 1.5f), 75f);
            View("36_through_windscreen", 180f, 8f, 4.2f, new Vector3(0f, 1.45f, 0.6f), 40f);
            var hidden = parts.Root.GetComponentsInChildren<Renderer>();
            foreach (var r in hidden) r.enabled = false;
            View("40_pose_left", 90f, 2f, 5.5f, new Vector3(0f, 1.0f, -0.6f), 40f);
            View("41_pose_front", 180f, 4f, 6f, new Vector3(0f, 1.1f, -0.6f), 40f);
            View("42_pose_driver", 60f, 4f, 2.6f, new Vector3(-0.44f, 1.05f, 0.95f), 40f);
            foreach (var r in hidden) r.enabled = true;
            rig.DoorL = 0f; rig.DoorR = 0f; rig.Slide = 0f; rig.Dome = 0.6f;
            Pose();
            View("37_closed_full", 140f, 10f, 8.5f);
            View("38_night_side", 70f, 6f, 6f, null, 40f);
            rig.Brake = true;
            Pose();
            View("53_lamps_front", 160f, 6f, 5f, null, 40f);
            View("54_lamps_rear", -20f, 6f, 5f, null, 40f);
            // night, lit only by a shoulder flashlight held near the camera (how the players see it in the lobby)
            foreach (var g in GameObject.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
                if (g.name.StartsWith("P") && g.name.Length <= 2) g.SetActive(false);
            rig.Head = false; rig.Tail = false; rig.Brake = false; rig.Dome = 0f; rig.Dash = 0f;
            Pose();
            sun.enabled = false;
            fill.enabled = false;
            RenderSettings.ambientSkyColor = new Color(0.03f, 0.035f, 0.045f);
            RenderSettings.ambientEquatorColor = new Color(0.02f, 0.02f, 0.025f);
            RenderSettings.ambientGroundColor = new Color(0.01f, 0.01f, 0.01f);
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.015f);
            var flash = new GameObject("Flash").AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.color = new Color(1f, 0.93f, 0.82f);
            flash.intensity = 3.8f;
            flash.range = 20f;
            flash.spotAngle = 58f;
            flash.innerSpotAngle = 58f * 0.4f;
            flash.shadows = LightShadows.Soft;
            var cookies = AssetDatabase.FindAssets("FlashlightCookie t:Texture");
            if (cookies.Length > 0) flash.cookie = AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(cookies[0]));
            void Night(string name, Vector3 pos, Vector3 look, float fov = 60f)
            {
                if (only != null && !only.Contains("," + name + ",")) return;
                flash.transform.position = pos + new Vector3(0.13f, -0.38f, 0f);
                flash.transform.LookAt(look);
                Eye(name, pos, look, fov);
            }
            Night("60_night_arch_rr", new Vector3(2.4f, 1.15f, -1.2f), new Vector3(1.0f, 0.55f, -1.7f));
            Night("61_night_primer", new Vector3(2.3f, 1.2f, 1.6f), new Vector3(1.0f, 0.7f, 1.1f));
            Night("62_night_front", new Vector3(0.6f, 1.5f, 5.2f), new Vector3(0f, 0.75f, 2.4f));
            Night("63_night_left", new Vector3(-3.4f, 1.5f, 0.2f), new Vector3(-1f, 0.8f, 0f));
            Night("64_night_rear", new Vector3(-0.8f, 1.5f, -5.0f), new Vector3(0f, 0.9f, -2.5f));
            Night("65_night_wheel", new Vector3(2.0f, 0.75f, 1.75f), new Vector3(1.0f, 0.36f, 1.6f), 45f);
            Debug.Log($"[VanStudio] shots in {outDir}");
        }

        /// <summary>Lists the body triangles just under the hood's front edge (slot, centre, normal) - finding stray strips.</summary>
        static void DebugNose(VanModel.Parts parts)
        {
            var mesh = parts.Body.Find("Shell").GetComponent<MeshFilter>().sharedMesh;
            var v = mesh.vertices;
            var n = mesh.normals;
            var hist = new System.Collections.Generic.Dictionary<string, int>();
            for (int sm = 0; sm < mesh.subMeshCount; sm++)
            {
                var tri = mesh.GetTriangles(sm);
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Vector3 c = (v[tri[i]] + v[tri[i + 1]] + v[tri[i + 2]]) / 3f;
                    if (c.z < 2.44f || c.y < 0.865f || c.y > 0.95f || Mathf.Abs(c.x) > 0.8f) continue;
                    Vector3 nn = (n[tri[i]] + n[tri[i + 1]] + n[tri[i + 2]]).normalized;
                    string key = $"slot {sm} z {c.z:0.000} y {c.y:0.00} n ({nn.x:0.0},{nn.y:0.0},{nn.z:0.0})";
                    hist[key] = hist.TryGetValue(key, out int k) ? k + 1 : 1;
                }
            }
            foreach (var kv in hist) Debug.Log("[VanNose] " + kv.Key + " x" + kv.Value);
        }

        static void Render(Camera cam, string path)
        {
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
