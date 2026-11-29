using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the canteen (long tables with benches between columns, the tray rail under the serving hatch, the
    /// menu board), the kitchen behind it (range under a hood, steel tables, sinks, fridges), and the PE changing rooms.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>A long canteen bench, 2.8 m.</summary>
        private static void SchoolLongBench()
        {
            SB(SM.Wood, 0f, 0.44f, 0f, 2.8f, 0.04f, 0.32f);
            for (int i = -1; i <= 1; i++) SB(SM.MetalDark, i * 1.25f, 0.21f, 0f, 0.05f, 0.42f, 0.3f);
            SC(0f, 0.23f, 0f, 2.8f, 0.46f, 0.34f);
        }

        private static void SchoolSteelTable()
        {
            SB(SM.Steel, 0f, 0.88f, 0f, 1.8f, 0.04f, 0.8f);
            SB(SM.Steel, 0f, 0.25f, 0f, 1.7f, 0.02f, 0.7f);
            SLegs(SM.Steel, 0.85f, 0.35f, 0.86f, 0.04f);
            SC(0f, 0.45f, 0f, 1.8f, 0.9f, 0.8f);
        }

        private static void SchoolFridge()
        {
            SB(SM.White, 0f, 0.95f, 0f, 0.8f, 1.9f, 0.7f);
            SB(SM.Metal, 0f, 1.25f, 0.352f, 0.78f, 0.012f, 0.004f, 16);
            SB(SM.Metal, 0.3f, 1.45f, 0.37f, 0.03f, 0.3f, 0.03f);
            SB(SM.Metal, 0.3f, 0.9f, 0.37f, 0.03f, 0.4f, 0.03f);
            SC(0f, 0.95f, 0f, 0.8f, 1.9f, 0.7f);
        }

        private static void SchoolCanteen()
        {
            float l = _fr.L, w = _fr.Wd;
            // columns down the room
            foreach (float u in new[] { 10f, 20f, 30f })
            foreach (float v in new[] { 8.5f, 15.5f })
                SchoolOnTop(u, v, 0f, 0f, () => SSolid(SM.WallGreen, new Vector3(0f, 1.75f, 0f), new Vector3(0.5f, 3.5f, 0.5f), null, FaceSides));
            // the tray rail under the hatch with a stack of trays, the menu board next to it
            SchoolOnTop(0.85f, 11f, 0f, 0f, () =>
            {
                for (int i = 0; i < 3; i++) SCyl(SM.Steel, new Vector3(-4.8f, 0.9f, -0.15f + i * 0.15f), new Vector3(4.8f, 0.9f, -0.15f + i * 0.15f), 0.018f, 6);
                for (int i = 0; i < 5; i++) SCyl(SM.Steel, new Vector3(-4.8f + i * 2.4f, 0f, 0f), new Vector3(-4.8f + i * 2.4f, 0.9f, 0f), 0.022f, 6);
                for (int i = 0; i < 6; i++) SBR(SM.Plastic, 4.2f, 0.93f + i * 0.02f, 0f, 0.45f, 0.018f, 0.33f, 0f, i * 4f, 0f);
                SCol(new Vector3(0f, 0.47f, 0f), new Vector3(9.7f, 0.94f, 0.4f));
            });
            SchoolOnWall(0.2f, 18f, 1.7f, 180f, () =>
            {
                SB(SM.Board, 0f, 0f, 0.015f, 1.5f, 1.1f, 0.02f);
                SB(SM.WoodDark, 0f, 0.57f, 0.02f, 1.6f, 0.05f, 0.04f);
                SB(SM.WoodDark, 0f, -0.57f, 0.02f, 1.6f, 0.05f, 0.04f);
            });
            var mp = _fr.P(0.23f, 18f);
            foreach (var (text, h, size) in new[] { ("JADŁOSPIS", 2.05f, 0.03f), ("ZUPA: BRAK", 1.75f, 0.024f), ("DRUGIE: BRAK", 1.5f, 0.024f), ("KOMPOT: WODA", 1.25f, 0.024f) })
            {
                var t = Label3D("Menu", _scProps, SP(mp.x, mp.y, h), Quaternion.Euler(0f, _fr.Yaw, 0f), text, new Color(0.86f, 0.86f, 0.8f, 0.8f), size, new Vector2(1.3f, 0.22f), FontStyle.Normal);
                t.gameObject.isStatic = false;
            }
            // long tables with benches, left as the last dinner ended
            int n = 0;
            for (float u = 6f; u < l - 4f; u += 4.5f)
            foreach (float v in new[] { 4.6f, 12f, 19.4f })
            {
                n++;
                if (Chance(0.08f)) continue;
                var table = FTable(u, v, 90f, 3f, 0.8f, 0.75f, 1.6f);
                if (table == null) continue;
                bool over = n % 9 == 4;
                if (over) SchoolTopple(table, 0.4f, false);
                else SchoolNudge(table, 0.15f, 8f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (Chance(0.15f)) continue;
                    var bench = FPut(SchoolLongBench, u, v + s * (over ? 1.3f : 0.68f), 90f, 0f, 1f);
                    if (Chance(0.14f)) SchoolTopple(bench, 0.17f);
                    else SchoolNudge(bench, 0.1f, 6f);
                }
                if (!over && Chance(0.45f))
                    SchoolOnTop(u + Rn(-0.9f, 0.9f), v + Rn(-0.15f, 0.15f), 0.75f, Rn(0f, 90f), () =>
                    {
                        SB(SM.Plastic, 0f, 0.01f, 0f, 0.45f, 0.018f, 0.33f);
                        SCyl(SM.White, new Vector3(0.05f, 0.02f, 0f), new Vector3(0.05f, 0.035f, 0f), 0.11f, 9);
                        SCyl(SM.White, new Vector3(-0.15f, 0.02f, 0.08f), new Vector3(-0.15f, 0.11f, 0.08f), 0.035f, 7);
                    });
            }
            // chairs stacked in the corner by the door
            for (int k = 0; k < 6; k++) FPut(SchoolChair, l - 1f, 1f + (k / 3) * 0.6f, 180f, (k % 3) * 0.13f, 0.8f);
            FPut(SchoolBin, l - 0.6f, 15.5f, 0f, 0f, 0.8f);
        }

        private static void SchoolKitchen()
        {
            float l = _fr.L;
            // the serving counter under the hatch: steel, with the wells of the bain-marie and a pile of plates
            SchoolOnTop(0.68f, 13f, 0f, 0f, () =>
            {
                SSolid(SM.Steel, new Vector3(0f, 0.44f, 0f), new Vector3(9.8f, 0.88f, 0.7f), null, FaceNoBottom);
                for (int i = 0; i < 5; i++) SB(SM.Black, -3.6f + i * 1.1f, 0.882f, 0f, 0.9f, 0.004f, 0.5f, FaceTop);
                for (int i = 0; i < 8; i++) SCyl(SM.White, new Vector3(3.6f, 0.88f + i * 0.015f, 0f), new Vector3(3.6f, 0.892f + i * 0.015f, 0f), 0.12f, 9);
            });
            // the range: three cookers side by side under a hood, big pots left on them
            SchoolOnTop(6.6f, 12f, 0f, 0f, () =>
            {
                for (int i = -1; i <= 1; i++)
                {
                    float x = i * 1.05f;
                    SSolid(SM.Steel, new Vector3(x, 0.44f, 0f), new Vector3(1f, 0.88f, 0.9f), null, FaceNoBottom);
                    SB(SM.Black, x, 0.884f, 0f, 0.94f, 0.008f, 0.84f, FaceNoBottom);
                    SB(SM.Black, x, 0.4f, 0.452f, 0.8f, 0.5f, 0.004f, 16);
                    SB(SM.Metal, x, 0.72f, 0.47f, 0.7f, 0.03f, 0.03f);
                    for (int b = 0; b < 4; b++) SCyl(SM.MetalDark, new Vector3(x + (b % 2 == 0 ? -0.22f : 0.22f), 0.888f, b < 2 ? -0.2f : 0.2f), new Vector3(x + (b % 2 == 0 ? -0.22f : 0.22f), 0.9f, b < 2 ? -0.2f : 0.2f), 0.11f, 8);
                }
                SCyl(SM.Steel, new Vector3(-1.27f, 0.9f, -0.2f), new Vector3(-1.27f, 1.3f, -0.2f), 0.2f, 10);
                SCyl(SM.Steel, new Vector3(0.22f, 0.9f, 0.2f), new Vector3(0.22f, 1.15f, 0.2f), 0.16f, 10);
                SCyl(SM.Black, new Vector3(0.22f, 1.151f, 0.2f), new Vector3(0.22f, 1.155f, 0.2f), 0.14f, 10);
                // the hood
                SBox(SM.Steel, new Vector3(0f, 2.3f, 0f), new Vector3(3.5f, 0.45f, 1.3f));
                SBox(SM.Steel, new Vector3(0f, 3f, 0f), new Vector3(0.6f, 1f, 0.6f), null, FaceSides);
            });
            FPut(SchoolSteelTable, 6.6f, 8.2f, 0f, 0f, 1.2f);
            FPut(SchoolSteelTable, 6.6f, 15.8f, 0f, 0f, 1.2f);
            SchoolTopple(FPut(SchoolSteelTable, 9.6f, 18.5f, 30f, 0f, 1.2f), 0.4f);
            // sinks on the back wall, tables under the east windows, fridges and shelves on the west wall
            foreach (float v in new[] { 4.5f, 6.4f, 9f })
                SchoolOnTop(l - 0.55f, v, 0f, 0f, () =>
                {
                    SSolid(SM.Steel, new Vector3(0f, 0.44f, 0f), new Vector3(1.7f, 0.88f, 0.66f), null, FaceNoBottom);
                    SB(SM.Black, -0.4f, 0.882f, 0f, 0.65f, 0.004f, 0.48f, FaceTop);
                    SB(SM.Black, 0.4f, 0.882f, 0f, 0.65f, 0.004f, 0.48f, FaceTop);
                    SCyl(SM.Steel, new Vector3(0f, 0.88f, -0.26f), new Vector3(0f, 1.2f, -0.26f), 0.018f, 6);
                    SCyl(SM.Steel, new Vector3(0f, 1.2f, -0.26f), new Vector3(0f, 1.15f, -0.05f), 0.015f, 6);
                });
            FRack(l - 0.47f, 12f, 0f, 3);
            FRack(l - 0.47f, 19.5f, 0f, 1);
            foreach (float u in new[] { 3f, 5.1f, 9.4f }) FPut(SchoolSteelTable, u, 23.35f, 90f, 0f, 1.2f);
            FPut(SchoolFridge, 6f, 0.6f, 90f, 0f, 1.2f);
            FPut(SchoolFridge, 6.85f, 0.6f, 90f, 0f, 1.2f);
            FRack(9.5f, 0.47f, 90f, 1);
            FRack(11.4f, 0.47f, 90f, 0);
            // pots and lids on the floor
            for (int i = 0; i < 6; i++)
            {
                var p = _fr.P(Rn(2.5f, l - 2f), Rn(2f, 22f));
                if (!SchoolFree(p, 0.8f)) continue;
                float r = Rn(0.1f, 0.2f);
                bool lid = i % 2 == 0;
                SchoolInline(() =>
                {
                    SCyl(SM.Steel, Vector3.zero, new Vector3(0f, lid ? 0.02f : r * 1.2f, 0f), r, 9);
                    if (!lid) SCol(new Vector3(0f, r * 0.6f, 0f), new Vector3(r * 1.8f, r * 1.2f, r * 1.8f));
                }, SP(p.x, p.y), Quaternion.identity);
            }
        }

        /// <summary>The PE changing rooms: a wall down the middle (boys / girls), benches under coat rails, lockers, things left behind.</summary>
        private static void SchoolChangingRoom()
        {
            float l = _fr.L, w = _fr.Wd, half = w * 0.5f;
            SchoolOnTop(l * 0.5f, half, 0f, 0f, () => SSolid(SM.WallGreen, new Vector3(0f, 1.75f, 0f), new Vector3(0.12f, 3.5f, l - 0.4f), null, FaceSides));
            for (int room = 0; room < 2; room++)
            {
                float v0 = room == 0 ? 0.2f : half + 0.06f, v1 = room == 0 ? half - 0.06f : w - 0.2f;
                foreach (var (v, rel) in new[] { (v0, 90f), (v1, 270f) })
                {
                    float into = rel == 90f ? 1f : -1f;
                    // the coat rail: a board with pegs, here and there something still hangs on it
                    SchoolOnTop(l * 0.5f - 1f, v, 1.7f, rel, () =>
                    {
                        SB(SM.WoodDark, 0f, 0f, 0.012f, l - 5f, 0.12f, 0.024f);
                        for (float x = -(l - 5.4f) * 0.5f; x < (l - 5.4f) * 0.5f; x += 0.4f)
                        {
                            SB(SM.Metal, x, -0.02f, 0.05f, 0.02f, 0.02f, 0.07f);
                            if (Chance(0.12f)) SB(Chance(0.5f) ? SM.Blue : SM.Seat, x, -0.4f, 0.07f, 0.34f, 0.7f, 0.08f);
                        }
                    });
                    for (float u = 2.2f; u < l - 3.2f; u += 2f)
                    {
                        if (Chance(0.15f)) continue;
                        var bench = FPut(SchoolBench, u, v + into * 0.42f, rel, 0f, 1f);
                        if (Chance(0.1f)) SchoolTopple(bench, 0.2f);
                    }
                }
                float mid = (v0 + v1) * 0.5f;
                for (float u = 3.5f; u < l - 4.5f; u += 3.2f)
                {
                    FPut(SchoolBench, u, mid - 0.2f, 90f, 0f, 1f);
                    SchoolNudge(FPut(SchoolBench, u, mid + 0.2f, 270f, 0f, 1f), 0.08f, 10f);
                }
                foreach (float v in new[] { mid - 1.45f, mid, mid + 1.45f })
                {
                    bool open = Chance(0.4f);
                    FPut("Locker_" + SM.LockerB.name + (open ? "_Open" : ""), () => SchoolLocker(SM.LockerB, open), l - 0.43f, v, 0f, 0f, 1.1f);
                }
                // a sports bag and a pair of shoes
                SchoolOnTop(Rn(3f, l - 5f), mid + Rn(-1.5f, 1.5f), 0f, Rn(0f, 180f), () =>
                {
                    SB(SM.Blue, 0f, 0.13f, 0f, 0.55f, 0.26f, 0.28f);
                    SB(SM.White, 0.5f, 0.05f, 0.2f, 0.26f, 0.1f, 0.1f);
                    SBR(SM.White, 0.62f, 0.05f, -0.05f, 0.26f, 0.1f, 0.1f, 0f, 40f, 0f);
                });
            }
        }
    }
}
