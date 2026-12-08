using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Dimensions of the "Klocek 2.0" player model (blueprint docs/previews/postacie/blueprint_1203/4_Klocek.png):
    /// the blocky character's successor made of bevelled boxes. The rig is the blocky one, untouched (hips 0.675 m,
    /// neck 1.35 m, shoulders +-0.3375 m), so every animation keeps working; only the boxes hung on the joints differ:
    /// narrower torso (0.40 m), arms right against its sides with nothing in between (0.70 m over both arms, tops level
    /// with the top of the torso, the hand is the end of the forearm), thick square legs (0.20 m), a separate shoe
    /// (0.28 m long), a 0.44 x 0.44 x 0.40 m head with a hair slab on top, 1.79 m tall. All boxes below are (centre,
    /// size, bevel) in character-root space at rest (feet at 0, +X = the character's right, +Z forward); the right
    /// side is listed, the left one is mirrored.
    /// </summary>
    public static class KlocekShape
    {
        public readonly struct Box
        {
            public readonly Vector3 Center, Size;
            public readonly float Bevel;
            public Box(float cx, float cy, float cz, float w, float h, float d, float bevel)
            {
                Center = new Vector3(cx, cy, cz);
                Size = new Vector3(w, h, d);
                Bevel = bevel;
            }

            public float Top => Center.y + Size.y * 0.5f;
            public float Bottom => Center.y - Size.y * 0.5f;
            public Box Mirrored => new Box(-Center.x, Center.y, Center.z, Size.x, Size.y, Size.z, Bevel);
        }

        /// <summary>X of the arm boxes (the shoulder joint stays at 0.3375).</summary>
        public const float ArmX = 0.275f;
        /// <summary>X of the leg boxes (the hip joint stays at 0.1125).</summary>
        public const float LegX = 0.105f;
        /// <summary>How far the arm (and so the visible fist) is drawn inside the shoulder / elbow joint line.</summary>
        public const float ArmInset = 0.3375f - ArmX;
        /// <summary>
        /// Where the right arm is drawn relative to its joints, in torso space (the left arm mirrored). The whole arm is
        /// moved, whichever way it is turned (<see cref="KlocekSkin"/>), instead of a mesh hung off-centre on the
        /// shoulder joint: the arm turns about the middle of its own top end, like the blocky arm, and so stays against
        /// the side of the torso when it is lifted. The arm meshes themselves are centred on the joint line.
        /// </summary>
        public static readonly Vector3 ArmShift = new Vector3(-ArmInset, 0f, 0f);

        public static readonly Box Torso = new Box(0f, 1.00f, 0f, 0.40f, 0.66f, 0.24f, 0.04f);
        /// <summary>Skin between the torso and the head (the head tilts on it). Stays on the torso when the head is cut off.</summary>
        public static readonly Box Neck = new Box(0f, 1.326f, 0f, 0.18f, 0.052f, 0.16f, 0.02f);
        /// <summary>Hips under the torso, hidden inside the thighs while standing: the seat when sitting, no notch behind a lifted thigh.</summary>
        public static readonly Box Pelvis = new Box(0f, 0.635f, 0f, 0.40f, 0.12f, 0.20f, 0.03f);

        public static readonly Box UpperLeg = new Box(LegX, 0.50f, 0f, 0.20f, 0.34f, 0.21f, 0.03f);
        public static readonly Box LowerLeg = new Box(LegX, 0.20f, 0f, 0.20f, 0.30f, 0.21f, 0.03f);
        /// <summary>Rounded block on the knee joint (inside both leg boxes while straight): fills the open side of a bent knee.</summary>
        public static readonly Box Knee = new Box(LegX, 0.3375f, 0f, 0.192f, 0.19f, 0.19f, 0.055f);
        /// <summary>Bottom 3 mm above the floor level 0 on which the shoe shells of the wardrobe end: no coplanar soles.</summary>
        public static readonly Box Shoe = new Box(LegX, 0.0465f, 0.03f, 0.21f, 0.087f, 0.28f, 0.03f);

        /// <summary>
        /// Upper arm: against the side of the torso, its top level with the top of the torso (a flat shoulder line, as on
        /// the blocky character). It reaches 9 cm above the shoulder joint, more than half its width, so lifted sideways
        /// its end goes a little into the torso instead of just touching it.
        /// </summary>
        public static readonly Box UpperArm = new Box(ArmX, 1.1625f, 0f, 0.15f, 0.335f, 0.15f, 0.03f);
        /// <summary>Forearm and hand in one box: its lowest <see cref="HandHeight"/> is the hand (only the colour changes).</summary>
        public static readonly Box LowerArm = new Box(ArmX, 0.8375f, 0f, 0.14f, 0.325f, 0.14f, 0.03f);
        /// <summary>Height of the hand-coloured end of <see cref="LowerArm"/>.</summary>
        public const float HandHeight = 0.10f;
        /// <summary>Rounded block on the elbow joint, the arm's counterpart of <see cref="Knee"/>.</summary>
        public static readonly Box Elbow = new Box(ArmX, 1.0125f, 0f, 0.132f, 0.132f, 0.132f, 0.045f);

        public static readonly Box Head = new Box(0f, 1.57f, 0f, 0.44f, 0.44f, 0.40f, 0.06f);
        /// <summary>Hair slab: hugs the head (3 mm proud at the sides and the back, 5 mm on top, 9 mm at the front for the fringe) with the head's own corner radius, so it reads as hair and not as a beret.</summary>
        public static readonly Box Hair = new Box(0f, 1.7375f, 0.003f, 0.446f, 0.115f, 0.412f, 0.062f);

        // Rest positions of the rig joints in root space (same numbers as BlockyCharacter / LowPolyHumanData).
        public static Vector3 PelvisJoint => BlockyCharacter.PelvisRest;
        public static Vector3 NeckJoint => PelvisJoint + BlockyCharacter.NeckRest;
        public static Vector3 ShoulderJoint => PelvisJoint + BlockyCharacter.ShoulderRightRest;
        public static Vector3 ElbowJoint => ShoulderJoint + BlockyCharacter.ElbowRest;
        public static Vector3 HipJoint => PelvisJoint + BlockyCharacter.HipRightRest;
        public static Vector3 KneeJoint => HipJoint + BlockyCharacter.KneeRest;
    }
}
