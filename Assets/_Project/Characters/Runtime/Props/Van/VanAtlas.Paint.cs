using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The paint of the minibus, texel by texel (colour, height in metres, smoothness): sun-faded red going chalky
    /// up high, a grey primer front passenger door from the scrapyard (no stripe on it), the original orange and
    /// cream vinyl stripe peeling off, grime rising from the sills, mud flicked behind the wheels, dirty water
    /// streaks under the windows, dents with grime in them (the rear corner, the sliding door), hail pocks on the
    /// roof and hood, a keyed scratch, stone chips, bird droppings, peeling clear coat, moss in the gutters; rust
    /// on the sills, arch lips, door bottoms and the tailgate - bubbling the paint at its edge, pitted where it is
    /// bare, eaten through only low on the sills and the tailgate (never on the hood or the front).
    /// </summary>
    internal static partial class VanAtlas
    {
        struct Surf
        {
            public Color C;
            public float H, S;
        }

        static readonly Color PaintRed = new Color(0.36f, 0.08f, 0.065f), FadedRed = new Color(0.48f, 0.25f, 0.22f);
        static readonly Color Primer = new Color(0.3f, 0.305f, 0.3f), RustDark = new Color(0.12f, 0.06f, 0.032f);
        static readonly Color RustOrange = new Color(0.33f, 0.145f, 0.06f), Hole = new Color(0.035f, 0.022f, 0.016f);
        static readonly Color Grime = new Color(0.16f, 0.13f, 0.1f), Mud = new Color(0.24f, 0.19f, 0.13f);
        static readonly Color StripeOrange = new Color(0.62f, 0.36f, 0.12f), StripeCream = new Color(0.66f, 0.62f, 0.52f);

        static Surf PaintAt(float u, float v)
        {
            if (v < 0.5f)
            {
                bool right = v < 0.25f;
                float y = (right ? v : v - 0.25f) / 0.25f * YMax, z = Z0 + u * ZLen;
                return Side(z, y, right);
            }
            if (v < 0.75f) return Top(Z0 + u * ZLen, (v - 0.5f) / 0.25f * 2f * XHalf - XHalf);
            float yy = (v - 0.75f) / 0.25f * YMax;
            bool front = u < 0.5f;
            float x = front ? u * 2f * 2f * XHalf - XHalf : (1f - (u - 0.5f) * 2f) * 2f * XHalf - XHalf;
            return front ? Front(x, yy) : Back(x, yy);
        }

        /// <summary>Faded paint: chalky where the sun hits (higher up), blotchy oxidation. <paramref name="fade"/> 0..1.</summary>
        static Color Faded(Color baseC, float a, float b, float sun, int s, out float fade)
        {
            float blot = Fbm(a, b, 1.6f, s);
            float fine = Fbm(a, b, 22f, s + 7, 3);
            fade = Mathf.Clamp01(sun * 0.75f + (blot - 0.45f) * 0.9f);
            Color c = Color.Lerp(baseC, baseC == Primer ? new Color(0.38f, 0.385f, 0.375f) : FadedRed, fade);
            c *= 0.92f + 0.16f * fine;
            return c;
        }

        static Color RustCol(float a, float b, int s)
        {
            float t = Fbm(a, b, 9f, s, 3), sp = Fbm(a, b, 60f, s + 3, 2);
            Color c = Color.Lerp(RustDark, RustOrange, SS(0.35f, 0.7f, t));
            return c * (0.7f + 0.4f * sp);
        }

        /// <summary>Rust amount r (0..1) on the surface: blisters under the paint at its edge, bare pitted rust, holes past the worst (if allowed).</summary>
        static void Rust(ref Surf o, float r, float a, float b, int s, bool holes)
        {
            if (r <= 0.02f) return;
            Color rust = RustCol(a, b, s);
            float rim = SS(0.05f, 0.22f, r) * (1f - SS(0.25f, 0.4f, r));
            o.C = Color.Lerp(o.C, o.C * 1.08f + new Color(0.02f, 0.015f, 0.01f), rim * 0.4f);
            // paint bubbling up over the rust creeping underneath
            float bl = Spots(a, b, 0.014f, 0.62f, 0.002f, 0.0045f, s + 40) * SS(0.1f, 0.18f, r) * (1f - SS(0.26f, 0.34f, r));
            o.C = Color.Lerp(o.C, Color.Lerp(o.C, rust, 0.5f), bl * 0.6f);
            o.H += bl * 0.00035f;
            float cover = SS(0.22f, 0.42f, r);
            o.C = Color.Lerp(o.C, rust, cover);
            o.S = Mathf.Lerp(o.S, 0.07f, cover);
            o.H -= cover * (0.00015f + 0.00025f * Fbm(a, b, 70f, s + 13, 2));
            if (!holes) return;
            float hole = SS(0.86f, 0.93f, r + (Fbm(a, b, 30f, s + 11, 2) - 0.5f) * 0.25f);
            o.C = Color.Lerp(o.C, Hole, hole);
            o.S = Mathf.Lerp(o.S, 0f, hole);
            o.H -= hole * 0.0015f;
        }

        static float ArchRust(float z, float y)
        {
            float best = 0f;
            foreach (float ax in new[] { VanModel.AxleF, VanModel.AxleR })
            {
                float dz = z - ax, dy = y - VanModel.WheelR;
                float d = Mathf.Sqrt(dz * dz + dy * dy);
                float lip = VanModel.ArchR;
                if (dy < -0.05f) continue;
                best = Mathf.Max(best, SS(lip + 0.09f, lip + 0.005f, d) * SS(lip - 0.02f, lip + 0.01f, d));
            }
            return best;
        }

        /// <summary>Soft dent: depth at the centre, 0 at radius r (1 - q^2)^2; also returns its weight for grime.</summary>
        static float Dent(float a, float b, float ca, float cb, float r, float depth, ref float w)
        {
            float q2 = ((a - ca) * (a - ca) + (b - cb) * (b - cb)) / (r * r);
            if (q2 >= 1f) return 0f;
            float k = (1f - q2) * (1f - q2);
            w = Mathf.Max(w, k);
            return -depth * k;
        }

        static Surf Side(float z, float y, bool right)
        {
            int s = right ? 11 : 57;
            bool primer = right && z < VanModel.ZDoorF - 0.01f && z > VanModel.ZDoorR + 0.01f && y > 0.32f;
            float sun = SS(0.9f, 2.0f, y);
            var o = new Surf { C = Faded(primer ? Primer : PaintRed, z, y, sun * (primer ? 0.4f : 1f), s, out float fade) };
            o.S = primer ? 0.12f : Mathf.Lerp(0.34f, 0.18f, fade);
            if (!primer) Stripe(ref o, z, y, s);

            // dents (the rear corner, the sliding door kicked in, a door ding), grime settles in them
            float dw = 0f;
            if (right)
            {
                o.H += Dent(z, y, -0.55f, 0.62f, 0.17f, 0.006f, ref dw);
                o.H += Dent(z, y, -2.12f, 0.98f, 0.1f, 0.004f, ref dw);
                o.H += Dent(z, y, 2.0f, 0.62f, 0.08f, 0.003f, ref dw);
            }
            else
            {
                o.H += Dent(z, y, -2.32f, 0.72f, 0.22f, 0.009f, ref dw);
                o.H += Dent(z, y, 0.95f, 0.55f, 0.12f, 0.004f, ref dw);
                o.H += Dent(z, y, -0.62f, 0.92f, 0.07f, 0.002f, ref dw);
            }
            if (dw > 0f)
            {
                o.C = Color.Lerp(o.C, Grime, dw * 0.25f * Fbm(z, y, 14f, s + 50, 2));
                // scrape marks across the bigger dents, the paint rubbed to primer
                float scrape = Mathf.Abs(Mathf.Sin((y + z * 0.18f) * 260f)) > 0.93f && Fbm(z, y, 9f, s + 51, 2) > 0.5f ? dw : 0f;
                o.C = Color.Lerp(o.C, Primer * 1.1f, scrape * 0.6f);
                o.H -= scrape * 0.00012f;
            }

            // a keyed scratch down the left side, scuffs on the right
            float key = Mathf.Abs(y - (1.0f + 0.03f * Mathf.Sin(z * 1.7f) + 0.012f * Mathf.Sin(z * 9f)));
            if (!right && z > -1.9f && z < 1.3f && key < 0.0035f)
            {
                o.C = Color.Lerp(o.C, new Color(0.62f, 0.6f, 0.56f), 0.8f * SS(0.0035f, 0.001f, key));
                o.H -= 0.00018f * SS(0.0035f, 0f, key);
                o.S = 0.2f;
            }
            if (right && Fbm(z, y, 3f, 91) > 0.68f && y > 0.6f && y < 1.05f)
                o.C = Color.Lerp(o.C, new Color(0.3f, 0.3f, 0.3f), 0.35f * Fbm(z, y, 40f, 92, 2));

            // dirty rain running down from the window line
            float st = Fbm(z * 30f, 0.5f, 1f, s + 30, 2), len = 0.12f + 0.35f * Fbm(z * 2.5f, 3f, 1f, s + 31, 2);
            if (st > 0.62f && y < 1.11f && y > 1.11f - len)
                o.C = Color.Lerp(o.C, Grime, (st - 0.62f) * 1.8f * SS(1.11f - len, 1.05f, y) * 0.8f);

            // road grime from the sills up, thickest behind the wheels, and mud flicked off the tyres
            float grime = SS(0.95f, 0.3f, y) * 0.55f;
            foreach (float ax in new[] { VanModel.AxleF, VanModel.AxleR })
            {
                float behind = z - (ax - VanModel.ArchR);
                if (behind < 0f && behind > -0.9f)
                {
                    grime += 0.3f * SS(-0.9f, -0.1f, behind) * SS(0.9f, 0.4f, y);
                    float flick = Spots(z, y, 0.022f, 0.62f, 0.002f, 0.007f, s + 60) * SS(-0.9f, -0.15f, behind) * SS(0.85f, 0.45f, y);
                    o.C = Color.Lerp(o.C, Mud, flick * 0.85f);
                    o.H += flick * 0.00025f;
                    o.S = Mathf.Lerp(o.S, 0.1f, flick);
                }
            }
            grime *= 0.6f + 0.6f * Fbm(z, y, 4f, s + 2, 3);
            grime = Mathf.Clamp01(grime);
            o.C = Color.Lerp(o.C, Grime, grime);
            o.S = Mathf.Lerp(o.S, 0.12f, grime);

            // rust: sills, arch lips, the bottoms of the doors, the sliding door rail, the dented rear corner
            float n = Fbm(z, y, 5f, s + 5) - 0.5f, nn = Fbm(z, y, 18f, s + 6, 3) - 0.5f;
            float r = SS(0.53f + n * 0.25f, 0.33f, y) * (0.75f + nn * 0.8f);
            r = Mathf.Max(r, ArchRust(z, y) * (0.7f + n * 1.0f + nn * 0.5f));
            float rail = right ? SS(0.06f, 0.0f, Mathf.Abs(y - 1.08f)) * SS(-0.85f, -1.0f, z) * SS(-2.4f, -2.2f, z) * (0.5f + nn) : 0f;
            r = Mathf.Max(r, rail * 0.45f);
            foreach (float dz in new[] { VanModel.ZDoorR, VanModel.ZSlideR, VanModel.ZSlideF })
                r = Mathf.Max(r, SS(0.05f, 0.0f, Mathf.Abs(z - dz)) * SS(0.75f, 0.35f, y) * (0.6f + nn));
            if (!right) r = Mathf.Max(r, SS(0.3f, 0.0f, Vector2.Distance(new Vector2(z, y), new Vector2(-2.32f, 0.72f))) * (0.7f + n));
            // tears: rust running down from the worst spots
            float tear = Fbm(z * 6f, 0f, 9f, s + 8, 2) * SS(0.55f, 0.75f, Fbm(z, 0f, 1.2f, s + 9, 2));
            if (tear > 0.62f && y < 0.95f && y > 0.4f) r = Mathf.Max(r, (tear - 0.62f) * 2.4f * SS(0.95f, 0.5f, y));
            // holes only low down on the sills, never up on the panels
            Rust(ref o, Mathf.Clamp01(r), z, y, s, y < 0.5f);
            return o;
        }

        /// <summary>The original stripe: orange band and a thin cream line, peeling, sun-bleached, its ends cut on a slant.</summary>
        static void Stripe(ref Surf o, float z, float y, int s)
        {
            float zz = z + (y - 0.85f) * 0.7f;
            if (zz < -2.28f || zz > 2.15f) return;
            bool orange = y > 0.845f && y < 0.882f, cream = y > 0.891f && y < 0.902f;
            if (!orange && !cream) return;
            float peel = Fbm(z, y, 7f, s + 21, 3);
            if (peel > 0.62f)
            {
                // torn off: a pale ghost of glue where it was
                o.C = Color.Lerp(o.C, o.C * 1.18f + new Color(0.03f, 0.03f, 0.02f), SS(0.62f, 0.66f, peel) * 0.6f);
                return;
            }
            Color c = orange ? StripeOrange : StripeCream;
            c = Color.Lerp(c, new Color(0.82f, 0.74f, 0.62f), 0.35f + 0.3f * Fbm(z, y, 2f, s + 22, 2));
            c *= 0.9f + 0.15f * Fbm(z, y, 30f, s + 23, 2);
            // a crisp vinyl edge (bump) and a little lift where it is about to go
            o.C = c;
            o.S = 0.3f;
            o.H += 0.00012f + 0.00015f * SS(0.5f, 0.62f, peel);
        }

        static Surf Top(float z, float x)
        {
            bool hood = z > VanModel.ZCowl - 0.02f;
            var o = new Surf { C = Faded(PaintRed, z, x, 1f, 23, out float fade) };
            o.S = Mathf.Lerp(0.4f, 0.22f, fade);
            // clear coat peeling on the roof: chalky flakes with sharp, slightly raised edges
            float peel = Fbm(z, x, 1.3f, 41);
            if (!hood && peel > 0.6f)
            {
                float k = SS(0.6f, 0.63f, peel);
                o.C = Color.Lerp(o.C, new Color(0.74f, 0.55f, 0.5f), k * 0.7f);
                o.S = Mathf.Lerp(o.S, 0.12f, k);
                o.H -= k * 0.00008f;
            }
            // hail pocks over the roof and the hood
            if (Mathf.Abs(x) < 0.86f)
            {
                float hail = Spots(z, x, 0.09f, 0.62f, 0.01f, 0.022f, 31);
                o.H -= hail * 0.0006f;
            }
            // bird droppings
            float bird = Spots(z, x, 0.11f, 0.985f, 0.012f, 0.03f, 5);
            if (bird > 0f)
            {
                float k = SS(0f, 0.25f, bird + (Fbm(z, x, 80f, 6, 2) - 0.5f) * 0.3f);
                o.C = Color.Lerp(o.C, new Color(0.86f, 0.85f, 0.8f), k);
                o.H += k * 0.0003f;
                o.S = Mathf.Lerp(o.S, 0.3f, k);
            }
            // grime and a green film of moss along the gutters
            float edge = Mathf.Abs(x);
            o.C = Color.Lerp(o.C, Grime, SS(0.86f, 1.0f, edge) * 0.4f * Fbm(z, x, 6f, 43, 3));
            if (!hood) o.C = Color.Lerp(o.C, new Color(0.17f, 0.21f, 0.1f), SS(0.84f, 0.97f, edge) * 0.55f * Fbm(z, x, 9f, 47, 3));
            float r = 0f, nn = Fbm(z, x, 14f, 44, 3) - 0.5f;
            if (hood)
            {
                r = SS(0.1f, 0.0f, VanModel.ZNose - z) * (0.45f + nn * 1.1f);                 // the hood's front lip: surface rust only
                // stone chips: grey primer showing, a speck of rust in the middle
                float chip = Spots(z, x, 0.03f, 0.8f, 0.0015f, 0.004f, 9) * SS(VanModel.ZNose - 0.45f, VanModel.ZNose - 0.05f, z);
                o.C = Color.Lerp(o.C, chip > 0.6f ? RustDark : Primer, SS(0f, 0.1f, chip) * 0.85f);
                o.H -= chip * 0.00018f;
            }
            r = Mathf.Max(r, SS(0.12f, 0.0f, Mathf.Abs(z - VanModel.ZCowl)) * SS(0.55f, 0.9f, Mathf.Abs(x)) * (0.7f + nn)); // windscreen corners
            foreach (float rz in new[] { 0.35f, -1.25f, -2.15f })                                      // roof rack feet
            foreach (float rx in new[] { -0.82f, 0.82f })
                r = Mathf.Max(r, SS(0.08f, 0.0f, Vector2.Distance(new Vector2(z, x), new Vector2(rz, rx))) * (0.8f + nn));
            Rust(ref o, Mathf.Clamp01(Mathf.Min(r, 0.8f)), z, x, 23, false);
            return o;
        }

        static Surf Front(float x, float y)
        {
            var o = new Surf { C = Faded(PaintRed, x, y, 0.4f, 61, out float fade) };
            o.S = Mathf.Lerp(0.4f, 0.24f, fade);
            float g = SS(0.8f, 0.3f, y) * 0.5f;
            o.C = Color.Lerp(o.C, Grime, g);
            o.S = Mathf.Lerp(o.S, 0.12f, g);
            // stone chips all over the nose
            float chip = Spots(x, y, 0.025f, 0.72f, 0.0015f, 0.0045f, 63);
            o.C = Color.Lerp(o.C, chip > 0.6f ? RustDark : Primer, SS(0f, 0.1f, chip) * 0.85f);
            o.H -= chip * 0.00018f;
            float nn = Fbm(x, y, 14f, 62, 3) - 0.5f;
            float r = SS(0.45f, 0.3f, y) * (0.7f + nn);
            r = Mathf.Max(r, SS(0.08f, 0.0f, Mathf.Abs(y - 0.6f)) * SS(0.5f, 0.75f, Mathf.Abs(x)) * (0.7f + nn)); // under the lamps
            Rust(ref o, Mathf.Clamp01(Mathf.Min(r, 0.8f)), x, y, 61, false);
            return o;
        }

        static Surf Back(float x, float y)
        {
            var o = new Surf { C = Faded(PaintRed, x, y, 0.5f, 71, out float fade) };
            o.S = Mathf.Lerp(0.4f, 0.24f, fade);
            float g = SS(1.2f, 0.4f, y) * 0.6f * (0.6f + 0.6f * Fbm(x, y, 5f, 72, 3));
            o.C = Color.Lerp(o.C, Grime, g);
            o.S = Mathf.Lerp(o.S, 0.12f, g);
            // the dust shadow of the exhaust on the bumper side, dirty streaks down from the window corners
            float st = Fbm(x * 30f, 0.5f, 1f, 75, 2);
            if (st > 0.6f && y < 1.12f && y > 0.75f) o.C = Color.Lerp(o.C, Grime, (st - 0.6f) * 1.6f * SS(0.75f, 1.05f, y));
            float nn = Fbm(x, y, 14f, 73, 3) - 0.5f;
            float r = SS(0.7f + nn * 0.15f, 0.48f, y) * (0.8f + nn);                                   // tailgate bottom
            foreach (float hx in new[] { -0.55f, 0.55f })                                               // under the hinges
                r = Mathf.Max(r, SS(0.04f, 0.0f, Mathf.Abs(x - hx)) * SS(1.85f, 1.5f, y) * SS(1.3f, 1.75f, y) * 0.9f);
            r = Mathf.Max(r, SS(0.09f, 0.0f, Mathf.Abs(y - 1.0f)) * SS(0.6f, 0.75f, Mathf.Abs(x)) * (0.6f + nn)); // lamp corners
            float dw = 0f;
            o.H += Dent(x, y, 0.35f, 0.62f, 0.12f, 0.004f, ref dw);                                     // backed into something
            o.C = Color.Lerp(o.C, Grime, dw * 0.2f);
            Rust(ref o, Mathf.Clamp01(r), x, y, 71, y < 0.58f);
            return o;
        }
    }
}
