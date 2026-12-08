using HideAndSeek.Characters;
using HideAndSeek.Core;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Lobby wardrobe (server side, model <see cref="LobbyWardrobe"/>): one player at a time edits his Klocek 2.0 look
    /// there. <see cref="WardrobeUser"/> = client id of that player (written only by the server: E at the wardrobe =
    /// enter when free, the editor's close = leave; freed when he disconnects, dies, gets busy, walks off or the round
    /// starts). Entering switches the player to the Klocek 2.0 model (the client asked him first).
    /// <see cref="WardrobeFocusVar"/> = the editor tab (<see cref="WardrobeFocus"/>), so everybody sees him look at his
    /// shoes, fix his hat, etc. Every instance poses the user's body from it.
    /// </summary>
    public partial class MatchManager
    {
        public const ulong NoWardrobeUser = ulong.MaxValue;

        public readonly NetworkVariable<ulong> WardrobeUser = new(NoWardrobeUser);
        public readonly NetworkVariable<sbyte> WardrobeFocusVar = new((sbyte)WardrobeFocus.Browse);

        private System.Action _stepWardrobe;
        private NetPlayer _wardrobePosed;

        /// <summary>The wardrobe works now: lobby phase in the lobby scene.</summary>
        public bool WardrobePhase => Phase.Value == MatchPhase.Lobby && InLobbyScene;

        public NetPlayer WardrobeUserPlayer => WardrobeUser.Value != NoWardrobeUser ? NetPlayer.FindByClient(WardrobeUser.Value) : null;

        /// <summary>Why <paramref name="p"/> cannot use the wardrobe now (null = he can).</summary>
        public string WardrobeBlock(NetPlayer p)
        {
            if (p == null || !WardrobePhase) return "szafa działa tylko w lobby";
            if (p.Life.Value != LifeState.Alive) return "nie teraz";
            if (p.Busy.Value || p.Seat.Value >= 0 || p.HoldsPaMic || p.HoldsLobbyPhone || p.BrickColor.Value != 0) return "najpierw skończ, co robisz";
            if (KartsVar.Value.InKart(p.NetworkObjectId)) return "najpierw wysiądź z gokarta";
            return null;
        }

        /// <summary>Server: <paramref name="p"/> asks to enter (<paramref name="enter"/>) or leave the wardrobe.</summary>
        public void ServerWardrobe(NetPlayer p, bool enter)
        {
            if (!IsServer || p == null) return;
            if (!enter)
            {
                if (WardrobeUser.Value == p.OwnerClientId) ReleaseWardrobe("left");
                return;
            }
            if (WardrobeUser.Value == p.OwnerClientId) return;
            if (WardrobeUser.Value != NoWardrobeUser)
            {
                var u = WardrobeUserPlayer;
                p.WardrobeDeniedRpc(u != null ? u.Nick : "?");
                Debug.Log($"[Wardrobe] {p.Nick} denied: in use by {(u != null ? u.Nick : "?")}");
                return;
            }
            string why = WardrobeBlock(p);
            var w = LobbyWardrobe.Instance;
            if (why == null && w != null)
            {
                Vector3 d = p.transform.position - w.StandWorld;
                if (new Vector2(d.x, d.z).magnitude > LobbyWardrobe.UseRange + 0.5f) why = "podejdź bliżej";
            }
            if (why != null || w == null)
            {
                Debug.Log($"[Wardrobe] {p.Nick} cannot enter: {why ?? "no wardrobe"}");
                return;
            }
            if (p.ModelVar.Value != CharacterModels.Klocek) p.ServerSetModel(CharacterModels.Klocek);
            WardrobeFocusVar.Value = (sbyte)WardrobeFocus.Browse;
            WardrobeUser.Value = p.OwnerClientId;
            Debug.Log($"[Wardrobe] {p.Nick} entered");
        }

        /// <summary>Server: the editor's current tab.</summary>
        public void ServerWardrobeFocus(NetPlayer p, sbyte focus)
        {
            if (!IsServer || p == null || WardrobeUser.Value != p.OwnerClientId) return;
            WardrobeFocusVar.Value = (sbyte)Mathf.Clamp(focus, (int)WardrobeFocus.Browse, (int)WardrobeFocus.Feet);
        }

        private void ReleaseWardrobe(string why)
        {
            if (WardrobeUser.Value == NoWardrobeUser) return;
            var p = WardrobeUserPlayer;
            Debug.Log($"[Wardrobe] released ({why}){(p != null ? ", was " + p.Nick : "")}");
            WardrobeUser.Value = NoWardrobeUser;
        }

        /// <summary>Every frame on every instance: the furniture, the user's pose; server: freeing the wardrobe.</summary>
        private void UpdateWardrobe()
        {
            if (WardrobePhase) LobbyWardrobe.Ensure();

            // Pose: the user's body looks at what he edits; everybody else is back to normal.
            var user = WardrobePhase ? WardrobeUserPlayer : null;
            if (_wardrobePosed != null && _wardrobePosed != user && _wardrobePosed.Actions is BlockyCharacterActions oldA) oldA.WardrobePose = WardrobeFocus.None;
            if (user != null && user.Actions is BlockyCharacterActions a) a.WardrobePose = (WardrobeFocus)WardrobeFocusVar.Value;
            _wardrobePosed = user;

            if (!IsServer || WardrobeUser.Value == NoWardrobeUser) return;
            if (!WardrobePhase) { ReleaseWardrobe("left the lobby"); return; }
            var p = WardrobeUserPlayer;
            if (p == null) { ReleaseWardrobe("user left"); return; }
            if (p.Life.Value != LifeState.Alive || p.Busy.Value || p.Seat.Value >= 0) { ReleaseWardrobe("user busy"); return; }
            var w = LobbyWardrobe.Instance;
            if (w != null)
            {
                Vector3 d = p.transform.position - w.StandWorld;
                if (new Vector2(d.x, d.z).magnitude > LobbyWardrobe.UseRange + 1.5f) ReleaseWardrobe("walked off");
            }
        }
    }
}
