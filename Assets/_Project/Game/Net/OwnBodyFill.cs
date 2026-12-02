using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Local player, camera out of the eyes (emote orbit, cinematics, dead): the own flashlight never lights the own
    /// body (layer 8, so the first-person shadow body stays dark), so in the dark garage the dancing body was black on
    /// the own screen while the others saw it lit. This soft point light at the camera lights only layer 8 while the
    /// lamp is on (a little always, like the bounce of the beam). Runs after <see cref="EmoteCamera"/> moved the camera.
    /// 2026-12-02.
    /// </summary>
    [DefaultExecutionOrder(140)]
    public sealed class OwnBodyFill : MonoBehaviour
    {
        private NetPlayer _p;
        private Light _light;
        private float _k;

        /// <summary>The fill light (tests).</summary>
        public Light Light => _light;

        private void Awake()
        {
            _p = GetComponent<NetPlayer>();
            var go = new GameObject("OwnBodyFill");
            go.transform.SetParent(transform, false);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Point;
            _light.range = 7f;
            _light.color = new Color(1f, 0.95f, 0.85f);
            _light.shadows = LightShadows.None;
            _light.renderMode = LightRenderMode.ForcePixel;
            _light.cullingMask = 1 << PlayerAvatarBinder.LocalBodyLayer;
            _light.intensity = 0f;
            _light.enabled = false;
        }

        private void LateUpdate()
        {
            if (_p == null || !_p.IsOwner) return;
            var em = GetComponent<EmoteCamera>();
            bool outOfEyes = (em != null && em.Weight > 0.12f) || _p.Life.Value == LifeState.Dead;
            bool lamp = _p.Flashlight != null && _p.Flashlight.IsOn;
            float want = outOfEyes ? (lamp ? 1f : 0.35f) : 0f;
            _k = Mathf.MoveTowards(_k, want, Time.deltaTime * 3f);
            _light.enabled = _k > 0.01f;
            // LevelLighting (LateUpdate, order 0) adds the level bits to every light it finds - this one stays on the body.
            _light.cullingMask = 1 << PlayerAvatarBinder.LocalBodyLayer;
            if (!_light.enabled) return;
            var cam = _p.Camera != null ? _p.Camera.transform : null;
            Vector3 at = cam != null ? cam.position : transform.position + Vector3.up * 1.6f;
            // a little above the camera so the face is not flat-lit
            _light.transform.position = at + Vector3.up * 0.4f;
            _light.intensity = 1.1f * _k;
        }
    }
}
