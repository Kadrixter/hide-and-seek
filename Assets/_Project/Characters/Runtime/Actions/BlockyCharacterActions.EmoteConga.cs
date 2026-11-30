using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Conga (group): one behind the other, both hands on the shoulders of the one in front, an 8-beat loop at 120 bpm
    /// - step, step, step, kick to the right, step, step, step, kick to the left - the hips swing to the kick side.
    /// The leader in front has nobody to hold: the right hand swings a lasso over the head, the left fist on the hip.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        CharacterPose CongaPose(in CharacterPose b, float t)
        {
            var p = GroupStance(b);
            float tl = Mathf.Repeat(t, EmoteTimeline.CongaPeriod);
            int beat = BeatAt(tl, out float f);
            bool kickBeat = (beat & 3) == 3;
            float side = beat < 4 ? 1f : -1f; // kick to the right in the first half
            float bounce = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * f);
            float kick = kickBeat ? Hump(f, 0.05f, 0.95f) : 0f;
            // Hips: travel towards the side of the coming kick over the three steps, back on the kick.
            float swing = Mathf.Sin(Mathf.PI * Mathf.Repeat(tl, 2f) / 2f) * side;
            p.PelvisPos += new Vector3(0.045f * swing, -0.04f * bounce - 0.015f, 0f);
            p.Pelvis = p.Pelvis * Quaternion.Euler(0f, 0f, -5f * swing);
            p.Torso = Quaternion.Euler(7f + 2f * bounce, 0f, 6f * swing - 8f * kick * side);
            p.Head = Quaternion.Euler(-6f + 5f * bounce, 8f * swing, 0f);

            // Feet: the three steps lift right, left, right (mirrored in the second half), the kick goes out to the side.
            Vector3 fr = FootR, fl = FootL;
            if (!kickBeat)
            {
                bool rightUp = ((beat & 3) % 2 == 0) == (side > 0f);
                float lift = 0.07f * Hump(f, 0.05f, 0.6f);
                if (rightUp) fr.y += lift; else fl.y += lift;
            }
            else
            {
                Vector3 k = new Vector3(0.34f * side, 0.24f, 0.12f) * kick;
                if (side > 0f) fr += k; else fl += k;
            }
            GroupFeet(ref p, fr, fl);
            Alive(ref p, t, 0.25f);

            GroupNeighbourSlots(out int front, out _);
            if (front < 0)
            {
                // Leader: lasso over the head, fist on the hip.
                float a = tl / EmoteTimeline.GroupBeat * Mathf.PI;
                var lasso = new Vector3(0.18f + 0.14f * Mathf.Cos(a), 1.16f, 0.06f + 0.14f * Mathf.Sin(a));
                Arm(ref p, 0, lasso, new Vector3(1f, -0.2f, -0.3f));
                Arm(ref p, 1, new Vector3(-0.3f, 0.1f, 0.1f), new Vector3(-1f, 0f, -0.6f));
                return p;
            }
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                // On top of the front body's shoulder, slightly behind it (the fist rests on it).
                Vector3 shoulder = arm == 0 ? BlockyCharacter.ShoulderRightRest : BlockyCharacter.ShoulderLeftRest;
                Vector3 c = NeighbourTorso(groupLeft, front, shoulder + new Vector3(-0.06f * sx, 0.07f, -0.2f));
                ArmTo(ref p, arm, c, new Vector3(sx, -0.6f, -0.3f));
            }
            return p;
        }
    }
}
