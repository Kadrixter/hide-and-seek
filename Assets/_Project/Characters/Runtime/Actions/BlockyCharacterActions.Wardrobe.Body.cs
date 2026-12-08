using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Building blocks of the Klocek 2.0 wardrobe poses and fidgets: a calm body from the animator's standing pose,
    /// planted feet that never sink their (largest wardrobe) shoe into the floor, arms placed in torso space with the
    /// right arm's numbers mirrored for the left one, and keyframe curves.
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Largest wardrobe shoe around the sole point, shin space (right leg; x mirrored for the left).</summary>
        static readonly Vector3 ShoeCenter = new Vector3(-0.0075f, 0.068f, 0.03f), ShoeHalf = new Vector3(0.12f, 0.065f, 0.16f);

        /// <summary>
        /// Calm standing feet (soles in root space): just apart enough for the widest shoes, both 2 cm ahead of the
        /// hips, which keeps the shin upright over the nearly straight knee (the shoe has no ankle: a shin leaning
        /// back puts the toe into the floor).
        /// </summary>
        static readonly Vector3 RestSoleR = new Vector3(0.142f, 0f, 0.02f), RestSoleL = new Vector3(-0.142f, 0f, 0.02f);

        static Vector3 Mir(Vector3 v, int arm) => arm == 0 ? v : new Vector3(-v.x, v.y, v.z);

        /// <summary>
        /// The calm base of every wardrobe pose: the animator's breathing stays, its weight shift / sway is scaled down
        /// (<paramref name="life"/>), the torso loses the look-around twist; plus a pose's own hip shift (+X = right) and
        /// a chest rotation on top. The head and the limbs are set by the pose.
        /// </summary>
        static void CalmBody(ref CharacterPose p, in CharacterPose b, float shiftX, Quaternion chestTurn, float life = 0.2f)
        {
            // Hips at the straight-leg height: the animator's relaxed knee (6 mm lower) would tip the toes into the floor.
            p.PelvisPos = new Vector3(b.PelvisPos.x * life + shiftX, BlockyCharacter.PelvisRest.y, b.PelvisPos.z * life);
            p.Pelvis = Quaternion.Slerp(Quaternion.identity, b.Pelvis, life) * Quaternion.Euler(0f, 0f, shiftX * 90f);
            Quaternion chest = Quaternion.Slerp(Quaternion.identity, NoTwist(b.Pelvis * b.Torso), life);
            // The chest stays upright over the shifted hips (like the animator: -0.6 of the hip roll).
            p.Torso = Quaternion.Inverse(p.Pelvis) * (chestTurn * Quaternion.Euler(0f, 0f, -shiftX * 54f) * chest);
        }

        /// <summary>The rotation without its twist about the vertical axis.</summary>
        static Quaternion NoTwist(Quaternion q)
        {
            var twist = new Quaternion(0f, q.y, 0f, q.w);
            float m = Mathf.Sqrt(twist.y * twist.y + twist.w * twist.w);
            if (m < 1e-5f) return q;
            twist = new Quaternion(0f, twist.y / m, 0f, twist.w / m);
            return q * Quaternion.Inverse(twist);
        }

        /// <summary>Head direction in root space (pitch + = down, yaw + = to his right, roll + = tilt to his left).</summary>
        static void HeadTo(ref CharacterPose p, float pitch, float yaw, float roll = 0f) =>
            p.Head = Quaternion.Inverse(p.TorsoRoot) * Quaternion.Euler(pitch, yaw, roll);

        /// <summary>Arm target (fist on the joint line) and elbow pole, given for the right arm in torso space.</summary>
        static void WArm(ref CharacterPose p, int arm, Vector3 hand, Vector3 pole) =>
            p.SolveArm(arm, p.TorsoPoint(Mir(hand, arm)), p.TorsoRoot * Mir(pole, arm));

        /// <summary>Relaxed hanging arm, a little away from the body (<paramref name="outward"/> m more at the hand).</summary>
        static void WRelaxed(ref CharacterPose p, int arm, float outward = 0f, float forward = 0f) =>
            WArm(ref p, arm, new Vector3(0.385f + outward, 0.075f + 0.4f * outward, 0.05f + forward), new Vector3(0.45f, 0f, -1f));

        /// <summary>Fist on the hip, the elbow out to the side (akimbo); the fist rests on the side of the clothes.</summary>
        static void WOnHip(ref CharacterPose p, int arm) =>
            WArm(ref p, arm, new Vector3(0.392f, 0.24f, -0.02f), new Vector3(1f, 0.05f, -0.35f));

        // ------------------------------------------------------------------ legs

        static Vector3 KneePos(in CharacterPose p, int leg) =>
            p.HipPos(leg) + p.Pelvis * ((leg == 0 ? p.HipR : p.HipL) * BlockyCharacter.KneeRest);

        static Quaternion ShinRot(in CharacterPose p, int leg) => p.Pelvis * (leg == 0 ? p.HipR * p.KneeR : p.HipL * p.KneeL);

        /// <summary>Sole point (end of the shin) of a pose, root space.</summary>
        static Vector3 SoleOf(in CharacterPose p, int leg) => KneePos(p, leg) + ShinRot(p, leg) * BlockyCharacter.KneeRest;

        /// <summary>Lowest point of the largest wardrobe shoe on a leg (or of its heel end only), root space height.</summary>
        static float ShoeLow(in CharacterPose p, int leg, bool heelOnly = false)
        {
            Vector3 sole = SoleOf(p, leg);
            Quaternion r = ShinRot(p, leg);
            float cx = leg == 0 ? ShoeCenter.x : -ShoeCenter.x, low = float.MaxValue;
            for (int i = 0; i < (heelOnly ? 2 : 4); i++)
            {
                var c = new Vector3(cx + ((i & 1) == 0 ? -ShoeHalf.x : ShoeHalf.x), ShoeCenter.y - ShoeHalf.y, ShoeCenter.z + ((i & 2) == 0 ? -ShoeHalf.z : ShoeHalf.z));
                low = Mathf.Min(low, (sole + r * c).y);
            }
            return low;
        }

        /// <summary>Lowers the hips just enough for both soles to be reached (the knee as straight as the animator's).</summary>
        static void FitPelvis(ref CharacterPose p, Vector3 soleR, Vector3 soleL)
        {
            float reach = (RigIK.Thigh + RigIK.Shin) * 0.9995f;
            for (int leg = 0; leg < 2; leg++)
            {
                Vector3 sole = leg == 0 ? soleR : soleL;
                Vector3 hip = p.HipPos(leg);
                float h2 = (sole.x - hip.x) * (sole.x - hip.x) + (sole.z - hip.z) * (sole.z - hip.z);
                float maxY = sole.y + Mathf.Sqrt(Mathf.Max(0.01f, reach * reach - h2));
                if (hip.y > maxY) p.PelvisPos.y -= hip.y - maxY;
            }
        }

        /// <summary>
        /// One planted leg: sole target, toe direction (yaw, + = to his right). A foot put forward stands on its heel:
        /// it is raised as far as the shoe would sink (the knee bends a little, the heel comes up, so this settles).
        /// A foot under the body is not raised: a shorter leg bends the knee forward, tips the toe down and would only
        /// sink deeper.
        /// </summary>
        static void PlantLeg(ref CharacterPose p, int leg, Vector3 sole, float toeYaw, float clearance = 0.001f)
        {
            Vector3 pole = Quaternion.Euler(0f, toeYaw, 0f) * Vector3.forward;
            float heel = Smooth((sole.z - p.HipPos(leg).z - 0.02f) / 0.04f);
            for (int i = 0; i < 4; i++)
            {
                p.SolveLeg(leg, sole, pole);
                // Only the heel: a sinking toe means a bent knee, and raising the foot would bend it further.
                float sink = (clearance - ShoeLow(p, leg, true)) * heel;
                if (sink <= 0.0005f) break;
                sole.y += sink;
            }
        }

        /// <summary>Both feet planted (soles in root space, toe yaw in degrees outwards), the hips lowered to fit.</summary>
        static void WStand(ref CharacterPose p, Vector3 soleR, Vector3 soleL, float toeOutR, float toeOutL)
        {
            soleR.y += HeelLift(p, 0, soleR);
            soleL.y += HeelLift(p, 1, soleL);
            FitPelvis(ref p, soleR, soleL);
            PlantLeg(ref p, 0, soleR, toeOutR);
            PlantLeg(ref p, 1, soleL, -toeOutL);
            // A foot set apart leans its shoe onto the outer edge: lift the whole body by that much (the legs stay
            // straight) instead of shortening the leg, which would bend the knee and tip the toe down.
            float sink = Mathf.Max(0.001f - ShoeLow(p, 0), 0.001f - ShoeLow(p, 1));
            if (sink > 0.0005f)
            {
                p.PelvisPos.y += sink;
                PlantLeg(ref p, 0, soleR + Vector3.up * sink, toeOutR);
                PlantLeg(ref p, 1, soleL + Vector3.up * sink, -toeOutL);
            }
        }

        /// <summary>
        /// About how high a foot put forward ends up on its heel (the shin leans forward, the heel corner goes down):
        /// taken into account before the hips are fitted, so they need not drop and bend the standing knee.
        /// </summary>
        static float HeelLift(in CharacterPose p, int leg, Vector3 sole)
        {
            float ahead = sole.z - p.HipPos(leg).z;
            if (ahead <= 0.02f) return 0f;
            float tilt = Mathf.Atan2(ahead, 0.65f);
            return (ShoeHalf.z - ShoeCenter.z) * Mathf.Sin(tilt) * Smooth((ahead - 0.02f) / 0.04f);
        }

        // ------------------------------------------------------------------ curves

        /// <summary>Keyframes (time, value pairs) joined by smooth steps: every key is a gentle stop.</summary>
        static float WKeys(float t, float[] k)
        {
            if (t <= k[0]) return k[1];
            for (int i = 2; i < k.Length; i += 2)
                if (t < k[i]) return Mathf.Lerp(k[i - 1], k[i + 1], Smoother01((t - k[i - 2]) / (k[i] - k[i - 2])));
            return k[k.Length - 1];
        }

        /// <summary>0 before <paramref name="a"/>, smooth rise to 1 at <paramref name="b"/>, smooth fall from <paramref name="c"/> to 0 at <paramref name="d"/>.</summary>
        static float WEnv(float t, float a, float b, float c, float d) => Smoother01((t - a) / (b - a)) * (1f - Smoother01((t - c) / (d - c)));

        /// <summary>Very slow, small head drift (about one degree) so a held pose is not frozen.</summary>
        static Vector2 HeadDrift(float t) =>
            new Vector2(0.4f * Mathf.Sin(t * 0.41f) + 0.2f * Mathf.Sin(t * 0.83f + 1f), 0.6f * Mathf.Sin(t * 0.29f + 0.5f) + 0.3f * Mathf.Sin(t * 0.61f));
    }
}
