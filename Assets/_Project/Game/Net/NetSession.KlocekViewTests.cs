using System.Collections;
using System.IO;
using HideAndSeek.Characters;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testklocekview DIR (host alone): Klocek 2.0 from every side and in the lobby mirror. Walks into the wardrobe
    /// (the server makes the host a Klocek), photographs the bare model and an outfit from eight directions
    /// (DIR/strony/), saves the look, walks to the mirror and takes a screen shot of the reflection (DIR/lustro_*.png),
    /// with the wardrobe closed so the body is in first person (the case the mirror once drew nothing for).
    /// Log: [KlocekView] PASS / FAIL and "[KlocekView] done".
    /// </summary>
    public partial class NetSession
    {
        private IEnumerator KlocekViewTest()
        {
            string dir = ArgOr("-testklocekview", Path.Combine(Application.persistentDataPath, "testklocekview"));
            if (dir.StartsWith("-")) dir = Path.Combine(Application.persistentDataPath, "testklocekview");
            Directory.CreateDirectory(dir);
            KlocekLookStore.PathOverride = Path.Combine(dir, "look.bin");
            if (File.Exists(KlocekLookStore.PathOverride)) File.Delete(KlocekLookStore.PathOverride);
            _wrTag = "KlocekView";

            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || LobbyWardrobe.Instance == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(3f);

            var me = NetPlayer.Local;
            var w = LobbyWardrobe.Instance;
            Vector3 stand = w.StandWorld;
            me.TeleportLocal(stand + w.Forward * 0.9f, w.StandYaw + 180f);
            me.Motor.SetLook(w.StandYaw + 180f, -8f);
            yield return new WaitForSeconds(1f);
            me.RequestWardrobeRpc(true);
            float t0 = Time.time;
            while (!WardrobeEditor.IsOpen && Time.time - t0 < 5f) yield return null;
            WrCheck(WardrobeEditor.IsOpen, "editor opened");
            yield return new WaitForSeconds(0.8f);
            WrCheck(me.ModelVar.Value == CharacterModels.Klocek, "host is a Klocek");
            var ed = WardrobeEditor.Instance;
            for (int s = 0; s < KlocekWear.SlotCount; s++) ed.PickItem((WearSlot)s, 0);
            ed.TurnTo(0f);
            me.WardrobeFocusRpc((sbyte)WardrobeFocus.Browse);
            yield return new WaitForSeconds(1.5f);
            Vector3 c = me.transform.position;
            Vector3 f = w.Forward;
            string[] names = { "przod", "przod_lewo", "lewo", "tyl_lewo", "tyl", "tyl_prawo", "prawo", "przod_prawo" };
            for (int k = 0; k < 8; k++)
            {
                ed.TurnTo(k * 45f); // turns the character, the camera stays in front of the wardrobe
                yield return new WaitForSeconds(0.6f);
                WearShot(dir, $"strony/gola_{k}_{names[k]}", c + f * 4.6f + Vector3.up * 1.2f, c + Vector3.up * 0.95f, 34f, 640);
            }
            // An outfit: hard hat, hi-vis vest, work trousers, boots.
            ed.PickItem(WearSlot.Head, 8);
            ed.PickItem(WearSlot.Torso, 2);
            ed.PickItem(WearSlot.Legs, 6);
            ed.PickItem(WearSlot.Feet, 3);
            yield return new WaitForSeconds(0.6f);
            for (int k = 0; k < 8; k++)
            {
                ed.TurnTo(k * 45f); // turns the character, the camera stays in front of the wardrobe
                yield return new WaitForSeconds(0.6f);
                WearShot(dir, $"strony/stroj_{k}_{names[k]}", c + f * 4.6f + Vector3.up * 1.2f, c + Vector3.up * 0.95f, 34f, 640);
            }
            ed.Exit();
            yield return new WaitForSeconds(1.5f);
            WrCheck(!WardrobeEditor.IsOpen, "editor closed");

            // The mirror, as a player stands before it (first-person body).
            var mirror = FindFirstObjectByType<PlanarMirror>();
            WrCheck(mirror != null, "lobby mirror found");
            if (mirror != null)
            {
                Vector3 mp = mirror.transform.position;
                me.TeleportLocal(new Vector3(mp.x + 0.4f, 0.02f, mp.z + 2.3f), 180f);
                me.Motor.SetLook(200f, -5f);
                yield return new WaitForSeconds(2.5f);
                Shot(dir, "lustro_stroj");
                yield return new WaitForSeconds(0.5f);
                int before = PlanarMirror.RenderCount;
                yield return new WaitForSeconds(0.5f);
                WrCheck(PlanarMirror.RenderCount > before, $"mirror rendering ({PlanarMirror.RenderCount - before} renders in 0.5 s)");
            }
            Debug.Log($"[KlocekView] done pass={_wrPass} fail={_wrFail}");
        }
    }
}
