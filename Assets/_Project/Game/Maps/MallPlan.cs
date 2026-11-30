using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    public enum MallKind
    {
        Room,   // walls all round (with its doors)
        Open,   // no walls of its own: the mall alley, service corridors
        Roof,   // open air on top of the building: a parapet on the outer edges, no ceiling
        Stair,  // a stairwell: walls + the flights (MallPlan.Wells)
    }

    /// <summary>An opening in a wall line of the plan: horizontal = along x at plan y <see cref="C"/>, else along y at plan x C.</summary>
    public readonly struct MallDoor
    {
        public readonly bool Horizontal;
        public readonly float C, From, To, Height;
        public MallDoor(bool horizontal, float c, float from, float to, float height) { Horizontal = horizontal; C = c; From = from; To = to; Height = height; }
    }

    public sealed class MallRoom
    {
        public string Name;
        public MallKind Kind;
        public Rect R;            // plan metres: x east, y south
        public string Sign;       // shop name over the front (null = none)
        public char Front;        // side of the sign / shop front: N S W E
        public readonly List<MallDoor> Doors = new();

        /// <summary>A door in side N / S (from..to = plan x) or W / E (from..to = plan y).</summary>
        public MallRoom Door(char side, float from, float to, float height = 2.2f)
        {
            bool h = side == 'N' || side == 'S';
            float c = side == 'N' ? R.yMin : side == 'S' ? R.yMax : side == 'W' ? R.xMin : R.xMax;
            Doors.Add(new MallDoor(h, c, from, to, height));
            return this;
        }
    }

    /// <summary>A U-shaped staircase: two flights and a half landing in a well; u runs from the door end to the far end.</summary>
    public readonly struct MallWell
    {
        public readonly Rect R;          // inner rectangle of the well (plan)
        public readonly char Dir;        // where u points: N S W E
        public MallWell(Rect r, char dir) { R = r; Dir = dir; }
        /// <summary>The strip at the door end that stays floor on every storey (flights start / arrive at its edge).</summary>
        public const float Strip = 1.5f;

        /// <summary>The hole in the slabs above the ground floor: the well without the door strip.</summary>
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

    /// <summary>An escalator across an atrium: from plan x <see cref="XBottom"/> on storey <see cref="Floor"/> up to <see cref="XTop"/> on the next one.</summary>
    public readonly struct MallEscalator
    {
        public readonly float XBottom, XTop, Y;
        public readonly int Floor;
        public MallEscalator(float xBottom, float xTop, float y, int floor) { XBottom = xBottom; XTop = xTop; Y = y; Floor = floor; }
    }

    /// <summary>
    /// The abandoned shopping mall (map "galeria", first walkable shell, 28.11): the floor plan shared by the scene
    /// builder (<c>MultiplayerBuilder.Mall*.cs</c>) and, later, the game (minimap, task places). 150 x 90 m, three
    /// storeys of <see cref="FloorH"/> m. Plan coordinates as in the sketch (docs/previews/mapy): x east, y south, (0,0) =
    /// north-west corner; world = <see cref="ToWorld"/> (north = +Z, the building centred on the origin).
    /// Bands: service corridor y 0-6, north shops 6-36, the alley 36-54 with two atria, south shops 54-84, service
    /// corridor 84-90; anchor stores west (x 0-42) and east (x 126-150). On top of the west anchor: a roof car park.
    /// </summary>
    public static class MallPlan
    {
        public const float W = 150f, D = 90f, FloorH = 5f, Slab = 0.3f, Wall = 0.2f;
        public const int Floors = 3;
        public const string SceneName = "Game_Mall";

        public static readonly Rect AtriumA = new(54f, 39f, 16f, 12f), AtriumB = new(100f, 39f, 16f, 12f);

        public static readonly MallWell[] Wells =
        {
            new(Rect.MinMaxRect(142.2f, 0.2f, 149.8f, 5.8f), 'E'),   // north-east
            new(Rect.MinMaxRect(142.2f, 84.2f, 149.8f, 89.8f), 'E'), // south-east
            new(Rect.MinMaxRect(0.2f, 84.2f, 7.8f, 89.8f), 'W'),     // south-west
            new(Rect.MinMaxRect(72.2f, 7f, 77.8f, 16f), 'N'),        // middle, in the hall between the north shops
        };

        public static readonly MallEscalator[] Escalators =
        {
            new(54f, 70f, 40f, 0), new(70f, 54f, 50f, 1),     // atrium A: north edge up to +1, south edge on to +2
            new(100f, 116f, 50f, 0), new(116f, 100f, 40f, 1), // atrium B: the other way round
        };

        public static Vector3 ToWorld(float x, float y, float height) => new(x - W * 0.5f, height, D * 0.5f - y);

        /// <summary>The street entrance in the south wall of the ground floor (plan x range, height).</summary>
        public const float EntranceX0 = 81f, EntranceX1 = 87f, EntranceH = 3.2f;
        public static float FloorY(int floor) => floor * FloorH;

        /// <summary>Holes in the slab of <paramref name="floor"/> (1, 2): the atria and the stairwells; the roof (3): the skylights.</summary>
        public static List<Rect> Holes(int floor)
        {
            var list = new List<Rect> { AtriumA, AtriumB };
            if (floor < Floors) foreach (var w in Wells) list.Add(w.Hole);
            return list;
        }

        private static MallRoom Room(string name, float x, float y, float w, float h, MallKind kind = MallKind.Room) =>
            new() { Name = name, Kind = kind, R = new Rect(x, y, w, h) };

        /// <summary>A shop: a wide front (3.2 m high, 2 m of wall left at both ends) to the alley and a back door to the service corridor.</summary>
        private static MallRoom Shop(string name, float x, float y, float w, float h, char front)
        {
            var r = Room(name, x, y, w, h);
            r.Sign = name;
            r.Front = front;
            float mid = x + w * 0.5f;
            r.Door(front, x + 2f, x + w - 2f, 3.2f);
            r.Door(front == 'S' ? 'N' : 'S', mid - 0.6f, mid + 0.6f);
            return r;
        }

        public static List<MallRoom> Rooms(int floor)
        {
            var l = new List<MallRoom>
            {
                Room("Pasaż", 42f, 36f, 84f, 18f, MallKind.Open),
                Room("Zaplecze N", 42f, 0f, 100f, 6f, MallKind.Open),
                Room("Zaplecze S", 8f, 84f, 134f, 6f, MallKind.Open),
                Room("Klatka NE", 142f, 0f, 8f, 6f, MallKind.Stair).Door('W', 2.4f, 3.6f),
                Room("Klatka SE", 142f, 84f, 8f, 6f, MallKind.Stair).Door('W', 86.4f, 87.6f),
                Room("Klatka SW", 0f, 84f, 8f, 6f, MallKind.Stair).Door('E', 86.4f, 87.6f).Door('N', 6.5f, 7.7f),
                // hall with the middle staircase: open to the alley, a door to the service corridor past the stairs
                Room("Hol schodów", 72f, 6f, 8f, 30f).Door('S', 73f, 79f, 4.7f).Door('N', 78.2f, 79.4f),
            };
            MallRoom west, east;
            if (floor == 0)
            {
                l.Add(Room("Magazyn", 0f, 0f, 42f, 10f).Door('S', 18f, 22f, 3f).Door('E', 2.4f, 3.6f));
                west = Room("Hipermarket", 0f, 10f, 42f, 66f).Door('S', 15f, 27f, 3.2f);
                l.Add(Room("Wejście zachodnie", 0f, 76f, 42f, 8f).Door('S', 20f, 21.2f));
                east = Room("Elektromarket", 126f, 6f, 24f, 78f);
                l.Add(Shop("ODZIEŻ", 42f, 6f, 16f, 30f, 'S'));
                l.Add(Shop("OBUWIE", 58f, 6f, 14f, 30f, 'S'));
                l.Add(Shop("KSIĘGARNIA", 80f, 6f, 16f, 30f, 'S'));
                l.Add(Shop("APTEKA", 96f, 6f, 14f, 30f, 'S'));
                l.Add(Shop("JUBILER", 110f, 6f, 16f, 30f, 'S'));
                l.Add(Shop("SPORT", 42f, 54f, 18f, 30f, 'N'));
                l.Add(Shop("ZABAWKI", 60f, 54f, 14f, 30f, 'N'));
                var hall = Room("Wejście główne", 74f, 54f, 20f, 30f).Door('N', 76f, 92f, 4f).Door('S', 82f, 86f, 3.2f);
                // 30.11: the street entrance in the south wall (glass doors built at runtime, the minibus parks by it)
                l.Find(r => r.Name == "Zaplecze S").Door('S', EntranceX0, EntranceX1, EntranceH);
                hall.Sign = "WYJŚCIE";
                hall.Front = 'N';
                l.Add(hall);
                l.Add(Shop("KAWIARNIA", 94f, 54f, 16f, 30f, 'N'));
                l.Add(Shop("BANK", 110f, 54f, 16f, 30f, 'N'));
            }
            else if (floor == 1)
            {
                l.Add(Room("Magazyn mebli", 0f, 0f, 42f, 10f).Door('S', 18f, 22f, 3f).Door('E', 2.4f, 3.6f));
                west = Room("Meble", 0f, 10f, 42f, 66f).Door('S', 15f, 27f, 3.2f);
                l.Add(Room("Siłownia", 0f, 76f, 42f, 8f).Door('S', 20f, 21.2f));
                east = Room("Kręgielnia", 126f, 6f, 24f, 78f);
                l.Add(Shop("ODZIEŻ 2", 42f, 6f, 16f, 30f, 'S'));
                l.Add(Shop("TELEFONY", 58f, 6f, 14f, 30f, 'S'));
                l.Add(Shop("FRYZJER", 80f, 6f, 16f, 30f, 'S'));
                l.Add(Shop("OPTYK", 96f, 6f, 14f, 30f, 'S'));
                l.Add(Shop("BIELIZNA", 110f, 6f, 16f, 30f, 'S'));
                l.Add(Shop("SALA ZABAW", 42f, 54f, 32f, 30f, 'N'));
                l.Add(Shop("ANTRESOLA", 74f, 54f, 20f, 30f, 'N'));
                var office = Room("Biura", 94f, 54f, 32f, 30f).Door('N', 100f, 101.4f).Door('N', 118f, 119.4f).Door('S', 109.4f, 110.6f);
                office.Sign = "ADMINISTRACJA";
                office.Front = 'N';
                l.Add(office);
            }
            else
            {
                l.Add(Room("Parking na dachu", 0f, 0f, 42f, 84f, MallKind.Roof));
                west = null;
                east = null;
                l.Add(Shop("FOOD COURT", 42f, 6f, 30f, 30f, 'S'));
                l.Add(Shop("SALON GIER", 80f, 6f, 30f, 30f, 'S'));
                var k2 = Room("Kino 2", 110f, 6f, 40f, 30f).Door('S', 112f, 114f, 2.4f).Door('S', 121f, 123f, 2.4f);
                k2.Sign = "KINO - SALA 2";
                k2.Front = 'S';
                l.Add(k2);
                l.Add(Shop("RESTAURACJA", 42f, 54f, 32f, 30f, 'N'));
                l.Add(Shop("KINO", 74f, 54f, 20f, 30f, 'N'));
                var k1 = Room("Kino 1", 94f, 54f, 32f, 30f).Door('W', 66f, 68f, 2.4f).Door('N', 100f, 102f, 2.4f);
                k1.Sign = "KINO - SALA 1";
                k1.Front = 'N';
                l.Add(k1);
                var k3 = Room("Kino 3", 126f, 36f, 24f, 48f).Door('W', 41f, 49f, 3f);
                k3.Sign = "KINO - SALA 3";
                k3.Front = 'W';
                l.Add(k3);
            }
            if (west != null)
            {
                west.Door('E', 38f, 52f, 3.5f);
                west.Sign = west.Name.ToUpperInvariant();
                west.Front = 'E';
                l.Add(west);
            }
            if (east != null)
            {
                east.Door('W', 38f, 52f, 3.5f).Door('N', 133f, 134.2f);
                east.Sign = east.Name.ToUpperInvariant();
                east.Front = 'W';
                l.Add(east);
            }
            return l;
        }
    }
}
