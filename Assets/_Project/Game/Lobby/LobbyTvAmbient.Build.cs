using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Lobby TV ambient light: what is drawn. A thin strip of LEDs around the set (one mesh, a 32 x 4 texture: one row
    /// per edge, filtered, so the colours run smoothly along the strip) and the glow on the wall behind it (one quad,
    /// a small texture painted on the CPU: every texel takes the colour of the nearest point of the set's outline,
    /// fading with the distance from it). Both additive (<c>HideAndSeek/TvHalo</c>).
    /// </summary>
    public partial class LobbyTvAmbient
    {
        /// <summary>How far the glow reaches on the wall (m) and where it has dropped to 1/e.</summary>
        public const float Reach = 1.25f, Falloff = 0.4f;
        private const int LedW = 32, HaloW = 96, HaloH = 60;
        private const float StripWidth = 0.022f;

        private Vector2 _size;
        private Texture2D _ledTex, _haloTex;
        private Color32[] _ledPx, _haloPx;
        private Material _ledMat, _haloMat;
        private GameObject _root;
        // Per halo texel: two outline samples (edge, place along it, weight) and the falloff.
        private byte[] _e1, _e2;
        private float[] _t1, _t2, _w1, _w2, _fall;
        private float _nextPaint;

        private void Build(Shader shader)
        {
            var scr = _tv.screen.transform;
            Vector3 center = _tv.screen.bounds.center, right = scr.right, up = scr.up, n = scr.forward;
            if (Vector3.Dot(n, new Vector3(0f, 1.5f, 0f) - center) < 0f) n = -n; // towards the room
            _size = scr.lossyScale;
            float k = _size.x / 1.48f;               // the set: 1.56 x 0.92 m body around a 1.48 x 0.84 m screen, times k
            float bx = 0.78f * k, by = 0.46f * k;

            _root = new GameObject("TvAmbient");
            _root.transform.SetParent(transform, true);
            _root.transform.SetPositionAndRotation(center, Quaternion.identity);

            _ledTex = new Texture2D(LedW, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "TvLeds" };
            _ledPx = new Color32[LedW * 4];
            _haloTex = new Texture2D(HaloW, HaloH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "TvHalo" };
            _haloPx = new Color32[HaloW * HaloH];
            _ledMat = new Material(shader) { mainTexture = _ledTex, name = "TvLeds" };
            _ledMat.SetFloat("_Gain", 1.5f);
            _haloMat = new Material(shader) { mainTexture = _haloTex, name = "TvHalo" };
            _haloMat.SetFloat("_Gain", 1.4f);

            // ---- LED strip: four quads just outside the body, a little behind its front
            var v = new Vector3[16];
            var uv = new Vector2[16];
            var tri = new int[24];
            Vector3 back = -n * 0.05f;
            float t = StripWidth;
            void Quad(int q, float x0, float y0, float x1, float y1, int row, bool alongX)
            {
                int b = q * 4;
                v[b] = back + right * x0 + up * y0;
                v[b + 1] = back + right * x1 + up * y0;
                v[b + 2] = back + right * x1 + up * y1;
                v[b + 3] = back + right * x0 + up * y1;
                float rv = (row + 0.5f) / 4f;
                uv[b] = new Vector2(0f, rv);
                uv[b + 1] = new Vector2(alongX ? 1f : 0f, rv);
                uv[b + 2] = new Vector2(1f, rv);
                uv[b + 3] = new Vector2(alongX ? 0f : 1f, rv);
                int i = q * 6;
                tri[i] = b; tri[i + 1] = b + 1; tri[i + 2] = b + 2; tri[i + 3] = b; tri[i + 4] = b + 2; tri[i + 5] = b + 3;
            }
            Quad(0, -bx - t, by, bx + t, by + t, Top, true);
            Quad(1, -bx - t, -by - t, bx + t, -by, Bottom, true);
            Quad(2, -bx - t, -by, -bx, by, Left, false);
            Quad(3, bx, -by, bx + t, by, Right, false);
            AddMesh("Leds", v, uv, tri, _ledMat);

            // ---- glow on the wall: one quad 6 mm off the wall (the wall is 9.2 cm behind the screen)
            float hx = bx + Reach, hy = by + Reach;
            Vector3 wall = -n * 0.086f;
            AddMesh("Halo",
                new[] { wall - right * hx - up * hy, wall + right * hx - up * hy, wall + right * hx + up * hy, wall - right * hx + up * hy },
                new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                new[] { 0, 1, 2, 0, 2, 3 }, _haloMat);

            // ---- per texel: where on the outline its light comes from
            int count = HaloW * HaloH;
            _e1 = new byte[count]; _e2 = new byte[count];
            _t1 = new float[count]; _t2 = new float[count]; _w1 = new float[count]; _w2 = new float[count]; _fall = new float[count];
            for (int y = 0; y < HaloH; y++)
            for (int x = 0; x < HaloW; x++)
            {
                int i = y * HaloW + x;
                float px = ((x + 0.5f) / HaloW * 2f - 1f) * hx, py = ((y + 0.5f) / HaloH * 2f - 1f) * hy;
                float dx = Mathf.Max(Mathf.Abs(px) - bx, 0f), dy = Mathf.Max(Mathf.Abs(py) - by, 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d <= 0f) continue; // behind the set
                _fall[i] = Mathf.Exp(-d / Falloff) * Mathf.Clamp01(1f - d / Reach) * 0.9f;
                _e1[i] = (byte)(py > 0f ? Top : Bottom);
                _t1[i] = Mathf.Clamp01((px + bx) / (2f * bx));
                _e2[i] = (byte)(px > 0f ? Right : Left);
                _t2[i] = Mathf.Clamp01((py + by) / (2f * by));
                _w1[i] = dy / (dx + dy);
                _w2[i] = dx / (dx + dy);
            }
        }

        private void AddMesh(string name, Vector3[] v, Vector2[] uv, int[] tri, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            var m = new Mesh { name = "Tv" + name, vertices = v, uv = uv, triangles = tri };
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        }

        /// <summary>The smoothed zone colours into the two textures (30 times a second is plenty).</summary>
        private void Paint()
        {
            if (Time.unscaledTime < _nextPaint) return;
            _nextPaint = Time.unscaledTime + 1f / 30f;
            for (int e = 0; e < 4; e++)
            for (int x = 0; x < LedW; x++)
                _ledPx[e * LedW + x] = Sample(e, (x + 0.5f) / LedW);
            _ledTex.SetPixels32(_ledPx);
            _ledTex.Apply(false);

            for (int i = 0; i < _haloPx.Length; i++)
            {
                float f = _fall[i];
                if (f <= 0.002f) continue;
                Color c = Color.black;
                if (_w1[i] > 0.001f) c += Sample(_e1[i], _t1[i]) * _w1[i];
                if (_w2[i] > 0.001f) c += Sample(_e2[i], _t2[i]) * _w2[i];
                c *= f;
                _haloPx[i] = new Color(c.r, c.g, c.b, 1f);
            }
            _haloTex.SetPixels32(_haloPx);
            _haloTex.Apply(false);
        }

        private void DestroyBuilt()
        {
            if (_ledTex != null) Destroy(_ledTex);
            if (_haloTex != null) Destroy(_haloTex);
            if (_ledMat != null) Destroy(_ledMat);
            if (_haloMat != null) Destroy(_haloMat);
            if (_test != null) Destroy(_test);
        }
    }
}
