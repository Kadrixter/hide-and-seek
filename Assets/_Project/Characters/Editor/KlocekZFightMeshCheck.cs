using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// Z-fighting check on the real triangles of the wardrobe (smooth shapes included), menu
    /// "Tools/Klocek/Sprawdz Z-fighting (siatki)" or -executeMethod HideAndSeek.Characters.Editor.KlocekZFightMeshCheck.Run
    /// -zfout FILE [-zfslot Head|Torso|Legs|Feet] [-zfcross 0]. Two triangles of two different shapes fight when they
    /// look the same way, lie within <see cref="Eps"/> of one plane and overlap by more than <see cref="MinOverlap"/>.
    /// Checked: every item against the body and against itself, and (unless -zfcross 0) every pair of items of two slots.
    /// </summary>
    public static class KlocekZFightMeshCheck
    {
        public const float Eps = 0.001f, MinOverlap = 0.004f, MinNormalDot = 0.9995f;

        sealed class Shape
        {
            public string Name;
            public int Tone, Tex; // tone -1 = body
            public Vector3[] P; // 3 per triangle
            public Vector3[] N; // 1 per triangle
            public Bounds[] TB;
            public Bounds B;
        }

        static Shape Make(string name, int tone, int tex, IReadOnlyList<Vector3> verts, IReadOnlyList<int> tris, int triStart, int triCount, Vector3 offset)
        {
            var p = new List<Vector3>(triCount * 3);
            var n = new List<Vector3>(triCount);
            var tb = new List<Bounds>(triCount);
            var all = new Bounds();
            bool any = false;
            for (int t = triStart; t < triStart + triCount; t++)
            {
                Vector3 a = verts[tris[t * 3]] + offset, b = verts[tris[t * 3 + 1]] + offset, c = verts[tris[t * 3 + 2]] + offset;
                Vector3 nn = Vector3.Cross(b - a, c - a);
                if (nn.sqrMagnitude < 1e-12f) continue; // degenerate (poles)
                p.Add(a); p.Add(b); p.Add(c);
                n.Add(nn.normalized);
                var bb = new Bounds(a, Vector3.zero);
                bb.Encapsulate(b);
                bb.Encapsulate(c);
                bb.Expand(Eps * 2f);
                tb.Add(bb);
                if (!any) { all = bb; any = true; } else all.Encapsulate(bb);
            }
            return new Shape { Name = name, Tone = tone, Tex = tex, P = p.ToArray(), N = n.ToArray(), TB = tb.ToArray(), B = all };
        }

        static List<Shape> Body()
        {
            var l = new List<Shape>();
            void Add(string n, KlocekShape.Box b, bool pair)
            {
                var m = new KlocekMeshBuilder();
                m.Box(b.Center, b.Size, b.Bevel, Vector2.zero);
                l.Add(Make(n, -1, 0, m.Vertices, m.Triangles, 0, m.TriangleCount, Vector3.zero));
                if (!pair) return;
                m = new KlocekMeshBuilder();
                m.Box(b.Mirrored.Center, b.Size, b.Bevel, Vector2.zero);
                l.Add(Make(n + "L", -1, 0, m.Vertices, m.Triangles, 0, m.TriangleCount, Vector3.zero));
            }
            Add("Torso", KlocekShape.Torso, false);
            Add("Neck", KlocekShape.Neck, false);
            Add("Pelvis", KlocekShape.Pelvis, false);
            Add("UpperLeg", KlocekShape.UpperLeg, true);
            Add("LowerLeg", KlocekShape.LowerLeg, true);
            Add("Knee", KlocekShape.Knee, true);
            Add("Shoe", KlocekShape.Shoe, true);
            Add("UpperArm", KlocekShape.UpperArm, true);
            Add("LowerArm", KlocekShape.LowerArm, true);
            Add("Elbow", KlocekShape.Elbow, true);
            Add("Head", KlocekShape.Head, false);
            return l;
        }

        static readonly Dictionary<int, List<Shape>> Items = new Dictionary<int, List<Shape>>();

        static List<Shape> Of(WearSlot slot, int item)
        {
            int key = (int)slot * 64 + item;
            if (Items.TryGetValue(key, out var l)) return l;
            l = new List<Shape>();
            var raw = KlocekWearCatalog.BuildRaw(slot, item);
            if (raw != null)
            {
                int k = 0;
                foreach (var s in raw.Shapes)
                {
                    var part = raw.Part(s.Joint);
                    var sh = Make($"{slot}{item}#{k++}:{s.Kind}:{s.Joint}:{s.Tone}", (int)s.Tone, (int)s.Tex, part.Vertices, part.Triangles, s.TriStart, s.TriCount, KlocekWearBuilder.Origin(s.Joint));
                    if (sh.N.Length > 0) l.Add(sh);
                }
            }
            Items[key] = l;
            return l;
        }

        /// <summary>Trousers as worn over a top: their torso part (bib, braces) stretched like KlocekDresser does.</summary>
        static List<Shape> Fitted(List<Shape> l, Vector3 scale)
        {
            var r = new List<Shape>(l.Count);
            Vector3 o = KlocekWearBuilder.Origin(WearJoint.Body);
            foreach (var s in l)
            {
                if (!s.Name.Contains(":Body:")) { r.Add(s); continue; }
                var p = new Vector3[s.P.Length];
                for (int i = 0; i < p.Length; i++) p[i] = o + Vector3.Scale(s.P[i] - o, scale);
                var tris = new int[p.Length];
                for (int i = 0; i < tris.Length; i++) tris[i] = i;
                r.Add(Make(s.Name, s.Tone, s.Tex, p, tris, 0, p.Length / 3, Vector3.zero));
            }
            return r;
        }

        /// <summary>How deep two coplanar triangles overlap (the smallest separating-axis overlap; &lt;= 0 = apart).</summary>
        static float Overlap(Vector3 n, Vector3 a0, Vector3 a1, Vector3 a2, Vector3 b0, Vector3 b1, Vector3 b2)
        {
            Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(n, u);
            var a = new[] { new Vector2(Vector3.Dot(a0, u), Vector3.Dot(a0, v)), new Vector2(Vector3.Dot(a1, u), Vector3.Dot(a1, v)), new Vector2(Vector3.Dot(a2, u), Vector3.Dot(a2, v)) };
            var b = new[] { new Vector2(Vector3.Dot(b0, u), Vector3.Dot(b0, v)), new Vector2(Vector3.Dot(b1, u), Vector3.Dot(b1, v)), new Vector2(Vector3.Dot(b2, u), Vector3.Dot(b2, v)) };
            float best = float.MaxValue;
            for (int pass = 0; pass < 2; pass++)
            {
                var t = pass == 0 ? a : b;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 e = t[(i + 1) % 3] - t[i];
                    var axis = new Vector2(-e.y, e.x);
                    float len = axis.magnitude;
                    if (len < 1e-9f) continue;
                    axis /= len;
                    float amin = float.MaxValue, amax = float.MinValue, bmin = float.MaxValue, bmax = float.MinValue;
                    for (int k = 0; k < 3; k++)
                    {
                        float da = Vector2.Dot(a[k], axis), db = Vector2.Dot(b[k], axis);
                        amin = Mathf.Min(amin, da); amax = Mathf.Max(amax, da);
                        bmin = Mathf.Min(bmin, db); bmax = Mathf.Max(bmax, db);
                    }
                    best = Mathf.Min(best, Mathf.Min(amax, bmax) - Mathf.Max(amin, bmin));
                    if (best <= 0f) return best;
                }
            }
            return best;
        }

        /// <summary>Point inside a (closed) shape: parity of the crossings of a ray.</summary>
        static bool Inside(Vector3 p, Shape s)
        {
            if (!s.B.Contains(p)) return false;
            var dir = new Vector3(0.3713f, 0.8291f, 0.4179f);
            int hits = 0;
            for (int t = 0; t < s.N.Length; t++)
            {
                Vector3 a = s.P[t * 3], e1 = s.P[t * 3 + 1] - a, e2 = s.P[t * 3 + 2] - a;
                Vector3 h = Vector3.Cross(dir, e2);
                float det = Vector3.Dot(e1, h);
                if (Mathf.Abs(det) < 1e-12f) continue;
                float inv = 1f / det;
                Vector3 q = p - a;
                float u = Vector3.Dot(q, h) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 r = Vector3.Cross(q, e1);
                float v = Vector3.Dot(dir, r) * inv;
                if (v < 0f || u + v > 1f) continue;
                if (Vector3.Dot(e2, r) * inv > 1e-6f) hits++;
            }
            return (hits & 1) == 1;
        }

        /// <summary>The spot just in front of a shared face lies inside some third shape: hidden, nothing to fight over.</summary>
        static bool Covered(Vector3 p, Shape x, Shape y, List<Shape> la, List<Shape> lb, List<Shape> body)
        {
            foreach (var l in new[] { la, lb, body })
            {
                if (l == null) continue;
                foreach (var z in l)
                    if (!ReferenceEquals(z, x) && !ReferenceEquals(z, y) && Inside(p, z)) return true;
            }
            return false;
        }

        static int hidden;

        static int Compare(List<Shape> la, List<Shape> lb, bool same, string tag, StringBuilder sb, List<Shape> body)
        {
            int found = 0;
            for (int i = 0; i < la.Count; i++)
                for (int j = same ? i + 1 : 0; j < lb.Count; j++)
                {
                    Shape x = la[i], y = lb[j];
                    if (!x.B.Intersects(y.B)) continue;
                    if (x.Tone >= 0 && x.Tone == y.Tone && x.Tex == y.Tex) continue; // same colour and pattern: nothing to see
                    if (x.Tone < 0 && y.Tone < 0) continue;
                    int hits = 0;
                    float gap = 0f, deep = 0f;
                    Vector3 at = Vector3.zero;
                    for (int ta = 0; ta < x.N.Length; ta++)
                    {
                        if (!x.TB[ta].Intersects(y.B)) continue;
                        Vector3 n = x.N[ta], p0 = x.P[ta * 3];
                        for (int tb = 0; tb < y.N.Length; tb++)
                        {
                            if (Vector3.Dot(n, y.N[tb]) < MinNormalDot) continue;
                            if (!x.TB[ta].Intersects(y.TB[tb])) continue;
                            float d0 = Vector3.Dot(n, y.P[tb * 3] - p0), d1 = Vector3.Dot(n, y.P[tb * 3 + 1] - p0), d2 = Vector3.Dot(n, y.P[tb * 3 + 2] - p0);
                            if (Mathf.Abs(d0) > Eps || Mathf.Abs(d1) > Eps || Mathf.Abs(d2) > Eps) continue;
                            float o = Overlap(n, p0, x.P[ta * 3 + 1], x.P[ta * 3 + 2], y.P[tb * 3], y.P[tb * 3 + 1], y.P[tb * 3 + 2]);
                            if (o < MinOverlap) continue;
                            Vector3 mid = (y.P[tb * 3] + y.P[tb * 3 + 1] + y.P[tb * 3 + 2]) / 3f;
                            if (Covered(mid + n * 0.004f, x, y, la, lb, ReferenceEquals(lb, body) ? null : body)) { hidden++; continue; }
                            if (o > deep) { deep = o; gap = (d0 + d1 + d2) / 3f; at = (y.P[tb * 3] + y.P[tb * 3 + 1] + y.P[tb * 3 + 2]) / 3f; }
                            hits++;
                        }
                    }
                    if (hits == 0) continue;
                    found++;
                    sb.AppendLine($"  {tag}: {x.Name} <-> {y.Name}: {hits} triangle pairs, gap {gap * 1000f:0.00} mm, overlap {deep * 1000f:0} mm at ({at.x:0.000}, {at.y:0.000}, {at.z:0.000})");
                }
            return found;
        }

        /// <summary>
        /// -executeMethod ...KlocekZFightMeshCheck.Depths -zfout FILE: how far the torso clothes reach forward (max z) in
        /// the bib zone (|x| &lt; 0.12, y 0.76..1.14) and at the braces (|x| 0.09..0.15, y 1.14..1.33), and back (min z)
        /// behind the braces: where dungaree bibs and braces have to lie to stay on top.
        /// </summary>
        public static void Depths()
        {
            string path = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-zfout") path = args[i + 1];
            var sb = new StringBuilder();
            for (int i = 1; i <= KlocekWearCatalog.Count(WearSlot.Torso); i++)
            {
                var raw = KlocekWearCatalog.BuildRaw(WearSlot.Torso, i);
                var part = raw.Part(WearJoint.Body);
                float bib = 0f, strap = 0f, back = 0f, top = 0f;
                if (part != null)
                {
                    Vector3 o = KlocekWearBuilder.Origin(WearJoint.Body);
                    foreach (var q in part.Vertices)
                    {
                        Vector3 v = q + o;
                        float ax = Mathf.Abs(v.x);
                        if (ax < 0.12f && v.y > 0.76f && v.y < 1.14f) bib = Mathf.Max(bib, v.z);
                        if (ax > 0.09f && ax < 0.15f && v.y > 1.14f && v.y < 1.33f) { strap = Mathf.Max(strap, v.z); back = Mathf.Min(back, v.z); }
                        if (ax > 0.09f && ax < 0.15f && Mathf.Abs(v.z) < 0.1f) top = Mathf.Max(top, v.y);
                    }
                }
                sb.AppendLine($"Torso{i} {KlocekWearCatalog.Name(WearSlot.Torso, i)}: bib zone front {bib:0.0000}, braces front {strap:0.0000}, braces back {back:0.0000}, shoulder top {top:0.0000}");
            }
            if (path != null) File.WriteAllText(path, sb.ToString());
            Debug.Log("[ZFightMesh] depths " + sb);
        }

        [MenuItem("Tools/Klocek/Sprawdz Z-fighting (siatki)")]
        public static void Run()
        {
            string path = null, only = null;
            bool cross = true;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-zfout") path = args[i + 1];
                if (args[i] == "-zfslot") only = args[i + 1];
                if (args[i] == "-zfcross") cross = args[i + 1] != "0";
            }
            Items.Clear();
            hidden = 0;
            var sb = new StringBuilder();
            var body = Body();
            int total = 0;
            sb.AppendLine("== item vs body and itself ==");
            for (int s = 0; s < KlocekWear.SlotCount; s++)
            {
                var slot = (WearSlot)s;
                if (only != null && !string.Equals(only, slot.ToString(), System.StringComparison.OrdinalIgnoreCase)) continue;
                for (int i = 1; i <= KlocekWearCatalog.Count(slot); i++)
                {
                    var it = Of(slot, i);
                    total += Compare(it, body, false, $"{slot}{i}/body", sb, body);
                    total += Compare(it, it, true, $"{slot}{i}/self", sb, body);
                }
            }
            if (cross && only == null)
            {
                sb.AppendLine("== item vs item (two slots) ==");
                for (int s1 = 0; s1 < KlocekWear.SlotCount; s1++)
                    for (int s2 = s1 + 1; s2 < KlocekWear.SlotCount; s2++)
                        for (int i = 1; i <= KlocekWearCatalog.Count((WearSlot)s1); i++)
                            for (int j = 1; j <= KlocekWearCatalog.Count((WearSlot)s2); j++)
                            {
                                var second = Of((WearSlot)s2, j);
                                if ((WearSlot)s1 == WearSlot.Torso && (WearSlot)s2 == WearSlot.Legs) second = Fitted(second, KlocekWearCatalog.BodyFit(i));
                                total += Compare(Of((WearSlot)s1, i), second, false, $"{(WearSlot)s1}{i}+{(WearSlot)s2}{j}", sb, body);
                            }
            }
            sb.AppendLine($"hidden triangle pairs skipped (covered by a third shape): {hidden}");
            sb.AppendLine($"TOTAL shape pairs with coplanar triangles closer than {Eps * 1000f:0.0} mm: {total}");
            if (path != null) File.WriteAllText(path, sb.ToString());
            Debug.Log("[ZFightMesh]\n" + sb);
        }
    }
}
