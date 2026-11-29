using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the rest of the basement - the cloakroom of wire-mesh cages (one per class), the kitchen store
    /// with its cold room, the caretaker's workshop, the archive (rows of shelves with binders), the showers and the
    /// weight room / mattress store under the gym.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>A wire-mesh panel in a steel frame between two plan points (along x or along y), from lo to hi above the floor.</summary>
        private static void SchoolMeshPanel(float x0, float y0, float x1, float y1, float lo, float hi, bool collide = true)
        {
            bool alongX = Mathf.Abs(x1 - x0) > Mathf.Abs(y1 - y0);
            float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(y1 - y0), fy = SchoolPlan.FloorY(_scFloor);
            var c = SP((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (lo + hi) * 0.5f);
            SBox(SM.Mesh, c, alongX ? new Vector3(len, hi - lo, 0.01f) : new Vector3(0.01f, hi - lo, len), null, alongX ? 48 : 3);
            foreach (float h in new[] { lo + 0.02f, hi - 0.02f })
                SBox(SM.Metal, SP((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, h), alongX ? new Vector3(len, 0.04f, 0.04f) : new Vector3(0.04f, 0.04f, len));
            SBox(SM.Metal, SP(x0, y0, (lo + hi) * 0.5f), new Vector3(0.04f, hi - lo, 0.04f));
            SBox(SM.Metal, SP(x1, y1, (lo + hi) * 0.5f), new Vector3(0.04f, hi - lo, 0.04f));
            if (collide) SchoolColP(alongX ? x0 : x0 - 0.04f, alongX ? y0 - 0.04f : y0, alongX ? x1 : x1 + 0.04f, alongX ? y1 + 0.04f : y1, fy + lo, fy + hi);
        }

        private static readonly string[] SchoolClasses = { "1A", "1B", "2A", "2B", "3A", "3B", "4A", "4B", "5A", "5B", "6A", "6B", "7A", "7B", "8A" };

        private static void SchoolCages(SchoolRoom r)
        {
            const float front = 17.4f, back = 23.8f, top = 2.5f;
            int n = SchoolClasses.Length;
            float x0 = r.R.xMin + 0.25f, cw = (r.R.width - 0.5f) / n;
            for (int i = 0; i < n; i++)
            {
                float a = x0 + i * cw, b = a + cw, mid = (a + b) * 0.5f;
                if (i > 0) SchoolMeshPanel(a, front, a, back, 0.05f, top);
                // the front: mesh either side of the gate and above it
                SchoolMeshPanel(a, front, mid - 0.55f, front, 0.05f, top);
                SchoolMeshPanel(mid + 0.55f, front, b, front, 0.05f, top);
                SchoolMeshPanel(mid - 0.55f, front, mid + 0.55f, front, 2.1f, top, false);
                if (Chance(0.35f)) SchoolMeshPanel(mid - 0.53f, front, mid + 0.53f, front, 0.08f, 2.06f); // the gate, shut
                else SchoolMeshPanel(mid - 0.53f, front, mid - 0.53f, front + 1.06f, 0.08f, 2.06f, false); // swung in
                // inside: a coat rail with what was never collected, a bench
                SCyl(SM.Metal, SP(a + 0.3f, back - 0.4f, 1.65f), SP(b - 0.3f, back - 0.4f, 1.65f), 0.02f, 6);
                foreach (float x in new[] { a + 0.35f, b - 0.35f }) SCyl(SM.Metal, SP(x, back - 0.4f, 0f), SP(x, back - 0.4f, 1.65f), 0.02f, 6);
                for (float x = a + 0.6f; x < b - 0.5f; x += 0.38f)
                {
                    float k = Rn(0f, 1f);
                    if (k < 0.72f) continue;
                    var m = k < 0.8f ? SM.Blue : k < 0.88f ? SM.Seat : k < 0.94f ? SM.Green : SM.MetalDark;
                    SBox(m, SP(x, back - 0.4f, 1.22f), new Vector3(0.34f, 0.8f, 0.1f), Quaternion.Euler(0f, Rn(-15f, 15f), 0f));
                }
                var bench = Put(SchoolBench, i % 2 == 0 ? a + 0.5f : b - 0.5f, (front + back) * 0.5f + 0.4f, 90f);
                if (Chance(0.15f)) SchoolTopple(bench, 0.2f);
                SBox(SM.Plate, SP(mid, front - 0.03f, 2.3f), new Vector3(0.7f, 0.22f, 0.015f));
                var label = Label3D("Cage", _scProps, SP(mid, front - 0.045f, 2.3f), SchoolFacing('N'), "KLASA " + SchoolClasses[i], new Color(0.9f, 0.88f, 0.8f, 1f), 0.024f, new Vector2(0.62f, 0.16f));
                label.gameObject.isStatic = false;
            }
            foreach (float x in new[] { 36f, 46f, 64f, 73f }) Put(SchoolBench, x, 15.45f, 180f);
            Put(SchoolBin, 31f, 15.45f, 0f);
        }

        private static void SchoolPantry()
        {
            float l = _fr.L, w = _fr.Wd, fy = SchoolPlan.FloorY(_scFloor);
            var q = _fr.Room.R;
            // the cold room in the north-west corner: thick white walls, a heavy door left ajar, hooks inside
            float cx = q.xMin + 5.2f, cy = q.yMin + 4.7f;
            SchoolBoxP(SM.White, q.xMin + 0.2f, cy - 0.15f, cx, cy, fy, fy + 2.6f, FaceAll, true);
            SchoolBoxP(SM.White, cx - 0.15f, q.yMin + 0.2f, cx, q.yMin + 1.6f, fy, fy + 2.6f, FaceAll, true);
            SchoolBoxP(SM.White, cx - 0.15f, q.yMin + 2.7f, cx, cy - 0.15f, fy, fy + 2.6f, FaceAll, true);
            SchoolBoxP(SM.White, cx - 0.15f, q.yMin + 1.6f, cx, q.yMin + 2.7f, fy + 2.05f, fy + 2.6f);
            SchoolBoxP(SM.White, q.xMin + 0.2f, q.yMin + 0.2f, cx, cy, fy + 2.6f, fy + 2.75f, FaceAll, true);
            SchoolInline(() =>
            {
                SSolid(SM.Steel, new Vector3(0.55f, 1f, 0f), new Vector3(1.1f, 2f, 0.1f));
                SB(SM.Metal, 0.95f, 1.05f, 0.09f, 0.06f, 0.4f, 0.08f);
            }, SP(cx + 0.03f, q.yMin + 1.6f), Quaternion.Euler(0f, 90f - 55f, 0f));
            SCyl(SM.Metal, SP(q.xMin + 0.6f, q.yMin + 0.6f, 2.1f), SP(q.xMin + 0.6f, cy - 0.5f, 2.1f), 0.02f, 6);
            for (int i = 0; i < 5; i++) SCyl(SM.Metal, SP(q.xMin + 0.6f, q.yMin + 1f + i * 0.7f, 2.1f), SP(q.xMin + 0.6f, q.yMin + 1f + i * 0.7f, 1.85f), 0.008f, 4);
            Put("Rack3", () => SchoolRack(3), q.xMin + 3.4f, q.yMin + 0.5f, 180f);
            SchoolInline(() => SSolid(SM.Metal, new Vector3(0f, 0.25f, 0f), new Vector3(1f, 0.5f, 0.7f)), SP(q.xMin + 2f, q.yMin + 2.5f, 2.75f), Quaternion.identity);
            // rows of shelving
            foreach (float u in new[] { 4f, 7f, 10f, 13f, 16f })
            foreach (float v in new[] { 3f, 4.9f, 6.8f, 11.4f, 13.3f, 15.2f, 19.2f, 21.1f })
            {
                if (Chance(0.12f)) continue;
                FRack(u, v, 0f, Chance(0.4f) ? 1 : Chance(0.5f) ? 0 : 3);
            }
            // sacks of potatoes, barrels, a pallet of crates
            for (int i = 0; i < 9; i++)
                SchoolOnTop(20.5f + (i % 3) * 0.5f, 2.5f + (i / 3) * 0.9f + (i % 2) * 0.2f, (i % 3 == 1 ? 0.3f : 0f), i * 31f, () =>
                {
                    SBall(SM.Cardboard, new Vector3(0f, 0.2f, 0f), new Vector3(0.42f, 0.22f, 0.3f), 8);
                });
            SchoolOnTop(21f, 3.4f, 0f, 0f, () => SCol(new Vector3(0f, 0.3f, 0f), new Vector3(2f, 0.6f, 2.8f)));
            foreach (var (u, v) in new[] { (21.5f, 8.5f), (22.3f, 9.2f), (21.4f, 9.6f) }) FPut(SchoolBarrel, u, v, 0f, 0f, 1f);
            for (int i = 0; i < 6; i++) SchoolCrate(_fr.P(1.2f + (i % 3) * 0.75f, 9.5f + (i / 3) * 0.1f), 0.68f, Rn(-5f, 5f), false, (i / 3) * 0.68f);
        }

        private static void SchoolWorkshop()
        {
            float l = _fr.L, w = _fr.Wd;
            // the workbench with a vice and the bolt cutters, the tool board above it
            SchoolOnTop(0.72f, 7.5f, 0f, 0f, () =>
            {
                SSolid(SM.Planks, new Vector3(0f, 0.86f, 0f), new Vector3(3.2f, 0.09f, 0.85f));
                for (int i = 0; i < 4; i++) SB(SM.Planks, i % 2 == 0 ? -1.45f : 1.45f, 0.41f, i < 2 ? -0.32f : 0.32f, 0.1f, 0.82f, 0.1f, FaceSides);
                SB(SM.Planks, 0f, 0.2f, 0f, 2.9f, 0.04f, 0.7f);
                SCol(new Vector3(0f, 0.4f, 0f), new Vector3(3.2f, 0.8f, 0.85f));
                SB(SM.MetalDark, -1.1f, 1f, -0.3f, 0.16f, 0.18f, 0.3f);
                SCyl(SM.Steel, new Vector3(-1.1f, 1.02f, -0.45f), new Vector3(-1.1f, 1.02f, -0.7f), 0.012f, 5);
                SBR(SM.Red, 0.3f, 0.93f, -0.1f, 0.03f, 0.03f, 0.5f, 0f, 20f, 0f);
                SBR(SM.Red, 0.36f, 0.93f, -0.1f, 0.03f, 0.03f, 0.5f, 0f, 8f, 0f);
                SBR(SM.MetalDark, 0.43f, 0.93f, 0.2f, 0.06f, 0.03f, 0.16f, 0f, 14f, 0f);
                SBR(SM.Wood, 1f, 0.93f, 0f, 0.3f, 0.03f, 0.03f, 0f, 40f, 0f);
                SB(SM.MetalDark, 1.12f, 0.94f, 0.1f, 0.1f, 0.05f, 0.04f);
                for (int i = 0; i < 4; i++) SCyl(i % 2 == 0 ? SM.White : SM.Blue, new Vector3(-0.3f + i * 0.14f, 0.905f, 0.28f), new Vector3(-0.3f + i * 0.14f, 1.05f, 0.28f), 0.05f, 7);
            });
            SchoolOnWall(0.2f, 7.5f, 1.75f, 180f, () =>
            {
                SB(SM.WoodDark, 0f, 0f, 0.012f, 2.8f, 1f, 0.02f);
                for (int i = 0; i < 12; i++)
                    SBR(i % 3 == 0 ? SM.Red : SM.Metal, -1.2f + (i % 6) * 0.48f, 0.22f - (i / 6) * 0.45f, 0.03f, 0.06f + (i % 4) * 0.04f, 0.3f, 0.02f, 0f, 0f, (i % 5 - 2) * 6f);
            }, 0f);
            for (float u = 2.6f; u < l - 1.5f; u += 1.95f) FRack(u, w - 0.47f, 270f, Chance(0.6f) ? 1 : 3);
            // the lawn mower, a ladder, paint tins, a heap of desks and chairs waiting to be mended
            SchoolOnTop(9f, 4.2f, 0f, 35f, () =>
            {
                SSolid(SM.Red, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.2f, 0.7f));
                SB(SM.MetalDark, 0f, 0.38f, 0.05f, 0.3f, 0.18f, 0.3f);
                for (int i = 0; i < 4; i++) SCyl(SM.Black, new Vector3(i % 2 == 0 ? -0.27f : 0.27f, 0.1f, i < 2 ? -0.28f : 0.28f), new Vector3(i % 2 == 0 ? -0.31f : 0.31f, 0.1f, i < 2 ? -0.28f : 0.28f), 0.1f, 8);
                foreach (float x in new[] { -0.22f, 0.22f }) SCyl(SM.Metal, new Vector3(x, 0.3f, -0.35f), new Vector3(x, 1f, -1f), 0.012f, 5);
                SCyl(SM.Metal, new Vector3(-0.22f, 1f, -1f), new Vector3(0.22f, 1f, -1f), 0.012f, 5);
            });
            SchoolOnTop(l - 1f, 5f, 0f, 0f, () =>
            {
                foreach (float x in new[] { -0.22f, 0.22f }) SBR(SM.Wood, x, 1.5f, -0.3f, 0.05f, 3.1f, 0.03f, -12f, 0f, 0f);
                for (int i = 0; i < 9; i++) SCyl(SM.Wood, new Vector3(-0.22f, 0.3f + i * 0.32f, -0.56f + i * 0.068f), new Vector3(0.22f, 0.3f + i * 0.32f, -0.56f + i * 0.068f), 0.015f, 5, false);
            });
            for (int i = 0; i < 7; i++)
                SchoolOnTop(3f + (i % 4) * 0.3f, 2f + (i / 4) * 0.3f + (i % 2) * 0.1f, 0f, 0f, () => SCyl(i % 3 == 0 ? SM.White : i % 3 == 1 ? SM.Green : SM.Rust, Vector3.zero, new Vector3(0f, 0.22f, 0f), 0.1f, 8));
            for (int i = 0; i < 4; i++)
            {
                var desk = FPut(SchoolDesk, 15.5f + (i % 2) * 1.5f, 5f + (i / 2) * 1.4f, Rn(0f, 360f), 0f, 1.2f);
                if (i % 2 == 0) SchoolTopple(desk, 0.6f, true);
                SchoolTopple(FPut(SchoolChair, 14.5f + i * 0.9f, 7.6f, Rn(0f, 360f), 0f, 1f), 0.2f, i % 2 == 1);
            }
            FPut(SchoolWheelbarrow, 12f, 2f, 60f, 0f, 1.2f);
            // a spare door leaning on the south wall
            SchoolOnTop(11f, 0.42f, 0f, 90f, () => SBox(SM.DoorWood, new Vector3(0f, 1.02f, 0f), new Vector3(1.1f, 2.05f, 0.045f), Quaternion.Euler(-9f, 0f, 0f)));
        }

        private static void SchoolArchive()
        {
            bool toppled = false;
            foreach (float u in new[] { 1.6f, 3.9f, 6.2f, 8.5f, 10.8f })
            foreach (float v in new[] { 1.5f, 3.4f, 5.3f, 7.2f, 9.1f, 13.5f, 15.4f, 17.3f, 19.2f, 21.1f })
            {
                if (Chance(0.07f)) continue;
                var rack = FRack(u, v, 0f, Chance(0.8f) ? 2 : 3);
                if (rack != null && !toppled && u > 5f && v > 14f)
                {
                    toppled = true;
                    rack.transform.rotation *= Quaternion.Euler(-40f, 0f, 0f);
                    rack.transform.position += Vector3.up * 0.14f;
                }
            }
            // boxes of files in the middle aisle, a desk by the door
            for (int i = 0; i < 7; i++) SchoolCrate(_fr.P(1.5f + i * 1.6f + Rn(-0.3f, 0.3f), 11.3f + Rn(-0.5f, 0.5f)), Rn(0.4f, 0.55f), Rn(0f, 90f), true);
            FPut(SchoolTeacherDesk, 12.6f, 12.2f, 180f, 0f, 1.2f);
            SchoolTopple(FPut(SchoolChair, 12.9f, 13.3f, 0f, 0f, 0.8f), 0.2f);
            FCabinet(_fr.L - 0.43f, 19f, 0f, true);
            FCabinet(_fr.L - 0.43f, 20.1f, 0f, false);
        }

        private static void SchoolShowers(SchoolRoom r)
        {
            var q = r.R;
            // stalls along the north wall: tiled partitions, a riser with a rose in each, one supply pipe above
            SchoolInline(() =>
            {
                for (int i = 0; i <= 19; i++)
                {
                    SSolid(SM.White, new Vector3(i * 1.15f, 1f, 0.65f), new Vector3(0.07f, 2f, 1.3f));
                    if (i == 19) break;
                    float x = i * 1.15f + 0.575f;
                    SCyl(SM.Steel, new Vector3(x, 1f, 0.06f), new Vector3(x, 2.25f, 0.06f), 0.014f, 5, false);
                    SCyl(SM.Steel, new Vector3(x, 2.1f, 0.06f), new Vector3(x, 2.02f, 0.4f), 0.012f, 5, false);
                    SCyl(SM.Steel, new Vector3(x, 2.02f, 0.4f), new Vector3(x, 1.98f, 0.41f), 0.06f, 8);
                    SB(SM.Rust, x - 0.08f, 1.05f, 0.05f, 0.06f, 0.06f, 0.06f);
                    SCyl(SM.Black, new Vector3(x, 0.002f, 0.7f), new Vector3(x, 0.005f, 0.7f), 0.07f, 8);
                }
                SCyl(SM.Rust, new Vector3(0f, 2.25f, 0.06f), new Vector3(21.85f, 2.25f, 0.06f), 0.025f, 6, false);
            }, SP(q.xMin + 23f, q.yMin + 0.2f), Quaternion.Euler(0f, 180f, 0f));
            SchoolBoxP(SM.Black, q.xMin + 1.1f, q.yMin + 1.7f, q.xMin + 23f, q.yMin + 1.85f, SchoolPlan.FloorY(_scFloor), SchoolPlan.FloorY(_scFloor) + 0.004f, FaceTop);
            // wash basins on the west wall, benches in the middle, lockers by the south wall
            for (int i = 0; i < 6; i++) Put(SchoolSink, q.xMin + 0.2f, q.yMin + 3f + i * 1.1f, SchoolInYaw('W'));
            foreach (float y in new[] { 5.5f, 9.5f })
            for (int i = 0; i < 5; i++)
            {
                if (Chance(0.2f)) continue;
                var bench = Put(SchoolBench, q.xMin + 5f + i * 3.6f, q.yMin + y, 0f);
                if (Chance(0.15f)) SchoolTopple(bench, 0.2f);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = q.xMin + 2f + i * 1.42f + (i > 3 ? 4.5f : 0f);
                bool open = Chance(0.4f);
                if (SchoolFree(new Vector2(x, q.yMax - 0.43f), 1.2f)) Put("Locker_" + SM.LockerA.name + (open ? "_Open" : ""), () => SchoolLocker(SM.LockerA, open), x, q.yMax - 0.43f, 0f);
            }
            for (int i = 0; i < 9; i++) SchoolPuddle(new Vector2(q.xMin + Rn(2f, 22f), q.yMin + Rn(1f, 4f)), Rn(0.8f, 1.8f));
            SchoolPipe(SM.Rust, SP(q.xMin + 0.5f, q.yMin + 12.8f, 2.9f), SP(q.xMin + 23f, q.yMin + 12.8f, 2.9f), 0.08f);
        }

        private static void SchoolWeightRoom()
        {
            float l = _fr.L, w = _fr.Wd;
            // stacks of gym mattresses
            foreach (var (u, v, count) in new[] { (2f, 3f, 12), (2f, 5.6f, 8), (4.6f, 3.2f, 5) })
                SchoolOnTop(u, v, 0f, 90f, () =>
                {
                    for (int i = 0; i < count; i++)
                        SBox(i % 4 == 3 ? SM.Seat : SM.Blue, new Vector3(Rn(-0.06f, 0.06f), 0.06f + i * 0.12f, Rn(-0.05f, 0.05f)), new Vector3(2f, 0.115f, 1f), Quaternion.Euler(0f, Rn(-3f, 3f), 0f));
                    SCol(new Vector3(0f, count * 0.06f, 0f), new Vector3(2.05f, count * 0.12f, 1.05f));
                });
            // two bench presses, a dumbbell rack, the punch bag
            foreach (float v in new[] { 11f, 14.5f })
                SchoolOnTop(5f, v, 0f, 0f, () =>
                {
                    SB(SM.Seat, 0f, 0.45f, 0f, 0.32f, 0.08f, 1.3f);
                    SB(SM.MetalDark, 0f, 0.2f, 0.5f, 0.05f, 0.4f, 0.05f);
                    SB(SM.MetalDark, 0f, 0.2f, -0.5f, 0.3f, 0.4f, 0.05f);
                    foreach (float x in new[] { -0.55f, 0.55f }) SB(SM.MetalDark, x, 0.55f, -0.55f, 0.05f, 1.1f, 0.05f);
                    SCyl(SM.Steel, new Vector3(-1.05f, 1.1f, -0.5f), new Vector3(1.05f, 1.1f, -0.5f), 0.016f, 6);
                    foreach (float x in new[] { -0.9f, -0.83f, 0.83f, 0.9f }) SCyl(SM.MetalDark, new Vector3(x - 0.02f, 1.1f, -0.5f), new Vector3(x + 0.02f, 1.1f, -0.5f), 0.21f, 12);
                    SCol(new Vector3(0f, 0.6f, -0.1f), new Vector3(1.3f, 1.2f, 1.4f));
                });
            SchoolOnTop(0.55f, 13f, 0f, 180f, () =>
            {
                SSolid(SM.MetalDark, new Vector3(0f, 0.3f, 0f), new Vector3(2.4f, 0.06f, 0.4f));
                SB(SM.MetalDark, -1.1f, 0.15f, 0f, 0.05f, 0.3f, 0.4f);
                SB(SM.MetalDark, 1.1f, 0.15f, 0f, 0.05f, 0.3f, 0.4f);
                for (int i = 0; i < 8; i++)
                {
                    float x = -0.95f + i * 0.27f, r = 0.06f + (i / 2) * 0.012f;
                    SCyl(SM.Steel, new Vector3(x, 0.33f + r, -0.12f), new Vector3(x, 0.33f + r, 0.12f), 0.014f, 5);
                    SCyl(SM.Black, new Vector3(x, 0.33f + r, -0.16f), new Vector3(x, 0.33f + r, -0.09f), r, 8);
                    SCyl(SM.Black, new Vector3(x, 0.33f + r, 0.09f), new Vector3(x, 0.33f + r, 0.16f), r, 8);
                }
            });
            SchoolOnTop(9f, 22f, 0f, 0f, () =>
            {
                SCyl(SM.Seat, new Vector3(0f, 0.9f, 0f), new Vector3(0f, 2.1f, 0f), 0.19f, 12);
                SCyl(SM.MetalDark, new Vector3(0f, 2.1f, 0f), new Vector3(0f, 3.5f, 0f), 0.012f, 4, false);
                SCol(new Vector3(0f, 1.5f, 0f), new Vector3(0.34f, 1.2f, 0.34f));
            });
            // a dull steel mirror wall, medicine balls, plates leaning on the wall, wall bars
            for (int i = 0; i < 4; i++) SchoolOnWall(0.2f, 17.5f + i * 1.55f, 1.3f, 180f, () => SB(SM.Steel, 0f, 0f, 0.008f, 1.5f, 1.9f, 0.012f), 0f);
            foreach (var (u, v, m) in new[] { (7.5f, 18f, SM.Seat), (8.1f, 18.5f, SM.Black), (3.5f, 8.5f, SM.Seat), (10.5f, 7f, SM.Black) })
                SBall(m, SP(_fr.P(u, v).x, _fr.P(u, v).y, 0.17f), Vector3.one * 0.17f, 9);
            for (int i = 0; i < 4; i++)
                SchoolOnTop(0.3f, 9.2f + i * 0.2f, 0.2f, 0f, () => SCyl(SM.MetalDark, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.03f, 0.04f), 0.21f - i * 0.02f, 12));
            for (int i = 0; i < 3; i++) FPut(SchoolWallBars, 6f + i * 1.02f, w - 0.2f, 270f, 0f, 0f);
            for (int i = 0; i < 2; i++) FPut(SchoolGymBench, 11f, 9f + i * 5f, 20f + i * 50f, 0f, 1f);
            FPut(SchoolVaultBox, 11.5f, 26f, 10f, 0f, 1f);
        }
    }
}
