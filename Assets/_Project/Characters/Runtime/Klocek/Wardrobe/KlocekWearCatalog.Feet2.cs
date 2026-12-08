namespace HideAndSeek.Characters
{
    /// <summary>The second batch of shoes (items 9..13).</summary>
    public static partial class KlocekWearCatalog
    {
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
