using System.Collections.Generic;
using UnityEngine;
using M = HideAndSeek.Game.Editor.LobbySeatMeshes;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Food on the lounge table (2026-12-02 rebuild, used by LobbyTableSnacks.cs): an open kraft pizza box (walls,
    /// lid standing open with a greasy inside) with a half-eaten pizza made of real wedges (dough, lumpy blistered
    /// cheese, puffy crust, cupped pepperoni) and a left crust, a slice on a crumpled napkin, and a pillow-shaped chips
    /// bag (puffy foil, crimped seals, an open mouth) with curled chips spilled out of it.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const float PizzaR = 0.185f, WedgeHalf = 22.5f;

        private static Material KraftMat() => Mat("LobbyKraft", Color.white, SmoothTex("lobby3_kraft", 256, 256, (x, y) =>
        {
            float f = 0.9f + Hash01(x * 7 + y * 1301) * 0.06f + Mathf.PerlinNoise(x / 9f, y / 40f) * 0.08f;
            return new Color(0.74f * f, 0.58f * f, 0.38f * f);
        }), 0.06f, Vector2.one);

        /// <summary>Open pizza box at <paramref name="pos"/> (local to <paramref name="t"/>), hinge at its +Z side.</summary>
        private static void OpenPizzaBox(Transform t, Vector3 pos, float yaw, Texture2D lidPrint)
        {
            var box = new GameObject("PizzaBox").transform;
            box.SetParent(t, false);
            box.localPosition = pos + new Vector3(0f, 0.002f, 0f); // not coplanar with the table top (ZFightCheck would nudge it)
            box.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var kraft = KraftMat();
            const float S = 0.42f, Hh = 0.042f, th = 0.004f;
            var tray = new ProcMesh();
            foreach (var (c, sz) in new[] { (new Vector3(0f, Hh * 0.5f, S * 0.5f), new Vector3(S, Hh, th)), (new Vector3(0f, Hh * 0.5f, -S * 0.5f), new Vector3(S, Hh, th)),
                                          (new Vector3(S * 0.5f, Hh * 0.5f, 0f), new Vector3(th, Hh, S)), (new Vector3(-S * 0.5f, Hh * 0.5f, 0f), new Vector3(th, Hh, S)) })
                tray.At(c).RoundBox(sz, 0.0015f, 2);
            // folded front flap: a double wall
            tray.At(new Vector3(0f, Hh * 0.5f, -S * 0.5f + th * 1.6f)).RoundBox(new Vector3(S - th * 4f, Hh - 0.004f, th), 0.0015f, 2);
            GMeshObj("Tray", box, tray, "FoodPizzaTray", kraft, Vector3.zero);
            // grease-stained bottom inside
            var stain = Mat("LobbyPizzaGrease", Color.white, SmoothTex("lobby3_pizza_grease2", 256, 256, (x, y) =>
            {
                float f = 0.9f + Hash01(x * 7 + y * 1301) * 0.06f;
                var c = new Color(0.74f * f, 0.58f * f, 0.38f * f);
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(128f, 128f)) / 128f;
                float g = Mathf.PerlinNoise(x / 30f, y / 30f) * (1.15f - d * 0.6f);
                if (d < 0.92f && g > 0.58f) c *= Mathf.Lerp(1f, 0.7f, Mathf.Clamp01((g - 0.58f) * 5f)); // a few soaked spots
                c.a = 1f;
                return c;
            }), 0.3f, Vector2.one);
            var trayStain = Mat("LobbyPizzaGreaseTray", Color.white, (Texture2D)stain.mainTexture, 0.3f, new Vector2(1f / S, 1f / S)); // metre UVs centred on the box
            trayStain.mainTextureOffset = new Vector2(0.5f, 0.5f);
            GMeshObj("Bottom", box, new ProcMesh().At(new Vector3(0f, th * 0.5f, 0f)).RoundBox(new Vector3(S, th, S), 0.0015f, 2), "FoodPizzaTrayBottom", trayStain, Vector3.zero);
            // lid standing open (hinge on the +Z wall), print outside, grease inside
            var lid = new GameObject("LidHinge").transform;
            lid.SetParent(box, false);
            lid.localPosition = new Vector3(0f, Hh, S * 0.5f);
            lid.localRotation = Quaternion.Euler(104f, 0f, 0f);
            var lm = new ProcMesh();
            lm.At(new Vector3(0f, th * 0.5f, -S * 0.5f)).RoundBox(new Vector3(S + 0.006f, th, S + 0.004f), 0.0015f, 2);
            lm.At(new Vector3(0f, -0.014f, -S - 0.001f)).RoundBox(new Vector3(S + 0.006f, 0.03f, th), 0.0015f, 2); // front lip
            foreach (float sx in new[] { -1f, 1f }) lm.At(new Vector3(sx * (S * 0.5f + 0.001f), -0.012f, -S * 0.5f)).RoundBox(new Vector3(th, 0.026f, S - 0.02f), 0.0015f, 2); // side flaps
            GMeshObj("Lid", lid, lm, "FoodPizzaLid", kraft, Vector3.zero);
            var pr = QuadAt("PizzaPrint", lid, Vector3.zero, Quaternion.identity, new Vector2(S - 0.012f, S - 0.012f), Mat("LobbyPizzaPrint2", Color.white, lidPrint, 0.05f, Vector2.one)).transform;
            pr.localPosition = new Vector3(0f, th + 0.0018f, -S * 0.5f);
            pr.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var inner = QuadAt("LidInside", lid, Vector3.zero, Quaternion.identity, new Vector2(S - 0.012f, S - 0.012f), stain).transform;
            inner.localPosition = new Vector3(0f, -0.0018f, -S * 0.5f);
            inner.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var bc = box.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.025f, 0f);
            bc.size = new Vector3(S, 0.05f, S);

            // the pizza: 8 wedges, 3 eaten (one of them lies on the napkin), a crust left in the gap
            var pizza = new GameObject("Pizza").transform;
            pizza.SetParent(box, false);
            pizza.localPosition = new Vector3(0f, th + 0.0025f, -0.005f);
            pizza.localRotation = Quaternion.Euler(0f, 17f, 0f);
            var parts = new[] { new ProcMesh(), new ProcMesh(), new ProcMesh(), new ProcMesh() };
            for (int i = 0; i < 8; i++)
            {
                if (i == 2 || i == 3 || i == 5) continue;
                PizzaWedge(parts, Quaternion.Euler(0f, i * 45f, 0f) * Vector3.zero, Quaternion.Euler(0f, i * 45f, 0f), i);
            }
            // leftover crust in the gap
            parts[2].At(new Vector3(0f, 0.008f, 0f), Quaternion.Euler(0f, -3f * 45f + 4f, 0f), new Vector3(1f, 0.85f, 1f)).Torus(PizzaR - 0.02f, 0.0115f, 10, 8, -18f, 14f);
            PizzaParts(pizza, parts, "FoodPizza");
        }

        /// <summary>Adds one wedge (tip at the origin of `at`, centred on +X) to the dough / cheese / crust / pepperoni meshes.</summary>
        private static void PizzaWedge(ProcMesh[] parts, Vector3 pos, Quaternion rot, int seed)
        {
            const float R = PizzaR, a = WedgeHalf - 0.6f;
            var dough = parts[0];
            dough.At(pos, rot).Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(R, 0f), new Vector2(R, 0.006f), new Vector2(0.001f, 0.006f) }, 8, 30f, -a, a);
            foreach (float s in new[] { -a, a })
                dough.At(pos, rot * Quaternion.Euler(0f, -s, 0f)).Box(new Vector3(R * 0.5f, 0.0045f, 0f), new Vector3(R, 0.009f, 0.001f));
            // cheese: lumpy cap over the dough, thinner towards the crust
            parts[1].At(pos, rot).Lathe(new[] { new Vector2(0.002f, 0.004f), new Vector2(R - 0.02f, 0.004f), new Vector2(R - 0.024f, 0.0095f), new Vector2(R * 0.55f, 0.0108f), new Vector2(0.002f, 0.0105f) }, 8, 70f, -a + 0.6f, a - 0.6f);
            for (int k = 0; k < 4; k++) // melted lumps
            {
                float r = 0.04f + Hash01(seed * 31 + k * 7) * 0.1f, ang = (Hash01(seed * 17 + k * 3) - 0.5f) * 30f;
                parts[1].At(pos + rot * new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * r, 0.0098f, Mathf.Sin(ang * Mathf.Deg2Rad) * r), rot, new Vector3(1.6f, 0.35f, 1.1f))
                    .Lathe(new[] { new Vector2(0f, -0.004f), new Vector2(0.008f, -0.002f), new Vector2(0.007f, 0.002f), new Vector2(0f, 0.004f) }, 10, 70f);
            }
            // crust: a puffy rim (torus arc)
            parts[2].At(pos + new Vector3(0f, 0.008f, 0f), rot, new Vector3(1f, 0.85f, 1f)).Torus(R - 0.012f, 0.0125f, 8, 8, -a, a);
            // two cupped pepperoni slices
            foreach (var (r, ang) in new[] { (0.06f + Hash01(seed) * 0.03f, -8f + Hash01(seed * 5) * 6f), (0.12f + Hash01(seed * 3) * 0.02f, 4f + Hash01(seed * 9) * 8f) })
                parts[3].At(pos + rot * new Vector3(Mathf.Cos(ang * Mathf.Deg2Rad) * r, 0.0135f, Mathf.Sin(ang * Mathf.Deg2Rad) * r), rot)
                    .Lathe(new[] { new Vector2(0f, 0.0004f), new Vector2(0.012f, 0.0006f), new Vector2(0.0175f, 0.0024f), new Vector2(0.0185f, 0.0036f), new Vector2(0.016f, 0.004f), new Vector2(0.008f, 0.0022f), new Vector2(0f, 0.0018f) }, 16, 50f);
        }

        private static void PizzaParts(Transform parent, ProcMesh[] parts, string key)
        {
            var dough = Mat("LobbyPizzaDough", new Color(0.86f, 0.68f, 0.4f), null, 0.15f, Vector2.one);
            var cheese = Mat("LobbyPizzaCheese2", Color.white, SmoothTex("lobby3_cheese2", 128, 128, (x, y) =>
            {
                float n = Mathf.PerlinNoise(x / 9f, y / 9f), b = Mathf.PerlinNoise(x / 5f + 40f, y / 5f);
                var c = Color.Lerp(new Color(0.97f, 0.76f, 0.32f), new Color(0.93f, 0.56f, 0.16f), n); // orange grease pools
                if (b > 0.72f) c = Color.Lerp(c, new Color(0.62f, 0.36f, 0.12f), (b - 0.72f) * 3f); // browned blisters
                if (Hash01(x * 613 + y * 1129) > 0.985f) c = new Color(0.2f, 0.32f, 0.12f); // oregano
                c.a = 1f;
                return c;
            }), 0.55f, new Vector2(12f, 12f));
            var crust = Mat("LobbyPizzaCrust2", Color.white, SmoothTex("lobby3_crust", 64, 64, (x, y) =>
            {
                float n = Mathf.PerlinNoise(x / 6f, y / 6f);
                var c = Color.Lerp(new Color(0.85f, 0.58f, 0.28f), new Color(0.5f, 0.28f, 0.1f), n * n);
                c.a = 1f;
                return c;
            }), 0.2f, new Vector2(20f, 20f));
            var pep = Mat("LobbyPizzaPepperoni", new Color(0.62f, 0.12f, 0.08f), null, 0.55f, Vector2.one);
            var mats = new[] { dough, cheese, crust, pep };
            string[] names = { "Dough", "Cheese", "Crust", "Pepperoni" };
            for (int i = 0; i < 4; i++) GMeshObj(names[i], parent, parts[i], key + names[i], mats[i], Vector3.zero);
        }

        /// <summary>A slice lying on a crumpled paper napkin.</summary>
        private static void SliceOnNapkin(Transform t, Vector3 pos, float yaw)
        {
            var n = new GameObject("Napkin").transform;
            n.SetParent(t, false);
            n.localPosition = pos;
            n.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var napkin = M.Param(24, 24, (u, v) =>
            {
                float x = (u - 0.5f) * 0.3f, z = (v - 0.5f) * 0.3f;
                float y = 0.0015f + Mathf.Max(0f, Mathf.PerlinNoise(u * 4f + 3f, v * 4f) - 0.45f) * 0.018f + Mathf.Abs(Mathf.Sin(u * 9f)) * 0.0012f;
                return new Vector3(x, y, z);
            });
            MeshObj("Paper", n, SaveMesh(napkin, "FoodNapkin"), Mat("LobbyNapkin", new Color(0.94f, 0.93f, 0.9f), null, 0.05f, Vector2.one), Vector3.zero, null, false);
            var slice = new GameObject("PizzaSlice").transform;
            slice.SetParent(n, false);
            slice.localPosition = new Vector3(-0.09f, 0.008f, 0.005f);
            slice.localRotation = Quaternion.Euler(0f, 0f, 2.5f);
            var parts = new[] { new ProcMesh(), new ProcMesh(), new ProcMesh(), new ProcMesh() };
            PizzaWedge(parts, Vector3.zero, Quaternion.identity, 11);
            PizzaParts(slice, parts, "FoodSlice");
        }

        /// <summary>Chips bag: a puffy foil pillow lying on the table, crimped seal at the back, open mouth at the front (+Z).</summary>
        private static void ChipsBag(Transform t, Vector3 pos, float yaw, Material foil, Material seal)
        {
            var bag = new GameObject("ChipsBag").transform;
            bag.SetParent(t, false);
            bag.localPosition = pos;
            bag.localRotation = Quaternion.Euler(0f, yaw, 0f);
            const float W = 0.2f, L = 0.28f, Hb = 0.075f;
            // top / bottom halves over (u across, v along); v = 0 sealed back (crimped), v = 1 open mouth
            Vector3 Pt(float u, float v, bool top)
            {
                u = Mathf.Clamp01(u); v = Mathf.Clamp01(v); // Param samples just outside 0..1 for its normals (Pow of < 0 = NaN)
                float across = Mathf.Max(0f, Mathf.Sin(u * Mathf.PI));
                float seal = Mathf.Clamp01(v / 0.09f);
                float along = Mathf.Sin(Mathf.Lerp(0.18f, 1f, v) * Mathf.PI * 0.5f) * Mathf.SmoothStep(0f, 1f, seal);
                float crimp = v < 0.08f ? Mathf.Abs(Mathf.Sin(u * 60f)) * 0.0015f : 0f;
                float wrinkle = Mathf.PerlinNoise(u * 6f, v * 6f + (top ? 0f : 9f)) * 0.006f;
                float h = top ? Hb * Mathf.Pow(across, 0.55f) * along * (v > 0.85f ? 1f - (v - 0.85f) * 1.2f : 1f) + wrinkle * across + crimp
                              : -0.004f * Mathf.Pow(across, 0.5f) * along;
                float x = (u - 0.5f) * W * (1f + 0.06f * (1f - across) * along); // the bag bulges sideways a little
                return new Vector3(x * (1f - 0.12f * across * along), 0.005f + h, (v - 0.5f) * L);
            }
            var top = M.Param(28, 32, (u, v) => Pt(u, v, true));
            var bottom = M.Param(28, 32, (u, v) => Pt(u, v, false), 1f, 1f, true);
            MeshObj("Bag", bag, SaveMesh(M.Combine(new List<Mesh> { top, bottom }), "FoodChipsBag"), foil, Vector3.zero);
            // dark inside of the open mouth
            var mouth = M.Param(20, 4, (u, v) =>
            {
                Vector3 a = Pt(u, 1f, true), b = Pt(u, 1f, false);
                return Vector3.Lerp(a, b, v) + new Vector3(0f, 0f, -0.012f);
            }, 1f, 1f, false);
            MeshObj("Mouth", bag, SaveMesh(mouth, "FoodChipsMouth"), Mat("LobbyChipsInside", new Color(0.55f, 0.55f, 0.57f), null, 0.6f, Vector2.one, 0.5f), Vector3.zero, null, false);
            // chips: in the mouth and spilled on the table
            var chip = Mat("LobbyChip2", Color.white, SmoothTex("lobby3_chip", 64, 64, (x, y) =>
            {
                float d = y / 63f; // Param UV: v = from the centre out
                var c = Color.Lerp(new Color(0.98f, 0.82f, 0.4f), new Color(0.78f, 0.5f, 0.18f), Mathf.Clamp01((d - 0.6f) * 2.5f));
                if (Hash01(x * 37 + y * 91) > 0.93f) c *= 0.85f; // salt / bubbles
                c.a = 1f;
                return c;
            }), 0.35f, Vector2.one);
            var chips = new[] { SaveMesh(ChipMesh(1), "FoodChip1"), SaveMesh(ChipMesh(2), "FoodChip2"), SaveMesh(ChipMesh(3), "FoodChip3") };
            var rnd = new System.Random(7);
            float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 11; i++)
            {
                bool inMouth = i < 3;
                Vector3 p = inMouth ? new Vector3(Rf(-0.05f, 0.05f), Rf(0.02f, 0.035f), L * 0.5f - Rf(0f, 0.02f))
                                    : new Vector3(Rf(-0.14f, 0.14f), 0.006f, L * 0.5f + Rf(0.03f, 0.2f));
                var rot = Quaternion.Euler(inMouth ? Rf(-50f, 20f) : Rf(-8f, 8f), Rf(0f, 360f), inMouth ? Rf(-30f, 30f) : Rf(-8f, 8f));
                MeshObj("Chip", bag, chips[i % 3], chip, p, rot, false).transform.localScale = Vector3.one * Rf(0.85f, 1.15f);
            }
            _ = seal;
        }

        /// <summary>Curled chip: an irregular disc bent into a saddle, two-sided.</summary>
        private static Mesh ChipMesh(int seed)
        {
            float k1 = 9f + Hash01(seed * 7) * 8f, k2 = 6f + Hash01(seed * 13) * 6f;
            Vector3 F(float u, float v)
            {
                float a = u * Mathf.PI * 2f, rr = v * 0.022f * (0.88f + 0.12f * Mathf.Sin(a * 3f + seed) + 0.05f * Mathf.Sin(a * 7f + seed * 2f));
                float x = Mathf.Cos(a) * rr, z = Mathf.Sin(a) * rr * 0.85f;
                return new Vector3(x, k1 * x * x - k2 * z * z + 0.003f, z);
            }
            var up = M.Param(20, 6, F);
            var down = M.Param(20, 6, (u, v) => F(u, v) - new Vector3(0f, 0.0008f, 0f), 1f, 1f, true);
            return M.Combine(new List<Mesh> { up, down });
        }
    }
}
