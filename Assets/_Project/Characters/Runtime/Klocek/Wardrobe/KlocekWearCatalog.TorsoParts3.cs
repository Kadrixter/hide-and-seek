using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Torso pieces of items 1..8 (smooth cords, flat plates, zips, open wall panels) and the bodies of the hoodie (1) and
    /// the hi-vis vest (2).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static Vector2 P2(float x, float y) => new Vector2(x, y);

        static Vector3 CatRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float s) =>
            0.5f * (2f * p1 + (p2 - p0) * s + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (s * s) + (3f * p1 - p0 - 3f * p2 + p3) * (s * s * s));

        /// <summary>Smooth path through <paramref name="c"/> (Catmull-Rom), a point about every <paramref name="step"/> metres; radii follow.</summary>
        static Vector3[] Smooth(IReadOnlyList<Vector3> c, float step, IReadOnlyList<float> r, out float[] radii)
        {
            var pts = new List<Vector3>();
            var rad = new List<float>();
            for (int i = 0; i + 1 < c.Count; i++)
            {
                Vector3 p0 = c[Mathf.Max(i - 1, 0)], p1 = c[i], p2 = c[i + 1], p3 = c[Mathf.Min(i + 2, c.Count - 1)];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(p1, p2) / step));
                for (int k = 0; k < n; k++)
                {
                    pts.Add(CatRom(p0, p1, p2, p3, k / (float)n));
                    rad.Add(Mathf.Lerp(r[i], r[i + 1], k / (float)n));
                }
            }
            pts.Add(c[c.Count - 1]);
            rad.Add(r[c.Count - 1]);
            radii = rad.ToArray();
            return pts.ToArray();
        }

        /// <summary>
        /// <see cref="Strip"/> with a chosen section (seg 4 = a plain flat bar, the cheapest); <paramref name="wide"/> lays it
        /// as a <see cref="Plate"/> (flat however wide: shirt fronts, lapels).
        /// </summary>
        static void StripS(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, Vector2[] xy, float[] halfW, float halfT, float side = 1f, float lift = 0.001f, int seg = 4, bool wide = false, float step = 0f)
        {
            if (step > 0f)
            {
                // Extra points along the way, so the strip follows a curved surface instead of cutting under it.
                var q = new List<Vector2>();
                var w = new List<float>();
                for (int i = 0; i + 1 < xy.Length; i++)
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(xy[i], xy[i + 1]) / step));
                    float w0 = halfW[Mathf.Min(i, halfW.Length - 1)], w1 = halfW[Mathf.Min(i + 1, halfW.Length - 1)];
                    for (int k = 0; k < n; k++)
                    {
                        q.Add(Vector2.Lerp(xy[i], xy[i + 1], k / (float)n));
                        w.Add(Mathf.Lerp(w0, w1, k / (float)n));
                    }
                }
                q.Add(xy[xy.Length - 1]);
                w.Add(halfW[Mathf.Min(xy.Length - 1, halfW.Length - 1)]);
                xy = q.ToArray();
                halfW = w.ToArray();
            }
            var path = new Vector3[xy.Length];
            var nrm = new Vector3[xy.Length];
            for (int i = 0; i < xy.Length; i++)
            {
                nrm[i] = FrontNormal(rings, xy[i].x, xy[i].y, side);
                path[i] = TV(xy[i].x, xy[i].y, Fz(rings, xy[i].x, xy[i].y, side)) + nrm[i] * lift;
            }
            if (wide) Plate(b, Body, tone, path, nrm, halfW, halfT * 2f, false, seg);
            else FlatStrip(b, Body, tone, path, nrm, halfW, halfT * 2f, false, seg);
        }

        /// <summary>
        /// Wide flat plate along <paramref name="p"/> (like <see cref="FlatStrip"/>, but its face is a very wide arc, so it
        /// stays flat however wide it is): pockets, panels. Back face 1 mm under the points, face <paramref name="thick"/> above.
        /// </summary>
        static void Plate(KlocekWearBuilder b, WearJoint joint, WearTone tone, IReadOnlyList<Vector3> p, IReadOnlyList<Vector3> nrm, float[] halfW, float thick, bool pair = false, int seg = 4)
        {
            const float R = 4f;
            var walls = new List<TRing>(p.Count + 4);
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 t = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 n = Vector3.ProjectOnPlane(nrm[i], t).normalized;
                float half = halfW[Mathf.Min(i, halfW.Length - 1)] / R * Mathf.Rad2Deg;
                walls.Add(new TRing(p[i] + n * (thick - 0.001f - R), Quaternion.LookRotation(n, t), R, R, 2f).Wall(90f - half, 90f + half, thick));
            }
            WallLoftA(b, joint, tone, seg, walls, pair);
        }

        /// <summary>Solid through wall rings (<see cref="TRing.Wall"/>, each with its own angles), closed flat at both ends.</summary>
        static void WallLoftA(KlocekWearBuilder b, WearJoint joint, WearTone tone, int seg, IReadOnlyList<TRing> walls, bool pair = false)
        {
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

        /// <summary>Middle of the edge of a wall ring at its start (A0) or end (A1).</summary>
        static Vector3 WallEdge(TRing w, bool end)
        {
            w.Rx -= w.Thick * 0.5f;
            w.Rz -= w.Thick * 0.5f;
            return KlocekMeshBuilder.RingPoint(w, end ? w.A1 : w.A0);
        }

        /// <summary>Zip slider with its pull tab hanging under it, at (x, y) on a shell, <paramref name="lift"/> off it.</summary>
        static void Pull(KlocekWearBuilder b, IReadOnlyList<TRing> rings, Vector2 at, float lift, float side = 1f)
        {
            b.Tex(WearTex.Metal);
            float z = Fz(rings, at.x, at.y, side) + lift;
            Disc(b, WearTone.Silver, at.x, at.y, z, z + 0.006f, 0.0065f, 0.0095f, 8, 3f);
            Chip(b, Body, WearTone.Silver, TV(at.x, at.y - 0.021f, z + 0.0035f), 0.008f, 0.022f, 0.003f);
        }

        /// <summary>Small upright box facing forward (tabs, loops, clips): centre, width, height, depth; cheaper than a bevelled box.</summary>
        static void Chip(KlocekWearBuilder b, WearJoint joint, WearTone tone, Vector3 c, float w, float h, float d, bool pair = false)
        {
            float z = c.z - d * 0.5f + 0.001f;
            FlatStrip(b, joint, tone, new[] { TV(c.x, c.y - h * 0.5f, z), TV(c.x, c.y + h * 0.5f, z) }, new[] { Vector3.forward, Vector3.forward }, new[] { w * 0.5f }, d, pair, 4);
        }

        /// <summary>Zip along <paramref name="xy"/> on a shell: a tape, metal teeth on it and (pull >= 0) a slider at that point.</summary>
        static void Zip(KlocekWearBuilder b, IReadOnlyList<TRing> rings, Vector2[] xy, float lift = 0.001f, WearTone tape = WearTone.Dark, int pull = -1, float side = 1f, bool withTape = true)
        {
            if (withTape)
            {
                b.Tex(WearTex.Canvas, null, 0.4f);
                StripS(b, tape, rings, xy, new[] { 0.0085f }, 0.0015f, side, lift);
            }
            b.Tex(WearTex.StripesH, WearTone.Charcoal, 0.05f);
            StripS(b, WearTone.Silver, rings, xy, new[] { 0.0035f }, 0.002f, side, lift + (withTape ? 0.003f : 0f));
            if (pull >= 0) Pull(b, rings, xy[pull], lift + (withTape ? 0.007f : 0.004f), side);
        }

        /// <summary>Rounded frame facing forward (a buckle): outer half sizes rx / ry, bar width w, from z0 (back) to z1 (face).</summary>
        static void Frame(KlocekWearBuilder b, WearTone tone, float x, float y, float z0, float z1, float rx, float ry, float w, int seg = 12, float n = 5f)
        {
            TRing R(float z, float a, float c) => KlocekWearBuilder.Ring(x, y, z, a, c, n, 90f);
            b.Loft(Body, tone, seg, new[] { R(z0, rx, ry), R(z1, rx, ry), R(z1, rx - w, ry - w), R(z0, rx - w, ry - w), R(z0, rx, ry) });
        }

        static void Hoodie(KlocekWearBuilder b)
        {
            // Fleece hoodie: the hood lies down (a soft roll round the neck running into a pouch between the shoulder blades,
            // its dark lining showing in the mouth), drawstrings out of metal eyelets, kangaroo pocket, ribbed hem and cuffs.
            var t = TorsoRings(0.675f, 0.002f);
            b.Tex(WearTex.Cotton, null, 1.3f);
            TorsoShell(b, WearTone.Main, t, 20);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.088f);
            LowerSleeves(b, WearTone.Main, 0.81f, 0.083f);
            var roll = HoodDown(b, t, out var rr);

            // Kangaroo pocket: a flat trapezoid; the slanted openings are bound in rib with the dark inside next to the binding.
            float zp = Fz(t, 0f, 0.8f);
            var fw = new[] { Vector3.forward, Vector3.forward };
            b.Tex(WearTex.Cotton, null, 0.75f);
            Plate(b, Body, WearTone.Main, new[] { TV(0f, 0.722f, zp), TV(0f, 0.878f, zp) }, fw, new[] { 0.135f, 0.092f }, 0.007f);
            float face = zp + 0.006f;
            FlatStrip(b, Body, WearTone.Dark, new[] { TV(-0.07f, 0.871f, face), TV(0.07f, 0.871f, face) }, fw, new[] { 0.0022f }, 0.0028f, false, 4);
            Vector2 lo = P2(0.135f, 0.722f), hi = P2(0.092f, 0.878f), d = (hi - lo).normalized, inn = P2(-d.y, d.x);
            if (inn.x > 0f) inn = -inn;
            Vector3 At(Vector2 q, float off, float z) => TV(q.x + inn.x * off, q.y + inn.y * off, z);
            Vector2 a = Vector2.Lerp(lo, hi, 0.14f);
            b.Tex(WearTex.Cotton, null, 0.6f);
            FlatStrip(b, Body, WearTone.Deep, new[] { At(a, 0.013f, face), At(hi, 0.013f, face) }, fw, new[] { 0.0045f }, 0.0035f, true, 4);
            b.Tex(WearTex.Knit, null, 0.35f);
            FlatStrip(b, Body, WearTone.Dark, new[] { At(a, 0.001f, face), At(hi, 0.001f, face) }, fw, new[] { 0.0045f }, 0.0055f, true, 4);
            // 0.235 wide: at 0.231 its sides lay in the plane of the waist of the basketball shorts (flicker).
            Band(b, Body, WearTone.Dark, 20, 0f, 0f, 0.655f, 0.715f, 0.235f, 0.154f, 6f);
            Cuffs(b, WearTone.Dark, 0.77f, 0.83f, 0.085f);

            // Drawstrings out of metal eyelets on the front of the roll, hanging straight down, the right one longer.
            int k = 0;
            for (int i = 1; i < roll.Length; i++) if (roll[i].z > 0.05f && Mathf.Abs(roll[i].x - 0.05f) < Mathf.Abs(roll[k].x - 0.05f)) k = i;
            Vector3 e = roll[k] + Vector3.forward * (rr[k] - 0.001f);
            for (int s = -1; s <= 1; s += 2)
            {
                float ex = s * e.x, end = s > 0 ? 1.04f : 1.075f;
                b.Tex(WearTex.Metal);
                Disc(b, WearTone.Silver, ex, e.y, e.z - 0.004f, e.z + 0.002f, 0.0068f, 0.0068f, 10);
                Disc(b, WearTone.Charcoal, ex, e.y, e.z - 0.002f, e.z + 0.0045f, 0.0032f, 0.0032f, 8);
                var c = new List<Vector3> { TV(ex, e.y, e.z + 0.001f) };
                var r = new List<float> { 0.0038f };
                float y0 = e.y - 0.014f;
                for (float y = y0; y > end + 0.001f; y -= 0.03f)
                {
                    float f = Mathf.Clamp01((e.y - y) / 0.09f);
                    c.Add(TV(ex + s * 0.003f * (1f - (y - end) / (e.y - end)), y, Fz(t, ex, y) + Mathf.Lerp(e.z - Fz(t, ex, e.y) - 0.004f, 0.0065f, Mathf.SmoothStep(0f, 1f, f))));
                    r.Add(0.0038f);
                }
                c.Add(TV(ex + s * 0.003f, end, Fz(t, ex, end) + 0.0065f));
                r.Add(0.0038f);
                b.Tex(WearTex.Cotton, null, 0.3f);
                var cp = Smooth(c, 0.022f, r, out var cr);
                b.Tube(Body, WearTone.White, 8, cr, cp, false, 0);
                b.Tex(WearTex.Metal);
                b.Ball(Body, WearTone.Silver, ex + s * 0.003f, end - 0.008f, Fz(t, ex, end) + 0.0065f, 0.0052f, 0.013f, 0.0052f, 8, 3, 2.4f);
            }
        }

        /// <summary>
        /// Hood lying down: a pouch between the shoulder blades whose mouth (dark lining) opens up and back, framed by a soft
        /// roll that runs from the V under the throat over the collar bones and round the neck into the rim of the mouth.
        /// Everything stays under the head (y 1.35) or behind it. Returns the roll's path (right half) and its radii.
        /// </summary>
        static Vector3[] HoodDown(KlocekWearBuilder b, List<TRing> t, out float[] radii)
        {
            const float zc = -0.16f;
            TRing R(float y, float z, float rx, float rz, float pitch = 0f) => KlocekWearBuilder.Ring(0f, y, z, rx, rz, 2.6f, pitch);
            TRing rim = R(1.278f, zc, 0.13f, 0.055f, -42f);
            b.Tex(WearTex.Cotton, null, 1.3f);
            b.Loft(Body, WearTone.Main, 14, new[]
            {
                R(1.035f, zc + 0.012f, 0f, 0f), R(1.05f, zc + 0.004f, 0.035f, 0.03f), R(1.09f, zc, 0.085f, 0.052f),
                R(1.15f, zc, 0.13f, 0.066f), R(1.215f, zc, 0.15f, 0.068f, -12f), rim,
            });
            var seam = new List<Vector3>();
            foreach (var q in new[] { rim, R(1.215f, zc, 0.15f, 0.068f, -12f), R(1.15f, zc, 0.13f, 0.066f), R(1.09f, zc, 0.085f, 0.052f), R(1.05f, zc + 0.004f, 0.035f, 0.03f) })
                seam.Add(KlocekMeshBuilder.RingPoint(q, -90f * Mathf.Deg2Rad) + Vector3.forward * 0.0012f);
            b.Tex(WearTex.Cotton, null, 0.5f);
            b.Tube(Body, WearTone.Dark, 6, new[] { 0.003f }, seam.ToArray(), false, 1);
            b.Tex(WearTex.Cotton, null, 0.8f);
            b.Loft(Body, WearTone.Deep, 14, new[]
            {
                rim, R(1.27f, zc + 0.006f, 0.112f, 0.04f, -42f), R(1.232f, zc + 0.012f, 0.08f, 0.026f, -30f), R(1.195f, zc + 0.02f, 0f, 0f),
            });

            float F(float x, float y) => Fz(t, x, y);
            var c = new List<Vector3>
            {
                TV(0f, 1.178f, F(0f, 1.178f) + 0.005f), TV(0.014f, 1.181f, F(0.014f, 1.181f) + 0.006f),
                TV(0.04f, 1.203f, F(0.04f, 1.203f) + 0.009f), TV(0.072f, 1.24f, F(0.072f, 1.24f) + 0.011f),
                TV(0.104f, 1.274f, F(0.104f, 1.274f) + 0.011f), Over(t, 0.13f, 1.22f, 50f, 0.004f),
                Over(t, 0.152f, 1.22f, 95f, -0.002f), Over(t, 0.148f, 1.22f, 135f, 0.004f),
            };
            var r = new List<float> { 0.011f, 0.012f, 0.017f, 0.02f, 0.02f, 0.016f, 0.013f, 0.016f };
            for (int i = 0; i <= 3; i++)
            {
                c.Add(KlocekMeshBuilder.RingPoint(rim, -i * 30f * Mathf.Deg2Rad));
                r.Add(i == 0 ? 0.017f : 0.016f);
            }
            var path = Smooth(c, 0.06f, r, out radii);
            Debug.Log("[tri] rollpts " + path.Length);
            b.Tex(WearTex.Cotton, null, 1.3f);
            b.Tube(Body, WearTone.Main, 7, radii, path, true, 0);
            return path;
        }
    }
}
