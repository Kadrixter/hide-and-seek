using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: prototype recipes of the special rooms - laboratories (bench with a sink, stool, jar shelf, the
    /// skeleton, a Van de Graaff generator, a globe), the computer desk, piano, music stand, easel, the seats of the
    /// assembly hall, sanitary pieces. Origin on the floor, +Z = the front.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>A laboratory bench, 2.4 m: a cupboard base under a dark top; with a sink and bottles, or bare.</summary>
        private static void SchoolLabBench(bool sink)
        {
            SB(SM.WoodDark, 0f, 0.43f, 0f, 2.4f, 0.86f, 0.8f, FaceSides);
            SB(SM.MetalDark, 0f, 0.885f, 0f, 2.5f, 0.05f, 0.9f);
            for (int i = -1; i <= 1; i++) SB(SM.Black, i * 0.6f, 0.43f, -0.401f, 0.012f, 0.8f, 0.003f, 32);
            if (sink)
            {
                SB(SM.Steel, 0.8f, 0.912f, 0f, 0.5f, 0.004f, 0.44f, FaceTop);
                SB(SM.Black, 0.8f, 0.915f, 0f, 0.38f, 0.004f, 0.32f, FaceTop);
                SCyl(SM.Steel, new Vector3(0.8f, 0.91f, 0.3f), new Vector3(0.8f, 1.2f, 0.3f), 0.016f, 6);
                SCyl(SM.Steel, new Vector3(0.8f, 1.2f, 0.3f), new Vector3(0.8f, 1.17f, 0.1f), 0.013f, 6);
                SCyl(SM.White, new Vector3(-0.7f, 0.91f, 0.1f), new Vector3(-0.7f, 1.08f, 0.1f), 0.04f, 7);
                SCyl(SM.Green, new Vector3(-0.5f, 0.91f, -0.1f), new Vector3(-0.5f, 1.13f, -0.1f), 0.03f, 7);
                SCyl(SM.Orange, new Vector3(-0.3f, 0.91f, 0.15f), new Vector3(-0.3f, 1.02f, 0.15f), 0.05f, 7);
                SBR(SM.White, 0.1f, 0.94f, -0.1f, 0.3f, 0.02f, 0.08f, 0f, 20f, 0f);
            }
            else SBR(SM.Paper, -0.4f, 0.912f, 0.05f, 0.3f, 0.004f, 0.21f, 0f, 14f, 0f);
            SC(0f, 0.455f, 0f, 2.5f, 0.91f, 0.9f);
        }

        private static void SchoolStool()
        {
            SCyl(SM.Wood, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 0.54f, 0f), 0.17f, 10);
            SLegs(SM.Metal, 0.11f, 0.11f, 0.5f, 0.022f);
            SC(0f, 0.27f, 0f, 0.32f, 0.54f, 0.32f);
        }

        /// <summary>Two wall shelves with jars and bottles; origin on the wall line.</summary>
        private static void SchoolJarShelf()
        {
            for (int s = 0; s < 2; s++)
            {
                float h = 1.25f + s * 0.45f;
                SB(SM.WoodDark, 0f, h, 0.11f, 1.6f, 0.025f, 0.22f);
                for (int i = 0; i < 8; i++)
                {
                    float r = 0.03f + Hash01(i * 7 + s * 3) * 0.035f, jh = 0.1f + Hash01(i * 5 + s) * 0.18f;
                    if (Hash01(i * 11 + s * 2) < 0.25f) continue;
                    var m = i % 4 == 0 ? SM.Green : i % 4 == 1 ? SM.White : i % 4 == 2 ? SM.Orange : SM.Bone;
                    SCyl(m, new Vector3(-0.7f + i * 0.2f, h + 0.0125f, 0.11f), new Vector3(-0.7f + i * 0.2f, h + 0.0125f + jh, 0.11f), r, 7);
                }
            }
        }

        /// <summary>The biology room's skeleton on its stand.</summary>
        private static void SchoolSkeleton()
        {
            SCyl(SM.MetalDark, Vector3.zero, new Vector3(0f, 0.04f, 0f), 0.25f, 10);
            SCyl(SM.MetalDark, new Vector3(0f, 0f, -0.1f), new Vector3(0f, 1.85f, -0.1f), 0.015f, 6);
            SBall(SM.Bone, new Vector3(0f, 1.66f, 0f), new Vector3(0.09f, 0.11f, 0.1f), 8);
            SB(SM.Bone, 0f, 1.56f, 0.03f, 0.1f, 0.05f, 0.08f);
            SCyl(SM.Bone, new Vector3(0f, 0.95f, -0.03f), new Vector3(0f, 1.54f, -0.03f), 0.02f, 6);
            for (int i = 0; i < 6; i++) SB(SM.Bone, 0f, 1.42f - i * 0.055f, 0.02f, 0.3f - i * 0.012f, 0.018f, 0.18f, FaceSides);
            SB(SM.Bone, 0f, 1.46f, 0f, 0.38f, 0.025f, 0.04f);
            SB(SM.Bone, 0f, 0.95f, 0f, 0.3f, 0.12f, 0.12f);
            for (int s = -1; s <= 1; s += 2)
            {
                SCyl(SM.Bone, new Vector3(s * 0.2f, 1.45f, 0f), new Vector3(s * 0.23f, 1.15f, 0f), 0.016f, 5);
                SCyl(SM.Bone, new Vector3(s * 0.23f, 1.15f, 0f), new Vector3(s * 0.22f, 0.88f, 0.05f), 0.014f, 5);
                SCyl(SM.Bone, new Vector3(s * 0.1f, 0.92f, 0f), new Vector3(s * 0.11f, 0.5f, 0.02f), 0.02f, 5);
                SCyl(SM.Bone, new Vector3(s * 0.11f, 0.5f, 0.02f), new Vector3(s * 0.11f, 0.1f, 0f), 0.017f, 5);
                SB(SM.Bone, s * 0.11f, 0.07f, 0.06f, 0.06f, 0.03f, 0.18f);
            }
            SC(0f, 0.9f, 0f, 0.45f, 1.8f, 0.4f);
        }

        /// <summary>A Van de Graaff generator for the physics room's demonstration bench (stands on a table: origin = its base).</summary>
        private static void SchoolGenerator()
        {
            SB(SM.MetalDark, 0f, 0.04f, 0f, 0.3f, 0.08f, 0.3f);
            SCyl(SM.White, new Vector3(0f, 0.08f, 0f), new Vector3(0f, 0.55f, 0f), 0.04f, 8);
            SBall(SM.Steel, new Vector3(0f, 0.68f, 0f), Vector3.one * 0.16f, 10);
        }

        private static void SchoolGlobe()
        {
            SCyl(SM.WoodDark, Vector3.zero, new Vector3(0f, 0.03f, 0f), 0.1f, 8);
            SCyl(SM.Metal, new Vector3(0f, 0.03f, 0f), new Vector3(0f, 0.12f, 0f), 0.012f, 5);
            SBall(SM.Blue, new Vector3(0f, 0.27f, 0f), Vector3.one * 0.15f, 10);
            SBall(SM.Green, new Vector3(0.03f, 0.3f, 0.02f), new Vector3(0.13f, 0.11f, 0.135f), 8);
        }

        /// <summary>A computer desk: beige CRT, keyboard, the tower underneath; the user sits on the -Z side.</summary>
        private static void SchoolComputer(bool monitor)
        {
            SchoolTable(1.3f, 0.7f, 0.74f, SM.Wood);
            SB(SM.Plastic, 0f, 0.78f, -0.2f, 0.42f, 0.025f, 0.15f);
            SB(SM.Plastic, 0.47f, 0.21f, 0.05f, 0.18f, 0.42f, 0.42f);
            SB(SM.Black, 0.47f, 0.33f, -0.162f, 0.14f, 0.03f, 0.003f, 32);
            if (!monitor) { SBR(SM.Black, -0.3f, 0.75f, 0.1f, 0.5f, 0.012f, 0.012f, 0f, 30f, 0f); return; }
            SB(SM.Plastic, 0f, 0.775f, 0.08f, 0.26f, 0.03f, 0.26f);
            SB(SM.Plastic, 0f, 0.97f, 0.08f, 0.4f, 0.36f, 0.38f);
            SB(SM.Screen, 0f, 0.98f, -0.112f, 0.32f, 0.26f, 0.004f, 32);
        }

        /// <summary>An upright piano with its keyboard open; the player sits on the +Z side.</summary>
        private static void SchoolPiano()
        {
            SB(SM.Black, 0f, 0.62f, -0.12f, 1.5f, 1.24f, 0.36f);
            SB(SM.Black, 0f, 0.68f, 0.15f, 1.5f, 0.1f, 0.3f);
            SB(SM.White, 0f, 0.735f, 0.17f, 1.3f, 0.012f, 0.14f);
            for (int i = 0; i < 26; i++) if (i % 7 != 2 && i % 7 != 6) SB(SM.Black, -0.625f + i * 0.05f, 0.75f, 0.14f, 0.022f, 0.02f, 0.08f);
            SB(SM.Black, -0.7f, 0.33f, 0.22f, 0.08f, 0.66f, 0.1f);
            SB(SM.Black, 0.7f, 0.33f, 0.22f, 0.08f, 0.66f, 0.1f);
            SB(SM.Yellow, -0.08f, 0.06f, 0.1f, 0.05f, 0.02f, 0.1f);
            SB(SM.Yellow, 0.08f, 0.06f, 0.1f, 0.05f, 0.02f, 0.1f);
            SC(0f, 0.62f, 0f, 1.5f, 1.24f, 0.6f);
        }

        private static void SchoolMusicStand()
        {
            SCyl(SM.MetalDark, Vector3.zero, new Vector3(0f, 1.1f, 0f), 0.012f, 5);
            for (int i = 0; i < 3; i++) SCyl(SM.MetalDark, new Vector3(0f, 0.25f, 0f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.25f, 0f, 0f), 0.01f, 4);
            SBR(SM.MetalDark, 0f, 1.2f, 0.02f, 0.45f, 0.3f, 0.01f, -18f, 0f, 0f);
            SBR(SM.Paper, 0f, 1.2f, 0.03f, 0.3f, 0.22f, 0.004f, -18f, 0f, 0f);
        }

        /// <summary>A painter's easel with a canvas (the +Z side is painted).</summary>
        private static void SchoolEasel(int picture)
        {
            SBR(SM.Wood, -0.28f, 0.85f, 0.02f, 0.04f, 1.75f, 0.03f, -10f, 0f, 6f);
            SBR(SM.Wood, 0.28f, 0.85f, 0.02f, 0.04f, 1.75f, 0.03f, -10f, 0f, -6f);
            SBR(SM.Wood, 0f, 0.82f, -0.3f, 0.04f, 1.7f, 0.03f, 20f, 0f, 0f);
            SBR(SM.Wood, 0f, 0.78f, 0.06f, 0.7f, 0.04f, 0.06f, -10f, 0f, 0f);
            SBR(SM.Paper, 0f, 1.15f, 0.03f, 0.6f, 0.7f, 0.02f, -10f, 0f, 0f);
            var paint = picture % 3 == 0 ? SM.Blue : picture % 3 == 1 ? SM.Orange : SM.Green;
            if (picture > 0)
            {
                SBR(paint, 0.02f, 1.2f, 0.045f, 0.4f, 0.3f, 0.004f, -10f, 0f, 0f);
                SBR(SM.Red, -0.1f, 1.05f, 0.05f, 0.18f, 0.16f, 0.004f, -10f, 0f, 12f);
            }
            SC(0f, 0.85f, -0.1f, 0.7f, 1.7f, 0.5f);
        }

        /// <summary>A row of ten folding seats of the assembly hall (5.2 m); <paramref name="worn"/>: gaps and a hanging seat.</summary>
        private static void SchoolAulaSeats(bool worn)
        {
            for (int i = 0; i < 10; i++)
            {
                float x = -2.34f + i * 0.52f;
                if (worn && (i == 3 || i == 7)) { SB(SM.MetalDark, x, 0.2f, 0f, 0.4f, 0.03f, 0.03f); continue; }
                bool up = worn ? i % 3 == 0 : i % 4 == 1;
                SB(SM.Seat, x, 0.72f, -0.2f, 0.46f, 0.52f, 0.07f);
                if (up) SB(SM.Seat, x, 0.6f, -0.12f, 0.46f, 0.42f, 0.07f);
                else SB(SM.Seat, x, 0.43f, 0.03f, 0.46f, 0.07f, 0.42f);
            }
            for (int i = 0; i <= 10; i++) SB(SM.WoodDark, -2.6f + i * 0.52f, 0.31f, -0.02f, 0.05f, 0.62f, 0.42f);
            SC(0f, 0.45f, -0.03f, 5.25f, 0.9f, 0.5f);
        }

        private static void SchoolToilet()
        {
            SB(SM.White, 0f, 0.2f, 0.02f, 0.36f, 0.4f, 0.5f);
            SB(SM.Black, 0f, 0.402f, 0.05f, 0.24f, 0.004f, 0.32f, FaceTop);
            SB(SM.White, 0f, 0.6f, -0.24f, 0.4f, 0.42f, 0.16f);
            SCyl(SM.Steel, new Vector3(0f, 0.81f, -0.24f), new Vector3(0f, 0.84f, -0.24f), 0.025f, 6);
            SC(0f, 0.4f, -0.05f, 0.42f, 0.8f, 0.62f);
        }

        /// <summary>A wash basin under a dull mirror; origin on the wall line.</summary>
        private static void SchoolSink()
        {
            SB(SM.White, 0f, 0.8f, 0.22f, 0.5f, 0.16f, 0.4f);
            SB(SM.Black, 0f, 0.882f, 0.23f, 0.36f, 0.004f, 0.26f, FaceTop);
            SB(SM.White, 0f, 0.38f, 0.1f, 0.14f, 0.72f, 0.14f);
            SCyl(SM.Steel, new Vector3(0f, 0.88f, 0.07f), new Vector3(0f, 1.02f, 0.07f), 0.014f, 6);
            SCyl(SM.Steel, new Vector3(0f, 1.02f, 0.07f), new Vector3(0f, 1f, 0.2f), 0.012f, 6);
            SB(SM.Steel, 0f, 1.5f, 0.012f, 0.45f, 0.6f, 0.012f);
            SC(0f, 0.45f, 0.21f, 0.5f, 0.9f, 0.42f);
        }

        private static void SchoolUrinal()
        {
            SB(SM.White, 0f, 0.75f, 0.14f, 0.36f, 0.6f, 0.28f);
            SB(SM.Black, 0f, 0.8f, 0.282f, 0.24f, 0.36f, 0.004f, 16);
            SCyl(SM.Steel, new Vector3(0f, 1.05f, 0.05f), new Vector3(0f, 1.4f, 0.05f), 0.012f, 5);
            SC(0f, 0.75f, 0.14f, 0.36f, 0.6f, 0.28f);
        }
    }
}
