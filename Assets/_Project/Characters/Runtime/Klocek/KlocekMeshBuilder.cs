using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Collects bevelled boxes into one mesh. A box has 6 flat faces, 12 bevel strips and 8 corner triangles
    /// (44 triangles); every vertex keeps the normal of the flat face it belongs to, so the faces stay flat and the
    /// bevels shade as rounded edges. Colour comes from the UV: one point of the palette atlas per box
    /// (<see cref="KlocekPalette"/>; two for a box cut at a height into two colours), or pictures projected straight
    /// onto the four sides (<see cref="SidePictures"/>).
    /// </summary>
    public sealed partial class KlocekMeshBuilder
    {
        /// <summary>
        /// Atlas rectangles shown on the sides of a box, each projected along its axis over the whole width / height of
        /// the box and laid out as a viewer facing that side sees it (Minecraft head layout: the front picture's left is
        /// the box's +X, the right side's left is the back). Front and back also take the bevels of the vertical edges.
        /// </summary>
        public struct SidePictures
        {
            public Rect? Front, Right, Back, Left;
        }

        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector3> normals = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<int> triangles = new List<int>();
        // Wearables only (KlocekWear shader): uv1 = pattern coordinates in tiles + the pattern index, uv2 = the second
        // colour of a two-colour pattern. Body meshes never paint and leave these channels out.
        readonly List<Vector3> pats = new List<Vector3>();
        readonly List<Vector2> uvs2 = new List<Vector2>();
        bool painted;
        int paintPattern;
        float paintDensity = 8f;
        Vector2? paintSecond;

        /// <summary>
        /// Surface pattern of everything added from now on: <paramref name="pattern"/> = a <see cref="WearTex"/> slice,
        /// <paramref name="tilesPerMetre"/> = how often it repeats, <paramref name="second"/> = atlas point of the second
        /// colour of two-colour patterns (null = the shape's own colour).
        /// </summary>
        public void Paint(int pattern, float tilesPerMetre, Vector2? second)
        {
            painted = true;
            paintPattern = pattern;
            paintDensity = tilesPerMetre;
            paintSecond = second;
        }

        /// <summary>Pattern coordinates of a box vertex: projected along the axis of the face it belongs to.</summary>
        Vector3 BoxPattern(Vector3 p, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            Vector2 q = ax >= ay && ax >= az ? new Vector2(p.z, p.y) : ay >= az ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
            return new Vector3(q.x * paintDensity, q.y * paintDensity, paintPattern);
        }

        // Two-colour box being built: polygons are cut at the height cutY, the part below takes cutUv.
        bool cut;
        float cutY;
        Vector2 cutUv;

        public int TriangleCount => triangles.Count / 3;
        /// <summary>The raw mesh data so far (the z-fighting check).</summary>
        public IReadOnlyList<Vector3> Vertices => vertices;
        public IReadOnlyList<Vector3> Normals => normals;
        public IReadOnlyList<int> Triangles => triangles;

        /// <summary>Box in one flat colour (<paramref name="uv"/> = a point of the atlas).</summary>
        public void Box(Vector3 center, Vector3 size, float bevel, Vector2 uv) => Box(center, size, bevel, uv, default(SidePictures), false);

        /// <summary>
        /// One box in two flat colours: everything below the height <paramref name="splitY"/> (in the space of
        /// <paramref name="center"/>) takes <paramref name="uvBelow"/>. The sides are cut along that line, so the colour
        /// edge is sharp while the surface stays one piece: no bevel, groove or step between the two parts.
        /// </summary>
        public void Box(Vector3 center, Vector3 size, float bevel, Vector2 uv, Vector2 uvBelow, float splitY)
        {
            cut = true;
            cutY = splitY;
            cutUv = uvBelow;
            Box(center, size, bevel, uv, default(SidePictures), false);
            cut = false;
        }

        /// <summary>
        /// Box in the colour <paramref name="uv"/> with <paramref name="pictures"/> on its sides.
        /// <paramref name="frontOnly"/> = only the front (+Z face, its four bevels and corners) is built: a shell to lay
        /// over the front of another box.
        /// </summary>
        public void Box(Vector3 center, Vector3 size, float bevel, Vector2 uv, SidePictures pictures, bool frontOnly)
        {
            Vector3 h = size * 0.5f;
            float b = Mathf.Clamp(bevel, 0.001f, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.95f);
            var s = new int[3];

            // Vertex of the corner with signs s that lies on the flat face of the given axis.
            Vector3 P(int axis, int s0, int s1, int s2) => center + new Vector3(
                s0 * (axis == 0 ? h.x : h.x - b), s1 * (axis == 1 ? h.y : h.y - b), s2 * (axis == 2 ? h.z : h.z - b));
            Vector3 N(int axis, int sign) => axis == 0 ? new Vector3(sign, 0f, 0f) : axis == 1 ? new Vector3(0f, sign, 0f) : new Vector3(0f, 0f, sign);
            Vector3 Pa(int axis) => P(axis, s[0], s[1], s[2]);

            const float eps = 0.0001f;
            // side: 0 = none (flat colour), 1 = front, 2 = right, 3 = back, 4 = left.
            Vector2 Uv(Vector3 p, int side, Vector2 flat)
            {
                Rect? rect = side == 1 ? pictures.Front : side == 2 ? pictures.Right : side == 3 ? pictures.Back : side == 4 ? pictures.Left : null;
                if (!rect.HasValue) return flat;
                Rect r = rect.Value;
                float u = side == 1 ? (center.x + h.x - p.x) / size.x
                    : side == 2 ? (p.z - (center.z - h.z)) / size.z
                    : side == 3 ? (p.x - (center.x - h.x)) / size.x
                    : (center.z + h.z - p.z) / size.z;
                float v = (p.y - (center.y - h.y)) / size.y;
                return new Vector2(r.xMin + r.width * Mathf.Clamp01(u), r.yMin + r.height * Mathf.Clamp01(v));
            }

            // One convex polygon; sum = its facing (the summed vertex normals), flat = its colour where no picture lies.
            void Emit(Vector3[] p, Vector3[] n, Vector3 sum, int side, Vector2 flat)
            {
                int start = vertices.Count;
                for (int i = 0; i < p.Length; i++)
                {
                    vertices.Add(p[i]);
                    normals.Add(n[i]);
                    Vector2 uv0 = Uv(p[i], side, flat);
                    uvs.Add(uv0);
                    pats.Add(BoxPattern(p[i], n[i]));
                    uvs2.Add(paintSecond ?? uv0);
                }
                // Fan, turned to face along the summed vertex normals (Unity: clockwise = front).
                for (int i = 1; i + 1 < p.Length; i++)
                {
                    bool flip = Vector3.Dot(Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]), sum) < 0f;
                    triangles.Add(start);
                    triangles.Add(start + (flip ? i + 1 : i));
                    triangles.Add(start + (flip ? i : i + 1));
                }
            }

            void Poly(Vector3[] p, Vector3[] n)
            {
                bool front = true, back = true, right = true, left = true;
                Vector3 sum = Vector3.zero;
                for (int i = 0; i < p.Length; i++)
                {
                    sum += n[i];
                    Vector3 d = p[i] - center;
                    if (d.z < h.z - b - eps) front = false;
                    if (d.z > -(h.z - b) + eps) back = false;
                    if (d.x < h.x - b - eps) right = false;
                    if (d.x > -(h.x - b) + eps) left = false;
                }
                if (frontOnly && !front) return;
                int side = front ? 1 : back ? 3 : right ? 2 : left ? 4 : 0;
                if (!cut)
                {
                    Emit(p, n, sum, side, uv);
                    return;
                }
                for (int half = 0; half < 2; half++)
                    if (Cut(p, n, cutY, half == 0, out var cp, out var cn)) Emit(cp, cn, sum, side, half == 0 ? uv : cutUv);
            }

            int[] ringA = { -1, 1, 1, -1 }, ringB = { -1, -1, 1, 1 };

            // Flat faces.
            for (int axis = 0; axis < 3; axis++)
            {
                int a = (axis + 1) % 3, c = (axis + 2) % 3;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var p = new Vector3[4];
                    var n = new Vector3[4];
                    for (int k = 0; k < 4; k++)
                    {
                        s[axis] = sign; s[a] = ringA[k]; s[c] = ringB[k];
                        p[k] = Pa(axis);
                        n[k] = N(axis, sign);
                    }
                    Poly(p, n);
                }
            }

            // Bevel strips: between the faces of axis a and axis c, running along the third axis.
            for (int a = 0; a < 3; a++)
            {
                int c = (a + 1) % 3, along = (a + 2) % 3;
                for (int sa = -1; sa <= 1; sa += 2)
                for (int sc = -1; sc <= 1; sc += 2)
                {
                    s[a] = sa; s[c] = sc;
                    var p = new Vector3[4];
                    var n = new Vector3[4];
                    s[along] = -1; p[0] = Pa(a); n[0] = N(a, sa);
                    s[along] = 1; p[1] = Pa(a); n[1] = N(a, sa);
                    p[2] = Pa(c); n[2] = N(c, sc);
                    s[along] = -1; p[3] = Pa(c); n[3] = N(c, sc);
                    Poly(p, n);
                }
            }

            // Corner triangles.
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                s[0] = sx; s[1] = sy; s[2] = sz;
                Poly(new[] { Pa(0), Pa(1), Pa(2) }, new[] { N(0, sx), N(1, sy), N(2, sz) });
            }
        }

        /// <summary>The part of a convex polygon above (or below) the height <paramref name="y"/>; false when none of it is there.</summary>
        static bool Cut(Vector3[] p, Vector3[] n, float y, bool above, out Vector3[] cp, out Vector3[] cn)
        {
            var lp = new List<Vector3>(p.Length + 2);
            var ln = new List<Vector3>(p.Length + 2);
            for (int i = 0; i < p.Length; i++)
            {
                int j = (i + 1) % p.Length;
                bool inI = above ? p[i].y >= y : p[i].y <= y;
                bool inJ = above ? p[j].y >= y : p[j].y <= y;
                if (inI)
                {
                    lp.Add(p[i]);
                    ln.Add(n[i]);
                }
                if (inI == inJ) continue;
                float t = (y - p[i].y) / (p[j].y - p[i].y);
                lp.Add(Vector3.Lerp(p[i], p[j], t));
                ln.Add(Vector3.Lerp(n[i], n[j], t).normalized);
            }
            cp = lp.ToArray();
            cn = ln.ToArray();
            return cp.Length >= 3;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            if (painted)
            {
                mesh.SetUVs(1, pats);
                mesh.SetUVs(2, uvs2);
            }
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(false);
            return mesh;
        }
    }
}
