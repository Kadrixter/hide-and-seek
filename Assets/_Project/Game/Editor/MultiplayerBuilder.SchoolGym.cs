using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the gym (two storeys high: court lines, baskets on the end walls, wall bars, benches, mats, a
    /// vaulting box, goals, ropes, roof beams with lamps), its balcony on +1, the equipment store and the gym roof on +2.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>One bay of wall bars, 1 m wide and 2.6 m high; origin on the wall line.</summary>
        private static void SchoolWallBars()
        {
            SB(SM.Wood, -0.48f, 1.3f, 0.07f, 0.04f, 2.6f, 0.12f);
            SB(SM.Wood, 0.48f, 1.3f, 0.07f, 0.04f, 2.6f, 0.12f);
            for (int i = 0; i < 13; i++) SCyl(SM.Wood, new Vector3(-0.47f, 0.18f + i * 0.19f, 0.09f), new Vector3(0.47f, 0.18f + i * 0.19f, 0.09f), 0.018f, 6, false);
            SC(0f, 1.3f, 0.07f, 1f, 2.6f, 0.14f);
        }

        /// <summary>A low gym bench, 3 m.</summary>
        private static void SchoolGymBench()
        {
            SB(SM.Wood, 0f, 0.3f, 0f, 3f, 0.04f, 0.24f);
            SB(SM.Wood, 0f, 0.1f, 0f, 2.8f, 0.03f, 0.1f);
            for (int i = -1; i <= 1; i++) SB(SM.Wood, i * 1.3f, 0.14f, 0f, 0.05f, 0.28f, 0.26f);
            SC(0f, 0.16f, 0f, 3f, 0.32f, 0.26f);
        }

        /// <summary>A gym mat (MultiplayerBuilder.SchoolSportKit.cs), 2 x 1 x 0.1 m.</summary>
        private static void SchoolMat()
        {
            SchoolGymMat(SM.MatBlue, Vector3.zero, 0f);
            SC(0f, 0.05f, 0f, 2f, 0.1f, 1f);
        }

        /// <summary>A vaulting box: four tapering frames under a padded top.</summary>
        private static void SchoolVaultBox()
        {
            for (int i = 0; i < 4; i++) SB(SM.Wood, 0f, 0.13f + i * 0.26f, 0f, 1.5f - i * 0.06f, 0.25f, 0.8f - i * 0.1f);
            SB(SM.Seat, 0f, 1.1f, 0f, 1.3f, 0.1f, 0.42f);
            SC(0f, 0.57f, 0f, 1.5f, 1.15f, 0.8f);
        }

        /// <summary>A handball goal, 3 x 2 m, with what is left of its net.</summary>
        private static void SchoolGoal()
        {
            for (int s = -1; s <= 1; s += 2)
            {
                SB(SM.White, s * 1.5f, 1f, 0f, 0.08f, 2f, 0.08f);
                SB(SM.Red, s * 1.5f, 1.5f, 0f, 0.084f, 0.3f, 0.084f, FaceSides);
                SB(SM.Red, s * 1.5f, 0.6f, 0f, 0.084f, 0.3f, 0.084f, FaceSides);
                SBR(SM.Metal, s * 1.5f, 1f, -0.5f, 0.03f, 2.25f, 0.03f, 26f, 0f, 0f);
                SB(SM.Metal, s * 1.5f, 0.02f, -0.5f, 0.03f, 0.03f, 1f);
                SBox(SM.Net, new Vector3(s * 1.5f, 1f, -0.5f), new Vector3(0.006f, 2.25f, 1f), Quaternion.Euler(26f, 0f, 0f), 3);
            }
            SB(SM.White, 0f, 2.04f, 0f, 3.08f, 0.08f, 0.08f);
            SB(SM.Metal, 0f, 0.02f, -1f, 3f, 0.03f, 0.03f);
            SBox(SM.Net, new Vector3(0f, 1f, -0.5f), new Vector3(3f, 2.25f, 0.006f), Quaternion.Euler(26f, 0f, 0f), 48);
            SC(1.5f, 1f, 0f, 0.1f, 2f, 0.1f);
            SC(-1.5f, 1f, 0f, 0.1f, 2f, 0.1f);
            SC(0f, 0.7f, -0.75f, 3f, 1.4f, 0.4f);
        }

        /// <summary>Shelving with balls.</summary>
        private static void SchoolBallRack()
        {
            SLegs(SM.Metal, 0.88f, 0.23f, 1.6f, 0.04f);
            for (int s = 0; s < 3; s++)
            {
                float h = 0.15f + s * 0.55f;
                SB(SM.Metal, 0f, h, 0f, 1.8f, 0.03f, 0.5f);
                SB(SM.Metal, 0f, h + 0.08f, 0.24f, 1.8f, 0.12f, 0.02f);
                for (int i = 0; i < 6; i++)
                    if ((i + s) % 4 != 1)
                    {
                        int kind = (i + s) % 3;
                        float r = SchoolBallRadius(kind);
                        SchoolSportBall(kind, new Vector3(-0.72f + i * 0.29f, h + 0.015f + r, 0f), r, i * 47f + s * 13f, 12);
                    }
            }
            SC(0f, 0.8f, 0f, 1.8f, 1.6f, 0.5f);
        }

        private static void SchoolGym(SchoolRoom r)
        {
            // court lines: the boundary, the centre line and circle, the keys under the baskets
            float fy = 0.003f;
            void Line(float x0, float y0, float x1, float y1, Material m = null) => SchoolBoxP(m ?? SM.LineWhite, x0, y0, x1, y1, 0f, fy, FaceTop);
            Line(83f, 55.5f, 107f, 55.6f); Line(83f, 73.9f, 107f, 74f); Line(83f, 55.5f, 83.1f, 74f); Line(106.9f, 55.5f, 107f, 74f); Line(94.95f, 55.5f, 95.05f, 74f);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10f;
                SBox(SM.LineWhite, SP(95f + Mathf.Cos(a) * 1.8f, 64.75f + Mathf.Sin(a) * 1.8f, 0.0015f), new Vector3(0.58f, fy, 0.08f), Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f), FaceTop);
            }
            foreach (float x in new[] { 83f, 103.4f })
            {
                Line(x, 62.9f, x + 3.6f, 63f, SM.LineYellow); Line(x, 66.5f, x + 3.6f, 66.6f, SM.LineYellow);
                Line(x == 83f ? x + 3.5f : x, 62.9f, x == 83f ? x + 3.6f : x + 0.1f, 66.6f, SM.LineYellow);
            }
            // baskets on the end walls, goals in front of them
            Put("HoopWall", () => SchoolHoop(false, true), 80.2f, 64.75f, 90f);
            Put("HoopWall", () => SchoolHoop(false, true), 109.8f, 64.75f, 270f);
            Put(SchoolGoal, 83.6f, 64.75f, 90f);
            var goal = Put(SchoolGoal, 104.5f, 61f, 240f);
            goal.transform.rotation *= Quaternion.Euler(-90f, 0f, 0f);
            goal.transform.position += Vector3.up * 0.06f;
            // wall bars along the south wall, benches under the west windows
            for (int i = 0; i < 9; i++) Put(SchoolWallBars, 85f + i * 1.02f, 75.8f, 0f);
            foreach (float y in new[] { 58.5f, 69.5f, 73f }) Put(SchoolGymBench, 80.55f, y, 90f);
            SchoolTopple(Put(SchoolGymBench, 99f, 70f, 20f), 0.13f, true);
            // mats: a stack in the corner, two on the floor, the vaulting box with its springboard
            for (int i = 0; i < 6; i++) Put(SchoolMat, 107.6f, 74.2f, 3f * (i % 3 - 1), i * 0.1f);
            Put(SchoolMat, 98f, 59f, 15f); Put(SchoolMat, 100.2f, 59.4f, -8f);
            var leaning = Put(SchoolMat, 108.9f, 70.5f, 90f);
            leaning.transform.rotation *= Quaternion.Euler(0f, 0f, 78f);
            leaning.transform.position += Vector3.up * 1f;
            Put(SchoolVaultBox, 91f, 59.5f, 90f);
            SchoolInline(() =>
            {
                SSolid(SM.Wood, new Vector3(0f, 0.1f, 0f), new Vector3(0.6f, 0.04f, 1.2f), Quaternion.Euler(-9f, 0f, 0f));
                SB(SM.MetalDark, 0f, 0.09f, 0.5f, 0.5f, 0.18f, 0.06f);
            }, SP(91f, 61.6f), Quaternion.identity);
            // balls left on the floor
            foreach (var (x, y, kind) in new[] { (86f, 71f, 0), (101f, 66f, 0), (93.5f, 73f, 1), (106f, 57.5f, 2), (88.5f, 57f, 0) })
                SchoolSportBall(kind, SP(x, y, SchoolBallRadius(kind)), SchoolBallRadius(kind), x * 31f + y * 7f);
            // climbing ropes, the scoreboard
            float top = SchoolCeilY(r);
            foreach (float x in new[] { 86f, 87.5f, 89f }) SCyl(SM.Planks, SP(x, 54f, 0.5f), SP(x, 54f, top), 0.022f, 6, false);
            SBox(SM.Black, SP(103.96f, 52.4f, 5.4f), new Vector3(0.06f, 1f, 2.8f));
            var score = Label3D("Score", _scProps, SP(103.92f, 52.4f, 5.4f), SchoolFacing('W'), "HOME  0 : 0  GUESTS", new Color(0.9f, 0.5f, 0.1f, 1f), 0.05f, new Vector2(2.6f, 0.5f));
            score.gameObject.isStatic = false;
            // roof beams with the hall lamps: two of them still burn
            for (int i = 0; i < 4; i++)
            {
                float y = 55f + i * 6f;
                SchoolBoxP(SM.Metal, 80.2f, y - 0.15f, 109.8f, y + 0.15f, top - 0.5f, top);
                foreach (float x in new[] { 88f, 102f })
                {
                    bool on = i == 1 && x < 95f || i == 2 && x > 95f;
                    SCyl(SM.MetalDark, SP(x, y, top - 0.5f), SP(x, y, top - 0.9f), 0.015f, 5, false);
                    SCyl(SM.Metal, SP(x, y, top - 0.9f), SP(x, y, top - 1.1f), 0.28f, 10);
                    SCyl(on ? SM.LampWarm : SM.LampOff, SP(x, y, top - 1.11f), SP(x, y, top - 1.1f), 0.24f, 10);
                    if (on) SchoolSpot("GymLamp", SP(x, y, top - 1.2f), new Color(1f, 0.85f, 0.62f), 3.4f, 17f, 128f);
                }
            }
        }

        /// <summary>The balcony: a railing with wire mesh along the open edge, spectators' benches by the wall.</summary>
        private static void SchoolBalcony(SchoolRoom r)
        {
            const float x0 = 80.2f, x1 = 104f, y = 50.95f;
            SchoolBoxP(SM.Rail, x0, y - 0.03f, x1, y + 0.03f, SchoolPlan.FloorY(1) + 1.04f, SchoolPlan.FloorY(1) + 1.1f);
            SchoolBoxP(SM.Rail, x0, y - 0.03f, x1, y + 0.03f, SchoolPlan.FloorY(1) + 0.04f, SchoolPlan.FloorY(1) + 0.1f);
            for (float x = x0; x <= x1; x += 1.7f) SchoolBoxP(SM.Rail, x, y - 0.03f, x + 0.06f, y + 0.03f, SchoolPlan.FloorY(1), SchoolPlan.FloorY(1) + 1.1f);
            SBox(SM.Mesh, SP((x0 + x1) * 0.5f, y, 0.57f), new Vector3(x1 - x0, 0.94f, 0.01f), null, 48);
            SchoolColP(x0, y - 0.05f, x1, y + 0.05f, SchoolPlan.FloorY(1), SchoolPlan.FloorY(1) + 1.15f);
            for (int i = 0; i < 5; i++)
            {
                if (i == 1) continue;
                var bench = Put(SchoolBench, 91f + i * 2.6f, 46.65f, 180f);
                if (i == 3) SchoolTopple(bench, 0.2f);
            }
            Put(SchoolBin, 85.5f, 46.5f, 0f);
        }

        /// <summary>The gym roof: ventilation boxes, a chimney, an aerial, the top of the fire-escape ladder.</summary>
        private static void SchoolGymRoof(SchoolRoom r)
        {
            foreach (var (x, y, s) in new[] { (88f, 58f, 1.6f), (99f, 64f, 1.3f), (90f, 70f, 1.1f) })
                SchoolInline(() =>
                {
                    SSolid(SM.Metal, new Vector3(0f, s * 0.35f, 0f), new Vector3(s, s * 0.7f, s));
                    SB(SM.MetalDark, 0f, s * 0.4f, s * 0.502f, s * 0.7f, s * 0.35f, 0.004f, 16);
                    SB(SM.Rust, 0f, s * 0.72f, 0f, s * 1.1f, 0.04f, s * 1.1f);
                }, SP(x, y), Quaternion.Euler(0f, 15f, 0f));
            SchoolInline(() =>
            {
                SSolid(SM.WallBrick, new Vector3(0f, 1.1f, 0f), new Vector3(0.9f, 2.2f, 0.9f));
                SB(SM.FloorConcrete, 0f, 2.25f, 0f, 1.1f, 0.1f, 1.1f);
            }, SP(104f, 71f), Quaternion.identity);
            SCyl(SM.Rust, SP(96f, 52f, 0f), SP(96f, 52f, 4.5f), 0.03f, 6);
            for (int i = 0; i < 4; i++) SCyl(SM.Rust, SP(95.4f, 52f, 3.2f + i * 0.35f), SP(96.6f, 52f, 3.2f + i * 0.35f), 0.012f, 4, false);
            // the ladder's handrails curving over the parapet
            foreach (float y in new[] { 72.8f, 73.3f })
            {
                SCyl(SM.Rust, SP(79.85f, y, 1.3f), SP(80.5f, y, 1.3f), 0.025f, 6);
                SCyl(SM.Rust, SP(80.5f, y, 1.3f), SP(80.5f, y, 0f), 0.025f, 6);
            }
            SchoolCrate(new Vector2(101f, 49f), 0.6f, 20f);
            // nobody leaves over the outer edges: an unseen wall above the south and east parapets
            float ry = SchoolPlan.FloorY(_scFloor);
            SchoolColP(80f, 75.85f, 110f, 76f, ry + 1.1f, ry + 3.2f);
            SchoolColP(109.85f, 54f, 110f, 76f, ry + 1.1f, ry + 3.2f);
            Put(SchoolBarrel, 86f, 49f, 0f);
            Put(SchoolChair, 93f, 73.5f, 200f);
        }

        /// <summary>The equipment store: mats, shelves of balls, the vaulting box and buck, hoops, stacked benches.</summary>
        private static void SchoolGymStore()
        {
            float l = _fr.L, w = _fr.Wd;
            for (int i = 0; i < 8; i++) FPut(SchoolMat, 2.2f, 3.2f, 90f + (i % 3 - 1) * 3f, i * 0.1f, 0f);
            for (int i = 0; i < 4; i++) FPut(SchoolMat, 2.2f, 6f, 90f + (i % 2) * 5f, i * 0.1f, 0f);
            for (float u = 6f; u < 12f; u += 1.95f) FPut(SchoolBallRack, u, 0.47f, 90f, 0f, 1.1f);
            FPut(SchoolVaultBox, 8f, 7.5f, 20f, 0f, 1.3f);
            SchoolOnTop(11.5f, 9.5f, 0f, 70f, () =>
            {
                // the vaulting buck
                SB(SM.Seat, 0f, 1.05f, 0f, 0.6f, 0.3f, 0.4f);
                for (int i = 0; i < 4; i++) SBR(SM.Metal, i % 2 == 0 ? -0.3f : 0.3f, 0.47f, i < 2 ? -0.22f : 0.22f, 0.04f, 0.95f, 0.04f, i < 2 ? -8f : 8f, 0f, i % 2 == 0 ? 8f : -8f);
                SCol(new Vector3(0f, 0.6f, 0f), new Vector3(0.7f, 1.2f, 0.6f));
            });
            for (int i = 0; i < 3; i++) FPut(SchoolGymBench, 14.5f, 1.5f, 90f, i * 0.33f, 0f);
            // hoops on the wall, cones, the net posts in the corner
            for (int i = 0; i < 3; i++)
                SchoolOnWall(4f + i * 0.9f, w - 0.2f, 1.5f, 270f, () =>
                {
                    var m = i == 0 ? SM.Red : i == 1 ? SM.Yellow : SM.Blue;
                    for (int k = 0; k < 14; k++)
                    {
                        float a0 = k * Mathf.PI / 7f, a1 = (k + 1) * Mathf.PI / 7f;
                        SCyl(m, new Vector3(Mathf.Cos(a0) * 0.4f, Mathf.Sin(a0) * 0.4f, 0.03f + i * 0.02f), new Vector3(Mathf.Cos(a1) * 0.4f, Mathf.Sin(a1) * 0.4f, 0.03f + i * 0.02f), 0.012f, 4, false);
                    }
                }, 0.6f);
            for (int i = 0; i < 5; i++)
                SchoolOnTop(15.5f + (i % 2) * 0.3f, 8f + i * 0.35f, 0f, 0f, () => { SCyl(SM.Orange, Vector3.zero, new Vector3(0f, 0.02f, 0f), 0.14f, 8); SCyl(SM.Orange, Vector3.zero, new Vector3(0f, 0.32f, 0f), 0.05f, 6); });
            SchoolOnTop(0.6f, w - 0.6f, 0f, 0f, () =>
            {
                SCyl(SM.Metal, new Vector3(0f, 0f, 0f), new Vector3(0.15f, 2.5f, 0.2f), 0.035f, 6);
                SCyl(SM.Metal, new Vector3(0.3f, 0f, 0.1f), new Vector3(0.2f, 2.5f, 0.25f), 0.035f, 6);
                SCol(new Vector3(0.15f, 1.2f, 0.12f), new Vector3(0.5f, 2.4f, 0.4f));
            });
        }
    }
}
