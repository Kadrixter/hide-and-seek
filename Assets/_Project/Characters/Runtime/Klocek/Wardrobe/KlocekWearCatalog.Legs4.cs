using System;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Trousers 18..21 (the end of the third batch started in .Legs3.cs).</summary>
    public static partial class KlocekWearCatalog
    {
        static Item[] MoreExtraLegItems() => new[]
        {
            I("Szorty koszykarskie", 0x1e5bb8, b =>
            {
                // Long loose mesh basketball shorts: wide legs to the knee, white side panels, piped hems, a wide
                // elastic waist with a drawcord; bare legs and striped crew socks.
                var thigh = new[]
                {
                    S(0.364f, 0.108f, 0.116f, 5f), S(0.368f, 0.121f, 0.128f), S(0.54f, 0.118f, 0.125f), S(0.575f, 0.109f, 0.12f),
                    S(0.62f, 0.1f, 0.11f), S(0.668f, 0.09f, 0.094f, 5f), S(0.677f, 0.074f, 0.079f, 4f),
                };
                b.Tex(WearTex.Mesh, null, 0.8f);
                LgHips(b, WearTone.Main, 0.012f);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                b.Tex(WearTex.Cotton);
                LgBand(b, UpperLeg, WearTone.White, thigh, 0.366f, 0.378f, 0.0025f);
                LgLampas(b, UpperLeg, WearTone.White, thigh, 0.38f, 0.535f, 0.022f, WearTone.Light);
                b.Tex(WearTex.Knit, null, 0.6f);
                LgWaist(b, WearTone.Main, 0.62f, 0.664f, 0.005f, 0.012f);
                b.Tex(WearTex.Cotton);
                float z = HipRz + 0.017f;
                b.Tube(Pelvis, WearTone.White, 4, new[] { 0.003f }, new[] { V(0.012f, 0.64f, z), V(0.02f, 0.62f, z + 0.003f), V(0.024f, 0.595f, z + 0.003f) }, true, 1);
                LgBareLegs(b, 0.4f, 0.22f, WearTone.White, WearTone.Accent);
            }),
            I("Sztruksy", 0x8b5a2b, b =>
            {
                // Corduroy trousers with suede knee patches, patch pockets at the back, turned-up hems and a leather
                // belt with a brass buckle.
                var thigh = LgThighProfile();
                var shin = LgShinProfile(0.072f, 0.109f, 0.113f);
                b.Tex(WearTex.Cord, null, 0.9f);
                LgHips(b, WearTone.Main);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                LgBand(b, LowerLeg, WearTone.Main, shin, 0.074f, 0.11f, 0.0025f);
                b.Tex(WearTex.Leather, null, 0.5f);
                b.Ball(LowerLeg, WearTone.Tan, LgX, 0.288f, ShinRz - 0.0005f, 0.058f, 0.0065f, 0.04f, 16, 3, 2.2f, true, Quaternion.Euler(90f, 0f, 0f));
                LgBelt(b, WearTone.Brown, WearTone.Gold, WearTone.Main, WearTex.Cord);
                b.Tex(WearTex.Cord, null, 0.9f);
                LgFrontPockets(b, WearTone.Dark);
                LgBackPockets(b, WearTone.Main, WearTone.Main, false);
                LgFly(b, WearTone.Dark);
            }),
            I("Spodnie Mikołaja", 0xc62828, b =>
            {
                // Santa's trousers: roomy red felt, thick white fur cuffs, a wide black belt with a big gold buckle.
                var thigh = LgThighProfile(0.1115f, 0.121f);
                var shin = new[]
                {
                    S(0.09f, 0.1f, 0.106f, 5f), S(0.095f, 0.108f, 0.114f), S(0.15f, 0.113f, 0.119f), S(0.30f, 0.1115f, 0.117f), S(0.335f, 0.104f, 0.11f),
                };
                b.Tex(WearTex.Felt);
                LgHips(b, WearTone.Main, 0.003f);
                LgLeg(b, UpperLeg, WearTone.Main, 16, thigh);
                LgLeg(b, LowerLeg, WearTone.Main, 16, shin);
                LgKnee(b, WearTone.Main);
                b.Tex(WearTex.Fur, null, 0.6f);
                LgBand(b, LowerLeg, WearTone.White, shin, 0.072f, 0.14f, 0.011f);
                b.Tex(WearTex.Leather);
                LgWaist(b, WearTone.Black, 0.622f, 0.664f, 0.006f, 0.003f);
                b.Tex(WearTex.Metal);
                b.Box(Pelvis, 0f, 0.643f, HipRz + 0.012f, 0.07f, 0.056f, 0.009f, 0.005f, WearTone.Gold);
                b.Tex(WearTex.Leather);
                b.Box(Pelvis, 0f, 0.643f, HipRz + 0.0155f, 0.042f, 0.03f, 0.006f, 0.002f, WearTone.Black);
            }),
            I("Kilt w kratę", 0xc62828, b =>
            {
                // Tartan kilt: flat aprons at the front, knife pleats round the sides and back, a wide belt with a
                // silver buckle, a fur sporran on a chain, a kilt pin; bare knees and kilt hose with red flashes.
                var skirt = new[]
                {
                    S(0.416f, 0.113f, 0.121f, 5f), S(0.42f, 0.122f, 0.13f, 3.4f), S(0.5f, 0.117f, 0.125f, 3.4f), S(0.5665f, 0.108f, 0.1165f, 4f),
                    S(0.6f, 0.1015f, 0.11f, 5f), S(0.668f, 0.09f, 0.094f, 5f), S(0.677f, 0.074f, 0.079f, 4f),
                };
                Func<Vector3, Vector3> pleats = q =>
                {
                    var s = LgAt(skirt, q.y);
                    float cx = LgCx(s.Rx);
                    float a = Mathf.Atan2(q.z / s.Rz, (q.x - cx) / s.Rx);
                    float front = Mathf.Clamp01((Mathf.Sin(a) - 0.35f) / 0.35f);
                    float t = Mathf.Clamp01((0.56f - q.y) / 0.12f);
                    float off = 0.0065f * t * (1f - front) * (0.5f + 0.5f * Mathf.Cos(a * 10f));
                    var d = new Vector3(q.x - cx, 0f, q.z);
                    return q + (d.sqrMagnitude > 1e-8f ? d.normalized * off : Vector3.zero);
                };
                LgBareLegs(b, 0.48f, 0.3f, WearTone.Cream, WearTone.Main);
                b.Tex(WearTex.Plaid, WearTone.Dark, 0.55f);
                LgHips(b, WearTone.Main);
                var rings = new System.Collections.Generic.List<KlocekMeshBuilder.Ring> { KlocekWearBuilder.Ring(LgCx(skirt[0].Rx), skirt[0].Y - 0.003f, 0f, 0f, 0f) };
                foreach (var s in skirt) rings.Add(KlocekWearBuilder.Ring(LgCx(s.Rx), s.Y, 0f, s.Rx, s.Rz, s.N));
                rings.Add(KlocekWearBuilder.Ring(LgCx(0.09f), 0.677f, 0f, 0.074f, 0.079f, 4f));
                rings.Add(KlocekWearBuilder.Ring(LgCx(0.09f), 0.68f, 0f, 0f, 0f));
                b.Loft(UpperLeg, WearTone.Main, 20, rings, true, false, pleats);
                b.Tex(WearTex.Leather);
                LgWaist(b, WearTone.Black, 0.63f, 0.664f, 0.005f);
                b.Tex(WearTex.Metal);
                b.Box(Pelvis, 0f, 0.647f, HipRz + 0.009f, 0.05f, 0.04f, 0.008f, 0.005f, WearTone.Silver);
                b.Tube(UpperLeg, WearTone.Silver, 6, new[] { 0.0022f }, new[] { V(0.15f, 0.47f, 0.1285f), V(0.15f, 0.52f, 0.1255f) }, false, 2);
                b.Ball(UpperLeg, WearTone.Silver, 0.15f, 0.468f, 0.1305f, 0.006f, 0.006f, 0.004f, 6, 2);
                // Sporran: chain, leather pouch, fur front, two tassels.
                b.Tube(Pelvis, WearTone.Silver, 4, new[] { 0.0015f }, new[] { V(-0.05f, 0.632f, HipRz + 0.004f), V(-0.04f, 0.605f, 0.137f), V(0f, 0.598f, 0.139f), V(0.04f, 0.605f, 0.137f), V(0.05f, 0.632f, HipRz + 0.004f) }, false, 0);
                b.Tex(WearTex.Leather);
                b.Box(Pelvis, 0f, 0.56f, 0.1455f, 0.1f, 0.08f, 0.022f, 0.012f, WearTone.Brown);
                b.Tex(WearTex.Fur, null, 0.4f);
                b.Ball(Pelvis, WearTone.White, 0f, 0.555f, 0.1575f, 0.042f, 0.034f, 0.01f, 10, 4);
                b.Tex(WearTex.Leather);
                foreach (float x in new[] { -0.018f, 0.018f })
                {
                    b.Tube(Pelvis, WearTone.Black, 4, new[] { 0.002f }, new[] { V(x, 0.59f, 0.1625f), V(x, 0.54f, 0.1655f) }, false, 0);
                    b.Ball(Pelvis, WearTone.Black, x, 0.532f, 0.1655f, 0.007f, 0.012f, 0.007f, 6, 3);
                }
                b.Tex(WearTex.Felt);
                b.Pair(LowerLeg, LgX + 0.1095f + 0.002f, 0.262f, 0.025f, 0.004f, 0.05f, 0.016f, 0.0015f, WearTone.Red);
            }),
        };
    }
}
