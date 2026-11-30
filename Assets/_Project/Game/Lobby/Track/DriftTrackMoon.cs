using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// The moon over the drift track: one camera-facing quad just inside the painted sky dome
    /// (<see cref="DriftTrackLights"/>), low in the south-west so it is in view from the gate and the kart row. Drawn by
    /// <c>HideAndSeek/Moon</c> (Resources/Shaders/HnsMoon: maria, craters, terminator, halo); left out if the shader
    /// is missing.
    /// </summary>
    public static class DriftTrackMoon
    {
        /// <summary>World direction to the moon (south-west, ~25 degrees up).</summary>
        public static readonly Vector3 Dir = new Vector3(-0.82f, 0.43f, -0.38f).normalized;

        private const float Distance = 420f, AngularRadius = 0.055f, DiscFrac = 0.2f;

        public static void Build(Transform root)
        {
            var sh = Resources.Load<Shader>("Shaders/HnsMoon");
            if (sh == null || !sh.isSupported) { Debug.LogWarning("[Track] Moon shader missing - no moon"); return; }
            var mesh = new Mesh { name = "TrackMoon" };
            mesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f); // billboarded in the shader
            var mat = new Material(sh) { name = "TrackMoon" };
            mat.SetFloat("_DiscFrac", DiscFrac);

            var go = TrackMats.Piece(root, "Moon", mesh, mat, false);
            float size = AngularRadius * Distance * 2f / DiscFrac;
            go.transform.position = DriftTrackLayout.PadCenter + Dir * Distance;
            go.transform.localScale = Vector3.one * size;
            var r = go.GetComponent<MeshRenderer>();
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }
    }
}
