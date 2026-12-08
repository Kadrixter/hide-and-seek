using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// Test of the Klocek 2.0 wardrobe poses and idle fidgets: a Klocek in a down jacket, ski trousers and clown shoes
    /// with see-through dummies of the biggest headwear (0.36 m cylinder hat up to 2.35 m, headphones, night-vision
    /// goggles) goes through every wardrobe tab (gesture, 10 s held pose, two quick repeated gestures, tab switches),
    /// then plays every fidget with and without a hat. Sheets of frames (full body from the front / side / 3/4 / above
    /// + the tab's close-up) per pose and per fidget, and a report with the clearances (<see cref="WardProbe"/>), the
    /// continuity and how still the held pose is. Command line (no -nographics):
    ///   Unity.exe -batchmode -projectPath . -executeMethod HideAndSeek.Characters.Editor.CharacterBuildMenu.RecordWardrobe
    /// Output: HNS_REC_OUT or Logs/wardrobe_anim (report.txt, pose_*.png, fidgets_*.png).
    /// </summary>
    public static partial class CharacterBuildMenu
    {
        const int WTile = 300, WTileH = 340;
        static readonly StringBuilder wardReport = new StringBuilder();
        static bool wardAllOk;

        public static void RecordWardrobe()
        {
            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            try
            {
                recOut = Environment.GetEnvironmentVariable("HNS_REC_OUT");
                if (string.IsNullOrEmpty(recOut)) recOut = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "Logs", "wardrobe_anim");
                Directory.CreateDirectory(recOut);
                ShaderUtil.allowAsyncCompilation = false;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                BuildStudio(false);
                recCam = new GameObject("Rec Camera").AddComponent<Camera>();
                ConfigureCamera(recCam);
                recCam.enabled = false;
                wardReport.Clear();
                wardAllOk = true;
                RunWardrobePoses();
                RunFidgets();
                File.WriteAllText(Path.Combine(recOut, "report.txt"), wardReport.ToString());
                Debug.Log("[WardRec] " + (wardAllOk ? "PASS" : "FAIL") + "\n" + wardReport);
            }
            catch (Exception e) { Debug.LogException(e); wardAllOk = false; }
            finally { ShaderUtil.allowAsyncCompilation = prevAsync; }
            if (Application.isBatchMode) EditorApplication.Exit(wardAllOk ? 0 : 2);
        }

        // ------------------------------------------------------------------ the dressed character

        static BlockyCharacter SpawnKlocek(out BlockyCharacterAnimator anim, out KlocekDresser dresser, out GameObject dummies)
        {
            var ch = SpawnAt(0, Vector3.zero, 0f, out _, out anim);
            CharacterModels.Apply(ch, CharacterModels.Klocek);
            dresser = KlocekDresser.For(ch);
            typeof(KlocekDresser).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(dresser, null);
            var look = new KlocekLook();
            look.SetItem(WearSlot.Torso, 13); // down jacket
            look.SetItem(WearSlot.Legs, 11);  // ski trousers
            look.SetItem(WearSlot.Feet, 11);  // ski boots (the clown shoes, 0.50 m long, are bigger than the 0.32 m checked)
            dresser.SetLook(look);
            dummies = HatDummies(ch.Head);
            return ch;
        }

        /// <summary>See-through boxes / cylinder of the largest headwear on the head joint (the neck at 1.35 m).</summary>
        static GameObject HatDummies(Transform head)
        {
            var mat = new Material(Shader.Find("Standard")) { color = new Color(1f, 0.85f, 0.1f, 0.35f) };
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            var root = new GameObject("HatDummies");
            root.transform.SetParent(head, false);
            void Part(PrimitiveType t, Vector3 c, Vector3 s)
            {
                var go = GameObject.CreatePrimitive(t);
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = c;
                go.transform.localScale = s;
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Part(PrimitiveType.Cylinder, new Vector3(0f, (1.62f + 2.35f) * 0.5f - 1.35f, 0f), new Vector3(0.72f, (2.35f - 1.62f) * 0.5f, 0.72f));
            Part(PrimitiveType.Cube, new Vector3(0.29f, 0.205f, 0f), new Vector3(0.08f, 0.25f, 0.16f));
            Part(PrimitiveType.Cube, new Vector3(-0.29f, 0.205f, 0f), new Vector3(0.08f, 0.25f, 0.16f));
            Part(PrimitiveType.Cube, new Vector3(0f, 0.24f, 0.30f), new Vector3(0.30f, 0.18f, 0.20f));
            return root;
        }

        static MethodInfo dresserLate;

        static void WardTick(BlockyCharacter ch, BlockyCharacterAnimator anim, KlocekDresser dresser)
        {
            anim.Tick(RecDt);
            ch.GetComponent<KlocekSkin>()?.SyncNow();
            dresserLate ??= typeof(KlocekDresser).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            dresserLate?.Invoke(dresser, null);
        }

        // ------------------------------------------------------------------ sheets

        static readonly (float yaw, float dist, float height, float look)[] FullViews =
            { (0f, 3.6f, 0.25f, 0.98f), (90f, 3.6f, 0.25f, 0.98f), (35f, 3.6f, 0.25f, 0.98f) };

        /// <summary>Close-up like the wardrobe camera of the tab: focus height, distance, lift.</summary>
        static (float y, float dist, float lift) TabFraming(WardrobeFocus f) => f switch
        {
            WardrobeFocus.Face => (1.56f, 1.05f, 0.03f),
            WardrobeFocus.Head => (1.68f, 1.45f, 0.2f),
            WardrobeFocus.Legs => (0.5f, 1.75f, 0.35f),
            WardrobeFocus.Feet => (0.14f, 1.3f, 0.5f),
            _ => (1.05f, 2.0f, 0.2f),
        };

        /// <summary>One column: front, side, 3/4, from above, the tab's close-up (when <paramref name="f"/> is not None).</summary>
        static void ShotColumn(Texture2D sheet, int col, int rows, WardrobeFocus f)
        {
            for (int r = 0; r < rows; r++)
            {
                if (r < 3) Orbit(new Vector3(0f, FullViews[r].look, 0f), FullViews[r].yaw, FullViews[r].dist, FullViews[r].height, 34f);
                else if (r == 3) LookFrom(recCam, new Vector3(0.9f, 3.4f, 1.6f), new Vector3(0f, 0.9f, 0f), 40f);
                else
                {
                    var (y, dist, lift) = TabFraming(f);
                    LookFrom(recCam, new Vector3(0f, y + lift, dist * 1.25f), new Vector3(0f, y, 0f), 45f);
                }
                var tile = Render(recCam, WTile, WTileH);
                sheet.SetPixels(col * WTile, (rows - 1 - r) * WTileH, WTile, WTileH, tile.GetPixels());
                UnityEngine.Object.DestroyImmediate(tile);
            }
        }

        static void SaveSheet(Texture2D sheet, string name)
        {
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(recOut, name + ".png"), sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
        }

        // ------------------------------------------------------------------ wardrobe poses

        static void RunWardrobePoses()
        {
            var ch = SpawnKlocek(out var anim, out var dresser, out _);
            var acts = ch.Actions;
            for (int i = 0; i < 60; i++) WardTick(ch, anim, dresser);
            wardReport.Append("=== Szafa: pozy (atrapy czapki/sluchawek/gogli, kurtka puchowa, spodnie narciarskie, buty narciarskie; liczby: but 0,24x0,13x0,32)\n");
            for (int k = 0; k < 6; k++)
            {
                var f = (WardrobeFocus)k;
                var pr = new WardProbe();
                acts.WardrobePose = f;
                float len = BlockyCharacterActions.WardrobeGestureLength(f);
                var shots = new List<float>();
                for (int i = 0; i <= 5; i++) shots.Add(len * i / 5f);
                shots.Add(len + 1.2f);
                shots.Add(len + 1.2f + 10f);
                var sheet = new Texture2D(shots.Count * WTile, 5 * WTileH, TextureFormat.RGBA32, false);
                float t = 0f, stillFrom = len + 1.2f, stillTo = stillFrom + 10f;
                var lo = new List<Vector3>(); var hi = new List<Vector3>();
                int shot = 0;
                float end = stillTo + 3.5f;
                bool re1 = false, re2 = false;
                while (t < end)
                {
                    if (!re1 && t >= stillTo + 0.2f) { re1 = true; acts.WardrobeGesture(); }
                    if (!re2 && t >= stillTo + 0.55f) { re2 = true; acts.WardrobeGesture(); }
                    WardTick(ch, anim, dresser);
                    t += RecDt;
                    ProbeFrame(ch, true, pr, $"{f} t={t:0.00}", acts.WardrobeWeight > 0.5f); // feet: once the wardrobe pose leads (before: the animator idle)
                    if (t >= stillFrom && t <= stillTo)
                        for (int i = 0; i < TrackedNow.Count; i++)
                        {
                            if (lo.Count <= i) { lo.Add(TrackedNow[i]); hi.Add(TrackedNow[i]); }
                            lo[i] = Vector3.Min(lo[i], TrackedNow[i]);
                            hi[i] = Vector3.Max(hi[i], TrackedNow[i]);
                        }
                    if (shot < shots.Count && t >= shots[shot]) ShotColumn(sheet, shot++, 5, f);
                }
                SaveSheet(sheet, $"pose_{k}_{f}");
                float still = 0f; int which = -1;
                for (int i = 0; i < lo.Count; i++) { float s = (hi[i] - lo[i]).magnitude; if (s > still) { still = s; which = i; } }
                bool ok = pr.Pass(out string rep);
                wardAllOk &= ok;
                wardReport.Append($"-- {f}: gest {len:0.0} s, {(ok ? "PASS" : "FAIL")}\n{rep}");
                wardReport.Append($"    bezruch 10 s po gescie: max rozrzut punktu {still * 100f:0.0} cm (pkt {which}: 0-3 dlonie/lokcie, 4-5 buty, 6 czubek czapki, 7 gogle)\n");
                pr.ResetTrack();
            }
            // Quick tab switches back and forth (no snapping).
            var sw = new WardProbe();
            WardrobeFocus[] seq = { WardrobeFocus.Head, WardrobeFocus.Torso, WardrobeFocus.Head, WardrobeFocus.Legs, WardrobeFocus.Feet, WardrobeFocus.Legs, WardrobeFocus.Browse };
            float[] hold = { 0.3f, 0.25f, 1.0f, 0.4f, 0.3f, 2.5f, 2f };
            for (int i = 0; i < seq.Length; i++)
            {
                acts.WardrobePose = seq[i];
                for (float t = 0f; t < hold[i]; t += RecDt)
                {
                    WardTick(ch, anim, dresser);
                    ProbeFrame(ch, true, sw, $"przelaczanie {seq[i]} t={t:0.00}");
                }
            }
            acts.WardrobePose = WardrobeFocus.None;
            for (float t = 0f; t < 2f; t += RecDt) { WardTick(ch, anim, dresser); ProbeFrame(ch, true, sw, $"wyjscie t={t:0.00}", acts.WardrobeWeight > 0.5f); }
            bool sok = sw.Pass(out string srep);
            wardAllOk &= sok;
            wardReport.Append($"-- szybkie przelaczanie zakladek: {(sok ? "PASS" : "FAIL")}\n{srep}");
            wardReport.Append($"    gestow: {acts.WardrobeGestures}\n");
            Kill(ch);
        }
    }
}
