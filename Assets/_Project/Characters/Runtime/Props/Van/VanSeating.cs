using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Seated poses in the minibus (<see cref="VanModel"/>), built in seat space (origin on the seat pan, +Z forward,
    /// see <see cref="VanModel.Parts.Seats"/>) and turned into the character's root space like the go-kart rider:
    /// hips on the cushion, the back against the reclined backrest, feet flat on the floor (the driver's on the
    /// pedals), hands on the thighs or on the steering wheel rim at a quarter to three, the head free to look round.
    /// </summary>
    public static class VanSeating
    {
        public struct Look
        {
            public float Yaw, Pitch, Roll;
            /// <summary>Body lean: + forward (degrees), sideways (+ right).</summary>
            public float Lean, Side;
            /// <summary>0 = hands on the thighs; 1 = right hand off to <see cref="ReachR"/> (seat space).</summary>
            public float ReachRW, ReachLW;
            public Vector3 ReachR, ReachL;
        }

        /// <summary>The seat pose in seat space; <paramref name="wheel"/> = the driver's steering wheel (hands on it) or null.</summary>
        public static CharacterPose SeatPose(int seat, Transform seatT, Transform wheel, in Look look)
        {
            var p = CharacterPose.Identity;
            float floor = -(VanModel.SeatPoint(seat).y - VanModel.YFloor);
            p.PelvisPos = new Vector3(0f, 0.11f, 0.02f);
            p.Pelvis = Quaternion.Euler(-9f + look.Lean * 0.4f, 0f, -look.Side * 0.3f);
            p.Torso = Quaternion.Euler(-3f + look.Lean * 0.6f, look.Yaw * 0.18f, -look.Side * 0.5f);
            p.Head = Quaternion.Euler(4f + look.Pitch, look.Yaw * 0.82f, look.Roll);
            bool driver = seat == 0 && wheel != null;
            for (int leg = 0; leg < 2; leg++)
            {
                float side = leg == 0 ? 1f : -1f;
                Vector3 sole = driver
                    ? new Vector3(side * 0.13f + (leg == 0 ? 0.03f : -0.06f), floor + 0.07f, leg == 0 ? 0.56f : 0.5f)
                    : new Vector3(side * 0.15f, floor + 0.01f, 0.46f);
                p.SolveLeg(leg, sole, new Vector3(side * 0.25f, 1f, 0.4f));
            }
            for (int arm = 0; arm < 2; arm++)
            {
                float side = arm == 0 ? 1f : -1f;
                Vector3 hand;
                if (driver)
                {
                    float a = (arm == 0 ? 15f : 165f) * Mathf.Deg2Rad;
                    hand = seatT.InverseTransformPoint(wheel.TransformPoint(new Vector3(Mathf.Cos(a) * VanModel.WheelRim, Mathf.Sin(a) * VanModel.WheelRim, -0.02f)));
                }
                else hand = new Vector3(side * 0.15f, 0.26f, 0.27f);
                float w = arm == 0 ? look.ReachRW : look.ReachLW;
                if (w > 0f) hand = Vector3.Lerp(hand, arm == 0 ? look.ReachR : look.ReachL, w);
                p.SolveArm(arm, hand, new Vector3(side * 1f, -0.6f, -0.5f));
            }
            return p;
        }

        /// <summary>Seat-space pose -&gt; the character's root space, the seat as it is now (it rides the body's sway).</summary>
        public static CharacterPose ToRoot(CharacterPose seatPose, Transform seatT, Transform root)
        {
            Quaternion toRoot = Quaternion.Inverse(root.rotation) * seatT.rotation;
            seatPose.PelvisPos = root.InverseTransformPoint(seatT.position) + toRoot * seatPose.PelvisPos;
            seatPose.Pelvis = toRoot * seatPose.Pelvis;
            return seatPose;
        }
    }
}
