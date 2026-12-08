using System.Collections;
using HideAndSeek.Characters;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// -testlobbyphone (host, optionally + a client): in the lobby the host rings the phone, walks up, answers it
    /// (prompt, holder, hand), stays on the line, hangs up with the request, lifts it again without a ring (dial tone),
    /// walks off until the cord pulls it out of the hand. A client logs what it sees of the host. -phoneshots &lt;dir&gt; = PNGs
    /// (close-ups of the phone, the host from the side with the handset at the ear, first person).
    /// </summary>
    public partial class NetSession
    {
        /// <summary>
        /// -testphonecalls (host): answers the ringing phone over and over (8 calls) and logs which recording came,
        /// when the handset went back by itself after it ended and whether it left the hand - checks the shuffled order
        /// (every recording once per round) and the automatic hang-up.
        /// </summary>
        private IEnumerator PhoneCallsTest()
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || LobbyPhone.Instance == null || !mm.IsServer) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(2f);
            var me = NetPlayer.Local;
            var phone = LobbyPhone.Instance;
            Vector3 cradle = phone.CradleWorld;
            me.Motor.Teleport(new Vector3(cradle.x + 0.15f, 0f, cradle.z + 0.85f), 180f);
            yield return new WaitForSeconds(0.5f);
            var mine = me.Actions as BlockyCharacterActions;
            var order = new System.Text.StringBuilder();
            for (int call = 0; call < 8; call++)
            {
                mm.ServerRingLobbyPhone();
                yield return new WaitForSeconds(1.5f);
                me.RequestLobbyPhoneRpc(true);
                float t0 = Time.time;
                while (mm.LobbyPhoneHolder.Value == MatchManager.NoLobbyPhoneHolder && Time.time - t0 < 3f) yield return null;
                short clip = mm.LobbyPhoneClip.Value;
                var rec = LobbyPhoneAudio.Clip(clip);
                double at = mm.LobbyPhoneCallAt.Value;
                yield return new WaitForSeconds(1.2f);
                bool held = mine != null && mine.HandsetInHand;
                while (mm.LobbyPhoneHolder.Value != MatchManager.NoLobbyPhoneHolder && Time.time - t0 < 40f) yield return null;
                double after = mm.Now - at;
                yield return new WaitForSeconds(1.2f);
                Debug.Log($"[PhoneCalls] call {call + 1}: recording {clip} ({LobbyPhoneAudio.ClipName(clip)}, {(rec != null ? rec.length : 0f):0.00} s) held={held} back on the hook after {after:0.00} s, inHand now={(mine != null && mine.HandsetInHand)}");
                order.Append(LobbyPhoneAudio.ClipName(clip)).Append(' ');
            }
            Debug.Log("[PhoneCalls] order: " + order);
            Debug.Log("[PhoneCalls] done");
        }

        /// <summary>
        /// -testphonecallback (host): the phone must stay silent until somebody lifts the handset and puts it back,
        /// then ring 7-30 s later; an answered call that ends arms the next call-back, an unanswered ring arms nothing.
        /// PASS / FAIL lines in the log (<c>[PhoneCallback]</c>).
        /// </summary>
        private IEnumerator PhoneCallbackTest()
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || LobbyPhone.Instance == null || !mm.IsServer) { mm = MatchManager.Instance; yield return null; }
            var me = NetPlayer.Local;
            Vector3 cradle = LobbyPhone.Instance.CradleWorld;
            me.Motor.Teleport(new Vector3(cradle.x + 0.15f, 0f, cradle.z + 0.85f), 180f);
            void Check(string what, bool ok) => Debug.Log($"[PhoneCallback] {(ok ? "PASS" : "FAIL")} {what}");

            // 1. Nobody touched it: silent.
            float quiet = float.TryParse(ArgOr("-phonequiet", "40"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float q) ? q : 40f;
            float t0 = Time.time;
            bool rang = false;
            while (Time.time - t0 < quiet) { rang |= mm.LobbyPhoneRinging.Value; yield return null; }
            Check($"silent for {quiet:0} s untouched (callbackIn={mm.LobbyPhoneCallbackIn:0.0})", !rang && mm.LobbyPhoneCallbackIn < 0f);

            for (int round = 0; round < 3; round++)
            {
                // 2. Lift (dial tone) and put back: it calls back in 7-30 s.
                me.RequestLobbyPhoneRpc(true);
                yield return new WaitForSeconds(1.5f);
                Check($"round {round}: lifted without a ring = dial tone (clip={mm.LobbyPhoneClip.Value})", mm.LobbyPhoneHolder.Value == me.NetworkObjectId && mm.LobbyPhoneClip.Value == -1);
                me.RequestLobbyPhoneRpc(false);
                yield return new WaitForSeconds(0.3f);
                float planned = mm.LobbyPhoneCallbackIn;
                double hungAt = mm.Now;
                while (!mm.LobbyPhoneRinging.Value && mm.Now - hungAt < 35.0) yield return null;
                double waited = mm.Now - hungAt + 0.3;
                Check($"round {round}: rang {waited:0.0} s after the hang-up (planned {planned:0.0})",
                    mm.LobbyPhoneRinging.Value && waited >= MatchManager.LobbyPhoneCallbackMin - 0.1 && waited <= MatchManager.LobbyPhoneCallbackMax + 0.5);
                if (round == 0)
                {
                    // 3. Answer it: a recording; when it is over the handset goes back and the next call-back is armed.
                    yield return new WaitForSeconds(1.5f);
                    me.RequestLobbyPhoneRpc(true);
                    yield return new WaitForSeconds(1f);
                    Check($"answered: recording {mm.LobbyPhoneClip.Value} ({LobbyPhoneAudio.ClipName(mm.LobbyPhoneClip.Value)})", mm.LobbyPhoneClip.Value >= 0 || LobbyPhoneAudio.ClipCount == 0);
                    yield return new WaitForSeconds(2f);
                    me.RequestLobbyPhoneRpc(false);
                    yield return new WaitForSeconds(0.3f);
                    Check($"hung up mid-call: call-back armed ({mm.LobbyPhoneCallbackIn:0.0} s)", mm.LobbyPhoneCallbackIn >= 0f);
                    hungAt = mm.Now;
                    while (!mm.LobbyPhoneRinging.Value && mm.Now - hungAt < 35.0) yield return null;
                    Check($"rang again {(mm.Now - hungAt + 0.3):0.0} s after the call", mm.LobbyPhoneRinging.Value);
                }
                // 4. Nobody answers: it rings out and then stays silent.
                double ringAt = mm.Now;
                while (mm.LobbyPhoneRinging.Value && mm.Now - ringAt < 45.0) yield return null;
                yield return new WaitForSeconds(0.5f);
                Check($"round {round}: rang out after {(mm.Now - ringAt):0.0} s, nothing planned (callbackIn={mm.LobbyPhoneCallbackIn:0.0})", !mm.LobbyPhoneRinging.Value && mm.LobbyPhoneCallbackIn < 0f);
                if (round == 2)
                {
                    t0 = Time.time;
                    rang = false;
                    while (Time.time - t0 < 35f) { rang |= mm.LobbyPhoneRinging.Value; yield return null; }
                    Check("silent for 35 s after an unanswered ring", !rang);
                }
            }
            Debug.Log("[PhoneCallback] done");
        }

        private IEnumerator LobbyPhoneTest()
        {
            MatchManager mm = null;
            while (mm == null || mm.Phase.Value != MatchPhase.Lobby || NetPlayer.Local == null || LobbyPhone.Instance == null) { mm = MatchManager.Instance; yield return null; }
            yield return new WaitForSeconds(3f);
            var me = NetPlayer.Local;
            var phone = LobbyPhone.Instance;
            string dir = ArgOr("-phoneshots", "");
            string Line() => $"holder={(mm.LobbyPhoneHolderPlayer != null ? mm.LobbyPhoneHolderPlayer.Nick : "-")} ringing={mm.LobbyPhoneRinging.Value} clip={mm.LobbyPhoneClip.Value} t={(mm.Now - mm.LobbyPhoneCallAt.Value):0.0} recordings={LobbyPhoneAudio.ClipCount}";
            if (!NetworkManager.Singleton.IsServer)
            {
                for (int i = 0; i < 16; i++)
                {
                    yield return new WaitForSeconds(1.5f);
                    var h = mm.LobbyPhoneHolderPlayer;
                    var bca = h != null ? h.Actions as BlockyCharacterActions : null;
                    Debug.Log($"[PhoneWatch] {Line()} inHand={(bca != null && bca.HandsetInHand)}");
                }
                yield break;
            }
            Vector3 cradle = phone.CradleWorld;
            Debug.Log($"[PhoneTest] built: cradle={cradle} gland={phone.GlandWorld} {Line()}");
            CamShot(dir, "phone_close", cradle + new Vector3(0.25f, 0.25f, 0.55f), cradle + new Vector3(0f, -0.05f, 0f));
            CamShot(dir, "phone_table", cradle + new Vector3(-0.6f, 0.55f, 1.6f), cradle + new Vector3(0f, -0.35f, 0f));
            CamShot(dir, "phone_dial", cradle + new Vector3(0.02f, 0.12f, 0.28f), cradle + new Vector3(0f, -0.06f, 0.06f));

            // Ring, walk up, look at it.
            mm.ServerRingLobbyPhone();
            Vector3 stand = new Vector3(cradle.x + 0.15f, 0f, cradle.z + 0.85f);
            me.Motor.Teleport(stand, 180f);
            yield return new WaitForSeconds(0.4f);
            Vector3 to = phone.AimPoint - (me.transform.position + Vector3.up * 1.62f);
            me.Motor.SetLook(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return new WaitForSeconds(1.2f);
            var lpc = LocalPlayerController.Instance;
            Debug.Log($"[PhoneTest] ringing prompt={lpc.Prompt} '{lpc.PromptText}' {Line()}");
            Shot(dir, "fp_ringing");
            yield return new WaitForSeconds(0.3f);

            // Answer.
            me.RequestLobbyPhoneRpc(true);
            yield return new WaitForSeconds(0.55f);
            Shot(dir, "fp_lift");
            yield return new WaitForSeconds(1.2f);
            var mine = me.Actions as BlockyCharacterActions;
            Debug.Log($"[PhoneTest] answered: {Line()} inHand={(mine != null && mine.HandsetInHand)} emoteFree={EmoteRules.Free(me, out _)}");
            Shot(dir, "fp_call");
            // Turn round (the cord lets him) so the cameras are not in the wall.
            me.Motor.SetLook(0f, 0f);
            yield return new WaitForSeconds(0.5f);
            me.SetCinematicBody(true);
            yield return null;
            Vector3 c = me.transform.position;
            Vector3 f = me.transform.forward, r = me.transform.right;
            CamShot(dir, "tpp_call_right", c + r * 1.3f + f * 0.25f + Vector3.up * 1.75f, c + Vector3.up * 1.6f);
            CamShot(dir, "tpp_call_front", c + f * 1.6f + r * 0.4f + Vector3.up * 1.7f, c + Vector3.up * 1.5f);
            CamShot(dir, "tpp_call_close", c + r * 0.75f + f * 0.45f + Vector3.up * 1.8f, c + r * 0.25f + Vector3.up * 1.65f);
            me.SetCinematicBody(false);
            yield return new WaitForSeconds(3f);
            Debug.Log($"[PhoneTest] on the line: {Line()}");

            // Hang up.
            me.RequestLobbyPhoneRpc(false);
            yield return new WaitForSeconds(1.2f);
            Debug.Log($"[PhoneTest] hung up: {Line()} inHand={(mine != null && mine.HandsetInHand)}");
            CamShot(dir, "phone_after", cradle + new Vector3(0.25f, 0.25f, 0.55f), cradle + new Vector3(0f, -0.05f, 0f));

            // Lift without a ring = dial tone; then walk off until the cord pulls it out of the hand.
            me.RequestLobbyPhoneRpc(true);
            yield return new WaitForSeconds(1.5f);
            Debug.Log($"[PhoneTest] lifted (no ring): {Line()}");
            for (int i = 1; i <= 8; i++)
            {
                me.Motor.Teleport(stand + new Vector3(0f, 0f, 0.35f * i), 0f);
                yield return new WaitForSeconds(0.35f);
                if (i == 4)
                {
                    me.SetCinematicBody(true);
                    CamShot(dir, "tpp_cord_stretched", me.transform.position + new Vector3(2.2f, 1.6f, 0.2f), (me.transform.position + cradle) * 0.5f + Vector3.up * 0.6f);
                    me.SetCinematicBody(false);
                }
                Debug.Log($"[PhoneTest] step {i}: dist={Vector3.Distance(me.transform.position + Vector3.up * 1.2f, phone.GlandWorld):0.00} {Line()}");
            }
            yield return new WaitForSeconds(1f);
            Debug.Log($"[PhoneTest] done: {Line()}");
        }
    }
}
