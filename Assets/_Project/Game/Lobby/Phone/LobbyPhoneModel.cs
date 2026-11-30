using HideAndSeek.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Scenery of the lobby phone by the exit door, built at runtime (no scene rebuild): a small dark wooden phone
    /// table with a lower shelf (phone book, notepad), the black bakelite rotary phone on it (sloped front with the
    /// dial: cream number plate, black finger wheel with 10 holes, chrome finger stop, cream centre label; two cradle
    /// forks on top), the straight line cord down to a cream wall socket. Table space: origin = floor under the middle
    /// of the table, +Z = into the room (the dial faces it), the wall is at -<see cref="WallGap"/>.
    /// </summary>
    public static class LobbyPhoneModel
    {
        public const float TableTop = 0.74f, WallGap = 0.2f;
        /// <summary>Phone base origin (bottom middle) in table space.</summary>
        public static readonly Vector3 BaseLocal = new Vector3(-0.03f, TableTop, 0.0f);
        /// <summary>Handset on the cradle (base space): origin and rotation (ear cup to the right, cups down).</summary>
        public static readonly Vector3 CradleLocal = new Vector3(0f, 0.153f, -0.035f);
        public static readonly Quaternion CradleRot = Quaternion.LookRotation(Vector3.down, Vector3.right);
        /// <summary>Where the coiled cord leaves the base (left side, base space) and its direction.</summary>
        public static readonly Vector3 GlandLocal = new Vector3(-0.112f, 0.035f, 0.035f);
        public static readonly Vector3 GlandDir = Vector3.left;

        public sealed class Parts
        {
            public Transform Root, Base, Dial;
        }

        private const int SubBody = 0, SubPlate = 1, SubDark = 2, SubChrome = 3;

        public static Parts Build(Transform parent, Vector3 floorPos, float yaw)
        {
            var root = new GameObject("LobbyPhone").transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(floorPos, Quaternion.Euler(0f, yaw, 0f));
            BuildTable(root);

            var bas = new GameObject("PhoneBase").transform;
            bas.SetParent(root, false);
            bas.localPosition = BaseLocal;
            Mesh(bas, BaseMesh(), Mats());
            var col = bas.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.07f, 0f);
            col.size = new Vector3(0.23f, 0.14f, 0.22f);

            // Finger wheel: its own object (it turns back a little when somebody dials... and shakes with the bell).
            var dial = new GameObject("Dial").transform;
            dial.SetParent(bas, false);
            dial.localPosition = DialCentre;
            dial.localRotation = Quaternion.LookRotation(DialAxis, Vector3.Cross(DialAxis, Vector3.right));
            Mesh(dial, DialMesh(), Mats());

            // Line cord: base back -> over the back edge of the table -> down the wall -> socket.
            var line = new PaMesh(1);
            Vector3 b = BaseLocal;
            line.Tube(new[]
            {
                b + new Vector3(0.02f, 0.03f, -0.1f), b + new Vector3(0.03f, 0.012f, -0.13f), new Vector3(0.05f, TableTop + 0.004f, -0.16f),
                new Vector3(0.07f, TableTop - 0.02f, -0.185f), new Vector3(0.1f, 0.55f, -WallGap + 0.006f), new Vector3(0.14f, 0.34f, -WallGap + 0.006f),
                new Vector3(0.16f, 0.3f, -WallGap + 0.012f),
            }, 0.0028f, 6, 0);
            var lineGo = new GameObject("LineCord").transform;
            lineGo.SetParent(root, false);
            Mesh(lineGo, line.ToMesh("PhoneLineCord"), new[] { Mats()[SubDark] });
            Part(root, new Vector3(0.16f, 0.3f, -WallGap + 0.012f), new Vector3(0.07f, 0.07f, 0.024f), PaMesh.Mat("PhoneSocket", new Color(0.86f, 0.83f, 0.74f), 0.35f));
            return new Parts { Root = root, Base = bas, Dial = dial };
        }

        // ================================================================ dial geometry (base space)

        /// <summary>Front slope of the body: from the bottom lip (z 0.106, y 0.032) up to the top edge (z 0.018, y 0.118).</summary>
        private static readonly Vector3 DialAxis = new Vector3(0f, 0.086f, 0.088f).normalized;
        private static readonly Vector3 DialCentre = new Vector3(0f, 0.075f, 0.062f) + DialAxis * 0.002f;

        private static Material[] _mats;

        private static Material[] Mats() => _mats ??= new[]
        {
            RotaryHandsetModel.Bakelite,
            PaMesh.Mat("DialPlate", new Color(0.88f, 0.85f, 0.76f), 0.4f),
            PaMesh.Mat("PhoneDark", new Color(0.012f, 0.012f, 0.013f), 0.25f),
            PaMesh.Mat("PhoneChrome", new Color(0.8f, 0.8f, 0.82f), 0.85f, 0.9f),
        };

        private static Mesh BaseMesh()
        {
            var m = new PaMesh(4);
            // Side profile (z, y - 0.06), counter-clockwise: flat bottom, sloped front, rounded top and back.
            var side = new System.Collections.Generic.List<Vector2>
            {
                new(-0.1f, -0.06f), new(0.1f, -0.06f), new(0.106f, -0.028f), new(0.018f, 0.058f), new(-0.03f, 0.064f),
                new(-0.082f, 0.062f), new(-0.104f, 0.032f), new(-0.108f, -0.04f),
            };
            m.Pebble(side, PaMesh.SlabRings(-0.112f, 0.112f, 0.02f, 4), new Vector3(0f, 0.06f, 0f), Vector3.forward, Vector3.up, Vector3.left, SubBody);
            // Felt feet ring (dark band at the bottom).
            m.Box(new Vector3(0f, 0.003f, 0f), new Vector3(0.2f, 0.006f, 0.19f), Quaternion.identity, SubDark);
            // Cradle forks: two posts with a saddle (front and back prong) each.
            foreach (float x in new[] { -0.048f, 0.048f })
            {
                m.Pebble(PaMesh.RoundRect(0.011f, 0.017f, 0.006f, 3), PaMesh.SlabRings(0.11f, 0.148f, 0.005f, 2), new Vector3(x, 0f, -0.035f), Vector3.right, Vector3.forward, Vector3.up, SubBody);
                foreach (float dz in new[] { -0.019f, 0.019f })
                    m.Pebble(PaMesh.RoundRect(0.009f, 0.0045f, 0.004f, 2), PaMesh.SlabRings(0.14f, 0.166f, 0.004f, 2), new Vector3(x, 0f, -0.035f + dz), Vector3.right, Vector3.forward, Vector3.up, SubBody);
            }
            // Hook-switch plunger between the forks.
            m.Lathe(new Vector3(0f, 0.12f, -0.035f), Vector3.up, new[] { new Vector2(0.007f, 0f), new Vector2(0.007f, 0.016f), new Vector2(0.005f, 0.019f), new Vector2(0f, 0.0195f) }, 12, SubChrome);
            // Strain relief of the coiled cord (left side) and of the line cord (back).
            m.Lathe(GlandLocal + Vector3.right * 0.006f, GlandDir, new[] { new Vector2(0.0075f, 0f), new Vector2(0.0062f, 0.008f), new Vector2(0.004f, 0.012f), new Vector2(0f, 0.0125f) }, 10, SubBody);
            m.Lathe(new Vector3(0.02f, 0.03f, -0.096f), Vector3.back, new[] { new Vector2(0.0065f, 0f), new Vector2(0.005f, 0.009f), new Vector2(0f, 0.0095f) }, 10, SubBody);
            return m.ToMesh("RotaryPhoneBase");
        }

        /// <summary>Dial in its own space: +Z = out of the slope, +Y = up the slope.</summary>
        private static Mesh DialMesh()
        {
            var m = new PaMesh(4);
            var circle = PaMesh.RoundRect(1f, 1f, 0.999f, 10);
            System.Collections.Generic.List<Vector2> Circle(float r)
            {
                var c = new System.Collections.Generic.List<Vector2>(circle.Count);
                foreach (var p in circle) c.Add(p * r);
                return c;
            }
            // Recess ring in the body, cream number plate, black finger wheel on top.
            m.Pebble(Circle(0.05f), PaMesh.SlabRings(-0.003f, 0.0005f, 0.0012f, 2), Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, SubDark);
            m.Pebble(Circle(0.047f), PaMesh.SlabRings(-0.001f, 0.0015f, 0.0008f, 1), Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, SubPlate);
            m.Pebble(Circle(0.0455f), PaMesh.SlabRings(0.0015f, 0.0055f, 0.0014f, 2), Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, SubBody);
            // 10 finger holes (the cream plate shows through) with a dark rim; 1 at the top right, 0 near the finger stop.
            for (int i = 0; i < 10; i++)
            {
                float a = (60f - i * 30f) * Mathf.Deg2Rad;
                Vector3 c = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.0325f;
                m.Pebble(Circle(0.0088f), PaMesh.SlabRings(0.0054f, 0.0058f, 0.0002f, 1), c, Vector3.right, Vector3.up, Vector3.forward, SubDark);
                m.Pebble(Circle(0.0074f), PaMesh.SlabRings(0.0056f, 0.006f, 0.0002f, 1), c, Vector3.right, Vector3.up, Vector3.forward, SubPlate);
                // Number mark: a tiny dark bar in every hole.
                m.Box(c + new Vector3(0f, 0f, 0.0061f), new Vector3(0.0012f, 0.0042f, 0.0003f), Quaternion.Euler(0f, 0f, i * 17f), SubDark);
            }
            // Centre label + its dark ring.
            m.Pebble(Circle(0.0165f), PaMesh.SlabRings(0.0054f, 0.0064f, 0.0003f, 1), Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, SubDark);
            m.Pebble(Circle(0.0145f), PaMesh.SlabRings(0.0058f, 0.0068f, 0.0004f, 1), Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, SubPlate);
            m.Pebble(Circle(0.0035f), PaMesh.SlabRings(0.0066f, 0.0072f, 0.0002f, 1), Vector3.zero, Vector3.right, Vector3.up, Vector3.forward, SubChrome);
            // Finger stop: chrome hook at about 4 o'clock, just outside the wheel.
            float fa = -62f * Mathf.Deg2Rad;
            Vector3 fs = new Vector3(Mathf.Cos(fa), Mathf.Sin(fa), 0f) * 0.044f;
            m.Box(fs + new Vector3(0f, 0f, 0.006f), new Vector3(0.0045f, 0.016f, 0.004f), Quaternion.Euler(0f, 0f, -62f), SubChrome);
            return m.ToMesh("RotaryDial");
        }

        // ================================================================ table

        private static void BuildTable(Transform root)
        {
            var wood = PaMesh.Mat("PhoneTableWood", new Color(0.24f, 0.13f, 0.07f), 0.45f);
            const float w = 0.46f, d = 0.34f, legH = TableTop - 0.03f, leg = 0.034f;
            var top = Part(root, new Vector3(0f, TableTop - 0.015f, 0f), new Vector3(w, 0.03f, d), wood);
            top.gameObject.AddComponent<BoxCollider>();
            Part(root, new Vector3(0f, TableTop - 0.05f, 0f), new Vector3(w - 0.05f, 0.05f, d - 0.05f), wood); // apron
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * (w * 0.5f - 0.035f), z = (i < 2 ? -1f : 1f) * (d * 0.5f - 0.035f);
                Part(root, new Vector3(x, legH * 0.5f, z), new Vector3(leg, legH, leg), wood);
            }
            var shelf = Part(root, new Vector3(0f, 0.2f, 0f), new Vector3(w - 0.04f, 0.022f, d - 0.04f), wood);
            shelf.gameObject.AddComponent<BoxCollider>();
            // Phone book (yellow) + a thinner red one on the shelf, notepad + pencil on the top.
            Part(root, new Vector3(-0.06f, 0.236f, 0.01f), new Vector3(0.22f, 0.05f, 0.28f), PaMesh.Mat("PhoneBook", new Color(0.93f, 0.76f, 0.12f), 0.3f)).localRotation = Quaternion.Euler(0f, 6f, 0f);
            Part(root, new Vector3(0.11f, 0.222f, -0.02f), new Vector3(0.15f, 0.022f, 0.21f), PaMesh.Mat("PhoneBookRed", new Color(0.62f, 0.12f, 0.1f), 0.3f)).localRotation = Quaternion.Euler(0f, -9f, 0f);
            Part(root, new Vector3(0.155f, TableTop + 0.004f, 0.06f), new Vector3(0.1f, 0.008f, 0.14f), PaMesh.Mat("PhoneNotepad", new Color(0.93f, 0.92f, 0.86f), 0.2f)).localRotation = Quaternion.Euler(0f, -14f, 0f);
            Part(root, new Vector3(0.15f, TableTop + 0.012f, 0.06f), new Vector3(0.008f, 0.008f, 0.15f), PaMesh.Mat("PhonePencil", new Color(0.95f, 0.62f, 0.1f), 0.4f)).localRotation = Quaternion.Euler(0f, 24f, 0f);
        }

        private static Transform Part(Transform parent, Vector3 lp, Vector3 size, Material m)
        {
            var g = new GameObject("Part");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = size;
            g.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            g.AddComponent<MeshRenderer>().sharedMaterial = m;
            return g.transform;
        }

        private static void Mesh(Transform t, Mesh mesh, Material[] mats)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
    }
}
