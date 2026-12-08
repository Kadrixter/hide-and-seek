namespace HideAndSeek.Characters
{
    /// <summary>The second batch of trousers and shoes (items 9..13, see KlocekWearCatalog.More.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        // ------------------------------------------------------------------ legs

        static Item[] MoreLegItems() => new[]
        {
            I("Spodnie moro", 0x5b6b3a, b =>
            {
                Trousers(b, WearTone.Main);
                foreach (var (x, y, t) in new[] { (0.06f, 0.58f, WearTone.Dark), (0.15f, 0.48f, WearTone.Brown), (0.07f, 0.39f, WearTone.Light) })
                    b.Pair(UpperLeg, x, y, LegFront, 0.07f, 0.06f, 0.008f, 0.003f, t);
                foreach (var (x, y, t) in new[] { (0.14f, 0.27f, WearTone.Dark), (0.06f, 0.18f, WearTone.Brown), (0.13f, 0.11f, WearTone.Light) })
                    b.Pair(LowerLeg, x, y, LegFront, 0.07f, 0.06f, 0.008f, 0.003f, t);
                b.Pair(UpperLeg, 0.2185f, 0.52f, 0.03f, 0.008f, 0.07f, 0.06f, 0.003f, WearTone.Dark);
                b.Pair(LowerLeg, 0.2185f, 0.22f, -0.03f, 0.008f, 0.06f, 0.07f, 0.003f, WearTone.Brown);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Black);
                b.Box(Pelvis, 0f, 0.685f, 0.115f, 0.05f, 0.034f, 0.01f, 0.004f, WearTone.Silver);
            }),
            I("Rybaczki", 0x6d8fbf, b =>
            {
                b.Box(Pelvis, 0f, 0.635f, 0f, 0.42f, 0.14f, 0.22f, 0.03f, WearTone.Main);
                b.Pair(UpperLeg, LegX, 0.50f, 0f, 0.214f, 0.36f, 0.225f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.3375f, 0f, 0.206f, 0.21f, 0.212f, 0.06f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.28f, 0f, 0.214f, 0.14f, 0.225f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, LegX, 0.215f, 0f, 0.222f, 0.03f, 0.233f, 0.01f, WearTone.Light);
                // Bare shins and short socks over the base trousers.
                b.Pair(LowerLeg, 0.105f, 0.155f, 0f, 0.21f, 0.11f, 0.22f, 0.02f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.10f, 0f, 0.214f, 0.06f, 0.224f, 0.02f, WearTone.White);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Brown);
                b.Pair(Pelvis, 0.10f, 0.615f, -0.113f, 0.09f, 0.07f, 0.008f, 0.003f, WearTone.Dark);
            }),
            I("Spodnie narciarskie", 0xe67e22, b =>
            {
                b.Box(Pelvis, 0f, 0.64f, 0f, 0.44f, 0.16f, 0.24f, 0.04f, WearTone.Main);
                b.Pair(UpperLeg, 0.118f, 0.50f, 0f, 0.232f, 0.36f, 0.25f, 0.06f, WearTone.Main);
                b.Pair(LowerLeg, 0.118f, 0.3375f, 0f, 0.226f, 0.21f, 0.24f, 0.07f, WearTone.Main);
                b.Pair(LowerLeg, 0.118f, 0.20f, 0f, 0.232f, 0.28f, 0.25f, 0.06f, WearTone.Main);
                b.Pair(LowerLeg, 0.118f, 0.085f, 0f, 0.238f, 0.05f, 0.256f, 0.015f, WearTone.Dark);
                b.Pair(LowerLeg, 0.118f, 0.36f, 0.127f, 0.14f, 0.10f, 0.012f, 0.005f, WearTone.Black);
                b.Pair(UpperLeg, 0.238f, 0.50f, 0f, 0.008f, 0.34f, 0.03f, 0.003f, WearTone.White);
                b.Pair(LowerLeg, 0.238f, 0.20f, 0f, 0.008f, 0.26f, 0.03f, 0.003f, WearTone.White);
                b.Pair(Body, 0.11f, 1.0f, 0.126f, 0.04f, 0.64f, 0.012f, 0.004f, WearTone.Black);
                b.Pair(Body, 0.11f, 1.0f, -0.126f, 0.04f, 0.64f, 0.012f, 0.004f, WearTone.Black);
            }),
            I("Spodnie w kratę", 0x2e7d32, b =>
            {
                Trousers(b, WearTone.Main);
                foreach (float y in new[] { 0.40f, 0.52f, 0.64f })
                    b.Pair(UpperLeg, LegX, y, 0f, 0.222f, 0.025f, 0.233f, 0.006f, WearTone.Dark);
                foreach (float y in new[] { 0.13f, 0.25f })
                    b.Pair(LowerLeg, LegX, y, 0f, 0.222f, 0.025f, 0.233f, 0.006f, WearTone.Dark);
                foreach (float x in new[] { LegX - 0.05f, LegX + 0.05f })
                {
                    b.Pair(UpperLeg, x, 0.50f, 0f, 0.025f, 0.364f, 0.233f, 0.006f, WearTone.Dark);
                    b.Pair(LowerLeg, x, 0.215f, 0f, 0.025f, 0.274f, 0.233f, 0.006f, WearTone.Dark);
                }
                b.Pair(UpperLeg, LegX, 0.46f, 0f, 0.219f, 0.008f, 0.230f, 0.003f, WearTone.Yellow);
                b.Box(Pelvis, 0f, 0.685f, 0f, 0.428f, 0.04f, 0.228f, 0.01f, WearTone.Brown);
            }),
            I("Spodenki bawarskie", 0x6d4c33, b =>
            {
                b.Box(Pelvis, 0f, 0.635f, 0f, 0.42f, 0.14f, 0.22f, 0.03f, WearTone.Main);
                b.Pair(UpperLeg, LegX, 0.545f, 0f, 0.222f, 0.27f, 0.232f, 0.035f, WearTone.Main);
                b.Pair(UpperLeg, LegX, 0.425f, 0f, 0.226f, 0.03f, 0.236f, 0.01f, WearTone.Dark);
                b.Box(Pelvis, 0f, 0.64f, 0.114f, 0.20f, 0.10f, 0.008f, 0.003f, WearTone.Light);
                b.Pair(Pelvis, 0.07f, 0.67f, 0.118f, 0.02f, 0.02f, 0.008f, 0.003f, WearTone.Green);
                // Braces (under a shirt) with the chest bar.
                b.Pair(Body, 0.11f, 1.0f, 0.126f, 0.05f, 0.64f, 0.012f, 0.004f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.0f, -0.126f, 0.05f, 0.64f, 0.012f, 0.004f, WearTone.Main);
                b.Pair(Body, 0.11f, 1.326f, 0f, 0.05f, 0.012f, 0.264f, 0.004f, WearTone.Main);
                b.Box(Body, 0f, 1.12f, 0.1325f, 0.22f, 0.05f, 0.008f, 0.003f, WearTone.Light);
                // Bare knees and knee socks.
                b.Pair(UpperLeg, 0.105f, 0.37f, 0f, 0.21f, 0.10f, 0.22f, 0.02f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.3375f, 0f, 0.204f, 0.20f, 0.204f, 0.06f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.20f, 0f, 0.214f, 0.22f, 0.224f, 0.02f, WearTone.White);
                b.Pair(LowerLeg, 0.105f, 0.30f, 0f, 0.218f, 0.02f, 0.228f, 0.005f, WearTone.Green);
            }),
        };

        // ------------------------------------------------------------------ feet

        static Item[] MoreFeetItems() => new[]
        {
            I("Kowbojki", 0x8b5a2b, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.17f, -0.01f, 0.234f, 0.30f, 0.245f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.055f, 0.05f, 0.228f, 0.10f, 0.30f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.04f, 0.215f, 0.15f, 0.07f, 0.06f, 0.02f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.012f, 0.06f, 0.232f, 0.024f, 0.30f, 0.006f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.025f, -0.085f, 0.20f, 0.05f, 0.09f, 0.008f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.22f, 0.116f, 0.08f, 0.10f, 0.008f, 0.003f, WearTone.Light);
                b.Pair(LowerLeg, 0.105f, 0.31f, -0.01f, 0.24f, 0.025f, 0.251f, 0.008f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.06f, -0.145f, 0.03f, 0.03f, 0.04f, 0.008f, WearTone.Silver);
            }),
            I("Sandały", 0x6d4c33, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.014f, 0.035f, 0.23f, 0.028f, 0.31f, 0.008f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.06f, 0.03f, 0.218f, 0.07f, 0.29f, 0.03f, WearTone.Skin);
                for (int i = 0; i < 4; i++)
                    b.Pair(LowerLeg, 0.035f + i * 0.047f, 0.045f, 0.187f, 0.036f, 0.03f, 0.03f, 0.008f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.08f, 0.10f, 0.224f, 0.035f, 0.03f, 0.008f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.08f, 0.0f, 0.224f, 0.035f, 0.03f, 0.008f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.11f, -0.06f, 0.224f, 0.025f, 0.10f, 0.008f, WearTone.Dark);
                b.Pair(LowerLeg, 0.2205f, 0.11f, -0.06f, 0.008f, 0.02f, 0.02f, 0.003f, WearTone.Gold);
            }),
            I("Buty narciarskie", 0x1e5bb8, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.16f, 0f, 0.236f, 0.30f, 0.26f, 0.04f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.06f, 0.06f, 0.236f, 0.12f, 0.33f, 0.04f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.012f, 0.06f, 0.24f, 0.024f, 0.34f, 0.006f, WearTone.Black);
                foreach (float y in new[] { 0.14f, 0.20f, 0.26f })
                    b.Pair(LowerLeg, 0.105f, y, 0f, 0.242f, 0.018f, 0.266f, 0.005f, WearTone.Silver);
                b.Pair(LowerLeg, 0.105f, 0.06f, 0.20f, 0.20f, 0.08f, 0.06f, 0.02f, WearTone.Light);
                b.Pair(LowerLeg, 0.105f, 0.30f, 0f, 0.244f, 0.03f, 0.268f, 0.01f, WearTone.Dark);
            }),
            I("Drewniaki", 0xd8a35c, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.055f, 0.045f, 0.232f, 0.11f, 0.32f, 0.05f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.045f, 0.20f, 0.21f, 0.09f, 0.06f, 0.04f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.01f, 0.05f, 0.234f, 0.02f, 0.322f, 0.006f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.115f, -0.03f, 0.22f, 0.06f, 0.22f, 0.02f, WearTone.White);
                b.Pair(LowerLeg, 0.105f, 0.113f, 0.13f, 0.045f, 0.012f, 0.045f, 0.004f, WearTone.Red);
                b.Pair(LowerLeg, 0.105f, 0.116f, 0.13f, 0.016f, 0.012f, 0.016f, 0.004f, WearTone.Yellow);
                b.Pair(LowerLeg, 0.07f, 0.113f, 0.16f, 0.03f, 0.012f, 0.02f, 0.004f, WearTone.Green);
            }),
            I("Buty klauna", 0xc0392b, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.06f, 0.10f, 0.236f, 0.12f, 0.42f, 0.05f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.075f, 0.30f, 0.236f, 0.15f, 0.14f, 0.06f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.012f, 0.12f, 0.24f, 0.024f, 0.46f, 0.008f, WearTone.White);
                foreach (float z in new[] { 0.03f, 0.09f })
                    b.Pair(LowerLeg, 0.105f, 0.122f, z, 0.12f, 0.01f, 0.014f, 0.003f, WearTone.Yellow);
                b.Pair(LowerLeg, 0.105f, 0.135f, 0.14f, 0.10f, 0.03f, 0.04f, 0.012f, WearTone.Yellow);
                b.Pair(LowerLeg, 0.105f, 0.13f, -0.06f, 0.22f, 0.04f, 0.14f, 0.015f, WearTone.Light);
            }),
        };
    }
}
