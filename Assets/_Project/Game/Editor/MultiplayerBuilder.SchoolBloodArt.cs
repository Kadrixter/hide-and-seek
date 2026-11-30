using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the old blood atlas (1024 x 1024, 2 x 2 tiles): 0 a splatter with flung droplets, 1 a drag smear,
    /// 2 a hand print, 3 runs down a wall. Dried, dark red-brown, darker at the edges. Painted once into
    /// <c>SchoolArt/blood.png</c> through <see cref="SchoolTex"/>.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static Rect BloodUv(int i) => new((i % 2) * 0.5f, (i / 2) * 0.5f, 0.5f, 0.5f);

        private static Texture2D SchoolBloodAtlas() => SchoolTex("blood", 1024, (u, v) =>
        {
            int tile = (u < 0.5f ? 0 : 1) + (v < 0.5f ? 0 : 2);
            float x = Mathf.Repeat(u, 0.5f) * 2f, y = Mathf.Repeat(v, 0.5f) * 2f;
            float a = BloodShape(tile, x, y);
            float n = SFbm(u, v, 16, 41, 4);
            // dried: a darker rim where it was thick, a brownish thin film
            var wet = new Color(0.3f, 0.02f, 0.02f);
            var dry = new Color(0.2f, 0.06f, 0.03f);
            var c = Color.Lerp(dry, wet, Mathf.Clamp01(a * 1.4f - 0.2f + (n - 0.5f) * 0.5f));
            c.a = Mathf.Clamp01(a * (0.75f + 0.4f * n));
            return c;
        }, true);

        private static float BloodShape(int tile, float x, float y)
        {
            float H(int i) => Hash01(i * 7919 + tile * 104729);
            float n = SFbm(x * 0.5f + tile * 0.25f, y * 0.5f, 8, 11 + tile, 4);
            switch (tile)
            {
                case 0: // splatter: a blob, smaller blobs and a ring of droplets thrown out
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f)) + (n - 0.5f) * 0.18f;
                    float a = Mathf.Clamp01((0.22f - d) * 12f);
                    for (int i = 0; i < 26; i++)
                    {
                        float ang = H(i) * Mathf.PI * 2f, dist = 0.18f + H(i + 50) * 0.28f, r = 0.008f + H(i + 99) * 0.03f * (1f - dist);
                        var p = new Vector2(0.5f + Mathf.Cos(ang) * dist, 0.5f + Mathf.Sin(ang) * dist);
                        // streak towards the centre (the droplet flew outwards)
                        var q = new Vector2(x, y) - p;
                        var dir = (p - new Vector2(0.5f, 0.5f)).normalized;
                        float along = Vector2.Dot(q, dir), side = Mathf.Abs(Vector2.Dot(q, new Vector2(-dir.y, dir.x)));
                        float e = along > 0f ? q.magnitude : Mathf.Sqrt(side * side + along * along * 0.08f);
                        a = Mathf.Max(a, Mathf.Clamp01((r - e) / 0.006f));
                    }
                    return a;
                }
                case 1: // drag smear: a band from left to right, thinning out, streaky
                {
                    float centre = 0.5f + Mathf.Sin(x * 3f) * 0.06f, width = Mathf.Lerp(0.22f, 0.04f, x) * (0.8f + 0.4f * n);
                    float streak = SNoise(x, y, 3, 60, 12);
                    float a = Mathf.Clamp01((width - Mathf.Abs(y - centre)) * 30f) * Mathf.Clamp01(1.2f - x) * (0.55f + 0.6f * streak);
                    float pool = Mathf.Clamp01((0.17f - Vector2.Distance(new Vector2(x, y), new Vector2(0.15f, 0.5f)) - (n - 0.5f) * 0.1f) * 14f);
                    return Mathf.Max(a, pool);
                }
                case 2: // hand print: palm and five fingers, smudged
                {
                    var p = new Vector2(x, y);
                    float palm = Mathf.Clamp01((0.17f - Vector2.Distance(new Vector2(p.x, p.y * 1.15f), new Vector2(0.5f, 0.38f * 1.15f))) * 18f);
                    float best = palm;
                    for (int f = 0; f < 5; f++)
                    {
                        float ang = (f == 0 ? -55f : -18f + (f - 1) * 12f) * Mathf.Deg2Rad, len = f == 0 ? 0.17f : f == 2 ? 0.27f : 0.23f;
                        var a = new Vector2(0.5f + (f - 2) * 0.065f, 0.48f) + (f == 0 ? new Vector2(-0.08f, -0.1f) : Vector2.zero);
                        var b = a + new Vector2(Mathf.Sin(ang), Mathf.Cos(ang)) * len;
                        var ab = b - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                        best = Mathf.Max(best, Mathf.Clamp01((0.036f - Vector2.Distance(p, a + ab * t)) * 40f));
                    }
                    return best * (0.6f + 0.5f * n) * Mathf.Clamp01(1.3f - y * 0.6f);
                }
                default: // runs down a wall: a smear at the top, drips of different length
                {
                    float a = Mathf.Clamp01((0.12f - Mathf.Abs(y - 0.84f) - (n - 0.5f) * 0.1f) * 18f) * Mathf.Clamp01((0.42f - Mathf.Abs(x - 0.5f)) * 10f);
                    for (int i = 0; i < 9; i++)
                    {
                        float cx = 0.14f + i * 0.09f + (H(i) - 0.5f) * 0.05f, end = 0.78f - H(i + 20) * 0.7f, w = 0.008f + H(i + 40) * 0.012f;
                        if (y > 0.84f || y < end) continue;
                        float wi = w * (y - end < 0.03f ? 1.6f : 1f);
                        a = Mathf.Max(a, Mathf.Clamp01((wi - Mathf.Abs(x - cx)) * 160f));
                    }
                    return a;
                }
            }
        }
    }
}
