using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The shoulder flashlight (Dying Light style), shared by the lamp on the character, the lamps in the lobby box
    /// and the first-person hand during the take animation: a gunmetal body with rounded edges and rubber grip ribs,
    /// a collar into the wider head with cooling fins and screws, an aluminium bezel round the lens (a textured
    /// reflector with the LED in the middle - its emission map makes the centre burn and the rings glow when on),
    /// an orange rubber switch, the mounting clip on its hinge and (optionally) the nylon strap over the shoulder
    /// with stitched edges and a buckle. Lamp space: +Z = where the light shines, origin = middle of the body.
    /// Built at the old size (0.08 x 0.09 head, 0.115 long) round the same origin and drawn 1.25x, so the
    /// placements and animations stay as they are.
    /// </summary>
    public static class LampModel
    {
        /// <summary>The lamp is drawn a quarter bigger than its old blocks so it reads on the blocky body (the strap keeps its size).</summary>
        const float Scale = 1.25f;

        /// <summary>Length of the lamp from the back of the body to the lens.</summary>
        public const float Length = 0.115f * Scale;

        const int SBody = 0, SRubber = 1, SAlu = 2, SButton = 3, SStrap = 4, SStitch = 5, Slots = 6;
        const float LensZ = 0.1015f, LensHX = 0.0285f, LensHY = 0.0325f;

        static Mesh _lamp, _strap, _lensMesh;
        static Material[] _mats;
        static Material _lens;

        /// <summary>Builds the lamp under <paramref name="root"/>; returns the lens renderer (its emission shows the light).</summary>
        public static Renderer Build(Transform root, bool strap, int layer, bool shadows = true)
        {
            Ensure();
            Part(root, "Lamp", _lamp, _mats, layer, shadows).transform.localScale = Vector3.one * Scale;
            if (strap) Part(root, "Strap", _strap, _mats, layer, shadows);
            var lens = Part(root, "Lens", _lensMesh, new[] { _lens }, layer, false);
            lens.transform.localScale = Vector3.one * Scale;
            return lens;
        }

        static Renderer Part(Transform parent, string name, Mesh mesh, Material[] mats, int layer, bool shadows)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = shadows;
            return r;
        }

        // ================================================================ meshes

        static void Ensure()
        {
            if (_lamp != null && _mats != null && _mats[0] != null) return;
            _mats = new Material[Slots];
            _mats[SBody] = Mat("LampBody", new Color(0.11f, 0.115f, 0.125f), 0.5f, 0.65f);
            _mats[SRubber] = Mat("LampRubber", new Color(0.035f, 0.035f, 0.037f), 0.18f, 0f);
            _mats[SAlu] = Mat("LampBezel", new Color(0.62f, 0.62f, 0.6f), 0.7f, 0.95f);
            _mats[SButton] = Mat("LampSwitch", new Color(0.85f, 0.35f, 0.06f), 0.3f, 0f);
            _mats[SStrap] = Mat("LampStrap", new Color(0.09f, 0.1f, 0.075f), 0.08f, 0f);
            _mats[SStitch] = Mat("LampStitch", new Color(0.42f, 0.42f, 0.36f), 0.1f, 0f);
            _lens = Mat("LampLens", Color.white, 0.88f, 0.25f);
            var lensTex = LensTexture(out var glowTex);
            _lens.mainTexture = lensTex;
            _lens.SetTexture("_EmissionMap", glowTex);
            _lens.EnableKeyword("_EMISSION");
            _lens.SetColor("_EmissionColor", Color.black);
            _lamp = BuildLamp();
            _strap = BuildStrap();
            var lm = new VanMesh(1);
            lm.DecalQuad(new Vector3(-LensHX, -LensHY, LensZ), new Vector3(LensHX, -LensHY, LensZ), new Vector3(LensHX, LensHY, LensZ), new Vector3(-LensHX, LensHY, LensZ),
                Vector3.forward, 0, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f));
            _lensMesh = lm.ToMesh("LampLens");
        }

        static Material Mat(string name, Color c, float gloss, float metal)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = c, hideFlags = HideFlags.DontSave };
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        static Mesh BuildLamp()
        {
            var m = new VanMesh(Slots);
            // body: rounded along its length, a bevelled tail cap, rubber grip ribs on both sides and a pad underneath
            m.RoundSlab(new Vector3(0f, 0f, 0.015f), new Vector3(0.058f, 0.068f, 0.1f), Quaternion.identity, 0.012f, SBody, 4);
            m.RoundSlab(new Vector3(0f, 0f, -0.0375f), new Vector3(0.05f, 0.06f, 0.008f), Quaternion.identity, 0.011f, SRubber, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 4; k++)
                    m.Box(new Vector3(s * 0.0292f, -0.019f + k * 0.0125f, 0.01f), new Vector3(0.004f, 0.0065f, 0.072f), Quaternion.identity, SRubber, 0.6f);
                // screws on the head's sides
                foreach (float y in new[] { -0.03f, 0.03f })
                    m.Cyl(new Vector3(s * 0.0398f, y, 0.084f), new Vector3(s * 0.0412f, y, 0.084f), 0.0032f, SAlu, 8);
                // cooling fins round the head
                for (int k = 0; k < 3; k++)
                    m.Box(new Vector3(s * 0.0405f, 0f, 0.073f + k * 0.0085f), new Vector3(0.0022f, 0.066f, 0.0035f), Quaternion.identity, SBody, 0.5f);
            }
            m.Box(new Vector3(0f, -0.0346f, 0.015f), new Vector3(0.036f, 0.0025f, 0.08f), Quaternion.identity, SRubber, 0.4f);
            // collar and the wider head
            m.RoundSlab(new Vector3(0f, 0f, 0.064f), new Vector3(0.068f, 0.078f, 0.012f), Quaternion.identity, 0.015f, SBody, 4);
            m.RoundSlab(new Vector3(0f, 0f, 0.0835f), new Vector3(0.08f, 0.09f, 0.03f), Quaternion.identity, 0.017f, SBody, 4);
            // aluminium bezel round the lens
            const float bw = 0.0065f;
            m.Box(new Vector3(0f, LensHY + bw * 0.5f, 0.1f), new Vector3(LensHX * 2f + bw * 2f, bw, 0.006f), Quaternion.identity, SAlu, 0.6f);
            m.Box(new Vector3(0f, -LensHY - bw * 0.5f, 0.1f), new Vector3(LensHX * 2f + bw * 2f, bw, 0.006f), Quaternion.identity, SAlu, 0.6f);
            m.Box(new Vector3(LensHX + bw * 0.5f, 0f, 0.1f), new Vector3(bw, LensHY * 2f, 0.006f), Quaternion.identity, SAlu, 0.6f);
            m.Box(new Vector3(-LensHX - bw * 0.5f, 0f, 0.1f), new Vector3(bw, LensHY * 2f, 0.006f), Quaternion.identity, SAlu, 0.6f);
            // the orange rubber switch on top at the back, in a raised ring
            m.Cyl(new Vector3(0f, 0.033f, -0.012f), new Vector3(0f, 0.0365f, -0.012f), 0.0115f, SBody, 16);
            m.Cyl(new Vector3(0f, 0.0365f, -0.012f), new Vector3(0f, 0.0405f, -0.012f), 0.0085f, SButton, 16, true, 0.0075f);
            // mounting clip on top of the body with its hinge (the strap threads through it)
            m.Box(new Vector3(0f, 0.0365f, 0.03f), new Vector3(0.026f, 0.004f, 0.06f), Quaternion.identity, SAlu, 0.5f);
            m.Cyl(new Vector3(-0.015f, 0.039f, 0.004f), new Vector3(0.015f, 0.039f, 0.004f), 0.0042f, SAlu, 10);
            m.Box(new Vector3(0f, 0.0395f, 0.055f), new Vector3(0.022f, 0.004f, 0.008f), Quaternion.Euler(-20f, 0f, 0f), SAlu, 0.5f);
            return m.ToMesh("ShoulderLamp");
        }

        /// <summary>Nylon webbing from the clip up over the shoulder to the back; stitched edges, a buckle, a keeper loop.</summary>
        static Mesh BuildStrap()
        {
            var m = new VanMesh(Slots);
            const float w = 0.035f, t = 0.004f;
            // front run (up from the clip), the bend over the shoulder, the run down the back
            m.Box(new Vector3(0f, 0.075f, 0f), new Vector3(w, 0.07f, t), Quaternion.identity, SStrap, 0.3f);
            const int nb = 6;
            Vector3 bc = new Vector3(0f, 0.11f, -0.012f);
            for (int k = 0; k < nb; k++)
            {
                float a0 = Mathf.PI * 0.5f * k / nb, a1 = Mathf.PI * 0.5f * (k + 1) / nb;
                Vector3 p0 = bc + new Vector3(0f, Mathf.Sin(a0) * 0.012f, Mathf.Cos(a0) * 0.012f), p1 = bc + new Vector3(0f, Mathf.Sin(a1) * 0.012f, Mathf.Cos(a1) * 0.012f);
                Vector3 mid = (p0 + p1) * 0.5f, dir = p1 - p0;
                m.Box(mid, new Vector3(w, t, dir.magnitude + 0.001f), Quaternion.LookRotation(dir, Vector3.Cross(dir, Vector3.right)), SStrap, 0.3f);
            }
            m.Box(new Vector3(0f, 0.122f, -0.135f), new Vector3(w, t, 0.245f), Quaternion.identity, SStrap, 0.3f);
            // stitched edges along both runs
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(new Vector3(s * (w * 0.5f - 0.003f), 0.075f, 0.0022f), new Vector3(0.0012f, 0.066f, 0.0005f), Quaternion.identity, SStitch, 0.1f);
                m.Box(new Vector3(s * (w * 0.5f - 0.003f), 0.1242f, -0.135f), new Vector3(0.0012f, 0.0005f, 0.24f), Quaternion.identity, SStitch, 0.1f);
            }
            // buckle on the front run and a keeper loop holding the tail
            Vector3 b = new Vector3(0f, 0.088f, 0.004f);
            m.Box(b + new Vector3(0f, 0.008f, 0f), new Vector3(w + 0.008f, 0.003f, 0.005f), Quaternion.identity, SAlu, 0.5f);
            m.Box(b - new Vector3(0f, 0.008f, 0f), new Vector3(w + 0.008f, 0.003f, 0.005f), Quaternion.identity, SAlu, 0.5f);
            for (int s = -1; s <= 1; s += 2) m.Box(b + new Vector3(s * (w * 0.5f + 0.0025f), 0f, 0f), new Vector3(0.003f, 0.019f, 0.005f), Quaternion.identity, SAlu, 0.5f);
            m.Box(b, new Vector3(w + 0.004f, 0.0025f, 0.006f), Quaternion.identity, SAlu, 0.5f);
            m.Box(new Vector3(0f, 0.06f, 0.0035f), new Vector3(w + 0.004f, 0.008f, 0.004f), Quaternion.identity, SRubber, 0.4f);
            return m.ToMesh("ShoulderLampStrap");
        }

        /// <summary>
        /// The lens seen through the glass: a faceted silver reflector bowl with the LED die in the middle. The emission
        /// map burns white in the middle and lights the facet rings faintly (the material's emission colour scales it).
        /// </summary>
        static Texture2D LensTexture(out Texture2D glow)
        {
            const int n = 128;
            var albedo = new Color32[n * n];
            var em = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v);
                float ring = 0.5f + 0.5f * Mathf.Cos(r * 22f);
                float facet = 0.5f + 0.5f * Mathf.Cos(Mathf.Atan2(v, u) * 12f);
                Color c = Color.Lerp(new Color(0.45f, 0.46f, 0.48f), new Color(0.8f, 0.81f, 0.83f), 0.3f * ring + 0.3f * facet + 0.3f * (1f - r));
                c = Color.Lerp(c, new Color(0.12f, 0.12f, 0.13f), Mathf.SmoothStep(0.86f, 1.05f, r));
                float led = Mathf.SmoothStep(0.2f, 0.13f, r);
                bool die = Mathf.Abs(u) < 0.09f && Mathf.Abs(v) < 0.09f;
                if (r < 0.2f) c = Color.Lerp(c, new Color(0.95f, 0.93f, 0.7f), led);
                if (die) c = new Color(0.98f, 0.95f, 0.55f);
                c.a = 1f;
                albedo[y * n + x] = c;
                // a hot centre, then a smooth falloff over the reflector with only a hint of its facets
                float e = Mathf.Clamp01(led * 1.1f + (die ? 1f : 0f) + 0.5f * Mathf.Exp(-r * r * 9f) + 0.16f * (1f - Mathf.SmoothStep(0.3f, 1f, r)) * (0.85f + 0.15f * ring));
                em[y * n + x] = new Color(e, e, e, 1f);
            }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "LampLensTex", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, anisoLevel = 2 };
            t.SetPixels32(albedo);
            t.Apply(true, true);
            glow = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "LampLensGlow", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
            glow.SetPixels32(em);
            glow.Apply(true, true);
            return t;
        }
    }
}
