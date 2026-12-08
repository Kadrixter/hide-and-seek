using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shared pieces of the torso wearables, smooth solids: the shell round the torso, sleeves round the arms, bands
    /// (hems, cuffs, rib collars), shirt collars, lapels, a hood lying on the back, patches and buttons, plus a ray test
    /// that finds the surface of a shell so details sit on it. The torso is 0.40 x 0.66 x 0.24 (x +-0.20, z +-0.12,
    /// y 0.67..1.33, 4 cm bevels); the standard shell stands 2.4 cm off its sides and 2.7 cm off front and back. The
    /// arms hang at x +-0.275 (upper 0.15 square from y 0.995 up, lower 0.14 square, hand below y 0.775).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>Ring round the vertical line through (x, z).</summary>
        static TRing TR(float y, float rx, float rz, float n = 6f, float x = 0f, float z = 0f) => KlocekWearBuilder.Ring(x, y, z, rx, rz, n);

        /// <summary>Ring round the right arm (sleeves are built on the right and mirrored).</summary>
        static TRing AR(float y, float r, float n = 4f, float dz = 0f, float dx = 0f) => KlocekWearBuilder.Ring(ArmX + dx, y, dz, r, r, n);

        static Vector3 TV(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>
        /// Rings of the torso shell from the bottom pole up to the neck: <paramref name="hem"/> = lower edge,
        /// <paramref name="g"/> grows it all round (thick jackets), <paramref name="waist"/> narrows the waist,
        /// <paramref name="chest"/> widens the chest.
        /// </summary>
        static List<TRing> TorsoRings(float hem = 0.665f, float g = 0f, float waist = 0.006f, float chest = 0.002f)
        {
            float X = 0.224f + g, Z = 0.147f + g;
            return new List<TRing>
            {
                TR(hem + 0.02f, 0f, 0f),
                TR(hem, X - 0.02f, Z - 0.02f),
                TR(hem + 0.007f, X, Z),
                TR(0.90f, X - waist, Z - waist * 0.6f),
                TR(1.12f, X + chest, Z + chest),
                TR(1.27f, X + chest * 0.5f, Z + chest * 0.5f),
                TR(1.318f, X - 0.02f - g * 0.4f, Z - 0.012f - g * 0.3f, 5f),
                TR(1.337f, 0.165f + g * 0.5f, 0.113f + g * 0.5f, 4f),
                TR(1.325f, 0f, 0f),
            };
        }

        /// <summary>The torso shell through <paramref name="rings"/> (see <see cref="TorsoRings"/>).</summary>
        static void TorsoShell(KlocekWearBuilder b, WearTone tone, List<TRing> rings, int seg = 24) => b.Loft(Body, tone, seg, rings);

        /// <summary>True when <paramref name="p"/> lies inside an upright loft (only the rising pairs of rings count).</summary>
        static bool Inside(IReadOnlyList<TRing> rings, Vector3 p)
        {
            for (int i = 0; i + 1 < rings.Count; i++)
            {
                TRing a = rings[i], c = rings[i + 1];
                if (c.C.y - a.C.y < 1e-5f || p.y < a.C.y || p.y > c.C.y) continue;
                float t = (p.y - a.C.y) / (c.C.y - a.C.y);
                float rx = Mathf.Lerp(a.Rx, c.Rx, t), rz = Mathf.Lerp(a.Rz, c.Rz, t), n = Mathf.Lerp(a.N, c.N, t);
                Vector3 m = Vector3.Lerp(a.C, c.C, t);
                if (rx < 1e-5f || rz < 1e-5f) return false;
                return Mathf.Pow(Mathf.Abs(p.x - m.x) / rx, n) + Mathf.Pow(Mathf.Abs(p.z - m.z) / rz, n) <= 1f;
            }
            return false;
        }

        /// <summary>Where the ray from <paramref name="o"/> (inside) along <paramref name="dir"/> leaves the shell, plus <paramref name="lift"/>.</summary>
        static Vector3 Surf(IReadOnlyList<TRing> rings, Vector3 o, Vector3 dir, float lift = 0f)
        {
            dir.Normalize();
            float t = 0f;
            while (t < 0.6f && Inside(rings, o + dir * t)) t += 0.004f;
            float a = Mathf.Max(0f, t - 0.004f), c = t;
            for (int i = 0; i < 14; i++)
            {
                float m = (a + c) * 0.5f;
                if (Inside(rings, o + dir * m)) a = m; else c = m;
            }
            return o + dir * (c + lift);
        }

        /// <summary>Z of the front (side = 1) or back (side = -1) of a shell at (x, y).</summary>
        static float Fz(IReadOnlyList<TRing> rings, float x, float y, float side = 1f) =>
            Surf(rings, TV(x, y, 0f), TV(0f, 0f, side)).z;

        /// <summary>A point on the shell seen from the line x = x0, y = y0 at angle <paramref name="deg"/> in the YZ plane (0 = front, 90 = up, 180 = back).</summary>
        static Vector3 Over(IReadOnlyList<TRing> rings, float x, float y0, float deg, float lift)
        {
            float a = deg * Mathf.Deg2Rad;
            return Surf(rings, TV(x, y0, 0f), TV(0f, Mathf.Sin(a), Mathf.Cos(a)), lift);
        }

        /// <summary>Flat box lying on the front (or back) of a shell: its face stands <paramref name="proud"/> off the surface.</summary>
        static void Patch(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float x, float y, float w, float h, float proud = 0.004f, float d = 0.012f, float bevel = 0.004f, float side = 1f)
        {
            float s = 0f;
            for (int i = 0; i < 3; i++)
            for (int k = 0; k < 3; k++)
                s = Mathf.Max(s, Mathf.Abs(Fz(rings, x + (i - 1) * w * 0.48f, y + (k - 1) * h * 0.48f, side)));
            b.Box(Body, x, y, side * (s + proud - d * 0.5f), w, h, d, bevel, tone);
        }

        /// <summary>Round button (a flat lens) on a shell.</summary>
        static void Button(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float x, float y, float r = 0.011f, float proud = 0.005f, float side = 1f, WearJoint joint = WearJoint.Body)
        {
            float z = Mathf.Abs(Fz(rings, x, y, side));
            b.Ball(joint, tone, x, y, side * (z + proud - r * 0.45f), r, r, r * 0.45f, 8, 3);
        }

        /// <summary>
        /// Ring band (hem, cuff, rib collar, belt): a short closed tube round (x, z) from y0 to y1, radii rx / rz, its
        /// inner edge <paramref name="inset"/> inside the garment under it; <paramref name="bulge"/> rounds it out.
        /// </summary>
        static void Band(KlocekWearBuilder b, WearJoint j, WearTone tone, int seg, float x, float z, float y0, float y1, float rx, float rz, float n, float inset = 0.012f, bool pair = false, float bulge = 0f)
        {
            var r = new List<TRing> { TR(y0, rx - inset, rz - inset, n, x, z), TR(y0, rx, rz, n, x, z) };
            if (bulge > 0f) r.Add(TR((y0 + y1) * 0.5f, rx + bulge, rz + bulge, n, x, z));
            r.Add(TR(y1, rx, rz, n, x, z));
            r.Add(TR(y1, rx - inset, rz - inset, n, x, z));
            b.Loft(j, tone, seg, r, pair);
        }

        /// <summary>
        /// Upper sleeves (both arms) from the shoulder cap down to <paramref name="end"/> (short sleeve ~1.08, long 0.995);
        /// <paramref name="r"/> = half width over the 0.15 arm, <paramref name="flare"/> widens the opening.
        /// </summary>
        static void UpperSleeves(KlocekWearBuilder b, WearTone tone, float end = 0.995f, float r = 0.087f, float flare = 0f, int seg = 12)
        {
            var list = new List<TRing> { AR(end + 0.014f, 0.066f), AR(end, r + flare) };
            if (flare > 0f) list.Add(AR(Mathf.Lerp(end, 1.27f, 0.4f), r + flare * 0.3f));
            list.Add(AR(1.27f, r + 0.001f));
            list.Add(AR(1.322f, r * 0.9f, 3.4f));
            list.Add(AR(1.342f, r * 0.6f, 2.8f));
            list.Add(AR(1.35f, 0f));
            b.Loft(UpperArm, tone, seg, list, true);
        }

        /// <summary>
        /// Lower sleeves (both arms) from a dome over the elbow (covers the bend) down to <paramref name="end"/> (above the
        /// hand at 0.775; ends below 0.765 so the arm shows only skin under it); <paramref name="flare"/> widens the opening.
        /// </summary>
        static void LowerSleeves(KlocekWearBuilder b, WearTone tone, float end = 0.762f, float r = 0.082f, float flare = 0f, int seg = 12)
        {
            var list = new List<TRing> { AR(end + 0.01f, 0.066f), AR(end, r + flare) };
            if (flare > 0f) list.Add(AR(end + 0.08f, r + flare * 0.3f));
            list.Add(AR(1.0f, r + 0.001f));
            list.Add(AR(1.045f, Mathf.Max(0.07f, r * 0.84f), 4f));
            list.Add(AR(1.075f, 0.04f, 3.5f));
            list.Add(AR(1.088f, 0f));
            b.Loft(LowerArm, tone, seg, list, true);
        }

        /// <summary>Cuff band round both wrists (or any arm ring) from y0 to y1.</summary>
        static void Cuffs(KlocekWearBuilder b, WearTone tone, float y0, float y1, float r = 0.086f, WearJoint joint = WearJoint.LowerArmR, float bulge = 0f) =>
            Band(b, joint, tone, 12, ArmX, 0f, y0, y1, r, r, 4f, r - 0.064f, true, bulge);

        /// <summary>Band round a torso shell from y0 to y1, <paramref name="proud"/> off its surface (belts, stripes, plates).</summary>
        static void BandOn(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float y0, float y1, float proud = 0.004f, int seg = 24, float bulge = 0f, float n = 6f)
        {
            float rx = 0f, rz = 0f;
            for (int k = 0; k <= 4; k++)
            {
                float y = Mathf.Lerp(y0, y1, k / 4f);
                rx = Mathf.Max(rx, Surf(rings, TV(0f, y, 0f), Vector3.right).x);
                rz = Mathf.Max(rz, Mathf.Max(Fz(rings, 0f, y), -Fz(rings, 0f, y, -1f)));
            }
            Band(b, Body, tone, seg, 0f, 0f, y0, y1, rx + proud, rz + proud, n, 0.014f + proud, false, bulge);
        }

        /// <summary>Ribbed crew collar round the neck (sits on the shoulder slope, top under the head at 1.35).</summary>
        static void RibCollar(KlocekWearBuilder b, WearTone tone, float rx = 0.135f, float rz = 0.12f, float top = 1.346f) =>
            Band(b, Body, tone, 16, 0f, 0.004f, 1.318f, top, rx, rz, 3.2f, 0.016f, false, 0.004f);

        /// <summary>
        /// Flat strip (lapel, tape, strap, placket) along <paramref name="p"/> lying on a surface with the outward normals
        /// <paramref name="nrm"/>: its back face 1 mm under the points, its face <paramref name="thick"/> above them,
        /// <paramref name="halfW"/> half widths per point (the last one repeats). Built as a slice of a wide wall so the
        /// section stays a true flat band whatever its width.
        /// </summary>
        static void FlatStrip(KlocekWearBuilder b, WearJoint joint, WearTone tone, IReadOnlyList<Vector3> p, IReadOnlyList<Vector3> nrm, float[] halfW, float thick, bool pair = false, int seg = 6)
        {
            const float R = 0.6f;
            var walls = new List<TRing>(p.Count);
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 t = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = Vector3.ProjectOnPlane(nrm[i], t).normalized;
                float w = halfW[Mathf.Min(i, halfW.Length - 1)];
                float half = w / R * Mathf.Rad2Deg;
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
            b.Loft(joint, tone, seg, list, pair);
        }

        /// <summary>Outward normal of the front (side 1) / back (side -1) of a shell at (x, y).</summary>
        static Vector3 FrontNormal(IReadOnlyList<TRing> rings, float x, float y, float side = 1f)
        {
            const float e = 0.01f;
            Vector3 P(float px, float py) => TV(px, py, Fz(rings, px, py, side));
            Vector3 n = Vector3.Cross(P(x + e, y) - P(x - e, y), P(x, y + e) - P(x, y - e)).normalized;
            return n.z * side < 0f ? -n : n;
        }

        /// <summary>
        /// Flat strip lying on the front (side 1) or back (side -1) of a shell through the points (x, y) given (lapels,
        /// stripes, plackets, a tie); <paramref name="halfW"/> per point, <paramref name="halfT"/> half its thickness,
        /// <paramref name="lift"/> raises it (to lie on another detail).
        /// </summary>
        static void Strip(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, Vector2[] xy, float[] halfW, float halfT, float side = 1f, float lift = 0.001f)
        {
            var path = new Vector3[xy.Length];
            var nrm = new Vector3[xy.Length];
            for (int i = 0; i < xy.Length; i++)
            {
                nrm[i] = FrontNormal(rings, xy[i].x, xy[i].y, side);
                path[i] = TV(xy[i].x, xy[i].y, Fz(rings, xy[i].x, xy[i].y, side)) + nrm[i] * lift;
            }
            FlatStrip(b, Body, tone, path, nrm, halfW, halfT * 2f);
        }

        /// <summary>Strap over the shoulder at x: from y0 on the front over the top to y1 on the back (vest straps, braces, reflective tape).</summary>
        static void ShoulderStrap(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float x, float y0, float y1, float halfW, float halfT, float lift = 0.002f, bool pair = false)
        {
            var path = new List<Vector3> { TV(x, y0, Fz(rings, x, y0)) + FrontNormal(rings, x, y0) * lift };
            var nrm = new List<Vector3> { FrontNormal(rings, x, y0) };
            for (int d = 15; d <= 165; d += 25)
            {
                float a = d * Mathf.Deg2Rad;
                Vector3 dir = TV(0f, Mathf.Sin(a), Mathf.Cos(a));
                path.Add(Surf(rings, TV(x, 1.22f, 0f), dir, lift));
                nrm.Add(dir);
            }
            path.Add(TV(x, y1, Fz(rings, x, y1, -1f)) + FrontNormal(rings, x, y1, -1f) * lift);
            nrm.Add(FrontNormal(rings, x, y1, -1f));
            FlatStrip(b, Body, tone, path, nrm, new[] { halfW }, halfT * 2f, pair);
        }

        /// <summary>
        /// Turned-down collar lying on the shoulders: a flat band round the back of the neck outside the head's underside
        /// (x +-0.16, z +-0.14 at y 1.35), its ends running down to points on the chest at (tipX, tipY).
        /// <paramref name="from"/> = where the band starts on each side (degrees: -90 = at the spine, the two halves meet
        /// behind the neck; 0 = at the side of the neck, nothing shows from behind).
        /// </summary>
        static void ShirtCollar(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float tipX = 0.085f, float tipY = 1.255f, float halfW = 0.02f, float halfT = 0.0035f, float lift = 0.002f, float from = -90f)
        {
            var ring = TR(0f, 0.185f, 0.16f, 4f, 0f, -0.006f);
            var path = new List<Vector3>();
            var nrm = new List<Vector3>();
            for (int i = 0; i <= 4; i++)
            {
                Vector3 q = KlocekMeshBuilder.RingPoint(ring, Mathf.Lerp(from, 30f, i / 4f) * Mathf.Deg2Rad);
                Vector3 n = TV(q.x * 5f, 1f, q.z * 5f).normalized;
                path.Add(Surf(rings, TV(q.x * 0.85f, 1.26f, q.z * 0.85f), n, lift));
                nrm.Add(n);
            }
            path.Add(TV(0.125f, 1.31f, Fz(rings, 0.125f, 1.31f) + lift));
            nrm.Add(TV(0.2f, 0.5f, 1f).normalized);
            path.Add(TV(tipX, tipY, Fz(rings, tipX, tipY) + lift));
            nrm.Add(FrontNormal(rings, tipX, tipY));
            FlatStrip(b, Body, tone, path, nrm, new[] { halfW, halfW, halfW, halfW, halfW, halfW * 0.9f, halfW * 0.3f }, halfT * 2f, true);
        }

        /// <summary>
        /// Hood lying on the back: a soft pouch hanging between the shoulder blades and a thick rim round the back of the
        /// neck, both clear of the head (its underside is at y 1.35, back at z -0.20).
        /// </summary>
        static void HoodOnBack(KlocekWearBuilder b, WearTone tone, WearTone rim, IReadOnlyList<TRing> rings, float g = 0f)
        {
            float zb = Fz(rings, 0f, 1.2f, -1f);
            b.Ball(Body, tone, 0f, 1.205f, zb - 0.016f, 0.15f + g, 0.118f, 0.042f, 14, 5, 2.6f);
            // Rim: from the V at the throat up to the collar bone, then round the side to the spine on a rounded-box ring
            // that stays outside the head's underside (x +-0.16, z +-0.14 at y 1.35).
            var path = new List<Vector3>
            {
                TV(0.04f, 1.235f, Fz(rings, 0.04f, 1.235f) - 0.01f),
                TV(0.055f, 1.25f, Fz(rings, 0.055f, 1.25f) + 0.008f),
                TV(0.13f, 1.305f, Fz(rings, 0.13f, 1.305f) + 0.012f),
            };
            var ring = TR(1.334f, 0.2f + g, 0.178f + g, 4f, 0f, -0.012f);
            for (int i = 0; i <= 4; i++) path.Add(KlocekMeshBuilder.RingPoint(ring, Mathf.Lerp(32f, -90f, i / 4f) * Mathf.Deg2Rad));
            b.Tube(Body, rim, 7, new[] { 0.009f, 0.015f, 0.021f, 0.024f }, path.ToArray(), true, 0);
        }
    }
}
