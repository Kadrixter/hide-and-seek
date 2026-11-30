using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Stadium wave (group): a row side by side, everybody waiting low with the hands on the knees; each place in the
    /// row jumps up with both arms flung high 0.22 s after the left neighbour, so the wave runs through the row from
    /// left to right; at the end of the loop the whole row claps twice together.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        CharacterPose StadiumWavePose(in CharacterPose b, float t)
        {
            var p = GroupStance(b);
            float tl = Mathf.Repeat(t, EmoteTimeline.WavePeriod);
            int rank = GroupFormation.RowRank(groupSlot, groupCount);
            float lt = tl - rank * EmoteTimeline.WaveDelay;
            float up = Hump(lt, 0f, EmoteTimeline.WaveRise);
            float upSm = up * up * (3f - 2f * up);
            float clapW = Env(tl, 2.95f, 3.1f, 3.75f, 3.95f);
            float beatPh = Mathf.Repeat(tl, EmoteTimeline.GroupBeat) / EmoteTimeline.GroupBeat;
            float bounce = (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * beatPh)) * (1f - upSm);
            float crouch = (1f - upSm) * (1f - 0.6f * clapW);

            p.PelvisPos += new Vector3(0f, -0.13f * crouch - 0.015f * bounce + 0.06f * upSm, -0.06f * crouch);
            p.Torso = Quaternion.Euler(24f * crouch - 6f * upSm, 0f, 0f);
            p.Head = Quaternion.Euler(-16f * crouch - 10f * upSm, 0f, 0f);
            Vector3 fr = FootR + new Vector3(0.03f, 0.06f * upSm * Hump(up, 0.3f, 1f), 0f);
            Vector3 fl = FootL + new Vector3(-0.03f, 0.06f * upSm * Hump(up, 0.3f, 1f), 0f);
            GroupFeet(ref p, fr, fl);
            Alive(ref p, t, 0.25f);

            // Hands: on the knees -> flung up and out -> (claps) together in front of the chest.
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                Vector3 knee = p.HipPos(arm) + p.Pelvis * ((arm == 0 ? p.HipR : p.HipL) * BlockyCharacter.KneeRest) + new Vector3(0.03f * sx, 0.07f, 0.1f);
                Vector3 high = p.TorsoPoint(new Vector3(0.36f * sx, 1.2f, 0.12f));
                Vector3 target = Vector3.Lerp(knee, high, upSm);
                if (clapW > 0.001f)
                {
                    float clapOpen = 1f - Mathf.Max(Hump(tl, 3.12f, 3.38f), Hump(tl, 3.47f, 3.73f));
                    Vector3 clap = p.TorsoPoint(new Vector3((0.1f + 0.14f * clapOpen) * sx, 0.6f, 0.36f));
                    target = Vector3.Lerp(target, clap, clapW);
                }
                p.SolveArm(arm, target, p.TorsoRoot * Vector3.Lerp(new Vector3(sx, 0f, -0.6f), new Vector3(sx, -0.6f, -0.2f), upSm));
            }
            return p;
        }
    }
}
