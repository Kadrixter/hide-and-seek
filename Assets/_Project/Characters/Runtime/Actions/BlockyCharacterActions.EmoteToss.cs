using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Toss (group, not a dance): the leader lies on the hands of the others (on the back, head towards formation -Z)
    /// and gets thrown up: a dip, the throw, a floaty flight with flailing arms and legs, the catch and lowering back
    /// to carrying height. The others stand along both sides and at the ends, hands under the leader's actual body
    /// (the nearest point of the spine / legs). Alone, the leader waves the others over.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        const float TossCarry = 1.12f, TossDip = 0.92f, TossRelease = 1.62f, TossGravity = 5f;

        /// <summary>Leader's pelvis height above the floor at loop time <paramref name="tl"/>.</summary>
        static float TossHeight(float tl)
        {
            const float tThrow = EmoteTimeline.TossThrow, tCatch = EmoteTimeline.TossCatch;
            if (tl < 0.55f) return Mathf.Lerp(TossCarry, TossDip, Smoother(tl, 0.05f, 0.55f));
            if (tl < tThrow) return Mathf.Lerp(TossDip, TossRelease, Smoother(tl, 0.55f, tThrow));
            if (tl < tCatch)
            {
                float fl = tCatch - tThrow, v = TossGravity * fl * 0.5f, u = tl - tThrow;
                return TossRelease + v * u - 0.5f * TossGravity * u * u;
            }
            if (tl < tCatch + 0.18f) return TossRelease - 0.12f * Hump(tl, tCatch, tCatch + 0.36f); // the catch gives a little
            return Mathf.Lerp(TossRelease - 0.06f, TossCarry, Smoother(tl, tCatch + 0.18f, 2.8f));
        }

        static float TossFlight(float tl) => Env(tl, EmoteTimeline.TossThrow - 0.05f, EmoteTimeline.TossThrow + 0.1f, EmoteTimeline.TossCatch - 0.15f, EmoteTimeline.TossCatch);

        CharacterPose TossPose(in CharacterPose b, float t)
        {
            float tl = Mathf.Repeat(t, EmoteTimeline.TossPeriod);
            if (GroupLead) return groupCount < 2 ? TossBeckon(b, t) : TossLeader(b, tl, t);
            return TossThrower(b, tl, t);
        }

        CharacterPose TossBeckon(in CharacterPose b, float t)
        {
            var p = Stance(b);
            Feet(ref p);
            Alive(ref p, t, 0.6f);
            float w = Mathf.Sin(t * 2f * Mathf.PI * 1.4f);
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                Arm(ref p, arm, new Vector3(0.3f * sx, 0.72f + 0.08f * w, 0.36f - 0.12f * w), new Vector3(sx, -0.8f, -0.2f));
            }
            return p;
        }

        CharacterPose TossLeader(in CharacterPose b, float tl, float t)
        {
            var p = Stance(b);
            float err = GroupFaceErr();
            float flight = TossFlight(tl);
            float wig = Mathf.Sin(t * 2f * Mathf.PI * 3.2f) * flight;
            // On the back, head towards local -Z of the slot, a little arched in the flight.
            var lie = Quaternion.Euler(0f, err, 0f) * Quaternion.Euler(-90f + 8f * flight, 0f, 0f);
            p.PelvisPos = Quaternion.Euler(0f, err, 0f) * new Vector3(0f, TossHeight(tl), 0.2f);
            p.Pelvis = lie;
            p.Torso = Quaternion.Euler(-6f * flight, 0f, 0f);
            p.Head = Quaternion.Euler(-20f + 12f * flight, 0f, 0f);
            // Arms out like a star (wider and flailing in the air), legs a little apart, knees soft.
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                Vector3 local = Vector3.Lerp(new Vector3(0.5f * sx, 0.52f, 0.12f), new Vector3(0.62f * sx, 0.86f, 0.25f + 0.12f * wig * sx), flight);
                p.SolveArm(arm, p.TorsoPoint(local), p.TorsoRoot * new Vector3(sx, 0f, -0.4f));
            }
            for (int leg = 0; leg < 2; leg++)
            {
                float sx = leg == 0 ? 1f : -1f;
                Vector3 local = new Vector3((0.16f + 0.1f * flight) * sx, -0.6f + 0.08f * flight, 0.12f + 0.1f * wig * sx);
                p.SolveLeg(leg, p.PelvisPos + p.Pelvis * local, p.Pelvis * new Vector3(0.1f * sx, 0f, 1f));
            }
            return p;
        }

        CharacterPose TossThrower(in CharacterPose b, float tl, float t)
        {
            var p = GroupStance(b);
            float dip = Hump(tl, 0.05f, EmoteTimeline.TossThrow) * (1f - Seg(tl, 0.55f, EmoteTimeline.TossThrow));
            float stretch = Env(tl, 0.6f, EmoteTimeline.TossThrow, 1.2f, 1.6f);
            float catchBend = Hump(tl, EmoteTimeline.TossCatch - 0.05f, EmoteTimeline.TossCatch + 0.5f);
            p.PelvisPos += new Vector3(0f, -0.14f * dip - 0.08f * catchBend + 0.05f * stretch, -0.04f * dip);
            p.Torso = Quaternion.Euler(14f * dip + 6f * catchBend - 6f * stretch, 0f, 0f);
            p.Head = Quaternion.Euler(-24f * TossFlight(tl) - 6f, 0f, 0f);
            Vector3 toes = new Vector3(0f, 0.04f * stretch, 0f);
            GroupFeet(ref p, FootR + new Vector3(0.04f, 0f, -0.04f) + toes, FootL + new Vector3(-0.04f, 0f, 0.06f) + toes);
            Alive(ref p, t, 0.25f);

            // Under the leader's back / legs: the point of the body axis nearest to this thrower, below the body.
            TossAxis(tl, out Vector3 a, out Vector3 bq, out Vector3 down);
            Vector3 me = new Vector3(0f, 0f, 0f);
            Vector3 ab = bq - a;
            float k = Mathf.Clamp01(Vector3.Dot(me - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
            k = Mathf.Clamp(k, 0.08f, 0.92f);
            Vector3 c = a + ab * k;
            Vector3 along = ab.normalized;
            Vector3 toMe = Vector3.ProjectOnPlane(me - c, along);
            toMe.y = 0f;
            toMe = toMe.sqrMagnitude > 1e-4f ? toMe.normalized : Vector3.back;
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                // Hands spread along the body (own right hand towards own right), just under it.
                float alongSign = Mathf.Sign(Vector3.Dot(along, p.TorsoRoot * Vector3.right)) * sx;
                Vector3 target = c + along * (0.13f * alongSign) + down * 0.2f + toMe * 0.08f;
                ArmTo(ref p, arm, target, new Vector3(sx, -0.8f, -0.3f));
            }
            return p;
        }

        /// <summary>
        /// Leader's body axis in this root's space: feet end, head end (middle of the head) and "down" (out of the back). From the actual
        /// body when there is one, else from the leader's deterministic pose at the formation centre.
        /// </summary>
        void TossAxis(float tl, out Vector3 feet, out Vector3 neck, out Vector3 down)
        {
            var who = groupLeft;
            if (who != null && who.Pelvis != null && who.Torso != null)
            {
                feet = transform.InverseTransformPoint(who.Pelvis.TransformPoint(new Vector3(0f, -0.6f, 0f)));
                neck = transform.InverseTransformPoint(who.Torso.TransformPoint(BlockyCharacter.NeckRest + new Vector3(0f, 0.3f, 0f)));
                down = transform.InverseTransformDirection(who.Torso.TransformDirection(Vector3.back));
                return;
            }
            Vector3 root = SlotRootWorld(0, out var rot);
            Vector3 pelvis = root + rot * new Vector3(0f, TossHeight(tl), 0.2f);
            feet = transform.InverseTransformPoint(pelvis + rot * new Vector3(0f, 0f, 0.6f));
            neck = transform.InverseTransformPoint(pelvis + rot * new Vector3(0f, 0f, -BlockyCharacter.NeckRest.y - 0.3f));
            down = Vector3.down;
        }
    }
}
