using HideAndSeek.Core;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>What the character looks at in the lobby wardrobe (<see cref="BlockyCharacterActions.WardrobePose"/>).</summary>
    public enum WardrobeFocus : sbyte { None = -1, Browse = 0, Face, Head, Torso, Legs, Feet }

    /// <summary>
    /// Klocek 2.0 standing life (BlockyCharacterActions.Wardrobe*.cs):
    /// <list type="bullet">
    /// <item>Idle fidgets (<c>.Wardrobe.Fidgets.cs</c>): a Klocek standing still with empty hands now and then checks
    /// his watch, scratches his head (not with a hat on), stretches his neck, scuffs a foot, looks over his shoulder,
    /// rubs his hands or stretches (every 5-11 s), on top of the animator's breathing / weight shift / look-around.</item>
    /// <item>Wardrobe poses (<see cref="WardrobePose"/>, <c>.Wardrobe.Poses.cs</c>): a calm held pose per tab that
    /// shows the edited part to the camera, with one short gesture when the tab is entered or something new is put on
    /// (<see cref="WardrobeGesture"/>), then only breathing and a slow, small weight shift. Cross-faded when the focus
    /// changes; a restarted gesture cross-fades from the one still playing, so nothing ever jumps.</item>
    /// </list>
    /// Runs first in the action layer, so items, emotes, sitting and every other layer still win over it.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Lobby wardrobe pose (<see cref="WardrobeFocus"/>), None when not in the wardrobe.</summary>
        public WardrobeFocus WardrobePose { get; set; } = WardrobeFocus.None;

        const float GestureFade = 0.45f;

        readonly float[] wardW = new float[6];
        readonly float[] wardG = new float[6];
        readonly float[] wardV = new float[6];
        readonly byte[] wardItems = new byte[KlocekWear.SlotCount];
        WardrobeFocus wardShown = WardrobeFocus.None;
        float wardClock, wardOldG, wardFadeT = 1f, wardSince = 99f;
        bool wardItemsKnown, wardGestureAsked;
        float idleGate, fidgetT = 99f, fidgetDur = 1f, fidgetNext = 4f, fidgetSide = 1f;
        int fidgetKind = -1, lastFidget = -1;
        bool fidgetHat;
        KlocekSkin klocekSkin;
        KlocekDresser klocekDresser;

        /// <summary>Fidget playing now (-1 = none) - tests.</summary>
        public int KlocekFidget => fidgetT < fidgetDur ? fidgetKind : -1;
        /// <summary>Fidgets started so far - tests.</summary>
        public int KlocekFidgets { get; private set; }
        /// <summary>Wardrobe gestures started so far (tab entered, <see cref="WardrobeGesture"/>, new item worn) - tests.</summary>
        public int WardrobeGestures { get; private set; }

        /// <summary>
        /// Plays the gesture of the current wardrobe pose again from its start (the trouser step is skipped, the feet
        /// already stand apart), e.g. when the player puts on something new. Safe to call any number of times: the
        /// body fades from wherever it is into the restarted gesture. Ignored outside the wardrobe. Also happens by
        /// itself on every instance when the worn items of a character standing in the wardrobe change.
        /// </summary>
        public void WardrobeGesture() => wardGestureAsked = true;

        /// <summary>Summed weight of the wardrobe poses now (0 = the plain animator, about 1 = a wardrobe pose) - tests.</summary>
        public float WardrobeWeight { get; private set; }

        /// <summary>Length of the gesture of a wardrobe pose (entering the tab), seconds - tests.</summary>
        public static float WardrobeGestureLength(WardrobeFocus f) => f < 0 ? 0f : GestureDelay + GestureLen[(int)f];

        void ApplyKlocekIdle(ref CharacterPose p, float dt, bool standing, float speed, HeldItem show)
        {
            if (klocekSkin == null) klocekSkin = GetComponent<KlocekSkin>();
            bool klocek = klocekSkin != null && klocekSkin.On;
            var focus = klocek && standing ? WardrobePose : WardrobeFocus.None;

            // ---- wardrobe poses
            UpdateWardrobeGesture(focus);
            float wsum = 0f;
            for (int k = 0; k < wardW.Length; k++)
            {
                // Critically damped spring, not exponential damping: leaving a tab while it still fades in turns the
                // weight round smoothly instead of reversing its speed at once.
                float goal = (int)focus == k ? 1f : 0f, x = wardW[k] - goal;
                StepSpring(ref x, ref wardV[k], 49f, 1f, dt);
                wardW[k] = Mathf.Clamp01(goal + x);
                wardG[k] += dt;
                wsum += wardW[k];
            }
            wardOldG += dt;
            wardSince += dt;
            if (wardFadeT < GestureFade) wardFadeT += dt;
            WardrobeWeight = wsum;
            if (wsum > 0.001f)
            {
                wardClock += dt;
                var basePose = p;
                for (int k = 0; k < wardW.Length; k++)
                {
                    if (wardW[k] <= 0.001f) continue;
                    var target = WardrobeTarget((WardrobeFocus)k, basePose, wardG[k], wardClock);
                    // A restarted gesture: the old one goes on and fades out (no stop, no jump).
                    if (k == (int)wardShown && wardFadeT < GestureFade)
                        target = CharacterPose.Lerp(WardrobeTarget((WardrobeFocus)k, basePose, wardOldG, wardClock), target, Smoother01(wardFadeT / GestureFade));
                    p = CharacterPose.Lerp(p, target, ActionTimeline.SmoothStep01(wardW[k]));
                }
                // Two stances blended joint by joint can tip a shoe into the floor half way: lift the body clear.
                float sink = 0.001f - Mathf.Min(ShoeLow(p, 0), ShoeLow(p, 1));
                if (sink > 0f) p.PelvisPos.y += sink * ActionTimeline.SmoothStep01(Mathf.Clamp01(wsum));
            }
            else
            {
                wardClock = 0f;
            }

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
                lastFidget = kind;
                StartFidget(kind, NextRand() < 0.5f ? -1f : 1f);
                fidgetNext = 5f + NextRand() * 6f;
            }
            if (fidgetT < fidgetDur)
            {
                fidgetT += dt;
                float u = Mathf.Clamp01(fidgetT / fidgetDur);
                float rampIn = fidgetKind == 1 || fidgetKind >= 6 ? 0.32f : 0.22f; // the arms going up travel far: slower
                float w = Smooth(u / rampIn) * Smooth((1f - u) / (rampIn + 0.03f));
                p = CharacterPose.Lerp(p, FidgetTarget(fidgetKind, p, fidgetT, fidgetSide), w);
            }
        }

        /// <summary>Tab changes, gesture requests and worn-item changes: restarts the gesture of the shown pose.</summary>
        void UpdateWardrobeGesture(WardrobeFocus focus)
        {
            if (focus == WardrobeFocus.None)
            {
                wardShown = focus;
                wardItemsKnown = false;
                wardGestureAsked = false;
                return;
            }
            int f = (int)focus;
            if (focus != wardShown)
            {
                // Coming back to a pose that is still partly shown: it simply goes on (restarting would jump).
                if (wardW[f] < 0.02f) wardG[f] = 0f;
                wardShown = focus;
                wardSince = 0f;
                wardFadeT = 1f;
                WardrobeGestures++;
            }

            // Something new worn (the local editor's preview or a look received over the network): gesture again.
            if (klocekDresser == null) klocekDresser = KlocekDresser.For(character, false);
            var look = klocekDresser != null ? klocekDresser.Look : null;
            if (look != null)
            {
                bool changed = false;
                for (int s = 0; s < wardItems.Length; s++)
                    if (wardItems[s] != look.Items[s]) { changed = true; wardItems[s] = look.Items[s]; }
                if (changed && wardItemsKnown) wardGestureAsked = true;
                wardItemsKnown = true;
            }

            if (!wardGestureAsked) return;
            wardGestureAsked = false;
            // Asked again right after a (re)start: the gesture that has just begun already answers it.
            if (wardSince < 0.6f) return;
            wardOldG = wardG[f];
            wardFadeT = 0f;
            wardSince = 0f;
            wardG[f] = GestureRepeatStart[f];
            WardrobeGestures++;
        }


        static float Smoother01(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * x * (x * (6f * x - 15f) + 10f);
        }

        float NextRand()
        {
            rng ^= rng << 13;
            rng ^= rng >> 17;
            rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 16777216f;
        }
    }
}
