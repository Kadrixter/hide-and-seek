namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shoes, on the shins (the base shoe: x 0..0.21, y 0..0.09, z -0.11..0.17). Everything stays inside x
    /// 0.0..0.235 so the two feet never overlap; boots go outside the trouser hems (tucked-in look).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] FeetItems() => new[]
        {
            I("Trampki", 0xc0392b, b =>
            {
                LowShoe(b, WearTone.Main, WearTone.White);
                b.Pair(LowerLeg, 0.105f, 0.13f, -0.01f, 0.224f, 0.09f, 0.20f, 0.03f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.035f, 0.17f, 0.23f, 0.05f, 0.04f, 0.012f, WearTone.White);
                for (int i = 0; i < 3; i++)
                    b.Pair(LowerLeg, 0.105f, 0.11f + i * 0.025f, 0.093f, 0.07f, 0.01f, 0.008f, 0.003f, WearTone.White);
                b.Pair(LowerLeg, 0.105f, 0.1045f, 0.13f, 0.07f, 0.008f, 0.012f, 0.003f, WearTone.White);
                b.Pair(LowerLeg, 0.219f, 0.13f, -0.03f, 0.01f, 0.04f, 0.04f, 0.004f, WearTone.White);
            }),
            I("Glany", 0x232427, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.135f, -0.005f, 0.232f, 0.23f, 0.24f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.055f, 0.04f, 0.232f, 0.10f, 0.30f, 0.035f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.015f, 0.04f, 0.24f, 0.035f, 0.316f, 0.01f, WearTone.Black);
                b.Pair(LowerLeg, 0.105f, 0.0345f, 0.04f, 0.243f, 0.006f, 0.319f, 0.002f, WearTone.Yellow);
                for (int i = 0; i < 4; i++)
                    b.Pair(LowerLeg, 0.105f, 0.13f + i * 0.035f, 0.117f, 0.10f, 0.01f, 0.008f, 0.003f, WearTone.Gray);
                b.Pair(LowerLeg, 0.105f, 0.235f, -0.005f, 0.238f, 0.025f, 0.246f, 0.008f, WearTone.Dark);
            }),
            I("Kalosze", 0x2e7d32, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.17f, -0.005f, 0.236f, 0.30f, 0.245f, 0.04f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.055f, 0.04f, 0.236f, 0.10f, 0.30f, 0.04f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.013f, 0.04f, 0.242f, 0.03f, 0.31f, 0.01f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.31f, -0.005f, 0.244f, 0.03f, 0.253f, 0.012f, WearTone.Light);
                b.Pair(LowerLeg, 0.2245f, 0.22f, -0.005f, 0.008f, 0.05f, 0.08f, 0.003f, WearTone.Yellow);
            }),
            I("Klapki", 0x1e5bb8, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.012f, 0.035f, 0.23f, 0.026f, 0.31f, 0.008f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.055f, 0.03f, 0.218f, 0.07f, 0.29f, 0.03f, WearTone.Skin);
                for (int i = 0; i < 4; i++)
                    b.Pair(LowerLeg, 0.035f + i * 0.047f, 0.04f, 0.187f, 0.036f, 0.03f, 0.03f, 0.008f, WearTone.Skin);
                b.Pair(LowerLeg, 0.105f, 0.075f, 0.11f, 0.226f, 0.03f, 0.035f, 0.008f, WearTone.Black);
                b.Pair(LowerLeg, 0.105f, 0.086f, 0.15f, 0.02f, 0.012f, 0.06f, 0.004f, WearTone.Black);
            }),
            I("Eleganckie", 0x3b2416, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.055f, 0.045f, 0.222f, 0.10f, 0.31f, 0.04f, WearTone.Main);
                b.Pair(LowerLeg, 0.105f, 0.008f, 0.06f, 0.226f, 0.016f, 0.30f, 0.004f, WearTone.Black);
                b.Pair(LowerLeg, 0.105f, 0.015f, -0.08f, 0.226f, 0.03f, 0.08f, 0.006f, WearTone.Black);
                b.Pair(LowerLeg, 0.105f, 0.082f, 0.165f, 0.12f, 0.03f, 0.05f, 0.012f, WearTone.Light);
                for (int i = 0; i < 2; i++)
                    b.Pair(LowerLeg, 0.105f, 0.108f, 0.06f - i * 0.03f, 0.06f, 0.006f, 0.008f, 0.002f, WearTone.Black);
            }),
            I("Sportowe", 0x1e5bb8, b =>
            {
                LowShoe(b, WearTone.Main, WearTone.White, 0.045f);
                b.Pair(LowerLeg, 0.2205f, 0.065f, 0.04f, 0.008f, 0.025f, 0.15f, 0.003f, WearTone.White);
                b.Pair(LowerLeg, 0.105f, 0.039f, 0.035f, 0.236f, 0.012f, 0.314f, 0.004f, WearTone.Orange);
                b.Pair(LowerLeg, 0.105f, 0.10f, -0.12f, 0.06f, 0.05f, 0.02f, 0.008f, WearTone.Orange);
                b.Pair(LowerLeg, 0.105f, 0.108f, 0.08f, 0.09f, 0.02f, 0.10f, 0.008f, WearTone.Light);
            }),
            I("Kapcie króliczki", 0xe86aa6, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.06f, 0.05f, 0.25f, 0.12f, 0.33f, 0.05f, WearTone.Main);
                foreach (float x in new[] { 0.06f, 0.15f })
                {
                    b.Pair(LowerLeg, x, 0.175f, 0.14f, 0.045f, 0.13f, 0.02f, 0.012f, WearTone.Main);
                    b.Pair(LowerLeg, x, 0.175f, 0.151f, 0.022f, 0.09f, 0.004f, 0.001f, WearTone.Pink);
                }
                b.Pair(LowerLeg, 0.07f, 0.095f, 0.214f, 0.022f, 0.022f, 0.01f, 0.005f, WearTone.Black);
                b.Pair(LowerLeg, 0.14f, 0.095f, 0.214f, 0.022f, 0.022f, 0.01f, 0.005f, WearTone.Black);
                b.Pair(LowerLeg, 0.105f, 0.07f, 0.217f, 0.03f, 0.02f, 0.008f, 0.004f, WearTone.Red);
                b.Pair(LowerLeg, 0.105f, 0.11f, -0.12f, 0.05f, 0.05f, 0.04f, 0.02f, WearTone.White);
            }),
            I("Płetwy", 0xf1c40f, b =>
            {
                b.Pair(LowerLeg, 0.105f, 0.05f, 0.03f, 0.23f, 0.10f, 0.30f, 0.035f, WearTone.Dark);
                b.Pair(LowerLeg, 0.115f, 0.012f, 0.32f, 0.22f, 0.02f, 0.34f, 0.006f, WearTone.Main);
                b.Pair(LowerLeg, 0.215f, 0.02f, 0.30f, 0.02f, 0.03f, 0.36f, 0.006f, WearTone.Dark);
                b.Pair(LowerLeg, 0.015f, 0.02f, 0.30f, 0.02f, 0.03f, 0.36f, 0.006f, WearTone.Dark);
                b.Pair(LowerLeg, 0.105f, 0.11f, -0.10f, 0.20f, 0.03f, 0.06f, 0.01f, WearTone.Black);
            }),
        };
    }
}
