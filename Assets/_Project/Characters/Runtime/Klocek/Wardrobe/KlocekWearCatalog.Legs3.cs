using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>The third batch of the legs slot (items 14..21: 14..17 here, 18..21 in .Legs4.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] ExtraLegItems() => Join(new[]
        {
            I("Spodnie garniturowe", 0x2a3550, b =>
            {
                // Suit trousers in pinstripe wool: pressed creases front and back, slanted pockets, jetted back
                // pockets with a button, a slim black belt.
                var thigh = LgThighProfile(LegRx, 0.1155f);
                var shin = LgShinProfile();
                b.Tex(WearTex.Pinstripe, WearTone.Pale, 0.8f);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                foreach (float a in new[] { 90f, 270f })
                {
                    b.Tube(UpperLeg, WearTone.Main, 4, new[] { 0.0018f }, new[] { LgOnLeg(thigh, 0.335f, a, 0.0004f), LgOnLeg(thigh, 0.56f, a, 0.0004f) }, true, 1);
                    b.Tube(LowerLeg, WearTone.Main, 4, new[] { 0.0018f }, new[] { LgOnLeg(shin, 0.08f, a, 0.0004f), LgOnLeg(shin, 0.32f, a, 0.0004f) }, true, 1);
                }
                LgBelt(b, WearTone.Black, WearTone.Silver, WearTone.Main, WearTex.Pinstripe);
                b.Tex(WearTex.Pinstripe, WearTone.Pale, 0.8f);
                LgFrontPockets(b, WearTone.Dark, 0.635f, 0.0022f);
                b.Plain();
                b.Pair(Pelvis, 0.098f, 0.615f, -(HipRz + 0.002f), 0.075f, 0.007f, 0.006f, 0.002f, WearTone.Deep);
                b.Tex(WearTex.Plastic);
                b.Ball(Pelvis, WearTone.Deep, 0.098f, 0.603f, -(HipRz + 0.003f), 0.0055f, 0.0055f, 0.003f, 6, 2, 2f, true);
            }),
            I("Podarte dżinsy", 0x8fb0d8, b =>
            {
                // Light-wash ripped jeans: a torn knee showing skin through frayed threads, a rip on the other thigh,
                // a stitched patch on a shin, faded whiskers at the hips, raw hems.
                var thigh = LgThighProfile();
                var shin = LgShinProfile();
                b.Tex(WearTex.Denim);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                LgBelt(b, WearTone.Black, WearTone.Silver, WearTone.Main, WearTex.Denim);
                b.Tex(WearTex.Denim);
                LgFrontPockets(b, WearTone.Dark);
                LgBackPockets(b, WearTone.Main, WearTone.White, true);
                LgFly(b, WearTone.White);
                // Rips: skin just over the cloth, a frayed rim round it and threads across.
                foreach (var (x, y, w, h) in new[] { (0.105f, 0.39f, 0.082f, 0.04f), (-0.1f, 0.5f, 0.06f, 0.026f) })
                {
                    var j = x > 0f ? UpperLeg : WearJoint.UpperLegL;
                    float z = ThighRz + 0.0012f;
                    b.Plain();
                    b.Box(j, x, y, z, w, h, 0.004f, 0.0015f, WearTone.Skin);
                    b.Tex(WearTex.Wool);
                    b.Tube(j, WearTone.Pale, 4, new[] { 0.0028f }, new[]
                    {
                        V(x - w * 0.5f, y, z + 0.0015f), V(x - w * 0.3f, y + h * 0.55f, z + 0.0015f), V(x + w * 0.3f, y + h * 0.5f, z + 0.0015f),
                        V(x + w * 0.5f, y, z + 0.0015f), V(x + w * 0.3f, y - h * 0.55f, z + 0.0015f), V(x - w * 0.3f, y - h * 0.5f, z + 0.0015f), V(x - w * 0.5f, y, z + 0.0015f),
                    }, false, 0);
                    b.Plain();
                    for (int i = -1; i <= 1; i++)
                        b.Tube(j, WearTone.White, 4, new[] { 0.0011f }, new[] { V(x - w * 0.45f, y + i * h * 0.22f, z + 0.0035f), V(x + w * 0.45f, y + i * h * 0.22f + 0.003f, z + 0.0035f) }, false, 0);
                }
                b.Tex(WearTex.Denim, null, 0.8f);
                b.Box(WearJoint.LowerLegL, -0.075f, 0.2f, ShinRz + 0.002f, 0.06f, 0.06f, 0.005f, 0.002f, WearTone.Dark);
                b.Plain();
                b.Tube(WearJoint.LowerLegL, WearTone.Gold, 4, new[] { 0.0011f }, new[]
                {
                    V(-0.1f, 0.225f, ShinRz + 0.0049f), V(-0.05f, 0.225f, ShinRz + 0.0049f), V(-0.05f, 0.175f, ShinRz + 0.0049f), V(-0.1f, 0.175f, ShinRz + 0.0049f), V(-0.1f, 0.225f, ShinRz + 0.0049f),
                }, false, 0);
                // Faded whiskers below the front pockets.
                for (int i = 0; i < 3; i++)
                {
                    float y = 0.548f - i * 0.016f;
                    b.Tube(UpperLeg, WearTone.Pale, 4, new[] { 0.0014f }, new[] { V(0.13f, y + 0.008f, ThighRz + 0.0006f), V(0.075f, y - 0.004f, ThighRz + 0.0006f) }, true, 0);
                }
            }),
            I("Spodnie wyścigowe", 0xc62828, b =>
            {
                // The lower half of a racing suit: fireproof cotton, double stripes down the sides, quilted knee
                // panels, a chequered-flag patch and a number patch, elastic ankle cuffs, a Velcro waist tab.
                var thigh = LgThighProfile();
                var shin = LgShinProfile();
                b.Tex(WearTex.Cotton);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                LgWaist(b, WearTone.Main, 0.63f, 0.664f, 0.005f);
                b.Tex(WearTex.Plastic);
                b.Box(Pelvis, 0.03f, 0.647f, HipRz + 0.008f, 0.06f, 0.026f, 0.007f, 0.004f, WearTone.Black);
                LgLampas(b, UpperLeg, WearTone.White, thigh, 0.34f, 0.558f, 0.017f, WearTone.Accent);
                LgLampas(b, LowerLeg, WearTone.White, shin, 0.12f, 0.322f, 0.017f, WearTone.Accent);
                b.Tex(WearTex.Quilt, null, 0.35f);
                b.Pair(UpperLeg, LgX, 0.39f, ThighRz + 0.004f, 0.15f, 0.09f, 0.009f, 0.005f, WearTone.Dark);
                b.Pair(LowerLeg, LgX, 0.265f, ShinRz + 0.004f, 0.15f, 0.12f, 0.009f, 0.005f, WearTone.Dark);
                b.Tex(WearTex.Checker, WearTone.Black, 0.12f);
                b.Box(WearJoint.UpperLegL, -0.105f, 0.505f, ThighRz + 0.0025f, 0.07f, 0.05f, 0.005f, 0.002f, WearTone.White);
                b.Plain();
                b.Box(UpperLeg, 0.105f, 0.505f, ThighRz + 0.0025f, 0.07f, 0.05f, 0.005f, 0.002f, WearTone.Yellow);
                b.Box(UpperLeg, 0.105f, 0.505f, ThighRz + 0.005f, 0.012f, 0.032f, 0.004f, 0.0015f, WearTone.Black);
                b.Tex(WearTex.Knit, null, 0.6f);
                LgBand(b, LowerLeg, WearTone.Black, shin, 0.074f, 0.1f, 0.0025f);
            }),
            I("Spodnie taktyczne", 0x8a7a5a, b =>
            {
                // Tactical trousers: hard knee pads, a drop-leg holster strapped to the right thigh, a magazine pouch on
                // the left one, a rigger belt with a cobra buckle, reinforced seat.
                var thigh = LgThighProfile(LegRx, 0.1175f);
                var shin = LgShinProfile();
                b.Tex(WearTex.Canvas);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Pair(Pelvis, 0.1f, 0.59f, -(HipRz + 0.003f), 0.12f, 0.04f, 0.006f, 0.003f, WearTone.Dark);
                b.Tex(WearTex.Plastic);
                b.Ball(LowerLeg, WearTone.Black, LgX, 0.298f, ShinRz + 0.008f, 0.058f, 0.015f, 0.054f, 16, 4, 3f, true, Quaternion.Euler(90f, 0f, 0f));
                // Holster: thigh strap, plate, holster body and grip.
                float side = LgX + LegRx;
                LgBand(b, UpperLeg, WearTone.Black, thigh, 0.43f, 0.452f, 0.0025f);
                b.Tex(WearTex.Plastic);
                b.Box(UpperLeg, side + 0.008f, 0.45f, 0.035f, 0.014f, 0.13f, 0.07f, 0.006f, WearTone.Black);
                b.Box(UpperLeg, side + 0.012f, 0.535f, 0.045f, 0.018f, 0.045f, 0.03f, 0.006f, WearTone.Charcoal);
                b.Tex(WearTex.Canvas);
                b.Box(WearJoint.UpperLegL, -(side + 0.007f), 0.46f, 0.01f, 0.014f, 0.08f, 0.06f, 0.005f, WearTone.Dark);
                b.Box(WearJoint.UpperLegL, -(side + 0.0155f), 0.49f, 0.01f, 0.006f, 0.03f, 0.066f, 0.002f, WearTone.Dark);
                b.Tex(WearTex.Canvas, null, 0.6f);
                LgWaist(b, WearTone.Black, 0.634f, 0.664f, 0.0045f);
                b.Tex(WearTex.Metal);
                b.Box(Pelvis, 0f, 0.649f, HipRz + 0.009f, 0.056f, 0.03f, 0.009f, 0.005f, WearTone.Charcoal);
                b.Box(Pelvis, 0f, 0.649f, HipRz + 0.0125f, 0.022f, 0.018f, 0.006f, 0.003f, WearTone.Silver);
                b.Tex(WearTex.Canvas);
                LgFrontPockets(b, WearTone.Dark);
                LgFly(b, WearTone.Dark);
            }),
        }, MoreExtraLegItems());
    }
}
