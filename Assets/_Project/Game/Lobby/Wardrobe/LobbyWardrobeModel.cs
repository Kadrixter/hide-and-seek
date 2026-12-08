using System.Collections.Generic;
using HideAndSeek.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The lobby wardrobe, built at runtime (no scene rebuild) in the garage style: a two-door steel clothes locker
    /// painted olive, on a black plinth. The right door is shut (vent slots, chrome handle, "SZAFA" name plate), the
    /// left one stands wide open with a mirror on its inside; behind it hang shirts and a coat on a chrome rail under a
    /// shelf of folded clothes, sneakers stand on the floor of it, and a traffic cone stands beside it (the wardrobe's
    /// funniest hat). A rubber mat in front marks where the player stands. Local space: origin = floor under the middle
    /// of the cabinet, +Z = out of the doors, the back is against the wall.
    /// </summary>
    public static class LobbyWardrobeModel
    {
        public const float W = 0.96f, D = 0.56f, H = 2.0f;
        const float T = 0.025f;

        public sealed class Parts
        {
            public Transform Root, OpenDoor, ShutDoor;
        }

        static Material paint, dark, chrome, mirror, inside, orange, white;
        static Material[] cloth;

        static void Mats()
        {
            if (paint != null) return;
            paint = PaMesh.Mat("WardrobePaint", new Color(0.29f, 0.33f, 0.24f), 0.38f, 0.25f);
            dark = PaMesh.Mat("WardrobeDark", new Color(0.05f, 0.05f, 0.055f), 0.3f, 0.2f);
            chrome = PaMesh.Mat("WardrobeChrome", new Color(0.82f, 0.83f, 0.85f), 0.85f, 0.9f);
            mirror = PaMesh.Mat("WardrobeMirror", new Color(0.75f, 0.8f, 0.82f), 0.97f, 1f);
            inside = PaMesh.Mat("WardrobeInside", new Color(0.16f, 0.17f, 0.14f), 0.25f, 0.1f);
            orange = PaMesh.Mat("WardrobeCone", new Color(0.95f, 0.38f, 0.08f), 0.45f);
            white = PaMesh.Mat("WardrobeWhite", new Color(0.92f, 0.92f, 0.9f), 0.5f);
            cloth = new[]
            {
                PaMesh.Mat("WardrobeClothRed", new Color(0.66f, 0.14f, 0.12f), 0.15f),
                PaMesh.Mat("WardrobeClothBlue", new Color(0.13f, 0.27f, 0.55f), 0.15f),
                PaMesh.Mat("WardrobeClothYellow", new Color(0.85f, 0.68f, 0.12f), 0.15f),
                PaMesh.Mat("WardrobeClothGray", new Color(0.45f, 0.47f, 0.5f), 0.15f),
                PaMesh.Mat("WardrobeClothGreen", new Color(0.18f, 0.42f, 0.2f), 0.15f),
            };
        }

        /// <summary>Bevelled boxes grouped by material, one mesh per material and transform.</summary>
        sealed class Bev
        {
            readonly Dictionary<Material, KlocekMeshBuilder> parts = new Dictionary<Material, KlocekMeshBuilder>();

            public void Box(Material m, float cx, float cy, float cz, float w, float h, float d, float bevel = 0.006f)
            {
                if (!parts.TryGetValue(m, out var b)) parts[m] = b = new KlocekMeshBuilder();
                b.Box(new Vector3(cx, cy, cz), new Vector3(w, h, d), bevel, Vector2.zero);
            }

            public void Emit(Transform t, string name)
            {
                foreach (var kv in parts)
                {
                    var go = new GameObject(name + "_" + kv.Key.name);
                    go.transform.SetParent(t, false);
                    go.AddComponent<MeshFilter>().sharedMesh = kv.Value.ToMesh(name + "_" + kv.Key.name);
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = kv.Key;
                    r.lightProbeUsage = LightProbeUsage.BlendProbes;
                    r.reflectionProbeUsage = kv.Key == mirror || kv.Key == chrome ? ReflectionProbeUsage.BlendProbes : ReflectionProbeUsage.Off;
                }
            }
        }

        public static Parts Build(Transform parent, Vector3 floorPos, float yaw)
        {
            Mats();
            var root = new GameObject("LobbyWardrobe").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));

            var b = new Bev();
            float hw = W * 0.5f, hd = D * 0.5f;
            // Carcass.
            b.Box(dark, 0f, 0.04f, -0.01f, W - 0.04f, 0.08f, D - 0.06f, 0.01f);
            b.Box(paint, 0f, 0.09f, 0f, W, 0.02f, D, 0.004f);
            b.Box(paint, hw - T * 0.5f, 1.04f, 0f, T, 1.92f, D, 0.006f);
            b.Box(paint, -hw + T * 0.5f, 1.04f, 0f, T, 1.92f, D, 0.006f);
            b.Box(paint, 0f, H - 0.01f, 0f, W, 0.02f, D, 0.004f);
            b.Box(paint, 0f, H + 0.012f, 0f, W + 0.02f, 0.025f, D + 0.02f, 0.008f);
            b.Box(inside, 0f, 1.04f, -hd + T * 0.5f, W - 2f * T, 1.9f, T, 0.004f);
            b.Box(paint, 0f, 1.04f, 0f, 0.02f, 1.9f, D - 0.04f, 0.004f);
            // Inside of the open half: shelf, rail, clothes on hangers, folded clothes, shoes.
            float lx = -hw * 0.5f;
            b.Box(inside, lx, 1.86f, 0f, hw - T, 0.02f, D - 0.06f, 0.004f);
            b.Box(chrome, lx, 1.74f, 0f, hw - T, 0.02f, 0.02f, 0.008f);
            float[] hx = { -0.41f, -0.33f, -0.25f, -0.17f, -0.09f };
            float[] len = { 0.62f, 0.58f, 0.95f, 0.6f, 0.55f };
            for (int i = 0; i < hx.Length; i++)
            {
                b.Box(chrome, hx[i], 1.715f, 0f, 0.012f, 0.03f, 0.3f, 0.004f);
                b.Box(cloth[i % cloth.Length], hx[i], 1.70f - len[i] * 0.5f, 0f, 0.045f, len[i], 0.36f, 0.015f);
                b.Box(cloth[i % cloth.Length], hx[i], 1.66f - 0.12f, 0f, 0.05f, 0.08f, 0.42f, 0.015f);
            }
            b.Box(cloth[0], lx - 0.08f, 1.90f, 0.04f, 0.17f, 0.06f, 0.22f, 0.012f);
            b.Box(cloth[1], lx + 0.1f, 1.89f, 0.03f, 0.16f, 0.045f, 0.22f, 0.012f);
            b.Box(cloth[3], lx + 0.1f, 1.935f, 0.03f, 0.15f, 0.045f, 0.2f, 0.012f);
            b.Box(white, lx - 0.08f, 0.14f, 0.08f, 0.1f, 0.08f, 0.24f, 0.015f);
            b.Box(white, lx + 0.06f, 0.14f, 0.06f, 0.1f, 0.08f, 0.24f, 0.015f);
            b.Box(cloth[0], lx - 0.08f, 0.165f, 0.06f, 0.104f, 0.05f, 0.2f, 0.012f);
            b.Box(cloth[0], lx + 0.06f, 0.165f, 0.04f, 0.104f, 0.05f, 0.2f, 0.012f);
            // Traffic cone on the floor beside the shut half (on top it stood right behind the head in the editor
            // camera and read as part of the hat).
            float cx = hw + 0.2f, cz = 0.02f;
            b.Box(orange, cx, 0.015f, cz, 0.3f, 0.03f, 0.3f, 0.008f);
            float[] tw = { 0.19f, 0.16f, 0.13f, 0.1f, 0.075f, 0.05f };
            for (int i = 0; i < tw.Length; i++)
                b.Box(i == 1 || i == 3 ? white : orange, cx, 0.06f + i * 0.06f, cz, tw[i], 0.06f, tw[i], 0.01f);
            // Rubber mat in front.
            b.Box(dark, 0f, 0.006f, hd + 0.38f, 0.86f, 0.012f, 0.66f, 0.004f);
            b.Emit(root, "Wardrobe");

            var body = root.gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0f, H * 0.5f, 0f);
            body.size = new Vector3(W, H, D);
            var cone = root.gameObject.AddComponent<BoxCollider>();
            cone.center = new Vector3(cx, 0.2f, cz);
            cone.size = new Vector3(0.26f, 0.4f, 0.26f);

            // Shut right door (local +X half).
            var shut = new GameObject("ShutDoor").transform;
            shut.SetParent(root, false);
            shut.localPosition = new Vector3(hw - 0.005f, 0f, hd + 0.012f);
            var s = new Bev();
            float dw = hw - 0.012f;
            s.Box(paint, -dw * 0.5f, 1.04f, 0f, dw, 1.88f, 0.02f, 0.006f);
            for (int i = 0; i < 6; i++)
            {
                s.Box(dark, -dw * 0.5f, 1.72f + i * 0.035f, 0.011f, 0.26f, 0.012f, 0.004f, 0.002f);
                s.Box(dark, -dw * 0.5f, 0.28f + i * 0.035f, 0.011f, 0.26f, 0.012f, 0.004f, 0.002f);
            }
            s.Box(chrome, -dw + 0.045f, 1.05f, 0.025f, 0.022f, 0.17f, 0.022f, 0.008f);
            s.Box(chrome, -dw + 0.045f, 1.13f, 0.016f, 0.03f, 0.02f, 0.02f, 0.006f);
            s.Box(chrome, -dw + 0.045f, 0.97f, 0.016f, 0.03f, 0.02f, 0.02f, 0.006f);
            s.Box(white, -dw * 0.5f, 1.52f, 0.0115f, 0.2f, 0.07f, 0.004f, 0.002f);
            s.Emit(shut, "ShutDoor");
            var label = new GameObject("Label").transform;
            label.SetParent(shut, false);
            label.localPosition = new Vector3(-dw * 0.5f, 1.52f, 0.0145f);
            label.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var tm = label.gameObject.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontStyle = FontStyle.Bold;
            tm.text = "SZAFA";
            tm.fontSize = 64;
            tm.characterSize = 0.0105f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.12f, 0.12f, 0.12f);
            WorldText.Setup(tm, new Vector2(0.18f, 0.06f)); // depth-tested, fits the plate

            // Open left door: hinged on the left front edge, swung 110 degrees out; the mirror on its inside looks at the mat.
            var open = new GameObject("OpenDoor").transform;
            open.SetParent(root, false);
            open.localPosition = new Vector3(-hw + 0.005f, 0f, hd + 0.012f);
            open.localRotation = Quaternion.Euler(0f, -110f, 0f);
            var o = new Bev();
            o.Box(paint, dw * 0.5f, 1.04f, 0f, dw, 1.88f, 0.02f, 0.006f);
            o.Box(chrome, dw * 0.5f, 1.2f, -0.012f, 0.37f, 1.14f, 0.006f, 0.003f);
            o.Box(mirror, dw * 0.5f, 1.2f, -0.0155f, 0.35f, 1.12f, 0.004f, 0.001f);
            o.Box(chrome, dw - 0.045f, 1.05f, 0.025f, 0.022f, 0.17f, 0.022f, 0.008f);
            for (int i = 0; i < 6; i++)
                o.Box(dark, dw * 0.5f, 0.28f + i * 0.035f, 0.011f, 0.26f, 0.012f, 0.004f, 0.002f);
            o.Emit(open, "OpenDoor");
            var dc = open.gameObject.AddComponent<BoxCollider>();
            dc.center = new Vector3(dw * 0.5f, 1.04f, 0f);
            dc.size = new Vector3(dw, 1.88f, 0.03f);

            return new Parts { Root = root, OpenDoor = open, ShutDoor = shut };
        }
    }
}
