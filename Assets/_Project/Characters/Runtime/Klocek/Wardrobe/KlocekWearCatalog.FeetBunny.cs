using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Bunny slippers: the slipper is the bunny, its head is the toe. A puffy fur body on a thick felt sole, a fat white
    /// woolly cuff round the ankle and a cotton tail at the heel; on the toe a muzzle of two white puffs with a
    /// nose in the cleft, two buck teeth under it and whiskers out of the cheeks, glossy eyes with a glint, and two ears
    /// standing in front of the shin (clear of the trouser hem): the inner one upright, the outer one flopped forward.
    /// Paw pads under the sole show when the foot lifts.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static void BunnySlippers(KlocekWearBuilder b)
        {
            // A blunt toe (the face), a square heel, a flat inner wall and a 3 cm sole as wide as the upper on the inner
            // side: the dark base shoe stays inside everywhere (a rounder shape let its edges out between the feet).
            var up = LowLast(0.012f, 0.084f, 3.6f);
            up.Out = 0.118f;
            up.Taper = 0.02f;
            up.Flat = 0.92f;
            up.ToeP = 5f;
            up.HeelP = 8f;
            var sole = SoleOf(up, 0.03f, 0f, 0f, 0.003f, 8f);
            sole.In = ShX - ShIn;
            sole.Bot = _ => 0.001f; // the paw pads are what touches the floor
            sole.Stations = 6;
            sole.Seg = 10;

            b.Tex(WearTex.Fur, null, 0.7f);
            Foot(b, WearTone.Main, up);
            BunnyEars(b, up);

            b.Tex(WearTex.Wool, null, 0.7f);
            // Cuff: a fat woolly roll round the ankle, standing 3.5 cm above the slipper (its inside goes down into the
            // trouser leg); the inner side stays at the limit, the roll hangs over the other three sides.
            const float Rx = 0.1135f, Rz = 0.126f, Cx = ShIn + Rx + 0.002f, Cz = -0.005f;
            b.Loft(LowerLeg, WearTone.White, 12, new[]
            {
                KlocekWearBuilder.Ring(Cx, 0.1f, Cz, Rx - 0.012f, Rz - 0.012f, 5f),
                KlocekWearBuilder.Ring(Cx, 0.133f, Cz, Rx + 0.002f, Rz + 0.002f, 5f),
                KlocekWearBuilder.Ring(Cx, 0.151f, Cz, Rx + 0.002f, Rz + 0.002f, 5f),
                KlocekWearBuilder.Ring(Cx, 0.161f, Cz, Rx - 0.007f, Rz - 0.007f, 5f),
                KlocekWearBuilder.Ring(Cx, 0.157f, Cz, Rx - 0.018f, Rz - 0.018f, 5f),
                KlocekWearBuilder.Ring(Cx, 0.13f, Cz, Rx - 0.022f, Rz - 0.022f, 5f),
            }, true);
            // Cotton tail.
            b.Ball(LowerLeg, WearTone.White, ShX, 0.08f, -0.152f, 0.037f, 0.036f, 0.032f, 9, 5, 2f, true);
            // Muzzle: two puffs side by side at the front of the toe.
            foreach (float side in new[] { -1f, 1f })
                b.Ball(LowerLeg, WearTone.White, ShX + side * 0.027f, 0.05f, 0.19f, 0.03f, 0.024f, 0.024f, 7, 4, 2f, true);

            b.Tex(WearTex.Plastic);
            b.Ball(LowerLeg, WearTone.Deep, ShX, 0.068f, 0.203f, 0.014f, 0.0095f, 0.011f, 6, 3, 2f, true);
            var tilt = Quaternion.Euler(-43f, 0f, 0f); // the toe slopes down to the front there
            foreach (float side in new[] { -1f, 1f })
            {
                // Buck teeth coming out from under the puffs (square, a flat face to the front).
                float tx = ShX + side * 0.0072f;
                b.Tube(LowerLeg, WearTone.White, 4, new[] { 0.0074f, 0.0066f }, new[] { V(tx, 0.05f, 0.198f), V(tx, 0.029f, 0.208f) }, true, 1, 1f, 2f, new Vector3(1f, 0f, 1f));
                var eye = V(ShX + side * 0.043f, 0f, 0.171f);
                eye.y = up.Y(eye.x, eye.z) - 0.001f;
                b.Ball(LowerLeg, WearTone.Black, eye.x, eye.y, eye.z, 0.0125f, 0.0155f, 0.0085f, 7, 4, 2f, true, tilt);
                Vector3 glint = eye + tilt * new Vector3(0.0035f, 0.0055f, 0.0068f);
                b.Ball(LowerLeg, WearTone.White, glint.x, glint.y, glint.z, 0.004f, 0.004f, 0.004f, 5, 2, 2f, true);
            }

            // Whiskers: two a cheek, shorter between the feet.
            b.Plain();
            foreach (float side in new[] { -1f, 1f })
            {
                float reach = side > 0f ? 0.112f : 0.1f;
                foreach (float dy in new[] { 0.015f, -0.012f })
                    b.Tube(LowerLeg, WearTone.Charcoal, 3, new[] { 0.0022f },
                        new[] { V(ShX + side * 0.045f, 0.049f + dy * 0.3f, 0.204f), V(ShX + side * reach, 0.049f + dy, 0.193f) }, true, 0);
            }

            b.Tex(WearTex.Felt);
            Foot(b, WearTone.Pale, sole);
            // Paw pads: flat buttons (three rows: a wall through the underside of the sole, then a low cone), their
            // faces 2.5..5 mm below the sole.
            b.Ball(LowerLeg, WearTone.Main, ShX, 0.001f, -0.025f, 0.058f, 0.005f, 0.06f, 7, 3, 2.6f, true);
            foreach (float dx in new[] { -0.054f, 0f, 0.054f })
                b.Ball(LowerLeg, WearTone.Main, ShX + dx, 0.001f, dx == 0f ? 0.105f : 0.09f, 0.024f, 0.005f, 0.031f, 5, 3, 2f, true);
        }

        /// <summary>The ears (fur, set by the caller) with their felt linings, on the head in front of the shin.</summary>
        static void BunnyEars(KlocekWearBuilder b, Last up)
        {
            const float Z = 0.138f, Wide = 2.5f;
            // Inner ear of the pair: upright, leaning a little towards the other foot.
            float x = ShX - 0.036f, y = up.Y(x, Z);
            b.Tube(LowerLeg, WearTone.Main, 6, new[] { 0.0065f, 0.0088f, 0.008f, 0.003f },
                new[] { V(x, y - 0.012f, Z), V(x - 0.004f, y + 0.032f, Z + 0.003f), V(x - 0.007f, y + 0.078f, Z + 0.002f), V(x - 0.008f, y + 0.114f, Z - 0.003f) },
                true, 1, Wide, 2f, Vector3.right);
            // Outer ear: flopped forward over its own lower half (the fold shows its furry back).
            float x2 = ShX + 0.036f, y2 = up.Y(x2, Z);
            b.Tube(LowerLeg, WearTone.Main, 6, new[] { 0.0065f, 0.0088f, 0.008f, 0.0072f, 0.0068f, 0.003f },
                new[]
                {
                    V(x2, y2 - 0.012f, Z), V(x2 + 0.004f, y2 + 0.032f, Z + 0.003f), V(x2 + 0.008f, y2 + 0.07f, Z + 0.006f),
                    V(x2 + 0.014f, y2 + 0.093f, Z + 0.022f), V(x2 + 0.02f, y2 + 0.078f, Z + 0.042f), V(x2 + 0.024f, y2 + 0.054f, Z + 0.05f),
                },
                true, 1, Wide, 2f, Vector3.right);
            // Linings: lens-shaped inlays 3 mm proud of the front of the ears.
            b.Tex(WearTex.Felt);
            b.Ball(LowerLeg, WearTone.Pale, x - 0.0055f, y + 0.054f, Z + 0.01f, 0.0125f, 0.034f, 0.004f, 6, 3, 2f, true, Quaternion.Euler(0f, 0f, 4f));
            b.Ball(LowerLeg, WearTone.Pale, x2 + 0.005f, y2 + 0.046f, Z + 0.0115f, 0.0125f, 0.03f, 0.004f, 6, 3, 2f, true, Quaternion.Euler(4f, 0f, -5f));
        }
    }
}
