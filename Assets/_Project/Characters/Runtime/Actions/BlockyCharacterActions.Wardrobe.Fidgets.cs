using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Idle fidgets of Klocek 2.0 (see BlockyCharacterActions.Wardrobe.cs for when they play). The hands never go into
    /// the head, the body or the other hand; with something on the head (<see cref="KlocekLook.Items"/>[Head] != 0)
    /// the head scratch becomes a forward arm stretch and the stretch keeps the arms out to the sides, under the brim.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Fidget kinds drawn at random (7 = the forward stretch that replaces the head scratch under a hat).</summary>
        public const int KlocekFidgetKinds = 7;

        void StartFidget(int kind, float side)
        {
            if (klocekDresser == null) klocekDresser = KlocekDresser.For(character, false);
            var look = klocekDresser != null ? klocekDresser.Look : null;
            fidgetHat = look != null && look.Items[(int)WearSlot.Head] != 0;
            if (fidgetHat && kind == 1) kind = 7;
            fidgetKind = kind;
            fidgetT = 0f;
            fidgetDur = kind switch { 0 => 2.2f, 1 => 2.4f, 2 => 2.6f, 3 => 1.7f, 4 => 2.4f, 5 => 2.0f, 6 => 2.5f, _ => 2.4f };
            fidgetSide = side;
            KlocekFidgets++;
        }

        /// <summary>Tests: starts fidget <paramref name="kind"/> now (it plays once the character has stood idle for 1.5 s).</summary>
        public void PlayKlocekFidget(int kind, bool right)
        {
            StartFidget(kind, right ? 1f : -1f);
            fidgetNext = fidgetDur + 5f;
        }

        /// <summary>Length of a fidget (after <see cref="PlayKlocekFidget"/>) - tests.</summary>
        public float KlocekFidgetLength => fidgetDur;

        CharacterPose FidgetTarget(int kind, CharacterPose b, float t, float side)
        {
            var p = b;
            switch (kind)
            {
                case 0: // a look at the watch on the left wrist
                    WArm(ref p, 1, new Vector3(0.06f, 0.44f, 0.3f), new Vector3(1f, -0.4f, -0.2f));
                    p.Head = b.Head * Quaternion.Euler(26f, -14f, 0f);
                    break;
                case 1: // scratching the back of the head over the right ear (bare head only)
                {
                    float s = Mathf.Sin(t * 38f) * Smooth((t - 0.5f) / 0.2f) * Smooth((1.9f - t) / 0.2f);
                    WArm(ref p, 0, new Vector3(0.37f, 0.94f + 0.012f * s, -0.06f + 0.008f * s), new Vector3(1f, 0.1f, 0.15f));
                    HeadTo(ref p, 8f, -6f, 5f);
                    break;
                }
                case 2: // neck stretch to both sides
                    p.Head = b.Head * Quaternion.Euler(4f, 0f, 16f * Mathf.Sin(t / 2.6f * Mathf.PI * 2f));
                    p.Torso = b.Torso * Quaternion.Euler(0f, 0f, -2f * Mathf.Sin(t / 2.6f * Mathf.PI * 2f));
                    break;
                case 3: // scuffing the floor with one foot, forward of the other (behind it the toe would dip: no ankle)
                {
                    int leg = side > 0f ? 0 : 1;
                    float k = 0.5f - 0.5f * Mathf.Cos(Mathf.Clamp01(t / 1.7f) * Mathf.PI * 6f);
                    Vector3 sole = SoleOf(b, leg) + new Vector3(leg == 0 ? 0.02f : -0.02f, 0.03f + 0.015f * k, 0.06f + 0.07f * k);
                    PlantLeg(ref p, leg, sole, leg == 0 ? 3f : -3f, 0.01f);
                    // The standing foot is the animator's (its relaxed knee tips the shoe): lift the body clear.
                    float sink = 0.001f - Mathf.Min(ShoeLow(p, 0), ShoeLow(p, 1));
                    if (sink > 0f) p.PelvisPos.y += sink;
                    p.Head = b.Head * Quaternion.Euler(24f, 8f * side, 0f);
                    break;
                }
                case 4: // looking over the shoulder (the arms a little away from the hips the chest turns over)
                    p.Torso = b.Torso * Quaternion.Euler(0f, 20f * side, 0f);
                    WRelaxed(ref p, 0, 0.03f);
                    WRelaxed(ref p, 1, 0.03f);
                    p.Head = b.Head * Quaternion.Euler(-2f, 46f * side, 0f);
                    break;
                case 5: // rubbing the hands in front of the belly (palms side by side, sliding up and down)
                {
                    float r = 0.022f * Mathf.Sin(t * 13f);
                    WArm(ref p, 0, new Vector3(0.175f, 0.3f + r, 0.31f), new Vector3(1f, -0.5f, -0.2f));
                    WArm(ref p, 1, new Vector3(0.175f, 0.3f - r, 0.31f), new Vector3(1f, -0.5f, -0.2f));
                    p.Head = b.Head * Quaternion.Euler(14f, 0f, 0f);
                    break;
                }
                case 6: // stretching with a yawn: bare head - arms up in a V beside the head; hat - arms out to the sides
                    p.Torso = b.Torso * Quaternion.Euler(-5f, 0f, 0f);
                    for (int arm = 0; arm < 2; arm++)
                    {
                        if (fidgetHat) WArm(ref p, arm, new Vector3(0.78f, 0.6f, -0.06f), new Vector3(0f, -1f, -0.5f));
                        else WArm(ref p, arm, new Vector3(0.52f, 0.98f, 0.0f), new Vector3(1f, -0.3f, -0.3f));
                    }
                    HeadTo(ref p, fidgetHat ? -8f : -16f, 0f);
                    break;
                default: // 7: arms stretched forward, hands together (under a hat instead of the scratch)
                {
                    float push = 0.04f * Smooth((t - 0.5f) / 0.6f);
                    for (int arm = 0; arm < 2; arm++)
                        WArm(ref p, arm, new Vector3(0.175f, 0.55f, 0.41f + push), new Vector3(1f, -0.3f, -0.2f));
                    p.Head = b.Head * Quaternion.Euler(4f, 0f, 0f);
                    break;
                }
            }
            return p;
        }
    }
}
