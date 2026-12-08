using System.Collections.Generic;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// TrackSnow: the falling flakes. Three static meshes of camera-wrapped flakes (HideAndSeek/SnowFlakes): near
    /// (small, dense, 14 m box), middle (40 m) and far (110 m, big soft and faint: reads as the haze of the snowfall in
    /// the distance). The lights they pick up (floodlights, the gate lamps, every switched-on flashlight) go to the
    /// shader as arrays each frame; each camera gets its own velocity before it renders (the streaks at speed).
    /// <see cref="CountVisibleIn"/> repeats the shader's placement on the CPU for the tests.
    /// </summary>
    public sealed partial class TrackSnow
    {
        private struct Layer { public string Name; public Vector3 Box; public float Lift; public int Count; public Vector4 Size; public float Alpha; public Vector2 Speed; }

        private static readonly Layer[] Layers =
        {
            new() { Name = "Near", Box = new Vector3(14f, 12f, 14f), Lift = 2f, Count = 6000, Size = new Vector4(0.007f, 0.016f, 0.35f, 1.0f), Alpha = 0.95f, Speed = new Vector2(0.8f, 1.2f) },
            new() { Name = "Mid", Box = new Vector3(40f, 30f, 40f), Lift = 10f, Count = 7000, Size = new Vector4(0.02f, 0.04f, 4.6f, 6.8f), Alpha = 0.8f, Speed = new Vector2(0.85f, 1.15f) },
            new() { Name = "Far", Box = new Vector3(110f, 64f, 110f), Lift = 26f, Count = 6000, Size = new Vector4(0.09f, 0.17f, 14f, 21f), Alpha = 0.32f, Speed = new Vector2(0.9f, 1.1f) },
        };

        private readonly List<Material> _flakeMats = new();
        private readonly List<int> _flakeCounts = new();
        private readonly List<Vector4[]> _seeds = new();
        private readonly List<Light> _lights = new();
        private readonly List<Flashlight> _torches = new();
        private float _nextTorchSearch;
        private readonly Vector4[] _lp = new Vector4[32], _ld = new Vector4[32], _lc = new Vector4[32];
        private readonly Dictionary<Camera, (Vector3 pos, float time, Vector3 vel)> _camVel = new();

        private static readonly int BoxId = Shader.PropertyToID("_Box"), SizeId = Shader.PropertyToID("_Size"), AlphaId = Shader.PropertyToID("_Alpha"),
            SpeedId = Shader.PropertyToID("_Speed"), LightPosId = Shader.PropertyToID("_HnsSnowLightPos"), LightDirId = Shader.PropertyToID("_HnsSnowLightDir"),
            LightColId = Shader.PropertyToID("_HnsSnowLightCol"), LightCountId = Shader.PropertyToID("_HnsSnowLightCount"), CamVelId = Shader.PropertyToID("_HnsSnowCamVel");

        private bool BuildFlakes(Transform root)
        {
            var sh = Resources.Load<Shader>("Shaders/HnsSnowFlakes");
            if (sh == null || !sh.isSupported) { Debug.LogWarning("[Snow] HnsSnowFlakes missing - no falling snow"); return false; }
            for (int li = 0; li < Layers.Length; li++)
            {
                var L = Layers[li];
                var rng = new System.Random(5100 + li);
                int n = L.Count;
                var v = new Vector3[n * 4];
                var uv = new Vector2[n * 4];
                var rnd = new Vector4[n * 4];
                var seeds = new Vector4[n * 2];
                var idx = new int[n * 6];
                for (int i = 0; i < n; i++)
                {
                    var p = new Vector3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble());
                    var r = new Vector4((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble());
                    seeds[i * 2] = p;
                    seeds[i * 2 + 1] = r;
                    for (int k = 0; k < 4; k++)
                    {
                        v[i * 4 + k] = p;
                        rnd[i * 4 + k] = r;
                    }
                    uv[i * 4] = new Vector2(-1f, -1f);
                    uv[i * 4 + 1] = new Vector2(1f, -1f);
                    uv[i * 4 + 2] = new Vector2(1f, 1f);
                    uv[i * 4 + 3] = new Vector2(-1f, 1f);
                    int b = i * 4;
                    idx[i * 6] = b; idx[i * 6 + 1] = b + 1; idx[i * 6 + 2] = b + 2;
                    idx[i * 6 + 3] = b; idx[i * 6 + 4] = b + 2; idx[i * 6 + 5] = b + 3;
                }
                var mesh = new Mesh { name = "SnowFlakes" + L.Name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(v);
                mesh.SetUVs(0, uv);
                mesh.SetUVs(1, rnd);
                mesh.SetTriangles(idx, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000f); // placed round the camera in the shader
                var mat = new Material(sh) { name = "SnowFlakes" + L.Name };
                mat.SetVector(BoxId, new Vector4(L.Box.x, L.Box.y, L.Box.z, L.Lift));
                mat.SetVector(SizeId, L.Size);
                mat.SetFloat(AlphaId, L.Alpha);
                mat.SetVector(SpeedId, new Vector4(L.Speed.x, L.Speed.y, 0f, 0f));
                mat.renderQueue = 3060 - li; // far ones first
                var go = TrackMats.Piece(root, "Flakes" + L.Name, mesh, mat, false);
                var mr = go.GetComponent<MeshRenderer>();
                mr.receiveShadows = false;
                mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                mr.allowOcclusionWhenDynamic = false;
                _flakeMats.Add(mat);
                _flakeCounts.Add(n);
                _seeds.Add(seeds);
            }
            return true;
        }

        private void CollectLights(Transform track)
        {
            foreach (var l in track.GetComponentsInChildren<Light>(true))
            {
                if (l.name.StartsWith("UnderDeck") || l.name.StartsWith("Tunnel")) continue; // no flakes there
                if (_lights.Count < 24) _lights.Add(l);
            }
        }

        private void UpdateLights()
        {
            int n = 0;
            foreach (var l in _lights) if (l != null && l.isActiveAndEnabled) Put(ref n, l, l.intensity, l.color);
            if (Time.unscaledTime >= _nextTorchSearch)
            {
                _nextTorchSearch = Time.unscaledTime + 1f;
                _torches.Clear();
                _torches.AddRange(FindObjectsByType<Flashlight>(FindObjectsSortMode.None));
            }
            foreach (var f in _torches)
            {
                if (n >= _lp.Length || f == null || f.Level < 0.01f || f.SpotLight == null || !f.SpotLight.isActiveAndEnabled) continue;
                var l = f.SpotLight;
                Put(ref n, l, l.intensity * 0.6f, l.color);
            }
            Shader.SetGlobalVectorArray(LightPosId, _lp);
            Shader.SetGlobalVectorArray(LightDirId, _ld);
            Shader.SetGlobalVectorArray(LightColId, _lc);
            Shader.SetGlobalFloat(LightCountId, n);
        }

        private void Put(ref int n, Light l, float intensity, Color c)
        {
            if (n >= _lp.Length) return;
            var t = l.transform;
            float r = Mathf.Max(0.5f, l.range);
            _lp[n] = new Vector4(t.position.x, t.position.y, t.position.z, 1f / (r * r));
            Color lin = c * intensity;
            if (l.type == LightType.Spot)
            {
                float outer = Mathf.Cos(l.spotAngle * 0.5f * Mathf.Deg2Rad), inner = Mathf.Cos(l.spotAngle * 0.2f * Mathf.Deg2Rad);
                _ld[n] = new Vector4(t.forward.x, t.forward.y, t.forward.z, outer);
                _lc[n] = new Vector4(lin.r, lin.g, lin.b, inner);
            }
            else
            {
                _ld[n] = new Vector4(0f, -1f, 0f, -2f);
                _lc[n] = new Vector4(lin.r, lin.g, lin.b, -1f);
            }
            n++;
        }

        /// <summary>Before each camera renders: its own velocity (smoothed) for the streaks.</summary>
        private void PreCull(Camera cam)
        {
            if (cam == null) return;
            Vector3 p = cam.transform.position;
            float now = Time.unscaledTime;
            Vector3 vel = Vector3.zero;
            if (_camVel.TryGetValue(cam, out var last))
            {
                float dt = now - last.time;
                vel = last.vel;
                if (dt > 0.0005f)
                {
                    Vector3 raw = (p - last.pos) / dt;
                    if (raw.sqrMagnitude > 60f * 60f) raw = Vector3.zero; // a teleport / cut
                    vel = Vector3.Lerp(last.vel, raw, 1f - Mathf.Exp(-dt * 12f));
                }
                else { _camVel[cam] = (p, last.time, vel); Shader.SetGlobalVector(CamVelId, vel); return; }
            }
            if (_camVel.Count > 32) _camVel.Clear();
            _camVel[cam] = (p, now, vel);
            Shader.SetGlobalVector(CamVelId, vel);
        }

        /// <summary>
        /// Tests: flakes of all layers that the shader would draw (not dropped as covered / indoors / outside the fade)
        /// with their centre inside <paramref name="region"/>, for a camera at <paramref name="cam"/> now.
        /// </summary>
        public int CountVisibleIn(Bounds region, Vector3 cam, out int total)
        {
            total = 0;
            int count = 0;
            Vector4 off = Shader.GetGlobalVector(OffsetId); // (the shader's flutter, +-0.22 m, is left out)
            for (int li = 0; li < Layers.Length && li < _seeds.Count; li++)
            {
                var L = Layers[li];
                var seeds = _seeds[li];
                Vector3 ctr = cam + Vector3.up * L.Lift;
                for (int i = 0; i < L.Count; i++)
                {
                    Vector3 s = seeds[i * 2];
                    Vector4 r = seeds[i * 2 + 1];
                    float k = Mathf.Lerp(L.Speed.x, L.Speed.y, r.x);
                    Vector3 p = Vector3.Scale(s, L.Box) + new Vector3(off.x, off.y, off.z) * k;
                    for (int a = 0; a < 3; a++)
                    {
                        float q = (p[a] - ctr[a]) / L.Box[a] + 0.5f;
                        p[a] = ctr[a] + (q - Mathf.Floor(q) - 0.5f) * L.Box[a];
                    }
                    if (!region.Contains(p)) continue;
                    total++;
                    Vector3 e = p - ctr;
                    float edge = Mathf.Max(Mathf.Abs(e.x) / L.Box.x, Mathf.Max(Mathf.Abs(e.y) / L.Box.y, Mathf.Abs(e.z) / L.Box.z));
                    if (edge > 0.49f || Vector3.Distance(p, cam) < L.Size.z) continue;
                    if (SnowCover.IsIndoor(p) || p.y < SnowCover.TopAt(p.x, p.z) - 0.05f || p.y > CloudBase - 8f || p.y < -0.2f) continue;
                    count++;
                }
            }
            return count;
        }
    }
}
