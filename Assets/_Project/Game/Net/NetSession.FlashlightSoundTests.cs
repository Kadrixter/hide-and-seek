using System.Collections;
using System.Reflection;
using HideAndSeek.Audio;
using HideAndSeek.Core;
using HideAndSeek.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testflashlightsound (host alone): how loud another player's flashlight click is. World tp garaz, then the host
    /// stands at fixed spots and a lamp (a real <see cref="Flashlight"/> with <see cref="Flashlight.RemoteClick"/>, as on a
    /// remote proxy) is switched on / off 2 m, 6 m, 12 m and 40 m away, right under the floor and one floor down by the
    /// ramp shaft. The mixed output is measured on the AudioListener (<see cref="ListenerTap"/>, peak dBFS against the
    /// background in an equal window). For comparison the old way (the lamp's own source: spatial blend 0.7, log
    /// rolloff to 14 m) at the same spots and the owner's own click. Log: [FlashSnd] PASS / FAIL ..., "[FlashSnd] done".
    /// </summary>
    public partial class NetSession
    {
        private int _fsPass, _fsFail;

        private void FsCheck(bool ok, string what)
        {
            if (ok) _fsPass++;
            else _fsFail++;
            Debug.Log($"[FlashSnd] {(ok ? "PASS" : "FAIL")} {what}");
        }

        /// <summary>Peak dBFS of what the listener hears over 0.6 s after <paramref name="play"/>, and the background peak in an equal window before it.</summary>
        private static IEnumerator FsMeasure(ListenerTap tap, System.Action play, float[] result)
        {
            tap.BeginWindow();
            yield return new WaitForSeconds(0.6f);
            result[0] = tap.WindowPeakDb();
            tap.BeginWindow();
            play();
            yield return new WaitForSeconds(0.6f);
            result[1] = tap.WindowPeakDb();
            yield return new WaitForSeconds(0.3f);
        }

        private IEnumerator FlashlightSoundTest()
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(3f);
            Debug.Log("[FlashSnd] " + mm.ServerConsoleWorld(1));
            while (SceneManager.GetActiveScene().name != GameScene || NetPlayer.Local == null || UI.LoadingScreen.Visible) yield return null;
            yield return new WaitForSeconds(4f);
            GameAudio.MusicVolume = 0f;
            GameAudio.AmbientVolume = 0f;
            var me = NetPlayer.Local;

            AudioListener l = null;
            foreach (var a in FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude)) if (a.isActiveAndEnabled) l = a;
            var tap = l != null ? (l.GetComponent<ListenerTap>() ?? l.gameObject.AddComponent<ListenerTap>()) : null;
            if (tap == null) { FsCheck(false, "active AudioListener found"); Debug.Log("[FlashSnd] done"); yield break; }

            // The lamp of "another player": inactive while it is put together, so its Awake sees the audio source.
            var go = new GameObject("FlashSndLamp");
            go.SetActive(false);
            var own = go.AddComponent<AudioSource>();
            own.playOnAwake = false;
            var lamp = go.AddComponent<Flashlight>();
            typeof(Flashlight).GetField("audioSource", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(lamp, own);
            go.SetActive(true);
            lamp.RemoteClick = true;

            // The old way, for comparison: a source set up like the lamp's own one in the Player prefab.
            var oldGo = new GameObject("FlashSndOld");
            var old = oldGo.AddComponent<AudioSource>();
            old.playOnAwake = false;
            old.spatialBlend = 0.7f;
            old.minDistance = 0.6f;
            old.maxDistance = 14f;
            old.rolloffMode = AudioRolloffMode.Logarithmic;
            old.dopplerLevel = 0f;
            var clip = FlashlightProcedural.CreateClickClip(true);

            Vector3 hearA = new Vector3(-30f, 0.02f, 20f), hearB = new Vector3(-41f, 0.02f, -4f);
            var cases = new (string name, Vector3 listener, Vector3 source, int expect)[] // expect: 2 audible, 1 muffled, 0 silent
            {
                ("2 m", hearA, new Vector3(-30f, 1.4f, 22f), 2),
                ("6 m", hearA, new Vector3(-30f, 1.4f, 26f), 2),
                ("12 m", hearA, new Vector3(-30f, 1.4f, 32f), 0),
                ("40 m", hearA, new Vector3(10f, 1.4f, 20f), 0),
                ("floor -1 right below", hearA, new Vector3(-30f, -2.0f, 21f), 0),
                ("floor -1 by the ramp shaft, 3 m", hearB, new Vector3(-41f, -2.0f, -2f), 1),
            };
            var r = new float[2];
            float near = -200f;
            bool on = false;
            foreach (var c in cases)
            {
                me.Motor.Teleport(c.listener, 0f);
                yield return new WaitForSeconds(1.2f);
                Vector3 cam = me.Camera.transform.position;
                float dist = Vector3.Distance(cam, c.source);

                lamp.transform.position = c.source;
                yield return FsMeasure(tap, () => { on = !on; lamp.SetOn(on, true); }, r);
                float bgNew = r[0], dbNew = r[1];
                oldGo.transform.position = c.source;
                yield return FsMeasure(tap, () => old.PlayOneShot(clip, 0.55f), r);
                float bgOld = r[0], dbOld = r[1];
                float riseNew = dbNew - bgNew, riseOld = dbOld - bgOld;
                if (c.expect == 2 && near < -199f) near = dbNew;

                bool ok = c.expect == 2 ? riseNew > 10f : c.expect == 0 ? riseNew < 1.5f : riseNew > 1f && dbNew < near - 12f;
                FsCheck(ok, $"{c.name} (distance {dist:0.0} m, floors L{FloorAcoustics.ListenerFloor(cam.y)}/S{FloorAcoustics.SourceFloor(c.source.y)}): " +
                            $"new peak {dbNew:0.0} dBFS (background {bgNew:0.0}, +{riseNew:0.0} dB); old {dbOld:0.0} dBFS (+{riseOld:0.0} dB); " +
                            $"expected {(c.expect == 2 ? "audible" : c.expect == 1 ? "muffled, >12 dB under 2 m" : "silent")}");
            }

            // The owner's own click: 2D, as before.
            if (me.Flashlight != null)
            {
                bool was = me.Flashlight.IsOn;
                yield return FsMeasure(tap, () => me.Flashlight.SetOn(!was, true), r);
                me.Flashlight.SetOn(was, false);
                FsCheck(r[1] - r[0] > 10f && !me.Flashlight.RemoteClick, $"own lamp: peak {r[1]:0.0} dBFS (background {r[0]:0.0}), 2D at the owner");
            }

            Destroy(go);
            Destroy(oldGo);
            Destroy(clip);
            Debug.Log($"[FlashSnd] result: {_fsPass} PASS, {_fsFail} FAIL");
            Debug.Log("[FlashSnd] done");
        }
    }
}
