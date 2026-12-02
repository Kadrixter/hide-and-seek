using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Toy slime blaster in loud plastic colours (2026-12-02: rounded moulded model instead of boxes): purple shell
    /// with a yellow rear cap, raked teal grip with finger ridges and a pink butt, a looped trigger guard and a curved
    /// trigger, an orange ribbed barrel with a flared lime muzzle and a dark bore, a ribbed yellow pump under it, and
    /// on top a clear tank of glowing green goo (its level shows the shots left) in a yellow cradle with an orange
    /// screw cap; round sticker dots on the sides. Prop space like the Glock: origin = the fist on the grip, barrel
    /// along +Z, up = +Y (sized for the 22 cm blocky fist).
    /// </summary>
    public static class ToyGunModel
    {
        public static readonly Vector3 MuzzleLocal = new Vector3(0f, 0.15f, 0.41f);
        const float GooBottom = 0.214f, GooHeight = 0.064f;
        const int Purple = 0, Orange = 1, Lime = 2, Teal = 3, Yellow = 4, Pink = 5, Dark = 6;

        static Material _purple, _orange, _lime, _teal, _yellow, _pink, _goo, _dark, _shell;
        static Mesh _body, _gooMesh, _shellMesh;

        public sealed class Parts
        {
            public Transform Root, Muzzle, Goo;
            public Renderer[] Renderers;
        }

        static Material Mat(ref Material cache, string name, Color c, float gloss, Color? emission = null)
        {
            if (cache != null) return cache;
            cache = new Material(Shader.Find("Standard")) { color = c, name = name };
            cache.SetFloat("_Glossiness", gloss);
            cache.SetFloat("_Metallic", 0f);
            if (emission.HasValue)
            {
                cache.EnableKeyword("_EMISSION");
                cache.SetColor("_EmissionColor", emission.Value);
            }
            return cache;
        }

        public static Material GooMaterial => Mat(ref _goo, "ToyGoo", new Color(0.35f, 0.95f, 0.2f), 0.92f, new Color(0.12f, 0.45f, 0.05f));

        /// <summary>Clear plastic of the tank (the vending machine glass shader); null when it is missing.</summary>
        static Material ShellMaterial()
        {
            if (_shell != null) return _shell;
            var sh = Resources.Load<Shader>("Shaders/HnsGlass");
            if (sh == null) return null;
            _shell = new Material(sh) { name = "ToyTankShell" };
            _shell.SetColor("_Tint", new Color(0.6f, 0.9f, 0.7f, 0.1f));
            _shell.SetColor("_Edge", new Color(0.8f, 1f, 0.85f, 0.4f));
            _shell.SetFloat("_Streak", 0f);
            return _shell;
        }

        public static Parts Create(Transform parent, int layer, bool shadows)
        {
            var mats = new[]
            {
                Mat(ref _purple, "ToyPurple", new Color(0.55f, 0.2f, 0.85f), 0.62f),
                Mat(ref _orange, "ToyOrange", new Color(1f, 0.48f, 0.08f), 0.6f),
                Mat(ref _lime, "ToyLime", new Color(0.6f, 1f, 0.15f), 0.55f),
                Mat(ref _teal, "ToyTeal", new Color(0.1f, 0.75f, 0.8f), 0.4f),
                Mat(ref _yellow, "ToyYellow", new Color(1f, 0.86f, 0.1f), 0.55f),
                Mat(ref _pink, "ToyPink", new Color(1f, 0.35f, 0.65f), 0.5f),
                Mat(ref _dark, "ToyBore", new Color(0.05f, 0.08f, 0.04f), 0.2f),
            };
            if (_body == null) BuildMeshes();

            var root = new GameObject("ToyGun").transform;
            root.SetParent(parent, false);
            root.gameObject.layer = layer;
            var parts = new Parts { Root = root };

            MeshRenderer Obj(string n, Transform p, Mesh mesh, Material[] m, Vector3 local)
            {
                var go = new GameObject(n) { layer = layer };
                go.transform.SetParent(p, false);
                go.transform.localPosition = local;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterials = m;
                if (!shadows) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
                return r;
            }
            Obj("Body", root, _body, mats, Vector3.zero);
            // goo: a rounded block 1 m tall above its pivot, scaled to the level
            var gooGo = new GameObject("GooLevel").transform;
            gooGo.SetParent(root, false);
            gooGo.localPosition = new Vector3(0f, GooBottom, 0.033f);
            gooGo.gameObject.layer = layer;
            Obj("Goo", gooGo, _gooMesh, new[] { GooMaterial }, Vector3.zero);
            parts.Goo = gooGo;
            var shell = ShellMaterial();
            if (shell != null) Obj("TankShell", root, _shellMesh, new[] { shell }, Vector3.zero).shadowCastingMode = ShadowCastingMode.Off;

            var muzzle = new GameObject("MuzzlePoint").transform;
            muzzle.SetParent(root, false);
            muzzle.localPosition = MuzzleLocal;
            parts.Muzzle = muzzle;
            parts.Renderers = root.GetComponentsInChildren<Renderer>(true);
            SetLevel(parts, 1f);
            return parts;
        }

        /// <summary>Goo in the tank, 0 = empty, 1 = full.</summary>
        public static void SetLevel(Parts parts, float level)
        {
            if (parts?.Goo == null) return;
            float h = Mathf.Max(0.002f, GooHeight * Mathf.Clamp01(level));
            parts.Goo.localScale = new Vector3(1f, h, 1f);
        }

        // ================================================================ meshes

        static void BuildMeshes()
        {
            var m = new PaMesh(7);
            Vector3 R = Vector3.forward, U = Vector3.up, F = Vector3.right; // outlines drawn in (z, y), thickness along x

            // shell: rounded body, yellow rear cap
            m.Pebble(PaMesh.RoundRect(0.17f, 0.06f, 0.035f, 5), PaMesh.SlabRings(-0.042f, 0.042f, 0.016f, 4), new Vector3(0f, 0.148f, 0.055f), R, U, F, Purple);
            m.Pebble(PaMesh.RoundRect(0.046f, 0.066f, 0.014f, 4), PaMesh.SlabRings(-0.024f, 0.024f, 0.01f, 3), new Vector3(0f, 0.148f, -0.124f), Vector3.right, U, Vector3.forward, Yellow);
            // grip: raked, rounded, pink butt, three finger ridges at the front
            Shape(m, RoundPoly(new[] { new Vector2(-0.02f, -0.118f), new Vector2(0.028f, 0.105f), new Vector2(-0.07f, 0.105f), new Vector2(-0.09f, -0.112f) }, 0.016f, 4),
                PaMesh.SlabRings(-0.03f, 0.03f, 0.012f, 4), Teal);
            Shape(m, RoundPoly(new[] { new Vector2(-0.016f, -0.15f), new Vector2(-0.014f, -0.11f), new Vector2(-0.098f, -0.105f), new Vector2(-0.1f, -0.146f) }, 0.012f, 3),
                PaMesh.SlabRings(-0.034f, 0.034f, 0.01f, 3), Pink);
            for (int i = 0; i < 3; i++)
            {
                float y = -0.075f + i * 0.045f, z = Mathf.Lerp(-0.019f, 0.026f, (y + 0.118f) / 0.223f) + 0.002f;
                m.Tube(new[] { new Vector3(-0.022f, y, z - 0.004f), new Vector3(-0.012f, y, z + 0.002f), new Vector3(0.012f, y, z + 0.002f), new Vector3(0.022f, y, z - 0.004f) }, 0.007f, 10, Teal, true);
            }
            // trigger guard loop and curved trigger
            m.Tube(new[] { new Vector3(0f, 0.04f, 0.012f), new Vector3(0f, 0.012f, 0.03f), new Vector3(0f, 0.006f, 0.07f), new Vector3(0f, 0.01f, 0.11f), new Vector3(0f, 0.035f, 0.13f), new Vector3(0f, 0.095f, 0.132f) }, 0.009f, 12, Purple, true);
            Shape(m, RoundPoly(new[] { new Vector2(0.058f, 0.03f), new Vector2(0.072f, 0.05f), new Vector2(0.074f, 0.092f), new Vector2(0.056f, 0.092f), new Vector2(0.05f, 0.05f) }, 0.005f, 3),
                PaMesh.SlabRings(-0.009f, 0.009f, 0.003f, 2), Yellow);
            // barrel: orange tube with three ribs, flared lime muzzle, dark bore
            m.Lathe(new Vector3(0f, 0.15f, 0.2f), Vector3.forward, new[] { new Vector2(0f, 0f), new Vector2(0.024f, 0f), new Vector2(0.026f, 0.01f), new Vector2(0.026f, 0.18f) }, 24, Orange);
            for (int i = 0; i < 3; i++)
                m.Lathe(new Vector3(0f, 0.15f, 0.25f + i * 0.04f), Vector3.forward, new[] { new Vector2(0.026f, -0.006f), new Vector2(0.031f, -0.003f), new Vector2(0.031f, 0.003f), new Vector2(0.026f, 0.006f) }, 24, Orange);
            m.Lathe(new Vector3(0f, 0.15f, 0.375f), Vector3.forward, new[] { new Vector2(0.026f, 0f), new Vector2(0.034f, 0.006f), new Vector2(0.039f, 0.025f), new Vector2(0.038f, 0.034f), new Vector2(0.03f, 0.036f), new Vector2(0.016f, 0.036f) }, 28, Lime);
            m.Lathe(new Vector3(0f, 0.15f, 0.375f), Vector3.forward, new[] { new Vector2(0.016f, 0.036f), new Vector2(0.016f, 0.01f), new Vector2(0f, 0.01f) }, 20, Dark, true);
            // pump under the barrel: ribbed yellow sleeve
            var pump = new List<Vector2> { new Vector2(0f, 0f), new Vector2(0.026f, 0f), new Vector2(0.03f, 0.008f) };
            for (int i = 0; i < 6; i++) { float z = 0.014f + i * 0.017f; pump.Add(new Vector2(0.03f, z)); pump.Add(new Vector2(0.034f, z + 0.004f)); pump.Add(new Vector2(0.034f, z + 0.009f)); pump.Add(new Vector2(0.03f, z + 0.013f)); }
            pump.Add(new Vector2(0.03f, 0.115f)); pump.Add(new Vector2(0.026f, 0.122f)); pump.Add(new Vector2(0f, 0.122f));
            m.Lathe(new Vector3(0f, 0.105f, 0.208f), Vector3.forward, pump, 24, Yellow);
            // tank cradle: yellow base and end posts, orange cap with a screw lid
            m.Pebble(PaMesh.RoundRect(0.112f, 0.007f, 0.006f, 3), PaMesh.SlabRings(-0.04f, 0.04f, 0.006f, 3), new Vector3(0f, 0.208f, 0.033f), R, U, F, Yellow);
            foreach (float z in new[] { -0.072f, 0.138f })
                m.Pebble(PaMesh.RoundRect(0.04f, 0.045f, 0.006f, 3), PaMesh.SlabRings(-0.009f, 0.009f, 0.004f, 2), new Vector3(0f, 0.25f, z), Vector3.right, U, Vector3.forward, Yellow);
            m.Pebble(PaMesh.RoundRect(0.114f, 0.008f, 0.007f, 3), PaMesh.SlabRings(-0.042f, 0.042f, 0.007f, 3), new Vector3(0f, 0.292f, 0.033f), R, U, F, Orange);
            m.Lathe(new Vector3(0f, 0.299f, 0.09f), Vector3.up, new[] { new Vector2(0.018f, 0f), new Vector2(0.018f, 0.012f), new Vector2(0.015f, 0.016f), new Vector2(0f, 0.016f) }, 16, Orange);
            // sticker dots
            foreach (var (x, y, z, r, sub) in new[] { (1f, 0.145f, 0.035f, 0.016f, Pink), (1f, 0.163f, 0.1f, 0.012f, Lime), (-1f, 0.138f, 0.08f, 0.018f, Yellow), (-1f, 0.172f, -0.035f, 0.013f, Teal) })
                m.Lathe(new Vector3(x * 0.041f, y, z), Vector3.right * x, new[] { new Vector2(0f, 0f), new Vector2(r, 0f), new Vector2(r, 0.0015f), new Vector2(0f, 0.0018f) }, 18, sub);
            _body = m.ToMesh("ToyGunBody");

            var g = new PaMesh(1); // goo block, 1 unit tall above its pivot (scaled by the level)
            g.Pebble(PaMesh.RoundRect(0.096f, 0.5f, 0.02f, 3), PaMesh.SlabRings(-0.031f, 0.031f, 0.012f, 3), new Vector3(0f, 0.5f, 0f), R, U, F, 0);
            _gooMesh = g.ToMesh("ToyGunGoo");
            var sh = new PaMesh(1);
            sh.Pebble(PaMesh.RoundRect(0.104f, 0.037f, 0.014f, 4), PaMesh.SlabRings(-0.035f, 0.035f, 0.012f, 3), new Vector3(0f, 0.249f, 0.033f), R, U, F, 0);
            _shellMesh = sh.ToMesh("ToyGunTank");
        }

        /// <summary>Pebble of an outline drawn in (z, y) round its own centre (the Pebble face-orientation test is radial from the origin).</summary>
        static void Shape(PaMesh m, List<Vector2> outline, List<PaMesh.Ring> rings, int sub)
        {
            Vector2 c = Vector2.zero;
            foreach (var q in outline) c += q;
            c /= outline.Count;
            for (int i = 0; i < outline.Count; i++) outline[i] -= c;
            m.Pebble(outline, rings, new Vector3(0f, c.y, c.x), Vector3.forward, Vector3.up, Vector3.right, sub);
        }

        /// <summary>Convex polygon (counter-clockwise) with its corners rounded by <paramref name="r"/>.</summary>
        static List<Vector2> RoundPoly(Vector2[] p, float r, int per)
        {
            var o = new List<Vector2>();
            int n = p.Length;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[(i - 1 + n) % n], b = p[i], c = p[(i + 1) % n];
                Vector2 e1 = (b - a).normalized, e2 = (c - b).normalized;
                Vector2 n1 = new Vector2(e1.y, -e1.x), n2 = new Vector2(e2.y, -e2.x); // outward for CCW
                Vector2 q = b - r * (n1 + n2) / (1f + Vector2.Dot(n1, n2));
                float a0 = Mathf.Atan2(n1.y, n1.x), a1 = Mathf.Atan2(n2.y, n2.x);
                if (a1 < a0) a1 += Mathf.PI * 2f;
                for (int k = 0; k <= per; k++)
                {
                    float t = Mathf.Lerp(a0, a1, k / (float)per);
                    o.Add(q + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * r);
                }
            }
            return o;
        }
    }
}
