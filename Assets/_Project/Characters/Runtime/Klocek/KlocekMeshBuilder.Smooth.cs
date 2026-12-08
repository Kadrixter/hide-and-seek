using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Smooth solids for the wardrobe (hats, helmets, horns, cables): a loft through a row of rings, each ring a
    /// superellipse (exponent 2 = ellipse, 4..8 = rounded box that hugs the Klocek head) with its own centre, radii
    /// and tilt. Normals are smooth across the surface; a ring given twice makes a crease (hard edge). The rings are
    /// walked with the solid on the left: up the outside of a shape = normals pointing out, so a closed profile
    /// (bottom centre -> out -> up -> in -> top centre) is a closed solid without see-through gaps.
    /// </summary>
    public sealed partial class KlocekMeshBuilder
    {
        /// <summary>One cross-section of a loft: centre, orientation (local Y = the axis), radii along local X / Z, exponent.</summary>
        public struct Ring
        {
            public Vector3 C;
            public Quaternion Rot;
            public float Rx, Rz, N;
            /// <summary>
            /// A wall instead of a full ring: only the angles A0..A1 (radians, 0 = local +X, counter-clockwise towards
            /// local +Z) of the outline, <see cref="Thick"/> deep towards the centre. The section is the closed band
            /// outer arc -> end -> inner arc -> end, so a loft of such rings is a solid C-shaped shell (helmet sides,
            /// visors, straps). Thick = 0 collapses the band to a line: the ring that closes the top / bottom of a wall.
            /// </summary>
            public bool Arc;
            public float A0, A1, Thick;

            public Ring(Vector3 c, float rx, float rz, float n = 2f)
            {
                C = c;
                Rot = Quaternion.identity;
                Rx = rx;
                Rz = rz;
                N = n;
                Arc = false;
                A0 = A1 = Thick = 0f;
            }

            public Ring(Vector3 c, Quaternion rot, float rx, float rz, float n = 2f)
            {
                C = c;
                Rot = rot;
                Rx = rx;
                Rz = rz;
                N = n;
                Arc = false;
                A0 = A1 = Thick = 0f;
            }

            /// <summary>The same ring as a wall over the angles <paramref name="a0"/>..<paramref name="a1"/> (degrees), <paramref name="thick"/> deep.</summary>
            public Ring Wall(float a0, float a1, float thick)
            {
                Ring r = this;
                r.Arc = true;
                r.A0 = a0 * Mathf.Deg2Rad;
                r.A1 = a1 * Mathf.Deg2Rad;
                r.Thick = Mathf.Max(0f, thick);
                return r;
            }
        }

        /// <summary>Mirror everything added while this is on in X (the left-side copy of a right-side part).</summary>
        public bool MirrorX;

        /// <summary>Point of a ring at angle <paramref name="a"/> (0 = local +X, 90 degrees = local +Z).</summary>
        public static Vector3 RingPoint(in Ring r, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            float rx = Mathf.Max(r.Rx, 0f), rz = Mathf.Max(r.Rz, 0f);
            if (rx < 1e-6f && rz < 1e-6f) return r.C;
            rx = Mathf.Max(rx, 1e-5f);
            rz = Mathf.Max(rz, 1e-5f);
            float n = Mathf.Max(r.N, 0.5f);
            // The angle is measured in the ring's own proportions (a flat strap keeps its corners instead of
            // collapsing into a diamond): unit superellipse first, then stretched to the radii.
            float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), n) + Mathf.Pow(Mathf.Abs(s), n), 1f / n);
            float rad = d > 1e-9f ? 1f / d : 0f;
            return r.C + r.Rot * new Vector3(rad * c * rx, 0f, rad * s * rz);
        }

        /// <summary>Vertex <paramref name="j"/> of <paramref name="seg"/> of a ring (full outline, or the band of a wall).</summary>
        static Vector3 RingVertex(in Ring r, int j, int seg)
        {
            j %= seg;
            if (!r.Arc) return RingPoint(r, j * Mathf.PI * 2f / seg);
            int h = seg / 2;
            if (j < h) return RingPoint(r, Mathf.Lerp(r.A0, r.A1, j / (float)(h - 1)));
            Ring inner = r;
            inner.Rx = Mathf.Max(0.0005f, r.Rx - r.Thick);
            inner.Rz = Mathf.Max(0.0005f, r.Rz - r.Thick);
            return RingPoint(inner, Mathf.Lerp(r.A1, r.A0, (j - h) / (float)(seg - h - 1)));
        }

        /// <summary>
        /// Surface through <paramref name="rings"/> with <paramref name="seg"/> segments around, colour <paramref name="uv"/>.
        /// <paramref name="flip"/> turns it inside out (an inner wall); <paramref name="warp"/> moves the finished points
        /// (bends, dents) before the normals are taken.
        /// </summary>
        public void Loft(IReadOnlyList<Ring> rings, int seg, Vector2 uv, bool flip = false, Func<Vector3, Vector3> warp = null)
        {
            int rows = rings.Count, cols = seg + 1;
            if (rows < 2 || seg < 3) return;
            var p = new Vector3[rows * cols];
            var pole = new bool[rows];
            float maxPerimeter = 0f;
            for (int i = 0; i < rows; i++)
            {
                Ring r = rings[i];
                pole[i] = !r.Arc && r.Rx < 1e-6f && r.Rz < 1e-6f;
                for (int j = 0; j < cols; j++)
                {
                    Vector3 q = RingVertex(r, j, seg);
                    p[i * cols + j] = warp != null ? warp(q) : q;
                }
                float per = 0f;
                for (int j = 0; j < seg; j++) per += Vector3.Distance(p[i * cols + j], p[i * cols + j + 1]);
                maxPerimeter = Mathf.Max(maxPerimeter, per);
            }

            // Pattern coordinates: whole repeats around (the seam matches), arc length along.
            float repeats = Mathf.Max(1f, Mathf.Round(maxPerimeter * paintDensity));
            var along = new float[rows];
            for (int i = 1; i < rows; i++)
            {
                float d = 0f;
                for (int j = 0; j < seg; j += Mathf.Max(1, seg / 8)) d = Mathf.Max(d, Vector3.Distance(p[i * cols + j], p[(i - 1) * cols + j]));
                along[i] = along[i - 1] + d;
            }

            // Smooth normals: area-weighted face normals gathered per point (seam column and poles welded).
            var nrm = new Vector3[rows * cols];
            var tris = new List<int>(seg * (rows - 1) * 6);
            for (int i = 0; i + 1 < rows; i++)
            for (int j = 0; j < seg; j++)
            {
                int a = i * cols + j, b = a + 1, d = a + cols, c = d + 1;
                // Facing = d(along) x d(around); Unity's front face (v0, v1, v2) looks along (v1 - v0) x (v2 - v0).
                AddTri(p, nrm, tris, a, d, c, flip);
                AddTri(p, nrm, tris, a, c, b, flip);
            }
            for (int i = 0; i < rows; i++)
            {
                Vector3 seam = nrm[i * cols] + nrm[i * cols + seg];
                nrm[i * cols] = nrm[i * cols + seg] = seam;
                if (!pole[i]) continue;
                Vector3 sum = Vector3.zero;
                for (int j = 0; j < cols; j++) sum += nrm[i * cols + j];
                for (int j = 0; j < cols; j++) nrm[i * cols + j] = sum;
            }

            int start = vertices.Count;
            Vector2 second = paintSecond ?? uv;
            for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
            {
                Vector3 v = p[i * cols + j], n = nrm[i * cols + j];
                n = n.sqrMagnitude > 1e-16f ? n.normalized : Vector3.up;
                if (MirrorX)
                {
                    v.x = -v.x;
                    n.x = -n.x;
                }
                vertices.Add(v);
                normals.Add(n);
                uvs.Add(uv);
                pats.Add(new Vector3(j / (float)seg * repeats, along[i] * paintDensity, paintPattern));
                uvs2.Add(second);
            }
            for (int t = 0; t < tris.Count; t += 3)
            {
                triangles.Add(start + tris[t]);
                triangles.Add(start + tris[t + (MirrorX ? 2 : 1)]);
                triangles.Add(start + tris[t + (MirrorX ? 1 : 2)]);
            }
        }

        static void AddTri(Vector3[] p, Vector3[] nrm, List<int> tris, int a, int b, int c, bool flip)
        {
            Vector3 n = Vector3.Cross(p[b] - p[a], p[c] - p[a]);
            if (n.sqrMagnitude < 1e-18f) return; // degenerate (a pole or a doubled ring)
            if (flip) n = -n;
            nrm[a] += n;
            nrm[b] += n;
            nrm[c] += n;
            tris.Add(a);
            tris.Add(flip ? c : b);
            tris.Add(flip ? b : c);
        }

        /// <summary>
        /// Round tube along <paramref name="path"/>; <paramref name="radii"/> are spread evenly over its length (one value =
        /// constant). <paramref name="cap"/>: 0 = open ends, 1 = flat, 2 = rounded. <paramref name="squash"/> flattens the
        /// section: the radius along <paramref name="side"/> (a direction across the path, e.g. the width of a strap) is
        /// the given radius times squash; without a side the squashed axis is arbitrary.
        /// </summary>
        public void Tube(IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, Vector2 uv, int cap = 2, float squash = 1f, float n = 2f, Vector3? side = null)
        {
            int k = path.Count;
            if (k < 2) return;
            var rings = new List<Ring>(k + 8);
            var tan = new Vector3[k];
            for (int i = 0; i < k; i++)
            {
                Vector3 t = path[Mathf.Min(i + 1, k - 1)] - path[Mathf.Max(i - 1, 0)];
                tan[i] = t.sqrMagnitude > 1e-12f ? t.normalized : Vector3.up;
            }
            float Rad(int i)
            {
                if (radii.Count == 1) return radii[0];
                float f = i / (float)(k - 1) * (radii.Count - 1);
                int a = Mathf.Min((int)f, radii.Count - 2);
                return Mathf.Lerp(radii[a], radii[a + 1], f - a);
            }
            // Parallel transport of the section frame along the path (no twisting).
            var rot = new Quaternion[k];
            rot[0] = Quaternion.FromToRotation(Vector3.up, tan[0]);
            if (side.HasValue)
            {
                Vector3 z = Vector3.ProjectOnPlane(side.Value, tan[0]);
                if (z.sqrMagnitude > 1e-10f) rot[0] = Quaternion.LookRotation(z.normalized, tan[0]);
            }
            for (int i = 1; i < k; i++) rot[i] = Quaternion.FromToRotation(tan[i - 1], tan[i]) * rot[i - 1];

            void CapRings(int i, bool start)
            {
                float r = Rad(i);
                Vector3 dir = start ? -tan[i] : tan[i];
                if (cap == 1)
                {
                    var edge = new Ring(path[i], rot[i], r, r * squash, n);
                    var mid = new Ring(path[i], rot[i], 0f, 0f, n);
                    if (start) { rings.Add(mid); rings.Add(edge); }
                    else { rings.Add(edge); rings.Add(mid); }
                }
                else if (cap == 2)
                {
                    // Quarter circle in three steps.
                    var list = new List<Ring>(3);
                    for (int s = 1; s <= 3; s++)
                    {
                        float a = s / 3f * Mathf.PI * 0.5f;
                        float rr = r * Mathf.Cos(a);
                        list.Add(new Ring(path[i] + dir * (r * Mathf.Min(1f, squash + 0.25f) * Mathf.Sin(a)), rot[i], s == 3 ? 0f : rr, s == 3 ? 0f : rr * squash, n));
                    }
                    if (start) for (int s = list.Count - 1; s >= 0; s--) rings.Add(list[s]);
                    else rings.AddRange(list);
                }
            }

            CapRings(0, true);
            for (int i = 0; i < k; i++) rings.Add(new Ring(path[i], rot[i], Rad(i), Rad(i) * squash, n));
            CapRings(k - 1, false);
            Loft(rings, sides, uv);
        }

        /// <summary>Ellipsoid (exponent <paramref name="n"/> = 2) or a rounded block (higher n) round <paramref name="c"/>.</summary>
        public void Ball(Vector3 c, Vector3 radii, int seg, int rows, Vector2 uv, float n = 2f, Quaternion? rot = null)
        {
            var q = rot ?? Quaternion.identity;
            var rings = new List<Ring>(rows + 1);
            for (int i = 0; i <= rows; i++)
            {
                float a = -Mathf.PI * 0.5f + Mathf.PI * i / rows;
                float k = i == 0 || i == rows ? 0f : Mathf.Cos(a);
                rings.Add(new Ring(c + q * new Vector3(0f, radii.y * Mathf.Sin(a), 0f), q, radii.x * k, radii.z * k, n));
            }
            Loft(rings, seg, uv);
        }
    }
}
