using UnityEngine;

namespace HideAndSeek.Game.Editor.LiveView
{
    /// <summary>Renders the open scene from the viewer's camera pose into a JPEG (hidden editor-only camera).</summary>
    static class LiveViewRender
    {
        static Camera _cam;
        static RenderTexture _rt;
        static Texture2D _tex;

        public static Camera Cam
        {
            get
            {
                if (_cam != null) return _cam;
                var go = new GameObject("~LiveViewCam") { hideFlags = HideFlags.HideAndDontSave };
                _cam = go.AddComponent<Camera>();
                _cam.enabled = false;
                _cam.nearClipPlane = 0.03f;
                _cam.farClipPlane = 600f;
                _cam.allowHDR = false;
                _cam.allowMSAA = true;
                _cam.useOcclusionCulling = false;
                return _cam;
            }
        }

        static Light _lamp;
        static Light Lamp
        {
            get
            {
                if (_lamp != null) return _lamp;
                var go = new GameObject("~LiveViewLamp") { hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetParent(Cam.transform, false);
                _lamp = go.AddComponent<Light>();
                _lamp.type = LightType.Spot;
                _lamp.spotAngle = 130f;
                _lamp.innerSpotAngle = 90f;
                _lamp.range = 45f;
                _lamp.shadows = LightShadows.Soft;
                _lamp.color = new Color(1f, 0.95f, 0.88f);
                _lamp.enabled = false;
                return _lamp;
            }
        }

        static void Place(CamPose p, float aspect)
        {
            var c = Cam;
            c.transform.SetPositionAndRotation(p.Pos, p.Rot);
            c.fieldOfView = Mathf.Clamp(p.Fov, 10f, 120f);
            c.aspect = aspect;
            bool sky = RenderSettings.skybox != null;
            c.clearFlags = sky ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.09f, 0.1f, 0.12f);
        }

        public static Texture2D Render(CamPose p, int w, int h)
        {
            w = Mathf.Clamp(w, 64, 1920);
            h = Mathf.Clamp(h, 64, 1080);
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) Object.DestroyImmediate(_rt);
                _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, hideFlags = HideFlags.HideAndDontSave };
                if (_tex != null) Object.DestroyImmediate(_tex);
                _tex = new Texture2D(w, h, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            }
            Place(p, (float)w / h);
            var c = Cam;
            var lamp = Lamp;
            lamp.enabled = p.Light >= 1;
            lamp.type = p.Light == 2 ? LightType.Point : LightType.Spot;
            lamp.range = p.Light == 2 ? 70f : 45f;
            lamp.intensity = p.Light == 2 ? 2.4f : 2.2f;
            lamp.shadows = p.Light == 2 ? LightShadows.None : LightShadows.Soft;
            var probe = RenderSettings.ambientProbe;
            bool fog = RenderSettings.fog;
            if (p.Light == 2)
            {
                var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
                sh.AddAmbientLight(new Color(0.75f, 0.75f, 0.78f));
                RenderSettings.ambientProbe = sh;
                RenderSettings.fog = false;
            }
            c.targetTexture = _rt;
            try { c.Render(); }
            finally
            {
                c.targetTexture = null;
                lamp.enabled = false;
                if (p.Light == 2) { RenderSettings.ambientProbe = probe; RenderSettings.fog = fog; }
            }
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            _tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            _tex.Apply(false);
            RenderTexture.active = prev;
            return _tex;
        }

        public static byte[] Jpeg(CamPose p, int w, int h, int quality) =>
            Render(p, w, h).EncodeToJPG(Mathf.Clamp(quality, 20, 95));

        /// <summary>Ray through a point of the view (x, y from the top-left corner, 0..1).</summary>
        public static Ray Ray(CamPose p, float x, float y, float aspect)
        {
            Place(p, aspect);
            return Cam.ViewportPointToRay(new Vector3(x, 1f - y, 0f));
        }

        public static void Dispose()
        {
            if (_cam != null) Object.DestroyImmediate(_cam.gameObject);
            if (_rt != null) Object.DestroyImmediate(_rt);
            if (_tex != null) Object.DestroyImmediate(_tex);
            _cam = null; _rt = null; _tex = null; _lamp = null;
        }
    }
}
