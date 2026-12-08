using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Torso pieces of items 9..13 (.Torso2.cs): truly flat strips (lapels, plackets, prints), plates for prints, open
    /// C-shaped collars, plus the bodies of the retro tee and the Hawaiian shirt.
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>
        /// Like <see cref="FlatStrip"/>, but the section is a true flat quad (a slice of a 20 m wall), so wide strips do
        /// not sink at their edges: back face 1 mm under the points, face <paramref name="thick"/> - 1 mm above them.
        /// </summary>
        static void Flat(KlocekWearBuilder b, WearJoint joint, WearTone tone, IReadOnlyList<Vector3> p, IReadOnlyList<Vector3> nrm, float[] halfW, float thick, bool pair = false)
        {
            const float R = 20f;
            var walls = new List<TRing>(p.Count);
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 t = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = Vector3.ProjectOnPlane(nrm[i], t).normalized;
                float half = halfW[Mathf.Min(i, halfW.Length - 1)] / R * Mathf.Rad2Deg;
                var r = new TRing(p[i] + n * (thick - 0.001f - R), Quaternion.LookRotation(n, t), R, R, 2f);
                walls.Add(r.Wall(90f - half, 90f + half, thick));
            }
            TRing Closed(TRing r)
            {
                r.Rx -= r.Thick * 0.5f;
                r.Rz -= r.Thick * 0.5f;
                return r.Wall(r.A0 * Mathf.Rad2Deg, r.A1 * Mathf.Rad2Deg, 0f);
            }
            var list = new List<TRing>(walls.Count + 4) { Closed(walls[0]), walls[0] };
            list.AddRange(walls);
            list.Add(walls[walls.Count - 1]);
            list.Add(Closed(walls[walls.Count - 1]));
            b.Loft(joint, tone, 4, list, pair);
        }

        /// <summary>Highest point of a shell's outline (its last rising ring): <see cref="Fz"/> is only valid below it.</summary>
        static float TopY(IReadOnlyList<TRing> rings)
        {
            float y = 0f;
            foreach (var r in rings) y = Mathf.Max(y, r.C.y);
            return y;
        }

        /// <summary><see cref="FrontNormal"/> that stays valid right up to the top of the shell.</summary>
        static Vector3 Nrm(IReadOnlyList<TRing> rings, float x, float y, float side = 1f)
        {
            const float e = 0.008f;
            float top = TopY(rings) - 0.001f;
            float y1 = Mathf.Min(y + e, top), y0 = y1 - 2f * e;
            float yc = Mathf.Min(y, top);
            Vector3 P(float px, float py) => TV(px, py, Fz(rings, px, py, side));
            Vector3 n = Vector3.Cross(P(x + e, yc) - P(x - e, yc), P(x, y1) - P(x, y0)).normalized;
            return n.z * side < 0f ? -n : n;
        }

        /// <summary>Largest |z| of the front (side 1) / back (side -1) of a shell over a box of (x, y).</summary>
        static float MaxFz(IReadOnlyList<TRing> rings, float x0, float x1, float y0, float y1, float side = 1f)
        {
            float z = 0f;
            for (int i = 0; i <= 4; i++)
            for (int k = 0; k <= 4; k++)
                z = Mathf.Max(z, Mathf.Abs(Fz(rings, Mathf.Lerp(x0, x1, i / 4f), Mathf.Lerp(y0, y1, k / 4f), side)));
            return z;
        }

        /// <summary>Flat strip lying on the front (side 1) / back (side -1) of a shell through the points (x, y).</summary>
        static void OnFront(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, IReadOnlyList<Vector2> xy, float[] halfW, float thick, float lift, bool pair = false, float side = 1f)
        {
            var path = new Vector3[xy.Count];
            var nrm = new Vector3[xy.Count];
            for (int i = 0; i < xy.Count; i++)
            {
                nrm[i] = Nrm(rings, xy[i].x, xy[i].y, side);
                path[i] = TV(xy[i].x, xy[i].y, Fz(rings, xy[i].x, xy[i].y, side)) + nrm[i] * lift;
            }
            Flat(b, Body, tone, path, nrm, halfW, thick, pair);
        }

        /// <summary>Vertical tapering strip (a V of skin or shirt, a tie) on the front of a shell, <paramref name="n"/> points.</summary>
        static void VStrip(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float x, float yTop, float yBot, float wTop, float wBot, float thick, float lift, int n = 6)
        {
            var xy = new Vector2[n];
            var hw = new float[n];
            for (int i = 0; i < n; i++)
            {
                float f = i / (n - 1f);
                xy[i] = new Vector2(x, Mathf.Lerp(yTop, yBot, f));
                hw[i] = Mathf.Lerp(wTop, wBot, f);
            }
            OnFront(b, tone, rings, xy, hw, thick, lift);
        }

        /// <summary>
        /// Lapel (both sides): a flat strip whose inner edge follows the line <paramref name="a"/> (top) -
        /// <paramref name="c"/> (bottom point) given for the right side, <paramref name="gap"/> outside it (negative =
        /// overlapping), half widths <paramref name="hw"/> spread from u0 to u1 along the line.
        /// </summary>
        static void Lapel(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, Vector2 a, Vector2 c, float[] hw, float gap, float thick, float lift, float u0 = 0f, float u1 = 1f)
        {
            Vector2 d = (c - a).normalized;
            var perp = new Vector2(-d.y, d.x);
            if (perp.x < 0f) perp = -perp;
            var xy = new Vector2[hw.Length];
            for (int i = 0; i < hw.Length; i++)
                xy[i] = Vector2.Lerp(a, c, Mathf.Lerp(u0, u1, i / (hw.Length - 1f))) + perp * (hw[i] + gap);
            OnFront(b, tone, rings, xy, hw, thick, lift, true);
        }

        /// <summary>
        /// Flat plate facing the viewer: its back at <paramref name="zBack"/>, its face at <paramref name="zFace"/>
        /// (a face nearer -Z than the back = a plate on the back of the body); n = 2 round, higher = squarer.
        /// </summary>
        static void Plate(KlocekWearBuilder b, WearTone tone, float x, float y, float zBack, float zFace, float rx, float ry, int seg = 16, float n = 2f, WearJoint joint = WearJoint.Body)
        {
            b.Loft(joint, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(x, y, zBack, 0f, 0f, n, 90f), KlocekWearBuilder.Ring(x, y, zBack, rx, ry, n, 90f),
                KlocekWearBuilder.Ring(x, y, zFace, rx, ry, n, 90f), KlocekWearBuilder.Ring(x, y, zFace, 0f, 0f, n, 90f),
            }, false, zFace < zBack);
        }

        /// <summary>
        /// Wall round the neck through <paramref name="rings"/> (collars): each ring covers its own angles a0..a1 (degrees,
        /// 0 = +X, 90 = front, 270 = back), <paramref name="thick"/> deep, closed flat top and bottom; <paramref name="warp"/>
        /// bends the finished points (root space), <paramref name="pair"/> adds the mirror image.
        /// </summary>
        static void CWall(KlocekWearBuilder b, WearTone tone, int seg, (TRing r, float a0, float a1)[] rings, float thick, System.Func<Vector3, Vector3> warp = null, bool pair = false)
        {
            TRing Closed((TRing r, float a0, float a1) q)
            {
                q.r.Rx -= thick * 0.5f;
                q.r.Rz -= thick * 0.5f;
                return q.r.Wall(q.a0, q.a1, 0f);
            }
            var first = rings[0];
            var last = rings[rings.Length - 1];
            var list = new List<TRing> { Closed(first), first.r.Wall(first.a0, first.a1, thick) };
            foreach (var q in rings) list.Add(q.r.Wall(q.a0, q.a1, thick));
            list.Add(last.r.Wall(last.a0, last.a1, thick));
            list.Add(Closed(last));
            b.Loft(Body, tone, seg, list, pair, false, warp);
        }

        /// <summary>Small round button (a flat lens, <paramref name="seg"/> sides) on the front of a shell.</summary>
        static void Knob(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float x, float y, float r, float proud, int seg = 6)
        {
            float z = Mathf.Abs(Fz(rings, x, y));
            b.Ball(Body, tone, x, y, z + proud - r * 0.45f, r, r, r * 0.45f, seg, 3);
        }

        /// <summary>Lighter <see cref="CoatSkirt"/>: the same flared ring on the pelvis and a panel round each thigh.</summary>
        static void TrenchSkirt(KlocekWearBuilder b, WearTone tone, float y1 = 0.6f, float hem = 0.41f, float g = 0.004f)
        {
            b.Loft(Pelvis, tone, 16, new[]
            {
                TR(y1, 0.205f, 0.118f), TR(y1, 0.243f + g, 0.166f + g), TR(0.70f, 0.231f + g, 0.154f + g), TR(0.70f, 0.205f, 0.12f),
            });
            b.Loft(UpperLeg, tone, 12, new[]
            {
                TR(hem + 0.01f, 0.1f, 0.112f, 4f, 0.112f), TR(hem, 0.122f + g, 0.14f + g, 4f, 0.112f), TR(0.6f, 0.118f + g, 0.136f + g, 4f, 0.112f),
                TR(0.66f, 0.1f, 0.12f, 4f, 0.112f),
            }, true);
        }

        // ------------------------------------------------------------------ item 9: retro tee

        static void RetroTee(KlocekWearBuilder b)
        {
            // Cotton tee with a big retro sunset print in a white frame: a sliced sun fading from yellow to pink, dark
            // mountains, a teal sea with the sun's reflection, two black palms. Rolled sleeves, rib collar, a small
            // sunset on the back under the neck and a badge on the right sleeve.
            var t = TorsoRings(0.665f, 0f, 0.005f);
            b.Tex(WearTex.Cotton, null, 1.2f);
            TorsoShell(b, WearTone.Main, t, 20);
            UpperSleeves(b, WearTone.Main, 1.085f, 0.088f, 0.004f);
            Cuffs(b, WearTone.Main, 1.077f, 1.103f, 0.096f, UpperArm, 0.003f);
            BandOn(b, WearTone.Main, t, 0.662f, 0.68f, 0.002f, 20);
            b.Tex(WearTex.Knit, null, 0.5f);
            RibCollar(b, WearTone.Deep, 0.13f, 0.116f);

            // Print, back to front: frame +3, sky +5.5, sun / sea +8, mountains / reflection +10.5, palms ~+12 mm.
            // Laid out round (0, cy) and scaled by k.
            b.Plain();
            const float cy = 1.03f, k = 1.12f, sr = 0.062f * k;
            float hy = cy + (1.0f - cy) * k;
            float X(float x) => x * k;
            float Y(float y) => cy + (y - cy) * k;
            float zs = MaxFz(t, -0.11f, 0.11f, cy - 0.12f, cy + 0.12f);
            Plate(b, WearTone.White, 0f, cy, zs - 0.008f, zs + 0.003f, X(0.1f), 0.105f * k, 20, 4.5f);
            Plate(b, WearTone.Purple, 0f, cy, zs - 0.006f, zs + 0.0055f, X(0.091f), 0.096f * k, 20, 4.5f);
            Plate(b, WearTone.Navy, 0f, Y(0.9665f), zs - 0.004f, zs + 0.008f, X(0.082f), 0.029f * k, 16, 4.5f);
            var slices = new[] { (1.0418f, 1.0617f, WearTone.Yellow, 6), (1.027f, 1.0375f, WearTone.Gold, 3), (1.0125f, 1.0225f, WearTone.Orange, 3), (1.0015f, 1.0075f, WearTone.Pink, 3) };
            foreach (var (y0, y1, tone, n) in slices)
            {
                var p = new Vector3[n];
                var nr = new Vector3[n];
                var hw = new float[n];
                for (int i = 0; i < n; i++)
                {
                    float y = Y(Mathf.Lerp(y0, y1, Mathf.Sin(i / (n - 1f) * Mathf.PI * 0.5f)));
                    p[i] = TV(0f, y, zs + 0.005f);
                    nr[i] = Vector3.forward;
                    hw[i] = Mathf.Sqrt(Mathf.Max(0f, sr * sr - (y - hy) * (y - hy)));
                }
                Flat(b, Body, tone, p, nr, hw, 0.004f);
            }
            // Mountains either side of the sun, standing on the horizon.
            var up2 = new[] { Vector3.forward, Vector3.forward };
            Flat(b, Body, WearTone.Maroon, new[] { TV(X(-0.056f), Y(0.9985f), zs + 0.006f), TV(X(-0.062f), Y(1.05f), zs + 0.006f) }, up2, new[] { X(0.034f), 0.0015f }, 0.0055f);
            Flat(b, Body, WearTone.Maroon, new[] { TV(X(0.058f), Y(0.9985f), zs + 0.006f), TV(X(0.054f), Y(1.04f), zs + 0.006f) }, up2, new[] { X(0.031f), 0.0015f }, 0.0055f);
            // The sun's reflection on the sea.
            b.Box(Body, 0f, Y(0.986f), zs + 0.0075f, X(0.07f), 0.0055f, 0.006f, 0.002f, WearTone.Orange);
            b.Box(Body, 0f, Y(0.971f), zs + 0.0075f, X(0.044f), 0.0055f, 0.006f, 0.002f, WearTone.Pink);
            // Palms.
            float pz = zs + 0.0115f;
            Palm(b, pz, TV(X(-0.071f), Y(0.946f), 0f), TV(X(-0.068f), Y(0.99f), 0f), TV(X(-0.063f), Y(1.03f), 0f), TV(X(-0.054f), Y(1.066f), 0f), 0.038f * k);
            Palm(b, pz, TV(X(0.073f), Y(0.95f), 0f), TV(X(0.071f), Y(0.98f), 0f), TV(X(0.067f), Y(1.01f), 0f), TV(X(0.06f), Y(1.038f), 0f), 0.03f * k);

            // Back: a small sunset under the neck.
            float zb = MaxFz(t, -0.045f, 0.045f, 1.17f, 1.26f, -1f);
            Plate(b, WearTone.Orange, 0f, 1.215f, -(zb - 0.006f), -(zb + 0.003f), 0.036f, 0.036f, 14);
            Patch(b, WearTone.Navy, t, 0f, 1.204f, 0.084f, 0.008f, 0.0058f, 0.006f, 0.002f, -1f);
            Patch(b, WearTone.Navy, t, 0f, 1.19f, 0.06f, 0.006f, 0.0058f, 0.006f, 0.002f, -1f);
            // Right sleeve: a round badge with a sun.
            float sx = ArmX + 0.0892f;
            b.Ball(UpperArm, WearTone.Navy, sx + 0.001f, 1.185f, 0f, 0.0042f, 0.026f, 0.026f, 12, 3);
            b.Ball(UpperArm, WearTone.Yellow, sx + 0.004f, 1.19f, 0f, 0.0044f, 0.014f, 0.014f, 10, 3);
        }

        /// <summary>Black palm on the print: a curved trunk through 4 points (z ignored) and drooping leaves from its top.</summary>
        static void Palm(KlocekWearBuilder b, float z, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float leaf)
        {
            p0.z = p1.z = p2.z = p3.z = z;
            b.Tube(Body, WearTone.Black, 6, new[] { 0.0042f, 0.0025f }, new[] { p0, p1, p2, p3 }, false, 0);
            foreach (float deg in new[] { 165f, 125f, 60f, 18f })
            {
                float a = deg * Mathf.Deg2Rad;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.6f, 0f).normalized;
                Vector3 m = p3 + d * (leaf * 0.5f) + Vector3.up * (leaf * 0.18f);
                Vector3 e = p3 + d * leaf - Vector3.up * (leaf * 0.12f);
                b.Tube(Body, WearTone.Black, 4, new[] { 0.0012f, 0.0058f, 0.0005f }, new[] { p3, m, e }, false, 0, 0.45f, 2f, Vector3.forward);
            }
        }

        // ------------------------------------------------------------------ item 11: Hawaiian shirt

        static void HawaiianShirt(KlocekWearBuilder b)
        {
            // Hawaiian shirt: big flowers, short wide sleeves with turn-ups, a camp collar round the neck, revers lying
            // flat either side of a V of bare chest, a placket with buttons under its point, a chest pocket.
            var t = TorsoRings(0.645f, 0.004f, 0.002f);
            b.Tex(WearTex.Flowers, WearTone.Accent, 1.1f);
            TorsoShell(b, WearTone.Main, t);
            UpperSleeves(b, WearTone.Main, 1.06f, 0.093f, 0.01f);
            Cuffs(b, WearTone.Main, 1.055f, 1.085f, 0.106f, UpperArm);
            // Bare chest: an upside-down triangle, 11.6 cm wide under the collar, its point at y 1.145.
            b.Plain();
            VStrip(b, WearTone.Skin, t, 0f, 1.333f, 1.145f, 0.058f, 0.001f, 0.0035f, 0.0015f, 8);
            // Revers framing it (overlapping its edges by 1.5 mm, 3 mm above it), the camp collar round the neck.
            b.Tex(WearTex.Flowers, WearTone.Accent, 0.8f);
            Lapel(b, WearTone.Main, t, new Vector2(0.0595f, 1.331f), new Vector2(0.002f, 1.146f),
                new[] { 0.011f, 0.019f, 0.024f, 0.023f, 0.017f, 0.009f, 0.002f }, -0.0015f, 0.0062f, 0.0012f);
            b.Tex(WearTex.Flowers, WearTone.Accent, 1.1f);
            ShirtCollar(b, WearTone.Main, t, 0.1f, 1.292f, 0.026f, 0.0035f, 0.004f);
            // Placket from the hem up to the point of the V, buttons on it, a pocket with a hem.
            b.Tex(WearTex.Flowers, WearTone.Accent, 0.7f);
            OnFront(b, WearTone.Main, t, new[] { new Vector2(0f, 0.648f), new Vector2(0f, 0.9f), new Vector2(0f, 1.137f) }, new[] { 0.014f }, 0.0045f, 0.0012f);
            Patch(b, WearTone.Main, t, -0.1f, 1.07f, 0.085f, 0.09f, 0.006f, 0.012f, 0.004f);
            b.Tex(WearTex.Cotton, null, 0.6f);
            Patch(b, WearTone.Light, t, -0.1f, 1.105f, 0.085f, 0.016f, 0.0095f, 0.012f, 0.003f);
            b.Tex(WearTex.Plastic);
            for (int i = 0; i < 4; i++) Button(b, WearTone.Cream, t, 0f, 1.115f - i * 0.12f, 0.0085f, 0.0088f);
        }
    }
}
