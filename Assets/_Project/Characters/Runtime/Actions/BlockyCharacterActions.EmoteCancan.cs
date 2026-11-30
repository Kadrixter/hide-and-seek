using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Cancan (group): a row side by side, each arm over the neighbour's back (hand behind their shoulder), a high kick
    /// on every beat with the legs in turn (the whole row kicks the same leg), on beats 7-8 a hop with both knees up.
    /// The ends of the row put the free fist on the hip.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        CharacterPose CancanPose(in CharacterPose b, float t)
        {
            var p = GroupStance(b);
            float tl = Mathf.Repeat(t, EmoteTimeline.CancanPeriod);
            int beat = BeatAt(tl, out float f);
            bool hop = beat >= 6;
            bool right = (beat & 1) == 0;
            float kick = hop ? 0f : Hump(f, 0.02f, 0.92f);
            float knee = hop ? Hump(f, 0.05f, 0.75f) : 0f;
            float bounce = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * f);
            float sk = right ? 1f : -1f;

            p.PelvisPos += new Vector3(-0.03f * sk * kick, -0.03f * bounce + 0.05f * knee - 0.01f, -0.05f * kick);
            p.Pelvis = p.Pelvis * Quaternion.Euler(-6f * kick, 0f, 4f * sk * kick);
            p.Torso = Quaternion.Euler(-7f * kick + 4f * knee, 0f, -3f * sk * kick);
            p.Head = Quaternion.Euler(-8f * kick + 6f * bounce, 0f, 4f * sk * kick);

            Vector3 fr = FootR, fl = FootL;
            if (!hop)
            {
                // Chamber the knee, then the foot flies up in front (high), back down on the beat.
                float ext = Seg(f, 0.12f, 0.45f) * (1f - Seg(f, 0.6f, 0.92f));
                Vector3 up = Vector3.Lerp(new Vector3(0f, 0.32f, 0.25f), new Vector3(0f, 0.98f, 0.52f), ext) * Mathf.Clamp01(kick * 1.6f);
                if (right) fr += up + new Vector3(-0.03f, 0f, 0f) * ext; else fl += up + new Vector3(0.03f, 0f, 0f) * ext;
            }
            else
            {
                // Both knees: one after the other in the two beats, a stomp at the end of each.
                Vector3 k = new Vector3(0f, 0.3f, 0.22f) * knee;
                if (beat == 6) fr += k; else fl += k;
            }
            GroupFeet(ref p, fr, fl);
            Alive(ref p, t, 0.2f);

            GroupNeighbourSlots(out int left, out int rightN);
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                int n = arm == 0 ? rightN : left;
                var who = arm == 0 ? groupRight : groupLeft;
                if (n < 0)
                {
                    // End of the row: fist on the hip.
                    Arm(ref p, arm, new Vector3(0.31f * sx, 0.12f, 0.08f), new Vector3(sx, 0f, -0.6f));
                    continue;
                }
                // Behind the neighbour's near shoulder blade.
                Vector3 c = NeighbourTorso(who, n, new Vector3(-0.08f * sx, 0.57f, -0.2f));
                ArmTo(ref p, arm, c, new Vector3(sx * 0.4f, -0.4f, -1f));
            }
            return p;
        }
    }
}
