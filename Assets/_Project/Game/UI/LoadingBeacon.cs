using UnityEngine;
using UnityEngine.UI;

namespace HideAndSeek.Game.UI
{
    /// <summary>
    /// The orange rotating beacon of the <see cref="LoadingScreen"/>, seen from the side: a metal base with screws and a
    /// collar, an amber ribbed glass dome, inside it two opposite mirrors turning round the bulb. A mirror facing the
    /// viewer flashes (halo, a horizontal streak, a warm wash over the bottom-left of the screen); a mirror facing
    /// sideways throws a beam out to the left / right. All sprites are drawn here (2x for a crisp 1080p).
    /// </summary>
    internal sealed class LoadingBeacon
    {
        // display units (reference 1920 x 1080), origin = bottom centre of the beacon
        private const float BoxW = 56f, BoxH = 70f, DomeHalf = 16f, DomeBottom = 18f, CapY = 50f, CapR = 16f;
        private const int Scale = 2;
        private const float TurnsPerSecond = 0.8f;

        private static Sprite _body, _dome, _glass, _lit, _cone;

        private Image _band0, _band1, _domeLit, _halo, _streak, _wash, _beamL, _beamR, _bulb;

        public static LoadingBeacon Build(Transform parent, Vector2 bottomCentre)
        {
            var b = new LoadingBeacon();
            var root = UiKit.Rect("Beacon", parent);
            root.Place(Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f), bottomCentre, new Vector2(BoxW, BoxH));
            root.localScale = Vector3.one * 1.2f;
            Vector2 mid = new Vector2(0.5f, (DomeBottom + CapY) * 0.5f / BoxH);

            b._wash = Glow("Wash", root, new Vector2(0.5f, mid.y), new Vector2(1500f, 950f));
            b._beamL = Img("BeamL", root, Cone, new Vector2(0.5f, mid.y), new Vector2(760f, 230f), new Vector2(1f, 0.5f));
            b._beamL.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            b._beamR = Img("BeamR", root, Cone, new Vector2(0.5f, mid.y), new Vector2(760f, 230f), new Vector2(0f, 0.5f));
            b._beamL.rectTransform.pivot = b._beamR.rectTransform.pivot = new Vector2(0f, 0.5f);
            b._halo = Glow("Halo", root, new Vector2(0.5f, mid.y), new Vector2(150f, 150f));

            Img("Body", root, Body, new Vector2(0.5f, 0.5f), new Vector2(BoxW, BoxH), new Vector2(0.5f, 0.5f));
            var dome = Img("Dome", root, Dome, new Vector2(0.5f, 0.5f), new Vector2(BoxW, BoxH), new Vector2(0.5f, 0.5f));
            dome.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var inside = dome.transform;
            b._bulb = Glow("Bulb", inside, new Vector2(0.5f, mid.y), new Vector2(16f, 20f));
            b._band0 = Glow("Mirror0", inside, new Vector2(0.5f, mid.y), new Vector2(20f, 60f));
            b._band1 = Glow("Mirror1", inside, new Vector2(0.5f, mid.y), new Vector2(20f, 60f));
            b._domeLit = Img("Lit", inside, Lit, new Vector2(0.5f, 0.5f), new Vector2(BoxW, BoxH), new Vector2(0.5f, 0.5f));
            Img("Glass", inside, Glass, new Vector2(0.5f, 0.5f), new Vector2(BoxW, BoxH), new Vector2(0.5f, 0.5f));
            b._streak = Glow("Streak", root, new Vector2(0.5f, mid.y), new Vector2(560f, 9f));
            b.Tick(0f);
            return b;
        }

        /// <summary>Animates on unscaled time; any frozen frame still shows a lit beacon.</summary>
        public void Tick(float t)
        {
            float a = t * TurnsPerSecond * Mathf.PI * 2f;
            float flash = 0f, right = 0f, left = 0f;
            for (int k = 0; k < 2; k++)
            {
                float ang = a + k * Mathf.PI;
                float face = Mathf.Cos(ang), side = Mathf.Sin(ang);
                var band = k == 0 ? _band0 : _band1;
                band.rectTransform.anchoredPosition = new Vector2(side * DomeHalf * 0.82f, 0f);
                float vis = Mathf.Max(0f, face);
                band.rectTransform.sizeDelta = new Vector2(8f + 18f * vis, 58f);
                band.color = new Color(1f, 0.86f, 0.5f, 0.22f + 0.78f * vis * vis);
                flash = Mathf.Max(flash, Mathf.Pow(vis, 7f));
                if (side > 0f) right = Mathf.Max(right, Mathf.Pow(side, 3f)); else left = Mathf.Max(left, Mathf.Pow(-side, 3f));
            }
            _bulb.color = new Color(1f, 0.9f, 0.62f, 0.55f + 0.3f * flash);
            _domeLit.color = new Color(1f, 1f, 1f, 0.18f + 0.6f * flash);
            _halo.color = new Color(1f, 0.55f, 0.12f, 0.2f + 0.5f * flash);
            _halo.rectTransform.sizeDelta = Vector2.one * (120f + 90f * flash);
            _streak.color = new Color(1f, 0.7f, 0.3f, 0.55f * flash);
            _wash.color = new Color(1f, 0.45f, 0.08f, 0.04f + 0.09f * flash);
            _beamR.color = new Color(1f, 0.6f, 0.18f, 0.2f * right);
            _beamL.color = new Color(1f, 0.6f, 0.18f, 0.2f * left);
        }

        private static Image Glow(string name, Transform parent, Vector2 anchor, Vector2 size) =>
            Img(name, parent, LoadingArt.Glow, anchor, size, new Vector2(0.5f, 0.5f));

        private static Image Img(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 size, Vector2 pivot)
        {
            var img = UiKit.Image(name, parent, Color.white);
            img.sprite = sprite;
            img.raycastTarget = false;
            img.rectTransform.Place(anchor, anchor, pivot, Vector2.zero, size);
            return img;
        }

        // ================================================================ sprites

        private static Sprite Body => _body != null ? _body : (_body = Paint("BeaconBody", BodyPx));
        private static Sprite Dome => _dome != null ? _dome : (_dome = Paint("BeaconDome", DomePx));
        private static Sprite Glass => _glass != null ? _glass : (_glass = Paint("BeaconGlass", GlassPx));
        private static Sprite Lit => _lit != null ? _lit : (_lit = Paint("BeaconLit", LitPx));
        private static Sprite Cone => _cone != null ? _cone : (_cone = MakeCone());

        private delegate Color PixelFn(float x, float y);

        /// <summary>Draws a BoxW x BoxH sprite at 2x with 4x4 supersampling (x: -BoxW/2..BoxW/2, y: 0..BoxH).</summary>
        private static Sprite Paint(string name, PixelFn fn)
        {
            int w = (int)BoxW * Scale, h = (int)BoxH * Scale;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color acc = Color.clear;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                {
                    float ux = (x + (sx + 0.5f) / 4f) / Scale - BoxW * 0.5f, uy = (y + (sy + 0.5f) / 4f) / Scale;
                    Color c = fn(ux, uy);
                    acc += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a); // premultiplied average
                }
                acc /= 16f;
                px[y * w + x] = acc.a > 0.0001f ? (Color32)new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a) : new Color32(0, 0, 0, 0);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = name,
            };
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f * Scale);
        }

        private static bool InDome(float x, float y) =>
            y >= DomeBottom && (y <= CapY ? Mathf.Abs(x) <= DomeHalf : (x / DomeHalf) * (x / DomeHalf) + ((y - CapY) / CapR) * ((y - CapY) / CapR) <= 1f);

        /// <summary>Cylinder / cap shading 0..1 (1 = facing the viewer).</summary>
        private static float DomeFacing(float x, float y)
        {
            float u = Mathf.Clamp(x / DomeHalf, -1f, 1f);
            float f = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
            if (y > CapY) f *= Mathf.Sqrt(Mathf.Max(0f, 1f - ((y - CapY) / CapR) * ((y - CapY) / CapR) * 0.85f));
            return f;
        }

        private static Color BodyPx(float x, float y)
        {
            float ax = Mathf.Abs(x);
            if (y < 13f) // base: a low trapezoid, bevelled top edge, two screws
            {
                float hw = Mathf.Lerp(24f, 20.5f, y / 13f);
                if (ax > hw) return Color.clear;
                float u = x / hw, cyl = 0.7f + 0.3f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                float g = Mathf.Lerp(0.07f, 0.15f, y / 13f) * cyl;
                if (y > 11.6f) g = 0.32f * cyl;                       // bevel catching the light
                if (y < 1.2f) g *= 0.55f;
                if (ax > hw - 1f) g *= 0.6f;
                var c = new Color(g, g, g * 1.06f, 1f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float dx = x - s * 15f, dy = y - 6f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < 1.9f) c = d < 1.2f ? new Color(0.36f, 0.36f, 0.38f) * (dy > 0f ? 1f : 0.6f) : new Color(0.03f, 0.03f, 0.03f);
                }
                return c;
            }
            if (y < DomeBottom) // collar: a lighter ring with grooves
            {
                if (ax > 19f) return Color.clear;
                float u = x / 19f, cyl = 0.55f + 0.45f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                float g = (Mathf.Repeat(y, 1.6f) < 0.5f ? 0.1f : 0.24f) * cyl;
                if (x < -9f && x > -13f) g += 0.08f;                   // highlight
                return new Color(g, g, g * 1.05f, 1f);
            }
            return Color.clear;
        }

        private static Color DomePx(float x, float y)
        {
            if (!InDome(x, y)) return Color.clear;
            float f = DomeFacing(x, y);
            return new Color(0.2f + 0.3f * f, 0.06f + 0.1f * f, 0.01f, 1f); // unlit amber glass
        }

        private static Color LitPx(float x, float y)
        {
            if (!InDome(x, y)) return Color.clear;
            float f = DomeFacing(x, y);
            return new Color(1f, 0.55f + 0.25f * f, 0.12f + 0.2f * f, 0.35f + 0.5f * f);
        }

        /// <summary>Fresnel ribs, a darker band at the foot, dark edges, specular streaks (over the light inside).</summary>
        private static Color GlassPx(float x, float y)
        {
            if (!InDome(x, y)) return Color.clear;
            float u = x / DomeHalf, f = DomeFacing(x, y);
            float a = 0f;
            Color c = Color.clear;
            void Over(Color col, float al)
            {
                al = Mathf.Clamp01(al);
                if (al <= 0f) return;
                float na = al + a * (1f - al);
                c = (col * al + c * a * (1f - al)) / Mathf.Max(na, 1e-4f);
                a = na;
            }
            float rib = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(Mathf.Asin(Mathf.Clamp(u, -1f, 1f)) * 9f), 3f);
            if (y < CapY + 6f) Over(new Color(0.12f, 0.03f, 0f), rib * 0.35f);
            float ring = y - DomeBottom;
            if (ring < 3f) Over(new Color(0.08f, 0.02f, 0f), 0.6f - ring * 0.12f);
            if (Mathf.Abs(y - (CapY - 6f)) < 0.6f) Over(new Color(0.1f, 0.03f, 0f), 0.35f);
            Over(Color.black, (1f - f) * 0.55f);
            float spec = Mathf.Exp(-Mathf.Pow((u + 0.55f) / 0.1f, 2f)) * Mathf.Clamp01((y - DomeBottom - 3f) / 6f) * Mathf.Clamp01((CapY + 8f - y) / 6f);
            Over(Color.white, spec * 0.5f);
            float spec2 = Mathf.Exp(-Mathf.Pow((u - 0.62f) / 0.06f, 2f)) * Mathf.Clamp01((y - DomeBottom - 6f) / 8f) * Mathf.Clamp01((CapY - y) / 8f);
            Over(new Color(1f, 0.85f, 0.7f), spec2 * 0.22f);
            float cx = x + 6f, cy = y - (CapY + 9f);
            Over(Color.white, Mathf.Exp(-(cx * cx / 10f + cy * cy / 5f)) * 0.55f); // cap highlight
            return new Color(c.r, c.g, c.b, a);
        }

        /// <summary>Beam seen from the side: a soft cone opening to the right from its left edge.</summary>
        private static Sprite MakeCone()
        {
            const int w = 256, h = 96;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h * 2f - 1f;
                float spread = 0.08f + 0.92f * u;
                float across = Mathf.Clamp01(1f - Mathf.Abs(v) / spread);
                float a = across * across * Mathf.Pow(1f - u, 1.6f) * Mathf.Clamp01(u * 14f);
                px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "BeaconCone",
            };
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f));
        }
    }
}
