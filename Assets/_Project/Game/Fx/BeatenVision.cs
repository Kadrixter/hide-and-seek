using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Screen of a hider who was just beaten up and runs on adrenaline (local player's camera): a slight blur that grows
    /// towards the edges, a pulsing dark vignette and blood creeping in from the corners. One full-screen pass
    /// (<c>Hidden/HideAndSeek/Beaten</c>); <see cref="NetPlayer"/> switches the component off when nothing shows.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class BeatenVision : MonoBehaviour
    {
        /// <summary>0..1 shown amount (already smoothed by the caller).</summary>
        public float Amount { get; set; }

        static readonly int AmountId = Shader.PropertyToID("_Amount");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int PulseId = Shader.PropertyToID("_Pulse");

        Material _mat;

        void OnEnable()
        {
            if (_mat != null) return;
            var sh = Resources.Load<Shader>("Shaders/HnsBeaten");
            if (sh != null && sh.isSupported) _mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }

        void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            float a = Mathf.Clamp01(Amount);
            if (_mat == null || a < 0.002f)
            {
                Graphics.Blit(src, dst);
                return;
            }
            _mat.SetFloat(AmountId, a);
            _mat.SetFloat(AspectId, src.width / (float)Mathf.Max(1, src.height));
            // A fast heartbeat: two beats close together, a pause.
            float t = Time.unscaledTime * 2.3f;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f)), 6f) + 0.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin((t - 0.18f) * Mathf.PI * 2f)), 6f);
            _mat.SetFloat(PulseId, beat);
            Graphics.Blit(src, dst, _mat);
        }
    }
}
