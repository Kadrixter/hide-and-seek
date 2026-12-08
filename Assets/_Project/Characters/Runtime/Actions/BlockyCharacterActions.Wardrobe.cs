using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>What the character looks at in the lobby wardrobe (<see cref="BlockyCharacterActions.WardrobePose"/>).</summary>
    public enum WardrobeFocus : sbyte { None = -1, Browse = 0, Face, Head, Torso, Legs, Feet }

    /// <summary>
    /// Klocek 2.0 standing life (BlockyCharacterActions.Wardrobe.cs):
    /// <list type="bullet">
    /// <item>Idle fidgets: a Klocek standing still with empty hands now and then checks his watch, scratches his
    /// head, stretches his neck, scuffs a foot, looks over his shoulder, rubs his hands or stretches with a yawn
    /// (every 5-11 s), on top of the animator's breathing / weight shift / look-around. Other models are untouched.</item>
    /// <item>Wardrobe poses (<see cref="WardrobePose"/>): hands on the hips while browsing, a hand at the chin for the
    /// face, adjusting the hat, smoothing the shirt and looking at a sleeve, patting the trousers, lifting one foot
    /// after the other to look at the shoes. Cross-faded when the focus changes.</item>
    /// </list>
    /// Runs first in the action layer, so items, emotes, sitting and every other layer still win over it.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Lobby wardrobe pose (<see cref="WardrobeFocus"/>), None when not in the wardrobe.</summary>
        public WardrobeFocus WardrobePose { get; set; } = WardrobeFocus.None;

        readonly float[] wardW = new float[6];
        float wardClock, idleGate, fidgetT = 99f, fidgetDur = 1f, fidgetNext = 4f, fidgetSide = 1f;
        int fidgetKind = -1, lastFidget = -1;
        KlocekSkin klocekSkin;

        /// <summary>Fidget playing now (-1 = none) - tests.</summary>
        public int KlocekFidget => fidgetT < fidgetDur ? fidgetKind : -1;
        /// <summary>Fidgets started so far - tests.</summary>
        public int KlocekFidgets { get; private set; }

        void ApplyKlocekIdle(ref CharacterPose p, float dt, bool standing, float speed, HeldItem show)
        {
            if (klocekSkin == null) klocekSkin = GetComponent<KlocekSkin>();
            bool klocek = klocekSkin != null && klocekSkin.On;
            var focus = klocek && standing ? WardrobePose : WardrobeFocus.None;

            // ---- wardrobe poses
            float wsum = 0f;
            for (int k = 0; k < wardW.Length; k++)
            {
                wardW[k] = Damp(wardW[k], (int)focus == k ? 1f : 0f, 4.5f, dt);
                wsum += wardW[k];
            }
            if (wsum > 0.001f)
            {
                wardClock += dt;
                var basePose = p;
                for (int k = 0; k < wardW.Length; k++)
                    if (wardW[k] > 0.001f) p = CharacterPose.Lerp(p, WardrobeTarget((WardrobeFocus)k, basePose, wardClock), ActionTimeline.SmoothStep01(wardW[k]));
            }
            else wardClock = 0f;

            // ---- idle fidgets (not in the wardrobe)
            bool idle = klocek && focus == WardrobeFocus.None && standing && speed < 0.05f && show == HeldItem.None && action == ActionKind.None
                        && !sitting && sitW < 0.01f && proneW < 0.01f && reachT >= reachDur && wsum < 0.01f;
            idleGate = idle ? Mathf.Min(1f, idleGate + dt / 1.5f) : 0f;
            if (idleGate < 1f)
            {
                if (fidgetT < fidgetDur) fidgetT = fidgetDur; // something else started: drop the fidget
                return;
            }
            fidgetNext -= dt;
            if (fidgetT >= fidgetDur && fidgetNext <= 0f)
            {
                int kind;
                do kind = (int)(NextRand() * 7f) % 7; while (kind == lastFidget);
                lastFidget = fidgetKind = kind;
                fidgetT = 0f;
                fidgetDur = kind switch { 0 => 2.2f, 1 => 2.4f, 2 => 2.6f, 3 => 1.7f, 4 => 2.4f, 5 => 2.0f, _ => 2.5f };
                fidgetSide = NextRand() < 0.5f ? -1f : 1f;
                fidgetNext = 5f + NextRand() * 6f;
                KlocekFidgets++;
            }
            if (fidgetT < fidgetDur)
            {
                fidgetT += dt;
                float u = Mathf.Clamp01(fidgetT / fidgetDur);
                float w = Smooth(u / 0.22f) * Smooth((1f - u) / 0.25f);
                p = CharacterPose.Lerp(p, FidgetTarget(fidgetKind, p, fidgetT, fidgetSide), w);
            }
        }

        float NextRand()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }

        // ------------------------------------------------------------------ poses

        static Vector3 ArmPole(in CharacterPose p, int arm, float outward = 1f, float down = -0.6f, float back = -0.4f) =>
            p.TorsoRoot * new Vector3(arm == 0 ? outward : -outward, down, back);

        static void ArmAt(ref CharacterPose p, int arm, Vector3 hand, Vector3 pole) => p.SolveArm(arm, hand, pole);

        static Vector3 Sole(int leg) => new Vector3(leg == 0 ? 0.1125f : -0.1125f, 0f, 0f);

        static void Legs(ref CharacterPose p, Vector3 soleR, Vector3 soleL)
        {
            p.SolveLeg(0, soleR, p.Pelvis * Vector3.forward);
            p.SolveLeg(1, soleL, p.Pelvis * Vector3.forward);
        }

        static Quaternion Look(float pitch, float yaw, float roll = 0f) => Quaternion.Euler(pitch, yaw, roll);

        CharacterPose WardrobeTarget(WardrobeFocus f, CharacterPose b, float t)
        {
            var p = b;
            switch (f)
            {
                case WardrobeFocus.Browse:
                {
                    // Hands on the hips, a slow sway, looking at himself.
                    p.Torso = b.Torso * Quaternion.Euler(-2f, 6f * Mathf.Sin(t * 0.6f), 0f);
                    for (int arm = 0; arm < 2; arm++)
                        ArmAt(ref p, arm, p.TorsoPoint(new Vector3(arm == 0 ? 0.25f : -0.25f, 0.13f, 0.03f)), ArmPole(p, arm, 1f, 0f, -0.6f));
                    p.Head = b.Head * Look(4f, 8f * Mathf.Sin(t * 0.45f), 3f * Mathf.Sin(t * 0.3f));
                    break;
                }
                case WardrobeFocus.Face:
                {
                    // Face to the camera (the player paints it): leaning in a little, hands on the hips, the head only
                    // tilting gently so the drawing stays readable.
                    p.Torso = b.Torso * Quaternion.Euler(4f, 0f, 0f);
                    p.Head = b.Head * Look(-2f + 1.5f * Mathf.Sin(t * 0.9f), 4f * Mathf.Sin(t * 0.5f), 4f * Mathf.Sin(t * 0.35f));
                    for (int arm = 0; arm < 2; arm++)
                        ArmAt(ref p, arm, p.TorsoPoint(new Vector3(arm == 0 ? 0.25f : -0.25f, 0.13f, 0.03f)), ArmPole(p, arm, 1f, 0f, -0.6f));
                    break;
                }
                case WardrobeFocus.Head:
                {
                    // Adjusting the hat: right hand at the brim, the head tilting into it.
                    float nudge = 0.03f * Mathf.Sin(t * 3.2f);
                    ArmAt(ref p, 0, p.TorsoPoint(new Vector3(0.2f, 1.0f, 0.15f + nudge)), ArmPole(p, 0, 1f, -0.2f, -0.2f));
                    ArmAt(ref p, 1, p.TorsoPoint(new Vector3(-0.25f, 0.13f, 0.03f)), ArmPole(p, 1, 1f, 0f, -0.6f));
                    p.Head = b.Head * Look(6f + 3f * Mathf.Sin(t * 1.3f), 6f * Mathf.Sin(t * 0.7f), -9f);
                    break;
                }
                case WardrobeFocus.Torso:
                {
                    // Smoothing the shirt (hands sweeping down and back, a sine so there is no jump), then holding the
                    // right arm out to look at the sleeve; the two are cross-faded by one weight, so every value is
                    // continuous over the whole 4.4 s cycle (a hard switch used to snap the arms and the head).
                    float c = Mathf.Repeat(t, 4.4f);
                    float s = c > 2.2f ? Smooth((c - 2.2f) / 0.5f) * Smooth((4.4f - c) / 0.5f) : 0f;
                    float sweep = 0.5f + 0.5f * Mathf.Cos(c / 1.1f * Mathf.PI * 2f);
                    float y = Mathf.Lerp(0.2f, 0.5f, sweep);
                    var pa = p; // smoothing
                    for (int arm = 0; arm < 2; arm++)
                        ArmAt(ref pa, arm, p.TorsoPoint(new Vector3(arm == 0 ? 0.1f : -0.1f, y, 0.2f)), ArmPole(p, arm, 1f, -0.5f, -0.5f));
                    pa.Head = b.Head * Look(28f, 0f);
                    pa.Torso = b.Torso * Quaternion.Euler(4f, 0f, 0f);
                    var pb = p; // looking at the sleeve
                    ArmAt(ref pb, 0, p.TorsoPoint(new Vector3(0.34f, 0.45f, 0.36f)), ArmPole(p, 0, 1f, -0.7f, 0f));
                    ArmAt(ref pb, 1, p.TorsoPoint(new Vector3(-0.25f, 0.13f, 0.03f)), ArmPole(p, 1, 1f, 0f, -0.6f));
                    pb.Head = b.Head * Look(22f, 32f, -4f);
                    pb.Torso = b.Torso * Quaternion.Euler(0f, 8f, 0f);
                    p = CharacterPose.Lerp(pa, pb, s);
                    break;
                }
                case WardrobeFocus.Legs:
                {
                    // Bent forward looking at the trousers, patting the thighs, turning to see the sides.
                    p.Torso = b.Torso * Quaternion.Euler(14f, 16f * Mathf.Sin(t * 0.5f), 0f);
                    p.Head = b.Head * Look(21f, 10f * Mathf.Sin(t * 0.5f));
                    float pat = Mathf.Abs(Mathf.Sin(t * 4.2f)) * 0.03f;
                    for (int arm = 0; arm < 2; arm++)
                    {
                        Vector3 hand = new Vector3(arm == 0 ? 0.17f : -0.17f, 0.58f + pat, 0.16f);
                        ArmAt(ref p, arm, hand, ArmPole(p, arm, 1f, -0.2f, -0.8f));
                    }
                    p.PelvisPos = b.PelvisPos + new Vector3(0f, -0.025f, -0.02f);
                    Legs(ref p, Sole(0), Sole(1));
                    break;
                }
                case WardrobeFocus.Feet:
                {
                    // Looking down at the shoes, lifting one foot after the other and turning it.
                    float c = Mathf.Repeat(t, 5.2f);
                    int leg = c < 2.6f ? 0 : 1;
                    float lc = c - leg * 2.6f;
                    float lift = Smooth(lc / 0.5f) * Smooth((2.4f - lc) / 0.5f);
                    float side = leg == 0 ? 1f : -1f;
                    p.Torso = b.Torso * Quaternion.Euler(12f, 6f * side * lift, 0f);
                    p.Head = b.Head * Look(27f, 14f * side * lift);
                    p.PelvisPos = b.PelvisPos + new Vector3(-0.045f * side * lift, -0.02f * lift, -0.01f);
                    Vector3 up = Sole(leg) + new Vector3(0.03f * side * Mathf.Sin(lc * 4f), 0.17f, 0.2f) * lift;
                    Legs(ref p, leg == 0 ? up : Sole(0), leg == 1 ? up : Sole(1));
                    for (int arm = 0; arm < 2; arm++)
                    {
                        float out_ = arm == leg ? 0.1f : 0.32f;
                        ArmAt(ref p, arm, p.TorsoPoint(new Vector3((arm == 0 ? 1f : -1f) * (0.24f + out_ * lift), 0.05f + 0.1f * lift, 0.04f)), ArmPole(p, arm, 1f, -0.3f, -0.5f));
                    }
                    break;
                }
            }
            return p;
        }

        CharacterPose FidgetTarget(int kind, CharacterPose b, float t, float side)
        {
            var p = b;
            switch (kind)
            {
                case 0: // a look at the watch
                    ArmAt(ref p, 1, p.TorsoPoint(new Vector3(-0.06f, 0.44f, 0.3f)), ArmPole(p, 1, 1f, -0.4f, -0.2f));
                    p.Head = b.Head * Look(26f, -14f);
                    break;
                case 1: // scratching the side of the head
                {
                    float s = 0.015f * Mathf.Sin(t * 42f);
                    ArmAt(ref p, 0, p.TorsoPoint(new Vector3(0.18f, 0.98f + s, -0.02f)), ArmPole(p, 0, 1f, 0.1f, 0f));
                    p.Head = b.Head * Look(6f, -6f, -10f);
                    break;
                }
                case 2: // neck stretch to both sides
                    p.Head = b.Head * Look(4f, 0f, 16f * Mathf.Sin(t / 2.6f * Mathf.PI * 2f));
                    p.Torso = b.Torso * Quaternion.Euler(0f, 0f, -2f * Mathf.Sin(t / 2.6f * Mathf.PI * 2f));
                    break;
                case 3: // scuffing the floor with one foot
                {
                    int leg = side > 0f ? 0 : 1;
                    float k = Mathf.Sin(Mathf.Clamp01(t / 1.7f) * Mathf.PI * 3f);
                    Vector3 sole = Sole(leg) + new Vector3(0f, 0.04f + 0.03f * Mathf.Abs(k), 0.08f * k);
                    Legs(ref p, leg == 0 ? sole : Sole(0), leg == 1 ? sole : Sole(1));
                    p.Head = b.Head * Look(24f, 8f * side);
                    break;
                }
                case 4: // looking over the shoulder
                    p.Torso = b.Torso * Quaternion.Euler(0f, 20f * side, 0f);
                    p.Head = b.Head * Look(-2f, 46f * side);
                    break;
                case 5: // rubbing the hands
                {
                    float r = 0.025f * Mathf.Sin(t * 13f);
                    ArmAt(ref p, 0, p.TorsoPoint(new Vector3(0.035f + r, 0.3f, 0.23f)), ArmPole(p, 0, 1f, -0.8f, -0.3f));
                    ArmAt(ref p, 1, p.TorsoPoint(new Vector3(-0.035f + r, 0.3f, 0.23f)), ArmPole(p, 1, 1f, -0.8f, -0.3f));
                    p.Head = b.Head * Look(14f, 0f);
                    break;
                }
                default: // stretching with a yawn: arms up, head back
                    ArmAt(ref p, 0, p.TorsoPoint(new Vector3(0.2f, 1.12f, 0.04f)), ArmPole(p, 0, 1f, 0.2f, -0.6f));
                    ArmAt(ref p, 1, p.TorsoPoint(new Vector3(-0.2f, 1.12f, 0.04f)), ArmPole(p, 1, 1f, 0.2f, -0.6f));
                    p.Head = b.Head * Look(-18f, 0f);
                    p.Torso = b.Torso * Quaternion.Euler(-5f, 0f, 0f);
                    break;
            }
            return p;
        }
    }
}
