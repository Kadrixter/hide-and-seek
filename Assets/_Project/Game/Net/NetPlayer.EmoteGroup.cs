using HideAndSeek.Characters;
using HideAndSeek.Game.UI;
using Unity.Netcode;
using UnityEngine;

namespace HideAndSeek.Game.Net
{
    /// <summary>
    /// Group emotes on a player: the server writes <see cref="GroupVar"/> (<see cref="GroupDances"/>); the owner asks
    /// to start / join / leave, walks to the own spot of the formation and stops on WASD like any emote. Every peer
    /// shows the dance once the body stands at its spot (hysteresis, so walking in shows a walk, not a dancing slide),
    /// on the server clock of the group, with the neighbours' bodies for the contacts.
    /// </summary>
    public partial class NetPlayer
    {
        public readonly NetworkVariable<GroupEmotePack> GroupVar = new();

        private bool _groupStopSent, _groupOnSpot;
        private ushort _groupArmed;

        /// <summary>Owner: starts group emote <paramref name="id"/> as its leader (others can join with E).</summary>
        public bool StartGroupEmote(EmoteId id)
        {
            if (!IsOwner || !IsSpawned || !Emotes.IsGroup(id) || Emotes.Get(id) == null) return false;
            if (!EmoteRules.Free(this, out var why)) { if (!string.IsNullOrEmpty(why)) GameHud.Toast(why, 2f); return false; }
            if (EmoteVar.Value.Id != 0) EmoteVar.Value = default;
            if (PairVar.Value.Active && !_pairStopSent) { _pairStopSent = true; StopPairEmoteRpc(); }
            StartGroupRpc((byte)id);
            ArmEmote();
            GameHud.Toast("Inni gracze obok mogą dołączyć klawiszem E.", 2.6f);
            Debug.Log($"[GroupEmote] {Nick}: starts {id}");
            return true;
        }

        /// <summary>Owner: joins the group <paramref name="dancer"/> is in.</summary>
        public bool JoinGroupEmote(NetPlayer dancer)
        {
            if (!IsOwner || !IsSpawned || dancer == null || !dancer.GroupVar.Value.Active) return false;
            if (!GroupDances.CanJoin(this, dancer, 0f, out var why)) { if (!string.IsNullOrEmpty(why)) GameHud.Toast(why, 2f); return false; }
            if (EmoteVar.Value.Id != 0) EmoteVar.Value = default;
            if (PairVar.Value.Active && !_pairStopSent) { _pairStopSent = true; StopPairEmoteRpc(); }
            JoinGroupRpc(dancer.NetworkObjectId);
            ArmEmote();
            Debug.Log($"[GroupEmote] {Nick}: joins {dancer.Nick}");
            return true;
        }

        [Rpc(SendTo.Server)]
        private void StartGroupRpc(byte idRaw, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;
            var id = (EmoteId)idRaw;
            if (!Emotes.IsGroup(id) || Emotes.Get(id) == null) return;
            if (!EmoteRules.Free(this, out var why)) { ToastRpc(string.IsNullOrEmpty(why) ? "Teraz nie można." : why, 2f); return; }
            if (PairVar.Value.Active) ServerEndPair("group");
            GroupDances.Start(this, id);
        }

        [Rpc(SendTo.Server)]
        private void JoinGroupRpc(ulong dancerId, RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;
            if (PairVar.Value.Active) ServerEndPair("group");
            if (!GroupDances.Join(this, Find(dancerId), out var why) && !string.IsNullOrEmpty(why)) ToastRpc(why, 2.2f);
        }

        [Rpc(SendTo.Server)]
        private void LeaveGroupRpc(RpcParams p = default)
        {
            if (p.Receive.SenderClientId != OwnerClientId) return;
            GroupDances.Leave(this, "stop");
        }

        /// <summary>Owner: leaves the own group once (no-op when not in one).</summary>
        private void LeaveGroupOwner()
        {
            if (!GroupVar.Value.Active || _groupStopSent) return;
            _groupStopSent = true;
            LeaveGroupRpc();
        }

        /// <summary>World spot and facing of this member (from the pack).</summary>
        public bool GroupSpot(out Vector3 spot, out float yaw)
        {
            var g = GroupVar.Value;
            spot = default;
            yaw = 0f;
            if (!g.Active) return false;
            GroupFormation.Spot((EmoteId)g.Id, g.Slot, g.Count, g.Center, g.Yaw, out spot, out yaw);
            spot.y = transform.position.y;
            return true;
        }

        /// <summary>Every peer: the body is at its spot (dancing) - hysteresis 0.24 / 0.42 m.</summary>
        private bool GroupOnSpot()
        {
            if (!GroupSpot(out var spot, out _)) { _groupOnSpot = false; return false; }
            Vector3 d = spot - transform.position;
            float dist = new Vector2(d.x, d.z).magnitude;
            if (_groupOnSpot && dist > 0.42f) _groupOnSpot = false;
            else if (!_groupOnSpot && dist < 0.24f) _groupOnSpot = true;
            return _groupOnSpot;
        }

        /// <summary>Every peer: emote + clock of the group to show on the body (None while walking in).</summary>
        private EmoteId GroupShown(BlockyCharacterActions body, out double start)
        {
            var g = GroupVar.Value;
            start = g.StartAt;
            if (!g.Active || !GroupOnSpot()) return EmoteId.None;
            var left = g.Left != 0 ? Find(g.Left) : null;
            var right = g.Right != 0 ? Find(g.Right) : null;
            body.SetEmoteGroup(g.Slot, g.Count, left != null ? left.Character : null, right != null ? right.Character : null, g.Center, g.Yaw);
            return (EmoteId)g.Id;
        }

        /// <summary>Owner, every frame while in a group: stop checks and the walk to the spot.</summary>
        private void OwnerGroupTick(bool stop, string why)
        {
            var g = GroupVar.Value;
            if (!g.Active) { _groupStopSent = false; _groupArmed = 0; return; }
            if (_groupArmed != g.Group)
            {
                // A new group (or the server put us in one): arm the stop checks fresh.
                _groupArmed = g.Group;
                _groupStopSent = false;
                ArmEmote();
                return;
            }
            if (stop && !_groupStopSent)
            {
                LeaveGroupOwner();
                Debug.Log($"[GroupEmote] {Nick}: stopped ({why})");
                return;
            }
            GroupSpot(out var spot, out float yaw);
            Vector3 to = spot - transform.position;
            to.y = 0f;
            float d = to.magnitude;
            _approachSpot = spot;
            _approachFast = d > 0.8f;
            _approachCmd ??= ApproachCommand;
            bool walk = d > 0.05f;
            if (walk && Motor.CommandProvider == null) Motor.CommandProvider = _approachCmd;
            else if (!walk && Motor.CommandProvider == _approachCmd) Motor.CommandProvider = null;
            // Far: look where we walk; close: turn to the formation's facing.
            float want = d > 0.7f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : yaw;
            float dt = Time.deltaTime;
            Motor.SetLook(Mathf.MoveTowardsAngle(Motor.LookYaw, want, dt * 240f), Mathf.MoveTowards(Motor.LookPitch, 0f, dt * 60f));
        }
    }
}
