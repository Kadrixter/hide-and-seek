using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Clock of the garage break-in (seconds from <c>MatchManager.IntroAt</c>, right after the arrival film):
    /// first person for everybody: the padlock on the shutter picked in two seconds; H the shutter heaved up together
    /// and propped on a plank (it creeps down by itself); then E the group goes in under it, the shoulder lamps click
    /// on one by one, they walk deep into the dark garage looking round and signing to each other; K the killer
    /// creeps out of the dark corner by the gate to the plank and kicks it away - the shutter crashes down; S the
    /// group spins round at the bang and scatters; L the killer walks to the electrical box, tears the lever's
    /// handle off and laughs (the old intro's lever and laugh, on <see cref="IntroTimeline"/> shifted by
    /// <see cref="LeverBase"/>), then the closed gate with the title.
    /// </summary>
    public static class BreakInTimeline
    {
        // ---- first person: the lock, the heave, the plank
        public const float Kneel = 0.1f, PickStart = 0.6f, PickEnd = 2.6f, LockOut = 3.0f;
        public const float Grab = 3.15f, Heave = 3.35f, HeaveTop = 4.45f, SpringTop = 4.85f;
        /// <summary>First person ends with the padlock in the pocket; H1 the heave from high behind the van, H2 the plank wedged.</summary>
        public const float FirstPersonEnd = 3.15f, ShotH1 = 3.15f, ShotH2 = 5.05f;
        /// <summary>The bar bottom resting on the plank (m) and the plank's length.</summary>
        public const float PropH = 2.0f, PlankLen = 2.005f, ArmsTop = 1.64f, SpringH = 2.14f, CreepH = 2.08f;

        /// <summary>The plank jammed under the bar: from .. to (alone the picker fetches it after the heave).</summary>
        public static float WedgeAt(int n) => n > 1 ? 5.3f : 5.85f;
        public static float WedgeEnd(int n) => WedgeAt(n) + 0.42f;
        /// <summary>The shutter sinks onto the plank.</summary>
        public static float Settle(int n) => WedgeEnd(n) + 0.06f;

        // ---- third person
        public const float ShotE1 = 6.6f, ShotE2 = 9.5f, ShotE3 = 12.7f;
        public const float WalkIn = 6.25f, LampsFrom = 7.6f;
        public const float ShotK1 = 15.0f, ShotK2 = 17.3f, Kick = 18.75f, DropStart = 18.8f, Impact = 19.32f;
        public const float ShotS1 = 19.38f, ShotS2 = 20.55f, Scatter = 20.15f;
        public const float ShotL0 = 22.2f;
        /// <summary>The old intro's clock during the lever and the laugh: tau = t - LeverBase.</summary>
        public const float LeverBase = 22.0f;
        public const float KillerAtBox = LeverBase + IntroTimeline.TurnToBox;
        public const float ShotL1 = LeverBase + IntroTimeline.ShotB, ShotL2 = LeverBase + IntroTimeline.ShotC, ShotEnd = LeverBase + IntroTimeline.ShotD;
        public const float TitleIn = ShotEnd + 0.15f, FadeOut = ShotEnd + 1.3f, Length = ShotEnd + 1.75f;

        public static float Tau(float t) => t - LeverBase;

        /// <summary>Bottom of the shutter's bar above the floor (m) at <paramref name="t"/> for a group of <paramref name="n"/>.</summary>
        public static float Bar(float t, int n)
        {
            if (t < Heave) return t > Grab ? 0.006f * Mathf.Abs(Mathf.Sin((t - Grab) * 40f)) * CineKit.S(t, Grab, Grab + 0.1f) : 0f;
            if (t < HeaveTop)
            {
                // a jerk off the floor, a first pull to the knees, a breath, the push up over the heads
                float k = (t - Heave) / (HeaveTop - Heave);
                float h = 0.05f * CineKit.S(k, 0f, 0.06f) + 0.75f * CineKit.S(k, 0.04f, 0.42f) + (ArmsTop - 0.8f) * CineKit.S(k, 0.5f, 1f);
                return h + 0.01f * Mathf.Sin(k * 50f) * Mathf.Sin(k * Mathf.PI);
            }
            if (t < SpringTop) return Mathf.Lerp(ArmsTop, SpringH, 1f - Mathf.Pow(1f - (t - HeaveTop) / (SpringTop - HeaveTop), 2f));
            float settle = Settle(n);
            if (t < settle) return Mathf.Lerp(SpringH, CreepH, CineKit.S(t, SpringTop + 0.1f, settle));
            if (t < DropStart)
            {
                float a = t - settle;
                // drops the last few centimetres onto the plank, a small bounce
                return PropH + (CreepH - PropH) * Mathf.Max(0f, 1f - a / 0.07f) + 0.012f * Mathf.Exp(-a * 14f) * Mathf.Abs(Mathf.Sin(a * 40f)) * (a > 0.07f ? 1f : 0f);
            }
            if (t < Impact)
            {
                float k = (t - DropStart) / (Impact - DropStart);
                return Mathf.Max(0f, PropH * (1f - (0.12f * k + 0.88f * k * k * k)));
            }
            float b = t - Impact;
            return 0.035f * Mathf.Exp(-b * 7f) * Mathf.Abs(Mathf.Sin(b * 22f));
        }

        /// <summary>Shutter opening 0..1 for <see cref="ExitGate.SetOpen"/>.</summary>
        public static float Open(float t, int n) => Bar(t, n) / ExitGate.OpenH;

        public static float Shake(float t)
        {
            float s = 0f;
            if (t > Impact) s += 1.0f * Mathf.Exp(-(t - Impact) * 3.4f);
            if (t > Kick && t < Kick + 0.3f) s += 0.25f * Mathf.Exp(-(t - Kick) * 12f);
            float tau = Tau(t);
            if (tau > IntroTimeline.PullEnd && tau < IntroTimeline.PullEnd + 0.4f) s += 0.12f * Mathf.Exp(-(tau - IntroTimeline.PullEnd) * 12f);
            if (tau > IntroTimeline.Snap && tau < IntroTimeline.Snap + 0.6f) s += 0.3f * Mathf.Exp(-(tau - IntroTimeline.Snap) * 10f);
            return s;
        }
    }
}
