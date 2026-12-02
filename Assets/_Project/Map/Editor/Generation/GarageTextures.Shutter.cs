using UnityEngine;
using Random = System.Random;

namespace HideAndSeek.Map.Editor
{
    internal static partial class GarageTextures
    {
        /// <summary>
        /// 512px = 2 m. Old painted roller shutter steel (the slats themselves are geometry, see
        /// ParkingGarageBuilder.DockShutters): grey-blue paint gone chalky, rust blooms where it chipped, rust and grime
        /// runs down from them, scratches and scuffs; the normal map carries the chips and small dents.
        /// </summary>
        private static void Shutter()
        {
            const int n = 512;
            var nz = new TileNoise(1111);
            var rng = new Random(1111);
            var px = new Color[n * n];
            var h = new float[n * n];
            var paint = new Color(0.33f, 0.35f, 0.37f);
            var rust = new Color(0.34f, 0.19f, 0.1f);
            var rustDark = new Color(0.18f, 0.1f, 0.06f);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                int i = y * n + x;
                // chalky, uneven paint with horizontal roller marks
                float tone = 1f + (nz.Fbm(u, v, 3, 4) - 0.5f) * 0.22f + (nz.Fbm(u, v, 2, 48, 2) - 0.5f) * 0.08f
                             + (nz.Hash01(x, y) - 0.5f) * 0.04f;
                var c = paint * tone;
                // grime settles in vertical bands
                float grime = nz.Fbm(u, v, 24, 2, 3);
                c = Color.Lerp(c, new Color(0.17f, 0.16f, 0.14f), Smooth(0.4f, 0.8f, grime) * 0.6f);
                // chipped paint: rust underneath, raised paint edge around each chip
                float chip = nz.Fbm(u + 0.31f, v + 0.77f, 24, 4);
                float ch = Smooth(0.7f, 0.73f, chip);
                var r = Color.Lerp(rust, rustDark, nz.Fbm(u, v, 40, 2));
                c = Color.Lerp(c, r, ch);
                h[i] = 0.6f - ch * 0.6f + Mathf.Clamp01(1f - Mathf.Abs(chip - 0.7f) * 40f) * 0.25f + nz.Fbm(u, v, 8, 3) * 0.3f;
                c.a = 1f;
                px[i] = c;
            }
            // rust runs below chips and from the top of the tile (the slat joints hold water)
            for (int k = 0; k < 70; k++)
            {
                int x0 = rng.Next(n), y0 = rng.Next(n);
                int len = rng.Next(30, 220);
                float w = 1f + (float)rng.NextDouble() * 2.5f;
                float strength = 0.3f + (float)rng.NextDouble() * 0.45f;
                float drift = 0f;
                for (int s = 0; s < len; s++)
                {
                    drift += ((float)rng.NextDouble() - 0.5f) * 0.3f;
                    float f = strength * Mathf.Pow(1f - s / (float)len, 1.5f);
                    for (int dx = -3; dx <= 3; dx++)
                    {
                        float fall = Mathf.Clamp01(1f - Mathf.Abs(dx - drift) / w);
                        if (fall <= 0f) continue;
                        int i = Wrap(y0 - s, n) * n + Wrap(x0 + dx + Mathf.RoundToInt(drift), n);
                        px[i] = Color.Lerp(px[i], new Color(0.3f, 0.17f, 0.09f, 1f), f * fall);
                    }
                }
            }
            // scratches and scuffs (mostly horizontal: things dragged along the closed shutter)
            for (int k = 0; k < 35; k++)
            {
                float x0 = rng.Next(n), y0 = rng.Next(n);
                float ang = ((float)rng.NextDouble() - 0.5f) * (k % 5 == 0 ? 2.4f : 0.5f);
                int len = rng.Next(12, 90);
                bool deep = rng.NextDouble() < 0.35;
                for (int s = 0; s < len; s++)
                {
                    int i = Wrap(Mathf.RoundToInt(y0 + Mathf.Sin(ang) * s), n) * n + Wrap(Mathf.RoundToInt(x0 + Mathf.Cos(ang) * s), n);
                    px[i] = Color.Lerp(px[i], deep ? new Color(0.25f, 0.15f, 0.09f, 1f) : new Color(0.45f, 0.46f, 0.47f, 1f), 0.4f);
                    h[i] -= 0.25f;
                }
            }
            Save("Shutter", n, n, px, Kind.Albedo);
            Save("Shutter_N", n, n, NormalFromHeight(h, n, n, 3f), Kind.Normal);
        }
    }
}
