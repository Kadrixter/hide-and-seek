using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Circle dance (group): everybody on a ring facing the middle, holding hands with both neighbours. A 16-beat loop:
    /// 4 beats walking in to the middle with the joined hands going up high, 4 beats back out, then 4 step-closes to
    /// the own right (the whole ring turns) and 4 back, so the loop ends where it started. Every body works out the
    /// ring from the same clock and formation, so the shared hands of two neighbours are the same world point.
    /// Two players: face to face, both hands with the other.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        const float CircleStep = 0.2f, CircleHoldLow = 0.92f, CircleHoldHigh = 1.86f;

        /// <summary>Ring placement of a slot (world root + facing), walked in by <paramref name="inDist"/>, turned by <paramref name="s"/> metres to the right.</summary>
        void CircleRoot(int slot, float inDist, float s, out Vector3 pos, out Quaternion rot)
        {
            GroupFormation.Spot(EmoteId.Circle, slot, groupCount, groupCenter, groupYaw, out var spot, out float face);
            float r0 = GroupFormation.CircleRadius(groupCount);
            float theta = -s / r0 * Mathf.Rad2Deg; // everybody steps to the own right: the ring turns the same way
            var q = Quaternion.Euler(0f, theta, 0f);
            Vector3 c = new Vector3(groupCenter.x, transform.position.y, groupCenter.z);
            spot.y = c.y;
            pos = c + q * (spot - c) * ((r0 - inDist) / r0);
            rot = q * Quaternion.Euler(0f, face, 0f);
        }

        float CircleInMax => Mathf.Min(0.32f, GroupFormation.CircleRadius(groupCount) - (groupCount <= 2 ? 0.42f : 0.5f));

        static float CircleIn(float tl) => Smoother(tl, 0.05f, 1.85f) * (1f - Smoother(tl, 2.05f, 3.9f));

        /// <summary>Distance stepped to the right at <paramref name="tl"/> (lead foot early, trailing foot late with <paramref name="foot"/> &gt;= 0).</summary>
        static float CircleSide(float tl, int foot)
        {
            if (tl < 4f) return 0f;
            int beat = BeatAt(tl - 4f, out float f);
            bool outward = beat < 4;
            int k = outward ? beat : beat - 4;
            // Going right the right foot leads, coming back the left one.
            bool lead = foot < 0 || (foot == 0) == outward;
            float a = foot < 0 ? Smoother(f, 0f, 0.9f) : lead ? Seg(f, 0f, 0.45f) : Seg(f, 0.45f, 0.9f);
            return outward ? CircleStep * (k + a) : CircleStep * (4 - k - a);
        }

        static float CircleSideLift(float tl, int foot)
        {
            if (tl < 4f) return 0f;
            int beat = BeatAt(tl - 4f, out float f);
            bool lead = (foot == 0) == (beat < 4);
            return lead ? Hump(f, 0f, 0.45f) : Hump(f, 0.45f, 0.9f);
        }

        CharacterPose CirclePose(in CharacterPose b, float t)
        {
            var p = Stance(b);
            float tl = Mathf.Repeat(t, EmoteTimeline.CirclePeriod);
            float inMax = CircleInMax;
            float inAmt = CircleIn(tl);
            float side = CircleSide(tl, -1);
            float beatPh = Mathf.Repeat(tl, EmoteTimeline.GroupBeat) / EmoteTimeline.GroupBeat;
            float bounce = 0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * beatPh);

            CircleRoot(groupSlot, inAmt * inMax, side, out var rootW, out var rotW);
            Quaternion rotL = Quaternion.Inverse(transform.rotation) * rotW;
            p.PelvisPos = transform.InverseTransformPoint(rootW) + new Vector3(0f, BlockyCharacter.HipHeight - 0.02f - 0.03f * bounce, 0f);
            p.Pelvis = rotL;
            p.Torso = Quaternion.Euler(-5f * inAmt + 3f * bounce, 0f, 0f);
            p.Head = Quaternion.Euler(-14f * inAmt + 4f * bounce, 0f, 0f);

            // Feet: each one planted at the ring placement of its own (earlier) step.
            for (int leg = 0; leg < 2; leg++)
            {
                StepPhase(inAmt * inMax, 0.16f, leg, out float inFoot, out float liftIn);
                float sFoot = CircleSide(tl, leg);
                float liftSide = CircleSideLift(tl, leg);
                CircleRoot(groupSlot, inFoot, sFoot, out var fp, out var fq);
                Vector3 local = leg == 0 ? FootR : FootL;
                Vector3 w = fp + fq * local + Vector3.up * (0.055f * liftIn + 0.05f * liftSide);
                Vector3 fwd = Quaternion.Inverse(transform.rotation) * (fq * Vector3.forward);
                Vector3 sd = Vector3.Cross(Vector3.up, fwd);
                p.SolveLeg(leg, transform.InverseTransformPoint(w), fwd + sd * (leg == 0 ? 0.12f : -0.12f));
            }
            Alive(ref p, t, 0.2f);

            GroupNeighbourSlots(out int left, out int right);
            float h = Mathf.Lerp(CircleHoldLow, CircleHoldHigh, inAmt) + 0.04f * Mathf.Sin(Mathf.PI * Mathf.Repeat(tl, 1f));
            Vector3 toMid = new Vector3(groupCenter.x - rootW.x, 0f, groupCenter.z - rootW.z).normalized;
            for (int arm = 0; arm < 2; arm++)
            {
                float sx = arm == 0 ? 1f : -1f;
                int n = arm == 0 ? right : left;
                if (n < 0)
                {
                    Hang(ref p, arm);
                    continue;
                }
                CircleRoot(n, inAmt * inMax, side, out var nw, out _);
                Vector3 hold = (rootW + nw) * 0.5f;
                if (groupCount == 2) hold += rotW * Vector3.right * (0.27f * sx);
                hold += toMid * 0.1f;
                hold.y = rootW.y + h;
                ArmTo(ref p, arm, transform.InverseTransformPoint(hold), new Vector3(sx, -0.5f, -0.6f));
            }
            return p;
        }
    }
}
