using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Service props: the janitor's mop bucket (yellow tub on castors with a side-press wringer, murky water and a mop
    /// left standing in it) and the folding road barrier (two A-frame trestles with striped boards).
    /// </summary>
    internal sealed partial class PropFactory
    {
        /// <summary>Mop bucket, length along X (wringer at +X, pull handle at -X), pivot on the floor.</summary>
        public PropMesh MopBucket() => Get("MopBucket", (mb, pm) =>
        {
            var tub = M("Plastic_Yellow");
            var black = M("Plastic_Black");
            var grey = M("PM_DarkGrey");
            var steel = M("Metal_Steel");
            const float yb = 0.085f, yt = 0.42f, wall = 0.012f;
            // tub: outer wall, inner wall, rolled rim, bottom
            var oB = RRect(0.2f, 0.145f, 0.06f);
            var oT = RRect(0.25f, 0.18f, 0.075f);
            var iB = RRect(0.2f - wall, 0.145f - wall, 0.05f);
            var iT = RRect(0.25f - wall, 0.18f - wall, 0.065f);
            var rim = RRect(0.262f, 0.192f, 0.08f);
            Band(mb, oB, yb, oT, yt, tub, 1f);
            Band(mb, iB, yb + 0.02f, iT, yt, tub, -1f);
            Band(mb, rim, yt + 0.012f, iT, yt, tub, 1f, true);
            Band(mb, rim, yt - 0.02f, rim, yt + 0.012f, tub, 1f);
            Band(mb, oT, yt - 0.02f, rim, yt - 0.02f, tub, -1f, true);
            Cap(mb, oB, yb, Vector3.down, tub);
            // murky water two thirds up (hides the floor of the tub and most of the mop head)
            float yw = yb + 0.02f + (yt - yb - 0.02f) * 0.55f;
            Cap(mb, Lerp(iB, iT, 0.55f), yw, Vector3.up, M("Water_Murky"));
            // ribs on the long sides
            foreach (float z in new[] { -1f, 1f })
                foreach (float x in new[] { -0.12f, 0f, 0.12f })
                    mb.Box(new Vector3(x, (yb + yt) * 0.5f, z * 0.163f), new Vector3(0.018f, yt - yb - 0.06f, 0.03f), tub, Quaternion.Euler(z * 6f, 0f, 0f));
            // castors under the corners
            foreach (float x in new[] { -0.16f, 0.16f })
                foreach (float z in new[] { -0.105f, 0.105f })
                {
                    mb.Box(new Vector3(x, yb - 0.008f, z), new Vector3(0.05f, 0.016f, 0.05f), grey);
                    mb.Box(new Vector3(x, 0.05f, z + 0.016f), new Vector3(0.036f, 0.04f, 0.006f), grey);
                    mb.Box(new Vector3(x, 0.05f, z - 0.016f), new Vector3(0.036f, 0.04f, 0.006f), grey);
                    mb.Cylinder(new Vector3(x, 0.033f, z - 0.012f), new Vector3(x, 0.033f, z + 0.012f), 0.033f, 12, black);
                }
            // pull handle at -X: two arms out of the rim and a bar
            foreach (float z in new[] { -0.1f, 0.1f })
                mb.Cylinder(new Vector3(-0.255f, yt - 0.01f, z), new Vector3(-0.33f, yt + 0.03f, z), 0.008f, 8, steel);
            mb.Cylinder(new Vector3(-0.33f, yt + 0.03f, -0.11f), new Vector3(-0.33f, yt + 0.03f, 0.11f), 0.011f, 10, black);
            // side-press wringer sitting on the rim at +X: two cheeks, back plate, funnel, the press plate and the lever
            const float wx0 = 0.06f, wx1 = 0.25f, wy0 = yt + 0.012f, wy1 = yt + 0.24f;
            foreach (float z in new[] { -0.178f, 0.178f })
                mb.Box(new Vector3((wx0 + wx1) * 0.5f, (wy0 + wy1) * 0.5f, z), new Vector3(wx1 - wx0, wy1 - wy0, 0.018f), grey);
            mb.Box(new Vector3(wx1 - 0.01f, (wy0 + wy1) * 0.5f, 0f), new Vector3(0.02f, wy1 - wy0, 0.356f), grey);
            mb.Box(new Vector3(wx0 + 0.035f, wy0 + 0.03f, 0f), new Vector3(0.09f, 0.012f, 0.33f), grey, Quaternion.Euler(0f, 0f, -35f));
            mb.Box(new Vector3(wx0 + 0.02f, wy0 + 0.1f, 0f), new Vector3(0.016f, 0.16f, 0.3f), grey, Quaternion.Euler(0f, 0f, 8f));
            mb.Cylinder(new Vector3(wx1 - 0.02f, wy1 - 0.02f, -0.2f), new Vector3(wx1 - 0.02f, wy1 - 0.02f, 0.2f), 0.012f, 10, steel);
            var lv0 = new Vector3(wx1 - 0.02f, wy1 - 0.02f, 0.196f);
            var lv1 = new Vector3(wx1 - 0.05f, wy1 + 0.45f, 0.196f);
            mb.Cylinder(lv0, lv1, 0.012f, 8, steel);
            mb.Cylinder(lv0 + new Vector3(0f, 0f, -0.392f), lv1 + new Vector3(0f, 0f, -0.392f), 0.012f, 8, steel);
            mb.Cylinder(lv1 + new Vector3(0f, 0f, 0.01f), lv1 + new Vector3(0f, 0f, -0.402f), 0.017f, 10, black);
            // the mop, left squeezed in the wringer: head clamp in the press basket, cotton strands hanging from it
            // down into the murky water, the aluminium stick leaning back over the tub
            var clamp = new Vector3(0.14f, wy0 + 0.13f, 0.01f);
            var top = new Vector3(-0.3f, 1.38f, 0.07f);
            var along = (top - clamp).normalized;
            mb.Cylinder(clamp, top, 0.012f, 10, M("Metal_Galvanized"));
            mb.Cylinder(top - along * 0.16f, top + along * 0.005f, 0.015f, 10, black);
            mb.Cylinder(top + along * 0.005f, top + along * 0.02f, 0.006f, 6, black);
            mb.Box(clamp, new Vector3(0.05f, 0.035f, 0.12f), black, Quaternion.Euler(0f, 0f, 20f));
            var rnd = new System.Random(6151);
            var strand = M("Mop_Strands");
            for (int i = 0; i < 44; i++)
            {
                float zz = -0.05f + 0.1f * (i % 11) / 10f + ((float)rnd.NextDouble() - 0.5f) * 0.01f;
                float xx = (i / 11 - 1.5f) * 0.012f;
                var p0 = clamp + new Vector3(xx, -0.015f, zz);
                // squeezed bundle in the basket, then fanning out a little below the rim and into the water
                var p1 = new Vector3(0.12f + xx * 0.6f, wy0 - 0.02f, zz * 0.8f);
                var p2 = p1 + new Vector3(-0.02f - (float)rnd.NextDouble() * 0.05f, -0.06f - (float)rnd.NextDouble() * 0.03f, zz * 0.9f);
                var p3 = new Vector3(p2.x - (float)rnd.NextDouble() * 0.04f, yw - 0.02f, p2.z * 1.15f);
                mb.Cylinder(p0, p1, 0.008f, 5, strand, false);
                mb.Cylinder(p1, p2, 0.008f, 5, strand, false);
                mb.Cylinder(p2, p3, 0.008f, 5, strand, false);
            }
            pm.Colliders.Add(B(new Vector3(0f, (yt + 0.24f) * 0.5f, 0f), new Vector3(0.62f, yt + 0.24f, 0.4f)));
        });

        /// <summary>Folding road barrier 1.5 m along X: two A-frame trestles, two striped boards on the -Z face.</summary>
        public PropMesh RoadBarrier() => Get("Barrier", (mb, pm) =>
        {
            var hz = M("Hazard");
            var frame = M("PM_DarkGrey");
            var steel = M("Metal_Steel");
            const float top = 1.02f, spread = 0.3f, tube = 0.035f;
            foreach (float x in new[] { -0.66f, 0.66f })
            {
                var hinge = new Vector3(x, top, 0f);
                foreach (float s in new[] { -1f, 1f })
                {
                    var foot = new Vector3(x, 0f, s * spread);
                    var d = (hinge - foot).normalized;
                    mb.Box((hinge + foot) * 0.5f, new Vector3(tube, (hinge - foot).magnitude, tube), frame, Quaternion.FromToRotation(Vector3.up, d));
                    mb.Box(foot + new Vector3(0f, 0.015f, 0f), new Vector3(0.06f, 0.03f, 0.09f), M("Rubber"));
                }
                // hinge pin and the strap that keeps the legs from spreading
                mb.Cylinder(hinge + new Vector3(-0.035f, 0.005f, 0f), hinge + new Vector3(0.035f, 0.005f, 0f), 0.022f, 12, steel);
                float ys = 0.32f, zs = spread * (1f - ys / top);
                mb.Box(new Vector3(x, ys, 0f), new Vector3(0.012f, 0.025f, zs * 2f), M("Plastic_Black"));
            }
            // boards follow the plane of the front legs (-Z)
            float tilt = Mathf.Atan2(spread, top) * Mathf.Rad2Deg;
            var rot = Quaternion.Euler(tilt, 0f, 0f);
            foreach (float y in new[] { 0.48f, 0.86f })
            {
                var onLeg = new Vector3(0f, y, -spread * (1f - y / top));
                var c = onLeg + rot * new Vector3(0f, 0f, -tube * 0.5f - 0.013f);
                mb.Box(c, new Vector3(1.55f, 0.2f, 0.026f), hz, rot);
                foreach (float x in new[] { -0.66f, 0.66f })
                    mb.Cylinder(c + rot * new Vector3(x, 0f, -0.013f), c + rot * new Vector3(x, 0f, -0.02f), 0.012f, 8, steel);
            }
            pm.Colliders.Add(B(new Vector3(0f, top * 0.5f, 0f), new Vector3(1.6f, top, spread * 2f + 0.1f)));
        });

        // ------------------------------------------------------------------ rounded tub helpers

        private const int CornerSegs = 5;

        /// <summary>Rounded rectangle outline (half sizes, corner radius): points and outward normals in XZ.</summary>
        private static List<(Vector2 p, Vector2 n)> RRect(float hx, float hz, float r)
        {
            var pts = new List<(Vector2, Vector2)>();
            var centres = new[] { new Vector2(hx - r, hz - r), new Vector2(-hx + r, hz - r), new Vector2(-hx + r, -hz + r), new Vector2(hx - r, -hz + r) };
            for (int k = 0; k < 4; k++)
                for (int s = 0; s <= CornerSegs; s++)
                {
                    float a = (k * 90f + s * 90f / CornerSegs) * Mathf.Deg2Rad;
                    var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    pts.Add((centres[k] + n * r, n));
                }
            return pts;
        }

        private static List<(Vector2 p, Vector2 n)> Lerp(List<(Vector2 p, Vector2 n)> a, List<(Vector2 p, Vector2 n)> b, float t)
        {
            var r = new List<(Vector2, Vector2)>(a.Count);
            for (int i = 0; i < a.Count; i++) r.Add((Vector2.Lerp(a[i].p, b[i].p, t), a[i].n));
            return r;
        }

        /// <summary>Wall between two outlines; <paramref name="side"/> 1 = faces outwards, -1 = inwards; flat = faces up.</summary>
        private static void Band(MeshBuilder mb, List<(Vector2 p, Vector2 n)> lo, float y0, List<(Vector2 p, Vector2 n)> hi, float y1,
            Material m, float side, bool flat = false)
        {
            for (int i = 0; i < lo.Count; i++)
            {
                int j = (i + 1) % lo.Count;
                Vector3 N(Vector2 n) => flat ? Vector3.up * side : new Vector3(n.x, 0f, n.y) * side;
                mb.Quad(new Vector3(lo[i].p.x, y0, lo[i].p.y), new Vector3(lo[j].p.x, y0, lo[j].p.y),
                    new Vector3(hi[j].p.x, y1, hi[j].p.y), new Vector3(hi[i].p.x, y1, hi[i].p.y),
                    N(lo[i].n), N(lo[j].n), N(hi[j].n), N(hi[i].n), m);
            }
        }

        /// <summary>Flat fan over an outline at height y.</summary>
        private static void Cap(MeshBuilder mb, List<(Vector2 p, Vector2 n)> o, float y, Vector3 n, Material m)
        {
            var c = new Vector3(0f, y, 0f);
            for (int i = 0; i < o.Count; i++)
            {
                int j = (i + 1) % o.Count;
                mb.Tri(c, new Vector3(o[i].p.x, y, o[i].p.y), new Vector3(o[j].p.x, y, o[j].p.y), n, n, n, m);
            }
        }
    }
}
