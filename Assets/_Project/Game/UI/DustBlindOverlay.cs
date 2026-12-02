using HideAndSeek.Game.Net;
using HideAndSeek.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Dust in the eyes of the local seeker (hider's X throw, 2026-12-02 rework of the flat tan rectangle): a burst of
    /// drifting dust cloud and grit that clears from the middle first, a reddish irritated rim and the eyes blinking it
    /// out (lids closing from the top and the bottom). Driven by <see cref="NetPlayer.BlindUntil"/> only.
    /// </summary>
    public class DustBlindOverlay : MonoBehaviour
    {
        private static DustBlindOverlay _instance;
        private RawImage _core, _edge, _grit, _rim;
        private RawImage _lidTop, _lidBottom;
        private float _shown;
        private double _lastUntil;
        private float _blinkAt, _blinkT = -1f;

        public static void Ensure()
        {
            if (_instance != null) return;
            var go = new GameObject("[DustBlindOverlay]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<DustBlindOverlay>();
        }

        private void Awake()
        {
            var canvas = UiKit.CreateCanvas("DustCanvas", 7, transform);
            _core = Layer("DustCore", canvas.transform, DustTextures.Cloud, false);
            _edge = Layer("DustEdge", canvas.transform, DustTextures.EdgeCloud, true);
            _grit = Layer("DustGrit", canvas.transform, DustTextures.Grit, false);
            _rim = Layer("DustRim", canvas.transform, DustTextures.Rim, true);
            _lidTop = Lid("LidTop", canvas.transform, true);
            _lidBottom = Lid("LidBottom", canvas.transform, false);
            SetVisible(false);
        }

        private static RawImage Layer(string name, Transform parent, Texture2D tex, bool clamp)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            img.rectTransform.Stretch();
            img.color = new Color(1f, 1f, 1f, 0f);
            if (!clamp) img.uvRect = new Rect(0f, 0f, 1.6f, 0.9f);
            return img;
        }

        private static RawImage Lid(string name, Transform parent, bool top)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<RawImage>();
            img.texture = DustTextures.Lid;
            img.raycastTarget = false;
            // the texture is opaque at v = 1: the top lid as it is, the bottom one flipped
            img.uvRect = top ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 1f, 1f, -1f);
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, top ? 0.5f : 0f);
            rt.anchorMax = new Vector2(1f, top ? 1f : 0.5f);
            rt.pivot = new Vector2(0.5f, top ? 1f : 0f); // grows from the screen edge
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        private void SetVisible(bool on)
        {
            _core.enabled = _edge.enabled = _grit.enabled = _rim.enabled = on;
            _lidTop.enabled = _lidBottom.enabled = on;
        }

        private void LateUpdate()
        {
            var me = NetPlayer.Local;
            var mm = MatchManager.Instance;
            double left = me != null && mm != null && me.IsSeeker && me.Life.Value == Core.LifeState.Alive ? me.BlindUntil.Value - mm.Now : 0d;
            if (left <= 0d)
            {
                _shown = Mathf.MoveTowards(_shown, 0f, Time.unscaledDeltaTime * 3f);
                if (_shown <= 0f) { SetVisible(false); return; }
            }
            else
            {
                if (me.BlindUntil.Value != _lastUntil) { _lastUntil = me.BlindUntil.Value; _blinkAt = Time.unscaledTime + 0.35f; }
                _shown = 1f;
            }
            SetVisible(true);
            float l = Mathf.Max(0f, (float)left);
            float since = Tuning.DustBlindTime - l;                          // seconds since the hit
            float burst = Mathf.Clamp01(since / 0.12f);                     // the handful lands
            float t = Time.unscaledTime;

            // Middle clears first, the edges last; a slow drift and a little shake of the cloud.
            float core = burst * Mathf.Clamp01(l / 1.7f) * _shown;
            float edge = burst * Mathf.Clamp01(l / 0.7f + 0.15f) * _shown;
            _core.color = new Color(1f, 1f, 1f, 0.96f * core);
            _edge.color = new Color(1f, 1f, 1f, edge);
            _grit.color = new Color(1f, 1f, 1f, 0.9f * Mathf.Max(core, edge * 0.6f));
            _rim.color = new Color(1f, 1f, 1f, (0.35f + 0.15f * Mathf.Sin(t * 5f)) * Mathf.Clamp01(l / 0.5f + 0.2f) * _shown);
            float shake = 0.004f * (1f - burst * 0.6f);
            _core.uvRect = new Rect(0.03f * t + shake * Mathf.Sin(t * 31f), -0.05f * t, 1.6f, 0.9f);
            _edge.uvRect = new Rect(shake * Mathf.Sin(t * 23f), shake * Mathf.Cos(t * 27f), 1f, 1f);
            _grit.uvRect = new Rect(0.01f * t, -0.11f * t, 3.2f, 1.8f);
            float zoom = 1f + 0.12f * (1f - burst);
            _core.rectTransform.localScale = _edge.rectTransform.localScale = new Vector3(zoom, zoom, 1f);

            // Blinking the dust out: a quick close-open every ~0.9 s while it lasts.
            float lid = 0f;
            if (l > 0.3f && _blinkT < 0f && t >= _blinkAt) _blinkT = 0f;
            if (_blinkT >= 0f)
            {
                _blinkT += Time.unscaledDeltaTime;
                const float Dur = 0.26f;
                float k = _blinkT / Dur;
                lid = k < 0.45f ? k / 0.45f : 1f - (k - 0.45f) / 0.55f;
                if (_blinkT >= Dur) { _blinkT = -1f; _blinkAt = t + Random.Range(0.6f, 1.1f); lid = 0f; }
            }
            lid = Mathf.Clamp01(lid) * _shown;
            _lidTop.rectTransform.localScale = new Vector3(1f, lid * 1.35f, 1f);
            _lidBottom.rectTransform.localScale = new Vector3(1f, lid * 1.35f, 1f);
        }
    }
}
