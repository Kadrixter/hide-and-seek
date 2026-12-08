namespace HideAndSeek.Characters
{
    /// <summary>
    /// The second batch of wearables (items 9..13 of every slot), appended after the first eight so saved looks
    /// keep their item ids. Same layering rules as the first batch (see <see cref="KlocekWearCatalog"/>).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] Join(Item[] a, Item[] b)
        {
            var r = new Item[a.Length + b.Length];
            a.CopyTo(r, 0);
            b.CopyTo(r, a.Length);
            return r;
        }

        // ------------------------------------------------------------------ head

        static Item[] MoreHeadItems() => new[]
        {
            I("Kapelusz kowbojski", 0x8b5a2b, b =>
            {
                b.Box(Head, 0f, 1.80f, -0.005f, 0.47f, 0.06f, 0.44f, 0.02f, WearTone.Dark);
                b.Box(Head, 0f, 1.88f, -0.005f, 0.42f, 0.14f, 0.40f, 0.05f, WearTone.Main);
                b.Box(Head, 0f, 1.775f, -0.005f, 0.78f, 0.025f, 0.66f, 0.012f, WearTone.Main);
                b.Pair(Head, 0.375f, 1.805f, -0.005f, 0.04f, 0.075f, 0.60f, 0.012f, WearTone.Main);
                b.Box(Head, 0f, 1.83f, -0.005f, 0.428f, 0.035f, 0.408f, 0.01f, WearTone.Brown);
                b.Box(Head, 0.12f, 1.83f, 0.2035f, 0.03f, 0.03f, 0.012f, 0.004f, WearTone.Silver);
            }),
            I("Cylinder", 0x232427, b =>
            {
                b.Box(Head, 0f, 1.80f, -0.005f, 0.47f, 0.06f, 0.44f, 0.02f, WearTone.Main);
                b.Box(Head, 0f, 1.785f, -0.005f, 0.60f, 0.025f, 0.56f, 0.012f, WearTone.Main);
                b.Box(Head, 0f, 1.97f, -0.005f, 0.40f, 0.30f, 0.38f, 0.03f, WearTone.Main);
                b.Box(Head, 0f, 1.86f, -0.005f, 0.408f, 0.05f, 0.388f, 0.012f, WearTone.Red);
                b.Box(Head, 0f, 2.115f, -0.005f, 0.37f, 0.016f, 0.35f, 0.006f, WearTone.Light);
            }),
            I("Czapka kucharska", 0xececec, b =>
            {
                b.Box(Head, 0f, 1.78f, -0.005f, 0.47f, 0.12f, 0.44f, 0.03f, WearTone.Main);
                b.Box(Head, 0f, 1.93f, -0.005f, 0.54f, 0.20f, 0.50f, 0.09f, WearTone.Main);
                b.Box(Head, 0f, 2.04f, -0.005f, 0.30f, 0.06f, 0.30f, 0.03f, WearTone.Main);
                for (int i = -1; i <= 1; i++)
                    b.Box(Head, i * 0.15f, 1.78f, 0.2225f, 0.012f, 0.10f, 0.01f, 0.004f, WearTone.Dark);
            }),
            I("Hełm wikinga", 0xc8ccd2, b =>
            {
                b.Box(Head, 0f, 1.80f, -0.005f, 0.48f, 0.16f, 0.45f, 0.07f, WearTone.Main);
                b.Box(Head, 0f, 1.73f, -0.005f, 0.49f, 0.05f, 0.46f, 0.015f, WearTone.Gold);
                b.Box(Head, 0f, 1.82f, -0.005f, 0.06f, 0.15f, 0.46f, 0.02f, WearTone.Dark);
                b.Box(Head, 0f, 1.66f, 0.232f, 0.05f, 0.12f, 0.02f, 0.008f, WearTone.Main);
                b.Pair(Head, 0.29f, 1.82f, -0.005f, 0.11f, 0.065f, 0.075f, 0.025f, WearTone.White);
                b.Pair(Head, 0.34f, 1.885f, -0.005f, 0.065f, 0.10f, 0.065f, 0.02f, WearTone.White);
                b.Pair(Head, 0.355f, 1.965f, -0.005f, 0.04f, 0.08f, 0.04f, 0.015f, WearTone.White);
            }),
            I("Kapelusz pirata", 0x232427, b =>
            {
                b.Box(Head, 0f, 1.79f, -0.005f, 0.48f, 0.10f, 0.45f, 0.04f, WearTone.Main);
                b.Box(Head, 0f, 1.88f, 0.20f, 0.62f, 0.16f, 0.04f, 0.015f, WearTone.Main);
                b.Box(Head, 0f, 1.87f, -0.21f, 0.56f, 0.14f, 0.04f, 0.015f, WearTone.Main);
                b.Pair(Head, 0.27f, 1.86f, -0.005f, 0.04f, 0.12f, 0.40f, 0.015f, WearTone.Main);
                b.Box(Head, 0f, 1.955f, 0.20f, 0.63f, 0.02f, 0.05f, 0.006f, WearTone.Gold);
                b.Box(Head, 0f, 1.89f, 0.2235f, 0.08f, 0.07f, 0.01f, 0.004f, WearTone.White);
                b.Box(Head, 0f, 1.84f, 0.2235f, 0.13f, 0.016f, 0.01f, 0.004f, WearTone.White);
                b.Pair(Head, 0.018f, 1.895f, 0.2295f, 0.018f, 0.018f, 0.004f, 0.0015f, WearTone.Black);
            }),
        };

        // ------------------------------------------------------------------ torso

        static Item[] MoreTorsoItems() => new[]
        {
            I("Koszulka piłkarska", 0x1e5bb8, b =>
            {
                Shirt(b, WearTone.Main);
                ShortSleeves(b, WearTone.Main);
                b.Pair(UpperArm, ArmX, 1.005f, 0f, 0.176f, 0.03f, 0.176f, 0.006f, WearTone.White);
                b.Box(Body, 0f, 1.315f, -0.01f, 0.30f, 0.05f, 0.24f, 0.015f, WearTone.White);
                b.Pair(Body, 0.2175f, 0.99f, 0f, 0.012f, 0.60f, 0.06f, 0.004f, WearTone.White);
                // "10" on the chest (+X = the wearer's right = the viewer's left).
                b.Box(Body, 0.06f, 1.03f, Front, 0.03f, 0.16f, 0.01f, 0.003f, WearTone.White);
                b.Box(Body, -0.04f, 1.03f, Front, 0.10f, 0.16f, 0.01f, 0.003f, WearTone.White);
                b.Box(Body, -0.04f, 1.03f, Front + 0.004f, 0.045f, 0.10f, 0.01f, 0.003f, WearTone.Main);
                b.Box(Body, 0f, 0.69f, 0f, 0.438f, 0.04f, 0.283f, 0.012f, WearTone.Dark);
            }),
            I("Płaszcz", 0x8a6a45, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.Dark);
                b.Box(Body, 0f, 1.31f, -0.02f, 0.40f, 0.08f, 0.26f, 0.03f, WearTone.Dark);
                b.Pair(Body, 0.07f, 1.20f, Front + 0.002f, 0.07f, 0.22f, 0.012f, 0.004f, WearTone.Dark);
                for (int i = 0; i < 3; i++)
                    b.Pair(Body, 0.06f, 0.78f + i * 0.13f, Front + 0.004f, 0.025f, 0.025f, 0.01f, 0.004f, WearTone.Black);
                b.Box(Body, 0f, 0.86f, 0f, 0.44f, 0.05f, 0.285f, 0.012f, WearTone.Dark);
                b.Box(Body, 0f, 0.86f, 0.147f, 0.06f, 0.04f, 0.008f, 0.003f, WearTone.Gold);
                // Coat skirt: a waist ring on the pelvis and a tail tube round each thigh (moves with the legs).
                b.Box(Pelvis, 0f, 0.66f, 0f, 0.444f, 0.08f, 0.29f, 0.02f, WearTone.Main);
                b.Pair(UpperLeg, 0.116f, 0.53f, 0f, 0.228f, 0.24f, 0.27f, 0.03f, WearTone.Main);
                b.Pair(UpperLeg, 0.116f, 0.425f, 0f, 0.232f, 0.03f, 0.274f, 0.01f, WearTone.Dark);
            }),
            I("Koszula hawajska", 0x29b6f6, b =>
            {
                Shirt(b, WearTone.Main);
                ShortSleeves(b, WearTone.Main);
                b.Pair(Body, 0.06f, 1.29f, Front + 0.002f, 0.10f, 0.06f, 0.012f, 0.004f, WearTone.Light);
                foreach (var (x, y, t) in new[] { (-0.12f, 1.18f, WearTone.Yellow), (0.10f, 1.12f, WearTone.Pink), (-0.04f, 0.98f, WearTone.White),
                                                  (0.14f, 0.88f, WearTone.Yellow), (-0.13f, 0.80f, WearTone.Pink), (0.03f, 0.75f, WearTone.Yellow) })
                {
                    b.Box(Body, x, y, Front, 0.05f, 0.05f, 0.01f, 0.004f, t);
                    b.Box(Body, x, y, Front + 0.004f, 0.018f, 0.018f, 0.01f, 0.004f, WearTone.Orange);
                    b.Box(Body, -x, y + 0.04f, -Front, 0.05f, 0.05f, 0.01f, 0.004f, t);
                }
                b.Pair(UpperArm, ArmX, 1.15f, 0.088f, 0.04f, 0.04f, 0.008f, 0.003f, WearTone.Yellow);
                b.Pair(UpperArm, ArmX, 1.05f, -0.088f, 0.04f, 0.04f, 0.008f, 0.003f, WearTone.Pink);
            }),
            I("Koszulka w paski", 0x1b2a4a, b =>
            {
                Shirt(b, WearTone.Main);
                LongSleeves(b, WearTone.Main, WearTone.Main);
                for (int i = 0; i < 5; i++)
                    b.Box(Body, 0f, 0.76f + i * 0.12f, 0f, 0.438f, 0.04f, 0.283f, 0.006f, WearTone.White);
                b.Pair(UpperArm, ArmX, 1.08f, 0f, 0.176f, 0.03f, 0.176f, 0.006f, WearTone.White);
                b.Pair(UpperArm, ArmX, 1.20f, 0f, 0.176f, 0.03f, 0.176f, 0.006f, WearTone.White);
                b.Pair(LowerArm, ArmX, 0.92f, 0f, 0.166f, 0.03f, 0.166f, 0.006f, WearTone.White);
                b.Pair(LowerArm, ArmX, 0.84f, 0f, 0.166f, 0.03f, 0.166f, 0.006f, WearTone.White);
                b.Box(Body, 0f, 1.315f, -0.01f, 0.30f, 0.05f, 0.24f, 0.015f, WearTone.White);
            }),
            I("Kurtka puchowa", 0xc0392b, b =>
            {
                Shirt(b, WearTone.Dark);
                LongSleeves(b, WearTone.Dark, WearTone.Dark); // fills the grooves between the puffs
                for (int i = 0; i < 5; i++)
                    b.Box(Body, 0f, 0.73f + i * 0.13f, 0f, 0.452f, 0.13f, 0.297f, 0.05f, WearTone.Main);
                b.Box(Body, 0f, 1.315f, -0.01f, 0.36f, 0.06f, 0.27f, 0.025f, WearTone.Main);
                b.Box(Body, 0f, 0.99f, 0.153f, 0.014f, 0.62f, 0.008f, 0.003f, WearTone.Silver);
                b.Pair(UpperArm, ArmX, 1.255f, 0f, 0.188f, 0.17f, 0.188f, 0.045f, WearTone.Main);
                b.Pair(UpperArm, ArmX, 1.085f, 0f, 0.188f, 0.17f, 0.188f, 0.045f, WearTone.Main);
                b.Pair(LowerArm, ArmX, 1.0125f, 0f, 0.16f, 0.15f, 0.16f, 0.05f, WearTone.Main);
                b.Pair(LowerArm, ArmX, 0.90f, 0f, 0.178f, 0.16f, 0.178f, 0.045f, WearTone.Main);
                b.Pair(LowerArm, ArmX, 0.79f, 0f, 0.168f, 0.06f, 0.168f, 0.015f, WearTone.Dark);
            }),
        };
    }
}
