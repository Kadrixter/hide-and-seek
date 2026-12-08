using System.Collections;
using System.Collections.Generic;
using HideAndSeek.Characters;
using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Klocek 2.0 player model (switchmodel 4). Log lines start with [KlocekTest].
    ///  -testklocek dir (host, alone): a lit studio far above the lobby with local bodies - the blocky character,
    ///      Klocek 2.0 and the low poly human side by side (front / side / back / top), Klocek 2.0 in every library skin
    ///      (+ a skin file given with -tkskin file.png, + the default palette, + the photo-face nick), in motion (walk,
    ///      run, crouch, crawl, sit, knife, glock, chainsaw, emotes, shoulder lamp) and with cut-off limbs; the model
    ///      is measured from its meshes on the rig. The arms and hands get their own part next to the blocky character
    ///      in the same poses (NetSession.KlocekArmTests.cs, NetSession.KlocekHandTests.cs). Then the host's own body
    ///      (NetSession.KlocekPoseTests.cs).
    ///      -tkquit closes the game at the end.
    /// </summary>
    public partial class NetSession
    {
        private static readonly Vector3 KlocekStage = new Vector3(0f, 500f, 0f);
        private readonly List<GameObject> _tkBodies = new List<GameObject>();

        private IEnumerator KlocekTest()
        {
            yield return WaitLobby();
            string dir = ArgOr("-testklocek", "");
            yield return new WaitForSeconds(1.5f);

            // ---------------------------------------------------------------- studio
            bool fog = RenderSettings.fog;
            var ambMode = RenderSettings.ambientMode;
            Color amb = RenderSettings.ambientLight;
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.46f, 0.47f, 0.5f);
            var studio = new GameObject("KlocekStudio");
            studio.transform.position = KlocekStage;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(studio.transform, false);
            floor.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(60f, 1f, 60f);
            floor.GetComponent<Renderer>().material.color = new Color(0.55f, 0.57f, 0.6f);
            var key = new GameObject("Key").AddComponent<Light>();
            key.transform.SetParent(studio.transform, false);
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(40f, 28f, 0f);
            key.intensity = 1.05f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.6f;

            // ---------------------------------------------------------------- measurements (rest pose, no animation)
            var rest = TkBody(new Vector3(0f, 0f, 12f), 0f, 0, CharacterModels.Klocek, "Pomiar");
            rest.GetComponent<BlockyCharacterAnimator>().enabled = false;
            rest.Actions.enabled = false;
            yield return null;
            yield return null;
            TkMeasure(rest);
            TkClear();

            // ---------------------------------------------------------------- old blocky / Klocek 2.0 / low poly human
            var trio = new[]
            {
                TkBody(new Vector3(-1.25f, 0f, 0f), 180f, 1, CharacterModels.Blocky, "Stary"),
                TkBody(new Vector3(0f, 0f, 0f), 180f, 1, CharacterModels.Klocek, "Nowy"),
                TkBody(new Vector3(1.25f, 0f, 0f), 180f, 1, 1, "Dres"),
            };
            yield return new WaitForSeconds(1.2f);
            Vector3 mid = KlocekStage + Vector3.up * 0.92f;
            string[] views = { "front", "side", "back" };
            float[] yaws = { 180f, 90f, 0f };
            for (int v = 0; v < views.Length; v++)
            {
                foreach (var c in trio) c.transform.parent.rotation = Quaternion.Euler(0f, yaws[v], 0f);
                yield return new WaitForSeconds(0.5f);
                TkShot(dir, "cmp_" + views[v], mid + new Vector3(0f, 0.1f, -6.2f), mid, 26f);
            }
            foreach (var c in trio) c.transform.parent.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return new WaitForSeconds(0.4f);
            TkShot(dir, "cmp_top", KlocekStage + new Vector3(0f, 6.5f, -0.01f), KlocekStage + Vector3.up * 0.9f, 26f, true);
            TkShot(dir, "cmp_34", mid + new Vector3(-2.6f, 0.75f, -4.4f), mid, 30f);
            TkClear();

            // ---------------------------------------------------------------- skins (palettes)
            int n = Mathf.Max(1, SkinLibrary.Count);
            var row = new List<BlockyCharacter>();
            for (int i = 0; i < n; i++) row.Add(TkBody(new Vector3(3.2f - i * 0.95f, 0f, 0f), 180f, i, CharacterModels.Klocek, "Skin" + i));
            string skinFile = ArgOr("-tkskin", "");
            if (!string.IsNullOrEmpty(skinFile) && System.IO.File.Exists(skinFile))
            {
                var raw = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                raw.LoadImage(System.IO.File.ReadAllBytes(skinFile));
                var tex = CustomSkins.Prepare(raw, "tk_file");
                var c = TkBody(new Vector3(3.2f - n * 0.95f, 0f, 0f), 180f, 0, CharacterModels.Klocek, "Plik");
                if (tex != null) c.SetCustomSkin(tex);
                row.Add(c);
                Debug.Log($"[KlocekTest] skin file {skinFile}: {(tex != null ? "ok" : "not a 64x64 / 64x32 skin")}");
            }
            var photoGuy = TkBody(new Vector3(3.2f - row.Count * 0.95f, 0f, 0f), 180f, 2, CharacterModels.Klocek, GameLayers.SpecialFaceNick);
            row.Add(photoGuy);
            yield return new WaitForSeconds(1.2f);
            for (int i = 0; i < row.Count; i++)
            {
                var cols = KlocekPalette.ColorsFor(row[i].CustomSkin, row[i].SkinIndex);
                var sb = new System.Text.StringBuilder();
                for (int k = 0; k < cols.Length; k++) sb.Append($" {(KlocekPalette.Cell)k}=#{cols[k].r:x2}{cols[k].g:x2}{cols[k].b:x2}");
                Debug.Log($"[KlocekTest] palette {row[i].PlayerNick}:{sb} photo={row[i].HasPhotoFace}");
            }
            Vector3 rowMid = KlocekStage + new Vector3(3.2f - (row.Count - 1) * 0.475f, 0.92f, 0f);
            TkShot(dir, "skins_front", rowMid + new Vector3(0f, 0.15f, -7.4f), rowMid, 30f);
            TkShot(dir, "skins_34", rowMid + new Vector3(3.4f, 0.9f, -5.6f), rowMid, 32f);
            foreach (var c in row) c.transform.parent.rotation = Quaternion.identity;
            yield return new WaitForSeconds(0.5f);
            TkShot(dir, "skins_back", rowMid + new Vector3(0f, 0.15f, -7.4f), rowMid, 30f);
            Vector3 face = photoGuy.Head.position + Vector3.up * 0.2f;
            photoGuy.transform.parent.rotation = Quaternion.Euler(0f, 180f, 0f);
            row[0].transform.parent.rotation = Quaternion.Euler(0f, 180f, 0f);
            yield return new WaitForSeconds(0.4f);
            TkShot(dir, "face_photo", face + new Vector3(0.35f, 0.1f, -1.3f), face, 30f);
            Vector3 face0 = row[0].Head.position + Vector3.up * 0.2f;
            TkShot(dir, "face_skin", face0 + new Vector3(0.35f, 0.1f, -1.3f), face0, 30f);
            TkClear();

            yield return KlocekArms(dir);    // NetSession.KlocekArmTests.cs: arms against the blocky character's
            yield return KlocekHands(dir);   // NetSession.KlocekHandTests.cs: hands with items, carrying, the cut-off arm
            yield return KlocekPoses(dir);   // NetSession.KlocekPoseTests.cs
            yield return KlocekGore(dir);
            Destroy(studio);
            RenderSettings.fog = fog;
            RenderSettings.ambientMode = ambMode;
            RenderSettings.ambientLight = amb;

            yield return KlocekOwnBody(dir); // NetSession.KlocekPoseTests.cs
            Debug.Log("[KlocekTest] done");
            if (HasArg("-tkquit")) Application.Quit();
        }

        /// <summary>A local body on the studio floor (stage-local position, yaw), on a holder with a treadmill motion source.</summary>
        private BlockyCharacter TkBody(Vector3 local, float yaw, int skin, int model, string nick, DemoMotionMode mode = DemoMotionMode.Idle)
        {
            var holder = new GameObject("TkBody_" + nick);
            holder.transform.SetPositionAndRotation(KlocekStage + local, Quaternion.Euler(0f, yaw, 0f));
            var motion = holder.AddComponent<DemoMotionSource>();
            motion.moveAlongTrack = false;
            motion.mode = mode;
            var c = BlockyCharacterFactory.Create(holder.transform, skin, nick);
            CharacterModels.Apply(c, model);
            _tkBodies.Add(holder);
            return c;
        }

        private void TkClear()
        {
            foreach (var g in _tkBodies) if (g != null) Destroy(g);
            _tkBodies.Clear();
        }

        /// <summary>Camera shot with its own field of view (<paramref name="top"/> = looking straight down, +Z up in the picture).</summary>
        private static void TkShot(string dir, string name, Vector3 pos, Vector3 at, float fov, bool top = false)
        {
            if (string.IsNullOrEmpty(dir)) return;
            System.IO.Directory.CreateDirectory(dir);
            var go = new GameObject("TkShot");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 80f;
            cam.cullingMask = ~(1 << 9);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.2f, 0.24f, 0.32f);
            go.transform.position = pos;
            if (top) go.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
            else go.transform.LookAt(at);
            var rt = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.Render();
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(go);
            rt.Release();
            Destroy(tex);
        }

        // ------------------------------------------------------------------ measuring

        /// <summary>Extent of the Klocek parts whose name passes <paramref name="part"/> where they cross the height y (root space).</summary>
        private static bool TkSlice(BlockyCharacter c, float y, string part, out Vector2 x, out Vector2 z)
        {
            x = new Vector2(float.MaxValue, float.MinValue);
            z = x;
            var toRoot = c.transform.worldToLocalMatrix;
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("Klocek_") || (part != null && !mf.name.Contains(part)) || mf.sharedMesh == null) continue;
                var m = toRoot * mf.transform.localToWorldMatrix;
                var v = mf.sharedMesh.vertices;
                var t = mf.sharedMesh.triangles;
                for (int i = 0; i < t.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    Vector3 a = m.MultiplyPoint3x4(v[t[i + e]]), b = m.MultiplyPoint3x4(v[t[i + (e + 1) % 3]]);
                    if ((a.y - y) * (b.y - y) > 0f || Mathf.Approximately(a.y, b.y)) continue;
                    Vector3 p = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y));
                    x.x = Mathf.Min(x.x, p.x); x.y = Mathf.Max(x.y, p.x);
                    z.x = Mathf.Min(z.x, p.z); z.y = Mathf.Max(z.y, p.z);
                }
            }
            return x.x <= x.y;
        }

        private static void TkMeasure(BlockyCharacter c)
        {
            float top = float.MinValue, bottom = float.MaxValue, headBottom = float.MaxValue;
            var toRoot = c.transform.worldToLocalMatrix;
            foreach (var mf in c.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.name.StartsWith("Klocek_") || mf.sharedMesh == null) continue;
                var m = toRoot * mf.transform.localToWorldMatrix;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    float y = m.MultiplyPoint3x4(v).y;
                    top = Mathf.Max(top, y);
                    bottom = Mathf.Min(bottom, y);
                    if (mf.name.Contains("Head")) headBottom = Mathf.Min(headBottom, y);
                }
            }
            string W(float y, string part, bool depth = false) =>
                TkSlice(c, y, part, out var x, out var z) ? (depth ? z.y - z.x : x.y - x.x).ToString("0.000") : "-";
            Debug.Log($"[KlocekTest] measure: height={top - bottom:0.000} (feet {bottom:0.000}, top {top:0.000}) headHeight={top - headBottom:0.000} " +
                      $"headWidth={W(1.57f, "Head")} headDepth={W(1.57f, "Head", true)} hairWidth={W(1.74f, "Head")} " +
                      $"shouldersWithArms={W(1.12f, null)} torsoWidth={W(0.95f, "Torso")} torsoDepth={W(0.95f, "Torso", true)} " +
                      $"thighWidth={W(0.5f, "UpperLegR")} thighDepth={W(0.5f, "UpperLegR", true)} bothLegs={W(0.5f, "UpperLeg")} " +
                      $"shinWidth={W(0.2f, "LowerLegR")} shoeLength={W(0.045f, "LowerLegR", true)} shoeWidth={W(0.045f, "LowerLegR")} " +
                      $"upperArm={W(1.12f, "UpperArmR")} forearm={W(0.87f, "LowerArmR")} hand={W(0.71f, "LowerArmR")} " +
                      $"triangles={KlocekMeshes.TriangleCount}");
        }
    }
}
