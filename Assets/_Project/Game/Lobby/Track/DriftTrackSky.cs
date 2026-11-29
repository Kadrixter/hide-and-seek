using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Sky over the drift track: a dome (radius 450 m) round the pad drawn by <c>HideAndSeek/NightSky</c>
    /// (Resources/Shaders/HnsNightSky): moon with maria, craters and a halo, point stars sharp at any resolution, the
    /// Milky Way, thin clouds. The moon hangs low in the south-west, in view from the gate and the kart row. Falls back
    /// to the old painted texture (dark blue, single-pixel stars) if the shader is missing.
    /// </summary>
    public static class DriftTrackSky
    {
        /// <summary>World direction to the moon (south-west, ~25 degrees up).</summary>
        public static readonly Vector3 MoonDir = new Vector3(-0.82f, 0.43f, -0.38f).normalized;

        public static void Build(Transform root)
        {
            const int segs = 48, rings = 16;
            const float R = 450f;
            var c = DriftTrackLayout.PadCenter;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            for (int j = 0; j <= rings; j++)
            {
                float el = Mathf.Lerp(-0.08f, Mathf.PI * 0.5f, j / (float)rings);
                for (int i = 0; i <= segs; i++)
                {
                    float az = i / (float)segs * Mathf.PI * 2f;
                    v.Add(c + new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(az) * Mathf.Cos(el)) * R);
                    uv.Add(new Vector2(i / (float)segs * 2f, j / (float)rings));
                }
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < segs; i++)
            {
                int a = j * (segs + 1) + i, b = a + 1, d = a + segs + 1, e = d + 1;
                t.AddRange(new[] { a, b, e, a, e, d }); // faces inwards
            }
            var mesh = new Mesh { name = "TrackSky" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();

            Material mat;
            var sh = Resources.Load<Shader>("Shaders/HnsNightSky");
            if (sh != null && sh.isSupported)
            {
                mat = new Material(sh) { name = "TrackNightSky" };
                mat.SetVector("_MoonDir", MoonDir);
            }
            else
            {
                Debug.LogWarning("[Track] NightSky shader missing - painted sky");
                mat = new Material(Shader.Find("Sprites/Default")) { name = "TrackSky", mainTexture = FallbackTexture(), renderQueue = 1990 };
            }
            var r = TrackMats.Piece(root, "Sky", mesh, mat, false).GetComponent<MeshRenderer>();
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        private static Texture2D FallbackTexture()
        {
            const int W = 1024, H = 512;
            var px = new Color32[W * H];
            var rng = new System.Random(4401);
            for (int y = 0; y < H; y++)
            {
                float k = y / (float)(H - 1);
                Color sky = Color.Lerp(new Color(0.11f, 0.1f, 0.14f), new Color(0.012f, 0.018f, 0.045f), Mathf.Pow(k, 0.45f));
                for (int x = 0; x < W; x++) px[y * W + x] = sky;
            }
            for (int s = 0; s < 1100; s++)
            {
                int x = rng.Next(W), y = 50 + rng.Next(H - 50);
                float b = (float)rng.NextDouble();
                b = 0.25f + 0.6f * b * b * b;
                px[y * W + x] = new Color(b, b * 0.97f, b * (0.9f + 0.2f * (float)rng.NextDouble()));
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "TrackSkyTex", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }
    }
}
