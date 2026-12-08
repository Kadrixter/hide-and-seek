using System.Collections;
using System.IO;
using HideAndSeek.Characters;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testszafa, the client side and the shared helpers: "zajęta" while the host edits, the host's look arriving
    /// and showing (wearables, drawn face, blinking, mouth on a forced talk signal), then the client's own turn in
    /// the wardrobe (switch to Klocek 2.0, editor, a change, Esc: saved by itself). Plus the photo booth for the 32 wearables
    /// (DIR/wear/&lt;slot&gt;_&lt;item&gt;.png), the face states and the JPG frame recorder of the editor video.
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator WardrobeClient(string dir, MatchManager mm)
        {
            var me = NetPlayer.Local;
            var w = LobbyWardrobe.Instance;
            Vector3 stand = w.StandWorld, fwd = w.Forward;
            float t0 = Time.time;
            NetPlayer host = null;
            while ((host = NetPlayer.FindByClient(NetworkManager.ServerClientId)) == null && Time.time - t0 < 60f) yield return null;
            WrCheck(host != null, "host player present");
            if (host == null) yield break;

            // 1. The host goes in: the client is told it is taken.
            t0 = Time.time;
            while (mm.WardrobeUser.Value != host.OwnerClientId && Time.time - t0 < 120f) yield return null;
            WrCheck(mm.WardrobeUser.Value == host.OwnerClientId, "sees the host in the wardrobe");
            me.TeleportLocal(stand + fwd * 1.05f + Quaternion.Euler(0f, 90f, 0f) * fwd * 0.5f, w.StandYaw + 180f);
            yield return new WaitForSeconds(0.3f);
            Vector3 to = w.AimPoint - (me.transform.position + Vector3.up * 1.6f);
            me.Motor.SetLook(YawTo(to), -PitchTo(to));
            yield return new WaitForSeconds(1.2f);
            var lpc = me.GetComponent<LocalPlayerController>();
            string prompt = lpc != null ? lpc.PromptText : null;
            WrCheck(prompt != null && prompt.StartsWith("Szafa zajęta przez"), $"prompt says taken: '{prompt}'");
            Shot(dir, "zajeta_klient");
            yield return null;
            int denied = NetPlayer.DeniedCount;
            me.RequestWardrobeRpc(true);
            yield return new WaitForSeconds(1.5f);
            WrCheck(NetPlayer.DeniedCount > denied && mm.WardrobeUser.Value == host.OwnerClientId, "server refused: 'Szafa zajęta przez ...'");
            Shot(dir, "zajeta_klient_toast");
            yield return new WaitForSeconds(1f);
            // Out of the host's editor camera.
            me.TeleportLocal(stand + fwd * 3.4f, w.StandYaw); // open floor behind the photo cameras, clear of the arcades
            yield return new WaitForSeconds(1f);
            Vector3 hp = host.transform.position;
            CamShot(dir, "klient_widzi_edycje", hp + fwd * 2.4f + Vector3.up * 1.5f + Quaternion.Euler(0f, 90f, 0f) * fwd * 1.0f, hp + Vector3.up * 1.0f);
            yield return new WaitForSeconds(6f);
            CamShot(dir, "klient_widzi_edycje2", hp + fwd * 2.4f + Vector3.up * 1.5f - Quaternion.Euler(0f, 90f, 0f) * fwd * 1.0f, hp + Vector3.up * 0.8f);
            // Autosave: the host's changes arrive while he is still in the editor (nobody clicked any Zapisz).
            t0 = Time.time;
            while (host.Look == null && mm.WardrobeUser.Value == host.OwnerClientId && Time.time - t0 < 60f) yield return null;
            bool live = host.Look != null && mm.WardrobeUser.Value == host.OwnerClientId;
            WrCheck(live, $"host look arrives while he still edits ({(host.Look != null ? host.Look.ToString() : "none")})");
            if (live)
            {
                string first = System.Convert.ToBase64String(host.Look.Serialize());
                t0 = Time.time;
                while (System.Convert.ToBase64String(host.Look.Serialize()) == first && mm.WardrobeUser.Value == host.OwnerClientId && Time.time - t0 < 60f) yield return null;
                WrCheck(System.Convert.ToBase64String(host.Look.Serialize()) != first, $"and keeps updating live ({host.Look})");
            }

            // 2. The host saves: his look arrives here.
            t0 = Time.time;
            while ((host.Look == null || mm.WardrobeUser.Value != MatchManager.NoWardrobeUser) && Time.time - t0 < 400f) yield return null;
            var look = host.Look;
            WrCheck(look != null, $"host look received ({(look != null ? look.ToString() : "none")})");
            if (look != null)
                WrCheck(look.Items[0] == Mathf.Min(8, KlocekWear.ItemCount(WearSlot.Head)) && look.Items[1] == 2 && look.Items[2] == 6 && look.Items[3] == 3 && look.HasFace
                    && look.Colors[1].r == KlocekWear.Swatches[6].r && look.Colors[1].b == KlocekWear.Swatches[6].b,
                    $"host look = pachołek (if hats exist), kamizelka (Esc colour), robocze, kalosze, drawn face ({look})");
            yield return new WaitForSeconds(1.5f);
            var hd = host.Dresser;
            WrCheck(hd != null && hd.WearRendererCount > 0 && hd.FaceShown, $"host wears it here ({(hd != null ? hd.WearRendererCount : 0)} wear parts, face {(hd != null && hd.FaceShown)})");
            hp = host.transform.position;
            Vector3 hf = FaceDir(host), hr = Vector3.Cross(Vector3.up, hf);
            WearShot(dir, "klient_widzi_hosta", hp + hf * 3.2f + hr * 0.9f + Vector3.up * 1.4f, hp + Vector3.up * 1.0f, 34f, 720);
            WearShot(dir, "klient_widzi_twarz", FacePoint(host) + hf * 1.0f, FacePoint(host), 30f, 640);
            WrCheck(LogBodyParts(host), "host body and wearables drawn here");

            // 3. Blinking and talking of the host's copy.
            if (hd != null)
            {
                int blinks = hd.Blinks;
                yield return new WaitForSeconds(7f);
                WrCheck(hd.Blinks > blinks, $"host blinks on the client ({hd.Blinks - blinks} in 7 s)");
                int opens = hd.MouthOpenings;
                host.TestTalk = 0.6f;
                yield return new WaitForSeconds(3f);
                host.TestTalk = -1f;
                WrCheck(hd.MouthOpenings > opens + 3, $"host mouth moves on the client ({hd.MouthOpenings - opens} openings)");
            }

            hp = host.transform.position;
            hf = FaceDir(host);
            hr = Vector3.Cross(Vector3.up, hf);
            WearShot(dir, "klient_widzi_hosta_pozniej", hp + hf * 3.2f + hr * 0.9f + Vector3.up * 1.4f, hp + Vector3.up * 1.0f, 34f, 720);
            LogBodyParts(host);

            // 4. The client's own turn (Blocky -> Klocek on entering).
            yield return new WaitForSeconds(30f); // the host stands still for the idle check meanwhile
            int modelBefore = me.ModelVar.Value;
            me.TeleportLocal(stand + fwd * 0.9f, w.StandYaw + 180f);
            yield return new WaitForSeconds(0.5f);
            me.RequestWardrobeRpc(true);
            t0 = Time.time;
            while (!WardrobeEditor.IsOpen && Time.time - t0 < 5f) yield return null;
            WrCheck(WardrobeEditor.IsOpen, "client editor opened");
            yield return new WaitForSeconds(0.6f);
            WrCheck(me.ModelVar.Value == CharacterModels.Klocek, $"client switched to Klocek (was {modelBefore})");
            var ed = WardrobeEditor.Instance;
            ed.SetTab(WardrobeEditor.Tab.Torso);
            ed.PickItem(5);
            yield return new WaitForSeconds(1.8f);
            Shot(dir, "klient_menu");
            yield return new WaitForSeconds(6f);
            ed.PickColor(WearSlot.Torso, new Color32(30, 160, 90, 255));
            var expect = ed.Working.Clone();
            WardrobeEditor.EscPressed();
            yield return new WaitForSeconds(1.5f);
            WrCheck(!WardrobeEditor.IsOpen && mm.WardrobeUser.Value == MatchManager.NoWardrobeUser, "client left with Esc");
            var saved = KlocekLookStore.Load();
            WrCheck(saved != null && saved.SameAs(expect) && me.Look != null && me.Look.SameAs(expect),
                $"Esc kept the change (file {(saved != null ? saved.ToString() : "none")}, published {(me.Look != null ? me.Look.ToString() : "none")})");
            yield return new WaitForSeconds(3f);
            Debug.Log($"[{_wrTag}] done: {_wrPass} pass, {_wrFail} fail");
        }

        // ================================================================ photo booth

        /// <summary>Diagnostics: every Klocek part / wearable renderer of a player's body with its state.</summary>
        private bool LogBodyParts(NetPlayer p)
        {
            if (p.Character == null) return false;
            var sb = new System.Text.StringBuilder();
            int shown = 0, total = 0;
            foreach (var r in p.Character.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith("Klocek")) continue;
                total++;
                bool vis = r.enabled && r.gameObject.activeInHierarchy && !r.forceRenderingOff;
                if (vis) shown++;
                else sb.Append($" {r.name}(act {r.gameObject.activeInHierarchy} en {r.enabled} off {r.forceRenderingOff} L{r.gameObject.layer})");
            }
            Debug.Log($"[{_wrTag}] body parts of {p.Nick}: {shown}/{total} drawn;{sb}");
            return total > 0 && shown >= total - 1; // the face photo stays off (a drawn face)
        }

        /// <summary>Flat direction the player's face looks (the head joint; the network root may lag behind).</summary>
        private static Vector3 FaceDir(NetPlayer p)
        {
            var head = p.Character != null ? p.Character.Head : null;
            Vector3 f = head != null ? head.forward : p.transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > 1e-4f ? f.normalized : Vector3.forward;
        }

        /// <summary>Middle of the face (head box centre, at the front).</summary>
        private static Vector3 FacePoint(NetPlayer p)
        {
            var head = p.Character != null ? p.Character.Head : null;
            return head != null ? head.TransformPoint(new Vector3(0f, 0.22f, 0.2f)) : p.transform.position + Vector3.up * 1.57f;
        }

        /// <summary>Square (or 16:9 when <paramref name="wide"/>) render of a temporary camera into DIR/name.png.</summary>
        private static void WearShot(string dir, string name, Vector3 pos, Vector3 at, float fov, int size, bool wide = false)
        {
            string path = Path.Combine(dir, name + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            int wpx = wide ? size * 16 / 9 : size;
            var go = new GameObject("WardrobeShot");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.03f;
            cam.cullingMask = ~(1 << 9);
            go.transform.position = pos;
            go.transform.LookAt(at);
            var rt = new RenderTexture(wpx, size, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            var tex = new Texture2D(wpx, size, TextureFormat.RGB24, false);
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, wpx, size), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(go);
            rt.Release();
            Destroy(tex);
        }

        /// <summary>All 52 wearables one by one on the host in the editor (body in the browse pose).</summary>
        private IEnumerator WardrobeAllWear(string dir, WardrobeEditor ed, NetPlayer me)
        {
            var w = LobbyWardrobe.Instance;
            ed.SetTab(WardrobeEditor.Tab.Torso);
            for (int s = 0; s < KlocekWear.SlotCount; s++) ed.PickItem((WearSlot)s, 0);
            ed.TurnTo(0f);
            me.WardrobeFocusRpc((sbyte)WardrobeFocus.Browse);
            yield return new WaitForSeconds(1.2f);
            Vector3 c = me.transform.position, f = w.Forward, r = Quaternion.Euler(0f, 90f, 0f) * f;
            WearShot(dir, "wear/bez_niczego", c + f * 2.9f + r * 1.1f + Vector3.up * 1.3f, c + Vector3.up * 0.95f, 34f, 512);
            for (int s = 0; s < KlocekWear.SlotCount; s++)
            {
                var slot = (WearSlot)s;
                for (int i = 1; i <= KlocekWear.ItemCount(slot); i++)
                {
                    ed.PickItem(slot, i);
                    yield return new WaitForSeconds(0.25f);
                    var (y, dist, lift) = slot switch
                    {
                        WearSlot.Head => (1.66f, 1.55f, 0.25f),
                        WearSlot.Torso => (1.02f, 2.4f, 0.25f),
                        WearSlot.Legs => (0.45f, 2.1f, 0.35f),
                        _ => (0.12f, 1.3f, 0.55f),
                    };
                    Vector3 at = c + Vector3.up * y;
                    Vector3 dirV = (f * 0.85f + r * 0.5f).normalized;
                    WearShot(dir, $"wear/{s}_{i}", at + dirV * dist + Vector3.up * lift, at, 32f, 512);
                    if (slot == WearSlot.Head && i == 8)
                        WearShot(dir, "wear/pacholek_caly", c + f * 3.2f + r * 1.2f + Vector3.up * 1.6f, c + Vector3.up * 1.15f, 36f, 640);
                }
                ed.PickItem(slot, 0);
                Debug.Log($"[{_wrTag}] slot {KlocekWear.SlotNames[s]}: {KlocekWear.ItemCount(slot)} wearables photographed");
            }
            // Full outfits, front and back.
            ed.PickItem(WearSlot.Head, 2); ed.PickItem(WearSlot.Torso, 1); ed.PickItem(WearSlot.Legs, 1); ed.PickItem(WearSlot.Feet, 1);
            yield return new WaitForSeconds(0.3f);
            WearShot(dir, "wear/stroj_1", c + f * 2.9f + r * 1.1f + Vector3.up * 1.3f, c + Vector3.up * 0.95f, 34f, 640);
            WearShot(dir, "wear/stroj_1_bok", c + r * 2.6f + f * 0.9f + Vector3.up * 1.4f, c + Vector3.up * 0.95f, 34f, 640);
            ed.PickItem(WearSlot.Head, 6); ed.PickItem(WearSlot.Torso, 8); ed.PickItem(WearSlot.Legs, 8); ed.PickItem(WearSlot.Feet, 5);
            yield return new WaitForSeconds(0.3f);
            WearShot(dir, "wear/stroj_2", c + f * 2.9f - r * 1.1f + Vector3.up * 1.3f, c + Vector3.up * 0.95f, 34f, 640);
            ed.PickItem(WearSlot.Head, 7); ed.PickItem(WearSlot.Torso, 5); ed.PickItem(WearSlot.Legs, 3); ed.PickItem(WearSlot.Feet, 4);
            yield return new WaitForSeconds(0.3f);
            WearShot(dir, "wear/stroj_3", c + f * 2.9f + r * 0.6f + Vector3.up * 1.3f, c + Vector3.up * 0.95f, 34f, 640);
            // The wardrobe poses with an outfit on (each tab's pose, mid-animation).
            string[] poseNames = { "", "twarz", "glowa", "tulow", "spodnie", "buty" };
            for (int k = 1; k <= 5; k++)
            {
                me.WardrobeFocusRpc((sbyte)k);
                yield return new WaitForSeconds(k == 5 ? 1.4f : 1.6f);
                WearShot(dir, "poza_" + poseNames[k], c + f * 2.5f + r * 1.3f + Vector3.up * 1.3f, c + Vector3.up * 0.9f, 36f, 640);
            }
            me.WardrobeFocusRpc((sbyte)WardrobeFocus.Browse);
            for (int s = 0; s < KlocekWear.SlotCount; s++) ed.PickItem((WearSlot)s, 0);
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>The four face states (eyes open / closed x mouth closed / open) close up, then the auto blink.</summary>
        private IEnumerator WardrobeFaceStates(string dir, NetPlayer me)
        {
            var d = me.Dresser;
            if (d == null) yield break;
            var ed = WardrobeEditor.Instance;
            if (ed != null) ed.HoldPreview = true;
            var w = LobbyWardrobe.Instance;
            me.WardrobeFocusRpc((sbyte)WardrobeFocus.Browse);
            yield return new WaitForSeconds(1.0f);
            Vector3 c = me.transform.position, f = w.Forward;
            string[] names = { "twarz_3d_otwarte_zamknieta", "twarz_3d_zamkniete_zamknieta", "twarz_3d_otwarte_otwarta", "twarz_3d_zamkniete_otwarta" };
            for (int k = 0; k < 4; k++)
            {
                d.ForceEyes = k % 2;
                d.ForceMouth = k / 2;
                yield return null;
                yield return null;
                WearShot(dir, names[k], FacePoint(me) + FaceDir(me) * 1.0f, FacePoint(me), 30f, 512);
            }
            d.ForceEyes = -1;
            d.ForceMouth = -1;
            if (ed != null) ed.HoldPreview = false;
        }

        /// <summary>Screen frames as JPG at ~15 fps while <see cref="_wrRec"/> (ffmpeg makes the video).</summary>
        private IEnumerator WardrobeRecord(string dir)
        {
            Directory.CreateDirectory(dir);
            var wait = new WaitForEndOfFrame();
            float next = 0f;
            int n = 0;
            while (_wrRec && n < 1200)
            {
                yield return wait;
                if (Time.unscaledTime < next) continue;
                next = Time.unscaledTime + 1f / 15f;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"f_{n++:0000}.jpg"), tex.EncodeToJPG(90));
                Destroy(tex);
            }
            Debug.Log($"[{_wrTag}] video: {n} frames in {dir}");
        }
    }
}
