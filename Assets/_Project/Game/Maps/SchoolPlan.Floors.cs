using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game
{
    /// <summary>
    /// School plan: the rooms of each storey with their doors (rectangles from the accepted sketch,
    /// docs/previews/mapy/szkice.py). Changes against the sketch: the corner stairwells are 6 m wide (a closet / a staff
    /// toilet takes the rest), the south-west one 9 m; the service tunnel is 2.4 m wide and 1.5 m high (crouching);
    /// no lifts (a dead lift door in the north-east nook).
    /// </summary>
    public static partial class SchoolPlan
    {
        private const SchoolLeaf Ajar = SchoolLeaf.Ajar, Locked = SchoolLeaf.Locked;

        private static SchoolRoom Space(string name, SchoolUse use, SchoolKind kind, float x, float y, float w, float h, string label = null) =>
            new() { Name = name, Label = label, Use = use, Kind = kind, R = new Rect(x, y, w, h) };

        /// <summary>A walled room with its name on the door plates.</summary>
        private static SchoolRoom Room(string name, SchoolUse use, float x, float y, float w, float h) => Space(name, use, SchoolKind.Room, x, y, w, h, name);

        private static SchoolRoom Open(string name, SchoolUse use, float x, float y, float w, float h) => Space(name, use, SchoolKind.Open, x, y, w, h);

        /// <summary>The corner stairwells and the north-east nook, the same on every storey they reach.</summary>
        private static void Cores(List<SchoolRoom> l, int floor)
        {
            l.Add(Space("Klatka NW", SchoolUse.Stairs, SchoolKind.Stair, 0f, 0f, 6f, 9f).Opening('S', 0.9f, 5.1f));
            l.Add(Space("Klatka SW", SchoolUse.Stairs, SchoolKind.Stair, 0f, 68f, 9f, 8f).Opening('E', 69.2f, 74.8f));
            var well = Space("Klatka sali", SchoolUse.Stairs, SchoolKind.Stair, 104f, 46f, 6f, 8f);
            well.Nested = true;
            well.Sides = floor == 2 ? "NSWE" : "WS"; // below the roof the gym walls close the other two sides
            well.Door('W', 46.5f, 47.7f, floor == 2 ? SchoolLeaf.Open : SchoolLeaf.None, 2.15f, 0f, floor == 2 ? "KLATKA SCHODOWA" : null);
            l.Add(well);
            if (floor < 0) return;
            l.Add(Space("Klatka NE", SchoolUse.Stairs, SchoolKind.Stair, 104f, 0f, 6f, 9f).Opening('S', 104.9f, 109.1f));
            l.Add(Open("Wnęka", SchoolUse.Nook, 94f, 0f, 10f, 9f).Wins('N', 99.5f, 104f));
        }

        /// <summary>The west wing above the ground floor: classrooms on both sides of a corridor, toilets, the stairs.</summary>
        private static void WestWing(List<SchoolRoom> l, int n)
        {
            l.Add(Open("Korytarz zachodni", SchoolUse.Corridor, 9f, 15f, 6f, 61f).Win("S"));
            l.Add(Room("SALA " + n, SchoolUse.Class, 0f, 15f, 9f, 13f).Door('E', 16f, 17.2f).Win("W"));
            l.Add(Room("SALA " + (n + 1), SchoolUse.Class, 0f, 28f, 9f, 13f).Door('E', 29f, 30.2f, n > 20 ? Ajar : Locked).Door('N', 6.6f, 7.8f).Win("W"));
            l.Add(Room("SALA " + (n + 2), SchoolUse.Class, 0f, 41f, 9f, 13f).Door('E', 42f, 43.2f, n > 20 ? Locked : SchoolLeaf.Open).Win("W"));
            if (n > 20) l[^1].Door('N', 6.6f, 7.8f, Ajar);
            l.Add(Room("WC", SchoolUse.Wc, 0f, 54f, 9f, 14f).Door('E', 55f, 56.2f, SchoolLeaf.Open, 2.15f, 0f, "WC CHŁOPCY")
                .Door('E', 65.6f, 66.8f, Ajar, 2.15f, 0f, "WC DZIEWCZĘTA").Win("W").Face('W'));
        }

        private static List<SchoolRoom> Ground()
        {
            var l = new List<SchoolRoom>();
            Cores(l, 0);
            l.Add(Open("Korytarz główny", SchoolUse.Corridor, 0f, 9f, 110f, 6f).Win("WE"));
            l.Add(Room("WC PERSONELU", SchoolUse.Wc, 6f, 0f, 4f, 9f).Door('S', 7.4f, 8.6f, Ajar).Win("N").Face('N'));
            l.Add(Room("SALA 1", SchoolUse.Class, 10f, 0f, 10f, 9f).Door('S', 11f, 12.2f).Win("N").Face('W'));
            l.Add(Room("PIELĘGNIARKA", SchoolUse.Nurse, 20f, 0f, 10f, 9f).Door('S', 21f, 22.2f, Ajar).Win("N").Face('W'));
            l.Add(Room("SEKRETARIAT", SchoolUse.Office, 30f, 0f, 12f, 9f).Door('S', 31f, 32.2f).Win("N").Face('W'));
            l.Add(Room("DYREKTOR", SchoolUse.Head, 42f, 0f, 10f, 9f).Door('S', 49.5f, 50.7f, Locked).Door('W', 3.4f, 4.6f).Win("N").Face('E'));
            l.Add(Room("POKÓJ NAUCZYCIELSKI", SchoolUse.Staff, 52f, 0f, 16f, 9f).Door('S', 53f, 54.2f).Door('S', 65.5f, 66.7f, Locked).Win("N").Face('E'));
            l.Add(Room("SALA 2", SchoolUse.Class, 68f, 0f, 13f, 9f).Door('S', 69f, 70.2f).Win("N").Face('W'));
            l.Add(Room("SALA 3", SchoolUse.Class, 81f, 0f, 13f, 9f).Door('S', 82f, 83.2f, Ajar).Win("N").Face('W'));
            l.Add(Room("SKLEPIK", SchoolUse.Shop, 24f, 15f, 14f, 9f).Door('N', 34f, 35.2f).Win("S").Face('S'));
            l.Add(Room("PORTIERNIA", SchoolUse.Porter, 38f, 15f, 6f, 9f).Door('E', 21.4f, 22.6f).Opening('E', 16.4f, 19.2f, 1.15f, 1f).Win("S").Face('E'));
            l.Add(Open("Hol", SchoolUse.Hall, 44f, 15f, 22f, 9f).Door('S', 53.8f, 56.2f, SchoolLeaf.Open, 2.3f, 0f, "WYJŚCIE").Win("S"));
            l.Add(Room("SALA 4", SchoolUse.Class, 66f, 15f, 20f, 9f).Door('N', 67f, 68.2f).Door('N', 83.5f, 84.7f, Locked).Win("S").Face('W'));
            // west wing: the canteen with the kitchen behind a serving hatch
            l.Add(Room("STOŁÓWKA", SchoolUse.Canteen, 0f, 15f, 24f, 39f).Door('N', 10f, 12f)
                .Opening('S', 8f, 18f, 1.2f, 1f).Door('E', 38f, 40f, Locked, 2.3f, 0f, null).Win("WE").Face('S'));
            l.Add(Room("KUCHNIA", SchoolUse.Kitchen, 0f, 54f, 24f, 14f).Door('N', 2.6f, 3.8f).Door('S', 15f, 16.2f).Win("WE").Face('N'));
            l.Add(Open("Zaplecze", SchoolUse.BackCorridor, 9f, 68f, 15f, 8f).Door('S', 19f, 20.4f, Locked, 2.2f, 0f, "WYJŚCIE").Win("E"));
            // east wing: changing rooms, the store, the gym (two storeys, the stairwell stands in its corner)
            l.Add(Open("Korytarz wschodni", SchoolUse.Corridor, 86f, 15f, 6f, 31f).Win("W"));
            l.Add(Room("SZATNIA WF", SchoolUse.Lockers, 92f, 15f, 18f, 17f).Door('W', 17f, 18.2f).Door('W', 28f, 29.2f, Ajar).Win("E").Face('E'));
            l.Add(Room("MAGAZYN SPRZĘTU", SchoolUse.GymStore, 92f, 32f, 18f, 14f).Door('W', 37f, 38.2f).Door('S', 95f, 97f, Ajar, 2.2f, 0f, null).Win("E").Face('E'));
            var gym = Room("SALA GIMNASTYCZNA", SchoolUse.Gym, 80f, 46f, 30f, 30f).Door('N', 88.7f, 91.3f, SchoolLeaf.Open, 2.3f)
                .Door('E', 71f, 73f, Locked, 2.3f, 0f, "WYJŚCIE EWAKUACYJNE").Door('N', 86.5f, 87.9f, Ajar, 2.15f, FloorH, "BALKON");
            gym.Storeys = 2;
            gym.WinBottom = 3.1f; gym.WinTop = 6.1f; gym.WinWidth = 2.4f;
            gym.Wins('W', 52f, 76f).Wins('S', 80f, 110f).Wins('E', 55f, 70f).Face('S');
            l.Add(gym);
            return l;
        }

        private static List<SchoolRoom> First()
        {
            var l = new List<SchoolRoom>();
            Cores(l, 1);
            WestWing(l, 15);
            l.Add(Open("Korytarz główny", SchoolUse.Corridor, 0f, 9f, 110f, 6f).Win("WE"));
            l.Add(Room("SCHOWEK", SchoolUse.Closet, 6f, 0f, 4f, 9f).Door('S', 7.4f, 8.6f, Ajar).Win("N"));
            l.Add(Room("SALA 11", SchoolUse.Class, 10f, 0f, 12f, 9f).Door('S', 11f, 12.2f).Win("N").Face('W'));
            l.Add(Room("PRACOWNIA CHEMICZNA", SchoolUse.Chem, 22f, 0f, 22f, 9f).Door('S', 23f, 24.2f).Door('S', 41f, 42.2f, Locked).Win("N").Face('W'));
            l.Add(Room("ZAPLECZE CHEMICZNE", SchoolUse.ChemStore, 44f, 0f, 8f, 9f).Door('S', 47f, 48.2f, Locked).Door('W', 3.4f, 4.6f, Ajar).Win("N").Face('E'));
            l.Add(Room("PRACOWNIA BIOLOGICZNA", SchoolUse.Bio, 52f, 0f, 20f, 9f).Door('S', 53f, 54.2f).Door('S', 69.5f, 70.7f, Ajar).Win("N").Face('W'));
            l.Add(Room("SALA 12", SchoolUse.Class, 72f, 0f, 11f, 9f).Door('S', 73f, 74.2f).Win("N").Face('W'));
            l.Add(Room("SALA 13", SchoolUse.Class, 83f, 0f, 11f, 9f).Door('S', 84f, 85.2f, Ajar).Win("N").Face('W'));
            l.Add(Room("SALA 14", SchoolUse.Class, 24f, 15f, 12f, 9f).Door('N', 25f, 26.2f).Win("S").Face('W'));
            l.Add(Room("BIBLIOTEKA", SchoolUse.Library, 36f, 15f, 30f, 9f).Door('N', 50f, 52f).Opening('E', 18f, 21f, 2.4f).Win("S").Face('W'));
            l.Add(Room("CZYTELNIA", SchoolUse.Reading, 66f, 15f, 20f, 9f).Door('N', 82f, 83.2f, Ajar).Win("S").Face('E'));
            l.Add(Room("SALA 18", SchoolUse.Class, 15f, 15f, 9f, 13f).Door('W', 16f, 17.2f).Win("E"));
            l.Add(Room("SALA 19", SchoolUse.Class, 15f, 28f, 9f, 16f).Door('W', 29f, 30.2f, Ajar).Win("E"));
            l.Add(Room("SALA 20", SchoolUse.Class, 15f, 44f, 9f, 16f).Door('W', 45f, 46.2f).Door('W', 58f, 59.2f, Locked).Win("E"));
            l.Add(Room("SALA 21", SchoolUse.Class, 15f, 60f, 9f, 16f).Door('W', 61f, 62.2f).Win("ES"));
            l.Add(Open("Korytarz wschodni", SchoolUse.Corridor, 86f, 15f, 6f, 31f).Win("W"));
            l.Add(Room("PRACOWNIA KOMPUTEROWA", SchoolUse.Computers, 92f, 15f, 18f, 31f).Door('W', 17f, 18.2f).Door('W', 42f, 43.2f, Locked).Win("E"));
            l.Add(Space("Balkon sali", SchoolUse.Balcony, SchoolKind.Deck, 80f, 46f, 30f, 5f));
            return l;
        }

        private static List<SchoolRoom> Second()
        {
            var l = new List<SchoolRoom>();
            Cores(l, 2);
            WestWing(l, 23);
            // the assembly hall takes the middle of the main wing at its full depth: the corridor stops at its doors
            l.Add(Open("Korytarz główny W", SchoolUse.Corridor, 0f, 9f, 34f, 6f).Win("W"));
            l.Add(Open("Korytarz główny E", SchoolUse.Corridor, 74f, 9f, 36f, 6f).Win("E"));
            l.Add(Room("AULA", SchoolUse.Aula, 34f, 0f, 40f, 24f).Door('W', 11f, 13f).Door('E', 11f, 13f, Ajar).Win("S").Face('N'));
            l.Add(Room("SCHOWEK", SchoolUse.Closet, 6f, 0f, 4f, 9f).Door('S', 7.4f, 8.6f).Win("N"));
            l.Add(Room("PRACOWNIA FIZYCZNA", SchoolUse.Physics, 10f, 0f, 24f, 9f).Door('S', 11f, 12.2f).Door('S', 31f, 32.2f, Locked).Win("N").Face('W'));
            l.Add(Room("SALA MUZYCZNA", SchoolUse.Music, 74f, 0f, 20f, 9f).Door('S', 75f, 76.2f).Win("N").Face('E'));
            l.Add(Room("SALA 22", SchoolUse.Class, 24f, 15f, 10f, 9f).Door('N', 25f, 26.2f).Win("S").Face('W'));
            l.Add(Room("PRACOWNIA PLASTYCZNA", SchoolUse.Art, 74f, 15f, 12f, 9f).Door('N', 75f, 76.2f).Win("S").Face('W'));
            l.Add(Room("RADIOWĘZEŁ", SchoolUse.Radio, 15f, 15f, 9f, 9f).Door('W', 16f, 17.2f, Ajar));
            l.Add(Room("SALA 26", SchoolUse.Class, 15f, 24f, 9f, 18f).Door('W', 25f, 26.2f).Win("E"));
            l.Add(Room("SALA 27", SchoolUse.Class, 15f, 42f, 9f, 17f).Door('W', 43f, 44.2f).Win("E"));
            l.Add(Room("SALA 28", SchoolUse.Class, 15f, 59f, 9f, 17f).Door('W', 60f, 61.2f, Ajar).Win("ES"));
            l.Add(Open("Korytarz wschodni", SchoolUse.Corridor, 86f, 15f, 6f, 31f).Door('S', 88.3f, 89.7f, Ajar, 2.15f, 0f, "DACH").Win("W"));
            l.Add(Room("STRYCH", SchoolUse.Attic, 92f, 15f, 18f, 31f).Door('W', 20f, 21.2f).Door('W', 40f, 41.2f, Ajar).Win("E"));
            l.Add(Space("Dach sali", SchoolUse.GymRoof, SchoolKind.Roof, 80f, 46f, 30f, 30f).Opening('W', 72.55f, 73.55f, 1.15f)); // the gap at the head of the fire-escape ladder
            return l;
        }

        private static List<SchoolRoom> Basement()
        {
            var l = new List<SchoolRoom>();
            Cores(l, -1);
            l.Add(Open("Korytarz piwnicy", SchoolUse.Corridor, 0f, 9f, 86f, 6f));
            l.Add(Room("SCHOWEK", SchoolUse.Closet, 6f, 0f, 4f, 9f).Door('S', 7.4f, 8.6f, Ajar));
            l.Add(Room("KOTŁOWNIA", SchoolUse.Boiler, 10f, 0f, 24f, 9f).Door('S', 12f, 13.4f).Opening('E', 3f, 5.2f, 2.4f).Face('E'));
            l.Add(Room("SKŁAD OPAŁU", SchoolUse.Coal, 34f, 0f, 14f, 9f).Door('S', 44f, 45.2f, Locked).Face('E'));
            l.Add(Room("ROZDZIELNIA", SchoolUse.Switchboard, 48f, 0f, 10f, 9f).Door('S', 49f, 50.2f, Ajar).Face('N'));
            l.Add(Room("SCHRON", SchoolUse.Shelter, 58f, 0f, 28f, 9f).Door('S', 60f, 61.4f, Ajar).Face('E'));
            l.Add(Room("SZATNIE", SchoolUse.Cages, 24f, 15f, 62f, 9f).Door('N', 27f, 28.2f).Door('N', 54f, 55.2f).Door('N', 82f, 83.2f, Locked).Face('S'));
            // west wing: one room after another, down to the back corridor with the stairs and the tunnel
            l.Add(Room("MAGAZYN KUCHNI", SchoolUse.Pantry, 0f, 15f, 24f, 24f).Door('N', 11f, 12.2f).Face('S'));
            l.Add(Room("WARSZTAT WOŹNEGO", SchoolUse.Workshop, 0f, 39f, 24f, 15f).Door('N', 18f, 19.2f).Face('W'));
            l.Add(Room("ARCHIWUM", SchoolUse.Archive, 0f, 54f, 24f, 14f).Door('N', 5f, 6.2f, Ajar).Door('S', 15f, 16.2f).Opening('E', 58.2f, 59.4f, 1.35f).Face('N'));
            l.Add(Open("Zaplecze piwnicy", SchoolUse.BackCorridor, 9f, 68f, 15f, 8f));
            var tunnel = Space("Tunel techniczny", SchoolUse.Tunnel, SchoolKind.Room, 24f, 57.6f, 56f, 2.4f);
            tunnel.Height = 1.5f;
            l.Add(tunnel);
            l.Add(Room("NATRYSKI", SchoolUse.Showers, 80f, 46f, 30f, 16f).Opening('W', 58.2f, 59.4f, 1.35f).Face('N'));
            l.Add(Room("SIŁOWNIA", SchoolUse.Weights, 80f, 62f, 30f, 14f).Door('N', 90f, 91.4f).Face('S'));
            return l;
        }
    }
}
