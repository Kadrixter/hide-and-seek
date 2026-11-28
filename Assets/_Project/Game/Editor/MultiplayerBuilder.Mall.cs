using System.Collections.Generic;
using HideAndSeek.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Scene of the abandoned shopping mall (<see cref="MallPlan"/>), first walkable shell: slabs with the atria and
    /// stairwell holes, room walls with their doors and shop fronts, railings round the atria, four staircases, four
    /// escalators (standing), shop signs, sparse lights, spawn points. No tasks, lifts, props or textures yet.
    /// Parts: <c>MultiplayerBuilder.MallParts.cs</c> (walls, slabs), <c>MultiplayerBuilder.MallStairs.cs</c>.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        public const string MallScenePath = SceneDir + "/" + MallPlan.SceneName + ".unity";

        private static Material _mallFloor, _mallWall, _mallAnchor, _mallStair, _mallRail, _mallStep, _mallGround, _mallRoof;

        private static Material MallMat(string name, Color c, float smooth = 0.15f, float metallic = 0f) => Mat(name, c, null, smooth, Vector2.one, metallic);

        private static void BuildMallScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _mallFloor = MallMat("MallFloor", new Color(0.52f, 0.51f, 0.48f), 0.35f);
            _mallWall = MallMat("MallWall", new Color(0.66f, 0.64f, 0.59f));
            _mallAnchor = MallMat("MallAnchorWall", new Color(0.5f, 0.53f, 0.5f));
            _mallStair = MallMat("MallStair", new Color(0.42f, 0.42f, 0.43f), 0.1f);
            _mallRail = MallMat("MallRail", new Color(0.16f, 0.2f, 0.22f), 0.6f, 0.6f);
            _mallStep = MallMat("MallEscalatorStep", new Color(0.1f, 0.1f, 0.11f), 0.4f, 0.7f);
            _mallGround = MallMat("MallGround", new Color(0.16f, 0.16f, 0.17f), 0.05f);
            _mallRoof = MallMat("MallRoofDeck", new Color(0.3f, 0.3f, 0.31f), 0.05f);

            var root = new GameObject("Mall").transform;
            // The ground all round (nobody falls for ever after leaving the building).
            var ground = Box("Ground", root, new Vector3(0f, -MallPlan.Slab - 0.25f, 0f), new Vector3(500f, 0.5f, 400f), _mallGround);
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            for (int f = 0; f < MallPlan.Floors; f++)
            {
                var ft = new GameObject("Floor" + f).transform;
                ft.SetParent(root, false);
                var rooms = MallPlan.Rooms(f);
                MallSlab(ft, f, f == 0 ? new List<Rect>() : MallPlan.Holes(f), rooms);
                MallWalls(ft, f, rooms);
                if (f > 0) MallRailings(ft, f);
                MallSigns(ft, f, rooms);
                MallLights(ft, f);
            }
            MallRoof(root);
            MallStairs(root);     // MultiplayerBuilder.MallStairs.cs
            MallEscalators(root);
            MallSpawns(root);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.16f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(0.03f, 0.035f, 0.04f);
            RenderSettings.fogDensity = 0.006f;
            RenderSettings.reflectionIntensity = 0.2f;
            EditorSceneManager.SaveScene(scene, MallScenePath);
            Debug.Log($"[MultiplayerBuilder] Mall scene built: {root.GetComponentsInChildren<Transform>().Length} objects");
        }

        /// <summary>Shop names over the fronts (white letters on the wall above the opening).</summary>
        private static void MallSigns(Transform parent, int floor, List<MallRoom> rooms)
        {
            float y = MallPlan.FloorY(floor) + 3.9f;
            foreach (var r in rooms)
            {
                if (string.IsNullOrEmpty(r.Sign)) continue;
                Vector3 pos;
                Quaternion rot;
                float off = 0.03f, mid, width;
                switch (r.Front)
                {
                    case 'S': mid = r.R.center.x; width = r.R.width; pos = MallPlan.ToWorld(mid, r.R.yMax + off, y); rot = Quaternion.identity; break;
                    case 'N': mid = r.R.center.x; width = r.R.width; pos = MallPlan.ToWorld(mid, r.R.yMin - off, y); rot = Quaternion.Euler(0f, 180f, 0f); break;
                    case 'E': width = 14f; pos = MallPlan.ToWorld(r.R.xMax + off, 45f, y); rot = Quaternion.Euler(0f, -90f, 0f); break;
                    default: width = 14f; pos = MallPlan.ToWorld(r.R.xMin - off, 45f, y); rot = Quaternion.Euler(0f, 90f, 0f); break;
                }
                var t = Label3D("Sign_" + r.Name, parent, pos, rot, r.Sign, new Color(0.92f, 0.9f, 0.82f, 0.9f), 0.07f, new Vector2(Mathf.Min(width - 5f, 9f), 0.75f));
                t.gameObject.isStatic = false;
            }
        }

        /// <summary>Sparse lights that still work: the alley, the anchor stores, the service corridors; daylight falls into the atria.</summary>
        private static void MallLights(Transform parent, int floor)
        {
            float y = MallPlan.FloorY(floor) + 4.1f;
            var cold = new Color(0.72f, 0.82f, 1f);
            var warm = new Color(1f, 0.82f, 0.6f);
            foreach (float x in new[] { 47f, 85f, 121f })
                PointLight("AlleyLight", parent, MallPlan.ToWorld(x, 45f, y), cold, 2f, 22f);
            foreach (float x in new[] { 60f, 104f })
            {
                PointLight("ServiceLight", parent, MallPlan.ToWorld(x, 3f, y - 0.6f), warm, 1.5f, 15f);
                PointLight("ServiceLight", parent, MallPlan.ToWorld(x, 87f, y - 0.6f), warm, 1.5f, 15f);
            }
            if (floor < 2)
            {
                foreach (float py in new[] { 28f, 58f })
                {
                    PointLight("AnchorLight", parent, MallPlan.ToWorld(21f, py, y), cold, 1.8f, 26f);
                    PointLight("AnchorLight", parent, MallPlan.ToWorld(138f, py, y), cold, 1.8f, 24f);
                }
            }
            if (floor != MallPlan.Floors - 1) return;
            // Daylight through the skylights: a wide spot from above each atrium, reaching the ground floor.
            foreach (var a in new[] { MallPlan.AtriumA, MallPlan.AtriumB })
            {
                var l = new GameObject("Skylight").AddComponent<Light>();
                l.transform.SetParent(parent, false);
                l.transform.SetPositionAndRotation(MallPlan.ToWorld(a.center.x, a.center.y, MallPlan.Floors * MallPlan.FloorH + 9f), Quaternion.Euler(90f, 0f, 0f));
                l.type = LightType.Spot;
                l.spotAngle = 62f;
                l.range = 30f;
                l.intensity = 2.6f;
                l.color = new Color(0.8f, 0.88f, 1f);
                l.shadows = LightShadows.None;
            }
        }

        /// <summary>Start points: the hiders along the alley on every storey, the seeker at the west entrance.</summary>
        private static void MallSpawns(Transform root)
        {
            var t = new GameObject("Spawns").transform;
            t.SetParent(root, false);
            int n = 0;
            void Spawn(float x, float y, int floor, float yaw)
            {
                var go = new GameObject($"Spawn_{n++:00}");
                go.transform.SetParent(t, false);
                go.transform.SetPositionAndRotation(MallPlan.ToWorld(x, y, MallPlan.FloorY(floor) + 0.05f), Quaternion.Euler(0f, yaw, 0f));
                go.tag = GameLayers.SpawnPointTag;
            }
            foreach (float x in new[] { 46f, 76f, 85f, 94f, 122f }) Spawn(x, 45f, 0, 90f);
            foreach (float x in new[] { 48f, 85f, 120f })
            {
                Spawn(x, 37.4f, 1, 90f);
                Spawn(x, 52.6f, 2, -90f);
            }
            var seeker = new GameObject("SeekerSpawn");
            seeker.transform.SetParent(t, false);
            seeker.transform.SetPositionAndRotation(MallPlan.ToWorld(21f, 80f, 0.05f), Quaternion.Euler(0f, 0f, 0f));
        }
    }
}
