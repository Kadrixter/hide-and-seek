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
            I("Kurtka baseballowa", 0x1b2a4a, VarsityJacket),
            I("Kurtka dżinsowa", 0x4a6fa5, DenimJacket),
            I("Sweter w romby", 0x2e7d32, ArgyleJumper),
            I("Koszulka koszykarska", 0xf1c40f, BasketballJersey),
            I("Kombinezon wyścigowy", 0xe67e22, RacingSuit),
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
            I("Szata czarodzieja", 0x4527a0, WizardRobe),
        };
    }
}
