using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The shell of the minibus from the loft, split into parts: the body, the two front doors and the sliding door.
    /// Every solid panel gets an inner skin (vinyl panels, the headliner, door cards) offset inwards along the smooth
    /// normals, and the edges where a solid panel meets a hole, a window or another part get a strip joining the two
    /// skins (door jambs, door edges, window reveals) - so an open door shows a real door and a real opening. Glass is
    /// two-sided with a black rubber seal laid round it; door outlines get a dark gap line. The flat tailgate face
    /// (with the rear window) and the front face are filled separately.
    /// </summary>
    public static partial class VanModel
    {
        const int PBody = 0, PDoorFL = 1, PDoorFR = 2, PSlide = 3;

        struct Cell
        {
            public int Part, Slot, Inner;
            public bool Glass => Slot == MGlass;
            public bool Solid => Inner >= 0;
        }

        static Cell Classify(float z, int band, bool right)
        {
            var c = new Cell { Part = PBody, Slot = SurfaceSlot(z, band), Inner = -1 };
            bool frontDoor = z < ZDoorF && z > ZDoorR && band >= RRk && band < RGT && (band < RGB || z < ZAGlass);
            bool slide = right && z < ZSlideF && z > ZSlideR && band >= RRk && band < RGT;
            if (frontDoor) c.Part = right ? PDoorFR : PDoorFL;
            else if (slide) c.Part = PSlide;
            if (c.Glass) return c;
            if (c.Part != PBody) c.Inner = MPanel;
            else if (band >= RRk && z < ZDash && z > ZInR)
                c.Inner = band >= RGT && z < ZRoofF ? MHeadliner : MPanel;
            return c;
        }

        static int SurfaceSlot(float z, int band)
        {
            if (band <= RLip - 1) return MUnder;
            if (band <= RSh) return MPaint;
            if (band == RGB || band == RGM)
            {
                if (z > ZAGlass) return MPaint;
                if (z > ZDoorR + FrameW) return MGlass;
                if (z > ZSlideF - FrameW) return MPaint;
                if (z > ZSlideR + FrameW) return MGlass;
                if (z > ZCpR) return MPaint;
                if (z > ZDivF) return MGlass;
                if (z > ZDivR) return MTrim;
                if (z > ZDpF) return MGlass;
                return MPaint;
            }
            if (band == RGT) return MPaint;
            if (z > ZCowlF) return MPaint;
            if (z > ZCowl) return MTrim;
            if (z >= ZRoofF) return MGlass;
            return MPaint;
        }

        /// <summary>Inner skin depth by ring (shared by neighbouring quads so the skin has no cracks).</summary>
        static float Thick(int ring, int part) => part != PBody ? 0.075f : ring >= RRE ? 0.06f : 0.05f;

        static void EmitShell(VanLoft L, VanMesh body, VanMesh dfl, VanMesh dfr, VanMesh sl)
        {
            var meshes = new[] { body, dfl, dfr, sl };
            int ns = L.Stations - 1, nr = L.Ring - 1;
            for (int sideK = 0; sideK < 2; sideK++)
            {
                bool right = sideK == 0;
                float side = right ? 1f : -1f;
                var cells = new Cell[ns, nr];
                for (int j = 0; j < ns; j++)
                for (int i = 0; i < nr; i++)
                    cells[j, i] = Classify((L.Z[j] + L.Z[j + 1]) * 0.5f, i, right);

                Cell At(int j, int i, Cell self)
                {
                    if (i >= nr || i < 0) return self; // across the centre line: the mirrored twin
                    if (j < 0 || j >= ns) return new Cell { Part = -1, Slot = -1, Inner = -1 };
                    return cells[j, i];
                }

                for (int j = 0; j < ns; j++)
                for (int i = 0; i < nr; i++)
                {
                    if (L.Degenerate(j, i)) continue;
                    var c = cells[j, i];
                    var m = meshes[c.Part];
                    Vector3 a = L.P(j, i, side), b = L.P(j, i + 1, side), cc = L.P(j + 1, i + 1, side), d = L.P(j + 1, i, side);
                    Vector3 na = L.CornerNormal(j, i, j, i, side), nb = L.CornerNormal(j, i, j, i + 1, side);
                    Vector3 nc = L.CornerNormal(j, i, j + 1, i + 1, side), nd = L.CornerNormal(j, i, j + 1, i, side);
                    Vector3 face = (na + nb + nc + nd).normalized;
                    if (c.Glass)
                    {
                        m.FaceHint = face;
                        if (right) { m.Quad(a, b, cc, d, na, nb, nc, nd, MGlass); m.Quad(a, d, cc, b, -na, -nd, -nc, -nb, MGlass); }
                        else { m.Quad(a, d, cc, b, na, nd, nc, nb, MGlass); m.Quad(a, b, cc, d, -na, -nb, -nc, -nd, MGlass); }
                        m.FaceHint = null;
                    }
                    else if (right) m.Quad(a, b, cc, d, na, nb, nc, nd, c.Slot);
                    else m.Quad(a, d, cc, b, na, nd, nc, nb, c.Slot);

                    Vector3 Inn(int vj, int vi) => L.P(vj, vi, side) - L.VN(vj, vi, side) * Thick(vi, c.Part);
                    Vector3 A = Inn(j, i), B = Inn(j, i + 1), C = Inn(j + 1, i + 1), D = Inn(j + 1, i);
                    if (c.Solid)
                    {
                        Vector3 iA = -L.VN(j, i, side), iB = -L.VN(j, i + 1, side), iC = -L.VN(j + 1, i + 1, side), iD = -L.VN(j + 1, i, side);
                        if (right) m.Quad(A, D, C, B, iA, iD, iC, iB, c.Inner);
                        else m.Quad(A, B, C, D, iA, iB, iC, iD, c.Inner);
                    }

                    // Edges: (a,b) -> (j-1,i), (b,c) -> (j,i+1), (c,d) -> (j+1,i), (d,a) -> (j,i-1).
                    Vector3 mid = (a + b + cc + d) * 0.25f;
                    var nbr = new[] { At(j - 1, i, c), At(j, i + 1, c), At(j + 1, i, c), At(j, i - 1, c) };
                    Vector3[] eo = { a, b, b, cc, cc, d, d, a };
                    Vector3[] ei = { A, B, B, C, C, D, D, A };
                    for (int e = 0; e < 4; e++)
                    {
                        var o = nbr[e];
                        Vector3 p0 = eo[e * 2], p1 = eo[e * 2 + 1];
                        Vector3 out2 = (p0 + p1) * 0.5f - mid;
                        if (c.Solid && !(o.Part == c.Part && o.Solid))
                        {
                            // jamb / door edge / window reveal
                            int slot = o.Glass ? MPanel : c.Part != PBody || o.Part != PBody ? MPaint : MPanel;
                            if (o.Glass && c.Part == PBody && !(i >= RGT)) slot = MTrim;
                            m.FlatQuadAuto(p0, p1, ei[e * 2 + 1], ei[e * 2], out2, slot);
                        }
                        if (c.Glass && !o.Glass && o.Part >= 0) Band(m, p0, p1, -out2, face, 0.022f, 0.0012f, MTrim);
                        if (c.Part != PBody && o.Part != c.Part && o.Part >= 0) Band(m, p0, p1, -out2, face, 0.006f, 0.0007f, MSeam);
                    }
                }
            }
            RearFace(L, body);
            FrontFace(L, body);
        }

        /// <summary>A thin strip along the edge p0-p1, reaching <paramref name="w"/> towards <paramref name="inward"/>, lifted along the face normal.</summary>
        static void Band(VanMesh m, Vector3 p0, Vector3 p1, Vector3 inward, Vector3 n, float w, float lift, int slot)
        {
            Vector3 along = p1 - p0;
            Vector3 dir = inward - Vector3.Project(inward, along);
            dir = (dir - Vector3.Project(dir, n)).normalized * w;
            Vector3 up = n * lift;
            m.FlatQuadAuto(p0 + up, p1 + up, p1 + dir + up, p0 + dir + up, n, slot);
        }

        // ================================================================ tailgate face

        /// <summary>The rear window opening on the tailgate face (half width, bottom, top).</summary>
        const float RearWinX = 0.78f, RearWinB = 1.13f, RearWinT = 1.8f - RoofDrop;

        static void RearFace(VanLoft L, VanMesh m)
        {
            float yb = L.S[0][RRk].y, yTop = L.S[0][RC].y;
            var ys = new List<float> { L.S[0][RBC].y, yb, RearWinB, RearWinT, yTop, 0.6f, 0.43f };
            for (float y = yb; y < yTop; y += 0.06f) ys.Add(y);
            ys.Sort();
            Vector3 back = Vector3.back;
            float z = ZR;
            for (int k = 0; k < ys.Count - 1; k++)
            {
                float y0 = ys[k], y1 = ys[k + 1];
                if (y1 - y0 < 0.002f) continue;
                float x0 = L.XAt(0, y0, RWI, RC), x1 = L.XAt(0, y1, RWI, RC);
                bool win = y0 >= RearWinB - 1e-4f && y1 <= RearWinT + 1e-4f;
                if (!win)
                {
                    m.FlatQuadAuto(new Vector3(-x0, y0, z), new Vector3(x0, y0, z), new Vector3(x1, y1, z), new Vector3(-x1, y1, z), back, MPaint);
                    continue;
                }
                m.FlatQuadAuto(new Vector3(-x0, y0, z), new Vector3(-RearWinX, y0, z), new Vector3(-RearWinX, y1, z), new Vector3(-x1, y1, z), back, MPaint);
                m.FlatQuadAuto(new Vector3(RearWinX, y0, z), new Vector3(x0, y0, z), new Vector3(x1, y1, z), new Vector3(RearWinX, y1, z), back, MPaint);
            }
            // the glass (both faces), its rubber seal, the reveal to the inner panel
            var g0 = new Vector3(-RearWinX, RearWinB, z); var g1 = new Vector3(RearWinX, RearWinB, z);
            var g2 = new Vector3(RearWinX, RearWinT, z); var g3 = new Vector3(-RearWinX, RearWinT, z);
            m.FaceHint = back;
            m.TwoSided(g0, g3, g2, g1, back, MGlass);
            m.FaceHint = null;
            Vector3 c0 = (g0 + g2) * 0.5f;
            Vector3[] q = { g0, g1, g2, g3 };
            for (int e = 0; e < 4; e++)
            {
                Vector3 p0 = q[e], p1 = q[(e + 1) % 4];
                Band(m, p0, p1, c0 - (p0 + p1) * 0.5f, back, 0.028f, -0.0015f, MTrim);
                Vector3 in0 = p0 + Vector3.forward * (ZInR - ZR), in1 = p1 + Vector3.forward * (ZInR - ZR);
                m.FlatQuadAuto(p0, p1, in1, in0, c0 - (p0 + p1) * 0.5f, MPanel);
            }
            // the inner panel of the tailgate (facing forward, into the van)
            int jIn = L.StationAt(ZInR);
            float yIn0 = YFloor, yIn1 = L.S[jIn][RRE].y - 0.06f;
            float zi = ZInR;
            var yi = new List<float> { yIn0, RearWinB, RearWinT, yIn1 };
            for (float y = yIn0; y < yIn1; y += 0.08f) yi.Add(y);
            yi.Sort();
            for (int k = 0; k < yi.Count - 1; k++)
            {
                float y0 = yi[k], y1 = yi[k + 1];
                if (y1 - y0 < 0.002f) continue;
                float x0 = L.XAt(jIn, y0, RWI, RC) - 0.05f, x1 = L.XAt(jIn, y1, RWI, RC) - 0.05f;
                bool win = y0 >= RearWinB - 1e-4f && y1 <= RearWinT + 1e-4f;
                if (!win)
                {
                    m.FlatQuadAuto(new Vector3(-x0, y0, zi), new Vector3(x0, y0, zi), new Vector3(x1, y1, zi), new Vector3(-x1, y1, zi), Vector3.forward, MPanel);
                    continue;
                }
                m.FlatQuadAuto(new Vector3(-x0, y0, zi), new Vector3(-RearWinX, y0, zi), new Vector3(-RearWinX, y1, zi), new Vector3(-x1, y1, zi), Vector3.forward, MPanel);
                m.FlatQuadAuto(new Vector3(RearWinX, y0, zi), new Vector3(x0, y0, zi), new Vector3(x1, y1, zi), new Vector3(RearWinX, y1, zi), Vector3.forward, MPanel);
            }
            // tailgate outline (gap line), the lock and the handle, the hinges at the top
            float tgB = 0.44f, tgT = yTop - 0.06f, tgX = 0.86f;
            Vector3 lift = Vector3.back * 0.0008f;
            m.FlatQuadAuto(new Vector3(-tgX, tgB, z) + lift, new Vector3(tgX, tgB, z) + lift, new Vector3(tgX, tgB + 0.006f, z) + lift, new Vector3(-tgX, tgB + 0.006f, z) + lift, back, MSeam);
            m.FlatQuadAuto(new Vector3(-tgX, tgT, z) + lift, new Vector3(tgX, tgT, z) + lift, new Vector3(tgX, tgT + 0.006f, z) + lift, new Vector3(-tgX, tgT + 0.006f, z) + lift, back, MSeam);
            for (int s = -1; s <= 1; s += 2)
                m.FlatQuadAuto(new Vector3(s * tgX, tgB, z) + lift, new Vector3(s * (tgX + 0.006f), tgB, z) + lift, new Vector3(s * (tgX + 0.006f), tgT, z) + lift, new Vector3(s * tgX, tgT, z) + lift, back, MSeam);
            m.Box(new Vector3(0f, 1.0f, z - 0.02f), new Vector3(0.2f, 0.05f, 0.03f), Quaternion.identity, MTrim, 0.5f);      // handle
            m.Cyl(new Vector3(0.13f, 1.0f, z - 0.004f), new Vector3(0.13f, 1.0f, z - 0.016f), 0.014f, MChrome, 10);           // lock
            for (int s = -1; s <= 1; s += 2)
                m.Box(new Vector3(s * 0.55f, tgT + 0.015f, z - 0.012f), new Vector3(0.1f, 0.035f, 0.025f), Quaternion.identity, MDark, 0.4f);
        }

        /// <summary>The flat nose under the hood lip, with the grille and headlamp openings left open (VanModel.Lamps.cs fills them).</summary>
        static void FrontFace(VanLoft L, VanMesh m)
        {
            int j = L.Stations - 1;
            float yb = L.S[j][RBC].y, yTop = L.S[j][RC].y;
            var ys = new List<float> { yb, yTop };
            foreach (var o in FrontOpenings) { ys.Add(o.z); ys.Add(o.w); }
            for (float y = yb; y < yTop; y += 0.05f) ys.Add(y);
            ys.Sort();
            var cuts = new List<Vector2>();
            for (int k = 0; k < ys.Count - 1; k++)
            {
                float y0 = ys[k], y1 = ys[k + 1];
                if (y1 - y0 < 0.002f) continue;
                float x0 = L.XAt(j, y0, RWI, RC), x1 = L.XAt(j, y1, RWI, RC), ym = (y0 + y1) * 0.5f;
                cuts.Clear();
                foreach (var o in FrontOpenings) if (ym > o.z && ym < o.w) cuts.Add(new Vector2(o.x, o.y));
                cuts.Sort((p, q) => p.x.CompareTo(q.x));
                // runs of paint between the openings; the outer ends follow the body's outline
                float la0 = -x0, la1 = -x1;
                foreach (var c in cuts)
                {
                    m.FlatQuadAuto(new Vector3(la0, y0, ZF), new Vector3(c.x, y0, ZF), new Vector3(c.x, y1, ZF), new Vector3(la1, y1, ZF), Vector3.forward, MPaint);
                    la0 = la1 = c.y;
                }
                m.FlatQuadAuto(new Vector3(la0, y0, ZF), new Vector3(x0, y0, ZF), new Vector3(x1, y1, ZF), new Vector3(la1, y1, ZF), Vector3.forward, MPaint);
            }
        }
    }
}
