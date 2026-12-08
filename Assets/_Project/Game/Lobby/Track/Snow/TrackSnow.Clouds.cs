using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// TrackSnow: the snow clouds. A shallow cap of a mesh, 900 m round the pad centre, <see cref="CloudBase"/> m up
    /// over the pad and curving down towards the horizon (inside the painted sky dome's view, in front of the moon
    /// and the stars), shaded by HideAndSeek/SnowClouds (gaps, floodlight glow from below, drifting with the wind).
    /// </summary>
    public sealed partial class TrackSnow
    {
        private Material _cloudMat;

        private bool BuildClouds(Transform root)
        {
            var sh = Resources.Load<Shader>("Shaders/HnsSnowClouds");
            if (sh == null || !sh.isSupported) { Debug.LogWarning("[Snow] HnsSnowClouds missing - no clouds"); return false; }
            const int rings = 40, segs = 72;
            const float R = 900f, Re = 6400f; // y = base - d^2 / (2 Re): about 9 m at 900 m out
            Vector3 c = DriftTrackLayout.PadCenter;
            var v = new List<Vector3>();
            var t = new List<int>();
            v.Add(new Vector3(c.x, CloudBase, c.z));
            for (int j = 1; j <= rings; j++)
            {
                float d = R * Mathf.Pow(j / (float)rings, 1.6f); // denser rings near the middle
                for (int i = 0; i < segs; i++)
                {
                    float a = i / (float)segs * Mathf.PI * 2f;
                    v.Add(new Vector3(c.x + Mathf.Cos(a) * d, CloudBase - d * d / (2f * Re), c.z + Mathf.Sin(a) * d));
                }
            }
            for (int i = 0; i < segs; i++) t.AddRange(new[] { 0, 1 + (i + 1) % segs, 1 + i });
            for (int j = 1; j < rings; j++)
            for (int i = 0; i < segs; i++)
            {
                int a = 1 + (j - 1) * segs + i, b = 1 + (j - 1) * segs + (i + 1) % segs;
                int d = a + segs, e = b + segs;
                t.AddRange(new[] { a, b, e, a, e, d });
            }
            var mesh = new Mesh { name = "SnowClouds" };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            _cloudMat = new Material(sh) { name = "SnowClouds" };
            _cloudMat.SetVector("_GlowArea", new Vector4(c.x, c.z, 1f / 250f, 1f / 180f));
            var go = TrackMats.Piece(root, "Clouds", mesh, _cloudMat, false);
            var mr = go.GetComponent<MeshRenderer>();
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return true;
        }
    }
}
