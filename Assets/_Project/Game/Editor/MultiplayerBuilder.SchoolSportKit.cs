using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the sports kit - balls with proper covers (SchoolSportArt), padded gym mats with rounded edges,
    /// fold seams and carrying straps, cast-iron weight plates and the plate tree they hang on. Local frame, like SBox.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>0 basketball, 1 football, 2 volleyball, 3 / 4 medicine balls (dark / red); radius in metres.</summary>
        private static void SchoolSportBall(int kind, Vector3 c, float radius, float yaw, int seg = 16)
        {
            var m = kind == 0 ? SM.BallBasket : kind == 1 ? SM.BallFoot : kind == 2 ? SM.BallVolley : kind == 3 ? SM.BallMedicine : SM.BallMedicineRed;
            SBallUv(m, c, radius, seg, Quaternion.Euler(Mathf.Repeat(yaw * 1.7f, 50f) - 25f, yaw, Mathf.Repeat(yaw * 0.6f, 30f) - 15f));
        }

        /// <summary>Standard size of each ball kind (radius).</summary>
        private static float SchoolBallRadius(int kind) => kind == 0 ? 0.12f : kind == 1 ? 0.11f : kind == 2 ? 0.105f : 0.17f;

        /// <summary>
        /// A gym mat lying flat, centre of its bottom at <paramref name="c"/>: 2 x 1 m, 0.1 m thick, rounded edges, two
        /// fold seams across the top, a piping band round the side, two straps at each short end.
        /// </summary>
        private static void SchoolGymMat(Material m, Vector3 c, float yaw, float thick = 0.1f)
        {
            var q = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float x, float y, float z) => c + q * new Vector3(x, y, z);
            SRoundBox(m, L(0f, thick * 0.5f, 0f), new Vector3(2f, thick, 1f), thick * 0.38f, 3, q);
            // fold seams across the top (the cover is sewn in three sections)
            foreach (float x in new[] { -0.667f, 0.667f })
                SBox(SM.MatStrap, L(x, thick + 0.0015f, 0f), new Vector3(0.012f, 0.003f, 1f - thick * 0.8f), q, FaceTop);
            // piping round the middle of the sides
            SBox(SM.MatStrap, L(0f, thick * 0.5f, 0.5005f), new Vector3(2f - thick * 0.76f, 0.008f, 0.004f), q, FaceSides);
            SBox(SM.MatStrap, L(0f, thick * 0.5f, -0.5005f), new Vector3(2f - thick * 0.76f, 0.008f, 0.004f), q, FaceSides);
            // carrying straps: a flat loop standing off each short end
            foreach (float sx in new[] { -1f, 1f })
            foreach (float z in new[] { -0.28f, 0.28f })
            {
                SBox(SM.MatStrap, L(sx * 1.018f, thick * 0.5f, z), new Vector3(0.006f, thick * 0.32f, 0.16f), q);
                foreach (float e in new[] { -0.075f, 0.075f }) SBox(SM.MatStrap, L(sx * 1.009f, thick * 0.5f, z + e), new Vector3(0.018f, thick * 0.32f, 0.012f), q);
            }
        }

        /// <summary>A stack of mats, bottom at <paramref name="c"/>; every <paramref name="redEvery"/>-th one red, each turned a little.</summary>
        private static void SchoolMatStack(Vector3 c, float yaw, int count, int redEvery = 4)
        {
            for (int i = 0; i < count; i++)
            {
                var off = Quaternion.Euler(0f, yaw, 0f) * new Vector3(Rn(-0.05f, 0.05f), 0f, Rn(-0.04f, 0.04f));
                SchoolGymMat(i % redEvery == redEvery - 1 ? SM.MatRed : SM.MatBlue, c + off + Vector3.up * (i * 0.1f), yaw + Rn(-2.5f, 2.5f));
            }
        }

        /// <summary>A cast-iron weight plate: centre <paramref name="c"/>, its hole along <paramref name="axis"/>.</summary>
        private static void SchoolWeightPlate(Vector3 c, Vector3 axis, float r)
        {
            axis = axis.normalized;
            float t = 0.022f + r * 0.08f;
            SCyl(SM.MetalDark, c - axis * (t * 0.5f), c + axis * (t * 0.5f), r, 24);
            SCyl(SM.MetalDark, c - axis * (t * 0.5f + 0.006f), c + axis * (t * 0.5f + 0.006f), r * 0.86f, 24, false); // the raised rim's inner step
            SCyl(SM.Metal, c - axis * (t * 0.5f + 0.01f), c + axis * (t * 0.5f + 0.01f), 0.055f, 16);                 // the hub
            SCyl(SM.Black, c - axis * (t * 0.5f + 0.011f), c + axis * (t * 0.5f + 0.011f), 0.027f, 12);                // the hole
        }

        /// <summary>A plate tree: a post on crossed feet with three pegs each side, the plates hung on them (prototype).</summary>
        private static void SchoolPlateTree()
        {
            SB(SM.MetalDark, 0f, 0.025f, 0f, 0.7f, 0.05f, 0.08f);
            SB(SM.MetalDark, 0f, 0.025f, 0f, 0.08f, 0.05f, 0.6f);
            SCyl(SM.MetalDark, new Vector3(0f, 0.05f, 0f), new Vector3(0f, 1.25f, 0f), 0.03f, 10);
            float[] h = { 0.3f, 0.66f, 1.0f }, r = { 0.225f, 0.17f, 0.12f };
            for (int i = 0; i < 3; i++)
            foreach (float s in new[] { -1f, 1f })
            {
                var a = new Vector3(0f, h[i], 0f);
                var b = new Vector3(0f, h[i] + 0.03f, s * 0.2f);
                SCyl(SM.Steel, a, b, 0.018f, 8);
                int n = i == 0 ? 2 : 1 + (int)(s + 1f) / 2;
                for (int k = 0; k < n; k++)
                {
                    // hanging on the peg: the hole sits on it, the plate's top edge leans on the one behind
                    float z = s * (0.06f + k * 0.045f);
                    SchoolWeightPlate(new Vector3(0f, h[i] - 0.009f + z * 0.15f * s, z), Vector3.forward, r[i]);
                }
            }
            SC(0f, 0.62f, 0f, 0.7f, 1.24f, 0.62f);
        }
    }
}
