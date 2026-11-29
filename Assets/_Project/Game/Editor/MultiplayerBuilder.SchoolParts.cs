using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the shell. Every room lays its own floor finish (the top of the slab) and its ceiling (the
    /// underside of the slab above), both minus the stairwell holes; walls stand inside the room's rectangle and are
    /// two-layered where the other side is not another room's own wall (the outside: facade render; a corridor: its
    /// paint), with the doors and windows of the storey cut out.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const float SchoolFinish = 0.12f; // thickness of the floor finish; the rest of the 0.3 m slab is the ceiling below

        private static Material SchoolWallMat(SchoolRoom r)
        {
            switch (r.Use)
            {
                case SchoolUse.Wc: case SchoolUse.Kitchen: case SchoolUse.Showers: return SM.WallTile;
                case SchoolUse.Boiler: case SchoolUse.Coal: case SchoolUse.Attic: return SM.WallBrick;
            }
            if (r.Floor < 0) return SM.WallBasement;
            switch (r.Use)
            {
                case SchoolUse.Class: case SchoolUse.Chem: case SchoolUse.Bio: case SchoolUse.Physics: case SchoolUse.Music: case SchoolUse.Art:
                case SchoolUse.Computers: case SchoolUse.Library: case SchoolUse.Reading: case SchoolUse.ChemStore: return SM.WallCream;
                case SchoolUse.Office: case SchoolUse.Head: case SchoolUse.Staff: case SchoolUse.Nurse: case SchoolUse.Radio: case SchoolUse.Shop:
                case SchoolUse.Porter: return SM.WallBlue;
                default: return SM.WallGreen;
            }
        }

        private static Material SchoolFloorMat(SchoolRoom r)
        {
            switch (r.Use)
            {
                case SchoolUse.Wc: case SchoolUse.Kitchen: case SchoolUse.Showers: return SM.FloorTile;
                case SchoolUse.GymRoof: return SM.Roof;
                case SchoolUse.Gym: return SM.FloorGym;
                case SchoolUse.Attic: return SM.FloorAttic;
            }
            if (r.Floor < 0) return SM.FloorConcrete;
            switch (r.Use)
            {
                case SchoolUse.Corridor: case SchoolUse.Nook: case SchoolUse.BackCorridor: case SchoolUse.Lockers: case SchoolUse.GymStore:
                case SchoolUse.Closet: case SchoolUse.Shop: case SchoolUse.Porter: return SM.FloorLino;
                case SchoolUse.Hall: case SchoolUse.Stairs: case SchoolUse.Canteen: return SM.FloorTerrazzo;
                default: return SM.FloorParquet;
            }
        }

        /// <summary>A box from plan rectangle x0..x1, y0..y1 and heights bottom..top.</summary>
        private static void SchoolBoxP(Material m, float x0, float y0, float x1, float y1, float bottom, float top, int faces = FaceAll, bool collide = false)
        {
            var c = SchoolPlan.ToWorld((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (bottom + top) * 0.5f);
            var size = new Vector3(Mathf.Abs(x1 - x0), top - bottom, Mathf.Abs(y1 - y0));
            SBox(m, c, size, null, faces);
            if (collide) SCol(c, size);
        }

        private static void SchoolColP(float x0, float y0, float x1, float y1, float bottom, float top) =>
            SCol(SchoolPlan.ToWorld((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (bottom + top) * 0.5f), new Vector3(Mathf.Abs(x1 - x0), top - bottom, Mathf.Abs(y1 - y0)));

        private static List<Rect> SchoolCut(Rect r, List<Rect> holes)
        {
            var rects = new List<Rect> { r };
            foreach (var h in holes) rects = MallCut(rects, h);
            return rects;
        }

        /// <summary>Height of a room's ceiling (the underside of the slab or of the tunnel roof).</summary>
        private static float SchoolCeilY(SchoolRoom r) =>
            SchoolPlan.FloorY(r.Floor) + (r.Height > 0f ? r.Height : SchoolPlan.FloorH * r.Storeys - SchoolPlan.Slab);

        private static void SchoolSlabs(List<SchoolRoom> rooms)
        {
            foreach (var r in rooms)
            {
                if (r.Nested) continue;
                float y0 = SchoolPlan.FloorY(r.Floor), ceil = SchoolCeilY(r), t = SchoolPlan.Wall;
                var q = r.R;
                if (r.Kind == SchoolKind.Deck)
                {
                    // a gallery inside the gym: the whole slab, held back from the gym walls it hangs on
                    foreach (var p in SchoolCut(Rect.MinMaxRect(q.xMin + t, q.yMin + t, q.xMax - t, q.yMax), SchoolPlan.Holes(r.Floor)))
                        SchoolBoxP(SchoolFloorMat(r), p.xMin, p.yMin, p.xMax, p.yMax, y0 - SchoolPlan.Slab, y0, FaceAll, true);
                    continue;
                }
                foreach (var p in SchoolCut(q, SchoolPlan.Holes(r.Floor)))
                {
                    SchoolBoxP(SchoolFloorMat(r), p.xMin, p.yMin, p.xMax, p.yMax, y0 - SchoolFinish, y0, FaceNoBottom);
                    SchoolColP(p.xMin, p.yMin, p.xMax, p.yMax, y0 - SchoolPlan.Slab, y0);
                }
                if (r.Kind == SchoolKind.Roof) continue;
                var ceilMat = r.Floor < 0 || r.Use == SchoolUse.Attic ? SM.CeilingRaw : SM.Ceiling;
                bool top = r.Floor + r.Storeys > SchoolPlan.Highest;
                foreach (var p in SchoolCut(q, r.Height > 0f ? new List<Rect>() : SchoolPlan.Holes(r.Floor + r.Storeys)))
                {
                    SchoolBoxP(ceilMat, p.xMin, p.yMin, p.xMax, p.yMax, ceil, ceil + SchoolPlan.Slab - SchoolFinish, FaceNoTop);
                    SchoolColP(p.xMin, p.yMin, p.xMax, p.yMax, ceil, ceil + SchoolPlan.Slab);
                    if (top) SchoolBoxP(SM.Roof, p.xMin, p.yMin, p.xMax, p.yMax, ceil + SchoolPlan.Slab - SchoolFinish, ceil + SchoolPlan.Slab, FaceNoBottom);
                }
            }
        }

        private static char SchoolOpposite(char side) => side == 'N' ? 'S' : side == 'S' ? 'N' : side == 'W' ? 'E' : 'W';

        /// <summary>True when <paramref name="r"/> builds its own wall on <paramref name="side"/> along the line <paramref name="c"/>.</summary>
        private static bool SchoolDrawsWall(SchoolRoom r, char side, float c) =>
            r != null && (r.Kind == SchoolKind.Room || r.Kind == SchoolKind.Stair) && Mathf.Abs(r.Coord(side) - c) < 0.02f && (r.Sides == null || r.Sides.IndexOf(side) >= 0);

        private static void SchoolWalls(List<SchoolRoom> rooms)
        {
            var gaps = SchoolPlan.Gaps(rooms);
            foreach (var r in rooms)
            {
                if (r.Kind == SchoolKind.Deck) continue;
                bool own = r.Kind == SchoolKind.Room || r.Kind == SchoolKind.Stair;
                string sides = r.Sides ?? "NSWE";
                float y0 = SchoolPlan.FloorY(r.Floor), y1 = r.Kind == SchoolKind.Roof ? y0 + 1.1f : SchoolCeilY(r), t = SchoolPlan.Wall;
                foreach (char side in sides)
                {
                    bool h = side == 'N' || side == 'S';
                    float c = r.Coord(side), inner = c + (side == 'N' || side == 'W' ? t : -t);
                    float a = h ? r.R.xMin : r.R.yMin, b = h ? r.R.xMax : r.R.yMax;
                    if (!h && own) { if (sides.IndexOf('N') >= 0) a += t; if (sides.IndexOf('S') >= 0) b -= t; } // corners belong to the N / S walls
                    foreach (var (from, to, behind) in SchoolPlan.Behind(rooms, r, side))
                    {
                        float p = Mathf.Max(from, a), q = Mathf.Min(to, b);
                        if (q - p < 0.02f) continue;
                        Material mat = SchoolWallMat(r), outer = null;
                        bool blind = behind == null && r.Floor < 0; // against the earth, or against the neighbour's own wall
                        if (behind == null)
                        {
                            if (r.Kind == SchoolKind.Roof)
                            {
                                // a parapet, but not where a room standing on the roof (the stair hut) already has its wall
                                float mid = (p + q) * 0.5f, ins = c + (side == 'N' || side == 'W' ? 0.3f : -0.3f);
                                if (h ? SchoolPlan.Indoor(rooms, mid, ins, r) : SchoolPlan.Indoor(rooms, ins, mid, r)) continue;
                                mat = SM.Facade;
                            }
                            else if (r.Floor >= 0) outer = SM.Facade;
                        }
                        else if (!own) continue;
                        else if (!SchoolDrawsWall(behind, SchoolOpposite(side), c)) outer = SchoolWallMat(behind);
                        else blind = true;
                        SchoolWallRun(h, c, inner, p, q, y0, y1, gaps, mat, outer, r.Kind != SchoolKind.Roof, blind);
                    }
                }
            }
        }

        /// <summary>
        /// One run of wall from <paramref name="from"/> to <paramref name="to"/> along a line (horizontal = along x), its
        /// thickness between plan coordinates <paramref name="c"/> (the room's edge) and <paramref name="inner"/>; the
        /// openings lying on the line are left out, with the wall below and above them. Faces nobody can see are not
        /// built: between the two layers, and on the line itself when <paramref name="blind"/>.
        /// </summary>
        private static void SchoolWallRun(bool horizontal, float c, float inner, float from, float to, float y0, float y1, List<SchoolGap> gaps, Material mat, Material outer, bool capped, bool blind)
        {
            bool greater = inner > c;
            int faceC = horizontal ? (greater ? 16 : 32) : (greater ? 2 : 1), faceIn = horizontal ? (greater ? 32 : 16) : (greater ? 1 : 2);
            var on = new List<SchoolGap>();
            var cuts = new List<float> { from, to };
            foreach (var g in gaps)
            {
                if (g.Horizontal != horizontal || Mathf.Abs(g.C - c) > 0.02f || g.To < from + 0.01f || g.From > to - 0.01f) continue;
                on.Add(g);
                if (g.From > from + 0.01f) cuts.Add(g.From);
                if (g.To < to - 0.01f) cuts.Add(g.To);
            }
            cuts.Sort();
            on.Sort((x, y) => x.Bottom.CompareTo(y.Bottom));
            void Piece(float p, float q, float lo, float hi)
            {
                if (q - p < 0.02f || hi - lo < 0.02f) return;
                int faces = capped && lo <= y0 + 0.001f && hi >= y1 - 0.001f ? FaceSides : FaceAll;
                float mid = (c + inner) * 0.5f;
                if (horizontal)
                {
                    if (outer == null) SchoolBoxP(mat, p, c, q, inner, lo, hi, blind ? faces & ~faceC : faces);
                    else { SchoolBoxP(outer, p, c, q, mid, lo, hi, faces & ~faceIn); SchoolBoxP(mat, p, mid, q, inner, lo, hi, faces & ~faceC); }
                    SchoolColP(p, c, q, inner, lo, hi);
                }
                else
                {
                    if (outer == null) SchoolBoxP(mat, c, p, inner, q, lo, hi, blind ? faces & ~faceC : faces);
                    else { SchoolBoxP(outer, c, p, mid, q, lo, hi, faces & ~faceIn); SchoolBoxP(mat, mid, p, inner, q, lo, hi, faces & ~faceC); }
                    SchoolColP(c, p, inner, q, lo, hi);
                }
            }
            float solid = float.NaN; // start of the current run without openings
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                float p = cuts[i], q = cuts[i + 1];
                if (q - p < 0.01f) continue;
                var over = on.FindAll(g => g.From <= p + 0.01f && g.To >= q - 0.01f);
                if (over.Count == 0) { if (float.IsNaN(solid)) solid = p; continue; }
                if (!float.IsNaN(solid)) { Piece(solid, p, y0, y1); solid = float.NaN; }
                float at = y0;
                foreach (var g in over)
                {
                    Piece(p, q, at, Mathf.Min(y0 + g.Bottom, y1));
                    at = Mathf.Max(at, Mathf.Min(y0 + g.Top, y1));
                }
                Piece(p, q, at, y1);
            }
            if (!float.IsNaN(solid)) Piece(solid, to, y0, y1);
        }
    }
}
