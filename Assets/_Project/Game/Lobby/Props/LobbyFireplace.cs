using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Electric fireplace. 2026-11-30: the flame cards are drawn by <c>HideAndSeek/Fire</c> (Resources/Shaders/HnsFire:
    /// turbulent tongues, white-yellow core, red tips), two more cards give depth, sparks rise from the ember bed, the
    /// embers breathe and the warm light flickers with the flames (now and then a brighter flare). The toggle
    /// (<see cref="LobbyPropKind.Fireplace"/>) fades it all in / out, the hiss follows. Without the shader: the old
    /// scrolling texture cards.
    /// </summary>
    public class LobbyFireplace : MonoBehaviour
    {
        public Renderer[] flames;
        public Renderer embers;
        public Light glow;
        public Transform knob;
        private Material[] _mats;
        private Vector3[] _scale;
        private Material _ember;
        private Color _emberEmit;
        private float _glowBase, _level = -1f, _flare, _nextFlare;
        private AudioSource _hiss;
        private bool _shader;
        private ParticleSystem _sparks;

        /// <summary>Flame cards: local x, z, width, height, seed (the first three replace the builder's cards).</summary>
        private static readonly (float x, float z, float w, float h, float seed)[] Cards =
        {
            (-0.24f, 0.15f, 0.5f, 0.52f, 1.3f), (0.02f, 0.19f, 0.6f, 0.62f, 4.7f), (0.26f, 0.16f, 0.5f, 0.5f, 8.1f),
            (-0.1f, 0.1f, 0.7f, 0.56f, 12.9f), (0.14f, 0.23f, 0.55f, 0.46f, 17.3f),
        };

        private void Start()
        {
            var sh = Resources.Load<Shader>("Shaders/HnsFire");
            _shader = sh != null && sh.isSupported && flames.Length > 0 && flames[0] != null;
            if (_shader) BuildFire(sh);
            _mats = new Material[flames.Length];
            _scale = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++) if (flames[i] != null) { _mats[i] = flames[i].material; _scale[i] = flames[i].transform.parent.localScale; }
            if (embers != null)
            {
                _ember = embers.material;
                _emberEmit = _ember.HasProperty("_EmissionColor") ? _ember.GetColor("_EmissionColor") : Color.black;
            }
            if (glow != null) { _glowBase = glow.intensity * 1.25f; glow.range *= 1.15f; }
            _hiss = LobbyPropSounds.Loop(transform, LobbyPropSounds.Id.FireLoop, 5f);
            _hiss.Play();
        }

        private void BuildFire(Shader sh)
        {
            var list = new System.Collections.Generic.List<Renderer>(flames);
            var proto = flames[0].transform.parent;
            for (int i = list.Count; i < Cards.Length; i++)
            {
                var piv = Instantiate(proto.gameObject, proto.parent).transform;
                piv.name = "Flame";
                list.Add(piv.GetComponentInChildren<Renderer>());
            }
            flames = list.ToArray();
            for (int i = 0; i < flames.Length && i < Cards.Length; i++)
            {
                var c = Cards[i];
                var piv = flames[i].transform.parent;
                piv.localPosition = new Vector3(c.x, 0.13f, c.z);
                piv.localScale = new Vector3(c.w, c.h, 1f);
                var m = new Material(sh) { name = "LobbyFire" + i };
                m.SetFloat("_Seed", c.seed);
                m.SetFloat("_Speed", 0.85f + 0.1f * i);
                m.SetFloat("_Tall", 0.95f + 0.1f * (i % 2));
                m.renderQueue = 3000 + i;
                flames[i].sharedMaterial = m;
            }
            _sparks = Sparks();
        }

        /// <summary>Small additive sparks rising from the ember bed, swirling, dying before the firebox top.</summary>
        private ParticleSystem Sparks()
        {
            var go = new GameObject("Sparks");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.17f, 0.17f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // emit up
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.42f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.35f), new Color(1f, 0.42f, 0.08f));
            main.gravityModifier = -0.03f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            var em = ps.emission;
            em.rateOverTime = 16f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.8f, 0.14f, 0.02f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.35f;
            noise.frequency = 2.2f;
            noise.scrollSpeed = 0.6f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.85f, 0.5f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.6f), new GradientColorKey(new Color(0.6f, 0.08f, 0f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = new Material(Shader.Find("Legacy Shaders/Particles/Additive")) { mainTexture = SparkTex() };
            mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            ps.Play();
            return ps;
        }

        private static Texture2D SparkTex()
        {
            const int n = 32;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "FireSpark" };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.6f + Mathf.Pow(a, 6f);
                byte b = (byte)(Mathf.Clamp01(a) * 255);
                px[y * n + x] = new Color32(b, b, b, b);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private void Update()
        {
            bool on = LobbyPropDriver.On(LobbyPropKind.Fireplace);
            if (_level < 0f) _level = on ? 1f : 0f;
            _level = Mathf.MoveTowards(_level, on ? 1f : 0f, Time.deltaTime * (on ? 0.8f : 1.5f));
            float t = Time.time;
            if (t >= _nextFlare) { _flare = 1f; _nextFlare = t + Random.Range(2.5f, 6f); }
            _flare = Mathf.MoveTowards(_flare, 0f, Time.deltaTime * 2.2f);
            float flick = 0.82f + 0.14f * Mathf.PerlinNoise(t * 6.5f, 1.3f) + 0.08f * Mathf.PerlinNoise(t * 17f, 5.1f) + 0.18f * _flare;
            for (int i = 0; i < _mats.Length; i++)
            {
                if (_mats[i] == null) continue;
                var tr = flames[i].transform.parent; // pivot at the flame base
                float grow = Mathf.Lerp(0.02f, 1f, _level);
                if (_shader)
                {
                    _mats[i].SetFloat("_Level", _level * (0.85f + 0.2f * Mathf.PerlinNoise(t * 3.1f, i * 3.7f) + 0.25f * _flare));
                    tr.localScale = new Vector3(_scale[i].x, grow * (0.92f + 0.1f * Mathf.PerlinNoise(t * 2.3f, i) + 0.12f * _flare) * _scale[i].y, _scale[i].z);
                    continue;
                }
                _mats[i].mainTextureOffset = new Vector2(i * 0.37f + Mathf.Sin(t * 0.7f + i) * 0.05f, -t * (0.35f + i * 0.08f));
                float f = (0.75f + 0.25f * Mathf.PerlinNoise(t * 3.1f, i * 3.7f)) * _level;
                if (_mats[i].HasProperty("_TintColor")) _mats[i].SetColor("_TintColor", new Color(0.5f * f, 0.5f * f, 0.5f * f, 0.5f));
                else _mats[i].color = new Color(1f, 1f, 1f, f);
                tr.localScale = new Vector3(_scale[i].x, grow * (0.88f + 0.18f * Mathf.PerlinNoise(t * 2.3f, i)) * _scale[i].y, _scale[i].z);
            }
            if (_sparks != null)
            {
                var em = _sparks.emission;
                em.rateOverTime = 16f * _level * _level + 30f * _flare * _level;
            }
            if (_ember != null) _ember.SetColor("_EmissionColor", _emberEmit * (0.15f + 0.85f * _level) * (0.75f + 0.3f * Mathf.PerlinNoise(t * 1.7f, 9f) + 0.2f * _flare));
            if (glow != null) glow.intensity = _glowBase * _level * flick;
            if (_hiss != null) _hiss.volume = 0.18f * _level;
            if (knob != null) knob.localRotation = Quaternion.Euler(0f, 0f, on ? -60f : 30f);
        }
    }
}
