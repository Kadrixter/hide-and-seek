using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// Z-fighting check for the Klocek 2.0 body and the boxes of its wearables (smooth shapes: KlocekZFightMeshCheck) (menu "Tools/Klocek/Sprawdz Z-fighting", or
    /// -executeMethod HideAndSeek.Characters.Editor.KlocekZFightCheck.Run -zfout FILE). Two boxes z-fight when a face of
    /// one lies (nearly) in the plane of a face of the other, looking the same way, and their flat parts overlap. The
    /// check lists every such pair closer than <see cref="Eps"/> for: the body alone, each item with the body, and each
    /// pair of items of two different slots with the body.
    /// </summary>
    public static class KlocekZFightCheck
    {
        public const float Eps = 0.001f;

        struct B
        {
            public Vector3 C, S;
            public float Bevel;
            public string Name;
            public int Tone; // -1 = body
        }

        static List<B> Body()
        {
            var l = new List<B>();
            void Add(string n, KlocekShape.Box b, bool pair)
            {
                l.Add(new B { C = b.Center, S = b.Size, Bevel = b.Bevel, Name = n, Tone = -1 });
                if (pair) l.Add(new B { C = b.Mirrored.Center, S = b.Size, Bevel = b.Bevel, Name = n + "L", Tone = -1 });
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

        static List<B> Of(WearSlot slot, int item)
        {
            var l = new List<B>();
            var raw = KlocekWearCatalog.BuildRaw(slot, item);
            int n = 0;
            foreach (var p in raw.Placed)
                l.Add(new B { C = p.center, S = p.size, Bevel = p.bevel, Name = $"{slot}{item}#{n++}:{p.joint}", Tone = (int)p.tone });
            return l;
        }

        static float Flat(B b, int axis) => Mathf.Max(0f, b.S[axis] * 0.5f - Mathf.Clamp(b.Bevel, 0.001f, Mathf.Min(b.S.x, Mathf.Min(b.S.y, b.S.z)) * 0.5f * 0.95f));

        static bool Inside(Vector3 p, B z) =>
            Mathf.Abs(p.x - z.C.x) < z.S.x * 0.5f && Mathf.Abs(p.y - z.C.y) < z.S.y * 0.5f && Mathf.Abs(p.z - z.C.z) < z.S.z * 0.5f;

        /// <summary>The point just outside the shared face lies inside some other box: the faces are hidden, nothing to fight over.</summary>
        static bool Covered(Vector3 p, B x, B y, List<B> a, List<B> b, List<B> body)
        {
            foreach (var l in new[] { a, b, body })
                foreach (var z in l)
                    if (!z.Name.Equals(x.Name) && !z.Name.Equals(y.Name) && Inside(p, z)) return true;
            return false;
        }

        /// <summary>Appends the z-fighting pairs between two groups (or inside one when a == b).</summary>
        static void Compare(List<B> a, List<B> b, bool same, string tag, StringBuilder sb, HashSet<string> seen, List<B> body)
        {
            for (int i = 0; i < a.Count; i++)
                for (int j = same ? i + 1 : 0; j < b.Count; j++)
                {
                    B x = a[i], y = b[j];
                    for (int ax = 0; ax < 3; ax++)
                    {
                        int u = (ax + 1) % 3, v = (ax + 2) % 3;
                        float ou = Mathf.Min(x.C[u] + Flat(x, u), y.C[u] + Flat(y, u)) - Mathf.Max(x.C[u] - Flat(x, u), y.C[u] - Flat(y, u));
                        float ov = Mathf.Min(x.C[v] + Flat(x, v), y.C[v] + Flat(y, v)) - Mathf.Max(x.C[v] - Flat(x, v), y.C[v] - Flat(y, v));
                        if (ou < 0.015f || ov < 0.015f) continue;
                        if (x.Tone >= 0 && x.Tone == y.Tone) continue; // same colour and same shading: nothing to see
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float fx = x.C[ax] + side * x.S[ax] * 0.5f, fy = y.C[ax] + side * y.S[ax] * 0.5f;
                            float d = fx - fy;
                            if (Mathf.Abs(d) > Eps) continue;
                            var probe = new Vector3();
                            probe[ax] = fx + side * 0.003f;
                            probe[u] = (Mathf.Max(x.C[u] - Flat(x, u), y.C[u] - Flat(y, u)) + Mathf.Min(x.C[u] + Flat(x, u), y.C[u] + Flat(y, u))) * 0.5f;
                            probe[v] = (Mathf.Max(x.C[v] - Flat(x, v), y.C[v] - Flat(y, v)) + Mathf.Min(x.C[v] + Flat(x, v), y.C[v] + Flat(y, v))) * 0.5f;
                            if (Covered(probe, x, y, a, b, body)) continue;
                            string key = $"{x.Name}|{y.Name}|{ax}|{side}";
                            if (!seen.Add(key)) continue;
                            sb.AppendLine($"  {tag}: {x.Name} <-> {y.Name} axis {"XYZ"[ax]}{(side > 0 ? "+" : "-")} gap {d * 1000f:0.0} mm at {fx:0.0000}, overlap {ou * 100f:0}x{ov * 100f:0} cm");
                        }
                    }
                }
        }

        [MenuItem("Tools/Klocek/Sprawdz Z-fighting")]
        public static void Run()
        {
            var sb = new StringBuilder();
            var seen = new HashSet<string>();
            var body = Body();
            int before = sb.Length;
            Compare(body, body, true, "BODY", sb, seen, body);
            sb.Insert(0, "== body vs body ==\n");
            int bodyHits = seen.Count;
            sb.AppendLine("== item vs body and itself ==");
            for (int s = 0; s < KlocekWear.SlotCount; s++)
                for (int i = 1; i <= KlocekWearCatalog.Count((WearSlot)s); i++)
                {
                    var it = Of((WearSlot)s, i);
                    Compare(it, body, false, $"{(WearSlot)s}{i}/body", sb, seen, body);
                    Compare(it, it, true, $"{(WearSlot)s}{i}/self", sb, seen, body);
                }
            sb.AppendLine("== item vs item (two slots) ==");
            for (int s1 = 0; s1 < KlocekWear.SlotCount; s1++)
                for (int s2 = s1 + 1; s2 < KlocekWear.SlotCount; s2++)
                    for (int i = 1; i <= KlocekWearCatalog.Count((WearSlot)s1); i++)
                        for (int j = 1; j <= KlocekWearCatalog.Count((WearSlot)s2); j++)
                            Compare(Of((WearSlot)s1, i), Of((WearSlot)s2, j), false, $"{(WearSlot)s1}{i}+{(WearSlot)s2}{j}", sb, seen, body);
            sb.AppendLine($"TOTAL pairs closer than {Eps * 1000f:0.0} mm: {seen.Count} (body vs body: {bodyHits})");

            string path = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-zfout") path = args[i + 1];
            if (path != null) File.WriteAllText(path, sb.ToString());
            Debug.Log("[ZFight]\n" + sb);
        }
    }
}
