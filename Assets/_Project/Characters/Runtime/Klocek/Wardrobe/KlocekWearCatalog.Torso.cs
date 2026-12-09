using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Torso wearables 1..8, smooth shells built from the pieces in .TorsoParts*.cs (shell round the torso, sleeves,
    /// bands, collars, strips, zips); the hoodie and the hi-vis vest live in .TorsoParts3.cs / .TorsoParts4.cs, the
    /// track top in .TorsoParts4.cs; 9..13 in .Torso2.cs, 14..21 in .Torso3.cs.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        // Front face of the old box shirt (kept for older code that places details on the torso).
        const float Front = 0.1415f;
        const WearJoint UpperLegL = WearJoint.UpperLegL;

        static Item[] TorsoItems() => new[]
        {
            I("Bluza z kapturem", 0x7f8790, Hoodie),
            I("Kamizelka odblaskowa", 0xc6dd1a, HiVisVest),
            I("Kurtka skórzana", 0x2b2523, BikerJacket),
            I("Koszula w kratę", 0xc0392b, b =>
            {
                // Flannel shirt: plaid everywhere, buttoned placket, turned-down collar (nothing behind the neck), two chest
                // pockets with flaps, cuffs.
                var t = TorsoRings(0.66f, 0.001f, 0.007f);
                b.Tex(WearTex.Plaid, WearTone.Deep, 1.1f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main);
                LowerSleeves(b, WearTone.Main, 0.8f);
                Cuffs(b, WearTone.Main, 0.77f, 0.83f, 0.085f);
                ShirtCollar(b, WearTone.Main, t, from: 0f);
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
            I("Fartuch rzeźnika", 0xececec, Apron),
            I("Garnitur", 0x1b2a4a, Suit),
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
            I("Bluza dresowa", 0x1e5bb8, TrackTop),
        };

        static void BikerJacket(KlocekWearBuilder b)
        {
            // Biker jacket over a white tee: off-centre zip with a slider, wide lapels with snaps, epaulettes on the shoulders,
            // a belt through loops with a big buckle, zipped pockets with pulls, a flap coin pocket, zipped cuffs, quilted
            // elbows and back yoke, a back seam and a half belt.
            var t = TorsoRings(0.67f, 0.004f, 0.009f);
            b.Tex(WearTex.Leather, null, 0.9f);
            TorsoShell(b, WearTone.Main, t, 16);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.09f);
            LowerSleeves(b, WearTone.Main, 0.762f, 0.085f);
            Cuffs(b, WearTone.Main, 0.765f, 0.81f, 0.088f);
            ShirtCollar(b, WearTone.Main, t, 0.115f, 1.235f, 0.03f, 0.005f);
            b.Tex(WearTex.Cotton);
            Strip(b, WearTone.White, t, new[] { P2(0f, 1.32f), P2(0f, 1.24f), P2(0f, 1.13f) }, new[] { 0.075f, 0.05f, 0.006f }, 0.003f, 1f, 0.0005f);
            Zip(b, t, new[] { P2(-0.03f, 0.69f), P2(-0.03f, 0.9f), P2(0.04f, 1.1f), P2(0.075f, 1.2f) }, 0.001f, WearTone.Deep);
            Pull(b, t, P2(-0.008f, 0.965f), 0.0075f);
            b.Tex(WearTex.Leather, null, 0.9f);
            for (int s = -1; s <= 1; s += 2)
                Strip(b, WearTone.Main, t, new[] { P2(s * 0.125f, 1.318f), P2(s * 0.118f, 1.24f), P2(s * 0.085f, 1.13f), P2(s * 0.05f, 1.07f) },
                    new[] { 0.034f, 0.038f, 0.028f, 0.008f }, 0.006f, 1f, 0.005f);

            // Zipped pockets: two slanted at the waist, one on the chest; a coin pocket with a flap on the right.
            for (int s = -1; s <= 1; s += 2) Zip(b, t, new[] { P2(s * 0.095f, 0.80f), P2(s * 0.15f, 0.905f) }, 0.001f, WearTone.Deep, 1, 1f, false);
            Zip(b, t, new[] { P2(-0.175f, 1.05f), P2(-0.13f, 1.14f) }, 0.001f, WearTone.Deep, 1, 1f, false);
            b.Tex(WearTex.Leather, null, 0.6f);
            Patch(b, WearTone.Main, t, 0.145f, 0.985f, 0.055f, 0.03f, 0.007f, 0.012f, 0.005f);

            // Belt at the hem with a big buckle, the strap end and two loops.
            Band(b, Body, WearTone.Dark, 20, 0f, 0f, 0.652f, 0.706f, 0.236f, 0.159f, 6f, 0.016f);
            float zb = 0.1585f;
            FlatStrip(b, Body, WearTone.Dark, new[] { TV(-0.113f, 0.679f, zb), TV(-0.058f, 0.679f, zb - 0.0005f) }, new[] { Vector3.forward, Vector3.forward }, new[] { 0.018f }, 0.005f, false, 4);
            for (int s = -1; s <= 1; s += 2) Chip(b, Body, WearTone.Main, TV(s * 0.178f, 0.679f, 0.1538f + 0.003f), 0.013f, 0.058f, 0.006f);
            b.Tex(WearTex.Metal);
            Frame(b, WearTone.Silver, -0.125f, 0.679f, zb - 0.003f, zb + 0.009f, 0.025f, 0.023f, 0.0065f, 8, 6f);
            FlatStrip(b, Body, WearTone.Silver, new[] { TV(-0.137f, 0.679f, zb + 0.002f), TV(-0.113f, 0.679f, zb + 0.002f) }, new[] { Vector3.forward, Vector3.forward }, new[] { 0.002f }, 0.004f, false, 4);

            // Snaps: lapel corners and tips, epaulettes, the coin pocket; pulls on the zipped cuffs.
            for (int s = -1; s <= 1; s += 2)
            {
                Button(b, WearTone.Silver, t, s * 0.142f, 1.255f, 0.0065f, 0.0185f);
                Button(b, WearTone.Silver, t, s * 0.072f, 1.115f, 0.008f, 0.0185f);
            }
            Button(b, WearTone.Silver, t, 0.145f, 0.985f, 0.0065f, 0.0095f);
            b.Tube(LowerArm, WearTone.Silver, 6, new[] { 0.003f }, new[] { TV(ArmX + 0.03f, 0.79f, 0.087f), TV(ArmX + 0.03f, 0.88f, 0.086f) }, true, 1, 1.6f, 4f, Vector3.right);
            Chip(b, LowerArm, WearTone.Silver, TV(ArmX + 0.03f, 0.868f, 0.0925f), 0.007f, 0.016f, 0.003f, true);

            // Epaulettes over the sleeve caps (on the arm, clear of the head) with a snap at the inner end.
            var cap = new List<TRing> { AR(1.27f, 0.091f), AR(1.322f, 0.09f * 0.9f, 3.4f), AR(1.342f, 0.054f, 2.8f), AR(1.35f, 0f) };
            var ep = new List<Vector3>();
            var en = new List<Vector3>();
            foreach (float x in new[] { 0.212f, 0.245f, 0.275f, 0.305f, 0.335f })
            {
                Vector3 P(float px) => Surf(cap, TV(px, 1.28f, 0f), Vector3.up);
                Vector3 n = Vector3.Cross(Vector3.forward, P(x + 0.006f) - P(x - 0.006f)).normalized;
                ep.Add(P(x) + n * 0.0015f);
                en.Add(n);
            }
            b.Tex(WearTex.Leather, null, 0.6f);
            FlatStrip(b, UpperArm, WearTone.Main, ep, en, new[] { 0.017f }, 0.0055f, true, 4);
            b.Tex(WearTex.Metal);
            Vector3 sn = ep[1] + en[1] * 0.0055f;
            b.Ball(UpperArm, WearTone.Silver, sn.x, sn.y, sn.z, 0.0065f, 0.003f, 0.0065f, 8, 3, 2f, true);

            // Quilted elbows and back yoke; back seam and a half belt with snaps.
            b.Tex(WearTex.Quilt, null, 0.35f);
            b.Ball(LowerArm, WearTone.Main, ArmX, 0.972f, -0.082f, 0.052f, 0.056f, 0.0135f, 8, 3, 3f, true);
            var yoke = new List<TRing>();
            foreach (float y in new[] { 1.19f, 1.24f, 1.285f })
                yoke.Add(TR(y, Surf(t, TV(0f, y, 0f), Vector3.right).x + 0.004f, -Fz(t, 0f, y, -1f) + 0.004f));
            b.Shell(Body, WearTone.Main, 12, 205f, 335f, 0.009f, yoke);
            b.Tex(WearTex.Leather, null, 0.6f);
            StripS(b, WearTone.Deep, t, new[] { P2(0f, 0.83f), P2(0f, 1.186f) }, new[] { 0.0025f }, 0.002f, -1f, 0.0005f);
            Patch(b, WearTone.Main, t, 0f, 0.80f, 0.20f, 0.032f, 0.006f, 0.012f, 0.004f, -1f);
            b.Tex(WearTex.Metal);
            for (int s = -1; s <= 1; s += 2) Button(b, WearTone.Silver, t, s * 0.085f, 0.80f, 0.0065f, 0.0095f, -1f);
        }
    }
}
