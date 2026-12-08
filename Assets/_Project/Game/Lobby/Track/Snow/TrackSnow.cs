using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Snow on the lobby drift track (7.12): a snow layer on the track's surfaces (the Standard materials switch to
    /// HideAndSeek/SnowSurface: TrackSnow.Materials.cs), falling flakes in three depth layers round every camera
    /// (TrackSnow.Flakes.cs), low night snow clouds (TrackSnow.Clouds.cs), wind noise and snow footsteps
    /// (TrackSnow.Audio.cs). Nothing falls or lies indoors, under a viaduct / helix level or in the tunnel
    /// (<see cref="SnowCover"/>). Purely local and deterministic from the clock: no network, every player sees the same
    /// kind of weather. Built with the track (<see cref="DriftTrack"/>), lives and dies with it (the lobby scene); the
    /// console's <c>snieg on/off</c> switches it for the session (<see cref="Enabled"/>).
    /// </summary>
    public sealed partial class TrackSnow : MonoBehaviour
    {
        public static TrackSnow Instance { get; private set; }
        /// <summary>Snow wanted (console; default on, kept for the session).</summary>
        public static bool Enabled = true;

        public bool On { get; private set; }
        /// <summary>Wind now (m/s, horizontal) and the gust level 0..1.</summary>
        public Vector3 Wind { get; private set; }
        public float Gust { get; private set; }

        public const float FallSpeed = 1.05f, CloudBase = 72f;
        private static readonly Vector3 WindDir = new Vector3(0.82f, 0f, 0.57f).normalized;

        private GameObject _fx;
        private double _ox, _oy, _oz, _cx, _cz;

        private static readonly int CoverId = Shader.PropertyToID("_HnsSnowCover"), CoverRectId = Shader.PropertyToID("_HnsSnowCoverRect"),
            IndoorId = Shader.PropertyToID("_HnsSnowIndoor"), NoiseId = Shader.PropertyToID("_HnsSnowNoise"), ParamsId = Shader.PropertyToID("_HnsSnowParams"),
            GateId = Shader.PropertyToID("_HnsSnowGate"), OffsetId = Shader.PropertyToID("_HnsSnowOffset"), VelId = Shader.PropertyToID("_HnsSnowVel"),
            AmbientId = Shader.PropertyToID("_HnsSnowAmbient"), CloudBaseId = Shader.PropertyToID("_HnsSnowCloudBase"), FallId = Shader.PropertyToID("_HnsSnowFall"),
            CloudOffsetId = Shader.PropertyToID("_HnsSnowCloudOffset"), MoonId = Shader.PropertyToID("_HnsSnowMoonDir");

        /// <summary>Called by <see cref="DriftTrack"/> once its pieces are built (before it collects its renderers).</summary>
        public static void Attach(DriftTrack track)
        {
            float t0 = Time.realtimeSinceStartup;
            var s = track.gameObject.AddComponent<TrackSnow>();
            Instance = s;
            SnowCover.Build(track.transform);
            s.CollectMaterials(track.transform);
            s._fx = new GameObject("Snow");
            s._fx.transform.SetParent(track.transform, false);
            bool ok = s.BuildFlakes(s._fx.transform) & s.BuildClouds(s._fx.transform);
            s.BuildAudio(s._fx.transform);
            s.CollectLights(track.transform);
            s.SetGlobals();
            s.SetOn(Enabled && ok);
            Debug.Log($"[Snow] built in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms: {s._mats.Count} materials, {s._lights.Count} lights, shaders {(ok ? "ok" : "MISSING")}, on {s.On}");
        }

        /// <summary>Switches the whole effect (materials, flakes, clouds, sounds).</summary>
        public void SetOn(bool on)
        {
            if (on && (_snowShader == null || _flakeMats.Count == 0)) on = false;
            On = on;
            SwapMaterials(on);
            if (_fx != null) _fx.SetActive(on);
            HookSteps(on);
            Camera.onPreCull -= PreCull;
            if (on) Camera.onPreCull += PreCull;
        }

        /// <summary>Tests (cost split): the surface layer and the flakes / clouds / wind separately.</summary>
        public void SetParts(bool surfaces, bool fx)
        {
            if (!On) return;
            SwapMaterials(surfaces);
            if (_fx != null) _fx.SetActive(fx);
        }

        /// <summary>Console: on / off for the session.</summary>
        public static string Toggle(bool on)
        {
            Enabled = on;
            if (Instance == null) return on ? "śnieg włączony (pojawi się w lobby)" : "śnieg wyłączony";
            Instance.SetOn(on);
            return on ? (Instance.On ? "śnieg włączony" : "śnieg: brak shaderów - nie da się włączyć") : "śnieg wyłączony";
        }

        public string Info()
        {
            int flakes = 0;
            foreach (var f in _flakeCounts) flakes += f;
            return $"śnieg {(On ? "włączony" : "wyłączony")}: {_mats.Count} materiałów, {flakes} płatków w 3 warstwach, {_lights.Count} świateł (+ latarki), " +
                   $"mapa zadaszeń {SnowCover.W}x{SnowCover.H} po {SnowCover.Cell} m, wiatr {Wind.magnitude:0.0} m/s (podmuch {Gust:0.00}), kroki: {StepInfo()}";
        }

        private void SetGlobals()
        {
            Shader.SetGlobalTexture(CoverId, SnowCover.Tex);
            Shader.SetGlobalVector(CoverRectId, SnowCover.Rect);
            Shader.SetGlobalVector(IndoorId, SnowCover.Indoor);
            Shader.SetGlobalTexture(NoiseId, Noise);
            Shader.SetGlobalVector(GateId, new Vector4(DriftTrackLayout.PadEast - 3f, 0f, DriftTrackLayout.ArchZ + 5f, 0f));
            Shader.SetGlobalVector(AmbientId, new Vector4(0.055f, 0.06f, 0.075f, 0f));
            Shader.SetGlobalFloat(CloudBaseId, CloudBase - 8f);
            Shader.SetGlobalFloat(FallId, 1f);
            Shader.SetGlobalVector(MoonId, DriftTrackMoon.Dir);
            Shader.SetGlobalVector(ParamsId, new Vector4(1f, WindDir.x, WindDir.z, 0f));
        }

        private void LateUpdate()
        {
            if (!On) return;
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            float t = Time.time;
            // gusts: two slow noises; the wind turns a little with them
            float g = Mathf.PerlinNoise(t * 0.11f, 3.7f) * 0.65f + Mathf.PerlinNoise(t * 0.37f, 9.1f) * 0.35f;
            Gust = Mathf.Clamp01((g - 0.3f) * 1.8f);
            float turn = (Mathf.PerlinNoise(t * 0.05f, 1.3f) - 0.5f) * 0.6f;
            Vector3 dir = Quaternion.Euler(0f, turn * Mathf.Rad2Deg, 0f) * WindDir;
            Wind = dir * (0.7f + 3.2f * Gust * Gust);
            _ox += Wind.x * dt;
            _oz += Wind.z * dt;
            _oy -= FallSpeed * (1f + 0.25f * Gust) * dt;
            _cx += Wind.x * 0.6f * dt;
            _cz += Wind.z * 0.6f * dt;
            Shader.SetGlobalVector(OffsetId, new Vector4((float)_ox, (float)_oy, (float)_oz, 0f));
            Shader.SetGlobalVector(VelId, new Vector4(Wind.x, -FallSpeed * (1f + 0.25f * Gust), Wind.z, 0f));
            Shader.SetGlobalVector(CloudOffsetId, new Vector4(-(float)_cx, -(float)_cz, t * 0.0007f, t * 0.0004f));
            Shader.SetGlobalVector(ParamsId, new Vector4(1f, dir.x, dir.z, 0f));
            UpdateLights();
            UpdateAudio(dt);
        }

        private void OnDestroy()
        {
            SetOn(false);
            Camera.onPreCull -= PreCull;
            if (Instance == this) Instance = null;
            SnowCover.Release();
            foreach (var m in _flakeMats) if (m != null) Destroy(m);
            if (_cloudMat != null) Destroy(_cloudMat);
            _camVel.Clear();
        }
    }
}
