using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Group frame of the group emotes (<see cref="GroupFormation"/>): this body's slot, the count, the bodies of the
    /// neighbours (left / right - conga: front / behind, toss: left = the leader) and the formation (centre, yaw) in
    /// world space. All bodies run the same server clock. Contacts are read from the neighbours' actual torsos on
    /// this peer, so hands land on shoulders / in hands even when a body stands a few cm off its spot; a missing
    /// neighbour (end of the row, the bodies of a picture) falls back to the ideal spot of that slot.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        int groupSlot, groupCount = 1;
        BlockyCharacter groupLeft, groupRight;
        Vector3 groupCenter;
        float groupYaw;

        /// <summary>Group emotes: slot / count, neighbours (null = none) and the formation (world centre, yaw).</summary>
        public void SetEmoteGroup(int slot, int count, BlockyCharacter left, BlockyCharacter right, Vector3 center, float yaw)
        {
            groupSlot = slot;
            groupCount = Mathf.Max(1, count);
            groupLeft = left;
            groupRight = right;
            groupCenter = center;
            groupYaw = yaw;
        }

        bool GroupLead => groupSlot == 0;

        /// <summary>Ideal root (world) of a slot of the current formation.</summary>
        Vector3 SlotRootWorld(int slot, out Quaternion rot)
        {
            GroupFormation.Spot(emoteId, slot, groupCount, groupCenter, groupYaw, out var pos, out float face);
            rot = Quaternion.Euler(0f, face, 0f);
            pos.y = transform.position.y;
            return pos;
        }

        /// <summary>
        /// A neighbour's torso-space point (origin at the hips, +Z = their front) in this root's space: from the actual
        /// body when there is one, else from the ideal spot of <paramref name="slot"/> (standing upright).
        /// </summary>
        Vector3 NeighbourTorso(BlockyCharacter who, int slot, Vector3 local)
        {
            if (who != null && who.Torso != null) return transform.InverseTransformPoint(who.Torso.TransformPoint(local));
            if (slot < 0) return transform.InverseTransformPoint(transform.TransformPoint(BlockyCharacter.PelvisRest + local));
            Vector3 root = SlotRootWorld(slot, out var rot);
            return transform.InverseTransformPoint(root + rot * (BlockyCharacter.PelvisRest + local));
        }

        /// <summary>Slot indices of the neighbours in the current formation (-1 = none).</summary>
        void GroupNeighbourSlots(out int left, out int right) =>
            GroupFormation.Neighbours(emoteId, groupSlot, groupCount, out left, out right);

        /// <summary>Upright stance turned to the formation's facing for this slot (a root a little off turns the hips).</summary>
        CharacterPose GroupStance(in CharacterPose b)
        {
            var p = Stance(b);
            SlotRootWorld(groupSlot, out var rot);
            Vector3 f = transform.InverseTransformDirection(rot * Vector3.forward);
            float err = Mathf.Clamp(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, -35f, 35f);
            p.Pelvis = Quaternion.Euler(0f, err, 0f);
            return p;
        }

        /// <summary>Yaw (degrees, root space) of the formation's facing for this slot - for feet and pose offsets.</summary>
        float GroupFaceErr()
        {
            SlotRootWorld(groupSlot, out var rot);
            Vector3 f = transform.InverseTransformDirection(rot * Vector3.forward);
            return Mathf.Clamp(Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, -35f, 35f);
        }

        /// <summary>Both soles (formation-facing space: +Z = the slot's facing) turned by the facing error.</summary>
        void GroupFeet(ref CharacterPose p, Vector3 r, Vector3 l)
        {
            var q = Quaternion.Euler(0f, GroupFaceErr(), 0f);
            FeetAt(ref p, q * r, q * l, q * Vector3.forward);
        }

        /// <summary>Hand target in root space with an elbow pole given in torso space.</summary>
        static void ArmTo(ref CharacterPose p, int arm, Vector3 rootTarget, Vector3 torsoPole) =>
            p.SolveArm(arm, rootTarget, p.TorsoRoot * torsoPole);

        /// <summary>Beat helpers: index and phase (0..1) of the beat at <paramref name="t"/>.</summary>
        static int BeatAt(float t, out float f)
        {
            float bt = t / EmoteTimeline.GroupBeat;
            int i = Mathf.FloorToInt(bt);
            f = bt - i;
            return i;
        }
    }
}
