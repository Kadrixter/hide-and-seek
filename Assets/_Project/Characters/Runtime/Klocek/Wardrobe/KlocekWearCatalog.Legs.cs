namespace HideAndSeek.Characters
{
    /// <summary>
    /// Trousers (hips on the pelvis, a tube per thigh and shin, a knee cover on the shin so a bent knee stays
    /// dressed). Thigh shells reach x 0.001..0.215 so the two legs never cut into each other.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        // Front faces: thigh / shin shells at z +-0.1125 (0.225 deep); details at 0.116 .. 0.125.
        const float LegFront = 0.1155f;

        static Item[] LegItems() => new[]
        {
            I("Dżinsy", 0x34548a, b =>
            {
                Trousers(b, WearTone.Main);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Brown);
                b.Box(Pelvis, 0f, 0.685f, 0.115f, 0.05f, 0.034f, 0.01f, 0.004f, WearTone.Silver);
                b.Pair(LowerLeg, LegX, 0.10f, 0f, 0.224f, 0.045f, 0.235f, 0.015f, WearTone.Light);
                b.Pair(Pelvis, 0.10f, 0.615f, -0.113f, 0.09f, 0.07f, 0.008f, 0.003f, WearTone.Dark);
                b.Pair(UpperLeg, 0.165f, 0.615f, LegFront, 0.06f, 0.012f, 0.008f, 0.003f, WearTone.Dark);
            }),
            I("Dresy", 0x232427, b =>
            {
                Trousers(b, WearTone.Main);
                foreach (float z in new[] { -0.02f, 0.02f })
                {
                    b.Pair(UpperLeg, LegX + 0.1075f, 0.50f, z, 0.008f, 0.36f, 0.012f, 0.003f, WearTone.White);
                    b.Pair(LowerLeg, LegX + 0.1075f, 0.215f, z, 0.008f, 0.27f, 0.012f, 0.003f, WearTone.White);
                }
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.426f, 0.04f, 0.226f, 0.012f, WearTone.Dark);
                b.Pair(Pelvis, 0.025f, 0.645f, 0.114f, 0.01f, 0.07f, 0.008f, 0.003f, WearTone.White);
            }),
            I("Szorty", 0xd8c3a0, b =>
            {
                b.Box(Pelvis, 0f, 0.635f, 0f, 0.42f, 0.14f, 0.22f, 0.03f, WearTone.Main);
                b.Pair(UpperLeg, LegX, 0.545f, 0f, 0.222f, 0.27f, 0.232f, 0.035f, WearTone.Main);
                b.Pair(UpperLeg, LegX, 0.425f, 0f, 0.226f, 0.03f, 0.236f, 0.01f, WearTone.Dark);
                // Bare legs and white socks over the base trousers.
                b.Pair(UpperLeg, 0.105f, 0.37f, 0f, 0.21f, 0.10f, 0.22f, 0.02f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.3375f, 0f, 0.204f, 0.20f, 0.204f, 0.06f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.23f, 0f, 0.21f, 0.24f, 0.22f, 0.03f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.10f, 0f, 0.214f, 0.08f, 0.224f, 0.02f, WearTone.White);
                b.Pair(LowerLeg, 0.105f, 0.125f, 0f, 0.218f, 0.015f, 0.228f, 0.005f, WearTone.Red);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Brown);
            }),
            I("Bojówki", 0x5b6b3a, b =>
            {
                Trousers(b, WearTone.Main);
                b.Pair(UpperLeg, 0.225f, 0.47f, 0f, 0.03f, 0.13f, 0.13f, 0.01f, WearTone.Main);
                b.Pair(UpperLeg, 0.227f, 0.525f, 0f, 0.036f, 0.035f, 0.136f, 0.008f, WearTone.Dark);
                b.Pair(LowerLeg, 0.222f, 0.20f, 0f, 0.02f, 0.09f, 0.09f, 0.008f, WearTone.Main);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Black);
                b.Box(Pelvis, 0f, 0.685f, 0.115f, 0.05f, 0.034f, 0.01f, 0.004f, WearTone.Silver);
            }),
            I("Ogrodniczki", 0x1e5bb8, b =>
            {
                Trousers(b, WearTone.Main);
                b.Box(Body, 0f, 0.86f, 0.126f, 0.30f, 0.36f, 0.012f, 0.004f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.17f, 0.126f, 0.05f, 0.30f, 0.012f, 0.004f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.326f, 0f, 0.05f, 0.012f, 0.264f, 0.004f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.0f, -0.126f, 0.05f, 0.64f, 0.012f, 0.004f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.03f, 0.1445f, 0.03f, 0.03f, 0.008f, 0.004f, WearTone.Gold);
                b.Box(Body, 0f, 0.92f, 0.1415f, 0.12f, 0.10f, 0.006f, 0.002f, WearTone.Dark);
                b.Pair(LowerLeg, LegX, 0.10f, 0f, 0.224f, 0.045f, 0.235f, 0.015f, WearTone.Light);
            }),
            I("Spodnie robocze", 0x4a4f57, b =>
            {
                Trousers(b, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.33f, 0.12f, 0.17f, 0.14f, 0.02f, 0.008f, WearTone.Black);
                b.Pair(UpperLeg, 0.165f, 0.56f, LegFront, 0.08f, 0.10f, 0.008f, 0.003f, WearTone.Dark);
                b.Pair(LowerLeg, LegX, 0.17f, 0f, 0.222f, 0.03f, 0.233f, 0.008f, WearTone.Silver);
                b.Pair(UpperLeg, 0.225f, 0.50f, 0f, 0.03f, 0.09f, 0.09f, 0.01f, WearTone.Yellow);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Orange);
            }),
            I("Piżama", 0x8fb8e8, b =>
            {
                Trousers(b, WearTone.Main, 0.222f, 0.226f);
                foreach (var (x, y) in new[] { (0.06f, 0.58f), (0.155f, 0.47f), (0.07f, 0.39f) })
                    b.Pair(UpperLeg, x, y, 0.1195f, 0.03f, 0.03f, 0.008f, 0.003f, WearTone.White);
                foreach (var (x, y) in new[] { (0.15f, 0.27f), (0.06f, 0.16f) })
                    b.Pair(LowerLeg, x, y, 0.1215f, 0.03f, 0.03f, 0.008f, 0.003f, WearTone.White);
                b.Box(Pelvis, 0f, 0.665f, 0.116f, 0.07f, 0.03f, 0.01f, 0.004f, WearTone.Pink);
            }),
            I("Dzwony disco", 0x7b3fa0, b =>
            {
                b.Box(Pelvis, 0f, 0.635f, 0f, 0.42f, 0.14f, 0.22f, 0.03f, WearTone.Main);
                b.Pair(UpperLeg, LegX, 0.50f, 0f, 0.214f, 0.36f, 0.225f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.3375f, 0f, 0.206f, 0.21f, 0.212f, 0.06f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.29f, 0f, 0.214f, 0.12f, 0.225f, 0.03f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.18f, 0f, 0.232f, 0.10f, 0.243f, 0.03f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.085f, 0f, 0.26f, 0.09f, 0.27f, 0.025f, WearTone.Main);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Gold);
                foreach (var (x, y) in new[] { (0.07f, 0.60f), (0.16f, 0.42f), (0.08f, 0.36f) })
                    b.Pair(UpperLeg, x, y, LegFront, 0.02f, 0.02f, 0.008f, 0.004f, WearTone.Silver);
            }),
        };
    }
}
