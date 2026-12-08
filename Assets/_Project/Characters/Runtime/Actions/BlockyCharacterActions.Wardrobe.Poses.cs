using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The wardrobe poses of Klocek 2.0 (<see cref="WardrobeFocus"/>): each one a calm held pose that shows the edited
    /// part to the camera standing in front, entered with one short gesture (<see cref="GestureLen"/>), after which only
    /// the breathing, a slow weight shift and a one-degree head drift are left. The hands stay far from the head (big
    /// hats, headphones, goggles) and rest at most on the side of the clothes.
    /// <list type="bullet">
    /// <item>Browse: weight on the left leg, right fist on the hip; gesture: a look down at the outfit, left and right.</item>
    /// <item>Face: arms hanging, the face straight to the camera; gesture: the head tilts to one side and the other.</item>
    /// <item>Head: arms hanging; gesture: the head turns slowly to the right and the left to show the hat from the sides.</item>
    /// <item>Torso: arms a little away from the body; gesture: a look down at the chest, the arms spread to the sides
    /// while he looks at the right sleeve, then back down.</item>
    /// <item>Legs: both fists on the hips, feet apart; gesture: a step out with each foot, a look down at the trousers.</item>
    /// <item>Feet: head down to the shoes, the right foot a little ahead and turned out; gesture: each foot in turn put
    /// forward on its heel and turned out and in, then set back.</item>
    /// </list>
    /// </summary>
    public partial class BlockyCharacterActions
    {
        /// <summary>Time between entering a tab and its gesture (the cross-fade into the pose comes first).</summary>
        const float GestureDelay = 0.3f;

        /// <summary>Gesture length per <see cref="WardrobeFocus"/> (after <see cref="GestureDelay"/>).</summary>
        static readonly float[] GestureLen = { 2.0f, 2.0f, 2.8f, 2.5f, 2.8f, 3.6f };

        /// <summary>Gesture clock a repeated gesture starts at (<see cref="WardrobeGesture"/>): the trouser step is not repeated.</summary>
        static readonly float[] GestureRepeatStart = { GestureDelay, GestureDelay, GestureDelay, GestureDelay, GestureDelay + 1.4f, GestureDelay };

        static readonly float[] BrowsePitch = { 0f, 0f, 0.6f, 20f, 1.3f, 18f, 2.0f, 0f };
        static readonly float[] BrowseYaw = { 0f, 0f, 0.6f, 9f, 1.3f, -9f, 2.0f, 0f };
        static readonly float[] FaceRoll = { 0f, 0f, 0.6f, 7f, 1.3f, -6f, 2.0f, 0f };
        static readonly float[] FaceYaw = { 0f, 0f, 0.6f, -6f, 1.3f, 6f, 2.0f, 0f };
        static readonly float[] HeadYaw = { 0f, 0f, 0.75f, 38f, 1.05f, 38f, 1.85f, -38f, 2.15f, -38f, 2.8f, 0f };
        static readonly float[] TorsoPitch = { 0f, 0f, 0.55f, 26f, 1.0f, 16f, 1.75f, 16f, 2.4f, 0f };
        static readonly float[] TorsoYaw = { 0f, 0f, 0.55f, 0f, 1.0f, 24f, 1.75f, 24f, 2.4f, 0f };
        static readonly float[] LegsPitch = { 1.4f, 0f, 1.9f, 27f, 2.3f, 25f, 2.8f, 0f };
        static readonly float[] FeetTwist = { 0.45f, 0f, 0.8f, 22f, 1.1f, -16f, 1.4f, 0f };

        static readonly Vector3 FeetRestR = new Vector3(0.155f, 0f, 0.05f), FeetRestL = new Vector3(-0.142f, 0f, 0.02f);
        static readonly Vector3 FeetHeelR = new Vector3(0.19f, 0f, 0.24f), FeetHeelL = new Vector3(-0.19f, 0f, 0.24f);
        static readonly Vector3 LegsWideR = new Vector3(0.18f, 0f, 0.025f), LegsWideL = new Vector3(-0.18f, 0f, 0.025f);

        /// <summary>
        /// Pose of one wardrobe focus. <paramref name="g"/> = gesture clock (0 = tab entered, the held pose once the
        /// gesture is over), <paramref name="life"/> = time in the wardrobe (the slow head drift).
        /// </summary>
        CharacterPose WardrobeTarget(WardrobeFocus f, in CharacterPose b, float g, float life)
        {
            var p = b;
            float u = g - GestureDelay;
            Vector2 d = HeadDrift(life);
            switch (f)
            {
                case WardrobeFocus.Browse:
                {
                    float pitch = WKeys(u, BrowsePitch), yaw = WKeys(u, BrowseYaw);
                    CalmBody(ref p, b, -0.012f, Quaternion.Euler(pitch * 0.12f, yaw * 0.3f, 0f));
                    WStand(ref p, RestSoleR + new Vector3(0.012f, 0f, 0.05f), RestSoleL, 8f, 3f);
                    WOnHip(ref p, 0);
                    WRelaxed(ref p, 1, 0.01f);
                    HeadTo(ref p, 3f + pitch + d.x, yaw + d.y, 2f);
                    break;
                }
                case WardrobeFocus.Face:
                {
                    CalmBody(ref p, b, 0.008f, Quaternion.Euler(2f, 0f, 0f));
                    WStand(ref p, RestSoleR, RestSoleL, 3f, 3f);
                    WRelaxed(ref p, 0, 0.012f);
                    WRelaxed(ref p, 1, 0.012f);
                    HeadTo(ref p, -2f + 0.6f * d.x, WKeys(u, FaceYaw) + 0.6f * d.y, WKeys(u, FaceRoll));
                    break;
                }
                case WardrobeFocus.Head:
                {
                    float yaw = WKeys(u, HeadYaw);
                    CalmBody(ref p, b, 0f, Quaternion.Euler(0f, yaw * 0.22f, 0f));
                    WStand(ref p, RestSoleR, RestSoleL, 3f, 3f);
                    WRelaxed(ref p, 0, 0.02f);
                    WRelaxed(ref p, 1, 0.02f);
                    HeadTo(ref p, 2f + d.x, yaw + d.y);
                    break;
                }
                case WardrobeFocus.Torso:
                {
                    float look = WKeys(u, TorsoPitch), yaw = WKeys(u, TorsoYaw), spread = WEnv(u, 0.55f, 1.1f, 1.75f, 2.45f);
                    CalmBody(ref p, b, 0f, Quaternion.Euler(-2f + look * 0.15f, yaw * 0.15f, 0f));
                    WStand(ref p, RestSoleR, RestSoleL, 3f, 3f);
                    var hang = new Vector3(0.405f, 0.083f, 0.05f);
                    var open = new Vector3(0.64f, 0.19f, 0.09f);
                    for (int arm = 0; arm < 2; arm++)
                        WArm(ref p, arm, Vector3.Lerp(hang, open, spread), Vector3.Lerp(new Vector3(0.45f, 0f, -1f), new Vector3(0.2f, -0.4f, -1f), spread));
                    HeadTo(ref p, 4f + look + d.x, yaw + d.y);
                    break;
                }
                case WardrobeFocus.Legs:
                {
                    float sR = Smoother01(u / 0.7f), sL = Smoother01((u - 0.65f) / 0.7f);
                    float hR = Mathf.Sin(Mathf.PI * sR), hL = Mathf.Sin(Mathf.PI * sL);
                    float look = WKeys(u, LegsPitch);
                    CalmBody(ref p, b, 0.02f * (hL - hR), Quaternion.Euler(look * 0.25f, 0f, 0f));
                    // The stepping foot swings a little forward as it lifts: a foot lifted straight up would bend the
                    // knee forward and dip the toe (no ankle), ahead of the hip it stays level.
                    Vector3 arc = new Vector3(0f, 0.02f, 0.08f);
                    Vector3 soleR = Vector3.Lerp(RestSoleR, LegsWideR, sR) + arc * hR;
                    Vector3 soleL = Vector3.Lerp(RestSoleL, LegsWideL, sL) + arc * hL;
                    WStand(ref p, soleR, soleL, 3f + 3f * sR, 3f + 3f * sL);
                    WOnHip(ref p, 0);
                    WOnHip(ref p, 1);
                    HeadTo(ref p, 3f + look + d.x, d.y);
                    break;
                }
                case WardrobeFocus.Feet:
                {
                    float eR = WEnv(u, 0f, 0.45f, 1.35f, 1.8f), eL = WEnv(u, 1.8f, 2.25f, 3.15f, 3.6f);
                    float tR = WKeys(u, FeetTwist), tL = WKeys(u - 1.8f, FeetTwist);
                    float yaw = 9f * (eR - eL);
                    CalmBody(ref p, b, -0.025f * eR + 0.025f * eL, Quaternion.Euler(6f, yaw * 0.3f, 0f));
                    Vector3 soleR = Vector3.Lerp(FeetRestR, FeetHeelR, eR) + Vector3.up * (0.035f * Mathf.Sin(Mathf.PI * eR));
                    Vector3 soleL = Vector3.Lerp(FeetRestL, FeetHeelL, eL) + Vector3.up * (0.035f * Mathf.Sin(Mathf.PI * eL));
                    WStand(ref p, soleR, soleL, 12f + tR, 3f + tL);
                    float bal = 0.03f * Mathf.Max(eR, eL);
                    WRelaxed(ref p, 0, 0.015f + bal);
                    WRelaxed(ref p, 1, 0.015f + bal);
                    HeadTo(ref p, 24f + d.x, yaw + d.y);
                    break;
                }
            }
            return p;
        }
    }
}
