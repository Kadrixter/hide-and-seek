using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HideAndSeek.Game.Editor.LiveView;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Check shots for lobby / prop fixes: rebuilds the lobby scene and renders the live-view camera poses
    /// (bright light, as in the viewer), then renders studio views of the props.
    /// Batch: -executeMethod HideAndSeek.Game.Editor.LobbyMarkShots.RenderFromCommandLine [-markshotdir DIR] [-markset lobby|models|all]
    /// </summary>
    public static class LobbyMarkShots
    {
        // name, px, py, pz, yaw, pitch, fov
        static readonly (string n, float x, float y, float z, float yaw, float pitch, float fov)[] Lobby =
        {
            ("sofa0_corner", -2.354f, 0.869f, 0.798f, 289.48f, 15.2f, 70f),
            ("sofa1_corner", -6.205f, 1.074f, 1.755f, 340.63f, 28.4f, 70f),
            ("sofa_foam", -4.224f, 0.63f, 1.606f, 309.28f, 63.35f, 70f),
            ("sofa_overview", -1.2f, 1.9f, 3.6f, 240f, 28f, 70f),
            ("corkboard", 6.246f, 1.786f, -1.376f, 92.83f, -1.45f, 70f),
            ("corkboard_close", 7.2f, 1.86f, -1.2f, 96f, 0f, 60f),
            ("turntable", -4.643f, 1.326f, -4.788f, 173.08f, 30.5f, 70f),
            ("turntable_close", -4.45f, 1.05f, -5.15f, 180f, 45f, 55f),
            ("claude", -6.599f, 0.93f, -3.748f, 215.53f, 14.15f, 70f),
            ("claude_far", -5.2f, 1.6f, -2.4f, 225f, 22f, 70f),
            ("pegboard", -6.706f, 1.556f, -0.23f, 279.28f, -6.4f, 70f),
            ("pegboard_close", -7.2f, 1.6f, 0.05f, 270f, 0f, 60f),
            ("snacks", -4.073f, 1.321f, 2.727f, -29.72f, 77.45f, 70f),
            ("snacks_close", -4.25f, 0.85f, 2.55f, 0f, 46f, 60f),
            ("sofa0_corner_b", -2.0f, 1.1f, 1.6f, 235f, 30f, 70f),
            ("snacks_side", -3.4f, 0.95f, 2.2f, -50f, 35f, 60f),
            ("fan", -3.367f, 1.489f, 2.745f, -76.37f, -59.8f, 70f),
        };

        static readonly (string id, string n, float x, float y, float z, float yaw, float pitch, float fov)[] Models =
        {
            ("model:extinguisher", "ext_mark", 0.417f, 0.473f, 0.194f, 240.05f, 3.6f, 50f),
            ("model:extinguisher", "ext_side", -0.35f, 0.42f, 0.25f, 125f, 10f, 50f),
            ("model:extinguisher", "ext_back", 0.05f, 0.5f, -0.45f, 0f, 12f, 50f),
            ("model:toygun", "gun_mark", 0.469f, 0.335f, 0.809f, 215f, 18f, 50f),
            ("model:toygun", "gun_side", 0.75f, 0.2f, 0.12f, 270f, 5f, 40f),
            ("model:toygun", "gun_back", -0.5f, 0.35f, -0.5f, 45f, 20f, 45f),
            ("model:kart2", "kart_mark", 1.529f, 1.187f, 2.204f, 215f, 18f, 50f),
            ("model:kart2", "kart_rear", -1.6f, 1.1f, -2.3f, 35f, 18f, 50f),
            ("model:kart2", "kart_side", 2.9f, 0.6f, 0.0f, 270f, 6f, 50f),
            ("model:kart0", "kart0_front", 0.0f, 0.9f, 2.6f, 180f, 14f, 50f),
        };

        public static void RenderFromCommandLine()
        {
            try
            {
                string dir = Arg("-markshotdir") ?? Path.Combine(Directory.GetCurrentDirectory(), "Logs", "markshots");
                string set = Arg("-markset") ?? "all";
                Directory.CreateDirectory(dir);
                if (set == "all" || set == "lobby") RenderLobby(dir);
                if (set == "all" || set == "models") RenderModels(dir);
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        static void RenderLobby(string dir)
        {
            if (Arg("-nobuild") == null) MultiplayerBuilder.BuildLobbyForShots();
            EditorSceneManager.OpenScene(MultiplayerBuilder.LobbyScenePath, OpenSceneMode.Single);
            foreach (var v in Lobby)
                Save(dir, v.n, new CamPose { Pos = new Vector3(v.x, v.y, v.z), Yaw = v.yaw, Pitch = v.pitch, Fov = v.fov, Light = 2 });
            // fan rotor turned 36 degrees: every blade part must move with it
            var rotor = GameObject.Find("LobbyRoom/Lights/CeilingFan/Rotor");
            if (rotor != null)
            {
                var sp = rotor.GetComponent<LobbySpinner>();
                rotor.transform.Rotate(0f, 36f, 0f, Space.Self);
                var f = Lobby[Lobby.Length - 1];
                Save(dir, "fan_turned", new CamPose { Pos = new Vector3(f.x, f.y, f.z), Yaw = f.yaw, Pitch = f.pitch, Fov = f.fov, Light = 2 });
                Debug.Log("[MarkShots] rotor spinner=" + (sp != null) + " children=" + rotor.transform.childCount);
            }
            LiveViewRender.Dispose();
        }

        static void RenderModels(string dir)
        {
            string open = null;
            foreach (var v in Models)
            {
                if (open != v.id)
                {
                    LiveViewRender.Dispose();
                    var m = LiveViewModels.All.Find(e => e.Id == v.id);
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    LiveViewModels.Studio();
                    m.Build(new GameObject(m.Name).transform);
                    open = v.id;
                }
                Save(dir, v.n, new CamPose { Pos = new Vector3(v.x, v.y, v.z), Yaw = v.yaw, Pitch = v.pitch, Fov = v.fov, Light = 0 });
            }
            LiveViewRender.Dispose();
        }

        static void Save(string dir, string name, CamPose p)
        {
            var tex = LiveViewRender.Render(p, 1280, 893);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Debug.Log("[MarkShots] " + name);
        }

        static string Arg(string name)
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, name);
            return i >= 0 ? (i + 1 < a.Length ? a[i + 1] : "") : null;
        }
    }
}
