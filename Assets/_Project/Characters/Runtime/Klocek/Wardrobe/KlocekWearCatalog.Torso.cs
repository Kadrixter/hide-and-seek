using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Torso wearables 1..8, smooth shells built from the pieces in .TorsoParts.cs (shell round the torso, sleeves,
    /// bands, collars, strips); 9..13 in .Torso2.cs, 14..21 in .Torso3.cs.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        // Front face of the old box shirt (kept for older code that places details on the torso).
        const float Front = 0.1415f;
        const WearJoint UpperLegL = WearJoint.UpperLegL;

        static Item[] TorsoItems() => new[]
        {
            I("Bluza z kapturem", 0x7f8790, b =>
            {
                // Fleece hoodie: ribbed hem and cuffs, hood lying on the back, kangaroo pocket, drawstrings with metal tips.
                var t = TorsoRings(0.675f, 0.002f);
                b.Tex(WearTex.Cotton, null, 1.3f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main);
                LowerSleeves(b, WearTone.Main, 0.81f);
                HoodOnBack(b, WearTone.Main, WearTone.Main, t);
                Patch(b, WearTone.Main, t, 0f, 0.80f, 0.27f, 0.15f, 0.006f, 0.016f, 0.012f);
                b.Tex(WearTex.Knit, null, 0.6f);
                Band(b, Body, WearTone.Dark, 24, 0f, 0f, 0.655f, 0.715f, 0.23f, 0.153f, 6f);
                Cuffs(b, WearTone.Dark, 0.77f, 0.83f, 0.085f);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.Dark, t, new[] { new Vector2(s * 0.137f, 0.735f), new Vector2(s * 0.112f, 0.865f) }, new[] { 0.007f }, 0.0035f, 1f, 0.0045f);
                b.Tex(WearTex.Cotton, null, 0.5f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * 0.048f;
                    b.Tube(Body, WearTone.White, 6, new[] { 0.0045f }, new[] { TV(x, 1.25f, Fz(t, x, 1.25f) + 0.007f), TV(x * 1.05f, 1.19f, Fz(t, x, 1.19f) + 0.006f), TV(x * 1.1f, 1.13f, Fz(t, x, 1.13f) + 0.0055f) }, false, 0);
                    b.Tex(WearTex.Metal);
                    b.Tube(Body, WearTone.Silver, 6, new[] { 0.0055f }, new[] { TV(x * 1.1f, 1.135f, Fz(t, x, 1.13f) + 0.0055f), TV(x * 1.11f, 1.11f, Fz(t, x, 1.11f) + 0.0055f) }, false, 1);
                    b.Tex(WearTex.Cotton, null, 0.5f);
                }
            }),
            I("Kamizelka odblaskowa", 0xc6dd1a, b =>
            {
                // Hi-vis mesh vest: reflective tape round the body and over the shoulders, dark edging, zip, ID card pocket.
                var t = TorsoRings(0.675f, 0.006f, 0.004f);
                b.Tex(WearTex.Mesh, null, 0.8f);
                TorsoShell(b, WearTone.Main, t);
                b.Tex(WearTex.Canvas, null, 0.6f);
                BandOn(b, WearTone.Dark, t, 0.665f, 0.69f, 0.003f);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.Dark, t, new[] { new Vector2(s * 0.125f, 1.335f), new Vector2(s * 0.07f, 1.25f), new Vector2(s * 0.008f, 1.17f) }, new[] { 0.009f }, 0.003f, 1f, 0.001f);
                b.Tex(WearTex.Plastic);
                BandOn(b, WearTone.Silver, t, 0.76f, 0.805f, 0.004f);
                BandOn(b, WearTone.Silver, t, 0.875f, 0.92f, 0.004f);
                for (int s = -1; s <= 1; s += 2) ShoulderStrap(b, WearTone.Silver, t, s * 0.125f, 0.92f, 0.92f, 0.022f, 0.003f, 0.0045f);
                b.Tex(WearTex.Metal);
                Strip(b, WearTone.Silver, t, new[] { new Vector2(0f, 0.672f), new Vector2(0f, 1.17f) }, new[] { 0.005f }, 0.003f, 1f, 0.004f);
                b.Tex(WearTex.Plastic);
                Patch(b, WearTone.Ice, t, -0.1f, 1.05f, 0.075f, 0.1f, 0.006f, 0.014f, 0.005f);
                b.Plain();
                Patch(b, WearTone.White, t, -0.1f, 1.045f, 0.055f, 0.075f, 0.004f, 0.012f, 0.003f);
                Patch(b, WearTone.Navy, t, -0.1f, 1.065f, 0.045f, 0.012f, 0.0055f, 0.012f, 0.002f);
                Patch(b, WearTone.Gray, t, -0.112f, 1.035f, 0.02f, 0.025f, 0.0055f, 0.012f, 0.002f);
            }),
            I("Kurtka skórzana", 0x2b2523, b =>
            {
                // Biker jacket over a white tee: off-centre zip, wide lapels with snaps, belt at the hem, zipped pockets and cuffs.
                var t = TorsoRings(0.67f, 0.004f, 0.009f);
                b.Tex(WearTex.Leather, null, 0.9f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.09f);
                LowerSleeves(b, WearTone.Main, 0.762f, 0.085f);
                Band(b, Body, WearTone.Main, 24, 0f, 0f, 0.652f, 0.708f, 0.233f, 0.156f, 6f);
                Cuffs(b, WearTone.Main, 0.765f, 0.81f, 0.088f);
                ShirtCollar(b, WearTone.Main, t, 0.115f, 1.235f, 0.03f, 0.005f);
                b.Tex(WearTex.Cotton);
                Strip(b, WearTone.White, t, new[] { new Vector2(0f, 1.335f), new Vector2(0f, 1.24f), new Vector2(0f, 1.13f) }, new[] { 0.075f, 0.05f, 0.006f }, 0.003f, 1f, 0.0005f);
                b.Tex(WearTex.Leather, null, 0.9f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Strip(b, WearTone.Main, t, new[] { new Vector2(s * 0.125f, 1.325f), new Vector2(s * 0.118f, 1.24f), new Vector2(s * 0.085f, 1.13f), new Vector2(s * 0.05f, 1.07f) },
                        new[] { 0.034f, 0.036f, 0.026f, 0.008f }, 0.006f, 1f, 0.005f);
                    Strip(b, WearTone.Main, t, new[] { new Vector2(s * 0.115f, 0.98f), new Vector2(s * 0.19f, 0.98f) }, new[] { 0.025f }, 0.004f, 1f, 0.001f);
                }
                b.Tex(WearTex.Metal);
                Strip(b, WearTone.Silver, t, new[] { new Vector2(-0.03f, 0.675f), new Vector2(-0.03f, 0.9f), new Vector2(0.04f, 1.1f), new Vector2(0.075f, 1.2f) }, new[] { 0.005f }, 0.003f, 1f, 0.004f);
                Strip(b, WearTone.Silver, t, new[] { new Vector2(-0.16f, 1.07f), new Vector2(-0.10f, 1.16f) }, new[] { 0.004f }, 0.0025f, 1f, 0.001f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Strip(b, WearTone.Silver, t, new[] { new Vector2(s * 0.09f, 0.84f), new Vector2(s * 0.17f, 0.86f) }, new[] { 0.004f }, 0.0025f, 1f, 0.001f);
                    Button(b, WearTone.Silver, t, s * 0.075f, 1.12f, 0.009f, 0.019f);
                    Button(b, WearTone.Silver, t, s * 0.17f, 0.985f, 0.008f, 0.012f);
                }
                b.Box(Body, -0.19f, 0.68f, Fz(t, -0.19f, 0.68f) + 0.006f, 0.045f, 0.035f, 0.012f, 0.004f, WearTone.Silver);
                b.Tube(LowerArm, WearTone.Silver, 6, new[] { 0.003f }, new[] { TV(ArmX + 0.03f, 0.79f, 0.087f), TV(ArmX + 0.03f, 0.88f, 0.086f) }, true, 1, 1.6f, 4f, Vector3.right);
            }),
            I("Koszula w kratę", 0xc0392b, b =>
            {
                // Flannel shirt: plaid everywhere, buttoned placket, turned-down collar, two chest pockets with flaps, cuffs.
                var t = TorsoRings(0.66f, 0.001f, 0.007f);
                b.Tex(WearTex.Plaid, WearTone.Deep, 1.1f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main);
                LowerSleeves(b, WearTone.Main, 0.8f);
                Cuffs(b, WearTone.Main, 0.77f, 0.83f, 0.085f);
                ShirtCollar(b, WearTone.Main, t);
                Strip(b, WearTone.Main, t, new[] { new Vector2(0f, 0.665f), new Vector2(0f, 1.3f) }, new[] { 0.016f }, 0.0025f, 1f, 0.001f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Patch(b, WearTone.Main, t, s * 0.1f, 1.115f, 0.085f, 0.095f, 0.004f, 0.012f, 0.004f);
                    Patch(b, WearTone.Main, t, s * 0.1f, 1.168f, 0.09f, 0.03f, 0.009f, 0.012f, 0.005f);
                }
                b.Tex(WearTex.Plastic);
                for (int i = 0; i < 6; i++) Button(b, WearTone.Cream, t, 0f, 0.72f + i * 0.105f, 0.0085f, 0.01f);
                for (int s = -1; s <= 1; s += 2) Button(b, WearTone.Cream, t, s * 0.1f, 1.165f, 0.007f, 0.014f);
            }),
            I("Fartuch rzeźnika", 0xececec, b =>
            {
                // Striped butcher's apron (bib, neck strap, ties with a bow at the back, skirt that moves with the legs) over a white tee.
                var t = TorsoRings(0.665f);
                b.Tex(WearTex.Cotton, null, 1.2f);
                TorsoShell(b, WearTone.White, t);
                UpperSleeves(b, WearTone.White, 1.08f, 0.088f, 0.004f);
                RibCollar(b, WearTone.White);
                b.Tex(WearTex.Pinstripe, WearTone.Deep, 1.2f);
                Patch(b, WearTone.Main, t, 0f, 1.04f, 0.22f, 0.37f, 0.008f, 0.014f, 0.006f);
                Patch(b, WearTone.Main, t, 0f, 0.765f, 0.41f, 0.2f, 0.012f, 0.014f, 0.006f);
                b.Pair(UpperLeg, 0.1f, 0.535f, 0.144f, 0.205f, 0.29f, 0.012f, 0.005f, WearTone.Main);
                b.Tex(WearTex.Canvas, null, 0.6f);
                BandOn(b, WearTone.Main, t, 0.84f, 0.862f, 0.003f, 24, 0f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var path = new System.Collections.Generic.List<Vector3> { TV(s * 0.095f, 1.205f, Fz(t, s * 0.095f, 1.205f) + 0.009f) };
                    var nrm = new System.Collections.Generic.List<Vector3> { Vector3.forward };
                    for (int d = 30; d <= 150; d += 30)
                    {
                        Vector3 dir = TV(0f, Mathf.Sin(d * Mathf.Deg2Rad), Mathf.Cos(d * Mathf.Deg2Rad));
                        path.Add(Surf(t, TV(s * 0.15f, 1.22f, 0f), dir, 0.001f));
                        nrm.Add(dir);
                    }
                    path.Add(TV(s * 0.02f, 1.29f, Fz(t, 0f, 1.29f, -1f) - 0.001f));
                    nrm.Add(Vector3.back);
                    FlatStrip(b, Body, WearTone.Main, path, nrm, new[] { 0.009f }, 0.004f);
                }
                float zb = Fz(t, 0f, 0.85f, -1f) - 0.01f;
                b.Ball(Body, WearTone.Main, 0.03f, 0.855f, zb, 0.03f, 0.018f, 0.01f, 8, 3, 2f, true);
                b.Pair(Body, 0.02f, 0.80f, zb, 0.016f, 0.09f, 0.008f, 0.003f, WearTone.Main);
                b.Tex(WearTex.Canvas, null, 0.6f);
                Patch(b, WearTone.Main, t, -0.045f, 1.10f, 0.08f, 0.085f, 0.013f, 0.012f, 0.004f);
                b.Tex(WearTex.Plastic);
                b.Tube(Body, WearTone.Black, 6, new[] { 0.0055f }, new[] { TV(-0.025f, 1.12f, Fz(t, -0.025f, 1.12f) + 0.012f), TV(-0.025f, 1.18f, Fz(t, -0.025f, 1.18f) + 0.012f) }, false, 2);
                b.Plain();
                foreach (var (x, y, r) in new[] { (0.09f, 0.97f, 0.022f), (-0.12f, 0.82f, 0.015f), (0.05f, 1.15f, 0.01f), (0.14f, 0.74f, 0.012f) })
                    b.Ball(Body, WearTone.Red, x, y, Fz(t, x, y) + 0.01f + (y < 0.865f ? 0.004f : 0f), r, r * 0.8f, 0.003f, 8, 3);
                b.Ball(UpperLeg, WearTone.Red, 0.07f, 0.48f, 0.15f, 0.02f, 0.014f, 0.003f, 8, 3);
            }),
            I("Garnitur", 0x1b2a4a, b =>
            {
                // Tailored suit jacket: notched lapels over a white shirt and tie, two buttons, breast pocket with a square,
                // flap pockets, shirt cuffs showing below the sleeves.
                var t = TorsoRings(0.645f, 0.006f, 0.012f, 0.004f);
                b.Tex(WearTex.Wool, null, 0.7f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.09f);
                LowerSleeves(b, WearTone.Main, 0.79f, 0.085f);
                b.Tex(WearTex.Cotton);
                Cuffs(b, WearTone.White, 0.77f, 0.80f, 0.079f);
                Strip(b, WearTone.White, t, new[] { new Vector2(0f, 1.338f), new Vector2(0f, 1.2f), new Vector2(0f, 1.0f) }, new[] { 0.08f, 0.05f, 0.006f }, 0.003f, 1f, 0.0005f);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.White, t, new[] { new Vector2(s * 0.03f, 1.338f), new Vector2(s * 0.058f, 1.285f) }, new[] { 0.014f, 0.008f }, 0.003f, 1f, 0.0045f);
                b.Tex(WearTex.StripesH, WearTone.Maroon, 0.35f);
                b.Ball(Body, WearTone.Red, 0f, 1.305f, Fz(t, 0f, 1.305f) + 0.006f, 0.018f, 0.016f, 0.01f, 8, 4);
                Strip(b, WearTone.Red, t, new[] { new Vector2(0f, 1.295f), new Vector2(0f, 1.2f), new Vector2(0f, 1.08f), new Vector2(0f, 1.055f) }, new[] { 0.012f, 0.019f, 0.025f, 0.004f }, 0.003f, 1f, 0.0045f);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Tex(WearTex.Plastic);
                    Strip(b, WearTone.Dark, t, new[] { new Vector2(s * 0.13f, 1.33f), new Vector2(s * 0.112f, 1.235f), new Vector2(s * 0.07f, 1.12f), new Vector2(s * 0.016f, 0.98f) },
                        new[] { 0.026f, 0.034f, 0.024f, 0.006f }, 0.004f, 1f, 0.006f);
                    b.Tex(WearTex.Wool, null, 0.7f);
                    Patch(b, WearTone.Main, t, s * 0.125f, 0.80f, 0.095f, 0.026f, 0.007f, 0.012f, 0.004f);
                }
                Patch(b, WearTone.Main, t, -0.125f, 1.13f, 0.075f, 0.013f, 0.005f, 0.012f, 0.003f);
                b.Tex(WearTex.Cotton);
                Patch(b, WearTone.White, t, -0.13f, 1.145f, 0.04f, 0.022f, 0.004f, 0.012f, 0.004f);
                b.Tex(WearTex.Plastic);
                Button(b, WearTone.Black, t, 0.012f, 0.95f, 0.01f, 0.007f);
                Button(b, WearTone.Black, t, 0.012f, 0.86f, 0.01f, 0.007f);
                for (int i = 0; i < 3; i++) b.Ball(LowerArm, WearTone.Black, ArmX + 0.084f, 0.82f + i * 0.022f, -0.03f, 0.004f, 0.008f, 0.008f, 6, 3, 2f, true);
            }),
            I("Sweter świąteczny", 0xc62828, b =>
            {
                // Christmas jumper: chunky knit, a Nordic band across the chest and the sleeves, a knitted tree with baubles and a star.
                var t = TorsoRings(0.672f, 0.005f, 0.003f);
                b.Tex(WearTex.Knit, null, 1.1f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.089f);
                LowerSleeves(b, WearTone.Main, 0.8f, 0.084f);
                b.Tex(WearTex.Knit, null, 0.5f);
                Band(b, Body, WearTone.Dark, 24, 0f, 0f, 0.655f, 0.71f, 0.233f, 0.156f, 6f);
                Cuffs(b, WearTone.Dark, 0.77f, 0.825f, 0.087f);
                RibCollar(b, WearTone.Dark);
                b.Tex(WearTex.Nordic, WearTone.Main, 0.62f);
                BandOn(b, WearTone.White, t, 1.08f, 1.205f, 0.003f, 24);
                Cuffs(b, WearTone.White, 1.12f, 1.2f, 0.092f, UpperArm);
                b.Tex(WearTex.Knit, null, 0.55f);
                float z0 = Fz(t, 0f, 0.86f);
                for (int i = 0; i < 3; i++)
                    b.Box(Body, 0f, 0.80f + i * 0.065f, z0 + 0.002f + i * 0.0005f, 0.17f - i * 0.05f, 0.07f, 0.012f, 0.008f, WearTone.Green);
                b.Box(Body, 0f, 0.752f, z0 - 0.001f, 0.035f, 0.035f, 0.01f, 0.004f, WearTone.Brown);
                b.Tex(WearTex.Metal);
                b.Ball(Body, WearTone.Gold, 0f, 1.0f, z0 + 0.008f, 0.024f, 0.024f, 0.006f, 5, 3, 1.2f);
                foreach (var (x, y, c) in new[] { (-0.05f, 0.79f, WearTone.Yellow), (0.045f, 0.845f, WearTone.Sky), (-0.02f, 0.91f, WearTone.White), (0.06f, 0.775f, WearTone.Pink) })
                    b.Ball(Body, c, x, y, z0 + 0.008f, 0.011f, 0.011f, 0.006f, 8, 3);
            }),
            I("Zbroja rycerska", 0xc8ccd2, b =>
            {
                // Plate armour: cuirass with a keel, faulds over a mail skirt, gorget, pauldrons down to the elbow with a
                // lame step, vambraces flaring into gauntlet cuffs, elbow cops, leather belt with a gold buckle, a red cross.
                var t = TorsoRings(0.69f, 0.01f, 0.012f, 0.008f);
                b.Tex(WearTex.Metal);
                b.Loft(Body, WearTone.Main, 20, t);
                Strip(b, WearTone.Light, t, new[] { new Vector2(0f, 0.8f), new Vector2(0f, 1.05f), new Vector2(0f, 1.3f) }, new[] { 0.006f, 0.012f, 0.008f }, 0.003f, 1f, 0.001f);
                BandOn(b, WearTone.Dark, t, 0.73f, 0.80f, 0.006f, 20, 0.006f);
                Band(b, Body, WearTone.Main, 16, 0f, 0.004f, 1.312f, 1.347f, 0.158f, 0.14f, 3.5f, 0.02f, false, 0.008f);
                UpperSleeves(b, WearTone.Dark, 0.995f, 0.086f);
                b.Loft(UpperArm, WearTone.Main, 12, new[]
                {
                    AR(1.16f, 0.08f), AR(1.16f, 0.108f, 3.4f), AR(1.19f, 0.112f, 3.2f), AR(1.27f, 0.113f, 3f),
                    AR(1.33f, 0.1f, 3f), AR(1.36f, 0.06f, 2.4f), AR(1.368f, 0f),
                }, true);
                LowerSleeves(b, WearTone.Main, 0.762f, 0.083f, 0.016f);
                b.Ball(LowerArm, WearTone.Light, ArmX + 0.084f, 1.0f, 0f, 0.016f, 0.046f, 0.046f, 8, 3, 2f, true);
                b.Tex(WearTex.Mesh, null, 0.45f);
                Band(b, Body, WearTone.Gray, 16, 0f, 0f, 0.625f, 0.70f, 0.245f, 0.168f, 6f, 0.03f);
                b.Tex(WearTex.Leather);
                BandOn(b, WearTone.Brown, t, 0.695f, 0.728f, 0.008f, 16);
                b.Tex(WearTex.Metal);
                b.Box(Body, 0f, 0.711f, Fz(t, 0f, 0.711f) + 0.012f, 0.045f, 0.04f, 0.012f, 0.004f, WearTone.Gold);
                for (int s = -1; s <= 1; s += 2) Button(b, WearTone.Gold, t, s * 0.17f, 1.25f, 0.009f, 0.007f);
                b.Tex(WearTex.Felt);
                Patch(b, WearTone.Red, t, 0.09f, 1.06f, 0.03f, 0.15f, 0.004f, 0.012f, 0.003f);
                Patch(b, WearTone.Red, t, 0.09f, 1.09f, 0.1f, 0.03f, 0.0045f, 0.012f, 0.003f);
            }),
        };
    }
}
