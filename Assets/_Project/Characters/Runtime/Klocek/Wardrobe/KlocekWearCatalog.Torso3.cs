using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>The third batch of the torso slot (items 14..21), built from the pieces of .TorsoParts.cs / .TorsoParts2.cs.</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] ExtraTorsoItems() => new[]
        {
            I("T-shirt z nadrukiem", 0x232427, b =>
            {
                // Cotton tee with a big smiley print, ribbed collar, hemmed short sleeves.
                var t = TorsoRings(0.665f, 0f, 0.005f);
                b.Tex(WearTex.Cotton, null, 1.2f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 1.08f, 0.088f, 0.004f);
                Cuffs(b, WearTone.Main, 1.074f, 1.096f, 0.094f, UpperArm);
                RibCollar(b, WearTone.Main, 0.13f, 0.116f);
                BandOn(b, WearTone.Main, t, 0.662f, 0.68f, 0.002f, 24);
                b.Plain();
                float z = Fz(t, 0f, 1.04f);
                Disc(b, WearTone.Accent, 0f, 1.04f, z - 0.006f, z + 0.003f, 0.094f, 0.094f, 20);
                Disc(b, WearTone.Yellow, 0f, 1.04f, z - 0.004f, z + 0.006f, 0.082f, 0.082f, 20);
                for (int s = -1; s <= 1; s += 2) Disc(b, WearTone.Black, s * 0.028f, 1.068f, z, z + 0.009f, 0.011f, 0.019f, 10);
                var mouth = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    float a = Mathf.Lerp(200f, 340f, i / 6f) * Mathf.Deg2Rad;
                    mouth.Add(TV(Mathf.Cos(a) * 0.048f, 1.04f + Mathf.Sin(a) * 0.044f, z + 0.0065f));
                }
                b.Tube(Body, WearTone.Black, 6, new[] { 0.002f }, mouth.ToArray(), false, 1, 3f, 4f, Vector3.forward);
            }),
            I("Bomberka", 0x5c6b3a, b =>
            {
                // MA-1 bomber: shiny nylon bloused over ribbed hem, cuffs and collar, zip, slanted flap pockets, sleeve pocket.
                var t = TorsoRings(0.70f, 0.012f, -0.004f, 0.002f);
                b.Tex(WearTex.Plastic);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.093f);
                LowerSleeves(b, WearTone.Main, 0.81f, 0.09f);
                b.Tex(WearTex.Knit, null, 0.5f);
                Band(b, Body, WearTone.Dark, 24, 0f, 0f, 0.652f, 0.712f, 0.228f, 0.151f, 6f, 0.016f);
                Cuffs(b, WearTone.Dark, 0.762f, 0.82f, 0.083f);
                RibCollar(b, WearTone.Dark, 0.15f, 0.13f, 1.346f);
                b.Tex(WearTex.Metal);
                b.Tex(WearTex.Plastic);
                Strip(b, WearTone.Orange, t, new[] { new Vector2(0f, 0.71f), new Vector2(0f, 1.0f), new Vector2(0f, 1.33f) }, new[] { 0.011f }, 0.0015f, 1f, 0.0005f);
                b.Tex(WearTex.Metal);
                Strip(b, WearTone.Silver, t, new[] { new Vector2(0f, 0.71f), new Vector2(0f, 1.0f), new Vector2(0f, 1.33f) }, new[] { 0.005f }, 0.002f, 1f, 0.0035f);
                b.Tex(WearTex.Plastic);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.Main, t, new[] { new Vector2(s * 0.13f, 0.78f), new Vector2(s * 0.155f, 0.9f) }, new[] { 0.018f }, 0.004f, 1f, 0.001f);
                b.Box(WearJoint.UpperArmL, -ArmX - 0.093f, 1.16f, 0f, 0.014f, 0.1f, 0.07f, 0.005f, WearTone.Main);
                b.Tex(WearTex.Metal);
                b.Box(WearJoint.UpperArmL, -ArmX - 0.101f, 1.2f, 0f, 0.006f, 0.008f, 0.056f, 0.002f, WearTone.Silver);
                b.Plain();
                Patch(b, WearTone.Accent, t, -0.11f, 1.15f, 0.06f, 0.04f, 0.004f, 0.012f, 0.008f);
            }),
            I("Kurtka dżinsowa", 0x4a6fa5, b =>
            {
                // Denim jacket: tan top-stitched yoke and panel seams, flap chest pockets, metal buttons, waistband with
                // side tabs, buttoned cuffs and a sherpa collar.
                var t = TorsoRings(0.67f, 0.006f, 0.006f);
                b.Tex(WearTex.Denim, null, 1.1f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.09f);
                LowerSleeves(b, WearTone.Main, 0.8f, 0.086f);
                Cuffs(b, WearTone.Main, 0.762f, 0.81f, 0.09f);
                BandOn(b, WearTone.Main, t, 0.655f, 0.71f, 0.003f, 24);
                Strip(b, WearTone.Main, t, new[] { new Vector2(0f, 0.66f), new Vector2(0f, 1.3f) }, new[] { 0.018f }, 0.003f, 1f, 0.0015f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Patch(b, WearTone.Main, t, s * 0.1f, 1.11f, 0.09f, 0.08f, 0.004f, 0.012f, 0.004f);
                    Patch(b, WearTone.Main, t, s * 0.1f, 1.155f, 0.095f, 0.035f, 0.009f, 0.012f, 0.008f);
                }
                b.Tex(WearTex.Cotton);
                for (int s = -1; s <= 1; s += 2)
                {
                    Strip(b, WearTone.Tan, t, new[] { new Vector2(s * 0.03f, 1.205f), new Vector2(s * 0.12f, 1.21f), new Vector2(s * 0.2f, 1.24f) }, new[] { 0.0018f }, 0.001f, 1f, 0.001f);
                    Strip(b, WearTone.Tan, t, new[] { new Vector2(s * 0.1f, 0.71f), new Vector2(s * 0.1f, 1.065f) }, new[] { 0.0018f }, 0.001f, 1f, 0.001f);
                    Strip(b, WearTone.Tan, t, new[] { new Vector2(s * 0.03f, 1.205f), new Vector2(s * 0.12f, 1.21f), new Vector2(s * 0.2f, 1.24f) }, new[] { 0.0018f }, 0.001f, -1f, 0.001f);
                }
                b.Tex(WearTex.Fur, null, 0.5f);
                ShirtCollar(b, WearTone.Cream, t, 0.1f, 1.215f, 0.032f, 0.005f, 0.003f);
                b.Tex(WearTex.Metal);
                for (int i = 0; i < 5; i++) Button(b, WearTone.Silver, t, 0f, 0.74f + i * 0.11f, 0.01f, 0.01f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Button(b, WearTone.Silver, t, s * 0.1f, 1.145f, 0.008f, 0.015f);
                }
            }),
            I("Sweter w romby", 0x2e7d32, b =>
            {
                // Argyle V-neck jumper over a white shirt: knit diamonds with an overcheck, ribbed V, hem and cuffs.
                var t = TorsoRings(0.668f, 0.004f, 0.004f);
                b.Tex(WearTex.Argyle, WearTone.Pale, 1.15f);
                TorsoShell(b, WearTone.Main, t);
                b.Tex(WearTex.Knit, null, 1f);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.088f);
                LowerSleeves(b, WearTone.Main, 0.8f, 0.083f);
                b.Tex(WearTex.Knit, null, 0.5f);
                Band(b, Body, WearTone.Main, 24, 0f, 0f, 0.655f, 0.71f, 0.232f, 0.155f, 6f);
                Cuffs(b, WearTone.Main, 0.762f, 0.815f, 0.087f);
                b.Tex(WearTex.Cotton);
                Strip(b, WearTone.White, t, new[] { new Vector2(0f, 1.338f), new Vector2(0f, 1.24f), new Vector2(0f, 1.12f) }, new[] { 0.085f, 0.055f, 0.006f }, 0.002f, 1f, 0.0005f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Strip(b, WearTone.White, t, new[] { new Vector2(s * 0.04f, 1.338f), new Vector2(s * 0.07f, 1.28f) }, new[] { 0.016f, 0.009f }, 0.0025f, 1f, 0.0035f);
                    b.Tex(WearTex.Knit, null, 0.4f);
                    Strip(b, WearTone.Main, t, new[] { new Vector2(s * 0.125f, 1.337f), new Vector2(s * 0.07f, 1.23f), new Vector2(s * 0.004f, 1.11f) }, new[] { 0.014f }, 0.003f, 1f, 0.002f);
                    b.Tex(WearTex.Cotton);
                }
                b.Tex(WearTex.Plastic);
                Button(b, WearTone.White, t, 0f, 1.25f, 0.006f, 0.005f);
            }),
            I("Koszulka koszykarska", 0xf1c40f, b =>
            {
                // Basketball jersey: sleeveless mesh, contrast binding round the neck and arms, side panels, number 17.
                var t = TorsoRings(0.655f, 0.002f, 0.002f);
                b.Tex(WearTex.Mesh, null, 0.6f);
                TorsoShell(b, WearTone.Main, t);
                b.Tex(WearTex.Cotton, null, 0.6f);
                for (int s = -1; s <= 1; s += 2) ShoulderStrap(b, WearTone.Accent, t, s * 0.168f, 1.06f, 1.06f, 0.012f, 0.003f, 0.001f);
                RibCollar(b, WearTone.Accent, 0.13f, 0.118f, 1.344f);
                SideStrip(b, WearTone.Accent, t, 0.67f, 1.05f, 0.035f, 0.002f);
                BandOn(b, WearTone.Accent, t, 0.652f, 0.675f, 0.002f, 24);
                Number(b, WearTone.Accent, t, "17", 0f, 0.99f, 0.24f, -1f, 0.004f);
                Number(b, WearTone.Accent, t, "17", 0f, 1.0f, 0.15f, 1f, 0.004f);
            }),
            I("Kombinezon wyścigowy", 0xe67e22, b =>
            {
                // Racing suit top: fireproof canvas, padded stand collar with a tab, white racing stripes down the front
                // and the sleeves, sponsor patches, elastic waist and cuffs, zip.
                var t = TorsoRings(0.665f, 0.006f, 0.008f);
                b.Tex(WearTex.Canvas, null, 1.4f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.09f);
                LowerSleeves(b, WearTone.Main, 0.8f, 0.085f);
                b.Tex(WearTex.Rubber);
                Band(b, Body, WearTone.Deep, 16, 0f, 0.004f, 1.302f, 1.346f, 0.152f, 0.135f, 3.4f, 0.024f, false, 0.004f);
                Cuffs(b, WearTone.Deep, 0.762f, 0.81f, 0.088f);
                BandOn(b, WearTone.Deep, t, 0.86f, 0.9f, 0.003f, 24);
                b.Tex(WearTex.Cotton);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.White, t, new[] { new Vector2(s * 0.07f, 0.67f), new Vector2(s * 0.07f, 1.0f), new Vector2(s * 0.085f, 1.3f) }, new[] { 0.014f }, 0.0015f, 1f, 0.001f);
                FlatStrip(b, UpperArm, WearTone.White, new[] { TV(ArmX + 0.091f, 1.0f, 0f), TV(ArmX + 0.092f, 1.15f, 0f), TV(ArmX + 0.09f, 1.27f, 0f) },
                    new[] { Vector3.right, Vector3.right, Vector3.right }, new[] { 0.016f }, 0.003f, true);
                FlatStrip(b, LowerArm, WearTone.White, new[] { TV(ArmX + 0.086f, 0.81f, 0f), TV(ArmX + 0.086f, 1.0f, 0f) },
                    new[] { Vector3.right, Vector3.right }, new[] { 0.015f }, 0.003f, true);
                b.Tex(WearTex.Metal);
                Strip(b, WearTone.Silver, t, new[] { new Vector2(0f, 0.9f), new Vector2(0f, 1.32f) }, new[] { 0.005f }, 0.0025f, 1f, 0.001f);
                b.Plain();
                Patch(b, WearTone.Yellow, t, 0.13f, 1.12f, 0.075f, 0.035f, 0.004f, 0.012f, 0.006f);
                Patch(b, WearTone.Red, t, 0.13f, 1.12f, 0.05f, 0.012f, 0.0055f, 0.012f, 0.002f);
                Patch(b, WearTone.White, t, -0.13f, 1.14f, 0.07f, 0.03f, 0.004f, 0.012f, 0.004f);
                Patch(b, WearTone.Navy, t, -0.13f, 1.14f, 0.026f, 0.018f, 0.0055f, 0.012f, 0.002f);
                Patch(b, WearTone.Black, t, 0.13f, 0.98f, 0.07f, 0.04f, 0.004f, 0.012f, 0.006f);
                Patch(b, WearTone.Silver, t, 0.13f, 0.98f, 0.045f, 0.01f, 0.0085f, 0.012f, 0.002f);
                Number(b, WearTone.White, t, "7", 0f, 1.03f, 0.18f, -1f, 0.004f);
            }),
            I("Kamizelka taktyczna", 0x5c6b3a, b =>
            {
                // Plate carrier over a dark tee: front and back plates with MOLLE webbing, magazine pouches with flaps,
                // padded shoulder straps, cummerbund, a flag patch and a drag handle.
                var t = TorsoRings(0.665f, 0f, 0.005f);
                b.Tex(WearTex.Cotton, null, 1.2f);
                b.Loft(Body, WearTone.Charcoal, 20, t);
                UpperSleeves(b, WearTone.Charcoal, 1.08f, 0.088f, 0.004f);
                RibCollar(b, WearTone.Charcoal, 0.13f, 0.116f);
                b.Tex(WearTex.Canvas, null, 0.9f);
                BandOn(b, WearTone.Main, t, 0.72f, 0.86f, 0.012f, 20);
                float zf = Fz(t, 0f, 1.06f), zb = -Fz(t, 0f, 1.06f, -1f);
                b.Box(Body, 0f, 1.04f, zf + 0.012f, 0.34f, 0.40f, 0.05f, 0.018f, WearTone.Main);
                b.Box(Body, 0f, 1.04f, -zb - 0.012f, 0.34f, 0.40f, 0.05f, 0.018f, WearTone.Main);
                for (int s = -1; s <= 1; s += 2) ShoulderStrap(b, WearTone.Main, t, s * 0.12f, 1.2f, 1.2f, 0.028f, 0.006f, 0.001f);
                b.Tex(WearTex.Canvas, null, 0.5f);
                for (int i = 0; i < 3; i++)
                {
                    b.Box(Body, 0f, 1.17f - i * 0.05f, zf + 0.039f, 0.31f, 0.022f, 0.006f, 0.002f, WearTone.Dark);
                    if (i < 2) b.Box(Body, 0f, 1.17f - i * 0.06f, -zb - 0.039f, 0.31f, 0.022f, 0.006f, 0.002f, WearTone.Dark);
                }
                for (int i = -1; i <= 1; i++)
                {
                    b.Box(Body, i * 0.085f, 0.92f, zf + 0.055f, 0.075f, 0.12f, 0.035f, 0.01f, WearTone.Main);
                    b.Box(Body, i * 0.085f, 0.975f, zf + 0.06f, 0.08f, 0.035f, 0.04f, 0.008f, WearTone.Dark);
                }
                b.Plain();
                b.Box(Body, 0.085f, 1.065f, zf + 0.041f, 0.08f, 0.05f, 0.006f, 0.003f, WearTone.Gray);
                b.Box(Body, 0.085f, 1.065f, zf + 0.043f, 0.064f, 0.036f, 0.006f, 0.002f, WearTone.Accent);
                b.Tex(WearTex.Canvas, null, 0.5f);
                b.Tube(Body, WearTone.Dark, 6, new[] { 0.007f }, new[] { TV(-0.05f, 1.22f, -zb - 0.036f), TV(-0.03f, 1.27f, -zb - 0.05f), TV(0.03f, 1.27f, -zb - 0.05f), TV(0.05f, 1.22f, -zb - 0.036f) }, false, 1, 2f, 4f, Vector3.forward);
            }),
            I("Szata czarodzieja", 0x4527a0, b =>
            {
                // Wizard robe: star-strewn cloth, wide bell sleeves with gold trim, gold-edged front and neckline, a rope
                // belt with a tassel, the robe running on over the thighs.
                var t = TorsoRings(0.64f, 0.008f, 0.004f);
                b.Tex(WearTex.Stars, WearTone.Gold, 0.9f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.092f);
                LowerSleeves(b, WearTone.Main, 0.79f, 0.086f, 0.05f);
                CoatSkirt(b, WearTone.Main, 0.58f, 0.44f, 0.01f);
                b.Tex(WearTex.Felt);
                Band(b, LowerArm, WearTone.Gold, 12, ArmX, 0f, 0.784f, 0.804f, 0.14f, 0.14f, 4f, 0.007f, true);
                Strip(b, WearTone.Gold, t, new[] { new Vector2(0f, 0.645f), new Vector2(0f, 1.15f) }, new[] { 0.014f }, 0.002f, 1f, 0.001f);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.Gold, t, new[] { new Vector2(s * 0.13f, 1.336f), new Vector2(s * 0.07f, 1.24f), new Vector2(s * 0.003f, 1.15f) }, new[] { 0.013f }, 0.002f, 1f, 0.001f);
                RibCollar(b, WearTone.Gold, 0.135f, 0.12f, 1.344f);
                b.Tex(WearTex.Canvas, null, 0.4f);
                BandOn(b, WearTone.Gold, t, 0.84f, 0.858f, 0.003f, 20, 0.004f);
                float z = Fz(t, -0.07f, 0.85f);
                b.Tube(Body, WearTone.Gold, 6, new[] { 0.006f, 0.005f }, new[] { TV(-0.07f, 0.85f, z + 0.008f), TV(-0.075f, 0.79f, z + 0.01f), TV(-0.07f, 0.73f, z + 0.009f) }, false, 1);
                b.Tex(WearTex.Fur, null, 0.4f);
                b.Ball(Body, WearTone.Gold, -0.07f, 0.71f, z + 0.01f, 0.014f, 0.028f, 0.014f, 8, 4);
            }),
        };
    }
}
