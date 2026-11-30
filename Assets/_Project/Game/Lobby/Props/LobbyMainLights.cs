using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Every lamp of the lobby room on the light switch (<see cref="LobbyPropKind.LightSwitch"/>): the ceiling lights
    /// wired in by the builder plus (2026-11-30) whatever lamp lights the room has - floor / table lamps, wall sconces,
    /// the fan light, the neon, the mirror bulbs, the passage lamp - found by name at start, with the glowing shades /
    /// bulbs next to them. Fade off / on in 0.25 s with a short flicker when switching on. Devices keep their own light
    /// (fireplace, TV, arcades, aquarium, LEDs) and the drift track is not touched. The switch rocker flips.
    /// </summary>
    public class LobbyMainLights : MonoBehaviour
    {
        public Light[] lights;
        public Renderer[] glows;
        public Transform rocker;
        private float[] _base;
        private Color[] _emit;
        private Material[] _mats;
        private float _level = -1f, _flickerUntil;
        private bool _was;

        /// <summary>Lamp lights switched together with the ceiling (names given by the lobby builders).</summary>
        private static readonly string[] Lamps =
        {
            "LampLight", "SconceLight", "FanLight", "NeonGlow", "MirrorLightL", "MirrorLightR", "MirrorKeyLight", "MirrorHalo", "PassageLight",
        };
        private const float GlowRadius = 0.7f;

        private TextMesh[] _neon;
        private Color[] _neonCol;

        /// <summary>Adds the room's lamp lights and the emissive shades / bulbs within <see cref="GlowRadius"/> of them.</summary>
        private void CollectRoom()
        {
            var ls = new List<Light>(lights);
            var gl = new List<Renderer>(glows);
            var at = new List<Vector3>();
            var neon = new List<TextMesh>();
            var roots = gameObject.scene.GetRootGameObjects();
            foreach (var root in roots)
            {
                if (root.GetComponent<DriftTrack>() != null) continue;
                foreach (var l in root.GetComponentsInChildren<Light>(true))
                {
                    if (System.Array.IndexOf(Lamps, l.name) < 0 || ls.Contains(l)) continue;
                    ls.Add(l);
                    at.Add(l.transform.position);
                }
                foreach (var tm in root.GetComponentsInChildren<TextMesh>(true))
                    if (tm.name == "Neon") neon.Add(tm);
            }
            foreach (var root in roots)
            {
                if (root.GetComponent<DriftTrack>() != null) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    var m = r.sharedMaterial;
                    if (m == null || !m.IsKeywordEnabled("_EMISSION") || !m.HasProperty("_EmissionColor") || gl.Contains(r)) continue;
                    var c = r.bounds.center;
                    foreach (var p in at)
                        if ((c - p).sqrMagnitude < GlowRadius * GlowRadius) { gl.Add(r); break; }
                }
            }
            lights = ls.ToArray();
            glows = gl.ToArray();
            _neon = neon.ToArray();
            _neonCol = new Color[_neon.Length];
            for (int i = 0; i < _neon.Length; i++) _neonCol[i] = _neon[i].color;
        }

        private void Start()
        {
            CollectRoom();
            _base = new float[lights.Length];
            for (int i = 0; i < lights.Length; i++) _base[i] = lights[i] != null ? lights[i].intensity : 0f;
            _mats = new Material[glows.Length];
            _emit = new Color[glows.Length];
            for (int i = 0; i < glows.Length; i++)
            {
                if (glows[i] == null) continue;
                _mats[i] = glows[i].material;
                _emit[i] = _mats[i].HasProperty("_EmissionColor") ? _mats[i].GetColor("_EmissionColor") : Color.black;
            }
        }

        private void Update()
        {
            bool on = LobbyPropDriver.On(LobbyPropKind.LightSwitch);
            if (_level < 0f) { _level = on ? 1f : 0f; _was = on; }
            if (on && !_was) _flickerUntil = Time.time + 0.35f;
            if (on != _was && rocker != null) LobbyPropSounds.Play(LobbyPropSounds.Id.Click, rocker.position, 0.5f);
            _was = on;
            _level = Mathf.MoveTowards(_level, on ? 1f : 0f, Time.deltaTime * 4f);
            float l = _level;
            if (Time.time < _flickerUntil) l *= Mathf.PerlinNoise(Time.time * 40f, 0.3f) > 0.45f ? 1f : 0.15f;
            for (int i = 0; i < lights.Length; i++)
                if (lights[i] != null) { lights[i].intensity = _base[i] * l; lights[i].enabled = l > 0.01f; }
            for (int i = 0; i < _mats.Length; i++)
                if (_mats[i] != null) _mats[i].SetColor("_EmissionColor", _emit[i] * Mathf.Lerp(0.05f, 1f, l));
            for (int i = 0; i < _neon.Length; i++)
                if (_neon[i] != null) _neon[i].color = Color.Lerp(_neonCol[i] * 0.12f, _neonCol[i], l);
            if (rocker != null) rocker.localRotation = Quaternion.Euler(on ? -12f : 12f, 0f, 0f);
        }
    }
}
