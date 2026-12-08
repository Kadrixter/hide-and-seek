using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Batch z-fighting report (<see cref="ZFightScan"/>, 4 mm) for the lobby, the dead lobby, the menu and the maps (garage,
    /// school, mall): -executeMethod HideAndSeek.Game.Editor.ZFightMapCheck.RunAll [-zfightTol 0.004] [-zfscenes Lobby,Game_School]
    /// [-zfsub] (every sub-mesh counts as its own surface) [-zfout FILE]. Lines start with [ZFightMap]. Each pair is tested
    /// with a raycast: when a collider stands in front of the overlap it is "hidden" (nobody sees it) and goes to the end; the
    /// visible ones come first, exact coplanar (&lt; 1 mm) before the near ones, biggest area first.
    /// </summary>
    public static class ZFightMapCheck
    {
        private const string Dir = "Assets/_Project/Game/Scenes/";

        private static readonly string[] Scenes = { "Lobby", "LobbyDead", "Game_ParkingGarage", "Game_School", "Game_Mall", "Menu" };

        private static readonly string[] ChunkPrefixes =
            { "Slab", "Walls_", "Columns_", "FloorMarkings_", "Signage_", "FloorFixtures_", "CeilingServices_", "Cages_", "Roof", "Ramps_", "Steps_" };

        private const int MaxLines = 250;

        private static string Arg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        [MenuItem("Tools/Mapy/Sprawdz Z-fighting scen")]
        public static void RunFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Run();
        }

        public static void RunAll()
        {
            Run();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        private static void Run()
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            float tol = 0.004f;
            if (Arg("-zfightTol") != null) float.TryParse(Arg("-zfightTol"), NumberStyles.Float, CultureInfo.InvariantCulture, out tol);
            var scenes = Arg("-zfscenes") != null ? Arg("-zfscenes").Split(',') : Scenes;
            bool allSub = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-zfsub") >= 0;
            var all = new StringBuilder();
            foreach (var name in scenes)
            {
                string s = Dir + name + ".unity";
                if (!File.Exists(s)) { all.AppendLine($"[ZFightMap] missing {s}"); continue; }
                EditorSceneManager.OpenScene(s, OpenSceneMode.Single);
                var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Cast<Renderer>().ToList();
                var t0 = System.DateTime.Now;
                var pairs = ZFightScan.Find(rends, tol, 2e-4f, r => allSub || System.Array.Exists(ChunkPrefixes, c => r.name.StartsWith(c)));
                Physics.SyncTransforms();
                var rows = pairs.Select(p => (p, vis: Exposed(p))).OrderBy(x => Rank(x.p, x.vis)).ThenByDescending(x => x.p.Area).ToList();
                int visible = rows.Count(x => x.vis), severe = rows.Count(x => Severe(x.p, x.vis));
                all.AppendLine($"[ZFightMap] {name}: {rends.Count} renderers, {pairs.Count} pairs within {tol * 1000f:0.0} mm, {visible} visible, {severe} SEVERE " +
                               $"(visible, gap < 1 mm, area >= 20 cm2) ({(System.DateTime.Now - t0).TotalSeconds:0.0} s)");
                foreach (var (p, vis) in rows.Take(MaxLines))
                    all.AppendLine($"[ZFightMap]   {(Severe(p, vis) ? "SEVERE" : vis ? "visible" : "hidden")} {ZFightScan.Describe(p)}");
            }
            string outPath = Arg("-zfout");
            if (outPath != null) File.WriteAllText(outPath, all.ToString());
            Debug.Log(all.ToString());
        }

        /// <summary>No collider stands within 25 cm in front of the overlap point and the point itself is not inside one (a mesh without a collider counts as visible).</summary>
        private static bool Exposed(ZFightScan.Pair p)
        {
            Vector3 n = p.Normal.normalized;
            Vector3 from = p.At + n * 0.25f;
            if (Physics.CheckSphere(from, 0.02f, ~0, QueryTriggerInteraction.Ignore)) return false; // the point in front is inside a wall / object
            if (!Physics.Raycast(from, -n, out var hit, 0.3f, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.distance > 0.24f;
        }

        private static bool Severe(ZFightScan.Pair p, bool visible) => visible && p.Gap < 0.001f && p.Area >= 0.002f;

        private static int Rank(ZFightScan.Pair p, bool visible) => (Severe(p, visible) ? 0 : visible ? 1 : 2) * 10 + (p.Gap < 0.001f ? 0 : p.Gap < 0.0025f ? 1 : 2);
    }
}
