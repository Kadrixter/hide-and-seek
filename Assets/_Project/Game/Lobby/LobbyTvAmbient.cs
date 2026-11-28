using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Ambient light of the lobby TV (as on TV sets with LEDs on the back): a strip of LEDs around the set and their
    /// glow on the wall take the colours of the picture's edges - whatever the screen shows (a video, the CCTV loop).
    /// The screen texture is shrunk on the GPU to 16 x 9 (mip chain = a real average, no flicker from single pixels),
    /// read back without blocking about <see cref="ReadRate"/> times a second, cut into zones along the four edges
    /// (<see cref="ZonesX"/> / <see cref="ZonesY"/>), blurred along the strip, and every zone glides to its new colour
    /// (<see cref="Smooth"/> s), so nothing jumps on cuts. The old warm strips of the scene are switched off; the light
    /// behind the set and the room glow of the TV follow the picture's average colour.
    /// Geometry and textures: <c>LobbyTvAmbient.Build.cs</c>. Test: <c>-tvambitest</c> puts four colour fields on the screen.
    /// </summary>
    public partial class LobbyTvAmbient : MonoBehaviour
    {
        public const int ZonesX = 16, ZonesY = 9;
        public const float ReadRate = 15f, Smooth = 0.28f;
        private const int SrcW = 256, SrcH = 144, Mip = 4; // 256 x 144 >> 4 = 16 x 9

        private static readonly bool TestPattern = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tvambitest") >= 0;

        private LobbyTv _tv;
        private RenderTexture _src;
        private bool _pending, _ok;
        private float _nextRead;
        private Texture2D _test;
        // Zone colours: target (last read) and shown (smoothed). Order along a strip: left -> right, bottom -> top.
        private readonly Color[][] _target = { new Color[ZonesX], new Color[ZonesX], new Color[ZonesY], new Color[ZonesY] };
        private readonly Color[][] _shown = { new Color[ZonesX], new Color[ZonesX], new Color[ZonesY], new Color[ZonesY] };
        private const int Top = 0, Bottom = 1, Left = 2, Right = 3;
        private Light _back;
        private float _backBase;

        /// <summary>Average colour of the LEDs now (tests).</summary>
        public Color Average { get; private set; }
        /// <summary>Shown colour of a zone (tests): edge 0 top, 1 bottom, 2 left, 3 right.</summary>
        public Color Zone(int edge, int i) => _shown[edge][Mathf.Clamp(i, 0, _shown[edge].Length - 1)];

        public void Init(LobbyTv tv)
        {
            _tv = tv;
            if (tv == null || tv.screen == null || !SystemInfo.supportsAsyncGPUReadback) { enabled = false; return; }
            var shader = Resources.Load<Shader>("Shaders/HnsTvHalo");
            if (shader == null) { Debug.Log("[TvAmbient] shader missing"); enabled = false; return; }
            _src = new RenderTexture(SrcW, SrcH, 0, RenderTextureFormat.ARGB32) { name = "TvAmbientSrc", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Bilinear };
            _src.Create();
            Build(shader); // LobbyTvAmbient.Build.cs
            foreach (var t in tv.GetComponentsInChildren<Transform>(true))
            {
                // The scene's fixed warm strips and backlight: replaced by the ones that follow the picture.
                if (t.name == "LedTop" || t.name == "LedBottom" || t.name == "LedL" || t.name == "LedR")
                {
                    var rd = t.GetComponent<Renderer>();
                    if (rd != null) rd.enabled = false;
                }
                else if (t.name == "TvBacklight") _back = t.GetComponent<Light>();
            }
            if (_back != null) _backBase = _back.intensity;
            if (TestPattern) _test = MakeTestPattern();
            _ok = true;
            Debug.Log($"[TvAmbient] on: {ZonesX}+{ZonesX}+{ZonesY}+{ZonesY} zones, screen {_size.x:0.00} x {_size.y:0.00} m");
        }

        private void OnDestroy()
        {
            if (_src != null) { _src.Release(); Destroy(_src); }
            DestroyBuilt();
        }

        private void LateUpdate()
        {
            if (!_ok || _tv == null) return;
            var mat = _tv.ScreenMaterial;
            if (mat == null) return;
            if (_test != null) { mat.mainTexture = _test; mat.mainTextureOffset = Vector2.zero; }
            var tex = mat.mainTexture;
            if (tex != null && !_pending && Time.unscaledTime >= _nextRead)
            {
                _nextRead = Time.unscaledTime + 1f / ReadRate;
                Graphics.Blit(tex, _src);
                _src.GenerateMips();
                _pending = true;
                AsyncGPUReadback.Request(_src, Mip, TextureFormat.RGBA32, OnRead);
            }

            // Every zone glides to its target: frame-rate independent, no jumps on cuts.
            float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Smooth);
            Color sum = Color.black;
            int count = 0;
            for (int e = 0; e < 4; e++)
            {
                var sh = _shown[e];
                var tg = _target[e];
                for (int i = 0; i < sh.Length; i++)
                {
                    sh[i] = Color.Lerp(sh[i], tg[i], k);
                    sum += sh[i];
                    count++;
                }
            }
            Average = sum / count;
            Paint(); // LobbyTvAmbient.Build.cs

            float lum = Average.r * 0.3f + Average.g * 0.59f + Average.b * 0.11f, max = Mathf.Max(0.05f, Average.maxColorComponent);
            var hue = Color.Lerp(Average / max, Color.white, 0.2f);
            if (_back != null)
            {
                _back.color = hue;
                _back.intensity = _backBase * Mathf.Lerp(0.15f, 2.2f, Mathf.Clamp01(lum * 1.6f));
            }
            if (_tv.glow != null) _tv.glow.color = Color.Lerp(hue, Color.white, 0.25f);
        }

        private void OnRead(AsyncGPUReadbackRequest req)
        {
            _pending = false;
            if (this == null || req.hasError) return;
            var px = req.GetData<Color32>();
            if (px.Length < ZonesX * ZonesY) return;
            // Three rows / columns from each edge, the outermost counts most. Row 0 of the data is the bottom of the picture.
            for (int x = 0; x < ZonesX; x++)
            {
                _target[Top][x] = Mix(At(px, x, ZonesY - 1), At(px, x, ZonesY - 2), At(px, x, ZonesY - 3));
                _target[Bottom][x] = Mix(At(px, x, 0), At(px, x, 1), At(px, x, 2));
            }
            for (int y = 0; y < ZonesY; y++)
            {
                _target[Left][y] = Mix(At(px, 0, y), At(px, 1, y), At(px, 2, y));
                _target[Right][y] = Mix(At(px, ZonesX - 1, y), At(px, ZonesX - 2, y), At(px, ZonesX - 3, y));
            }
            for (int e = 0; e < 4; e++) Soften(_target[e]);
        }

        private static Color At(NativeArray<Color32> px, int x, int y) => px[y * ZonesX + x];

        /// <summary>Edge colour of a zone: weighted, a bit more saturated and brighter than the picture (LEDs are vivid).</summary>
        private static Color Mix(Color a, Color b, Color c)
        {
            var m = a * 0.5f + b * 0.3f + c * 0.2f;
            float g = m.r * 0.3f + m.g * 0.59f + m.b * 0.11f;
            m = new Color(g + (m.r - g) * 1.4f, g + (m.g - g) * 1.4f, g + (m.b - g) * 1.4f) * 1.15f;
            return new Color(Mathf.Clamp01(m.r), Mathf.Clamp01(m.g), Mathf.Clamp01(m.b), 1f);
        }

        /// <summary>1-2-1 blur along the strip: neighbouring LEDs never differ sharply.</summary>
        private static void Soften(Color[] z)
        {
            Color prev = z[0];
            for (int i = 0; i < z.Length; i++)
            {
                Color cur = z[i], next = z[Mathf.Min(i + 1, z.Length - 1)];
                z[i] = prev * 0.25f + cur * 0.5f + next * 0.25f;
                prev = cur;
            }
        }

        /// <summary>Linear sample of an edge's zones at <paramref name="t"/> 0..1 along the strip.</summary>
        private Color Sample(int edge, float t)
        {
            var z = _shown[edge];
            float f = Mathf.Clamp(t * z.Length - 0.5f, 0f, z.Length - 1f);
            int i = (int)f;
            return i >= z.Length - 1 ? z[z.Length - 1] : Color.Lerp(z[i], z[i + 1], f - i);
        }

        /// <summary>Test picture: red top left, green top right, blue bottom left, yellow bottom right.</summary>
        private static Texture2D MakeTestPattern()
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(new[] { Color.blue, new Color(1f, 1f, 0f), Color.red, Color.green }); // rows from the bottom
            t.Apply();
            return t;
        }
    }
}
