using HideAndSeek.Core;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Lobby rotary phone (server side). It never rings by itself: somebody has to lift the handset and put it back
    /// first, then it calls back <see cref="LobbyPhoneCallbackMin"/>-<see cref="LobbyPhoneCallbackMax"/> s later
    /// (<see cref="LobbyPhoneRinging"/>; every hang-up arms the next call, an unanswered ring arms nothing). A player who
    /// picks the handset up while it rings gets the next recording of a shuffled round (<see cref="LobbyPhoneClip"/> = index into
    /// <see cref="LobbyPhoneAudio.Clips"/>; every recording plays once in random order before the next round, never the
    /// same twice in a row; -2 = nobody there: the folder is empty), picking it up when it does not ring gives the dial
    /// tone (-1). When the recording ends the handset goes back on the hook by itself; otherwise the holder hangs up with
    /// E, by walking farther than the cord, by getting busy / down, or the server hangs up a few seconds into the busy tone. Everything the clients need is in the variables (late
    /// joiners seek into the voice from <see cref="LobbyPhoneCallAt"/>).
    /// </summary>
    public partial class MatchManager
    {
        public const ulong NoLobbyPhoneHolder = ulong.MaxValue;
        /// <summary>Ring cadence: bell for <see cref="LobbyPhoneRingOn"/> s out of every <see cref="LobbyPhoneRingCycle"/> s.</summary>
        public const float LobbyPhoneRingOn = 1.25f, LobbyPhoneRingCycle = 4.25f;
        public const int LobbyPhoneRingCycles = 7;
        /// <summary>Seconds from the handset going back on the hook to the phone calling back (random in the range).</summary>
        public const float LobbyPhoneCallbackMin = 7f, LobbyPhoneCallbackMax = 30f;

        public readonly NetworkVariable<ulong> LobbyPhoneHolder = new(NoLobbyPhoneHolder);
        /// <summary>Server time the bell started (ringing while <see cref="LobbyPhoneRinging"/>).</summary>
        public readonly NetworkVariable<double> LobbyPhoneRingAt = new();
        public readonly NetworkVariable<bool> LobbyPhoneRinging = new();
        /// <summary>What is on the line: recording index, -1 dial tone, -2 silence (no recordings).</summary>
        public readonly NetworkVariable<short> LobbyPhoneClip = new(-1);
        /// <summary>Server time the handset was lifted.</summary>
        public readonly NetworkVariable<double> LobbyPhoneCallAt = new();

        private double _lphNextRing = -1;
        private int _lphLastClip = -1;
        private readonly System.Collections.Generic.List<int> _lphBag = new();
        private System.Action _stepLobbyPhone;

        public NetPlayer LobbyPhoneHolderPlayer => LobbyPhoneHolder.Value != NoLobbyPhoneHolder ? NetPlayer.Find(LobbyPhoneHolder.Value) : null;

        /// <summary>The phone works now: lobby phase in the lobby scene.</summary>
        public bool LobbyPhonePhase => Phase.Value == MatchPhase.Lobby && InLobbyScene;

        public bool LobbyPhoneCanHold(NetPlayer p) =>
            p != null && LobbyPhonePhase && p.Life.Value == LifeState.Alive && !p.Busy.Value && p.Seat.Value < 0 && !p.HoldsPaMic && p.BrickColor.Value == 0;

        /// <summary>Server: lift the handset (<paramref name="take"/>) or hang it up.</summary>
        public void ServerLobbyPhone(NetPlayer p, bool take)
        {
            if (!IsServer || p == null) return;
            if (!take)
            {
                if (LobbyPhoneHolder.Value == p.NetworkObjectId) HangUpLobbyPhone("hung up");
                return;
            }
            if (LobbyPhoneHolder.Value != NoLobbyPhoneHolder || !LobbyPhoneCanHold(p) || LobbyPhone.Instance == null) return;
            Vector3 d = p.transform.position - LobbyPhone.Instance.CradleWorld;
            if (new Vector2(d.x, d.z).magnitude > LobbyPhone.TakeRange + 0.45f) return;
            int n = LobbyPhoneAudio.ClipCount;
            short clip = -1;
            if (LobbyPhoneRinging.Value)
            {
                if (n == 0) clip = -2;
                else
                {
                    int c = NextLobbyPhoneClip(n);
                    clip = (short)c;
                    _lphLastClip = c;
                }
            }
            LobbyPhoneRinging.Value = false;
            LobbyPhoneClip.Value = clip;
            LobbyPhoneCallAt.Value = Now;
            LobbyPhoneHolder.Value = p.NetworkObjectId;
            Debug.Log($"[Phone] {p.Nick} picked up ({(clip >= 0 ? "recording " + clip + " " + LobbyPhoneAudio.ClipName(clip) : clip == -1 ? "dial tone" : "nobody there")})");
        }

        /// <summary>The next recording from a shuffled bag: all of them once in random order, then a new shuffle (not starting with the last one).</summary>
        private int NextLobbyPhoneClip(int n)
        {
            _lphBag.RemoveAll(i => i >= n);
            if (_lphBag.Count == 0)
            {
                for (int i = 0; i < n; i++) _lphBag.Add(i);
                for (int i = n - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (_lphBag[i], _lphBag[j]) = (_lphBag[j], _lphBag[i]);
                }
                if (n > 1 && _lphBag[0] == _lphLastClip) (_lphBag[0], _lphBag[n - 1]) = (_lphBag[n - 1], _lphBag[0]);
            }
            int c = _lphBag[0];
            _lphBag.RemoveAt(0);
            return c;
        }

        /// <summary>Server / console: start ringing now.</summary>
        public void ServerRingLobbyPhone()
        {
            if (!IsServer || !LobbyPhonePhase || LobbyPhoneHolder.Value != NoLobbyPhoneHolder) return;
            LobbyPhoneRingAt.Value = Now;
            LobbyPhoneRinging.Value = true;
            _lphNextRing = -1;
            Debug.Log("[Phone] ringing");
        }

        private void HangUpLobbyPhone(string why)
        {
            if (LobbyPhoneHolder.Value == NoLobbyPhoneHolder) return;
            var p = LobbyPhoneHolderPlayer;
            Debug.Log($"[Phone] hung up ({why}){(p != null ? ", was " + p.Nick : "")}");
            LobbyPhoneHolder.Value = NoLobbyPhoneHolder;
            // Put back on the hook: the phone calls back in a moment.
            float wait = Random.Range(LobbyPhoneCallbackMin, LobbyPhoneCallbackMax);
            _lphNextRing = Now + wait;
            Debug.Log($"[Phone] calls back in {wait:0.0} s");
        }

        /// <summary>Seconds to the planned call-back (server), -1 = none planned.</summary>
        public float LobbyPhoneCallbackIn => _lphNextRing < 0 ? -1f : Mathf.Max(0f, (float)(_lphNextRing - Now));

        /// <summary>Every frame on every instance (server: ringing schedule, hanging up).</summary>
        private void UpdateLobbyPhone()
        {
            if (LobbyPhonePhase)
            {
                LobbyPhone.Ensure();
                _ = LobbyPhoneAudio.ClipCount; // load the recordings once, before somebody answers
            }
            if (!IsServer) return;
            if (!LobbyPhonePhase)
            {
                if (LobbyPhoneHolder.Value != NoLobbyPhoneHolder) HangUpLobbyPhone("left the lobby");
                if (LobbyPhoneRinging.Value) LobbyPhoneRinging.Value = false;
                _lphNextRing = -1;
                return;
            }
            double now = Now;
            if (LobbyPhoneRinging.Value && now - LobbyPhoneRingAt.Value > LobbyPhoneRingCycle * LobbyPhoneRingCycles)
            {
                LobbyPhoneRinging.Value = false;
                Debug.Log("[Phone] nobody answered");
                _lphNextRing = -1; // silent until somebody lifts the handset and puts it back again
            }
            if (!LobbyPhoneRinging.Value && LobbyPhoneHolder.Value == NoLobbyPhoneHolder && _lphNextRing >= 0 && now >= _lphNextRing && NetPlayer.All.Count > 0) ServerRingLobbyPhone();

            if (LobbyPhoneHolder.Value == NoLobbyPhoneHolder) return;
            var p = LobbyPhoneHolderPlayer;
            if (p == null) { HangUpLobbyPhone("holder left"); return; }
            if (p.Life.Value != LifeState.Alive || p.Busy.Value || p.Seat.Value >= 0) { HangUpLobbyPhone("holder busy"); return; }
            var phone = LobbyPhone.Instance;
            if (phone != null && Vector3.Distance(p.transform.position + Vector3.up * 1.2f, phone.GlandWorld) > LobbyPhone.MaxReach + 0.3f) { HangUpLobbyPhone("cord pulled out of the hand"); return; }
            // The caller finished: the handset goes back on the hook by itself.
            short clipNow = LobbyPhoneClip.Value;
            var rec = clipNow >= 0 ? LobbyPhoneAudio.Clip(clipNow) : null;
            if (rec != null && now - LobbyPhoneCallAt.Value > LobbyPhoneAudio.PickupGap + rec.length + 0.25) { HangUpLobbyPhone("recording over"); return; }
            // The line went dead a while ago (busy tone): the receiver goes back by itself.
            if (now - LobbyPhoneCallAt.Value > LobbyPhoneAudio.BusyFrom(LobbyPhoneClip.Value) + 7.0) HangUpLobbyPhone("busy line");
        }
    }
}
