using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// TrackSnow: the snow layer on the track's surfaces. Every Standard material of the track's renderers (the
    /// shared TrackMats ones, the asphalt, the brick copy) switches its shader to HideAndSeek/SnowSurface while the snow
    /// is on and back to Standard (with its keywords) when it goes off or the track is destroyed; the material
    /// properties are shared, so the asphalt maps made later (AsphaltMaps) keep reaching it. The tiling noise
    /// (4 channels of periodic fractal noise) feeds the surfaces and the clouds.
    /// </summary>
    public sealed partial class TrackSnow
    {
        private sealed class Swap { public Material Mat; public Shader Was; public string[] Keywords; public int Queue; }

        private readonly List<Swap> _mats = new();
        private Shader _snowShader;
        private static Texture2D _noise;

        private static readonly int UseGlossId = Shader.PropertyToID("_UseGlossMap"), UseEmissionId = Shader.PropertyToID("_UseEmission"), SnowMulId = Shader.PropertyToID("_SnowMul");

        public static Texture2D Noise => _noise != null ? _noise : _noise = MakeNoise();

        private void CollectMaterials(Transform track)
        {
            _snowShader = Resources.Load<Shader>("Shaders/HnsSnowSurface");
            if (_snowShader != null && !_snowShader.isSupported) _snowShader = null;
            if (_snowShader == null) { Debug.LogWarning("[Snow] HnsSnowSurface missing - no snow on the surfaces"); return; }
            var seen = new HashSet<Material>();
            foreach (var r in track.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !seen.Add(m)) continue;
                    var sh = m.shader;
                    if (sh == null || (sh.name != "Standard" && sh != _snowShader)) continue;
                    _mats.Add(new Swap { Mat = m, Was = sh == _snowShader ? Shader.Find("Standard") : sh, Keywords = m.shaderKeywords, Queue = m.renderQueue });
                }
        }

        private void SwapMaterials(bool on)
        {
            if (_snowShader == null) return;
            foreach (var s in _mats)
            {
                var m = s.Mat;
                if (m == null) continue;
                if (on)
                {
                    if (m.shader == _snowShader) continue;
                    s.Keywords = m.shaderKeywords;
                    s.Queue = m.renderQueue;
                    bool emission = m.IsKeywordEnabled("_EMISSION");
                    m.SetFloat(UseGlossId, m.IsKeywordEnabled("_METALLICGLOSSMAP") ? 1f : 0f);
                    m.SetFloat(UseEmissionId, emission ? 1f : 0f);
                    m.SetFloat(SnowMulId, emission ? 0f : 1f); // lamp glass stays clear
                    m.shader = _snowShader;
                }
                else if (m.shader == _snowShader && s.Was != null)
                {
                    m.shader = s.Was;
                    m.shaderKeywords = s.Keywords;
                    m.renderQueue = s.Queue;
                }
            }
        }

        /// <summary>256 px, wrapping: R broad drifts / cloud masses (period 4), G mid (8), B fine (32), A (16); each stretched to 0..1.</summary>
        private static Texture2D MakeNoise()
        {
            const int N = 256;
            var ch = new float[4][];
            int[] period = { 4, 8, 32, 16 }, oct = { 5, 4, 2, 3 };
            for (int c = 0; c < 4; c++)
            {
                var a = ch[c] = new float[N * N];
                float lo = 1f, hi = 0f;
                for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float v = AsphaltNoise.Fbm(x / (float)N, y / (float)N, period[c], oct[c], 7301 + c * 97);
                    a[y * N + x] = v;
                    lo = Mathf.Min(lo, v);
                    hi = Mathf.Max(hi, v);
                }
                float k = 1f / Mathf.Max(1e-4f, hi - lo);
                for (int i = 0; i < a.Length; i++) a[i] = (a[i] - lo) * k;
            }
            var px = new Color32[N * N];
            for (int i = 0; i < px.Length; i++)
                px[i] = new Color32((byte)(ch[0][i] * 255f), (byte)(ch[1][i] * 255f), (byte)(ch[2][i] * 255f), (byte)(ch[3][i] * 255f));
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "SnowNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }
    }
}
