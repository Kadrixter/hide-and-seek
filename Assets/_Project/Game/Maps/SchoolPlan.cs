using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    public enum SchoolKind
    {
        Room,   // walls all round (with its doors and windows)
        Open,   // corridors, the hall: a wall only where the room meets the outside
        Stair,  // a stairwell: walls + the flights (SchoolPlan.Wells)
        Deck,   // a gallery inside a taller room (the gym balcony): a floor, no walls
        Roof,   // open air on top of the building: a parapet on the outer edges, no ceiling
    }

    /// <summary>What a room is for - picks its finishes and furniture in the scene builder.</summary>
    public enum SchoolUse
    {
        None, Corridor, Hall, Nook, BackCorridor, Stairs, Class, Chem, ChemStore, Bio, Physics, Music, Art, Computers,
        Library, Reading, Aula, Radio, Attic, Wc, Closet, Nurse, Office, Head, Staff, Shop, Porter, Canteen, Kitchen,
        Lockers, GymStore, Gym, Balcony, GymRoof, Boiler, Coal, Switchboard, Shelter, Cages, Pantry, Workshop, Archive,
        Tunnel, Showers, Weights,
    }

    /// <summary>The door leaf standing in an opening: none (a bare opening), swung open, ajar, or shut for good.</summary>
    public enum SchoolLeaf { None, Open, Ajar, Locked }

    /// <summary>
    /// An opening in a wall line of the plan: horizontal = along x at plan y <see cref="C"/>, else along y at plan x C;
    /// from <see cref="Bottom"/> to <see cref="Top"/> above the storey's floor. A window is glazed (nobody gets through).
    /// </summary>
    public readonly struct SchoolGap
    {
        public readonly bool Horizontal, Window;
        public readonly float C, From, To, Bottom, Top;
        public readonly SchoolLeaf Leaf;
        public readonly char Side;     // side of the room that owns it (N S W E): signs hang on that outer face
        public readonly string Sign;   // plate over the door (null = none)

        public SchoolGap(bool horizontal, float c, float from, float to, float bottom, float top, SchoolLeaf leaf, char side, string sign, bool window)
        {
            Horizontal = horizontal; C = c; From = from; To = to; Bottom = bottom; Top = top; Leaf = leaf; Side = side; Sign = sign; Window = window;
        }

        public float Mid => (From + To) * 0.5f;
        public float Width => To - From;
    }

    public sealed class SchoolRoom
    {
        public string Name;
        public string Label;          // text of the door plate (null = no plate)
        public SchoolUse Use;
        public SchoolKind Kind;
        public Rect R;                // plan metres: x east, y south
        public int Floor;
        public char Front = 'N';      // the wall the room faces (blackboard, stage): furniture is laid out from it
        public float Height;          // clear height when lower than the storey (the service tunnel), 0 = full
        public int Storeys = 1;       // the gym is two storeys high
        public string Sides;          // walls the room builds itself; null = all (Room / Stair) or only the outer ones (Open)
        public bool Nested;           // stands inside another room: no floor or ceiling of its own
        public float WinBottom = 0.95f, WinTop = 2.55f, WinWidth = 1.8f;
        public readonly List<SchoolGap> Gaps = new();
        public readonly List<(char side, float from, float to)> WinRanges = new();

        public float Coord(char side) => side == 'N' ? R.yMin : side == 'S' ? R.yMax : side == 'W' ? R.xMin : R.xMax;

        /// <summary>A door in side N / S (from..to = plan x) or W / E (from..to = plan y).</summary>
        public SchoolRoom Door(char side, float from, float to, SchoolLeaf leaf = SchoolLeaf.Open, float height = 2.15f, float bottom = 0f, string sign = "")
        {
            Gaps.Add(new SchoolGap(side == 'N' || side == 'S', Coord(side), from, to, bottom, bottom + height, leaf, side, sign == "" ? Label : sign, false));
            return this;
        }

        /// <summary>A bare opening without a leaf or a plate (wide passages, serving hatches).</summary>
        public SchoolRoom Opening(char side, float from, float to, float height = 2.6f, float bottom = 0f) => Door(side, from, to, SchoolLeaf.None, height, bottom, null);

        /// <summary>Windows along the whole of the given sides, wherever the wall is an outer wall.</summary>
        public SchoolRoom Win(string sides)
        {
            foreach (char s in sides)
                WinRanges.Add(s == 'N' || s == 'S' ? (s, R.xMin, R.xMax) : (s, R.yMin, R.yMax));
            return this;
        }

        /// <summary>Windows along a part of one side.</summary>
        public SchoolRoom Wins(char side, float from, float to) { WinRanges.Add((side, from, to)); return this; }

        public SchoolRoom Face(char front) { Front = front; return this; }
    }

    /// <summary>A U-shaped staircase: two flights and a half landing in a well; u runs from the door end to the far end.</summary>
    public readonly struct SchoolWell
    {
        public readonly Rect R;          // inner rectangle of the well (plan)
        public readonly char Dir;        // where u points: N S W E
        public readonly int Bottom, Top; // lowest and highest storey it serves
        public readonly float Strip;     // depth of the strip at the door end that stays floor on every storey
        public SchoolWell(Rect r, char dir, int bottom, int top, float strip) { R = r; Dir = dir; Bottom = bottom; Top = top; Strip = strip; }

        /// <summary>The hole in the slabs above the lowest storey: the well without the door strip.</summary>
        public Rect Hole
        {
            get
            {
                switch (Dir)
                {
                    case 'E': return Rect.MinMaxRect(R.xMin + Strip, R.yMin, R.xMax, R.yMax);
                    case 'W': return Rect.MinMaxRect(R.xMin, R.yMin, R.xMax - Strip, R.yMax);
                    case 'N': return Rect.MinMaxRect(R.xMin, R.yMin, R.xMax, R.yMax - Strip);
                    default: return Rect.MinMaxRect(R.xMin, R.yMin + Strip, R.xMax, R.yMax);
                }
            }
        }
    }

    /// <summary>
    /// The abandoned school (map "szkola"): the floor plan shared by the scene builder
    /// (<c>MultiplayerBuilder.School*.cs</c>) and, later, the game (minimap, task places). A U-shaped building of
    /// 110 x 76 m: the main wing in the north (y 0-24, corridor y 9-15), the west wing (x 0-24) with the canteen and
    /// classrooms, the east wing (x 86-110) ending in a two-storey gym, a courtyard in between. Four levels: basement
    /// (-1), ground (0), +1, +2. Plan coordinates as in the sketch (docs/previews/mapy): x east, y south, (0,0) = the
    /// north-west corner; world = <see cref="ToWorld"/> (north = +Z, the building centred on the origin).
    /// The rooms of each storey: <c>SchoolPlan.Floors.cs</c>.
    /// </summary>
    public static partial class SchoolPlan
    {
        public const float W = 110f, D = 76f, FloorH = 3.8f, Slab = 0.3f, Wall = 0.2f;
        public const int Lowest = -1, Highest = 2;
        public const string SceneName = "Game_School";

        /// <summary>The courtyard (open air, ground level) and the strip of it along the east wing.</summary>
        public static readonly Rect Yard = new(24f, 24f, 56f, 52f), YardStrip = new(80f, 24f, 6f, 22f);

        public static readonly SchoolWell[] Wells =
        {
            new(Rect.MinMaxRect(0.2f, 0.2f, 5.8f, 8.8f), 'N', -1, 2, 1.5f),        // north-west
            new(Rect.MinMaxRect(104.2f, 0.2f, 109.8f, 8.8f), 'N', 0, 2, 1.5f),     // north-east
            new(Rect.MinMaxRect(0.2f, 68.2f, 8.8f, 75.8f), 'W', -1, 2, 1.5f),      // south-west
            new(Rect.MinMaxRect(104.2f, 46.2f, 109.8f, 53.8f), 'S', -1, 2, 1.8f),  // in the gym: basement, hall, balcony, roof
        };

        public static Vector3 ToWorld(float x, float y, float height) => new(x - W * 0.5f, height, D * 0.5f - y);
        public static float FloorY(int floor) => floor * FloorH;

        /// <summary>Stairwell holes in the slab whose top is the floor of <paramref name="floor"/>.</summary>
        public static List<Rect> Holes(int floor)
        {
            var list = new List<Rect>();
            foreach (var w in Wells)
                if (w.Bottom < floor && floor <= w.Top) list.Add(w.Hole);
            return list;
        }

        /// <summary>The room of the storey at a plan point, other than <paramref name="self"/> (the smallest one: a room nested in another wins; roofs do not count - open air).</summary>
        public static SchoolRoom Neighbour(List<SchoolRoom> rooms, float x, float y, SchoolRoom self)
        {
            SchoolRoom best = null;
            foreach (var r in rooms)
                if (r != self && r.Kind != SchoolKind.Roof && r.R.Contains(new Vector2(x, y)) && (best == null || r.R.width * r.R.height < best.R.width * best.R.height)) best = r;
            return best;
        }

        public static bool Indoor(List<SchoolRoom> rooms, float x, float y, SchoolRoom self) => Neighbour(rooms, x, y, self) != null;

        /// <summary>
        /// A room's side cut where the rooms behind it change: x = from, y = to along the wall, and the room behind
        /// (null = the outside).
        /// </summary>
        public static List<(float from, float to, SchoolRoom behind)> Behind(List<SchoolRoom> rooms, SchoolRoom room, char side)
        {
            bool h = side == 'N' || side == 'S';
            float a = h ? room.R.xMin : room.R.yMin, b = h ? room.R.xMax : room.R.yMax, c = room.Coord(side);
            float outside = c + (side == 'N' || side == 'W' ? -0.3f : 0.3f);
            var cuts = new List<float> { a, b };
            foreach (var r in rooms)
            {
                float lo = h ? r.R.xMin : r.R.yMin, hi = h ? r.R.xMax : r.R.yMax;
                if (lo > a + 0.01f && lo < b - 0.01f) cuts.Add(lo);
                if (hi > a + 0.01f && hi < b - 0.01f) cuts.Add(hi);
            }
            cuts.Sort();
            var res = new List<(float, float, SchoolRoom)>();
            for (int i = 0; i + 1 < cuts.Count; i++)
            {
                if (cuts[i + 1] - cuts[i] < 0.02f) continue;
                float m = (cuts[i] + cuts[i + 1]) * 0.5f;
                var nb = h ? Neighbour(rooms, m, outside, room) : Neighbour(rooms, outside, m, room);
                if (res.Count > 0 && res[^1].Item3 == nb && Mathf.Abs(res[^1].Item2 - cuts[i]) < 0.01f) res[^1] = (res[^1].Item1, cuts[i + 1], nb);
                else res.Add((cuts[i], cuts[i + 1], nb));
            }
            return res;
        }

        /// <summary>The parts of a room's side (x = from, y = to along the wall) behind which there is no other room: outer walls.</summary>
        public static List<Vector2> Exterior(List<SchoolRoom> rooms, SchoolRoom room, char side)
        {
            var res = new List<Vector2>();
            foreach (var (from, to, behind) in Behind(rooms, room, side))
                if (behind == null) res.Add(new Vector2(from, to));
            return res;
        }

        /// <summary>The rooms of a storey, with the windows worked out (evenly along the outer walls asked for).</summary>
        public static List<SchoolRoom> Rooms(int floor)
        {
            var rooms = floor switch { -1 => Basement(), 0 => Ground(), 1 => First(), _ => Second() };
            foreach (var r in rooms) r.Floor = floor;
            foreach (var r in rooms)
            foreach (var (side, from, to) in r.WinRanges)
            foreach (var ext in Exterior(rooms, r, side))
            {
                float a = Mathf.Max(ext.x, from) + 0.3f, b = Mathf.Min(ext.y, to) - 0.3f, len = b - a;
                if (len < r.WinWidth + 0.5f) continue;
                int n = Mathf.Max(1, Mathf.FloorToInt(len / (r.WinWidth + 1.25f)));
                for (int i = 0; i < n; i++)
                {
                    float mid = a + len * (i + 0.5f) / n, w0 = mid - r.WinWidth * 0.5f, w1 = mid + r.WinWidth * 0.5f;
                    bool h = side == 'N' || side == 'S', clash = false;
                    foreach (var o in rooms)
                    foreach (var g in o.Gaps)
                        if (g.Horizontal == h && Mathf.Abs(g.C - r.Coord(side)) < 0.02f && g.To > w0 - 0.4f && g.From < w1 + 0.4f) clash = true;
                    if (!clash) r.Gaps.Add(new SchoolGap(h, r.Coord(side), w0, w1, r.WinBottom, r.WinTop, SchoolLeaf.None, side, null, true));
                }
            }
            return rooms;
        }

        /// <summary>Every opening of a storey (a door on a wall line cuts the walls of both rooms meeting there).</summary>
        public static List<SchoolGap> Gaps(List<SchoolRoom> rooms)
        {
            var all = new List<SchoolGap>();
            foreach (var r in rooms) all.AddRange(r.Gaps);
            return all;
        }
    }
}
