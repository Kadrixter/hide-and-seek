using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The glass of the minibus for Hns/Glass (R = streaks / the crack / lens prisms, G = dirt): dusty side windows,
    /// the windscreen with the two wiper fans cleaner and a crack from the passenger corner, the headlamp lenses with
    /// their prism ribs and road film, and the rear window thick with dust where somebody fingered "WASH ME" and a
    /// smiley (the strokes wobble, press harder where the finger lands and push a ridge of dust aside).
    /// </summary>
    internal static partial class VanAtlas
    {
        static Color32[] BakeGlass(int n)
        {
            var finger = FingerWriting();
            var px = new Color32[n * n];
            Parallel.For(0, n, row =>
            {
                float v = (row + 0.5f) / n;
                for (int col = 0; col < n; col++)
                {
                    float u = (col + 0.5f) / n;
                    GlassAt(u, v, finger, out float streak, out float dirt);
                    px[row * n + col] = new Color32((byte)(Mathf.Clamp01(streak) * 255f), (byte)(Mathf.Clamp01(dirt) * 255f), 0, 255);
                }
            });
            return px;
        }

        /// <summary>The rear window's writing as a distance field in car metres (x, y as seen from behind: +x to the right).</summary>
        static VanStrokes.Field FingerWriting()
        {
            var f = new VanStrokes.Field(-0.8f, 1.08f, 0.8f, 1.75f, 0.002f);
            f.Draw(VanStrokes.Layout("WASH ME", new Vector2(-0.63f, 1.36f), 0.17f, 0.8f, 0.22f, 0.024f, 1f, 7));
            // a smiley after it
            Vector2 c = new Vector2(0.5f, 1.45f);
            var ring = new List<Vector2>();
            for (int k = 0; k <= 26; k++)
            {
                float a = (100f + k * 372f / 26f) * Mathf.Deg2Rad;
                ring.Add(c + new Vector2(Mathf.Cos(a) * 0.078f, Mathf.Sin(a) * 0.072f));
            }
            f.Draw(VanStrokes.ByHand(ring, 0.02f, 1f, 41));
            f.Draw(VanStrokes.ByHand(new List<Vector2> { c + new Vector2(-0.028f, 0.018f), c + new Vector2(-0.027f, 0.032f) }, 0.018f, 0.5f, 42));
            f.Draw(VanStrokes.ByHand(new List<Vector2> { c + new Vector2(0.026f, 0.019f), c + new Vector2(0.027f, 0.033f) }, 0.018f, 0.5f, 43));
            var smile = new List<Vector2>();
            for (int k = 0; k <= 8; k++)
            {
                float a = (205f + k * 130f / 8f) * Mathf.Deg2Rad;
                smile.Add(c + new Vector2(Mathf.Cos(a) * 0.045f, Mathf.Sin(a) * 0.038f + 0.004f));
            }
            f.Draw(VanStrokes.ByHand(smile, 0.017f, 1f, 44));
            return f;
        }

        static void GlassAt(float u, float v, VanStrokes.Field finger, out float streak, out float dirt)
        {
            if (v < 0.5f)
            {
                float y = (v < 0.25f ? v : v - 0.25f) / 0.25f * YMax, z = Z0 + u * ZLen;
                dirt = 0.06f + 0.28f * SS(1.5f, 1.12f, y) * Fbm(z, y, 3f, 5, 3) + 0.08f * Fbm(z, y, 12f, 6, 3);
                streak = 0.16f * Fbm(z * 0.3f, y * 6f, 4f, 7, 3) * SS(1.9f, 1.2f, y);
                return;
            }
            if (v < 0.75f) { dirt = 0.3f; streak = 0f; return; }
            float yy = (v - 0.75f) / 0.25f * YMax;
            bool front = u < 0.5f;
            float x = front ? u * 2f * 2f * XHalf - XHalf : (1f - (u - 0.5f) * 2f) * 2f * XHalf - XHalf;
            dirt = 0.1f + 0.22f * Fbm(x, yy, 3f, 8, 3) + 0.08f * Fbm(x, yy, 14f, 9, 2);
            streak = 0.12f * Fbm(x * 5f, yy * 0.4f, 4f, 10, 2);
            if (front)
            {
                if (yy < 1f)
                {
                    HeadlampLens(x, yy, ref streak, ref dirt);
                    return;
                }
                // the two wiper fans are cleaner (but streaky along the arcs)
                foreach (float px in new[] { -0.55f, 0.15f })
                {
                    Vector2 d = new Vector2(x - px, yy - 1.13f);
                    float r = d.magnitude, ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    if (r > 0.12f && r < 0.66f && ang > 8f && ang < 172f)
                    {
                        dirt *= 0.25f;
                        streak += 0.18f * Mathf.Abs(Mathf.Sin(r * 140f)) * Fbm(r * 8f, ang * 0.1f, 2f, 12, 2);
                    }
                }
                streak = Mathf.Max(streak, Crack(x, yy));
                return;
            }
            // rear window: thick dust (heavier towards the bottom), the writing wiped through it
            dirt = Mathf.Max(dirt, 0.44f + 0.18f * Fbm(x, yy, 6f, 13, 2) + 0.12f * SS(1.4f, 1.15f, yy));
            float fd = finger.At(x, yy);
            if (fd < 0.012f)
            {
                float clean = SS(0.0015f, -0.004f, fd);
                float wipe = 0.07f + 0.12f * Fbm(x, yy, 45f, 14, 2);
                dirt = Mathf.Lerp(dirt, wipe, clean);
                streak = Mathf.Max(streak, clean * 0.14f * Fbm(x * 40f, yy * 40f, 1f, 15, 2));
                dirt += 0.12f * SS(-0.001f, 0.003f, fd) * SS(0.012f, 0.004f, fd);          // the dust pushed into a ridge
            }
        }

        /// <summary>Rectangular headlamp lenses: vertical flutes and horizontal prism rows, a film of road dirt, heavier low down.</summary>
        static void HeadlampLens(float x, float y, ref float streak, ref float dirt)
        {
            float lx = Mathf.Abs(x) - VanModel.HeadLampX, ly = y - VanModel.HeadLampY;
            if (Mathf.Abs(lx) > VanModel.HeadLampHalf.x || Mathf.Abs(ly) > VanModel.HeadLampHalf.y) return;
            float flute = Mathf.Pow(Mathf.Abs(Mathf.Sin(lx * Mathf.PI / 0.024f)), 6f);
            float prism = Mathf.Pow(Mathf.Abs(Mathf.Sin(ly * Mathf.PI / 0.034f)), 10f);
            streak = Mathf.Max(streak, 0.16f * flute + 0.2f * prism);
            dirt = 0.12f + 0.18f * Fbm(x, y, 9f, 16, 2) + 0.15f * SS(0.0f, -VanModel.HeadLampHalf.y, ly);
        }

        static float Crack(float x, float y)
        {
            float best = 0f;
            void Seg(Vector2 a, Vector2 b, float w)
            {
                Vector2 p = new Vector2(x, y), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = Vector2.Distance(p, a + ab * t);
                best = Mathf.Max(best, SS(w, 0f, d));
            }
            Vector2[] main = { new(0.86f, 1.17f), new(0.7f, 1.28f), new(0.62f, 1.31f), new(0.43f, 1.45f), new(0.31f, 1.47f), new(0.12f, 1.6f) };
            for (int i = 0; i < main.Length - 1; i++) Seg(main[i], main[i + 1], 0.008f);
            Seg(new(0.62f, 1.31f), new(0.58f, 1.22f), 0.0035f);
            Seg(new(0.43f, 1.45f), new(0.5f, 1.56f), 0.004f);
            // the impact star where it began
            for (int k = 0; k < 6; k++)
            {
                float ang = k * 60f * Mathf.Deg2Rad + 0.3f;
                Seg(new(0.86f, 1.17f), new Vector2(0.86f, 1.17f) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.035f, 0.003f);
            }
            return best;
        }
    }
}
