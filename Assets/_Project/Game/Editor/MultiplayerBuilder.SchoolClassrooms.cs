using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: teaching rooms. An ordinary classroom (blackboard, teacher's desk, rows of desks and chairs left
    /// in disorder, cupboards at the back), the laboratories (chemistry with sinks and bottles, biology with the
    /// skeleton, physics with its apparatus), the chemistry store, the music room, the art room, the computer room.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static readonly string[] SchoolChalk =
        {
            "NO CLASSES TODAY", "WHO IS HIDING?", "STAY AFTER THE BELL", "2 + 2 = 5", "SILENCE!", "ON DUTY: NOBODY", "TOPIC: NOTHING", "BACK IN 5 MINUTES",
        };

        /// <summary>The blackboard on the wall the room faces, moved aside if a door is in the way; sometimes with chalk writing.</summary>
        private static void SchoolBoard()
        {
            foreach (float off in new[] { 0f, -1f, 1f, -1.9f, 1.9f, -2.8f, 2.8f })
            {
                float v = _fr.Wd * 0.5f + off;
                if (v < 1.9f || v > _fr.Wd - 1.9f) continue;
                if (!SchoolFree(_fr.P(0.2f, v - 1.6f), 0.4f) || !SchoolFree(_fr.P(0.2f, v + 1.6f), 0.4f) || !SchoolFree(_fr.P(0.2f, v), 0.6f)) continue;
                var p = _fr.P(0.2f, v);
                Put(SchoolBlackboard, p.x, p.y, _fr.Yaw + 180f);
                if (Chance(0.5f))
                {
                    var tp = _fr.P(0.245f, v + Rn(-0.5f, 0.5f));
                    var chalk = Label3D("Chalk", _scProps, SP(tp.x, tp.y, 1.6f + Rn(-0.2f, 0.2f)), Quaternion.Euler(0f, _fr.Yaw, Rn(-4f, 4f)),
                        SchoolChalk[_rnd.Next(SchoolChalk.Length)], new Color(0.86f, 0.86f, 0.8f, 0.75f), 0.035f, new Vector2(2.2f, 0.4f), FontStyle.Normal);
                    chalk.gameObject.isStatic = false;
                }
                return;
            }
        }

        /// <summary>Rows of two-seat desks with their chairs between depths u0..u1 and widths v0..v1: gaps, shoved and toppled ones.</summary>
        private static void SchoolDeskRows(float u0, float u1, float v0, float v1)
        {
            int cols = Mathf.Max(1, Mathf.FloorToInt((v1 - v0 + 0.7f) / 1.95f));
            float pitch = (v1 - v0) / cols;
            for (float u = u0; u < u1; u += 1.55f)
            for (int c = 0; c < cols; c++)
            {
                float v = v0 + pitch * (c + 0.5f);
                if (Chance(0.1f)) continue;
                var desk = FPut(SchoolDesk, u, v, 0f, 0f, 1.1f);
                if (desk == null) continue;
                float r = Rn(0f, 1f);
                if (r < 0.07f) SchoolTopple(desk, 0.6f, true);
                else if (r < 0.32f) SchoolNudge(desk, 0.22f, 20f);
                for (int s = -1; s <= 1; s += 2)
                {
                    if (Chance(0.22f)) continue;
                    var chair = FPut(SchoolChair, u + 0.56f, v + s * 0.3f, 0f, 0f, 0.8f);
                    float q = Rn(0f, 1f);
                    if (q < 0.14f) SchoolTopple(chair, 0.2f, q < 0.06f);
                    else if (q < 0.5f) SchoolNudge(chair, 0.18f, 35f);
                }
            }
        }

        /// <summary>Cupboards along the back wall and a notice board on a side wall without windows.</summary>
        private static void SchoolBackWall(int most = 3)
        {
            int n = 0;
            for (float v = 0.8f; v < _fr.Wd - 0.7f && n < most; v += 1.05f)
            {
                if (Chance(0.4f)) continue;
                if (FCabinet(_fr.L - 0.43f, v, 0f, Chance(0.3f)) != null) n++;
            }
            foreach (var (v, rel) in new[] { (0.2f, 90f), (_fr.Wd - 0.2f, 270f) })
            {
                var p = _fr.P(_fr.L * 0.55f, v);
                if (SchoolByWindow(p, 1.8f) || !SchoolFree(p, 1.3f)) continue;
                Put(SchoolNoticeBoard, p.x, p.y, _fr.Yaw + rel);
                break;
            }
        }

        private static void SchoolTeacherCorner()
        {
            FPut(SchoolTeacherDesk, 1.75f, _fr.Wd * 0.72f, 180f, 0f, 1.2f);
            var chair = FPut(SchoolChair, 1.05f, _fr.Wd * 0.72f, 180f, 0f, 0.8f);
            if (Chance(0.3f)) SchoolTopple(chair, 0.2f);
            else SchoolNudge(chair, 0.1f, 40f);
        }

        private static void SchoolClassroom()
        {
            SchoolBoard();
            SchoolTeacherCorner();
            SchoolDeskRows(3.2f, _fr.L - 1.4f, 0.9f, _fr.Wd - 0.9f);
            SchoolBackWall();
        }

        /// <summary>Chemistry / biology / physics: a demonstration bench under the board, benches with stools, the room's own exhibits.</summary>
        private static void SchoolLab(SchoolRoom r)
        {
            bool chem = r.Use == SchoolUse.Chem, bio = r.Use == SchoolUse.Bio;
            float l = _fr.L, w = _fr.Wd;
            SchoolBoard();
            FPut("LabBenchSink", () => SchoolLabBench(true), 1.9f, w * 0.5f, 180f, 0f, 1.4f);
            int cols = Mathf.Max(1, Mathf.FloorToInt((w - 1.4f) / 3.4f));
            float pitch = (w - 1.4f) / cols;
            for (float u = 4.2f; u < l - 1.6f; u += 2.3f)
            for (int c = 0; c < cols; c++)
            {
                float v = 0.7f + pitch * (c + 0.5f);
                var bench = chem ? FPut("LabBenchSink", () => SchoolLabBench(true), u, v, 0f, 0f, 1.5f) : FPut("LabBench", () => SchoolLabBench(false), u, v, 0f, 0f, 1.5f);
                if (bench == null) continue;
                for (int s = -1; s <= 1; s += 2)
                {
                    if (Chance(0.25f)) continue;
                    var stool = FPut(SchoolStool, u + 0.8f, v + s * 0.6f, 0f, 0f, 0.7f);
                    if (Chance(0.2f)) SchoolTopple(stool, 0.17f, true);
                    else SchoolNudge(stool, 0.2f, 0f);
                }
            }
            SchoolBackWall(2);
            // jar shelves on the side wall without windows
            foreach (var (v, rel) in new[] { (0.2f, 90f), (w - 0.2f, 270f) })
            {
                if (SchoolByWindow(_fr.P(l * 0.4f, v), 1.8f)) continue;
                for (float u = 3f; u < l - 3f; u += 4.5f)
                {
                    var p = _fr.P(u, v);
                    if (SchoolFree(p, 1.2f)) Put(SchoolJarShelf, p.x, p.y, _fr.Yaw + rel);
                }
                break;
            }
            if (bio)
            {
                FPut(SchoolSkeleton, 1.2f, 1.1f, 150f, 0f, 0.8f);
                FPut(SchoolGlobe, 1.9f, w * 0.5f - 0.7f, 0f, 0.91f, 0f);
            }
            else if (!chem)
            {
                FPut(SchoolGenerator, 1.9f, w * 0.5f - 0.7f, 0f, 0.91f, 0f);
                FPut(SchoolGlobe, 1.9f, w * 0.5f + 0.9f, 40f, 0.91f, 0f);
            }
        }

        /// <summary>The chemistry store: shelves of reagents, a locked cupboard, crates.</summary>
        private static void SchoolChemStore()
        {
            float l = _fr.L, w = _fr.Wd;
            for (float v = 1.3f; v < w - 1f; v += 1.95f) FRack(0.47f, v, 180f, 1);
            FRack(l - 0.47f, w - 1.4f, 0f, 3);
            FCabinet(l - 0.43f, 1f, 0f, false);
            FTable(l * 0.5f, w * 0.5f, 90f, 1.6f, 0.8f);
            var p = _fr.P(l * 0.5f, w * 0.5f);
            for (int i = 0; i < 5; i++)
                SchoolInline(() => SCyl(i % 2 == 0 ? SM.Green : SM.White, Vector3.zero, new Vector3(0f, 0.12f + i * 0.03f, 0f), 0.035f, 7), SP(p.x + Rn(-0.3f, 0.3f), p.y + Rn(-0.6f, 0.6f), 0.75f), Quaternion.identity);
            for (int i = 0; i < 3; i++) SchoolCrate(_fr.P(l - 1.2f - i * 0.2f, w * 0.5f + i * 0.75f), 0.55f + i * 0.08f, i * 13f);
        }

        /// <summary>A wooden crate or a cardboard box standing on the floor (batched, with a collider).</summary>
        private static void SchoolCrate(Vector2 p, float size, float yaw, bool cardboard = false, float h = 0f)
        {
            if (!SchoolFree(p, 0.9f)) return;
            SchoolInline(() => SSolid(cardboard ? SM.Cardboard : SM.Crate, new Vector3(0f, size * 0.5f, 0f), new Vector3(size, size, size), null, FaceNoBottom), SP(p.x, p.y, h), Quaternion.Euler(0f, yaw, 0f));
        }

        private static void SchoolMusicRoom()
        {
            float l = _fr.L, w = _fr.Wd;
            SchoolBoard();
            FPut(SchoolPiano, 1.2f, 1.6f, 90f, 0f, 1.2f);
            FPut(SchoolStool, 1.2f, 2.5f, 0f, 0f, 0.7f);
            SchoolTeacherCorner();
            // chairs in arcs facing the board, a few music stands among them
            for (int row = 0; row < 4; row++)
            {
                float radius = 4.2f + row * 1.3f;
                int n = 6 + row * 2;
                for (int i = 0; i < n; i++)
                {
                    float a = Mathf.Lerp(-50f, 50f, i / (n - 1f)) * Mathf.Deg2Rad, u = 0.8f + radius * Mathf.Cos(a), v = w * 0.5f + radius * Mathf.Sin(a);
                    if (u > l - 0.8f || v < 0.7f || v > w - 0.7f || Chance(0.25f)) continue;
                    var chair = FPut(SchoolChair, u, v, -a * Mathf.Rad2Deg, 0f, 0.8f);
                    if (Chance(0.15f)) SchoolTopple(chair, 0.2f);
                    if (row < 2 && i % 3 == 1) FPut(SchoolMusicStand, u - 0.6f, v, 180f - a * Mathf.Rad2Deg, 0f, 0.7f);
                }
            }
            SchoolBackWall(2);
        }

        private static void SchoolArtRoom()
        {
            float l = _fr.L, w = _fr.Wd;
            SchoolBoard();
            for (int i = 0; i < 7; i++)
            {
                float u = Rn(3f, l - 1.6f), v = Rn(1.3f, w - 1.3f);
                var easel = FPut("Easel" + i % 4, () => SchoolEasel(i % 4), u, v, Rn(120f, 240f), 0f, 1f);
                if (easel != null && Chance(0.2f)) SchoolTopple(easel, 0.12f);
                if (Chance(0.6f)) FPut(SchoolStool, u + 0.7f, v + Rn(-0.3f, 0.3f), 0f, 0f, 0.7f);
            }
            FTable(1.6f, w * 0.3f, 0f, 2f, 0.8f);
            var t = _fr.P(1.6f, w * 0.3f);
            for (int i = 0; i < 6; i++)
            {
                var m = i % 3 == 0 ? SM.Red : i % 3 == 1 ? SM.Blue : SM.Yellow;
                SchoolInline(() => SCyl(m, Vector3.zero, new Vector3(0f, 0.11f, 0f), 0.05f, 7), SP(t.x + Rn(-0.3f, 0.3f), t.y + Rn(-0.3f, 0.3f), 0.75f), Quaternion.identity);
            }
            SchoolBackWall(2);
            // dried-up paintings on a side wall
            foreach (var (v, rel) in new[] { (0.21f, 90f), (w - 0.21f, 270f) })
            {
                if (SchoolByWindow(_fr.P(l * 0.5f, v), 1.8f)) continue;
                for (int i = 0; i < 4; i++)
                {
                    var p = _fr.P(2.5f + i * 1.5f, v);
                    var m = i % 4 == 0 ? SM.Blue : i % 4 == 1 ? SM.Orange : i % 4 == 2 ? SM.Green : SM.Red;
                    if (!SchoolFree(p, 0.8f)) continue;
                    SchoolInline(() =>
                    {
                        SB(SM.WoodDark, 0f, 0f, 0.012f, 0.72f, 0.92f, 0.024f);
                        SB(SM.Paper, 0f, 0f, 0.026f, 0.62f, 0.82f, 0.004f, 16);
                        SBR(m, 0.05f, 0.08f, 0.03f, 0.4f, 0.36f, 0.003f, 0f, 0f, i * 23f);
                    }, SP(p.x, p.y, 1.6f + (i % 2) * 0.12f), Quaternion.Euler(0f, _fr.Yaw + rel, (i % 3 - 1) * 4f));
                }
                break;
            }
        }

        private static void SchoolComputerRoom()
        {
            float l = _fr.L, w = _fr.Wd;
            SchoolBoard();
            SchoolTeacherCorner();
            // desks along both side walls (screens to the wall) and a double row down the middle
            for (float u = 3.6f; u < l - 1.6f; u += 1.75f)
            {
                Station(u, 0.75f, 270f);
                Station(u, w - 0.75f, 90f);
                if (w > 12f) { Station(u, w * 0.5f - 0.4f, 90f); Station(u, w * 0.5f + 0.4f, 270f); }
            }
            SchoolBackWall(2);

            void Station(float u, float v, float rel)
            {
                if (Chance(0.12f)) return;
                bool screen = Chance(0.75f);
                var desk = FPut(screen ? "Computer" : "ComputerBare", () => SchoolComputer(screen), u, v, rel, 0f, 1.2f);
                if (desk == null) return;
                // the chair on the user's side (-Z of the desk)
                float side = rel == 270f ? 1f : -1f;
                var chair = FPut(SchoolChair, u, v + side * 0.75f, rel, 0f, 0.8f);
                if (Chance(0.18f)) SchoolTopple(chair, 0.2f);
                else SchoolNudge(chair, 0.15f, 50f);
            }
        }
    }
}
