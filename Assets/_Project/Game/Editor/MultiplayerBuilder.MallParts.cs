using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Mall scene: flat parts made of boxes. Slabs (a rectangle minus its holes, cut into tiles of at most
    /// <see cref="MallTile"/> m so lights reach them), room walls with door openings (a door on a wall line cuts the walls
    /// of both rooms meeting there), railings round the atria with gaps where the escalators land, the roof.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const float MallTile = 15f;

        /// <summary>A box from plan rectangle x0..x1, y0..y1 and heights bottom..top.</summary>
        private static GameObject MallBox(string name, Transform parent, float x0, float y0, float x1, float y1, float bottom, float top, Material m)
        {
            var c = MallPlan.ToWorld((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (bottom + top) * 0.5f);
            return Box(name, parent, c, new Vector3(Mathf.Abs(x1 - x0), top - bottom, Mathf.Abs(y1 - y0)), m);
        }

        /// <summary><paramref name="rects"/> without <paramref name="hole"/> (each cut rectangle leaves up to four pieces).</summary>
        private static List<Rect> MallCut(List<Rect> rects, Rect hole)
        {
            var res = new List<Rect>();
            foreach (var r in rects)
            {
                if (!r.Overlaps(hole)) { res.Add(r); continue; }
                float hx0 = Mathf.Max(hole.xMin, r.xMin), hx1 = Mathf.Min(hole.xMax, r.xMax), hy0 = Mathf.Max(hole.yMin, r.yMin), hy1 = Mathf.Min(hole.yMax, r.yMax);
                if (hy0 > r.yMin) res.Add(Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, hy0));
                if (hy1 < r.yMax) res.Add(Rect.MinMaxRect(r.xMin, hy1, r.xMax, r.yMax));
                if (hx0 > r.xMin) res.Add(Rect.MinMaxRect(r.xMin, hy0, hx0, hy1));
                if (hx1 < r.xMax) res.Add(Rect.MinMaxRect(hx1, hy0, r.xMax, hy1));
            }
            return res;
        }

        private static void MallTiles(Transform parent, string name, List<Rect> rects, float bottom, float top, Material m)
        {
            foreach (var r in rects)
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt(r.width / MallTile)), ny = Mathf.Max(1, Mathf.CeilToInt(r.height / MallTile));
                for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                    MallBox(name, parent, r.xMin + r.width * i / nx, r.yMin + r.height * j / ny, r.xMin + r.width * (i + 1) / nx, r.yMin + r.height * (j + 1) / ny, bottom, top, m);
            }
        }

        /// <summary>The floor of a storey (its top at the storey's height); the roof car park gets a darker deck.</summary>
        private static void MallSlab(Transform parent, int floor, List<Rect> holes, List<MallRoom> rooms)
        {
            var rects = new List<Rect> { new Rect(0f, 0f, MallPlan.W, MallPlan.D) };
            foreach (var h in holes) rects = MallCut(rects, h);
            float y = MallPlan.FloorY(floor);
            MallTiles(parent, "Slab", rects, y - MallPlan.Slab, y, _mallFloor);
        }

        /// <summary>The roof over everything but the west car park, with the two skylights open.</summary>
        private static void MallRoof(Transform root)
        {
            var t = new GameObject("Roof").transform;
            t.SetParent(root, false);
            var rects = new List<Rect> { Rect.MinMaxRect(42f, 0f, MallPlan.W, MallPlan.D), Rect.MinMaxRect(0f, 84f, 42f, MallPlan.D) };
            foreach (var h in MallPlan.Holes(MallPlan.Floors)) rects = MallCut(rects, h);
            float y = MallPlan.Floors * MallPlan.FloorH;
            MallTiles(t, "RoofSlab", rects, y - MallPlan.Slab, y, _mallRoof);
        }

        /// <summary>
        /// One wall line from <paramref name="from"/> to <paramref name="to"/>: horizontal = along x, the wall's thickness
        /// from plan y <paramref name="c0"/> to <paramref name="c1"/>; doors lying on line <paramref name="line"/> are
        /// left open, with the wall above them.
        /// </summary>
        private static void MallWallLine(Transform parent, bool horizontal, float line, float c0, float c1, float from, float to, float bottom, float top, List<MallDoor> doors, Material m)
        {
            var gaps = new List<MallDoor>();
            foreach (var d in doors)
                if (d.Horizontal == horizontal && Mathf.Abs(d.C - line) < 0.02f && d.To > from + 0.01f && d.From < to - 0.01f) gaps.Add(d);
            gaps.Sort((a, b) => a.From.CompareTo(b.From));
            void Piece(float a, float b, float lo, float hi)
            {
                if (b - a < 0.02f || hi - lo < 0.02f) return;
                if (horizontal) MallBox("Wall", parent, a, c0, b, c1, lo, hi, m);
                else MallBox("Wall", parent, c0, a, c1, b, lo, hi, m);
            }
            float at = from;
            foreach (var g in gaps)
            {
                float g0 = Mathf.Max(g.From, from), g1 = Mathf.Min(g.To, to);
                Piece(at, g0, bottom, top);
                Piece(g0, g1, bottom + g.Height, top); // above the door
                at = Mathf.Max(at, g1);
            }
            Piece(at, to, bottom, top);
        }

        private static void MallWalls(Transform parent, int floor, List<MallRoom> rooms)
        {
            var doors = new List<MallDoor>();
            foreach (var r in rooms) doors.AddRange(r.Doors);
            float y0 = MallPlan.FloorY(floor), y1 = y0 + MallPlan.FloorH - MallPlan.Slab, t = MallPlan.Wall;
            foreach (var r in rooms)
            {
                var q = r.R;
                if (r.Kind == MallKind.Room || r.Kind == MallKind.Stair)
                {
                    var m = q.width * q.height > 1500f ? _mallAnchor : _mallWall;
                    MallWallLine(parent, true, q.yMin, q.yMin, q.yMin + t, q.xMin, q.xMax, y0, y1, doors, m);
                    MallWallLine(parent, true, q.yMax, q.yMax - t, q.yMax, q.xMin, q.xMax, y0, y1, doors, m);
                    MallWallLine(parent, false, q.xMin, q.xMin, q.xMin + t, q.yMin, q.yMax, y0, y1, doors, m);
                    MallWallLine(parent, false, q.xMax, q.xMax - t, q.xMax, q.yMin, q.yMax, y0, y1, doors, m);
                    continue;
                }
                // Open areas: a wall only where they touch the outline of the building (the roof: a parapet).
                float top = r.Kind == MallKind.Roof ? y0 + 1.7f : y1;
                if (q.yMin <= 0.01f) MallWallLine(parent, true, 0f, 0f, t, q.xMin, q.xMax, y0, top, doors, _mallWall);
                if (q.yMax >= MallPlan.D - 0.01f) MallWallLine(parent, true, MallPlan.D, MallPlan.D - t, MallPlan.D, q.xMin, q.xMax, y0, top, doors, _mallWall);
                if (q.xMin <= 0.01f) MallWallLine(parent, false, 0f, 0f, t, q.yMin, q.yMax, y0, top, doors, _mallWall);
                if (q.xMax >= MallPlan.W - 0.01f) MallWallLine(parent, false, MallPlan.W, MallPlan.W - t, MallPlan.W, q.yMin, q.yMax, y0, top, doors, _mallWall);
            }
            // The middle staircase stands in a hall: a wall between its well and the passage to the back door.
            var w = MallPlan.Wells[3].R;
            MallBox("WellWall", parent, w.xMax, w.yMin, w.xMax + t, w.yMax - MallWell.Strip, y0, y1, _mallWall);
            MallBox("WellWall", parent, w.xMin, w.yMin - t, w.xMax + t, w.yMin, y0, y1, _mallWall);
        }

        /// <summary>Railings round the two atria on an upper storey; open where an escalator arrives or leaves.</summary>
        private static void MallRailings(Transform parent, int floor)
        {
            float y0 = MallPlan.FloorY(floor), y1 = y0 + 1.15f, t = 0.08f;
            foreach (var a in new[] { MallPlan.AtriumA, MallPlan.AtriumB })
            {
                // Escalator ends on this storey at this atrium: gaps in the west / east railing (plan x of the end, y range).
                var gaps = new List<MallDoor>();
                foreach (var e in MallPlan.Escalators)
                {
                    if (e.Y < a.yMin || e.Y > a.yMax || e.XBottom < a.xMin - 0.1f || e.XBottom > a.xMax + 0.1f) continue;
                    if (e.Floor == floor) gaps.Add(new MallDoor(false, e.XBottom, e.Y - 1f, e.Y + 1f, 9f));
                    if (e.Floor + 1 == floor) gaps.Add(new MallDoor(false, e.XTop, e.Y - 1f, e.Y + 1f, 9f));
                }
                MallWallLine(parent, true, a.yMin, a.yMin - t, a.yMin, a.xMin, a.xMax, y0, y1, gaps, _mallRail);
                MallWallLine(parent, true, a.yMax, a.yMax, a.yMax + t, a.xMin, a.xMax, y0, y1, gaps, _mallRail);
                MallWallLine(parent, false, a.xMin, a.xMin - t, a.xMin, a.yMin, a.yMax, y0, y1, gaps, _mallRail);
                MallWallLine(parent, false, a.xMax, a.xMax, a.xMax + t, a.yMin, a.yMax, y0, y1, gaps, _mallRail);
            }
        }
    }
}
