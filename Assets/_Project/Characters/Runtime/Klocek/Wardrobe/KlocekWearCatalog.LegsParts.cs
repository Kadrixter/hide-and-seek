using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shared pieces of the trousers (legs slot): smooth hips with a waistband, trouser legs as lofts through
    /// rounded-box sections (thigh on the hip joint, shin on the knee joint, a round knee cap on the knee joint that
    /// fills the bent knee), cuffs, belt with loops and buckle, pockets, seams and stripes.
    /// Body under them: pelvis x +-0.2, z +-0.1, y 0.575..0.695; legs x 0.005..0.205, z +-0.105 (thigh 0.33..0.67,
    /// shin 0.05..0.35). Trouser legs are centred at x 0.106 and reach 3.5 mm over the middle line, so the two legs
    /// meet in a crease instead of a slit (they only swing about X, so the overlap never shows); the hips
    /// (0.427 x 0.242) hide the tops of the thighs, the belt stays under y 0.664 (shirt hems).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        const float LgX = 0.106f;
        /// <summary>Half sizes of the plain hips and of the plain trouser leg.</summary>
        const float HipRx = 0.2135f, HipRz = 0.121f, LegRx = 0.1095f, ThighRz = 0.1165f, ShinRx = 0.1095f, ShinRz = 0.1135f;

        /// <summary>Centre x of a leg section of half-width rx: 0.106, pushed out when wider so the inside stays at x -0.0035.</summary>
        static float LgCx(float rx) => Mathf.Max(LgX, rx - 0.0035f);

        /// <summary>One section of a trouser leg: height, half-width, half-depth, exponent, forward shift.</summary>
        struct LgS
        {
            public float Y, Rx, Rz, N, Z;
            public LgS(float y, float rx, float rz, float n = 6f, float z = 0f) { Y = y; Rx = rx; Rz = rz; N = n; Z = z; }
        }

        static LgS S(float y, float rx, float rz, float n = 6f, float z = 0f) => new LgS(y, rx, rz, n, z);

        /// <summary>
        /// Trouser-leg solid through <paramref name="p"/> (from the bottom up), closed at both ends, on the right leg and
        /// mirrored onto the left. <paramref name="joint"/> is UpperLegR or LowerLegR.
        /// </summary>
        static void LgLeg(KlocekWearBuilder b, WearJoint joint, WearTone tone, int seg, params LgS[] p)
        {
            var r = new List<KlocekMeshBuilder.Ring>(p.Length + 2);
            r.Add(KlocekWearBuilder.Ring(LgCx(p[0].Rx), p[0].Y - 0.003f, p[0].Z, 0f, 0f));
            foreach (var s in p) r.Add(KlocekWearBuilder.Ring(LgCx(s.Rx), s.Y, s.Z, s.Rx, s.Rz, s.N));
            var l = p[p.Length - 1];
            r.Add(KlocekWearBuilder.Ring(LgCx(l.Rx), l.Y + 0.003f, l.Z, 0f, 0f));
            b.Loft(joint, tone, seg, r, true);
        }

        /// <summary>Section of a profile at height y (linear between the given sections).</summary>
        static LgS LgAt(LgS[] p, float y)
        {
            if (y <= p[0].Y) return p[0];
            for (int i = 1; i < p.Length; i++)
            {
                if (y > p[i].Y) continue;
                float t = (y - p[i - 1].Y) / Mathf.Max(1e-5f, p[i].Y - p[i - 1].Y);
                return S(y, Mathf.Lerp(p[i - 1].Rx, p[i].Rx, t), Mathf.Lerp(p[i - 1].Rz, p[i].Rz, t), Mathf.Lerp(p[i - 1].N, p[i].N, t), Mathf.Lerp(p[i - 1].Z, p[i].Z, t));
            }
            return p[p.Length - 1];
        }

        /// <summary>
        /// Point on a rounded-box section (centre cx, cz; half sizes rx, rz; exponent n) at the angle <paramref name="deg"/>
        /// (0 = +X, 90 = front), lifted <paramref name="lift"/> along the surface normal.
        /// </summary>
        static Vector3 LgOn(float cx, float cz, float rx, float rz, float n, float y, float deg, float lift)
        {
            var ring = KlocekWearBuilder.Ring(cx, y, cz, rx, rz, n);
            Vector3 p = KlocekMeshBuilder.RingPoint(ring, deg * Mathf.Deg2Rad);
            float dx = (p.x - cx) / rx, dz = (p.z - cz) / rz;
            var nrm = new Vector3(Mathf.Sign(dx) * Mathf.Pow(Mathf.Abs(dx), n - 1f) / rx, 0f, Mathf.Sign(dz) * Mathf.Pow(Mathf.Abs(dz), n - 1f) / rz);
            return p + (nrm.sqrMagnitude > 1e-12f ? nrm.normalized : Vector3.forward) * lift;
        }

        /// <summary>Point on the surface of a leg profile at height y, angle deg, lifted.</summary>
        static Vector3 LgOnLeg(LgS[] p, float y, float deg, float lift)
        {
            var s = LgAt(p, y);
            return LgOn(LgCx(s.Rx), s.Z, s.Rx, s.Rz, s.N, y, deg, lift);
        }

        /// <summary>Point on the hips (centred on x 0) at x across the front (+1) or the back (-1), lifted.</summary>
        static Vector3 LgOnHips(float x, float y, float side, float lift, float grow = 0f)
        {
            float rx = HipRx + grow, rz = HipRz + grow;
            float deg = Mathf.Acos(Mathf.Clamp(x / rx, -1f, 1f)) * Mathf.Rad2Deg;
            // Walk to the angle whose surface point has this x (the ring angle is measured in its own proportions).
            float lo = 0f, hi = 90f;
            for (int i = 0; i < 20; i++)
            {
                float m = (lo + hi) * 0.5f;
                if (KlocekMeshBuilder.RingPoint(KlocekWearBuilder.Ring(0f, y, 0f, rx, rz, 6f), m * Mathf.Deg2Rad).x > Mathf.Abs(x)) lo = m; else hi = m;
            }
            deg = (lo + hi) * 0.5f;
            if (x < 0f) deg = 180f - deg;
            if (side < 0f) deg = -deg;
            return LgOn(0f, 0f, rx, rz, 6f, y, deg, lift);
        }

        // ------------------------------------------------------------------ hips, waist, belt

        /// <summary>
        /// Hips over the pelvis (y 0.5665..<paramref name="top"/> at full size, closed above inside the shirt line and
        /// below at the crotch). <paramref name="grow"/> makes them roomier (ski trousers, pyjamas).
        /// </summary>
        static void LgHips(KlocekWearBuilder b, WearTone tone, float grow = 0f, float top = 0.664f, int seg = 20)
        {
            float rx = HipRx + grow, rz = HipRz + grow;
            b.Loft(Pelvis, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(0f, 0.553f, 0f, 0f, 0f),
                KlocekWearBuilder.Ring(0f, 0.556f, 0f, rx - 0.025f, rz - 0.017f, 5f),
                KlocekWearBuilder.Ring(0f, 0.5665f, 0f, rx, rz, 6f),
                KlocekWearBuilder.Ring(0f, top, 0f, rx, rz, 6f),
                KlocekWearBuilder.Ring(0f, top + 0.008f, 0f, 0.205f, 0.113f, 6f),
                KlocekWearBuilder.Ring(0f, 0.69f, 0f, 0.19f, 0.103f, 5f),
                KlocekWearBuilder.Ring(0f, 0.696f, 0f, 0f, 0f),
            });
        }

        /// <summary>A closed band round the hips between y0 and y1, <paramref name="proud"/> over the hips (waistband, belt).</summary>
        static void LgWaist(KlocekWearBuilder b, WearTone tone, float y0, float y1, float proud, float grow = 0f, int seg = 20, float n = 6f)
        {
            float rx = HipRx + grow, rz = HipRz + grow;
            b.Loft(Pelvis, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(0f, y0, 0f, rx - 0.004f, rz - 0.004f, n),
                KlocekWearBuilder.Ring(0f, y0, 0f, rx + proud, rz + proud, n),
                KlocekWearBuilder.Ring(0f, y1, 0f, rx + proud, rz + proud, n),
                KlocekWearBuilder.Ring(0f, y1, 0f, rx - 0.004f, rz - 0.004f, n),
            });
        }

        /// <summary>
        /// Leather belt (y 0.636..0.662, 4 mm over the hips) with a metal buckle and prong, and trouser-coloured loops
        /// over it (front, sides and back).
        /// </summary>
        static void LgBelt(KlocekWearBuilder b, WearTone strap, WearTone buckle, WearTone loops, WearTex loopTex, float grow = 0f)
        {
            const float y0 = 0.636f, y1 = 0.662f, proud = 0.004f;
            b.Tex(WearTex.Leather);
            LgWaist(b, strap, y0, y1, proud, grow);
            float front = HipRz + grow + proud;
            b.Tex(WearTex.Metal);
            b.Box(Pelvis, 0f, 0.649f, front + 0.003f, 0.052f, 0.036f, 0.007f, 0.004f, buckle);
            b.Tex(WearTex.Leather);
            b.Box(Pelvis, 0.006f, 0.649f, front + 0.0065f, 0.036f, 0.018f, 0.006f, 0.002f, strap);
            b.Tex(loopTex);
            foreach (float x in new[] { 0.09f })
            {
                Vector3 f = LgOnHips(x, 0.649f, 1f, proud + 0.0025f, grow);
                b.Pair(Pelvis, f.x, 0.649f, f.z, 0.014f, 0.036f, 0.006f, 0.0025f, loops);
            }
            b.Box(Pelvis, 0f, 0.649f, -(front + 0.0025f), 0.014f, 0.036f, 0.006f, 0.0025f, loops);
        }

        /// <summary>Stitched fly: a J-shaped seam on the front of the hips (from the belt down to the crotch).</summary>
        static void LgFly(KlocekWearBuilder b, WearTone tone, float top = 0.634f, float grow = 0f)
        {
            float z = HipRz + grow + 0.0022f;
            b.Plain();
            b.Tube(Pelvis, tone, 5, new[] { 0.0016f }, new[]
            {
                V(0.034f, top, z), V(0.034f, 0.595f, z), V(0.03f, 0.578f, z), V(0.016f, 0.569f, z - 0.001f), V(0.002f, 0.567f, z - 0.002f),
            }, false, 0);
        }

        /// <summary>Front pocket openings: a curve from the waistband down to the side of each hip (a rolled edge).</summary>
        static void LgFrontPockets(KlocekWearBuilder b, WearTone tone, float top = 0.635f, float radius = 0.0026f)
        {
            var path = new Vector3[5];
            for (int i = 0; i < path.Length; i++)
            {
                float t = i / (path.Length - 1f);
                float x = Mathf.Lerp(0.118f, 0.2085f, Mathf.Sin(t * Mathf.PI * 0.5f));
                float y = Mathf.Lerp(top, 0.578f, 1f - Mathf.Cos(t * Mathf.PI * 0.5f));
                path[i] = LgOnHips(x, y, 1f, radius * 0.9f);
            }
            b.Tube(Pelvis, tone, 4, new[] { radius }, path, true, 0);
        }

        /// <summary>Back patch pockets on the seat (with a V of stitching for jeans).</summary>
        static void LgBackPockets(KlocekWearBuilder b, WearTone tone, WearTone stitch, bool arcs, float y = 0.6f, float h = 0.056f)
        {
            float z = -(HipRz + 0.0045f);
            b.Pair(Pelvis, 0.098f, y, z, 0.082f, h, 0.006f, 0.0025f, tone);
            if (!arcs) return;
            b.Plain();
            b.Tube(Pelvis, stitch, 4, new[] { 0.0014f }, new[]
            {
                V(0.066f, y + 0.012f, z - 0.0035f), V(0.098f, y - 0.004f, z - 0.0035f), V(0.13f, y + 0.012f, z - 0.0035f),
            }, true, 0);
        }

        // ------------------------------------------------------------------ legs

        /// <summary>The plain straight thigh: knee fold at 0.332, tucked into the hips from 0.57 up.</summary>
        static LgS[] LgThighProfile(float rx = LegRx, float rz = ThighRz, float hemY = 0.332f) => new[]
        {
            S(hemY, rx, rz), S(0.56f, LegRx, ThighRz),
            S(0.6f, 0.1025f, 0.112f), S(0.668f, 0.09f, 0.094f, 5f), S(0.677f, 0.074f, 0.079f, 4f),
        };

        /// <summary>
        /// The plain straight shin from the hem (y <paramref name="hemY"/>) up into the thigh; the hem is a little slimmer
        /// (0.214 x 0.222) so low shoes (0.226 wide) close round it.
        /// </summary>
        static LgS[] LgShinProfile(float hemY = 0.072f, float hemRx = 0.107f, float hemRz = 0.111f) => new[]
        {
            S(hemY, hemRx - 0.007f, hemRz - 0.008f, 5f), S(hemY + 0.005f, hemRx, hemRz),
            S(0.30f, ShinRx, ShinRz), S(0.335f, 0.104f, 0.11f),
        };

        /// <summary>Round cap on the knee joint (an X-axis barrel): fills the front of a bent knee, hidden while straight.</summary>
        static void LgKnee(KlocekWearBuilder b, WearTone tone, float r = 0.106f, int seg = 10)
        {
            const float y = KlocekWearBuilder.KneeY, n = 2.6f;
            b.Loft(LowerLeg, tone, seg, new[]
            {
                RX(0.006f, y, 0f, 0f, 0f), RX(0.006f, y, 0f, r * 0.8f, r * 0.8f, n), RX(0.026f, y, 0f, r, r, n),
                RX(0.186f, y, 0f, r, r, n), RX(0.206f, y, 0f, r * 0.8f, r * 0.8f, n), RX(0.206f, y, 0f, 0f, 0f),
            }, true);
        }

        /// <summary>A closed band round a leg (cuff, knee patch, garter): from y0 to y1, proud of the section at those heights.</summary>
        static void LgBand(KlocekWearBuilder b, WearJoint joint, WearTone tone, LgS[] p, float y0, float y1, float proud, int seg = 16, float inset = 0.004f)
        {
            // Sections taken inside the full part of the profile (not on its closing ends).
            var a = LgAt(p, Mathf.Clamp(y0, p[1].Y, p[p.Length - 2].Y));
            var c = LgAt(p, Mathf.Clamp(y1, p[1].Y, p[p.Length - 2].Y));
            // Centred like the leg itself at those heights, so the band stands proud on the inside of the leg too
            // (the two legs' bands then overlap through the middle of the body, like the legs do).
            float ca = LgCx(a.Rx), cc = LgCx(c.Rx);
            b.Loft(joint, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(ca, y0, a.Z, a.Rx - inset, a.Rz - inset, a.N),
                KlocekWearBuilder.Ring(ca, y0, a.Z, a.Rx + proud, a.Rz + proud, a.N),
                KlocekWearBuilder.Ring(cc, y1, c.Z, c.Rx + proud, c.Rz + proud, c.N),
                KlocekWearBuilder.Ring(cc, y1, c.Z, c.Rx - inset, c.Rz - inset, c.N),
            }, true);
        }

        /// <summary>
        /// A flat stripe (lampas) on the outside of a straight stretch of a leg, y0..y1, <paramref name="halfWidth"/> to each
        /// side of the side seam, 3.5 mm proud. With <paramref name="gap"/> the stripe is laid as two stripes with a gap of
        /// that colour between them (StripesV laid at the stripe's width).
        /// </summary>
        static void LgLampas(KlocekWearBuilder b, WearJoint joint, WearTone tone, LgS[] p, float y0, float y1, float halfWidth, WearTone? gap = null)
        {
            var s = LgAt(p, (y0 + y1) * 0.5f);
            float x = LgCx(s.Rx) + s.Rx + 0.00125f;
            if (gap.HasValue) b.Tex(WearTex.StripesV, gap.Value, halfWidth * 2f / 0.12f);
            b.Pair(joint, x, (y0 + y1) * 0.5f, s.Z, 0.0045f, y1 - y0, halfWidth * 2f, 0.0015f, tone);
        }

        /// <summary>
        /// A pair of braces over a shirt (on the torso): from the waistband of the trousers (y 0.652) out over the shirt
        /// hem, up the chest at depth <paramref name="z"/> (shirt fronts reach 0.1415), over the shoulder at x
        /// <paramref name="xTop"/> (clear of the neck), down the back and in again to the waistband.
        /// </summary>
        static void LgBraces(KlocekWearBuilder b, WearTone tone, float xFront, float xTop, float xBack, float z, float halfWidth = 0.013f)
        {
            float hz = HipRz + 0.0055f;
            b.Tube(Body, tone, 6, new[] { 0.003f }, new[]
            {
                V(xFront, 0.652f, hz), V(xFront, 0.712f, z), V(Mathf.Lerp(xFront, xTop, 0.6f), 1.15f, z), V(xTop, 1.276f, z), V(xTop, 1.312f, 0.13f),
                V(xTop, 1.334f, 0.085f), V(xTop, 1.334f, -0.085f), V(xTop, 1.312f, -0.13f), V(xTop, 1.276f, -z),
                V(xBack, 0.712f, -z), V(xBack, 0.652f, -hz),
            }, true, 1, halfWidth / 0.003f, 4f, Vector3.right);
        }

        /// <summary>
        /// Bare legs under shorts / skirts (boxes like the body legs, a few mm over them): thigh from y
        /// <paramref name="top"/> down, knee, shin; socks up to <paramref name="sockTop"/> with an optional stripe band.
        /// </summary>
        static void LgBareLegs(KlocekWearBuilder b, float top, float sockTop, WearTone sock, WearTone? band = null, WearTex sockTex = WearTex.Knit)
        {
            b.Plain();
            float h = top - 0.33f;
            b.Pair(UpperLeg, 0.106f, 0.33f + h * 0.5f, 0f, 0.209f, h, 0.219f, 0.03f, WearTone.Skin);
            b.Pair(LowerLeg, 0.105f, 0.3375f, 0f, 0.204f, 0.20f, 0.206f, 0.06f, WearTone.Skin);
            b.Pair(LowerLeg, 0.106f, 0.215f, 0f, 0.209f, 0.27f, 0.219f, 0.03f, WearTone.Skin);
            if (sockTop <= 0f) return;
            b.Tex(sockTex);
            float sh = sockTop - 0.06f;
            b.Pair(LowerLeg, 0.1075f, 0.06f + sh * 0.5f, 0f, 0.2125f, sh, 0.226f, 0.02f, sock);
            if (band.HasValue)
            {
                b.Tex(WearTex.StripesH, band.Value, 0.25f);
                b.Pair(LowerLeg, 0.1105f, sockTop - 0.012f, 0f, 0.2185f, 0.022f, 0.232f, 0.004f, sock);
            }
        }
    }
}
