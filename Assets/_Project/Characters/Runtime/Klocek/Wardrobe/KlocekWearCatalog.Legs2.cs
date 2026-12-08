using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>The second batch of trousers (items 9..13; pieces in .LegsParts.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] MoreLegItems() => new[]
        {
            I("Spodnie moro", 0x5b6b3a, b =>
            {
                // Camouflage field trousers: slanted cargo pockets with two-button flaps, doubled knees, a rigger belt,
                // legs bloused at the ankle with a drawcord.
                var thigh = LgThighProfile(LegRx, 0.118f);
                var shin = new[]
                {
                    S(0.072f, 0.1f, 0.103f, 5f), S(0.077f, 0.107f, 0.111f), S(0.13f, 0.1125f, 0.1175f),
                    S(0.30f, ShinRx, 0.115f), S(0.335f, 0.104f, 0.11f),
                };
                b.Tex(WearTex.Camo, WearTone.Deep, 0.7f);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Pair(LowerLeg, LgX, 0.27f, 0.1195f, 0.15f, 0.1f, 0.01f, 0.005f, WearTone.Main);
                float side = LgX + LegRx;
                b.Pair(UpperLeg, side + 0.0035f, 0.455f, 0.0f, 0.015f, 0.11f, 0.12f, 0.006f, WearTone.Main);
                b.Pair(UpperLeg, side + 0.0105f, 0.5f, 0.0f, 0.012f, 0.035f, 0.128f, 0.005f, WearTone.Main);
                b.Tex(WearTex.Plastic);
                foreach (float z in new[] { -0.035f, 0.035f })
                    b.Ball(UpperLeg, WearTone.Deep, side + 0.0175f, 0.494f, z, 0.003f, 0.006f, 0.006f, 6, 2, 2f, true);
                b.Tex(WearTex.Canvas, null, 0.6f);
                LgBand(b, LowerLeg, WearTone.Deep, shin, 0.096f, 0.106f, 0.0025f);
                LgWaist(b, WearTone.Black, 0.636f, 0.662f, 0.004f);
                b.Tex(WearTex.Metal);
                b.Box(Pelvis, 0f, 0.649f, HipRz + 0.008f, 0.05f, 0.03f, 0.008f, 0.005f, WearTone.Charcoal);
                b.Tex(WearTex.Camo, WearTone.Deep, 0.7f);
                b.Pair(Pelvis, 0.075f, 0.649f, HipRz + 0.0065f, 0.014f, 0.034f, 0.006f, 0.0025f, WearTone.Main);
                LgBackPockets(b, WearTone.Main, WearTone.Main, false, 0.598f, 0.05f);
                LgFrontPockets(b, WearTone.Deep);
                LgFly(b, WearTone.Deep);
            }),
            I("Rybaczki", 0x6d8fbf, b =>
            {
                // Light denim capri trousers ending mid-shin in a wide turn-up; bare shins, ankle socks.
                var thigh = LgThighProfile();
                var shin = new[]
                {
                    S(0.205f, 0.1f, 0.106f, 5f), S(0.21f, 0.108f, 0.1145f), S(0.30f, ShinRx, ShinRz), S(0.335f, 0.104f, 0.11f),
                };
                b.Plain();
                b.Pair(LowerLeg, 0.106f, 0.155f, 0f, 0.209f, 0.19f, 0.219f, 0.03f, WearTone.Skin);
                b.Tex(WearTex.Knit, null, 0.8f);
                b.Pair(LowerLeg, 0.1075f, 0.087f, 0f, 0.2125f, 0.054f, 0.226f, 0.015f, WearTone.White);
                b.Tex(WearTex.Denim);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Tex(WearTex.Denim, null, 0.8f);
                LgBand(b, LowerLeg, WearTone.Light, shin, 0.204f, 0.248f, 0.003f);
                LgBelt(b, WearTone.Tan, WearTone.Silver, WearTone.Main, WearTex.Denim);
                b.Tex(WearTex.Denim);
                LgFrontPockets(b, WearTone.Dark);
                LgBackPockets(b, WearTone.Main, WearTone.White, true);
                LgFly(b, WearTone.White);
            }),
            I("Spodnie narciarskie", 0xe67e22, b =>
            {
                // Padded ski trousers: quilted shell, wide legs over the boots, elastic waist with side adjusters,
                // a zip down each thigh, black heel guards and a reflective tab.
                var thigh = new[]
                {
                    S(0.332f, 0.1135f, 0.124f), S(0.45f, 0.1145f, 0.125f), S(0.56f, LegRx, 0.12f),
                    S(0.6f, 0.1025f, 0.112f), S(0.668f, 0.09f, 0.094f, 5f), S(0.677f, 0.074f, 0.079f, 4f),
                };
                var shin = new[]
                {
                    S(0.068f, 0.106f, 0.113f, 5f), S(0.074f, 0.1155f, 0.1225f), S(0.30f, 0.1115f, 0.1185f), S(0.335f, 0.106f, 0.113f),
                };
                b.Tex(WearTex.Quilt, null, 0.8f);
                LgHips(b, WearTone.Main, 0.004f);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main, 0.108f);
                b.Tex(WearTex.Knit, null, 0.6f);
                LgWaist(b, WearTone.Dark, 0.624f, 0.664f, 0.006f, 0.004f);
                b.Tex(WearTex.Plastic);
                b.Pair(Pelvis, 0.19f, 0.644f, 0.07f, 0.03f, 0.024f, 0.04f, 0.006f, WearTone.Black);
                LgBand(b, LowerLeg, WearTone.Dark, shin, 0.072f, 0.09f, 0.003f);
                b.Tex(WearTex.Rubber);
                b.Pair(LowerLeg, LgX + 0.01f, 0.11f, -0.1225f, 0.12f, 0.06f, 0.008f, 0.004f, WearTone.Black);
                b.Tex(WearTex.Metal);
                float side = LgCx(0.1145f) + 0.1145f;
                b.Pair(UpperLeg, side + 0.001f, 0.45f, 0.03f, 0.005f, 0.2f, 0.012f, 0.002f, WearTone.Silver);
                b.Pair(UpperLeg, side + 0.004f, 0.54f, 0.03f, 0.006f, 0.022f, 0.01f, 0.002f, WearTone.Silver);
                b.Tex(WearTex.Glow);
                b.Box(UpperLeg, -0.06f, 0.5f, 0.1275f, 0.05f, 0.02f, 0.006f, 0.002f, WearTone.Ice);
            }),
            I("Spodnie w kratę", 0x2e7d32, b =>
            {
                // Tartan trousers with a pressed crease, turned-up hems, a leather belt with a brass buckle and welt
                // pockets at the back.
                var thigh = LgThighProfile();
                var shin = LgShinProfile();
                b.Tex(WearTex.Plaid, WearTone.Dark, 0.7f);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                LgBand(b, LowerLeg, WearTone.Main, shin, 0.074f, 0.11f, 0.0025f);
                b.Plain();
                b.Tube(UpperLeg, WearTone.Dark, 4, new[] { 0.0016f }, new[] { LgOnLeg(thigh, 0.335f, 90f, 0.0005f), LgOnLeg(thigh, 0.56f, 90f, 0.0005f) }, true, 1);
                b.Tube(LowerLeg, WearTone.Dark, 4, new[] { 0.0016f }, new[] { LgOnLeg(shin, 0.113f, 90f, 0.0005f), LgOnLeg(shin, 0.32f, 90f, 0.0005f) }, true, 1);
                LgBelt(b, WearTone.Brown, WearTone.Gold, WearTone.Main, WearTex.Plaid);
                b.Tex(WearTex.Plaid, WearTone.Dark, 0.7f);
                LgFrontPockets(b, WearTone.Dark);
                b.Plain();
                b.Pair(Pelvis, 0.098f, 0.615f, -(HipRz + 0.002f), 0.075f, 0.008f, 0.006f, 0.002f, WearTone.Deep);
                b.Tex(WearTex.Plastic);
                b.Ball(Pelvis, WearTone.Deep, 0.098f, 0.603f, -(HipRz + 0.003f), 0.006f, 0.006f, 0.003f, 6, 2, 2f, true);
            }),
            I("Spodenki bawarskie", 0x6d4c33, b =>
            {
                // Lederhosen: suede shorts with an embroidered front flap and horn buttons, side embroidery, H-braces
                // with an embroidered chest bar over the shirt, wool knee socks.
                var thigh = new[]
                {
                    S(0.448f, 0.1f, 0.108f, 5f), S(0.452f, 0.1115f, 0.119f), S(0.56f, LegRx, ThighRz), S(0.6f, 0.1025f, 0.112f), S(0.668f, 0.09f, 0.094f, 5f), S(0.677f, 0.074f, 0.079f, 4f),
                };
                const float braceZ = 0.15f;
                b.Tex(WearTex.Leather, null, 0.7f);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgBand(b, UpperLeg, WearTone.Dark, thigh, 0.45f, 0.472f, 0.003f);
                LgWaist(b, WearTone.Dark, 0.632f, 0.664f, 0.004f);
                b.Box(Pelvis, 0f, 0.6f, HipRz + 0.0035f, 0.15f, 0.064f, 0.007f, 0.004f, WearTone.Main);
                b.Tex(WearTex.Flowers, WearTone.Green, 0.22f);
                b.Box(Pelvis, 0f, 0.6f, HipRz + 0.0075f, 0.1f, 0.04f, 0.005f, 0.002f, WearTone.Cream);
                LgLampas(b, UpperLeg, WearTone.Cream, thigh, 0.475f, 0.555f, 0.014f);
                b.Tex(WearTex.Plastic);
                foreach (float x in new[] { -0.06f, 0.06f })
                    b.Ball(Pelvis, WearTone.Cream, x, 0.624f, HipRz + 0.0085f, 0.007f, 0.007f, 0.004f, 6, 2);
                b.Tex(WearTex.Leather, null, 0.7f);
                LgBraces(b, WearTone.Main, 0.1f, 0.12f, 0.08f, braceZ, 0.014f);
                b.Box(Body, 0f, 1.12f, braceZ + 0.003f, 0.23f, 0.05f, 0.006f, 0.003f, WearTone.Dark);
                b.Tex(WearTex.Flowers, WearTone.Green, 0.22f);
                b.Box(Body, 0f, 1.12f, braceZ + 0.0065f, 0.17f, 0.034f, 0.005f, 0.002f, WearTone.Cream);
                LgBareLegs(b, 0.49f, 0.3f, WearTone.Cream, WearTone.Green);
            }),
        };
    }
}
