using System;
using System.Collections.Generic;
using HideAndSeek.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Renders the wardrobe tile thumbnails: one wearable alone (the catalog meshes laid out at rest, as on the
    /// body), in a given colour, lit by its own key / fill / rim lights, into a small RenderTexture per tile. A
    /// single disabled camera far below the world renders on request only (Render), on layer 31 that nothing else
    /// draws; the stage with the model and the lights is active only for the duration of a render.
    /// </summary>
    public sealed class WardrobeThumbs : IDisposable
    {
        public const int Layer = 31;
        public const int Size = 256;
        /// <summary>Yaw of a tile at rest: a slight 3/4 view (the front turned a little to the viewer's right).</summary>
        public const float BaseYaw = -22f;
        const float Fov = 22f, Pitch = 13f, Margin = 1.04f;

        static readonly Vector3 Place = new Vector3(0f, -3000f, 0f);

        readonly GameObject _root, _stage;
        readonly Transform _pivot;
        readonly Camera _cam;
        readonly MeshFilter[] _filters = new MeshFilter[(int)WearJoint.Count];
        readonly MeshRenderer[] _renderers = new MeshRenderer[(int)WearJoint.Count];
        readonly Material _mat;
        readonly Texture2D _atlas;
        readonly Color32[] _px = new Color32[KlocekWear.AtlasWidth * KlocekWear.AtlasHeight];
        readonly Color32[] _mains = new Color32[KlocekWear.SlotCount];
        readonly Dictionary<int, (Vector3 center, float dist)> _frames = new Dictionary<int, (Vector3, float)>();
        string _atlasKey;

        /// <summary>Thumbnails rendered so far (tests: nothing renders while no tile changes).</summary>
        public int Renders { get; private set; }

        public WardrobeThumbs(Transform parent)
        {
            _root = new GameObject("WardrobeThumbs");
            _root.transform.SetParent(parent, false);
            _root.transform.position = Place;
            _root.layer = Layer;

            var camGo = new GameObject("ThumbCamera");
            camGo.layer = Layer;
            camGo.transform.SetParent(_root.transform, false);
            _cam = camGo.AddComponent<Camera>();
            _cam.enabled = false;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.cullingMask = 1 << Layer;
            _cam.fieldOfView = Fov;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 30f;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;
            _cam.useOcclusionCulling = false;
            _cam.renderingPath = RenderingPath.Forward;

            _stage = new GameObject("ThumbStage");
            _stage.layer = Layer;
            _stage.transform.SetParent(_root.transform, false);
            _stage.SetActive(false);
            _pivot = new GameObject("Pivot").transform;
            _pivot.gameObject.layer = Layer;
            _pivot.SetParent(_stage.transform, false);

            _atlas = new Texture2D(KlocekWear.AtlasWidth, KlocekWear.AtlasHeight, TextureFormat.RGBA32, false)
            {
                name = "ThumbAtlas", hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            _mat = new Material(KlocekPalette.MaterialFor(null, 0)) { name = "ThumbWear", hideFlags = HideFlags.DontSave, mainTexture = _atlas };
            if (_mat.HasProperty("_Glossiness")) _mat.SetFloat("_Glossiness", 0.25f);

            for (int j = 0; j < _filters.Length; j++)
            {
                var go = new GameObject("Part_" + (WearJoint)j);
                go.layer = Layer;
                go.transform.SetParent(_pivot, false);
                _filters[j] = go.AddComponent<MeshFilter>();
                var r = _renderers[j] = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = _mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            AddLight("Key", new Vector3(38f, 160f, 0f), 1.15f, new Color(1f, 0.96f, 0.9f));
            AddLight("Fill", new Vector3(12f, 230f, 0f), 0.45f, new Color(0.8f, 0.88f, 1f));
            AddLight("Rim", new Vector3(20f, 20f, 0f), 0.55f, new Color(1f, 1f, 1f));
        }

        void AddLight(string name, Vector3 euler, float intensity, Color color)
        {
            var go = new GameObject(name + "Light");
            go.layer = Layer;
            go.transform.SetParent(_stage.transform, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << Layer;
            l.renderMode = LightRenderMode.ForcePixel;
        }

        public RenderTexture NewTarget(string name)
        {
            var rt = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32)
            {
                name = name, antiAliasing = 4, hideFlags = HideFlags.DontSave, useMipMap = false, autoGenerateMips = false,
            };
            rt.Create();
            return rt;
        }

        /// <summary>
        /// Centre of an item at rest (root space) and the camera distance that keeps it whole in the frame at every
        /// hover state (yaw BaseYaw .. BaseYaw + 35, scale up to 1.12): the bounds corners are checked in camera space.
        /// </summary>
        (Vector3 center, float dist) Frame(WearSlot slot, int item, Mesh[] meshes)
        {
            int key = (int)slot * 64 + item;
            if (_frames.TryGetValue(key, out var f)) return f;
            bool any = false;
            var b = new Bounds();
            for (int j = 0; j < meshes.Length; j++)
            {
                if (meshes[j] == null) continue;
                var mb = meshes[j].bounds;
                mb.center += KlocekWearBuilder.Origin((WearJoint)j);
                if (!any) { b = mb; any = true; }
                else b.Encapsulate(mb);
            }
            float tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), dist = 0.2f;
            Quaternion toCam = Quaternion.Inverse(Quaternion.LookRotation(-ViewDir, Vector3.up));
            for (int k = 0; k <= 7; k++)
            {
                Quaternion yaw = Quaternion.Euler(0f, BaseYaw + WardrobeEditor.HoverYaw * k / 7f, 0f);
                for (int c = 0; c < 8; c++)
                {
                    Vector3 e = b.extents;
                    Vector3 p = new Vector3((c & 1) == 0 ? -e.x : e.x, (c & 2) == 0 ? -e.y : e.y, (c & 4) == 0 ? -e.z : e.z);
                    Vector3 v = toCam * (yaw * (p * WardrobeEditor.HoverScale));
                    dist = Mathf.Max(dist, Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y)) * Margin / tan - v.z);
                }
            }
            f = (b.center, dist);
            _frames[key] = f;
            return f;
        }

        /// <summary>From the model towards the camera: in front (+Z) and a little above.</summary>
        static Vector3 ViewDir => new Vector3(0f, Mathf.Sin(Pitch * Mathf.Deg2Rad), Mathf.Cos(Pitch * Mathf.Deg2Rad));

        /// <summary>
        /// Draws item <paramref name="item"/> of <paramref name="slot"/> into <paramref name="rt"/>: main colour
        /// <paramref name="color"/>, skin tone <paramref name="skin"/> (bare legs, toes), scaled by
        /// <paramref name="scale"/> and turned <paramref name="yaw"/> degrees to the viewer's left of the rest view.
        /// </summary>
        public void Render(RenderTexture rt, WearSlot slot, int item, Color32 color, Color32 skin, float scale, float yaw)
        {
            var meshes = KlocekWearCatalog.Meshes(slot, item);
            if (rt == null || meshes == null) return;
            var (center, dist) = Frame(slot, item, meshes);

            for (int s = 0; s < _mains.Length; s++) _mains[s] = color;
            string key = ColorUtility.ToHtmlStringRGB(color) + ColorUtility.ToHtmlStringRGB(skin);
            if (key != _atlasKey)
            {
                _atlasKey = key;
                KlocekWear.FillAtlas(_px, _mains, skin);
                _atlas.SetPixels32(_px);
                _atlas.Apply(false, false);
            }

            for (int j = 0; j < _filters.Length; j++)
            {
                var m = j < meshes.Length ? meshes[j] : null;
                _filters[j].sharedMesh = m;
                _renderers[j].enabled = m != null;
                _filters[j].transform.localPosition = KlocekWearBuilder.Origin((WearJoint)j) - center;
            }
            // Positive yaw turns the front (+Z, facing the camera) towards +X = the viewer's left.
            _pivot.localRotation = Quaternion.Euler(0f, BaseYaw + yaw, 0f);
            _pivot.localScale = Vector3.one * scale;

            Vector3 dir = ViewDir;
            _cam.transform.localPosition = dir * dist;
            _cam.transform.localRotation = Quaternion.LookRotation(-dir, Vector3.up);

            _stage.SetActive(true);
            _cam.targetTexture = rt;
            _cam.Render();
            _cam.targetTexture = null;
            _stage.SetActive(false);
            Renders++;
        }

        public void Dispose()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root);
            if (_mat != null) UnityEngine.Object.Destroy(_mat);
            if (_atlas != null) UnityEngine.Object.Destroy(_atlas);
        }
    }
}
