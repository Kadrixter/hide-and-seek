using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Trousers 1..8 (pieces in .LegsParts.cs; 9..13 in .Legs2.cs, 14..21 in .Legs3.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] LegItems() => new[]
        {
            I("Dżinsy", 0x34548a, b =>
            {
                // Straight five-pocket denim: J-stitched fly, curved front pockets, back pockets with the stitched V,
                // a leather belt through the loops and turned-up hems showing the lighter inside of the cloth.
                var thigh = LgThighProfile();
                var shin = LgShinProfile();
                b.Tex(WearTex.Denim);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Tex(WearTex.Denim, null, 0.8f);
                LgBand(b, LowerLeg, WearTone.Light, shin, 0.074f, 0.114f, 0.0025f);
                LgBelt(b, WearTone.Brown, WearTone.Silver, WearTone.Main, WearTex.Denim);
                LgFly(b, WearTone.Gold);
                b.Tex(WearTex.Denim);
                LgFrontPockets(b, WearTone.Dark);
                LgBackPockets(b, WearTone.Main, WearTone.Gold, true);
                b.Tex(WearTex.Metal);
                Vector3 rv = LgOnHips(0.2f, 0.586f, 1f, 0.002f);
                b.Ball(Pelvis, WearTone.Gold, rv.x, rv.y, rv.z, 0.0055f, 0.0055f, 0.0055f, 6, 3, 2f, true);
            }),
            I("Dresy", 0x232427, b =>
            {
                // Cotton joggers: ribbed waistband with a drawstring, two stripes down each side, slanted pockets,
                // a little bagginess over the ribbed ankle cuffs.
                var thigh = LgThighProfile();
                var shin = new[]
                {
                    S(0.112f, 0.1f, 0.105f, 5f), S(0.118f, 0.1075f, 0.1115f), S(0.14f, 0.111f, 0.1155f),
                    S(0.30f, ShinRx, ShinRz), S(0.335f, 0.104f, 0.11f),
                };
                b.Tex(WearTex.Cotton);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Tex(WearTex.Knit, null, 0.7f);
                b.Loft(LowerLeg, WearTone.Dark, 16, new[]
                {
                    KlocekWearBuilder.Ring(LgX, 0.076f, 0f, 0f, 0f), KlocekWearBuilder.Ring(LgX, 0.078f, 0f, 0.104f, 0.108f, 5f),
                    KlocekWearBuilder.Ring(LgX, 0.084f, 0f, 0.1095f, 0.1135f, 6f), KlocekWearBuilder.Ring(LgX, 0.118f, 0f, 0.1095f, 0.1135f, 6f),
                    KlocekWearBuilder.Ring(LgX, 0.118f, 0f, 0.1f, 0.104f, 6f),
                }, true);
                LgWaist(b, WearTone.Dark, 0.626f, 0.664f, 0.005f);
                LgLampas(b, UpperLeg, WearTone.White, thigh, 0.345f, 0.558f, 0.015f, WearTone.Main);
                LgLampas(b, LowerLeg, WearTone.White, shin, 0.145f, 0.322f, 0.015f, WearTone.Main);
                b.Tex(WearTex.Cotton);
                LgFrontPockets(b, WearTone.Dark, 0.622f, 0.0024f);
                // Drawstring with plastic tips.
                float z = HipRz + 0.005f;
                b.Plain();
                b.Tube(Pelvis, WearTone.White, 4, new[] { 0.003f }, new[] { V(0.012f, 0.642f, z + 0.002f), V(0.02f, 0.62f, z + 0.004f), V(0.024f, 0.598f, z + 0.004f) }, true, 1);
                b.Tex(WearTex.Plastic);
                b.Ball(Pelvis, WearTone.Gray, 0.0245f, 0.591f, z + 0.004f, 0.0045f, 0.01f, 0.0045f, 6, 3, 2f, true);
            }),
            I("Szorty", 0xd8c3a0, b =>
            {
                // Chino shorts with turned-up hems, belt, slanted pockets and a buttoned back pocket; bare legs,
                // white ankle socks with a stripe.
                var thigh = new[]
                {
                    S(0.428f, 0.1f, 0.108f, 5f), S(0.432f, 0.1125f, 0.1195f), S(0.56f, LegRx, ThighRz),
                    S(0.6f, 0.1025f, 0.112f), S(0.668f, 0.09f, 0.094f, 5f), S(0.677f, 0.074f, 0.079f, 4f),
                };
                b.Tex(WearTex.Canvas);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgBand(b, UpperLeg, WearTone.Main, thigh, 0.43f, 0.468f, 0.003f);
                LgBelt(b, WearTone.Brown, WearTone.Gold, WearTone.Main, WearTex.Canvas);
                LgFly(b, WearTone.Dark);
                b.Tex(WearTex.Canvas);
                LgFrontPockets(b, WearTone.Dark);
                b.Pair(Pelvis, 0.098f, 0.6f, -(HipRz + 0.0045f), 0.08f, 0.05f, 0.006f, 0.0025f, WearTone.Main);
                b.Tex(WearTex.Plastic);
                b.Ball(Pelvis, WearTone.Brown, 0.098f, 0.613f, -(HipRz + 0.0105f), 0.006f, 0.006f, 0.003f, 6, 3, 2f, true);
                LgBareLegs(b, 0.47f, 0.15f, WearTone.White, WearTone.Red);
            }),
            I("Bojówki", 0x5b6b3a, b =>
            {
                // Roomy canvas cargo trousers: bellows pockets with buttoned flaps on the thighs, a small pocket on
                // the right shin, webbing belt with a plastic clip, reinforced seat.
                var thigh = LgThighProfile(LegRx, 0.119f);
                var shin = LgShinProfile();
                b.Tex(WearTex.Canvas);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                LgBand(b, LowerLeg, WearTone.Main, shin, 0.074f, 0.104f, 0.0025f);
                float side = LgX + LegRx;
                b.Pair(UpperLeg, side + 0.0035f, 0.45f, 0.004f, 0.015f, 0.12f, 0.125f, 0.006f, WearTone.Main);
                b.Pair(UpperLeg, side + 0.0105f, 0.5f, 0.004f, 0.012f, 0.038f, 0.134f, 0.005f, WearTone.Dark);
                b.Pair(LowerLeg, side + 0.0015f, 0.2f, -0.01f, 0.011f, 0.075f, 0.075f, 0.004f, WearTone.Main);
                b.Tex(WearTex.Plastic);
                b.Ball(UpperLeg, WearTone.Black, side + 0.0175f, 0.492f, 0.004f, 0.003f, 0.007f, 0.007f, 6, 3, 2f, true);
                b.Tex(WearTex.Canvas, null, 0.6f);
                LgWaist(b, WearTone.Black, 0.636f, 0.662f, 0.004f);
                b.Tex(WearTex.Plastic);
                b.Box(Pelvis, 0f, 0.649f, HipRz + 0.008f, 0.06f, 0.032f, 0.009f, 0.006f, WearTone.Black);
                b.Tex(WearTex.Canvas);
                b.Pair(Pelvis, 0.075f, 0.649f, HipRz + 0.0065f, 0.014f, 0.034f, 0.006f, 0.0025f, WearTone.Main);
                b.Box(Pelvis, 0f, 0.649f, -(HipRz + 0.0065f), 0.014f, 0.034f, 0.006f, 0.0025f, WearTone.Main);
                LgFrontPockets(b, WearTone.Dark);
                LgBackPockets(b, WearTone.Dark, WearTone.Dark, false, 0.598f, 0.05f);
                LgFly(b, WearTone.Dark);
            }),
            I("Ogrodniczki", 0x1e5bb8, b =>
            {
                // Denim dungarees: waistband standing over the shirt hem, a bib with a chest pocket on the shirt,
                // braces over the shoulders with metal clasps and buttons, a hammer loop and turned-up hems.
                var thigh = LgThighProfile();
                var shin = LgShinProfile();
                const float bibZ = 0.15f;
                b.Tex(WearTex.Denim);
                b.Loft(Pelvis, WearTone.Main, 20, new[]
                {
                    KlocekWearBuilder.Ring(0f, 0.553f, 0f, 0f, 0f), KlocekWearBuilder.Ring(0f, 0.556f, 0f, 0.1885f, 0.104f, 5f),
                    KlocekWearBuilder.Ring(0f, 0.5665f, 0f, HipRx, HipRz, 6f), KlocekWearBuilder.Ring(0f, 0.625f, 0f, HipRx, HipRz, 6f),
                    KlocekWearBuilder.Ring(0f, 0.665f, 0f, 0.219f, 0.151f, 6f), KlocekWearBuilder.Ring(0f, 0.7f, 0f, 0.22f, 0.159f, 6f),
                    KlocekWearBuilder.Ring(0f, 0.7f, 0f, 0.205f, 0.125f, 6f), KlocekWearBuilder.Ring(0f, 0.704f, 0f, 0f, 0f),
                });
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                LgBand(b, LowerLeg, WearTone.Light, shin, 0.074f, 0.11f, 0.0025f);
                // Bib and its pocket (over shirts: the shirt front is at 0.1415).
                b.Box(Body, 0f, 0.8775f, bibZ, 0.22f, 0.365f, 0.009f, 0.004f, WearTone.Main);
                b.Box(Body, 0f, 0.95f, bibZ + 0.0065f, 0.11f, 0.09f, 0.006f, 0.0025f, WearTone.Main);
                b.Plain();
                b.Box(Body, 0f, 0.99f, bibZ + 0.008f, 0.11f, 0.008f, 0.006f, 0.002f, WearTone.Gold);
                b.Tex(WearTex.Denim);
                b.Tube(Body, WearTone.Main, 6, new[] { 0.003f }, new[]
                {
                    V(0.1f, 1.045f, bibZ), V(0.12f, 1.276f, bibZ), V(0.12f, 1.312f, 0.13f), V(0.12f, 1.334f, 0.085f), V(0.12f, 1.334f, -0.085f),
                    V(0.12f, 1.312f, -0.13f), V(0.12f, 1.276f, -bibZ), V(0.1f, 0.69f, -bibZ),
                }, true, 1, 0.015f / 0.003f, 4f, Vector3.right);
                b.Tex(WearTex.Metal);
                b.Pair(Body, 0.1f, 1.025f, bibZ + 0.0075f, 0.036f, 0.04f, 0.006f, 0.003f, WearTone.Silver);
                b.Ball(Body, WearTone.Gold, 0.1f, 1.01f, bibZ + 0.011f, 0.009f, 0.009f, 0.004f, 6, 2, 2f, true);
                b.Ball(Body, WearTone.Gold, 0.1f, 0.69f, -(bibZ + 0.006f), 0.009f, 0.009f, 0.004f, 6, 2, 2f, true);
                b.Ball(Pelvis, WearTone.Gold, 0.2215f, 0.685f, 0.05f, 0.004f, 0.009f, 0.009f, 6, 2, 2f, true);
                b.Tex(WearTex.Denim);
                b.Box(UpperLeg, LgX + LegRx + 0.004f, 0.52f, -0.03f, 0.008f, 0.07f, 0.02f, 0.003f, WearTone.Main);
                LgBackPockets(b, WearTone.Main, WearTone.Gold, true);
            }),
            I("Spodnie robocze", 0x4a4f57, b =>
            {
                // Work trousers: two-tone canvas with black reinforced knees (pads on the shins), a ruler pocket and a
                // hammer loop, reflective bands round the shins, a belt with a steel buckle.
                var thigh = LgThighProfile(LegRx, 0.118f);
                var shin = LgShinProfile();
                b.Tex(WearTex.Canvas);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                // Knee reinforcement in two parts (thigh / shin) so it follows a bent knee.
                b.Tex(WearTex.Canvas, null, 0.7f);
                b.Pair(UpperLeg, LgX, 0.385f, 0.1205f, 0.15f, 0.08f, 0.01f, 0.005f, WearTone.Black);
                b.Pair(LowerLeg, LgX, 0.27f, 0.1165f, 0.15f, 0.11f, 0.01f, 0.005f, WearTone.Black);
                b.Box(UpperLeg, LgX + LegRx + 0.003f, 0.47f, 0.02f, 0.008f, 0.15f, 0.05f, 0.003f, WearTone.Black);
                b.Box(UpperLeg, LgX + LegRx + 0.0085f, 0.545f, 0.02f, 0.004f, 0.012f, 0.026f, 0.0015f, WearTone.Yellow);
                b.Box(UpperLeg, -(LgX + LegRx + 0.004f), 0.53f, -0.035f, 0.008f, 0.07f, 0.018f, 0.003f, WearTone.Black);
                b.Tex(WearTex.Metal);
                LgBand(b, LowerLeg, WearTone.Silver, shin, 0.15f, 0.172f, 0.003f);
                LgBelt(b, WearTone.Black, WearTone.Silver, WearTone.Main, WearTex.Canvas);
                b.Tex(WearTex.Canvas);
                LgFrontPockets(b, WearTone.Black);
                LgBackPockets(b, WearTone.Black, WearTone.Black, false);
                LgFly(b, WearTone.Yellow);
            }),
            I("Piżama", 0x8fb8e8, b =>
            {
                // Flannel pyjama bottoms: wide soft legs in stripes, a shirred elastic waist with a tied cord,
                // piped hems falling over the feet.
                var thigh = LgThighProfile(0.111f, 0.12f);
                var shin = new[]
                {
                    S(0.072f, 0.104f, 0.11f, 5f), S(0.078f, 0.1135f, 0.1195f), S(0.2f, 0.1115f, 0.117f),
                    S(0.30f, ShinRx, ShinRz), S(0.335f, 0.104f, 0.11f),
                };
                b.Tex(WearTex.StripesV, WearTone.Pale, 0.45f);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Tex(WearTex.Cotton);
                LgBand(b, LowerLeg, WearTone.Dark, shin, 0.078f, 0.09f, 0.0025f);
                b.Tex(WearTex.Knit, null, 0.5f);
                LgWaist(b, WearTone.Main, 0.628f, 0.664f, 0.006f);
                b.Tex(WearTex.Cotton);
                float z = HipRz + 0.006f;
                b.Tube(Pelvis, WearTone.Pale, 6, new[] { 0.0032f }, new[] { V(-0.006f, 0.646f, z), V(0.012f, 0.62f, z + 0.004f), V(0.016f, 0.6f, z + 0.004f) }, false, 2);
                b.Tube(Pelvis, WearTone.Pale, 6, new[] { 0.0032f }, new[] { V(0.006f, 0.646f, z), V(-0.008f, 0.622f, z + 0.004f), V(-0.006f, 0.596f, z + 0.004f) }, false, 2);
                b.Ball(Pelvis, WearTone.Pale, 0f, 0.646f, z + 0.002f, 0.009f, 0.008f, 0.006f, 8, 4);
            }),
            I("Dzwony disco", 0x7b3fa0, b =>
            {
                // Satin flares: hip-tight, bell legs from the knee down, a wide white belt with a big gold buckle and
                // a sequin stripe down the outside of each leg.
                var thigh = LgThighProfile();
                var shin = new[]
                {
                    S(0.064f, 0.13f, 0.132f, 5f), S(0.07f, 0.142f, 0.146f), S(0.13f, 0.13f, 0.136f), S(0.22f, 0.116f, 0.12f),
                    S(0.30f, ShinRx, ShinRz), S(0.335f, 0.104f, 0.11f),
                };
                b.Tex(WearTex.Plastic);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 20, shin);
                LgKnee(b, WearTone.Main);
                LgWaist(b, WearTone.White, 0.626f, 0.664f, 0.005f);
                b.Tex(WearTex.Metal);
                b.Box(Pelvis, 0f, 0.645f, HipRz + 0.008f, 0.07f, 0.048f, 0.008f, 0.006f, WearTone.Gold);
                b.Box(Pelvis, 0f, 0.645f, HipRz + 0.0115f, 0.04f, 0.02f, 0.006f, 0.003f, WearTone.Gold);
                b.Tex(WearTex.Scales, WearTone.Gold, 0.35f);
                LgLampas(b, UpperLeg, WearTone.Silver, thigh, 0.34f, 0.556f, 0.012f);
                var path = new Vector3[5];
                for (int i = 0; i < path.Length; i++) path[i] = LgOnLeg(shin, Mathf.Lerp(0.322f, 0.075f, i / 4f), 0f, 0.0028f);
                b.Tube(LowerLeg, WearTone.Silver, 8, new[] { 0.0016f }, path, true, 1, 0.012f / 0.0016f, 4f, Vector3.forward);
                b.Tex(WearTex.Plastic);
                LgFrontPockets(b, WearTone.Dark);
                LgFly(b, WearTone.Dark, 0.624f);
            }),
        };
    }
}
