using HideAndSeek.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HideAndSeek.Characters
{
    /// <summary>Timings (s) of picking the lobby phone's handset up from the cradle and putting it back.</summary>
    public static class HandsetTimeline
    {
        /// <summary>Pick up: the fist is on the handset at <see cref="Grab"/>, the handset is at the ear at <see cref="Take"/>.</summary>
        public const float Grab = 0.38f, Take = 0.9f;
        /// <summary>Hang up: the handset lies on the cradle at <see cref="Release"/>, the arm is down at <see cref="Put"/>.</summary>
        public const float Release = 0.5f, Put = 0.9f;
        /// <summary>Cradle farther than this from the body (m, flat): no hang-up animation, the cord pulls it back.</summary>
        public const float ReachAnimated = 1.4f;

        public static float S(float t, float a, float b) => ActionTimeline.SmoothStep01(ActionTimeline.Remap01(t, a, b));

        /// <summary>0..1: how much the handset is still glued to the cradle pose.</summary>
        public static float AtCradle(bool hold, float t) => hold ? 1f - S(t, Grab, Grab + 0.3f) : S(t, Release - 0.3f, Release);
    }

    /// <summary>
    /// The lobby rotary phone's handset in the right hand (third person): reach down to the cradle, take the handset
    /// and hold it at the right ear (the mouth cup in front of the chin, head tilted a little into it), or bring it
    /// back and let go. Driven by the game every frame through <see cref="SetHandset"/>; when the holder cannot pose
    /// or the cradle is too far, the handset leaves the hand at once (the game pulls it back on its cord).
    /// </summary>
    public partial class BlockyCharacterActions
    {
        bool hsHold, hsPut, hsInHand;
        float hsT = 99f;
        Vector3 hsCradlePos;
        Quaternion hsCradleRot = Quaternion.identity;
        Vector3 hsFrom, hsLastHand;
        bool hsHasLast;
        RotaryHandsetModel.Parts hsModel;
        int hsLastLayer = -1;
        bool hsLastFp;

        static readonly Vector3 HsRest = new Vector3(0.38f, 0.75f, 0.05f);

        /// <summary>True while the handset is in this character's hand (the cradle copy is hidden).</summary>
        public bool HandsetInHand => hsInHand;

        /// <summary>The handset in the hand (null when not shown).</summary>
        public Transform HandsetTransform => hsInHand && hsModel != null ? hsModel.Root : null;

        /// <summary>World point where the coiled cord leaves the handset in the hand.</summary>
        public Vector3 HandsetCordWorld => hsModel != null ? hsModel.Root.TransformPoint(RotaryHandsetModel.CordLocal) : transform.position;

        /// <summary>Every frame from the game: <paramref name="hold"/> = this player has the handset; cradle pose of the handset.</summary>
        public void SetHandset(bool hold, Vector3 cradlePos, Quaternion cradleRot)
        {
            EnsureInit();
            hsCradlePos = cradlePos;
            hsCradleRot = cradleRot;
            if (hold == hsHold) return;
            hsHold = hold;
            hsT = 0f;
            hsFrom = hsHasLast ? hsLastHand : HsRest;
            if (hold) return;
            Vector3 d = transform.InverseTransformPoint(cradlePos);
            hsPut = hsInHand && new Vector2(d.x, d.z).magnitude <= HandsetTimeline.ReachAnimated && VisualLifeState == LifeState.Alive && !pathActive;
            if (!hsPut) hsInHand = false;
        }

        /// <summary>Hard reset (scene change).</summary>
        public void ClearHandset()
        {
            hsHold = hsPut = hsInHand = false;
            hsT = 99f;
            ShowHandset(false);
        }

        /// <summary>True while the handset layer owns the right arm (no held item shown).</summary>
        bool HandsetBusy => hsHold || (hsPut && hsT < HandsetTimeline.Put);

        void ApplyHandset(ref CharacterPose p, float dt)
        {
            hsT += dt;
            if (!hsHold && !(hsPut && hsT < HandsetTimeline.Put)) { hsInHand = false; hsHasLast = false; return; }
            bool canPose = VisualLifeState == LifeState.Alive && !pathActive && action != ActionKind.StabbedReaction && action != ActionKind.KillReaction;
            if (!canPose)
            {
                hsInHand = false;
                hsPut = false;
                hsHasLast = false;
                if (hsHold) hsT = 0f;
                return;
            }

            var q = p;
            Vector3 cradleL = transform.InverseTransformPoint(hsCradlePos);
            // Fist right above the middle of the handle lying on the cradle.
            Vector3 grab = cradleL + new Vector3(0f, 0.1f, -0.02f);
            Vector3 hold = HsHoldHand(q, out Quaternion hsRot);

            float w, lean, ear = 0f;
            Vector3 hand;
            if (hsHold)
            {
                if (hsT < HandsetTimeline.Grab)
                {
                    hand = Vector3.Lerp(hsFrom, grab, HandsetTimeline.S(hsT, 0.04f, HandsetTimeline.Grab));
                    w = HandsetTimeline.S(hsT, 0f, 0.14f);
                }
                else
                {
                    hsInHand = true;
                    float k = HandsetTimeline.S(hsT, HandsetTimeline.Grab + 0.04f, HandsetTimeline.Take);
                    // Up in an arc (a little out to the side) so the fist does not cut through the chest.
                    hand = Vector3.Lerp(grab, hold, k) + new Vector3(0.12f, 0.05f, 0.05f) * Mathf.Sin(k * Mathf.PI);
                    w = 1f;
                    ear = k;
                }
                lean = HandsetTimeline.S(hsT, 0.02f, HandsetTimeline.Grab) * (1f - HandsetTimeline.S(hsT, HandsetTimeline.Grab + 0.05f, HandsetTimeline.Take));
            }
            else
            {
                if (hsT < HandsetTimeline.Release)
                {
                    float k = HandsetTimeline.S(hsT, 0f, HandsetTimeline.Release - 0.04f);
                    hand = Vector3.Lerp(hsFrom, grab, k) + new Vector3(0.12f, 0.05f, 0.05f) * Mathf.Sin(k * Mathf.PI);
                    w = 1f;
                    ear = 1f - k;
                }
                else
                {
                    hsInHand = false;
                    hand = Vector3.Lerp(grab, HsRest, HandsetTimeline.S(hsT, HandsetTimeline.Release + 0.05f, HandsetTimeline.Put));
                    w = 1f - HandsetTimeline.S(hsT, HandsetTimeline.Release + 0.12f, HandsetTimeline.Put);
                }
                lean = HandsetTimeline.S(hsT, 0f, HandsetTimeline.Release) * (1f - HandsetTimeline.S(hsT, HandsetTimeline.Release + 0.05f, HandsetTimeline.Put));
            }

            // Bend over the table while reaching; with the handset at the ear the head tilts into it a little.
            if (lean > 0.001f || ear > 0.001f)
            {
                Vector3 to = cradleL - q.TorsoPoint(BlockyCharacter.NeckRest);
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, Mathf.Max(0.1f, to.z)) * Mathf.Rad2Deg, -35f, 35f);
                q.Torso = q.Torso * Quaternion.Euler(16f * lean, yaw * 0.35f * lean, 0f);
                var lookDown = Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -10f, 40f), yaw * 0.6f, 0f);
                q.Head = Quaternion.Slerp(Quaternion.Slerp(q.Head, lookDown, lean), q.Head * Quaternion.Euler(0f, 0f, -7f), ear * (1f - lean));
                p.Torso = Quaternion.Slerp(p.Torso, q.Torso, w);
                p.Head = Quaternion.Slerp(p.Head, q.Head, w);
            }
            if (hsInHand && ear > 0f) hsRot = Quaternion.Slerp(Quaternion.Inverse(transform.rotation) * hsCradleRot, hsRot, ear);
            else if (hsInHand) hsRot = Quaternion.Inverse(transform.rotation) * hsCradleRot;
            q.SolveArm(0, hand, TorsoDir(q, 1f, -1f, -0.15f));
            q.PropR = Quaternion.Inverse(q.ForearmRoot(0)) * hsRot;
            CharacterPose.LerpArm(ref p, q, 0, w);
            if (hsInHand) p.PropR = q.PropR;
            hsLastHand = q.HandPos(0);
            hsHasLast = true;
        }

        /// <summary>Fist position (root space) holding the handset at the right ear; the cups face the head.</summary>
        Vector3 HsHoldHand(in CharacterPose q, out Quaternion rot)
        {
            Quaternion head = q.TorsoRoot * q.Head;
            Vector3 neck = q.TorsoPoint(BlockyCharacter.NeckRest);
            // Head cube: 8 px, pivot at the neck; the right side is +X. Ear just outside it, mouth cup in front of the chin.
            Vector3 earW = neck + head * new Vector3(4f * Px + 0.012f, 4.4f * Px, 0.3f * Px);
            Vector3 mouthW = neck + head * new Vector3(4f * Px + 0.035f, 0.8f * Px, 4.6f * Px);
            Vector3 up = (earW - mouthW).normalized;
            Vector3 face = Vector3.ProjectOnPlane(head * new Vector3(-1f, 0f, 0.15f), up).normalized;
            rot = Quaternion.LookRotation(face, up);
            float s = RotaryHandsetModel.HandScale;
            // Handset placed with its ear cap on the ear, stretched along ear -> mouth.
            Vector3 centre = earW - rot * (RotaryHandsetModel.EarLocal * s);
            return centre + rot * (RotaryHandsetModel.GripLocal * s);
        }

        /// <summary>After the pose is applied: the handset in the fist (travelling from / to the cradle pose).</summary>
        void UpdateHandsetProp()
        {
            ShowHandset(hsInHand);
            if (!hsInHand || hsModel == null) return;
            float atCradle = HandsetTimeline.AtCradle(hsHold, hsT);
            if (!hsHold && !hsPut) atCradle = 0f;
            float scale = Mathf.Lerp(RotaryHandsetModel.HandScale, 1f, atCradle);
            Vector3 nominal = socketR.TransformPoint(-RotaryHandsetModel.GripLocal * RotaryHandsetModel.HandScale);
            Quaternion rot = Quaternion.Slerp(socketR.rotation, hsCradleRot, atCradle);
            Vector3 pos = Vector3.Lerp(nominal, hsCradlePos, atCradle);
            hsModel.Root.SetPositionAndRotation(pos, rot);
            hsModel.Root.localScale = Vector3.one * scale / Mathf.Max(0.0001f, socketR.lossyScale.x);
        }

        void ShowHandset(bool on)
        {
            if (on && hsModel == null && socketR != null)
            {
                hsModel = RotaryHandsetModel.Create(socketR, gameObject.layer);
                hsLastLayer = -1;
            }
            if (hsModel == null) return;
            if (hsModel.Root.gameObject.activeSelf != on) hsModel.Root.gameObject.SetActive(on);
            if (!on) return;
            int layer = gameObject.layer;
            bool fp = character.IsFirstPerson;
            if (layer != hsLastLayer || fp != hsLastFp)
            {
                hsLastLayer = layer;
                hsLastFp = fp;
                RotaryHandsetModel.SetRender(hsModel, layer, fp ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On);
            }
        }
    }
}
