namespace HideAndSeek.Characters
{
    /// <summary>Torso wearables (shell over the torso 0.40 x 0.66 x 0.24, sleeves round the arms).</summary>
    public static partial class KlocekWearCatalog
    {
        // Front / back faces of the torso shell are at z +-0.1375: details sit at +-0.142 .. 0.15.
        const float Front = 0.1415f;

        static Item[] TorsoItems() => new[]
        {
            I("Bluza z kapturem", 0x7f8790, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.Dark);
                b.Box(Body, 0f, 1.27f, -0.15f, 0.34f, 0.12f, 0.08f, 0.035f, WearTone.Main);
                b.Box(Body, 0f, 1.315f, -0.02f, 0.30f, 0.05f, 0.24f, 0.02f, WearTone.Dark);
                b.Box(Body, 0f, 0.80f, Front, 0.26f, 0.14f, 0.012f, 0.005f, WearTone.Dark);
                b.Box(Body, 0f, 0.69f, 0f, 0.438f, 0.05f, 0.283f, 0.015f, WearTone.Dark);
                b.Pair(Body, 0.05f, 1.19f, Front + 0.002f, 0.014f, 0.13f, 0.012f, 0.004f, WearTone.White);
            }),
            I("Kamizelka odblaskowa", 0xc6dd1a, b =>
            {
                b.Pair(Body, 0.11f, 1.0f, 0.13f, 0.175f, 0.60f, 0.03f, 0.01f, WearTone.Main);
                b.Box(Body, 0f, 1.0f, -0.13f, 0.41f, 0.60f, 0.03f, 0.01f, WearTone.Main);
                b.Pair(Body, 0.207f, 0.95f, 0f, 0.02f, 0.40f, 0.25f, 0.006f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.30f, 0f, 0.12f, 0.05f, 0.29f, 0.015f, WearTone.Main);
                for (int i = 0; i < 2; i++)
                {
                    float y = 0.80f + i * 0.11f;
                    b.Pair(Body, 0.11f, y, 0.1475f, 0.176f, 0.04f, 0.006f, 0.002f, WearTone.Silver);
                    b.Box(Body, 0f, y, -0.1475f, 0.411f, 0.04f, 0.006f, 0.002f, WearTone.Silver);
                }
                b.Pair(Body, 0.12f, 1.12f, 0.1475f, 0.04f, 0.28f, 0.006f, 0.002f, WearTone.Silver);
                b.Pair(Body, 0.12f, 1.12f, -0.1475f, 0.04f, 0.28f, 0.006f, 0.002f, WearTone.Silver);
            }),
            I("Kurtka skórzana", 0x2b2523, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.Dark);
                b.Pair(Body, 0.09f, 1.22f, Front + 0.002f, 0.12f, 0.18f, 0.016f, 0.006f, WearTone.Light);
                b.Box(Body, 0f, 1.315f, -0.03f, 0.33f, 0.07f, 0.23f, 0.02f, WearTone.Dark);
                b.Box(Body, 0.025f, 0.95f, Front, 0.012f, 0.52f, 0.01f, 0.003f, WearTone.Silver);
                b.Box(Body, 0f, 0.69f, 0f, 0.44f, 0.05f, 0.285f, 0.015f, WearTone.Dark);
                b.Pair(Body, 0.12f, 0.87f, Front, 0.08f, 0.01f, 0.01f, 0.003f, WearTone.Silver);
                b.Pair(LowerArm, ArmX, 0.80f, 0.0845f, 0.012f, 0.06f, 0.006f, 0.002f, WearTone.Silver);
            }),
            I("Koszula w kratę", 0xc0392b, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.Main);
                for (int i = 0; i < 4; i++)
                    b.Box(Body, 0f, 0.74f + i * 0.17f, 0f, 0.438f, 0.035f, 0.283f, 0.006f, WearTone.Dark);
                foreach (float x in new[] { -0.15f, -0.05f, 0.05f, 0.15f })
                    b.Box(Body, x, 0.995f, 0f, 0.035f, 0.664f, 0.283f, 0.006f, WearTone.Dark);
                b.Pair(UpperArm, ArmX, 1.06f, 0f, 0.176f, 0.03f, 0.176f, 0.006f, WearTone.Dark);
                b.Pair(LowerArm, ArmX, 0.90f, 0f, 0.166f, 0.03f, 0.166f, 0.006f, WearTone.Dark);
                b.Box(Body, 0f, 1.315f, -0.01f, 0.30f, 0.05f, 0.24f, 0.015f, WearTone.Dark);
                for (int i = 0; i < 4; i++)
                    b.Box(Body, 0f, 0.80f + i * 0.13f, Front + 0.004f, 0.018f, 0.018f, 0.01f, 0.004f, WearTone.White);
            }),
            I("Fartuch rzeźnika", 0xececec, b =>
            {
                b.Box(Body, 0f, 0.93f, 0.14f, 0.36f, 0.62f, 0.02f, 0.006f, WearTone.Main);
                b.Pair(UpperLeg, 0.09f, 0.50f, 0.135f, 0.17f, 0.30f, 0.02f, 0.006f, WearTone.Main);
                b.Pair(Body, 0.12f, 1.29f, 0.141f, 0.03f, 0.10f, 0.012f, 0.004f, WearTone.Main);
                b.Box(Body, 0f, 0.86f, 0f, 0.432f, 0.03f, 0.276f, 0.006f, WearTone.Main);
                b.Box(Body, 0.06f, 1.05f, 0.152f, 0.08f, 0.06f, 0.006f, 0.002f, WearTone.Red);
                b.Box(Body, -0.09f, 0.85f, 0.152f, 0.05f, 0.09f, 0.006f, 0.002f, WearTone.Red);
                b.Box(Body, 0.12f, 0.76f, 0.152f, 0.03f, 0.03f, 0.006f, 0.002f, WearTone.Red);
                b.Box(UpperLeg, 0.06f, 0.45f, 0.147f, 0.06f, 0.05f, 0.006f, 0.002f, WearTone.Red);
                b.Box(UpperLegL, -0.12f, 0.56f, 0.147f, 0.03f, 0.07f, 0.006f, 0.002f, WearTone.Red);
            }),
            I("Garnitur", 0x1b2a4a, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.White);
                b.Box(Body, 0f, 1.20f, Front, 0.12f, 0.24f, 0.01f, 0.003f, WearTone.White);
                b.Box(Body, 0f, 1.10f, Front + 0.004f, 0.05f, 0.30f, 0.008f, 0.003f, WearTone.Red);
                b.Box(Body, 0f, 1.27f, Front + 0.005f, 0.06f, 0.04f, 0.01f, 0.004f, WearTone.Red);
                b.Pair(Body, 0.075f, 1.17f, Front + 0.002f, 0.05f, 0.28f, 0.01f, 0.003f, WearTone.Dark);
                b.Box(Body, 0f, 0.92f, Front + 0.002f, 0.02f, 0.02f, 0.008f, 0.004f, WearTone.Black);
                b.Box(Body, 0f, 0.82f, Front + 0.002f, 0.02f, 0.02f, 0.008f, 0.004f, WearTone.Black);
                b.Box(Body, -0.125f, 1.13f, Front + 0.002f, 0.06f, 0.03f, 0.008f, 0.003f, WearTone.White);
                b.Box(Body, 0f, 1.315f, -0.02f, 0.30f, 0.05f, 0.24f, 0.015f, WearTone.White);
            }),
            I("Sweter świąteczny", 0xc62828, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.White);
                b.Box(Body, 0f, 1.08f, 0f, 0.438f, 0.10f, 0.283f, 0.008f, WearTone.White);
                for (int i = -4; i <= 4; i++)
                    b.Box(Body, i * 0.045f, 1.08f + ((i & 1) == 0 ? 0.022f : -0.022f), Front + 0.004f, 0.034f, 0.034f, 0.01f, 0.004f, WearTone.Main);
                b.Box(Body, 0f, 0.80f, Front, 0.13f, 0.04f, 0.01f, 0.003f, WearTone.Green);
                b.Box(Body, 0f, 0.85f, Front, 0.09f, 0.05f, 0.01f, 0.003f, WearTone.Green);
                b.Box(Body, 0f, 0.90f, Front, 0.05f, 0.05f, 0.01f, 0.003f, WearTone.Green);
                b.Box(Body, 0f, 0.945f, Front + 0.002f, 0.03f, 0.03f, 0.01f, 0.004f, WearTone.Yellow);
                b.Box(Body, 0f, 0.765f, Front, 0.03f, 0.03f, 0.01f, 0.003f, WearTone.Brown);
                b.Pair(UpperArm, ArmX, 1.06f, 0f, 0.176f, 0.05f, 0.176f, 0.008f, WearTone.White);
                b.Box(Body, 0f, 1.315f, -0.01f, 0.30f, 0.05f, 0.24f, 0.015f, WearTone.White);
            }),
            I("Zbroja rycerska", 0xc8ccd2, b =>
            {
                Shirt(b, WearTone.Main, 0.07f);
                b.Box(Body, 0f, 1.05f, 0.145f, 0.04f, 0.45f, 0.02f, 0.008f, WearTone.Light);
                b.Box(Body, 0f, 0.70f, 0f, 0.445f, 0.05f, 0.29f, 0.015f, WearTone.Brown);
                b.Box(Body, 0f, 0.70f, 0.149f, 0.05f, 0.04f, 0.01f, 0.004f, WearTone.Gold);
                b.Box(Body, 0f, 1.30f, 0f, 0.31f, 0.08f, 0.25f, 0.03f, WearTone.Dark);
                b.Pair(UpperArm, 0.285f, 1.29f, 0f, 0.20f, 0.12f, 0.20f, 0.05f, WearTone.Main);
                b.Pair(UpperArm, 0.285f, 1.205f, 0f, 0.186f, 0.06f, 0.186f, 0.03f, WearTone.Dark);
                b.Pair(UpperArm, ArmX, 1.08f, 0f, 0.166f, 0.17f, 0.166f, 0.035f, WearTone.Dark);
                b.Pair(LowerArm, ArmX, 1.0125f, 0f, 0.158f, 0.158f, 0.158f, 0.06f, WearTone.Light);
                b.Pair(LowerArm, ArmX, 0.86f, 0f, 0.16f, 0.18f, 0.16f, 0.04f, WearTone.Main);
                b.Pair(Body, 0.17f, 1.25f, 0.141f, 0.02f, 0.02f, 0.01f, 0.004f, WearTone.Gold);
                b.Box(Body, 0.08f, 0.98f, 0.149f, 0.05f, 0.24f, 0.006f, 0.002f, WearTone.Red);
                b.Box(Body, 0.08f, 1.03f, 0.149f, 0.16f, 0.05f, 0.006f, 0.002f, WearTone.Red);
            }),
        };

        const WearJoint UpperLegL = WearJoint.UpperLegL;
    }
}
