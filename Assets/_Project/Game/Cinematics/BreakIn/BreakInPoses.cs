using HideAndSeek.Characters;
using UnityEngine;

namespace HideAndSeek.Game.Cinematics
{
    /// <summary>
    /// Hand-made body poses of the garage break-in, blended over the puppets' walk / idle (character-root space:
    /// +Z forward, +X right, feet at 0): kneeling at the padlock, heaving the shutter from a squat to over the head,
    /// the plank in both hands, the click of the shoulder lamp, looking round, pointing, beckoning, "shh", a shrug,
    /// the startle at the bang, the killer's creep and his kick.
    /// </summary>
    public static class BreakInPoses
    {
        const float Hip = BlockyCharacter.HipHeight;

        /// <summary>A half squat at the lock on the rail: knees bent, the feet apart, leaning in a little over it.</summary>
        public static CharacterPose Kneel(in CharacterPose cur, float k)
        {
            var p = cur;
            if (k <= 0f) return p;
            p.PelvisPos = new Vector3(0f, Mathf.Lerp(Hip, 0.56f, k), -0.07f * k);
            p.Pelvis = Quaternion.Euler(10f * k, 0f, 0f);
            p.Torso = Quaternion.Euler(12f * k, -8f * k, 0f);
            p.Head = Quaternion.Euler(22f * k, 0f, 0f);
            var q = p;
            q.SolveLeg(0, new Vector3(0.17f, 0.01f, 0.1f), new Vector3(0.4f, 0.2f, 1f));
            q.SolveLeg(1, new Vector3(-0.16f, 0.01f, -0.1f), new Vector3(-0.4f, 0.2f, 1f));
            p.HipR = Quaternion.Slerp(cur.HipR, q.HipR, k); p.KneeR = Quaternion.Slerp(cur.KneeR, q.KneeR, k);
            p.HipL = Quaternion.Slerp(cur.HipL, q.HipL, k); p.KneeL = Quaternion.Slerp(cur.KneeL, q.KneeL, k);
            return p;
        }

        /// <summary>
        /// At the shutter: a squat while the bar is low, rising with it, the arms pushing it over the head; both fists
        /// on <paramref name="gripR"/> / <paramref name="gripL"/> (root space) with weight <paramref name="hold"/>.
        /// </summary>
        public static CharacterPose Heave(in CharacterPose cur, float ready, float bar, float hold, Vector3 gripR, Vector3 gripL, float strain)
        {
            var p = cur;
            float squat = ready * (1f - CineKit.S(bar, 0.12f, 1.0f));
            var q = p;
            q.PelvisPos = new Vector3(0f, Mathf.Lerp(Hip, 0.4f, squat) + 0.03f * CineKit.S(bar, 1.2f, 1.7f), -0.08f * squat);
            q.Pelvis = Quaternion.Euler(26f * squat, 0f, 0f);
            q.Torso = Quaternion.Euler(12f * squat - 8f * CineKit.S(bar, 1.1f, 1.7f) + 2f * strain * Mathf.Sin(Time.time * 31f), 0f, 0f);
            q.Head = Quaternion.Euler(16f * squat - 26f * CineKit.S(bar, 0.9f, 1.8f), 0f, 0f);
            for (int leg = 0; leg < 2; leg++)
            {
                float side = leg == 0 ? 1f : -1f;
                q.SolveLeg(leg, new Vector3(side * 0.15f, 0.01f, leg == 0 ? 0.08f : -0.08f), new Vector3(side * 0.4f, 0.2f, 1f));
            }
            p = CharacterPose.Lerp(p, q, ready);
            if (hold > 0f)
            {
                var a = p;
                Vector3 pole = bar > 1.1f ? new Vector3(0f, -0.3f, 1f) : new Vector3(0f, -0.4f, -0.6f);
                a.SolveArm(0, gripR, pole + Vector3.right);
                a.SolveArm(1, gripL, pole + Vector3.left);
                CharacterPose.LerpArm(ref p, a, 0, hold);
                CharacterPose.LerpArm(ref p, a, 1, hold);
            }
            return p;
        }

        /// <summary>Both fists on the plank (root space points), the head on it.</summary>
        public static CharacterPose Carry(in CharacterPose cur, Vector3 handR, Vector3 handL, float k, Vector3 look)
        {
            var p = cur;
            if (k <= 0f) return p;
            var a = p;
            a.SolveArm(0, handR, new Vector3(1f, -0.6f, -0.3f));
            a.SolveArm(1, handL, new Vector3(-1f, -0.6f, -0.3f));
            CharacterPose.LerpArm(ref p, a, 0, k);
            CharacterPose.LerpArm(ref p, a, 1, k);
            p.Head = Quaternion.Slerp(p.Head, LookRot(p, look), k * 0.8f);
            return p;
        }

        /// <summary>Head rotation (root space) looking at a root-space point.</summary>
        public static Quaternion LookRot(in CharacterPose p, Vector3 at)
        {
            Vector3 neck = p.TorsoPoint(BlockyCharacter.NeckRest) + Vector3.up * 0.2f;
            Vector3 d = at - neck;
            float pitch = -Mathf.Atan2(d.y, Mathf.Max(0.05f, new Vector2(d.x, d.z).magnitude)) * Mathf.Rad2Deg;
            float yaw = Mathf.Atan2(d.x, Mathf.Max(0.05f, d.z)) * Mathf.Rad2Deg;
            if (d.z < 0f) yaw = Mathf.Sign(d.x) * Mathf.Min(80f, 50f + Mathf.Abs(yaw) * 0.3f);
            return Quaternion.Euler(Mathf.Clamp(pitch, -45f, 55f), Mathf.Clamp(yaw, -80f, 80f), 0f);
        }

        /// <summary>The left hand presses the switch on the lamp on the right shoulder (k 0..1..0), the head turned to it.</summary>
        public static CharacterPose LampClick(in CharacterPose cur, float k)
        {
            var p = cur;
            if (k <= 0f) return p;
            var a = p;
            Vector3 lamp = p.TorsoPoint(FlashTakeTimeline.LampTorsoLocal + new Vector3(-0.02f, 0.02f, 0.06f));
            a.SolveArm(1, lamp, new Vector3(-0.6f, -0.6f, 0.4f));
            CharacterPose.LerpArm(ref p, a, 1, k);
            p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(22f, 38f, 8f), k * 0.85f);
            return p;
        }

        /// <summary>Looking round: head and chest turning, scanning the dark (amount 0..1).</summary>
        public static CharacterPose LookAround(in CharacterPose cur, float t, float phase, float amount)
        {
            var p = cur;
            if (amount <= 0f) return p;
            float yaw = 55f * Mathf.Sin(t * 0.75f + phase) + 14f * Mathf.Sin(t * 1.9f + phase * 2.3f);
            float pitch = -6f + 8f * Mathf.Sin(t * 0.6f + phase * 1.7f);
            p.Torso = p.Torso * Quaternion.Euler(0f, yaw * 0.25f * amount, 0f);
            p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(pitch, yaw * 0.75f, 0f), amount);
            return p;
        }

        /// <summary>One arm pointing along <paramref name="dir"/> (root space), the head following it.</summary>
        public static CharacterPose Point(in CharacterPose cur, int arm, Vector3 dir, float k)
        {
            var p = cur;
            if (k <= 0f) return p;
            var a = p;
            Vector3 sh = p.ShoulderPos(arm);
            dir = dir.normalized;
            a.SolveArm(arm, sh + dir * 0.6f + Vector3.up * 0.03f, new Vector3(arm == 0 ? 1f : -1f, -1f, 0f));
            CharacterPose.LerpArm(ref p, a, arm, k);
            p.Head = Quaternion.Slerp(p.Head, LookRot(p, sh + dir * 4f), k * 0.9f);
            return p;
        }

        /// <summary>"This way": the right arm up and forward, the hand waving towards the body.</summary>
        public static CharacterPose Beckon(in CharacterPose cur, float t, float k)
        {
            var p = cur;
            if (k <= 0f) return p;
            var a = p;
            float w = 0.5f + 0.5f * Mathf.Sin(t * 15f);
            Vector3 hand = p.TorsoPoint(new Vector3(0.3f, 0.78f + 0.06f * w, 0.42f - 0.2f * w));
            a.SolveArm(0, hand, new Vector3(1f, -0.8f, -0.2f));
            CharacterPose.LerpArm(ref p, a, 0, k);
            return p;
        }

        /// <summary>A finger on the lips: "shh".</summary>
        public static CharacterPose Shh(in CharacterPose cur, float k)
        {
            var p = cur;
            if (k <= 0f) return p;
            var a = p;
            Vector3 mouth = p.TorsoPoint(BlockyCharacter.NeckRest) + p.TorsoRoot * new Vector3(0.02f, 0.14f, 0.3f);
            a.SolveArm(1, mouth, new Vector3(-1f, -1f, -0.2f));
            CharacterPose.LerpArm(ref p, a, 1, k);
            p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(4f, -10f, 6f), k * 0.6f);
            return p;
        }

        /// <summary>Both hands out, palms up, the shoulders up: "no idea".</summary>
        public static CharacterPose Shrug(in CharacterPose cur, float k)
        {
            var p = cur;
            if (k <= 0f) return p;
            var a = p;
            a.SolveArm(0, p.TorsoPoint(new Vector3(0.42f, 0.42f, 0.26f)), new Vector3(1f, -1f, -0.3f));
            a.SolveArm(1, p.TorsoPoint(new Vector3(-0.42f, 0.42f, 0.26f)), new Vector3(-1f, -1f, -0.3f));
            CharacterPose.LerpArm(ref p, a, 0, k);
            CharacterPose.LerpArm(ref p, a, 1, k);
            p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(-4f, 0f, 14f), k);
            p.PelvisPos += new Vector3(0f, 0.015f * k, 0f);
            return p;
        }

        /// <summary>
        /// The fright: a jump, the arms up in front of the face (<paramref name="arms"/> 0..1: not everybody throws them
        /// up), then a cower (<paramref name="u"/> = seconds since it).
        /// </summary>
        public static CharacterPose Startle(in CharacterPose cur, float u, float arms = 1f)
        {
            var p = cur;
            if (u <= 0f || u > 1.2f) return p;
            float jump = Mathf.Sin(Mathf.Clamp01(u / 0.22f) * Mathf.PI);
            float cover = CineKit.S(u, 0.02f, 0.14f) * (1f - CineKit.S(u, 0.75f, 1.15f)) * arms;
            float cower = CineKit.S(u, 0.15f, 0.4f) * (1f - CineKit.S(u, 0.8f, 1.2f));
            p.PelvisPos += new Vector3(0f, 0.06f * jump - 0.03f * cower, -0.04f * cower);
            p.Torso = p.Torso * Quaternion.Euler(-10f * jump + 16f * cower, 0f, 0f);
            p.Head = p.Head * Quaternion.Euler(-12f * jump + 6f * cower, 0f, 0f);
            var a = p;
            a.SolveArm(0, p.TorsoPoint(new Vector3(0.12f, 0.82f, 0.3f)), new Vector3(1f, -1f, 0f));
            a.SolveArm(1, p.TorsoPoint(new Vector3(-0.14f, 0.78f, 0.32f)), new Vector3(-1f, -1f, 0f));
            CharacterPose.LerpArm(ref p, a, 0, cover);
            CharacterPose.LerpArm(ref p, a, 1, cover);
            return p;
        }

        /// <summary>
        /// Frozen at what they see (k 0..1): leaning away from it, the knees soft, the hands over the mouth, held out
        /// in front or clutched to the chest (<paramref name="kind"/>), shaking.
        /// </summary>
        public static CharacterPose Horror(in CharacterPose cur, float k, int kind, float t)
        {
            var p = cur;
            if (k <= 0f) return p;
            float shake = 0.006f * Mathf.Sin(t * 31f);
            p.PelvisPos += new Vector3(0f, -0.035f * k, -0.03f * k);
            p.Torso = p.Torso * Quaternion.Euler(-7f * k, 0f, 0f);
            var a = p;
            switch (kind % 3)
            {
                case 0: // both hands over the mouth
                    a.SolveArm(0, p.TorsoPoint(new Vector3(0.05f, 0.86f + shake, 0.2f)), new Vector3(1f, -1f, 0f));
                    a.SolveArm(1, p.TorsoPoint(new Vector3(-0.06f, 0.84f - shake, 0.21f)), new Vector3(-1f, -1f, 0f));
                    break;
                case 1: // the palms out in front, warding it off
                    a.SolveArm(0, p.TorsoPoint(new Vector3(0.2f, 0.6f + shake, 0.4f)), new Vector3(1f, -1f, 0f));
                    a.SolveArm(1, p.TorsoPoint(new Vector3(-0.22f, 0.56f - shake, 0.38f)), new Vector3(-1f, -1f, 0f));
                    break;
                default: // one hand at the mouth, the other clutching the chest
                    a.SolveArm(0, p.TorsoPoint(new Vector3(0.08f, 0.5f + shake, 0.22f)), new Vector3(1f, -1f, 0f));
                    a.SolveArm(1, p.TorsoPoint(new Vector3(-0.04f, 0.85f - shake, 0.2f)), new Vector3(-1f, -1f, 0f));
                    break;
            }
            CharacterPose.LerpArm(ref p, a, 0, k);
            CharacterPose.LerpArm(ref p, a, 1, k);
            return p;
        }

        /// <summary>The killer's creep: low, the chest forward, the head up watching, the hands loose in front.</summary>
        public static CharacterPose Sneak(in CharacterPose cur, float k, float t)
        {
            var p = cur;
            if (k <= 0f) return p;
            // (the hips are lowered by the puppet's crouch; this bends the body over it)
            p.Pelvis = p.Pelvis * Quaternion.Euler(6f * k, 0f, 0f);
            p.Torso = p.Torso * Quaternion.Euler(24f * k + 1.5f * Mathf.Sin(t * 2.1f), 0f, 0f);
            p.Head = Quaternion.Slerp(p.Head, Quaternion.Euler(-22f, 6f * Mathf.Sin(t * 0.9f), 0f), k);
            var a = p;
            a.SolveArm(0, p.TorsoPoint(new Vector3(0.26f, 0.34f, 0.3f)), new Vector3(1f, -0.5f, -0.5f));
            a.SolveArm(1, p.TorsoPoint(new Vector3(-0.26f, 0.32f, 0.28f)), new Vector3(-1f, -0.5f, -0.5f));
            CharacterPose.LerpArm(ref p, a, 0, k * 0.8f);
            CharacterPose.LerpArm(ref p, a, 1, k * 0.8f);
            return p;
        }

        /// <summary>
        /// The kick (u = seconds from the hit, -0.5 .. 0.5): the right knee drawn up and back, the sole driven out at
        /// knee height, the body leaning back with the arms out, then the foot back down.
        /// </summary>
        public static CharacterPose Kick(in CharacterPose cur, float u)
        {
            var p = cur;
            if (u < -0.5f || u > 0.6f) return p;
            Vector3 rest = new Vector3(0.12f, 0.01f, 0.05f);
            Vector3 chamber = new Vector3(0.12f, 0.36f, -0.12f);
            Vector3 hit = new Vector3(0.1f, 0.42f, 0.66f);
            Vector3 sole;
            if (u < -0.18f) sole = Vector3.Lerp(rest, chamber, CineKit.S(u, -0.5f, -0.18f));
            else if (u < 0f) sole = Vector3.Lerp(chamber, hit, Mathf.Pow(Mathf.InverseLerp(-0.18f, 0f, u), 0.6f));
            else sole = Vector3.Lerp(hit, rest, CineKit.S(u, 0.08f, 0.55f));
            float lean = u < 0f ? CineKit.S(u, -0.45f, 0f) : 1f - CineKit.S(u, 0.1f, 0.55f);
            p.Torso = p.Torso * Quaternion.Euler(-14f * lean, -8f * lean, 0f);
            p.Pelvis = p.Pelvis * Quaternion.Euler(-6f * lean, 0f, 0f);
            p.PelvisPos += new Vector3(-0.03f * lean, -0.02f * lean, -0.06f * lean);
            p.SolveLeg(0, sole, new Vector3(0.2f, 0.5f, 1f));
            p.SolveLeg(1, new Vector3(-0.13f, 0.01f, -0.04f), new Vector3(-0.3f, 0.2f, 1f));
            var a = p;
            a.SolveArm(0, p.TorsoPoint(new Vector3(0.45f, 0.45f, -0.05f)), new Vector3(1f, -1f, 0f));
            a.SolveArm(1, p.TorsoPoint(new Vector3(-0.42f, 0.5f, 0.18f)), new Vector3(-1f, -1f, 0f));
            CharacterPose.LerpArm(ref p, a, 0, lean);
            CharacterPose.LerpArm(ref p, a, 1, lean);
            return p;
        }
    }
}
