using HideAndSeek.Core;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Server side of the drift track's go-karts (<see cref="LobbyKart"/>, <see cref="DriftTrack"/>): one driver per
    /// kart, one kart per player. E next to a free kart (living player in the lobby, not busy / seated / at the arcade
    /// / holding the fork / at a board game, within 3 m) gets in; E again gets out and the kart stays where it stopped
    /// (on the pad, else back in its slot). A driver is put out when he leaves, dies, gets busy or sits down somewhere;
    /// a kart goes back in its slot (its epoch + 1) when a round starts, when its driver asks (R / stuck) or when it
    /// ends up off the pad.
    /// </summary>
    public partial class MatchManager
    {
        public readonly NetworkVariable<KartsState> KartsVar = new(KartsState.AtSlots(0));

        private System.Action _stepKart;
        private readonly float[] _kartOutSince = NewKartTimers();

        private static float[] NewKartTimers()
        {
            var a = new float[DriftTrackLayout.KartCount];
            for (int i = 0; i < a.Length; i++) a[i] = -1f;
            return a;
        }

        /// <summary>MatchManager.Update hook (every instance): the track and its karts exist in the lobby scene; server rules.</summary>
        private void UpdateLobbyKart()
        {
            if (InLobbyScene)
            {
                DriftTrack.Ensure();
                LobbyKart.EnsureAll();
                LobbyVan.Ensure(); // the round-start minibus in the paddock (Game/Lobby/Van)
            }
            if (IsServer) ServerKartTick(Phase.Value == MatchPhase.Lobby && InLobbyScene);
        }

        /// <summary>Why <paramref name="p"/> may not get into a kart now (null = he may).</summary>
        public string KartRefusal(NetPlayer p)
        {
            if (p == null) return "nobody";
            if (Phase.Value != MatchPhase.Lobby || !InLobbyScene) return "not in the lobby";
            if (p.Life.Value != LifeState.Alive) return "not alive";
            if (p.Busy.Value) return "busy";
            if (p.Seat.Value >= 0) return "on a seat";
            if (ArcadeCabOf(p.NetworkObjectId) >= 0) return "at the arcade";
            if (ForkHolder.Value == p.NetworkObjectId) return "holds the fork";
            if (MiniSeatOf(p.NetworkObjectId).game >= 0) return "at a board game";
            if (p.BodyCarryBusy) return "carrying";
            if (KartsVar.Value.InKart(p.NetworkObjectId)) return "already in a kart";
            return null;
        }

        [Rpc(SendTo.Server)]
        public void KartRequestRpc(byte kart, bool enter, Vector3 pos, float yaw, RpcParams rpc = default)
        {
            var p = NetPlayer.FindByClient(rpc.Receive.SenderClientId);
            if (p == null || kart >= DriftTrackLayout.KartCount) return;
            var all = KartsVar.Value;
            var s = all.Get(kart);
            if (!enter)
            {
                if (s.Driver != p.NetworkObjectId) return;
                bool inside = LobbyKart.OnPad(pos);
                s.Driver = KartState.Free;
                if (inside) { s.Pos = pos; s.Yaw = Mathf.Repeat(yaw, 360f); }
                else
                {
                    ulong pas = s.Passenger;
                    s = KartState.AtSlot(kart, (byte)(s.Epoch + 1));
                    s.Passenger = pas;
                }
                KartsVar.Value = all.With(kart, s);
                Debug.Log($"[Kart] {p.Nick} got out of kart {kart} at {s.Pos} (on the pad {inside})");
                return;
            }
            string why = s.Driven ? "taken" : KartRefusal(p);
            Vector3 d = p.transform.position - s.Pos;
            if (why == null && (new Vector2(d.x, d.z).magnitude > 3f || Mathf.Abs(d.y) > 1.2f)) why = $"too far ({new Vector2(d.x, d.z).magnitude:0.0} m)";
            if (why != null) { Debug.Log($"[Kart] {p.Nick} cannot get into kart {kart}: {why}"); return; }
            s.Driver = p.NetworkObjectId;
            KartsVar.Value = all.With(kart, s);
            Debug.Log($"[Kart] {p.Nick} gets into kart {kart} at {s.Pos}");
        }

        /// <summary>
        /// The driver (or anybody, when it stands free) puts kart <paramref name="kart"/> back in its slot - or, driven
        /// and on the kart circuit, back onto the road a few metres behind (<see cref="DriftTrackCircuit.Respawn"/>).
        /// </summary>
        [Rpc(SendTo.Server)]
        public void KartResetRpc(byte kart, RpcParams rpc = default)
        {
            var p = NetPlayer.FindByClient(rpc.Receive.SenderClientId);
            if (p == null || kart >= DriftTrackLayout.KartCount) return;
            var s = KartsVar.Value.Get(kart);
            if (s.Driven && s.Driver != p.NetworkObjectId) return;
            // While driven, s.Pos is where the drive began: the kart's live pose is in its driver's pack.
            var drv = s.Driven ? NetPlayer.Find(s.Driver) : null;
            var pk = drv != null ? drv.KartDrive.Value : default;
            bool live = pk.Valid && pk.Index == kart && pk.Epoch == s.Epoch;
            if (live && DriftTrackCircuit.Respawn(pk.Pos, out var at, out float yaw))
            {
                // On the circuit: back onto the road where it went wrong, not all the way to the paddock.
                var all = KartsVar.Value;
                var put = KartState.AtSlot(kart, (byte)(s.Epoch + 1));
                put.Driver = s.Driver;
                put.Passenger = s.Passenger;
                put.Pos = at;
                put.Yaw = Mathf.Repeat(yaw, 360f);
                KartsVar.Value = all.With(kart, put);
                Debug.Log($"[Kart] kart {kart} back on the circuit at {at} (asked by {p.Nick}), epoch {put.Epoch}");
                return;
            }
            ServerKartToSlot(kart, s.Driver, "asked by " + p.Nick);
        }

        private void ServerKartToSlot(int kart, ulong driver, string why, bool keepPassenger = true)
        {
            var all = KartsVar.Value;
            var s = KartState.AtSlot(kart, (byte)(all.Get(kart).Epoch + 1));
            s.Driver = driver;
            if (keepPassenger) s.Passenger = all.Get(kart).Passenger;
            KartsVar.Value = all.With(kart, s);
            Debug.Log($"[Kart] kart {kart} back in its slot ({why}), epoch {s.Epoch}");
        }

        /// <summary>The two-seater's passenger leaves / dies / gets busy / sits elsewhere: his seat is freed. True = changed.</summary>
        private bool ServerPassengerOut(int i, KartState s)
        {
            var p = NetPlayer.Find(s.Passenger);
            string why = !DriftTrackLayout.IsDuo(i) ? "not a two-seater" : p == null || !p.IsSpawned ? "left" : p.Life.Value != LifeState.Alive ? "not alive"
                : p.Busy.Value ? "busy" : p.Seat.Value >= 0 ? "sat down" : ArcadeCabOf(p.NetworkObjectId) >= 0 ? "at the arcade" : null;
            if (why == null) return false;
            s.Passenger = KartState.Free;
            KartsVar.Value = KartsVar.Value.With(i, s);
            Debug.Log($"[Kart] passenger of kart {i} put out ({why})");
            return true;
        }

        /// <summary>E at a two-seater's right seat (<paramref name="enter"/>) or E while riding in it (get out).</summary>
        [Rpc(SendTo.Server)]
        public void KartPassengerRpc(byte kart, bool enter, RpcParams rpc = default)
        {
            var p = NetPlayer.FindByClient(rpc.Receive.SenderClientId);
            if (p == null || kart >= DriftTrackLayout.KartCount || !DriftTrackLayout.IsDuo(kart)) return;
            var all = KartsVar.Value;
            var s = all.Get(kart);
            if (!enter)
            {
                if (s.Passenger != p.NetworkObjectId) return;
                s.Passenger = KartState.Free;
                KartsVar.Value = all.With(kart, s);
                Debug.Log($"[Kart] {p.Nick} got out of kart {kart} (passenger)");
                return;
            }
            // Where the kart is now: the driver's live pose while driven, else where it stands.
            Vector3 at = s.Pos;
            var drv = s.Driven ? NetPlayer.Find(s.Driver) : null;
            var pk = drv != null ? drv.KartDrive.Value : default;
            if (pk.Valid && pk.Index == kart && pk.Epoch == s.Epoch) at = pk.Pos;
            string why = s.Carries ? "taken" : KartRefusal(p);
            Vector3 d = p.transform.position - at;
            if (why == null && (new Vector2(d.x, d.z).magnitude > 3.2f || Mathf.Abs(d.y) > 1.2f)) why = $"too far ({new Vector2(d.x, d.z).magnitude:0.0} m)";
            if (why != null) { Debug.Log($"[Kart] {p.Nick} cannot ride in kart {kart}: {why}"); return; }
            s.Passenger = p.NetworkObjectId;
            KartsVar.Value = all.With(kart, s);
            Debug.Log($"[Kart] {p.Nick} rides in kart {kart} as the passenger");
        }

        private void ServerKartTick(bool lobby)
        {
            for (int i = 0; i < DriftTrackLayout.KartCount; i++)
            {
                var s = KartsVar.Value.Get(i);
                if (!lobby)
                {
                    // Round (or another scene): nobody drives, the karts wait in their slots for the next lobby.
                    if (s.Driven || s.Carries || (s.Pos - DriftTrackLayout.KartSlot(i)).sqrMagnitude > 1e-4f || Mathf.Abs(Mathf.DeltaAngle(s.Yaw, DriftTrackLayout.KartSlotYaw)) > 0.1f)
                        ServerKartToSlot(i, KartState.Free, "not the lobby", false);
                    continue;
                }
                if (s.Carries && ServerPassengerOut(i, s)) continue;
                if (s.Driven)
                {
                    var p = NetPlayer.Find(s.Driver);
                    string why = p == null || !p.IsSpawned ? "left" : p.Life.Value != LifeState.Alive ? "not alive" : p.Busy.Value ? "busy"
                        : p.Seat.Value >= 0 ? "sat down" : ArcadeCabOf(p.NetworkObjectId) >= 0 ? "at the arcade" : null;
                    if (why != null)
                    {
                        var pk = p != null ? p.KartDrive.Value : default;
                        bool use = pk.Valid && pk.Index == i && pk.Epoch == s.Epoch && LobbyKart.OnPad(pk.Pos);
                        s.Driver = KartState.Free;
                        if (use) { s.Pos = pk.Pos; s.Yaw = pk.YawDeg; }
                        KartsVar.Value = KartsVar.Value.With(i, s);
                        Debug.Log($"[Kart] driver of kart {i} put out ({why}), kart at {s.Pos}");
                        continue;
                    }
                    // The driver's kart off the pad for half a second: back in its slot (he stays in).
                    var pack = p.KartDrive.Value;
                    bool outside = pack.Valid && pack.Index == i && pack.Epoch == s.Epoch && !LobbyKart.OnPad(pack.Pos);
                    if (!outside) _kartOutSince[i] = -1f;
                    else if (_kartOutSince[i] < 0f) _kartOutSince[i] = Time.time;
                    else if (Time.time - _kartOutSince[i] > 0.5f) { _kartOutSince[i] = -1f; ServerKartToSlot(i, s.Driver, "off the pad"); }
                    continue;
                }
                if (!LobbyKart.OnPad(s.Pos)) ServerKartToSlot(i, KartState.Free, "parked off the pad");
            }
        }
    }
}
