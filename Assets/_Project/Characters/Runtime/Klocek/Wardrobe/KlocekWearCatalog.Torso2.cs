using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The second batch of wearables (items 9..13 of every slot), appended after the first eight so saved looks
    /// keep their item ids. Torso items 9..13 here use the pieces of .TorsoParts.cs / .TorsoParts2.cs.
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

        // ------------------------------------------------------------------ torso

        static Item[] MoreTorsoItems() => new[]
        {
            I("Koszulka piłkarska", 0x1e5bb8, b =>
            {
                // Football shirt: airy mesh, white V-neck and sleeve hems, side panels, a crest, the number 10 on front and back.
                var t = TorsoRings(0.665f, 0.001f, 0.004f);
                b.Tex(WearTex.Mesh, null, 0.55f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 1.075f, 0.089f, 0.004f);
                b.Tex(WearTex.Cotton, null, 0.6f);
                Cuffs(b, WearTone.White, 1.068f, 1.092f, 0.095f, UpperArm);
                RibCollar(b, WearTone.White, 0.132f, 0.118f);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.White, t, new[] { new Vector2(s * 0.128f, 1.335f), new Vector2(s * 0.06f, 1.26f), new Vector2(s * 0.004f, 1.2f) }, new[] { 0.011f }, 0.0025f, 1f, 0.001f);
                SideStrip(b, WearTone.White, t, 0.68f, 1.22f, 0.03f, 0.002f);
                Number(b, WearTone.White, t, "10", 0f, 1.0f, 0.24f, -1f);
                Number(b, WearTone.White, t, "10", 0.1f, 1.13f, 0.07f, 1f);
                b.Tex(WearTex.Plastic);
                Patch(b, WearTone.Gold, t, -0.1f, 1.135f, 0.05f, 0.06f, 0.004f, 0.012f, 0.012f);
                Patch(b, WearTone.Navy, t, -0.1f, 1.137f, 0.032f, 0.04f, 0.007f, 0.012f, 0.008f);
                b.Tex(WearTex.Cotton, null, 0.6f);
                BandOn(b, WearTone.Dark, t, 0.664f, 0.684f, 0.002f, 24);
            }),
            I("Płaszcz", 0x8a6a45, b =>
            {
                // Trench coat: double-breasted, wide collar and lapels, belt with a buckle, storm flap, cuff straps,
                // skirt that swings with the legs.
                var t = TorsoRings(0.66f, 0.008f, 0.012f, 0.004f);
                b.Tex(WearTex.Canvas, null, 1.4f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 0.995f, 0.091f);
                LowerSleeves(b, WearTone.Main, 0.762f, 0.087f, 0.004f);
                CoatSkirt(b, WearTone.Main, 0.6f, 0.41f, 0.004f);
                ShirtCollar(b, WearTone.Main, t, 0.125f, 1.2f, 0.034f, 0.004f);
                for (int s = -1; s <= 1; s += 2)
                    Strip(b, WearTone.Main, t, new[] { new Vector2(s * 0.14f, 1.31f), new Vector2(s * 0.125f, 1.2f), new Vector2(s * 0.08f, 1.08f) }, new[] { 0.03f, 0.036f, 0.008f }, 0.004f, 1f, 0.004f);
                Patch(b, WearTone.Main, t, 0.1f, 1.2f, 0.08f, 0.1f, 0.006f, 0.012f, 0.006f);
                Cuffs(b, WearTone.Main, 0.81f, 0.835f, 0.095f);
                b.Tex(WearTex.Leather);
                BandOn(b, WearTone.Dark, t, 0.85f, 0.885f, 0.004f, 24);
                b.Box(Body, -0.07f, 0.84f, Fz(t, -0.07f, 0.84f) + 0.008f, 0.03f, 0.08f, 0.008f, 0.004f, WearTone.Dark);
                b.Tex(WearTex.Metal);
                b.Box(Body, -0.045f, 0.8675f, Fz(t, -0.045f, 0.8675f) + 0.012f, 0.05f, 0.05f, 0.01f, 0.006f, WearTone.Gold);
                b.Tex(WearTex.Plastic);
                foreach (float y in new[] { 0.96f, 1.06f })
                    for (int s = -1; s <= 1; s += 2) Button(b, WearTone.Deep, t, s * 0.065f, y, 0.011f, 0.007f);
            }),
            I("Koszula hawajska", 0x29b6f6, b =>
            {
                // Hawaiian shirt: big flowers, short wide sleeves with turn-ups, open camp collar over a bare V, buttons, pocket.
                var t = TorsoRings(0.645f, 0.004f, 0.002f);
                b.Tex(WearTex.Flowers, WearTone.Accent, 1.1f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main, 1.06f, 0.093f, 0.01f);
                Cuffs(b, WearTone.Main, 1.055f, 1.085f, 0.106f, UpperArm);
                Patch(b, WearTone.Main, t, -0.1f, 1.1f, 0.085f, 0.09f, 0.005f, 0.012f, 0.004f);
                b.Tex(WearTex.Plain);
                Strip(b, WearTone.Skin, t, new[] { new Vector2(0f, 1.338f), new Vector2(0f, 1.26f), new Vector2(0f, 1.19f) }, new[] { 0.06f, 0.035f, 0.004f }, 0.0015f, 1f, 0.0005f);
                b.Tex(WearTex.Flowers, WearTone.Accent, 1.1f);
                ShirtCollar(b, WearTone.Main, t, 0.1f, 1.2f, 0.028f, 0.0035f, 0.004f);
                b.Tex(WearTex.Plastic);
                for (int i = 0; i < 4; i++) Button(b, WearTone.Cream, t, 0f, 0.73f + i * 0.12f, 0.009f, 0.006f);
            }),
            I("Koszulka w paski", 0x1b2a4a, b =>
            {
                // Breton top: knitted stripes all round, wide boat neck, three-quarter sleeves.
                var t = TorsoRings(0.665f, 0.001f, 0.006f);
                b.Tex(WearTex.StripesH, WearTone.White, 0.42f);
                TorsoShell(b, WearTone.Main, t);
                UpperSleeves(b, WearTone.Main);
                LowerSleeves(b, WearTone.Main, 0.762f, 0.082f);
                b.Tex(WearTex.Knit, null, 0.5f);
                RibCollar(b, WearTone.White, 0.15f, 0.128f, 1.343f);
                Cuffs(b, WearTone.Main, 0.758f, 0.782f, 0.086f);
                BandOn(b, WearTone.Main, t, 0.662f, 0.682f, 0.002f, 24);
            }),
            I("Kurtka puchowa", 0xc0392b, b =>
            {
                // Puffer jacket: quilted shiny shell and sleeves, puffy stand collar, zip, elastic cuffs.
                var t = PuffyTorsoRings(0.655f, 0.01f, 5, 0.026f);
                b.Tex(WearTex.Plastic);
                b.Loft(Body, WearTone.Main, 20, t);
                var up = new List<KlocekMeshBuilder.Ring> { AR(1.009f, 0.066f), AR(0.995f, 0.09f) };
                PuffRings(up, 0.995f, 1.28f, 3, 0.09f, 0.018f);
                up.Add(AR(1.33f, 0.088f, 3.4f));
                up.Add(AR(1.355f, 0.055f, 2.8f));
                up.Add(AR(1.362f, 0f));
                b.Loft(UpperArm, WearTone.Main, 10, up, true);
                var low = new List<KlocekMeshBuilder.Ring> { AR(0.815f, 0.062f), AR(0.8f, 0.088f) };
                PuffRings(low, 0.8f, 1.0f, 2, 0.086f, 0.018f);
                low.Add(AR(1.045f, 0.074f, 4f));
                low.Add(AR(1.075f, 0.042f, 3.5f));
                low.Add(AR(1.088f, 0f));
                b.Loft(LowerArm, WearTone.Main, 10, low, true);
                Band(b, Body, WearTone.Main, 16, 0f, 0.006f, 1.3f, 1.346f, 0.168f, 0.15f, 3.4f, 0.03f, false, 0.01f);
                b.Tex(WearTex.Rubber);
                Cuffs(b, WearTone.Dark, 0.77f, 0.805f, 0.084f);
                // Storm placket over the zip: a straight bar from the seams out past the puffs, the zip on its face.
                float zLo = 1f, zHi = 0f;
                for (int i = 0; i <= 40; i++)
                {
                    float z = Fz(t, 0f, Mathf.Lerp(0.66f, 1.29f, i / 40f));
                    zLo = Mathf.Min(zLo, z);
                    zHi = Mathf.Max(zHi, z);
                }
                var fw = new[] { Vector3.forward, Vector3.forward };
                FlatStrip(b, Body, WearTone.Main, new[] { TV(0f, 0.662f, zLo - 0.004f), TV(0f, 1.29f, zLo - 0.004f) }, fw, new[] { 0.018f }, zHi - zLo + 0.009f);
                b.Tex(WearTex.Metal);
                FlatStrip(b, Body, WearTone.Silver, new[] { TV(0f, 0.67f, zHi + 0.004f), TV(0f, 1.28f, zHi + 0.004f) }, fw, new[] { 0.005f }, 0.004f);
            }),
        };
    }
}
