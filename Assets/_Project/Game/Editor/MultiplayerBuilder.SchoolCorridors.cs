using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: corridors (runs of pupils' lockers, benches, display cases, notice boards, extinguishers and bins
    /// along the walls, wherever no door or window is in the way), the entrance hall, the lift nook, cleaners'
    /// closets and the toilets with their cabins.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void SchoolCorridor(SchoolRoom r)
        {
            bool hz = r.R.width >= r.R.height, cellar = r.Floor < 0;
            float a0 = hz ? r.R.xMin : r.R.yMin, a1 = hz ? r.R.xMax : r.R.yMax;
            var paints = new[] { SM.LockerA, SM.LockerB, SM.LockerC };
            float[] widths = { 1.4f, 1.8f, 1.7f, 1.7f, 0.4f, 0.4f };
            Vector2 P(float along, float across) => hz ? new Vector2(along, across) : new Vector2(across, along);
            foreach (char side in hz ? "NS" : "WE")
            {
                float into = side == 'N' || side == 'W' ? 1f : -1f, yaw = SchoolInYaw(side), s = a0 + 1f + Rn(0f, 2f);
                int run = 0, paint = _rnd.Next(3);
                while (s < a1 - 1.5f)
                {
                    int kind = 0;
                    if (run == 0)
                    {
                        float k = Rn(0f, 1f);
                        kind = k < 0.4f ? 0 : k < 0.58f ? 1 : k < 0.7f ? 2 : k < 0.8f ? 3 : k < 0.9f ? 4 : 5;
                        if (kind == 0) { run = cellar ? 1 : _rnd.Next(2, 6); paint = _rnd.Next(3); }
                    }
                    float width = cellar && kind == 0 ? 1f : widths[kind], mid = s + width * 0.5f;
                    float face = SchoolWallFace(r, side, mid);
                    bool ok = !float.IsNaN(face) && Mathf.Approximately(SchoolWallFace(r, side, s + 0.05f), face) && Mathf.Approximately(SchoolWallFace(r, side, s + width - 0.05f), face);
                    for (int i = 0; ok && i < 3; i++)
                    {
                        var q = P(s + width * i * 0.5f, face + into * 0.3f);
                        ok = SchoolFree(q, 0.95f) && !SchoolByWindow(q, 0.65f);
                    }
                    if (!ok) { s += 0.7f; run = 0; continue; }
                    var wall = P(mid, face);
                    switch (kind)
                    {
                        case 0:
                        {
                            var p = P(mid, face + into * 0.23f);
                            bool open = Chance(0.3f);
                            if (cellar) Put(open ? "CabinetOpen" : "Cabinet", () => SchoolCabinet(open), p.x, p.y, yaw);
                            else
                            {
                                var m = paints[paint];
                                Put("Locker_" + m.name + (open ? "_Open" : ""), () => SchoolLocker(m, open), p.x, p.y, yaw);
                            }
                            run--;
                            s += width + (run == 0 ? 0.8f : 0.01f);
                            continue;
                        }
                        case 1:
                        {
                            var p = P(mid, face + into * 0.24f);
                            var bench = Put(SchoolBench, p.x, p.y, yaw);
                            if (Chance(0.12f)) SchoolTopple(bench, 0.2f);
                            break;
                        }
                        case 2:
                            if (cellar) { var p = P(mid, face + into * 0.27f); Put("Rack3", () => SchoolRack(3), p.x, p.y, yaw); }
                            else Put(SchoolShowcase, wall.x, wall.y, yaw);
                            break;
                        case 3:
                            if (cellar) SchoolCrate(P(mid, face + into * 0.45f), 0.7f, Rn(-10f, 10f));
                            else Put(SchoolNoticeBoard, wall.x, wall.y, yaw);
                            break;
                        case 4: Put(SchoolExtinguisher, wall.x, wall.y, yaw); break;
                        default:
                        {
                            var p = P(mid, face + into * 0.22f);
                            var bin = Put(SchoolBin, p.x, p.y, yaw);
                            if (Chance(0.3f)) SchoolTopple(bin, 0.16f);
                            break;
                        }
                    }
                    s += width + Rn(0.8f, 2.4f);
                }
            }
        }

        private static void SchoolHall(SchoolRoom r)
        {
            // two columns, benches by the walls, the notice board, a dead palm, the doormat
            foreach (float x in new[] { 49.5f, 60.5f })
                SchoolInline(() => SSolid(SM.WallGreen, new Vector3(0f, 1.75f, 0f), new Vector3(0.6f, 3.5f, 0.6f), null, FaceSides), SP(x, 19.5f), Quaternion.identity);
            Put(SchoolBench, 65.55f, 18f, 270f); Put(SchoolBench, 65.55f, 21.5f, 270f);
            Put(SchoolNoticeBoard, 66f, 16.1f, 270f);
            Put(SchoolShowcase, 66f, 19.75f, 270f);
            Put(SchoolBin, 57.3f, 23.4f, 0f);
            SchoolPlant(45f, 23f, 1.7f);
            SchoolPlant(64.8f, 23.2f, 1.4f);
            SBox(SM.Black, SP(55f, 22.9f, 0.006f), new Vector3(2.4f, 0.012f, 1.4f), null, FaceNoBottom);
            // the school's name outside over the entrance
            var name = Label3D("SchoolName", _scProps, SP(55f, 24.02f, 3.15f), SchoolFacing('S'), "PUBLIC SCHOOL No. 13", new Color(0.75f, 0.72f, 0.62f, 0.9f), 0.06f, new Vector2(9f, 0.5f));
            SchoolBack(name, SM.SignWhite, 9.6f, 0.8f, 0.04f, SM.MetalDark, true);
            name.gameObject.isStatic = false;
        }

        /// <summary>A pot with what is left of a plant: bare stalks.</summary>
        private static void SchoolPlant(float x, float y, float height)
        {
            SchoolInline(() =>
            {
                SCyl(SM.Rust, Vector3.zero, new Vector3(0f, 0.4f, 0f), 0.22f, 9);
                SCyl(SM.Dirt, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0.405f, 0f), 0.2f, 9);
                for (int i = 0; i < 5; i++)
                {
                    var tip = Quaternion.Euler(0f, i * 72f, 0f) * new Vector3(0.25f + i * 0.04f, height * (0.6f + i * 0.08f), 0f);
                    SCyl(SM.Bark, new Vector3(0f, 0.4f, 0f), tip, 0.012f, 4);
                    SCard(SM.Weeds, tip - Vector3.up * 0.3f, Quaternion.Euler(0f, i * 72f, 0f) * Vector3.right * 0.5f, Vector3.up * 0.35f);
                }
                SCol(new Vector3(0f, 0.25f, 0f), new Vector3(0.4f, 0.5f, 0.4f));
            }, SP(x, y), Quaternion.identity);
        }

        /// <summary>The nook by the north-east stairs: the lift that no longer runs (a blind shaft with its door), a bench.</summary>
        private static void SchoolNook(SchoolRoom r)
        {
            SchoolBoxP(SM.WallGreen, 95f, 0.2f, 99f, 4.4f, SchoolPlan.FloorY(_scFloor), SchoolCeilY(r), FaceSides, true);
            SchoolInline(() =>
            {
                SB(SM.Steel, -0.46f, 1.05f, 0.012f, 0.9f, 2.1f, 0.02f);
                SB(SM.Steel, 0.46f, 1.05f, 0.012f, 0.9f, 2.1f, 0.02f);
                SB(SM.MetalDark, 0f, 1.05f, 0.016f, 0.02f, 2.1f, 0.02f);
                SB(SM.Metal, 0f, 2.16f, 0.02f, 2f, 0.12f, 0.04f);
                SB(SM.Metal, -0.96f, 1.08f, 0.02f, 0.08f, 2.16f, 0.04f);
                SB(SM.Metal, 0.96f, 1.08f, 0.02f, 0.08f, 2.16f, 0.04f);
                SB(SM.MetalDark, 1.2f, 1.15f, 0.012f, 0.12f, 0.2f, 0.02f);
                SBR(SM.Planks, 0f, 1.1f, 0.05f, 2.1f, 0.14f, 0.025f, 0f, 0f, 14f);
                SBR(SM.Planks, 0f, 1.3f, 0.07f, 2.1f, 0.14f, 0.025f, 0f, 0f, -11f);
            }, SP(97f, 4.4f), Quaternion.Euler(0f, 180f, 0f));
            SBox(SM.Plate, SP(97f, 4.412f, 2.42f), new Vector3(1.5f, 0.2f, 0.02f));
            var label = Label3D("LiftPlate", _scProps, SP(97f, 4.426f, 2.42f), SchoolFacing('S'), "ELEVATOR OUT OF ORDER", new Color(0.9f, 0.88f, 0.8f, 1f), 0.022f, new Vector2(1.4f, 0.15f));
            label.gameObject.isStatic = false;
            Put(SchoolBench, 103.55f, 5.5f, 270f);
            Put(SchoolExtinguisher, 99f, 2.6f, 90f);
            if (_scFloor == 1) SchoolPlant(100f, 3f, 1.5f);
        }

        /// <summary>A cleaner's closet: shelving, buckets, a mop, boxes, stacked chairs.</summary>
        private static void SchoolCloset()
        {
            float l = _fr.L, w = _fr.Wd;
            for (float u = 2.2f; u < l - 2f; u += 1.95f) FRack(u, 0.47f, 90f, Chance(0.5f) ? 0 : 3);
            for (int i = 0; i < 3; i++)
            {
                var p = _fr.P(1.2f + i * 0.5f, w - 0.6f - (i % 2) * 0.3f);
                if (!SchoolFree(p, 0.8f)) continue;
                SchoolInline(() =>
                {
                    SCyl(i == 1 ? SM.Blue : SM.Metal, Vector3.zero, new Vector3(0f, 0.3f, 0f), 0.15f, 9);
                    SCol(new Vector3(0f, 0.15f, 0f), new Vector3(0.28f, 0.3f, 0.28f));
                }, SP(p.x, p.y), Quaternion.identity);
            }
            var mop = _fr.P(0.5f, w - 0.4f);
            SchoolInline(() =>
            {
                SCyl(SM.Wood, new Vector3(0f, 0f, 0f), new Vector3(0.12f, 1.5f, -0.2f), 0.015f, 5);
                SB(SM.Paper, 0f, 0.05f, 0f, 0.3f, 0.1f, 0.12f);
            }, SP(mop.x, mop.y), Quaternion.Euler(0f, _fr.Yaw, 0f));
            for (int i = 0; i < 3; i++)
            {
                var chair = FPut(SchoolChair, l - 1.3f, w - 0.7f, 90f, i * 0.12f, 0.8f);
                if (chair == null) break;
            }
            SchoolCrate(_fr.P(4.5f, w - 0.65f), 0.5f, 12f, true);
            SchoolCrate(_fr.P(5.2f, w - 0.6f), 0.4f, -8f, true);
        }

        private static void SchoolToilets(SchoolRoom r)
        {
            var q = r.R;
            float y0 = SchoolPlan.FloorY(_scFloor), y1 = SchoolCeilY(r);
            if (q.width < 5f)
            {
                // the staff toilet: two cabins by the west wall, a basin opposite the door
                SchoolCabins('W', q.xMin + 0.2f, q.yMin + 0.5f, q.yMin + 3.5f, 2);
                Put(SchoolSink, q.xMax - 0.2f, q.yMin + 5.6f, SchoolInYaw('E'));
                Put(SchoolBin, q.xMax - 0.5f, q.yMin + 6.6f, 0f);
                return;
            }
            // pupils' toilets: a wall across the room splits it into the boys' (north) and the girls' (south) part
            float wy = q.yMin + 7f;
            SchoolBoxP(SM.WallTile, q.xMin + 0.2f, wy - 0.06f, q.xMax - 0.2f, wy + 0.06f, y0, y1, FaceSides, true);
            SchoolCabins('S', wy - 0.06f, q.xMin + 0.3f, q.xMin + 4.3f, 4);
            for (int i = 0; i < 3; i++) Put(SchoolUrinal, q.xMin + 1.2f + i * 0.9f, q.yMin + 0.2f, SchoolInYaw('N'));
            for (int i = 0; i < 3; i++) Put(SchoolSink, q.xMin + 5.6f + i * 0.95f, wy - 0.06f, SchoolInYaw('S'));
            SchoolCabins('N', wy + 0.06f, q.xMin + 0.3f, q.xMin + 5.3f, 5);
            for (int i = 0; i < 3; i++) Put(SchoolSink, q.xMin + 2f + i * 0.95f, q.yMax - 0.2f, SchoolInYaw('S'));
            Put(SchoolBin, q.xMax - 0.5f, wy - 0.5f, 0f);
            Put(SchoolBin, q.xMax - 0.5f, wy + 0.5f, 0f);
        }

        /// <summary>
        /// Toilet cabins along the wall on <paramref name="side"/> of the room (the wall face at plan coordinate
        /// <paramref name="wall"/>), filling <paramref name="a"/>..<paramref name="b"/> along it: partitions, doors (most open), bowls.
        /// </summary>
        private static void SchoolCabins(char side, float wall, float a, float b, int n)
        {
            bool h = side == 'N' || side == 'S';
            float start = side == 'N' || side == 'E' ? b : a, cw = (b - a) / n;
            const float depth = 1.5f;
            var origin = h ? SP(start, wall) : SP(wall, start);
            SchoolInline(() =>
            {
                for (int i = 0; i <= n; i++) SSolid(SM.DoorGrey, new Vector3(i * cw, 1.1f, depth * 0.5f), new Vector3(0.03f, 1.9f, depth));
                for (int i = 0; i < n; i++)
                {
                    float x0 = i * cw, state = Rn(0f, 1f);
                    SSolid(SM.DoorGrey, new Vector3(x0 + 0.09f, 1.1f, depth), new Vector3(0.18f, 1.9f, 0.03f));
                    SSolid(SM.DoorGrey, new Vector3(x0 + cw - 0.09f, 1.1f, depth), new Vector3(0.18f, 1.9f, 0.03f));
                    float dw = cw - 0.36f;
                    if (state < 0.25f) SSolid(SM.White, new Vector3(x0 + cw * 0.5f, 1.1f, depth), new Vector3(dw, 1.8f, 0.025f)); // shut
                    else
                    {
                        // swung into the cabin
                        float ang = state < 0.6f ? 80f : 35f;
                        var rot = Quaternion.Euler(0f, ang, 0f);
                        SBox(SM.White, new Vector3(x0 + 0.18f, 1.1f, depth) + rot * new Vector3(dw * 0.5f, 0f, 0f), new Vector3(dw, 1.8f, 0.025f), rot);
                    }
                    SSub(SchoolToilet, new Vector3(x0 + cw * 0.5f, 0f, 0.42f));
                }
            }, origin, Quaternion.Euler(0f, SchoolInYaw(side), 0f));
        }
    }
}
