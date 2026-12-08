using System.Collections;
using System.IO;
using HideAndSeek.Characters;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testszafa DIR (host + a client, both with the switch): the lobby wardrobe end to end. Host: walks to the
    /// wardrobe, enters (server switches him to Klocek 2.0), the client is told "zajęta", every editor tab is shot,
    /// a face is drawn on all four layers through the editor's tools, the 3D tiles and their hover are checked
    /// (NetSession.WardrobeTests.Tiles.cs), all 52 wearables are put on and photographed
    /// (DIR/wear/), the colour palette is used (NetSession.WardrobeTests.Palette.cs), the look saves itself (test file
    /// in DIR, never the player's) and goes to everybody without any button, Esc right after a change loses nothing;
    /// blinking and the mouth (forced talk signal) are counted, the idle fidgets after leaving too. A short video of
    /// the editor goes to DIR/video/ as JPG frames. Client (NetSession.WardrobeTests.Client.cs): sees the host's look
    /// arrive, his face blink / talk, then uses the wardrobe himself. Logs [WardrobeTest] PASS / FAIL and a last
    /// "[WardrobeTest] done" line (pass / fail counts).
    /// </summary>
    public partial class NetSession
    {
        private int _wrPass, _wrFail;
        private bool _wrRec;
        private string _wrTag = "WardrobeTest";

        private void WrCheck(bool ok, string what)
        {
            if (ok) _wrPass++; else _wrFail++;
            Debug.Log($"[{_wrTag}] {(ok ? "PASS" : "FAIL")} {what}");
        }

        private IEnumerator WardrobeTest()
        {
            string dir = ArgOr("-testszafa", Path.Combine(Application.persistentDataPath, "testszafa"));
            if (dir.StartsWith("-")) dir = Path.Combine(Application.persistentDataPath, "testszafa");
            Directory.CreateDirectory(dir);
            bool host = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-host") >= 0;
            // Never the player's own file.
            KlocekLookStore.PathOverride = Path.Combine(dir, host ? "look_host.bin" : "look_client.bin");
            if (File.Exists(KlocekLookStore.PathOverride)) File.Delete(KlocekLookStore.PathOverride);

            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || LobbyWardrobe.Instance == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(3f);
            if (!NetworkManager.Singleton.IsServer)
            {
                _wrTag = "WardrobeClient";
                yield return WardrobeClient(dir, mm);
                yield break;
            }
            float t0 = Time.time;
            while (NetPlayer.All.Count < 2 && Time.time - t0 < 90f) yield return null;
            WrCheck(NetPlayer.All.Count >= 2, $"two players in the lobby ({NetPlayer.All.Count})");
            yield return new WaitForSeconds(2f);

            var me = NetPlayer.Local;
            var w = LobbyWardrobe.Instance;
            Vector3 stand = w.StandWorld, fwd = w.Forward, right = Quaternion.Euler(0f, 90f, 0f) * fwd;
            // The wardrobe in the room.
            CamShot(dir, "lobby_szafa", stand + fwd * 3.6f + right * 1.6f + Vector3.up * 1.7f, stand + Vector3.up * 1.0f - fwd * 0.2f);
            CamShot(dir, "lobby_szafa_daleko", stand + fwd * 6.5f - right * 2.5f + Vector3.up * 2.4f, stand + Vector3.up * 0.9f);
            CamShot(dir, "lobby_gora", new Vector3(4.5f, 3.4f, 1.6f), new Vector3(7.6f, 0.5f, 1.6f));
            // The wall socket south of it (z 1.8) and the start lever must stay free.
            var socket = LobbyLayout.Outlets[2];
            CamShot(dir, "lobby_gniazdko", socket + new Vector3(-2.2f, 1.1f, 0.2f), socket + new Vector3(0f, 0.3f, 0.3f));
            CamShot(dir, "lobby_dzwignia", LobbyLayout.Lever + new Vector3(-3.4f, 1.6f, 0.6f), new Vector3(LobbyLayout.Lever.x, 0.8f, 1.6f));

            // Walk up (teleport next to the mat) and look at the wardrobe: the prompt.
            me.TeleportLocal(stand + fwd * 0.9f, w.StandYaw + 180f);
            me.Motor.SetLook(w.StandYaw + 180f, -8f);
            yield return new WaitForSeconds(1f);
            var lpc = me.GetComponent<LocalPlayerController>();
            Debug.Log($"[{_wrTag}] prompt: {(lpc != null ? lpc.Prompt.ToString() : "?")}");
            WrCheck(lpc != null && lpc.Prompt == PromptKind.Wardrobe, "E prompt at the wardrobe");
            Shot(dir, "prompt_host");
            yield return null;
            int modelBefore = me.ModelVar.Value;

            // Enter.
            me.RequestWardrobeRpc(true);
            t0 = Time.time;
            while (!WardrobeEditor.IsOpen && Time.time - t0 < 5f) yield return null;
            WrCheck(WardrobeEditor.IsOpen, "editor opened");
            WrCheck(mm.WardrobeUser.Value == me.OwnerClientId, "server: wardrobe taken by the host");
            yield return new WaitForSeconds(0.5f);
            WrCheck(me.ModelVar.Value == CharacterModels.Klocek, $"model switched to Klocek (was {modelBefore})");
            var ed = WardrobeEditor.Instance;
            var dresser = me.Dresser;
            WrCheck(dresser != null, "dresser on the host body");

            // Video of the editor from here.
            _wrRec = true;
            StartCoroutine(WardrobeRecord(Path.Combine(dir, "video")));
            yield return new WaitForSeconds(1.6f);

            // The client tries meanwhile (he waits for this flag).
            yield return new WaitForSeconds(1.5f);

            // Every tab.
            foreach (WardrobeEditor.Tab tab in System.Enum.GetValues(typeof(WardrobeEditor.Tab)))
            {
                if (tab == WardrobeEditor.Tab.Face) continue;
                ed.SetTab(tab);
                yield return new WaitForSeconds(1.0f);
                for (int i = 1; i <= KlocekWear.ItemCount((WearSlot)((int)tab - 1)); i += 3)
                {
                    ed.PickItem(i);
                    yield return new WaitForSeconds(0.45f);
                }
                ed.PickItem(0);
                yield return new WaitForSeconds(0.3f);
            }
            // Turning the character (drag).
            ed.SetTab(WardrobeEditor.Tab.Torso);
            ed.PickItem(WearSlot.Torso, 1);
            ed.PickItem(WearSlot.Legs, 1);
            ed.PickItem(WearSlot.Feet, 1);
            ed.PickItem(WearSlot.Head, 1);
            for (int i = 0; i < 90; i++) { ed.TurnBy(4f); yield return null; }
            yield return new WaitForSeconds(0.5f);

            yield return WardrobeFaceDrawing(dir, ed, me);
            yield return WardrobeMenuShots(dir, ed);
            _wrRec = false;
            yield return WardrobeTiles(dir, ed);
            yield return WardrobePalette(dir, ed, me);

            yield return WardrobeAllWear(dir, ed, me);
            yield return WardrobeFaceStates(dir, me);

            // Final look: hard hat, hi-vis vest, work trousers, rubber boots (+ colours): saved by itself, no button.
            WrCheck(ed.SaveCount > 0, $"autosaved while editing ({ed.SaveCount} saves so far)");
            ed.PickItem(WearSlot.Head, 8);
            ed.PickItem(WearSlot.Torso, 2);
            ed.PickItem(WearSlot.Legs, 6);
            ed.PickItem(WearSlot.Feet, 3);
            ed.PickColor(WearSlot.Feet, KlocekWear.Swatches[0]);
            ed.PickColor(WearSlot.Legs, KlocekWear.Swatches[8]);
            var expect = ed.Working.Clone();
            WrCheck(ed.Dirty, "a change is waiting to be saved");
            yield return new WaitForSeconds(WardrobeEditor.SaveDelay + 0.25f);
            var auto = KlocekLookStore.Load();
            WrCheck(!ed.Dirty && auto != null && auto.SameAs(expect), $"saved by itself within {WardrobeEditor.SaveDelay + 0.25f:0.00} s ({(auto != null ? auto.ToString() : "no file")})");
            WrCheck(me.Look != null && me.Look.SameAs(expect), "published by itself (others get it while he edits)");
            Shot(dir, "autozapis_zapisano");
            yield return null;
            // A last change and Esc at once: the close flushes it.
            ed.PickColor(WearSlot.Torso, KlocekWear.Swatches[6]);
            expect = ed.Working.Clone();
            WardrobeEditor.EscPressed();
            yield return null;
            me.Motor.SetLook(w.StandYaw, 0f); // face the room (the client photographs him from there)
            yield return new WaitForSeconds(1.5f);
            WrCheck(!WardrobeEditor.IsOpen, "editor closed with Esc");
            WrCheck(mm.WardrobeUser.Value == MatchManager.NoWardrobeUser, "wardrobe free again");
            var saved = KlocekLookStore.Load();
            WrCheck(saved != null && saved.SameAs(expect), $"Esc right after a change: saved file = edited look ({(saved != null ? saved.ToString() : "none")})");
            WrCheck(me.Look != null && me.Look.SameAs(expect), "Esc right after a change: published look = edited look");
            WrCheck(me.Dresser != null && me.Look != null, "own body back on the published look");
            WrCheck(expect.Serialize().Length < 2000, $"look size {expect.Serialize().Length} B (< 2000)");

            // Blinking and talking on the own body.
            int blinks = dresser != null ? dresser.Blinks : 0;
            yield return new WaitForSeconds(7f);
            WrCheck(dresser != null && dresser.Blinks > blinks, $"host blinks ({(dresser != null ? dresser.Blinks - blinks : 0)} in 7 s)");
            int opens = dresser != null ? dresser.MouthOpenings : 0;
            me.TestTalk = 0.6f;
            yield return new WaitForSeconds(3f);
            me.TestTalk = -1f;
            WrCheck(dresser != null && dresser.MouthOpenings > opens + 3, $"mouth moves while talking ({(dresser != null ? dresser.MouthOpenings - opens : 0)} openings in 3 s)");

            // Idle fidgets: stand still with empty hands.
            var acts = me.Actions as BlockyCharacterActions;
            me.TeleportLocal(stand + fwd * 1.6f, w.StandYaw);
            me.Motor.SetLook(w.StandYaw, 0f);
            int fid = acts != null ? acts.KlocekFidgets : 0;
            int shots = 0;
            me.SetCinematicBody(true); // the own body is hidden from the local camera otherwise
            t0 = Time.time;
            while (Time.time - t0 < 26f)
            {
                yield return null;
                if (acts != null && acts.KlocekFidget >= 0 && shots < 6 && Time.time - _wrLastIdleShot > 1.2f)
                {
                    _wrLastIdleShot = Time.time;
                    Vector3 c = me.transform.position;
                    WearShot(dir, $"idle_{shots++}_f{acts.KlocekFidget}", c + fwd * 3.4f + right * 1.0f + Vector3.up * 1.3f, c + Vector3.up * 0.95f, 36f, 640);
                }
            }
            me.SetCinematicBody(false);
            WrCheck(acts != null && acts.KlocekFidgets > fid, $"idle fidgets while standing ({(acts != null ? acts.KlocekFidgets - fid : 0)} in 26 s)");

            // The client uses the wardrobe now: the host is the one told "zajęta".
            t0 = Time.time;
            while (mm.WardrobeUser.Value == MatchManager.NoWardrobeUser && Time.time - t0 < 60f) yield return null;
            int denied = NetPlayer.DeniedCount;
            me.TeleportLocal(stand + fwd * 1.0f + right * 1.2f, w.StandYaw + 180f);
            yield return new WaitForSeconds(0.5f);
            me.RequestWardrobeRpc(true);
            yield return new WaitForSeconds(1.5f);
            WrCheck(mm.WardrobeUser.Value != me.OwnerClientId && NetPlayer.DeniedCount > denied, "host told 'zajęta' while the client is inside");
            Shot(dir, "zajeta_host");
            t0 = Time.time;
            while (mm.WardrobeUser.Value != MatchManager.NoWardrobeUser && Time.time - t0 < 60f) yield return null;
            WrCheck(mm.WardrobeUser.Value == MatchManager.NoWardrobeUser, "client left the wardrobe");
            yield return new WaitForSeconds(6f);
            Debug.Log($"[{_wrTag}] done: {_wrPass} pass, {_wrFail} fail");
        }

        private float _wrLastIdleShot;

        /// <summary>Draws a face on all four layers with the editor's own tools (canvas shots of each layer).</summary>
        private IEnumerator WardrobeFaceDrawing(string dir, WardrobeEditor ed, NetPlayer me)
        {
            ed.SetTab(WardrobeEditor.Tab.Face);
            yield return new WaitForSeconds(1.2f);
            Color32 skin = KlocekFace.SkinTone(me.Character.CustomSkin, me.Character.SkinIndex);
            Color32 white = new Color32(250, 250, 250, 255), black = new Color32(20, 18, 22, 255), brow = new Color32(70, 42, 28, 255),
                blush = new Color32(240, 140, 150, 255), lip = new Color32(150, 40, 46, 255), inside = new Color32(60, 14, 18, 255),
                tongue = new Color32(225, 100, 110, 255), iris = new Color32(60, 150, 220, 255);

            IEnumerator Paint(FaceFrame layer, Color32 c, params (int x, int y)[] px)
            {
                ed.SetLayer(layer);
                ed.SetTool(WardrobeEditor.PaintTool.Brush);
                ed.SetPaint(c);
                foreach (var p in px) { ed.ApplyTool(p.x, p.y, true); yield return new WaitForSeconds(0.035f); }
            }

            ed.SetLayer(FaceFrame.EyesOpen);
            ed.ClearLayer();
            yield return new WaitForSeconds(0.4f);
            yield return Paint(FaceFrame.EyesOpen, brow, (3, 5), (4, 5), (5, 5), (10, 5), (11, 5), (12, 5));
            yield return Paint(FaceFrame.EyesOpen, white, (3, 7), (4, 7), (5, 7), (3, 8), (10, 7), (11, 7), (12, 7), (12, 8));
            yield return Paint(FaceFrame.EyesOpen, iris, (4, 8), (5, 8), (10, 8), (11, 8));
            yield return Paint(FaceFrame.EyesOpen, black, (5, 8), (10, 8));
            yield return Paint(FaceFrame.EyesOpen, blush, (2, 10), (3, 10), (12, 10), (13, 10));
            WrCheck(ed.WorkingFace != null, "the face became a drawn one");
            Shot(dir, "twarz_oczy_otwarte");
            yield return new WaitForSeconds(0.6f);

            ed.SetLayer(FaceFrame.EyesClosed);
            ed.CopyIntoLayer();
            yield return new WaitForSeconds(0.4f);
            yield return Paint(FaceFrame.EyesClosed, skin, (3, 7), (4, 7), (5, 7), (10, 7), (11, 7), (12, 7));
            yield return Paint(FaceFrame.EyesClosed, black, (3, 8), (4, 8), (5, 8), (10, 8), (11, 8), (12, 8));
            Shot(dir, "twarz_oczy_zamkniete");
            yield return new WaitForSeconds(0.6f);

            ed.SetLayer(FaceFrame.MouthClosed);
            yield return Paint(FaceFrame.MouthClosed, lip, (5, 11), (6, 12), (7, 12), (8, 12), (9, 12), (10, 11));
            Shot(dir, "twarz_buzia_zamknieta");
            yield return new WaitForSeconds(0.6f);

            ed.SetLayer(FaceFrame.MouthOpen);
            ed.CopyIntoLayer();
            yield return Paint(FaceFrame.MouthOpen, inside, (6, 13), (7, 13), (8, 13), (9, 13), (7, 14), (8, 14));
            yield return Paint(FaceFrame.MouthOpen, white, (6, 12), (7, 12), (8, 12), (9, 12));
            yield return Paint(FaceFrame.MouthOpen, tongue, (7, 14), (8, 14));
            Shot(dir, "twarz_buzia_otwarta");
            yield return new WaitForSeconds(0.6f);

            // Fill on an empty mouth pixel area and undo it (tool check).
            ed.SetLayer(FaceFrame.MouthOpen);
            ed.SetTool(WardrobeEditor.PaintTool.Fill);
            ed.SetPaint(new Color32(0, 200, 0, 255));
            ed.ApplyTool(0, 15, true);
            bool filled = ed.WorkingFace[(int)FaceFrame.MouthOpen][15 * 16].a > 0;
            ed.Undo();
            bool undone = ed.WorkingFace[(int)FaceFrame.MouthOpen][15 * 16].a == 0;
            WrCheck(filled && undone, $"fill + undo (filled {filled}, undone {undone})");
            ed.SetTool(WardrobeEditor.PaintTool.Brush);

            // Animation preview on the body for a moment (blink + talk).
            ed.SetLayer(FaceFrame.EyesOpen);
            yield return new WaitForSeconds(0.8f);
            ed.ToggleAnimPreview(true);
            yield return new WaitForSeconds(4f);
            ed.ToggleAnimPreview(false);
        }

        private IEnumerator WardrobeMenuShots(string dir, WardrobeEditor ed)
        {
            ed.PickItem(WearSlot.Head, 1);
            ed.PickItem(WearSlot.Torso, 1);
            ed.PickItem(WearSlot.Legs, 1);
            ed.PickItem(WearSlot.Feet, 2);
            ed.TurnTo(0f);
            string[] names = { "menu_twarz", "menu_glowa", "menu_tulow", "menu_spodnie", "menu_buty" };
            foreach (WardrobeEditor.Tab tab in System.Enum.GetValues(typeof(WardrobeEditor.Tab)))
            {
                ed.SetTab(tab);
                yield return new WaitForSeconds(1.8f);
                Shot(dir, names[(int)tab]);
                yield return null;
                yield return null;
            }
        }
    }
}
