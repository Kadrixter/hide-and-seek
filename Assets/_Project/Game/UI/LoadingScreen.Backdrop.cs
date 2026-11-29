using HideAndSeek.Game.Net;
using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// Background of the <see cref="LoadingScreen"/>: a picture from the game (Resources/Loading: lobby*, parking*,
    /// school*; one of each kind picked at random when the screen comes up, the procedural garage of
    /// <see cref="LoadingArt"/> if there is none) under a slow push-in, cross-faded when the target changes (lobby ->
    /// map), plus dust motes drifting through the light.
    /// </summary>
    public sealed partial class LoadingScreen
    {
        private const float CrossFade = 0.6f, PushIn = 26f;
        private const int Motes = 28;

        private RawImage _artA, _artB;
        private AspectRatioFitter _fitA, _fitB;
        private string _backKey;
        private float _backAt, _fadeAt = -10f;
        private RectTransform[] _motes;
        private Image[] _moteImg;
        private Vector4[] _moteSeed;

        private void BuildBackdrop(Transform root)
        {
            _artA = Art("ArtA", root, out _fitA);
            _artB = Art("ArtB", root, out _fitB);
            _artB.color = new Color(1f, 1f, 1f, 0f);

            _motes = new RectTransform[Motes];
            _moteImg = new Image[Motes];
            _moteSeed = new Vector4[Motes];
            var rng = new System.Random(77);
            for (int i = 0; i < Motes; i++)
            {
                var img = UiKit.Image("Mote", root, Color.white);
                img.sprite = LoadingArt.Glow;
                img.raycastTarget = false;
                float s = 3f + 7f * (float)(rng.NextDouble() * rng.NextDouble());
                img.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(s, s));
                _motes[i] = img.rectTransform;
                _moteImg[i] = img;
                _moteSeed[i] = new Vector4((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble(), s);
            }
        }

        private static RawImage Art(string name, Transform root, out AspectRatioFitter fit)
        {
            var rt = UiKit.Rect(name, root);
            rt.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            fit = rt.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // covers the screen at any aspect, never stretched
            return raw;
        }

        /// <summary>Which kind of picture fits the current stage.</summary>
        private string BackdropKey()
        {
            if (_stage != LoadingStage.Map) return "lobby";
            string s = NetSession.IsMapScene(_opScene) ? _opScene : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return s == NetSession.SchoolScene ? "school" : "parking";
        }

        private void TickBackdrop(float t, bool first)
        {
            string key = BackdropKey();
            if (first || _backKey == null)
            {
                _backKey = key;
                SetArt(_artA, _fitA, LoadingArt.Backdrop(key));
                _artB.color = new Color(1f, 1f, 1f, 0f);
                _backAt = t;
                _fadeAt = -10f;
            }
            else if (key != _backKey)
            {
                _backKey = key;
                // the old picture moves to the back, the new one fades in on top and becomes A once opaque
                SetArt(_artB, _fitB, _artA.texture);
                _artB.rectTransform.localScale = _artA.rectTransform.localScale;
                _artB.rectTransform.anchoredPosition = _artA.rectTransform.anchoredPosition;
                SetArt(_artA, _fitA, LoadingArt.Backdrop(key));
                _artB.transform.SetSiblingIndex(_artA.transform.GetSiblingIndex());
                _artB.color = Color.white;
                _artA.color = new Color(1f, 1f, 1f, 0f);
                _fadeAt = t;
                _backAt = t;
            }
            float f = Mathf.Clamp01((t - _fadeAt) / CrossFade);
            _artA.color = new Color(1f, 1f, 1f, _fadeAt < 0f ? 1f : f * f * (3f - 2f * f));
            if (f >= 1f && _artB.color.a > 0f) _artB.color = new Color(1f, 1f, 1f, 0f);

            // slow push-in with a little sideways drift (eased, stops after PushIn seconds)
            float k = Mathf.Clamp01((t - _backAt) / PushIn);
            k = 1f - (1f - k) * (1f - k);
            _artA.rectTransform.localScale = Vector3.one * (1.02f + 0.06f * k);
            _artA.rectTransform.anchoredPosition = new Vector2(-28f * k, 6f * k);

            // dust motes: rise slowly, sway, twinkle, fade in and out over their path
            for (int i = 0; i < Motes; i++)
            {
                var s = _moteSeed[i];
                float speed = 0.012f + 0.02f * s.y;
                float life = Mathf.Repeat(s.x + t * speed, 1f);
                float x = s.z * 1920f + Mathf.Sin(t * (0.25f + 0.3f * s.y) + s.x * 20f) * 40f;
                float y = Mathf.Lerp(-20f, 1100f, life);
                _motes[i].anchoredPosition = new Vector2(x, y);
                float tw = 0.6f + 0.4f * Mathf.Sin(t * (1.2f + s.z * 2f) + s.y * 30f);
                float edge = Mathf.Sin(life * Mathf.PI);
                _moteImg[i].color = new Color(1f, 0.93f, 0.82f, (0.05f + 0.1f * (s.w / 10f)) * tw * edge);
            }
        }

        private static void SetArt(RawImage img, AspectRatioFitter fit, Texture tex)
        {
            img.texture = tex;
            if (tex != null) fit.aspectRatio = tex.width / (float)tex.height;
        }
    }
}
