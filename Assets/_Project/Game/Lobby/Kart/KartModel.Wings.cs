using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// Go-kart model, part 3 (2026-12-02): Formula 1 style nose and wings instead of the wide nose box, the front lip
    /// and the rear bumper fairing. A narrow tapered nose dropping to the front wing; front wing = a low main plane
    /// across the whole front, three stacked flaps on each side (steeper towards the back), tall endplates with
    /// footplates, two pylons under the nose; rear wing = main plane and a steep upper flap between endplates with
    /// louvres, carried by two pylons from a small crash structure (with the brake light). Elements in carbon black,
    /// nose and endplates in the livery colour.
    /// </summary>
    public static partial class KartModel
    {
        private static void BuildWings(Transform body, KartLivery livery)
        {
            var paint = new ProcMesh();  // livery colour
            var carbon = new ProcMesh(); // wing elements, pylons
            var stripe = new ProcMesh();

            // nose: elliptical cone from the front panel down to the wing
            paint.At(new Vector3(0f, 0.2f, 0.57f), Quaternion.Euler(102f, 0f, 0f), new Vector3(1.25f, 1f, 0.72f)).Lathe(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.1f, 0f), new Vector2(0.104f, 0.04f), new Vector2(0.095f, 0.14f), new Vector2(0.075f, 0.26f),
                new Vector2(0.055f, 0.35f), new Vector2(0.04f, 0.4f), new Vector2(0.02f, 0.425f), new Vector2(0f, 0.43f),
            }, 24, 50f);
            stripe.At(new Vector3(0f, 0.214f, 0.76f), Quaternion.Euler(14f, 0f, 0f)).RoundBox(new Vector3(0.05f, 0.008f, 0.3f), 0.003f, 2); // nose stripe

            // front wing
            const float fz = 0.9f, span = 0.56f;
            carbon.At(new Vector3(0f, 0.064f, fz), Quaternion.Euler(5f, 0f, 0f)).RoundBox(new Vector3(span * 2f - 0.02f, 0.016f, 0.2f), 0.0079f, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 3; k++)
                {
                    float w = 0.4f - k * 0.03f, x = s * (span - 0.01f - w * 0.5f);
                    var flap = new Vector3(x, 0.084f + k * 0.026f, fz - 0.07f - k * 0.04f);
                    carbon.At(flap, Quaternion.Euler(18f + k * 13f, 0f, 0f)).RoundBox(new Vector3(w, 0.01f, 0.07f), 0.0049f, 2);
                }
                stripe.At(new Vector3(s * (span - 0.01f - 0.17f), 0.148f, fz - 0.15f), Quaternion.Euler(44f, 0f, 0f)).RoundBox(new Vector3(0.34f, 0.004f, 0.02f), 0.0019f, 2); // top flap edge
                // endplate with a footplate, slightly rounded top
                paint.At(new Vector3(s * span, 0.11f, fz - 0.04f)).RoundBox(new Vector3(0.012f, 0.13f, 0.3f), 0.0059f, 3);
                paint.At(new Vector3(s * (span - 0.018f), 0.05f, fz - 0.04f)).RoundBox(new Vector3(0.04f, 0.01f, 0.28f), 0.0049f, 2);
                // pylon under the nose
                carbon.At(new Vector3(s * 0.045f, 0.098f, fz + 0.02f), Quaternion.Euler(-10f, 0f, 0f)).RoundBox(new Vector3(0.01f, 0.06f, 0.07f), 0.0049f, 2);
            }

            // rear wing on two pylons from a crash structure
            const float rz = -0.84f, rspan = 0.5f;
            paint.At(new Vector3(0f, 0.17f, rz)).RoundBox(new Vector3(0.15f, 0.08f, 0.1f), 0.02f, 3);
            for (int s = -1; s <= 1; s += 2)
            {
                carbon.At(new Vector3(s * 0.11f, 0.355f, rz + 0.01f), Quaternion.Euler(-6f, 0f, 0f)).RoundBox(new Vector3(0.014f, 0.36f, 0.08f), 0.0069f, 2);
                paint.At(new Vector3(s * rspan, 0.51f, rz - 0.01f)).RoundBox(new Vector3(0.012f, 0.28f, 0.28f), 0.0059f, 3);
                for (int k = 0; k < 4; k++) // louvres on the endplate
                    carbon.At(new Vector3(s * (rspan + 0.007f), 0.43f + k * 0.03f, rz + 0.06f), Quaternion.Euler(-30f, 0f, 0f)).RoundBox(new Vector3(0.004f, 0.006f, 0.08f), 0.0019f, 1);
            }
            carbon.At(new Vector3(0f, 0.54f, rz), Quaternion.Euler(9f, 0f, 0f)).RoundBox(new Vector3(rspan * 2f - 0.01f, 0.02f, 0.18f), 0.0099f, 3);
            carbon.At(new Vector3(0f, 0.6f, rz - 0.1f), Quaternion.Euler(30f, 0f, 0f)).RoundBox(new Vector3(rspan * 2f - 0.01f, 0.012f, 0.1f), 0.0059f, 2);
            stripe.At(new Vector3(0f, 0.627f, rz - 0.145f), Quaternion.Euler(30f, 0f, 0f)).RoundBox(new Vector3(rspan * 2f - 0.03f, 0.004f, 0.018f), 0.0019f, 2);

            Piece(body, "NoseWings", paint.ToMesh("KartNoseWings"), livery.BodyMat);
            Piece(body, "WingElements", carbon.ToMesh("KartWingElements"), Black);
            Piece(body, "WingStripes", stripe.ToMesh("KartWingStripes"), livery.StripeMat);
        }
    }
}
