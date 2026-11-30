using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Handset of the black rotary desk phone in the lobby (glossy bakelite): a bowed handle between the round ear cup
    /// and the slightly tilted mouth cup, both cups with a pierced cap, a rubber sleeve where the coiled cord leaves the
    /// mouth end. Handset space: origin = middle of the handle line, +Y = towards the ear cup, +Z = the face side (the
    /// cups open towards +Z), the cord leaves at the bottom (-Y). Shared by the phone on the table (Game), the
    /// third-person hand and the first-person view model.
    /// </summary>
    public static class RotaryHandsetModel
    {
        /// <summary>Scale in the blocky fist (on the cradle it is 1; the blocky head is 45 cm).</summary>
        public const float HandScale = 1.75f;
        /// <summary>End of the rubber sleeve: the coiled cord starts here.</summary>
        public static readonly Vector3 CordLocal = new Vector3(0f, -0.118f, -0.02f);
        /// <summary>Middle of the handle (sits in the fist).</summary>
        public static readonly Vector3 GripLocal = new Vector3(0f, -0.032f, -0.026f);
        /// <summary>Centre of the ear cap (held to the ear).</summary>
        public static readonly Vector3 EarLocal = new Vector3(0f, 0.086f, 0.008f);
        /// <summary>Centre of the mouth cap.</summary>
        public static readonly Vector3 MouthLocal = new Vector3(0f, -0.086f, 0.01f);

        private const int SubBody = 0, SubHole = 1, SubCap = 2;
        private static Mesh _mesh;
        private static Material[] _mats;

        public sealed class Parts
        {
            public Transform Root;
            public Renderer[] Renderers;
        }

        public static Parts Create(Transform parent, int layer, ShadowCastingMode shadows = ShadowCastingMode.On)
        {
            Build();
            var root = new GameObject("RotaryHandset");
            root.layer = layer;
            root.transform.SetParent(parent, false);
            root.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = root.AddComponent<MeshRenderer>();
            r.sharedMaterials = _mats;
            var p = new Parts { Root = root.transform, Renderers = new Renderer[] { r } };
            SetRender(p, layer, shadows);
            return p;
        }

        public static void SetRender(Parts p, int layer, ShadowCastingMode shadows)
        {
            if (p == null || p.Root == null) return;
            p.Root.gameObject.layer = layer;
            foreach (var r in p.Renderers)
            {
                r.gameObject.layer = layer;
                r.shadowCastingMode = shadows;
                r.receiveShadows = shadows != ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        /// <summary>Shared bakelite material (the base on the table uses the same look).</summary>
        public static Material Bakelite
        {
            get
            {
                Build();
                return _mats[SubBody];
            }
        }

        private static void Build()
        {
            if (_mesh != null) return;
            _mats = new[]
            {
                PaMesh.Mat("Bakelite", new Color(0.035f, 0.035f, 0.038f), 0.86f),
                PaMesh.Mat("BakeliteHole", new Color(0.004f, 0.004f, 0.005f), 0.1f),
                PaMesh.Mat("BakeliteCap", new Color(0.055f, 0.055f, 0.058f), 0.6f),
            };
            var m = new PaMesh(3);

            // Handle: bowed away from the face in the middle, a little flatter than round (two tubes side by side).
            var line = new Vector3[11];
            for (int i = 0; i < line.Length; i++)
            {
                float k = i / (line.Length - 1f);
                float y = Mathf.Lerp(-0.082f, 0.082f, k);
                float bow = Mathf.Sin(k * Mathf.PI);
                line[i] = new Vector3(0f, y, -0.012f - 0.016f * bow);
            }
            m.Tube(line, 0.0125f, 14, SubBody, true);
            for (int i = 0; i < line.Length; i++) line[i] += new Vector3(0f, 0f, 0.004f);
            m.Tube(line, 0.0115f, 14, SubBody, true);

            // Cups: bowls opening towards +Z; the mouth cup tilts down a little (towards the mouth).
            Cup(m, new Vector3(0f, 0.086f, -0.012f), Vector3.forward, 0.0255f);
            Cup(m, new Vector3(0f, -0.086f, -0.010f), new Vector3(0f, -0.22f, 1f).normalized, 0.027f);

            // Rubber sleeve out of the mouth end.
            m.Lathe(new Vector3(0f, -0.1f, -0.02f), Vector3.down, new[]
            {
                new Vector2(0f, -0.002f), new Vector2(0.0068f, 0f), new Vector2(0.0062f, 0.008f), new Vector2(0.0048f, 0.016f),
                new Vector2(0.0036f, 0.0185f), new Vector2(0f, 0.019f),
            }, 12, SubBody);
            _mesh = m.ToMesh("RotaryHandset");
        }

        /// <summary>One cup: bowl (bakelite), flat screwed-on cap with a ring of holes and one in the middle.</summary>
        private static void Cup(PaMesh m, Vector3 c, Vector3 axis, float r)
        {
            m.Lathe(c, axis, new[]
            {
                new Vector2(0f, -0.014f), new Vector2(0.011f, -0.0145f), new Vector2(0.018f, -0.009f), new Vector2(r - 0.002f, 0.0f),
                new Vector2(r, 0.008f), new Vector2(r - 0.0006f, 0.014f), new Vector2(r - 0.003f, 0.0175f), new Vector2(r - 0.0055f, 0.0182f),
            }, 28, SubBody);
            // Cap: slightly domed disc inside the rim.
            m.Lathe(c, axis, new[]
            {
                new Vector2(r - 0.0055f, 0.0176f), new Vector2(r - 0.009f, 0.0192f), new Vector2(r * 0.45f, 0.0205f), new Vector2(0f, 0.021f),
            }, 28, SubCap);
            // Holes: a ring of 8 + 1 in the middle (dark dots just proud of the cap).
            Vector3 e1 = Vector3.Cross(axis, Vector3.right).normalized;
            if (e1.sqrMagnitude < 0.5f) e1 = Vector3.Cross(axis, Vector3.up).normalized;
            Vector3 e2 = Vector3.Cross(axis, e1);
            for (int i = 0; i <= 8; i++)
            {
                Vector3 off = i == 8 ? Vector3.zero : (Mathf.Cos(i * Mathf.PI / 4f) * e1 + Mathf.Sin(i * Mathf.PI / 4f) * e2) * (r * 0.42f);
                Vector3 hc = c + off + axis * (i == 8 ? 0.0212f : 0.0207f);
                m.Lathe(hc, axis, new[] { new Vector2(0f, 0f), new Vector2(0.0019f, 0f), new Vector2(0f, 0.0003f) }, 8, SubHole);
            }
        }
    }
}
