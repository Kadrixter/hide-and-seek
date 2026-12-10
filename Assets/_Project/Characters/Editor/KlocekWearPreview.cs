using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// Review boards of the wardrobe without building the game: every wearable on a Klocek 2.0 body from eight sides
    /// (3/4 front, front, side, 3/4 back, back, top, from below, a bent pose), one PNG per item, plus a text file with
    /// the triangle and renderer counts. Command line (no -nographics):
    ///   Unity.exe -batchmode -quit -projectPath . -executeMethod HideAndSeek.Characters.Editor.KlocekWearPreview.Run
    ///       -kwpout DIR [-kwpslot Head|Torso|Legs|Feet|all] [-kwpitems 1,2,5] [-kwpsize 512] [-kwpcolor RRGGBB] [-kwpoutfit h,t,l,f]
    ///       [-kwpfocus x,y,z,size] [-kwpmotion] [-kwpposes]
    /// -kwpoutfit renders one whole outfit (item numbers of the four slots) instead of single items.
    /// -kwpfocus frames a cube of that size round that point (root space, metres) instead of the whole item: close-ups.
    /// -kwpposes runs the real game character through run / crouch / jump / crawl and measures the cloth in the legs.
    /// -kwpmotion renders eight frames of a run and of the stop after it (hanging cloth simulated) instead of the stills.
    /// </summary>
    public static partial class KlocekWearPreview
    {
        static readonly Color32 SkinTone = new Color32(0xdd, 0xb0, 0x8c, 255);

        sealed class Rig
        {
            public GameObject Root;
            public Transform Pelvis, Torso, Head, ShoulderR, ElbowR, ShoulderL, ElbowL, HipR, KneeR, HipL, KneeL;
            public readonly List<(Transform t, Transform joint, int arm)> ArmParts = new List<(Transform, Transform, int)>();
            public readonly List<(KlocekWearFlapSim sim, Transform t)> Flaps = new List<(KlocekWearFlapSim, Transform)>();

            public Transform Joint(WearJoint j) => j switch
            {
                WearJoint.Body => Torso,
                WearJoint.Pelvis or WearJoint.Flap => Pelvis,
                WearJoint.Head => Head,
                WearJoint.UpperArmR => ShoulderR,
                WearJoint.LowerArmR => ElbowR,
                WearJoint.UpperArmL => ShoulderL,
                WearJoint.LowerArmL => ElbowL,
                WearJoint.UpperLegR => HipR,
                WearJoint.LowerLegR => KneeR,
                WearJoint.UpperLegL => HipL,
                _ => KneeL,
            };

            /// <summary>Arm parts are drawn shifted towards the torso (KlocekShape.ArmShift), whichever way the arm is turned.</summary>
            public void SyncArms()
            {
                foreach (var (t, joint, arm) in ArmParts)
                {
                    Vector3 shift = arm == 0 ? KlocekShape.ArmShift : new Vector3(-KlocekShape.ArmShift.x, KlocekShape.ArmShift.y, KlocekShape.ArmShift.z);
                    t.localPosition = Quaternion.Inverse(joint.rotation) * (Torso.rotation * shift);
                }
            }
        }

        static string Arg(string name, string fallback = null)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return fallback;
        }

        public static void Run()
        {
            bool ok = false;
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            try
            {
                string dir = Arg("-kwpout", Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Logs", "kwp"));
                Directory.CreateDirectory(dir);
                int size = int.Parse(Arg("-kwpsize", "512"), CultureInfo.InvariantCulture);
                string slotArg = Arg("-kwpslot", "all");
                string itemsArg = Arg("-kwpitems");
                string colorArg = Arg("-kwpcolor");
                string outfit = Arg("-kwpoutfit");
                focus = null;
                string focusArg = Arg("-kwpfocus");
                if (!string.IsNullOrEmpty(focusArg))
                {
                    var f = focusArg.Split(',');
                    float F(int i) => float.Parse(f[i].Trim(), CultureInfo.InvariantCulture);
                    if (f.Length >= 4) focus = new Bounds(new Vector3(F(0), F(1), F(2)), Vector3.one * F(3));
                }
                ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.50f, 0.52f, 0.56f);
                RenderSettings.fog = false;
                AddLight("Key", new Vector3(42f, 205f, 0f), 1.05f, new Color(1f, 0.97f, 0.92f), true);
                AddLight("Fill", new Vector3(18f, 110f, 0f), 0.35f, new Color(0.82f, 0.9f, 1f), false);
                AddLight("Rim", new Vector3(25f, 20f, 0f), 0.4f, Color.white, false);
                var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floorObject = floor;
                floor.transform.position = new Vector3(0f, -0.051f, 0f);
                floor.transform.localScale = new Vector3(8f, 0.1f, 8f);
                floor.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.62f, 0.66f, 0.72f) };
                var cam = new GameObject("Preview Camera").AddComponent<Camera>();
                cam.enabled = false;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.86f, 0.89f, 0.93f);
                cam.fieldOfView = 24f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 40f;
                cam.allowMSAA = true;
                cam.renderingPath = RenderingPath.Forward;

                var stats = new StringBuilder();
                if (!string.IsNullOrEmpty(outfit))
                {
                    var look = new byte[KlocekWear.SlotCount];
                    var parts = outfit.Split(',');
                    for (int s = 0; s < look.Length && s < parts.Length; s++) look[s] = byte.Parse(parts[s].Trim(), CultureInfo.InvariantCulture);
                    RenderBoard(cam, dir, "Outfit_" + outfit.Replace(',', '_'), look, null, size, WearSlot.Torso, true, stats);
                }
                else
                {
                    for (int s = 0; s < KlocekWear.SlotCount; s++)
                    {
                        var slot = (WearSlot)s;
                        if (slotArg != "all" && !string.Equals(slotArg, slot.ToString(), StringComparison.OrdinalIgnoreCase)) continue;
                        var want = new HashSet<int>();
                        if (!string.IsNullOrEmpty(itemsArg))
                            foreach (var p in itemsArg.Split(',')) if (int.TryParse(p.Trim(), out int v)) want.Add(v);
                        for (int item = 1; item <= KlocekWear.ItemCount(slot); item++)
                        {
                            if (want.Count > 0 && !want.Contains(item)) continue;
                            var look = new byte[KlocekWear.SlotCount];
                            look[s] = (byte)item;
                            Color32? color = null;
                            if (!string.IsNullOrEmpty(colorArg) && ColorUtility.TryParseHtmlString("#" + colorArg, out var cc)) color = cc;
                            string name = $"{slot}_{item:00}_{Safe(KlocekWear.ItemName(slot, item))}";
                            try
                            {
                                if (Array.IndexOf(Environment.GetCommandLineArgs(), "-kwpposes") >= 0) RenderPoses(cam, dir, name, slot, item, size, stats);
                                else if (Array.IndexOf(Environment.GetCommandLineArgs(), "-kwpmotion") >= 0) RenderMotion(cam, dir, name, look, color, size, stats);
                                else RenderBoard(cam, dir, name, look, color, size, slot, false, stats);
                            }
                            catch (Exception e) { Debug.LogException(e); stats.AppendLine($"{name}: EXCEPTION {e.Message}"); }
                        }
                    }
                }
                File.WriteAllText(Path.Combine(dir, "stats.txt"), stats.ToString());
                Debug.Log("[KWP]\n" + stats);
                ok = true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation = prevAsync;
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static string Safe(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.Normalize(NormalizationForm.FormD))
            {
                if (c == 'ł') sb.Append('l');
                else if (c == 'Ł') sb.Append('L');
                else if (char.IsLetterOrDigit(c) && c < 128) sb.Append(c);
                else if (c == ' ' || c == '-') sb.Append('_');
            }
            return sb.ToString();
        }

        static void AddLight(string name, Vector3 euler, float intensity, Color color, bool shadows)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.type = LightType.Directional;
            l.transform.rotation = Quaternion.Euler(euler);
            l.intensity = intensity;
            l.color = color;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.shadowStrength = 0.55f;
            l.shadowBias = 0.02f;
            l.shadowNormalBias = 0.2f;
        }

        // ------------------------------------------------------------------ the body

        static Transform Child(string name, Transform parent, Vector3 local)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        static Transform Part(string name, Transform parent, Mesh mesh, Material mat)
        {
            var t = Child(name, parent, Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
            return t;
        }

        static Rig BuildRig(byte[] look, Color32? color, out int tris, out int renderers, out Material wearMat, out Texture2D atlas)
        {
            var rig = new Rig { Root = new GameObject("Klocek") };
            var root = rig.Root.transform;
            rig.Pelvis = Child("Pelvis", root, BlockyCharacter.PelvisRest);
            rig.Torso = Child("Torso", rig.Pelvis, Vector3.zero);
            rig.Head = Child("Head", rig.Torso, BlockyCharacter.NeckRest);
            rig.ShoulderR = Child("ShoulderR", rig.Torso, BlockyCharacter.ShoulderRightRest);
            rig.ElbowR = Child("ElbowR", rig.ShoulderR, BlockyCharacter.ElbowRest);
            rig.ShoulderL = Child("ShoulderL", rig.Torso, BlockyCharacter.ShoulderLeftRest);
            rig.ElbowL = Child("ElbowL", rig.ShoulderL, BlockyCharacter.ElbowRest);
            rig.HipR = Child("HipR", rig.Pelvis, BlockyCharacter.HipRightRest);
            rig.KneeR = Child("KneeR", rig.HipR, BlockyCharacter.KneeRest);
            rig.HipL = Child("HipL", rig.Pelvis, BlockyCharacter.HipLeftRest);
            rig.KneeL = Child("KneeL", rig.HipL, BlockyCharacter.KneeRest);

            Material body = KlocekPalette.MaterialFor(null, 0);
            Part("B_Torso", rig.Torso, KlocekMeshes.Get(KlocekMeshes.Part.Torso), body);
            Part("B_Pelvis", rig.Pelvis, KlocekMeshes.Get(KlocekMeshes.Part.Pelvis), body);
            Part("B_Head", rig.Head, KlocekMeshes.Get(KlocekMeshes.Part.Head), body);
            rig.ArmParts.Add((Part("B_UpperArmR", rig.ShoulderR, KlocekMeshes.Get(KlocekMeshes.Part.UpperArm), body), rig.ShoulderR, 0));
            rig.ArmParts.Add((Part("B_LowerArmR", rig.ElbowR, KlocekMeshes.Get(KlocekMeshes.Part.LowerArm), body), rig.ElbowR, 0));
            rig.ArmParts.Add((Part("B_UpperArmL", rig.ShoulderL, KlocekMeshes.Get(KlocekMeshes.Part.UpperArm), body), rig.ShoulderL, 1));
            rig.ArmParts.Add((Part("B_LowerArmL", rig.ElbowL, KlocekMeshes.Get(KlocekMeshes.Part.LowerArm), body), rig.ElbowL, 1));
            Part("B_UpperLegR", rig.HipR, KlocekMeshes.Get(KlocekMeshes.Part.UpperLegR), body);
            Part("B_LowerLegR", rig.KneeR, KlocekMeshes.Get(KlocekMeshes.Part.LowerLegR), body);
            Part("B_UpperLegL", rig.HipL, KlocekMeshes.Get(KlocekMeshes.Part.UpperLegL), body);
            Part("B_LowerLegL", rig.KneeL, KlocekMeshes.Get(KlocekMeshes.Part.LowerLegL), body);

            atlas = new Texture2D(KlocekWear.AtlasWidth, KlocekWear.AtlasHeight, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            var mains = new Color32[KlocekWear.SlotCount];
            for (int s = 0; s < mains.Length; s++) mains[s] = color ?? KlocekWear.DefaultColor((WearSlot)s, look[s]);
            var px = new Color32[KlocekWear.AtlasWidth * KlocekWear.AtlasHeight];
            KlocekWear.FillAtlas(px, mains, SkinTone);
            atlas.SetPixels32(px);
            atlas.Apply(false, false);
            wearMat = KlocekWear.NewMaterial(atlas, "PreviewWear");

            tris = 0;
            renderers = 0;
            for (int s = 0; s < KlocekWear.SlotCount; s++)
            {
                var meshes = KlocekWearCatalog.Meshes((WearSlot)s, look[s]);
                if (meshes == null) continue;
                for (int j = 0; j < meshes.Length; j++)
                {
                    if (meshes[j] == null) continue;
                    var joint = rig.Joint((WearJoint)j);
                    var t = Part("W_" + (WearSlot)s + "_" + (WearJoint)j, joint, meshes[j], wearMat);
                    if (s == (int)WearSlot.Legs && j == (int)WearJoint.Body) t.localScale = KlocekWearCatalog.BodyFit(look[(int)WearSlot.Torso]);
                    int arm = (WearJoint)j is WearJoint.UpperArmR or WearJoint.LowerArmR ? 0 : (WearJoint)j is WearJoint.UpperArmL or WearJoint.LowerArmL ? 1 : -1;
                    if (arm >= 0) rig.ArmParts.Add((t, joint, arm));
                    var flap = j == (int)WearJoint.Flap ? KlocekWearCatalog.FlapOf((WearSlot)s, look[s]) : null;
                    if (flap.HasValue)
                    {
                        var sim = new KlocekWearFlapSim(flap.Value, meshes[j]);
                        t.GetComponent<MeshFilter>().sharedMesh = sim.Mesh;
                        rig.Flaps.Add((sim, t));
                    }
                    tris += meshes[j].triangles.Length / 3;
                    renderers++;
                }
            }
            rig.SyncArms();
            return rig;
        }

        static void Pose(Rig rig, WearSlot slot, bool bent)
        {
            rig.Head.localRotation = rig.ShoulderR.localRotation = rig.ShoulderL.localRotation = rig.ElbowR.localRotation = rig.ElbowL.localRotation = Quaternion.identity;
            rig.HipR.localRotation = rig.HipL.localRotation = rig.KneeR.localRotation = rig.KneeL.localRotation = rig.Torso.localRotation = Quaternion.identity;
            rig.Pelvis.localPosition = BlockyCharacter.PelvisRest;
            if (bent)
            {
                // A running stride with the head turned and tipped: sleeves, knees and hat rims in motion.
                rig.Head.localRotation = Quaternion.Euler(22f, 32f, 8f);
                rig.Torso.localRotation = Quaternion.Euler(6f, -8f, 0f);
                rig.ShoulderR.localRotation = Quaternion.Euler(-55f, 0f, 12f);
                rig.ElbowR.localRotation = Quaternion.Euler(-70f, 0f, 0f);
                rig.ShoulderL.localRotation = Quaternion.Euler(40f, 0f, -70f);
                rig.ElbowL.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                rig.HipR.localRotation = Quaternion.Euler(-50f, 0f, 0f);
                rig.KneeR.localRotation = Quaternion.Euler(75f, 0f, 0f);
                rig.HipL.localRotation = Quaternion.Euler(28f, 0f, 0f);
                rig.KneeL.localRotation = Quaternion.Euler(30f, 0f, 0f);
                rig.Pelvis.localPosition = BlockyCharacter.PelvisRest + new Vector3(0f, 0.06f, 0f);
            }
            rig.SyncArms();
            // Hanging cloth as it comes to rest in this pose.
            foreach (var (sim, t) in rig.Flaps) sim.Simulate(t, rig.HipR, rig.KneeR, rig.HipL, rig.KneeL, 0.02f, true);
        }

        // ------------------------------------------------------------------ rendering

        static GameObject floorObject;
        static Bounds? focus;

        static void RenderBoard(Camera cam, string dir, string name, byte[] look, Color32? color, int size, WearSlot slot, bool whole, StringBuilder stats)
        {
            var rig = BuildRig(look, color, out int tris, out int renderers, out Material wearMat, out Texture2D atlas);
            // Frame: the worn item's bounds with a margin (the whole body for an outfit).
            var b = new Bounds(new Vector3(0f, 0.9f, 0f), new Vector3(0.9f, 1.9f, 0.6f));
            if (!whole)
            {
                bool any = false;
                foreach (var r in rig.Root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!r.name.StartsWith("W_")) continue;
                    var rb = r.bounds;
                    // Hanging cloth: its bounds at rest, not the room its mesh keeps for swinging.
                    foreach (var (sim, t) in rig.Flaps)
                        if (t == r.transform) rb = new Bounds(t.TransformPoint(sim.RestBounds.center), sim.RestBounds.size);
                    if (!any) { b = rb; any = true; }
                    else b.Encapsulate(rb);
                }
                Vector3 min = slot == WearSlot.Head ? new Vector3(0.6f, 0.62f, 0.6f) : slot == WearSlot.Feet ? new Vector3(0.5f, 0.3f, 0.5f) : new Vector3(0.7f, 0.6f, 0.5f);
                b.size = Vector3.Max(b.size, min);
                if (slot == WearSlot.Head) b.Encapsulate(new Bounds(new Vector3(0f, 1.57f, 0f), new Vector3(0.46f, 0.46f, 0.42f)));
            }
            if (focus.HasValue) b = focus.Value;
            float radius = b.extents.magnitude * 1.02f;
            float dist = radius / Mathf.Sin(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);

            // (yaw seen from: 0 = from the front (+Z), 90 = from the character's right (+X)), pitch (camera above), bent pose
            var views = new (float yaw, float pitch, bool bent)[]
            {
                (-32f, 12f, false), (0f, 2f, false), (90f, 2f, false), (148f, 12f, false),
                (180f, 2f, false), (-20f, 72f, false), (-28f, -38f, false), (-36f, 10f, true),
            };
            int cols = 4, rows = 2;
            var board = new Texture2D(size * cols, size * rows, TextureFormat.RGB24, false);
            for (int v = 0; v < views.Length; v++)
            {
                Pose(rig, slot, views[v].bent);
                Vector3 centre = b.center;
                if (views[v].bent && slot == WearSlot.Head) centre += new Vector3(0f, -0.02f, 0.06f);
                float ya = views[v].yaw * Mathf.Deg2Rad, pa = views[v].pitch * Mathf.Deg2Rad;
                Vector3 dirTo = new Vector3(Mathf.Sin(ya) * Mathf.Cos(pa), Mathf.Sin(pa), Mathf.Cos(ya) * Mathf.Cos(pa));
                cam.transform.position = centre + dirTo * dist;
                Vector3 hor = new Vector3(Mathf.Sin(ya), 0f, Mathf.Cos(ya));
                cam.transform.rotation = Quaternion.LookRotation(-dirTo, Mathf.Abs(views[v].pitch) > 60f ? -hor * Mathf.Sign(views[v].pitch) : Vector3.up);
                if (floorObject != null) floorObject.SetActive(cam.transform.position.y > 0.05f); // seen from below: no floor in the way
                var tex = Render(cam, size, size);
                board.SetPixels((v % cols) * size, (rows - 1 - v / cols) * size, size, size, tex.GetPixels());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            board.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), board.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(board);
            stats.AppendLine($"{name}: {tris} tris, {renderers} renderers");
            foreach (var (sim, _) in rig.Flaps) UnityEngine.Object.DestroyImmediate(sim.Mesh);
            UnityEngine.Object.DestroyImmediate(rig.Root);
            UnityEngine.Object.DestroyImmediate(wearMat);
            UnityEngine.Object.DestroyImmediate(atlas);
        }

        static Texture2D Render(Camera cam, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 8);
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tex;
        }
    }
}
