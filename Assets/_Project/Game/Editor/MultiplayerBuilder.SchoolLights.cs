using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: light. Every room has its strip-light fittings, almost all dead; the few that still work
    /// (<see cref="SchoolLit"/>) are spots pointing down with shadows, so they do not shine through the slabs. Outside:
    /// weak moonlight (a directional light with shadows) on the courtyard and through the windows.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>Working lamps: storey, plan x / y, warm colour, flickering (0 = steady, 1 = unstable, 2 = dying).</summary>
        private static readonly (int floor, float x, float y, bool warm, int flicker)[] SchoolLit =
        {
            (0, 55f, 19.5f, false, 0), (0, 28f, 12f, false, 1), (0, 80f, 12f, false, 0), (0, 12f, 30f, true, 0), (0, 89f, 36f, false, 2),
            (0, 12f, 61f, false, 1), (0, 101f, 23f, true, 0),
            (1, 18f, 12f, false, 0), (1, 66f, 12f, false, 1), (1, 12f, 40f, false, 0), (1, 51f, 19.5f, true, 0), (1, 101f, 30f, false, 2),
            (2, 16f, 12f, false, 1), (2, 98f, 12f, false, 0), (2, 12f, 62f, true, 0), (2, 54f, 3.5f, true, 0), (2, 101f, 38f, true, 2),
            (-1, 30f, 12f, true, 1), (-1, 66f, 12f, true, 0), (-1, 22f, 4.5f, true, 0), (-1, 92f, 54f, false, 1), (-1, 12f, 61f, true, 0),
            (-1, 12f, 27f, false, 2),
        };

        private static void SchoolLampOff() => SchoolLamp(SM.LampOff);
        private static void SchoolLampOn() => SchoolLamp(SM.LampOn);
        private static void SchoolLampWarm() => SchoolLamp(SM.LampWarm);

        /// <summary>A strip-light fitting hanging from the ceiling (origin = the ceiling, long side along X).</summary>
        private static void SchoolLamp(Material tube)
        {
            SB(SM.Metal, 0f, -0.045f, 0f, 1.3f, 0.07f, 0.2f);
            SCyl(tube, new Vector3(-0.6f, -0.1f, -0.05f), new Vector3(0.6f, -0.1f, -0.05f), 0.02f, 6);
            SCyl(tube, new Vector3(-0.6f, -0.1f, 0.05f), new Vector3(0.6f, -0.1f, 0.05f), 0.02f, 6);
        }

        private static void SchoolLights(List<SchoolRoom> rooms)
        {
            var lit = new List<Vector2>();
            foreach (var l in SchoolLit)
            {
                if (l.floor != _scFloor) continue;
                var room = SchoolPlan.Neighbour(rooms, l.x, l.y, null);
                float ceil = room != null ? SchoolCeilY(room) - SchoolPlan.FloorY(_scFloor) : SchoolPlan.FloorH - SchoolPlan.Slab;
                bool alongX = room == null || room.R.width >= room.R.height;
                var go = l.warm ? Put(SchoolLampWarm, l.x, l.y, alongX ? 0f : 90f, ceil) : Put(SchoolLampOn, l.x, l.y, alongX ? 0f : 90f, ceil);
                go.isStatic = false;
                var light = SchoolSpot("Lamp", SP(l.x, l.y, ceil - 0.16f), l.warm ? new Color(1f, 0.8f, 0.55f) : new Color(0.75f, 0.86f, 1f), 2.6f, 10f, 142f);
                if (l.flicker > 0) SchoolFlicker(light, go.GetComponent<Renderer>(), l.flicker == 2, l.warm, lit.Count + _scFloor * 10 + 20);
                lit.Add(new Vector2(l.x, l.y));
            }
            foreach (var r in rooms)
            {
                if (r.Kind == SchoolKind.Stair || r.Kind == SchoolKind.Deck || r.Kind == SchoolKind.Roof || r.Use == SchoolUse.Tunnel || r.Use == SchoolUse.Gym) continue;
                float ceil = SchoolCeilY(r) - SchoolPlan.FloorY(_scFloor);
                bool alongX = r.R.width >= r.R.height;
                int nx = Mathf.Max(1, Mathf.RoundToInt(r.R.width / 6.5f)), ny = Mathf.Max(1, Mathf.RoundToInt(r.R.height / 6.5f));
                for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    float x = r.R.xMin + r.R.width * (i + 0.5f) / nx, y = r.R.yMin + r.R.height * (j + 0.5f) / ny, h = SchoolHash(x, y, 5);
                    bool taken = h < 0.1f;
                    foreach (var p in lit) taken |= Vector2.Distance(p, new Vector2(x, y)) < 3f;
                    if (taken) continue;
                    var go = Put(SchoolLampOff, x, y, alongX ? 0f : 90f, ceil);
                    if (h > 0.9f)
                    {
                        // hanging by one end
                        go.transform.rotation = Quaternion.Euler(0f, alongX ? 0f : 90f, 24f);
                        go.transform.position += Vector3.down * 0.27f;
                    }
                }
            }
        }

        private static Light SchoolSpot(string name, Vector3 pos, Color c, float intensity, float range, float angle)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(_scProps, false);
            l.transform.SetPositionAndRotation(pos, Quaternion.Euler(90f, 0f, 0f));
            l.type = LightType.Spot;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.6f;
            l.range = range;
            l.intensity = intensity;
            l.color = c;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.9f;
            l.shadowBias = 0.05f;
            l.shadowNearPlane = 0.3f;
            return l;
        }

        /// <summary>The broken-lamp flicker of the garage map (HideAndSeek.Map.FlickeringLight) - found by name, that assembly is not referenced here.</summary>
        private static void SchoolFlicker(Light light, Renderer lamp, bool dying, bool warm, int seed)
        {
            var type = System.Type.GetType("HideAndSeek.Map.FlickeringLight, HideAndSeek.Map");
            var configure = type?.GetMethod("Configure");
            var pattern = type?.GetNestedType("Pattern");
            if (configure == null || pattern == null) return;
            var comp = light.gameObject.AddComponent(type);
            var emission = warm ? new Color(1f, 0.78f, 0.48f) : new Color(0.75f, 0.88f, 1f);
            configure.Invoke(comp, new object[] { System.Enum.ToObject(pattern, dying ? 1 : 0), light.intensity, lamp, emission, seed });
        }

        /// <summary>Moonlight from the south-east: over the gym onto the courtyard and into the windows facing it.</summary>
        private static void SchoolSky(Transform root)
        {
            var l = new GameObject("Moonlight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.rotation = Quaternion.LookRotation(new Vector3(-0.42f, -0.62f, 0.5f));
            l.type = LightType.Directional;
            l.color = new Color(0.6f, 0.7f, 1f);
            l.intensity = 0.95f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 1f;
            l.shadowBias = 0.06f;
            l.shadowNormalBias = 0.5f;
        }
    }
}
