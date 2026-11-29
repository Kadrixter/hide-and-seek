using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: outside. The ground round the building (nobody falls for ever), the courtyard between the wings -
    /// a cracked asphalt pitch with faded lines in overgrown grass, a basketball post, benches, a bicycle, bushes and
    /// dead trees - and the brick wall with the chained gate that closes it in the south.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static readonly Rect SchoolPitch = Rect.MinMaxRect(32f, 34f, 72f, 66f);

        private static void SchoolYard()
        {
            _sGroup = "Yard";
            // the ground: a ring round the building, the courtyard (grass minus the pitch and the path from the hall door)
            void Ground(Material m, Rect r)
            {
                SchoolBoxP(m, r.xMin, r.yMin, r.xMax, r.yMax, -0.04f, 0f, FaceTop);
                SchoolColP(r.xMin, r.yMin, r.xMax, r.yMax, -0.5f, 0f);
            }
            Ground(SM.Dirt, Rect.MinMaxRect(-45f, -45f, 155f, 0f));
            Ground(SM.Dirt, Rect.MinMaxRect(-45f, 76f, 155f, 121f));
            Ground(SM.Dirt, Rect.MinMaxRect(-45f, 0f, 0f, 76f));
            Ground(SM.Dirt, Rect.MinMaxRect(110f, 0f, 155f, 76f));
            var path = Rect.MinMaxRect(53f, 24f, 57f, 34f);
            var grass = MallCut(MallCut(new List<Rect> { SchoolPlan.Yard }, SchoolPitch), path);
            foreach (var g in grass) Ground(SM.Grass, g);
            Ground(SM.Grass, SchoolPlan.YardStrip);
            Ground(SM.Asphalt, SchoolPitch);
            Ground(SM.Asphalt, path);

            // faded lines of the pitch
            void Line(float x0, float y0, float x1, float y1) => SchoolBoxP(SM.LineWhite, x0, y0, x1, y1, 0f, 0.004f, FaceTop);
            Line(34f, 36f, 70f, 36.1f); Line(34f, 63.9f, 70f, 64f); Line(34f, 36f, 34.1f, 64f); Line(69.9f, 36f, 70f, 64f); Line(51.95f, 36f, 52.05f, 64f);
            for (int i = 0; i < 24; i++)
            {
                float a = i * Mathf.PI / 12f;
                SBox(SM.LineWhite, SP(52f + Mathf.Cos(a) * 3f, 50f + Mathf.Sin(a) * 3f, 0.002f), new Vector3(0.8f, 0.004f, 0.1f), Quaternion.Euler(0f, a * Mathf.Rad2Deg + 90f, 0f), FaceTop);
            }
            Line(34f, 46f, 39.8f, 46.1f); Line(34f, 53.9f, 39.8f, 54f); Line(39.7f, 46f, 39.8f, 54f);
            Line(64.2f, 46f, 70f, 46.1f); Line(64.2f, 53.9f, 70f, 54f); Line(64.2f, 46f, 64.3f, 54f);

            // one basketball post still stands, the other one lost its board
            Put("HoopPost", () => SchoolHoop(true, true), 33.2f, 50f, 90f);
            Put("HoopPostBare", () => SchoolHoop(true, false), 70.8f, 50f, 270f);
            // benches along the walls and by the pitch
            Put(SchoolBench, 40f, 25.2f, 180f); Put(SchoolBench, 47f, 25.2f, 180f); Put(SchoolBench, 63f, 25.2f, 180f);
            Put(SchoolBench, 30.5f, 44f, 90f); Put(SchoolBench, 73.5f, 57f, 270f);
            var fallen = Put(SchoolBench, 71f, 25.6f, 160f);
            fallen.transform.SetPositionAndRotation(SP(69f, 26.2f, 0.2f), Quaternion.Euler(92f, 160f, 0f));
            // the bicycle leaning on the canteen wall, a second one lying in the grass
            var bike = Put(SchoolBike, 24.55f, 43f, 0f);
            bike.transform.rotation = Quaternion.Euler(0f, 0f, 14f);
            var bike2 = Put(SchoolBike, 76f, 40f, 40f);
            bike2.transform.SetPositionAndRotation(SP(76f, 40f, 0.06f), Quaternion.Euler(0f, 40f, 84f));

            // weeds, bushes, dead trees
            var rnd = new System.Random(77);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 260; i++)
            {
                float x = R(24.5f, 79.5f), y = R(24.5f, 75.5f);
                bool onPitch = SchoolPitch.Contains(new Vector2(x, y)) || path.Contains(new Vector2(x, y));
                if (onPitch && rnd.NextDouble() < 0.8) continue; // a few come up through the cracks
                float s = onPitch ? R(0.25f, 0.45f) : R(0.45f, 1.1f), yaw = R(0f, 180f);
                for (int k = 0; k < 2; k++)
                    SCard(SM.Weeds, SP(x, y), Quaternion.Euler(0f, yaw + k * 90f, 0f) * Vector3.right * s, Vector3.up * s);
            }
            foreach (var (x, y, s) in new[] { (26f, 30f, 1.3f), (27f, 58f, 1.6f), (44f, 73.5f, 1.4f), (66f, 73.8f, 1.7f), (77.5f, 49f, 1.2f), (78f, 66f, 1.5f), (83f, 30f, 1.4f), (83.5f, 41f, 1.1f), (59.5f, 26f, 1f), (31f, 71f, 1.5f) })
            {
                for (int k = 0; k < 4; k++)
                    SBall(SM.Leaf, SP(x + R(-0.6f, 0.6f) * s, y + R(-0.6f, 0.6f) * s, R(0.35f, 0.75f) * s), new Vector3(R(0.6f, 0.9f), R(0.5f, 0.8f), R(0.6f, 0.9f)) * s, 7);
            }
            SchoolTree(28.5f, 67f, 6.5f, 3);
            SchoolTree(76f, 29f, 5.5f, 9);
            // rubbish: barrels, a stack of pallets, old tyres would not show - keep it to boxes and drums
            Put(SchoolBarrel, 78.6f, 73.5f, 0f); Put(SchoolBarrel, 77.6f, 74.2f, 30f);
            var drum = Put(SchoolBarrel, 62f, 70f, 0f);
            drum.transform.SetPositionAndRotation(SP(62f, 70f, 0.29f), Quaternion.Euler(0f, 30f, 90f));
            for (int i = 0; i < 4; i++) SSolid(SM.Crate, SP(25.3f, 61f, 0.08f + i * 0.16f), new Vector3(1.2f, 0.15f, 0.9f), Quaternion.Euler(0f, 90f + i * 4f, 0f));

            SchoolYardWall();
            // fire-escape ladder down the gym wall from the roof, cut off above the ground
            float top = SchoolPlan.FloorY(2) + 1.3f;
            foreach (float y in new[] { 72.8f, 73.3f }) SCyl(SM.Rust, SP(79.85f, y, 2.6f), SP(79.85f, y, top), 0.025f, 6);
            for (float h = 2.8f; h < top - 0.1f; h += 0.32f) SCyl(SM.Rust, SP(79.85f, 72.8f, h), SP(79.85f, 73.3f, h), 0.018f, 5, false);
            // a lamp over the hall door that still glows
            SBox(SM.LampWarm, SP(55f, 24.12f, 2.75f), new Vector3(0.5f, 0.14f, 0.2f));
            PointLight("EntranceLamp", _scProps, SP(55f, 25f, 2.7f), new Color(1f, 0.78f, 0.5f), 1.5f, 11f);
        }

        /// <summary>The brick wall along the south side of the courtyard with the barred gate, chained shut.</summary>
        private static void SchoolYardWall()
        {
            const float y0 = 76f, y1 = 76.4f, h = 2.8f;
            void Run(float x0, float x1)
            {
                SchoolBoxP(SM.WallBrick, x0, y0, x1, y1, 0f, h, FaceAll, true);
                SchoolBoxP(SM.FloorConcrete, x0 - 0.05f, y0 - 0.06f, x1 + 0.05f, y1 + 0.06f, h, h + 0.1f);
            }
            Run(24f, 52f); Run(58f, 80f);
            foreach (float x in new[] { 51.7f, 58.3f }) SchoolBoxP(SM.WallBrick, x - 0.35f, y0 - 0.15f, x + 0.35f, y1 + 0.15f, 0f, 3.2f, FaceAll, true);
            // the gate: two leaves of bars in a frame
            for (int leaf = 0; leaf < 2; leaf++)
            {
                float a = 52.05f + leaf * 2.98f, b = a + 2.92f;
                SchoolBoxP(SM.Rail, a, 76.17f, b, 76.23f, 0.12f, 0.2f); SchoolBoxP(SM.Rail, a, 76.17f, b, 76.23f, 2.5f, 2.58f);
                SchoolBoxP(SM.Rail, a, 76.17f, a + 0.07f, 76.23f, 0.12f, 2.58f); SchoolBoxP(SM.Rail, b - 0.07f, 76.17f, b, 76.23f, 0.12f, 2.58f);
                SBox(SM.Rail, SP((a + b) * 0.5f, 76.2f, 1.35f), new Vector3(3.6f, 0.05f, 0.04f), Quaternion.Euler(0f, 0f, leaf == 0 ? 38f : -38f));
                for (float x = a + 0.2f; x < b - 0.1f; x += 0.15f) SCyl(SM.Rail, SP(x, 76.2f, 0.2f), SP(x, 76.2f, 2.5f), 0.012f, 5, false);
            }
            SchoolColP(52f, 76.1f, 58f, 76.3f, 0f, 3f);
            SchoolChain(new Vector2(55f, 76.13f), 0f, 1.2f);
        }

        /// <summary>A basketball board on a post (yard) or on a wall arm (gym); origin under the post, +Z = towards the court.</summary>
        private static void SchoolHoop(bool post, bool board)
        {
            if (post)
            {
                SCyl(SM.Rust, new Vector3(0f, 0f, 0f), new Vector3(0f, 3.2f, 0f), 0.07f, 8);
                SCyl(SM.Rust, new Vector3(0f, 3.2f, 0f), new Vector3(0f, 3.5f, 1.1f), 0.05f, 8);
                SC(0f, 1.6f, 0f, 0.2f, 3.2f, 0.2f);
            }
            else SB(SM.Metal, 0f, 3.4f, 0.55f, 0.08f, 0.08f, 1.1f);
            if (!board) return;
            SB(SM.White, 0f, 3.45f, 1.12f, 1.8f, 1.05f, 0.04f);
            SB(SM.Black, 0f, 3.3f, 1.145f, 0.6f, 0.45f, 0.006f, FaceSides | 16);
            SB(SM.White, 0f, 3.3f, 1.15f, 0.5f, 0.35f, 0.006f, 16);
            for (int k = 0; k < 12; k++)
            {
                float a0 = k * Mathf.PI / 6f, a1 = (k + 1) * Mathf.PI / 6f;
                SCyl(SM.Orange, new Vector3(Mathf.Cos(a0) * 0.23f, 3.05f, 1.4f + Mathf.Sin(a0) * 0.23f), new Vector3(Mathf.Cos(a1) * 0.23f, 3.05f, 1.4f + Mathf.Sin(a1) * 0.23f), 0.012f, 5, false);
            }
            for (int k = 0; k < 4; k++) // what is left of the net
                SBox(SM.Net, new Vector3(0f, 2.85f, 1.4f), new Vector3(0.38f, 0.4f, 0.005f), Quaternion.Euler(0f, k * 45f, 0f), 48);
        }

        private static void SchoolBike()
        {
            foreach (float z in new[] { -0.52f, 0.52f })
            {
                for (int k = 0; k < 14; k++)
                {
                    float a0 = k * Mathf.PI / 7f, a1 = (k + 1) * Mathf.PI / 7f;
                    SCyl(SM.Black, new Vector3(0f, 0.33f + Mathf.Sin(a0) * 0.32f, z + Mathf.Cos(a0) * 0.32f), new Vector3(0f, 0.33f + Mathf.Sin(a1) * 0.32f, z + Mathf.Cos(a1) * 0.32f), 0.018f, 5, false);
                }
                for (int k = 0; k < 4; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    SCyl(SM.Metal, new Vector3(0f, 0.33f - Mathf.Sin(a) * 0.31f, z - Mathf.Cos(a) * 0.31f), new Vector3(0f, 0.33f + Mathf.Sin(a) * 0.31f, z + Mathf.Cos(a) * 0.31f), 0.004f, 4, false);
                }
            }
            Vector3 rear = new(0f, 0.33f, -0.52f), front = new(0f, 0.33f, 0.52f), crank = new(0f, 0.3f, -0.08f), seat = new(0f, 0.8f, -0.22f), head = new(0f, 0.85f, 0.38f);
            SCyl(SM.Red, crank, seat, 0.016f, 6); SCyl(SM.Red, seat, head, 0.016f, 6); SCyl(SM.Red, crank, head, 0.018f, 6);
            SCyl(SM.Red, rear, crank, 0.012f, 6); SCyl(SM.Red, rear, seat, 0.012f, 6); SCyl(SM.Metal, front, head + new Vector3(0f, 0.12f, -0.03f), 0.014f, 6);
            SCyl(SM.Metal, new Vector3(-0.26f, 0.98f, 0.35f), new Vector3(0.26f, 0.98f, 0.35f), 0.012f, 6);
            SB(SM.Black, 0f, 0.86f, -0.24f, 0.12f, 0.05f, 0.26f);
            SCyl(SM.Metal, seat, seat + new Vector3(0f, 0.06f, -0.01f), 0.012f, 6);
            SC(0f, 0.5f, 0f, 0.3f, 1f, 1.7f);
        }

        private static void SchoolBarrel()
        {
            SCyl(SM.Rust, Vector3.zero, new Vector3(0f, 0.88f, 0f), 0.29f, 12);
            SCyl(SM.MetalDark, new Vector3(0f, 0.28f, 0f), new Vector3(0f, 0.31f, 0f), 0.3f, 12, false);
            SCyl(SM.MetalDark, new Vector3(0f, 0.58f, 0f), new Vector3(0f, 0.61f, 0f), 0.3f, 12, false);
            SC(0f, 0.44f, 0f, 0.52f, 0.88f, 0.52f);
        }

        /// <summary>A dead tree: a trunk with a few bare boughs.</summary>
        private static void SchoolTree(float x, float y, float height, int seed)
        {
            var rnd = new System.Random(seed);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            SchoolInline(() =>
            {
                SCyl(SM.Bark, Vector3.zero, new Vector3(0.1f, height * 0.55f, 0f), 0.24f, 8);
                SCyl(SM.Bark, new Vector3(0.1f, height * 0.55f, 0f), new Vector3(-0.1f, height, 0.15f), 0.15f, 7);
                SCol(new Vector3(0f, height * 0.3f, 0f), new Vector3(0.44f, height * 0.6f, 0.44f));
                for (int i = 0; i < 7; i++)
                {
                    float at = R(0.4f, 0.95f), ang = i * 51f + R(-15f, 15f), len = R(1.2f, 2.6f);
                    var from = new Vector3(0f, height * at, 0f);
                    var dir = Quaternion.Euler(0f, ang, 0f) * new Vector3(1f, R(0.4f, 1f), 0f).normalized;
                    SCyl(SM.Bark, from, from + dir * len, 0.07f, 5);
                    SCyl(SM.Bark, from + dir * len, from + dir * len + Quaternion.Euler(0f, R(-50f, 50f), 0f) * dir * (len * 0.6f) + Vector3.up * 0.3f, 0.035f, 4);
                }
            }, SP(x, y), Quaternion.identity);
        }
    }
}
