using HideAndSeek.Core;
using HideAndSeek.Game.Net;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Scene of the abandoned school (map "szkola", console <c>world tp szkola</c>), built from <see cref="SchoolPlan"/>:
    /// four storeys of a U-shaped building round a courtyard, furnished and run down. Walk-around only: no tasks,
    /// lifts or round. Parts: SchoolMesh / SchoolShapes (batched geometry, prototypes), SchoolTextures / SchoolMats,
    /// SchoolParts (slabs, walls), SchoolOpenings (doors, windows), SchoolStairs, SchoolFurnish (the frame and the
    /// dispatch) with SchoolFurniture / SchoolFurniture2 (recipes) and the room files (Classrooms, Corridors, Library,
    /// Offices, Canteen, Gym, Aula, Basement, Basement2), SchoolDecay, SchoolYard, SchoolLights; SchoolShots renders
    /// previews without building the game.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public const string SchoolScenePath = SceneDir + "/" + NetSession.SchoolScene + ".unity";

        private static void BuildSchoolScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SchoolReset();
            SchoolMaterials();
            var root = new GameObject("School").transform;
            for (int f = SchoolPlan.Lowest; f <= SchoolPlan.Highest; f++)
            {
                string tag = f < 0 ? "B1" : "F" + f;
                _scFloor = f;
                _scRooms = SchoolPlan.Rooms(f);
                _scGaps = SchoolPlan.Gaps(_scRooms);
                _scProps = new GameObject(tag + "_Props").transform;
                _scProps.SetParent(root, false);
                _sGroup = tag + "_Shell";
                SchoolSlabs(_scRooms);
                SchoolWalls(_scRooms);
                _sGroup = tag + "_Detail";
                SchoolOpenings(_scRooms);
                SchoolFurnish(_scRooms);  // MultiplayerBuilder.SchoolFurnish.cs
                SchoolLights(_scRooms);   // MultiplayerBuilder.SchoolLights.cs
            }
            SchoolStairs();
            _scFloor = 0;
            _scProps = new GameObject("Yard_Props").transform;
            _scProps.SetParent(root, false);
            SchoolYard();                 // MultiplayerBuilder.SchoolYard.cs
            SchoolSpawns(root);
            SchoolFlush(root);
            SchoolPushOut(root); SchoolPushOut(root); SchoolUnstick(); // MultiplayerBuilder.SchoolCheck.cs: furniture stuck in walls
            SchoolCheckProps(root);       // log only
            SchoolSky(root);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.075f, 0.08f, 0.095f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.02f, 0.024f, 0.032f);
            RenderSettings.fogDensity = 0.016f;
            RenderSettings.reflectionIntensity = 0.15f;
            EditorSceneManager.SaveScene(scene, SchoolScenePath);
            SchoolBakeOcclusion(scene, root); // MultiplayerBuilder.SchoolPerf.cs
            var stats = new System.Text.StringBuilder();
            foreach (var kv in _sGroupVerts) stats.Append(' ').Append(kv.Key).Append('=').Append(kv.Value);
            Debug.Log($"[MultiplayerBuilder] School scene built: {root.GetComponentsInChildren<Transform>().Length} objects, {_sProtoCount} placed prototypes of {_sProtos.Count} kinds, {_sVerts} vertices (batched:{stats})");
        }

        /// <summary>Start points: the hiders spread over corridors and rooms of every storey, the seeker in the main hall.</summary>
        private static void SchoolSpawns(Transform root)
        {
            var t = new GameObject("Spawns").transform;
            t.SetParent(root, false);
            int n = 0;
            void Spawn(float x, float y, int floor, float yaw)
            {
                var go = new GameObject($"Spawn_{n++:00}");
                go.transform.SetParent(t, false);
                go.transform.SetPositionAndRotation(SchoolPlan.ToWorld(x, y, SchoolPlan.FloorY(floor) + 0.05f), Quaternion.Euler(0f, yaw, 0f));
                go.tag = GameLayers.SpawnPointTag;
            }
            // ground floor: corridors, the canteen, the gym, the courtyard
            Spawn(18f, 12f, 0, 90f); Spawn(75f, 12f, 0, 270f); Spawn(98f, 12f, 0, 270f); Spawn(8.5f, 29f, 0, 180f);
            Spawn(89f, 30f, 0, 180f); Spawn(93.5f, 67f, 0, 180f); Spawn(50f, 44f, 0, 0f); Spawn(16f, 72f, 0, 90f);
            // +1
            Spawn(30f, 12f, 1, 90f); Spawn(80f, 12f, 1, 270f); Spawn(12f, 45f, 1, 0f); Spawn(51f, 18.4f, 1, 90f); Spawn(89f, 36f, 1, 0f);
            // +2
            Spawn(20f, 12f, 2, 90f); Spawn(92f, 12f, 2, 270f); Spawn(12f, 50f, 2, 0f); Spawn(54f, 12f, 2, 0f); Spawn(95f, 60f, 2, 180f);
            // basement
            Spawn(20f, 12f, -1, 90f); Spawn(70f, 12f, -1, 270f); Spawn(15f, 30f, -1, 180f); Spawn(92f, 53.5f, -1, 90f);
            var seeker = new GameObject("SeekerSpawn");
            seeker.transform.SetParent(t, false);
            seeker.transform.SetPositionAndRotation(SchoolPlan.ToWorld(55f, 18f, 0.05f), Quaternion.Euler(0f, 0f, 0f));
        }
    }
}
