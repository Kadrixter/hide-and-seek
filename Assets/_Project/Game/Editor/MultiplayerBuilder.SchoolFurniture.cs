using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: everyday furniture as prototype recipes (origin on the floor, +Z = the front of the piece; each has
    /// one simple box collider): pupils' desk and chair, teacher's desk, cupboards, blackboard, lockers, benches, bins,
    /// tables, book and store shelves, notice boards. Used through <c>Put</c>.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void SLegs(Material m, float hx, float hz, float h, float t = 0.03f)
        {
            for (int i = 0; i < 4; i++) SB(m, i % 2 == 0 ? -hx : hx, h * 0.5f, i < 2 ? -hz : hz, t, h, t, FaceSides);
        }

        /// <summary>A two-seat school desk; the pupils sit on the -Z side.</summary>
        private static void SchoolDesk()
        {
            SB(SM.Wood, 0f, 0.73f, 0f, 1.2f, 0.03f, 0.5f);
            SB(SM.WoodDark, 0f, 0.6f, 0.04f, 1.12f, 0.02f, 0.38f);
            SB(SM.Wood, 0f, 0.5f, 0.235f, 1.12f, 0.34f, 0.015f);
            SLegs(SM.Metal, 0.56f, 0.21f, 0.72f);
            SC(0f, 0.375f, 0f, 1.2f, 0.75f, 0.5f);
        }

        /// <summary>A school chair; the sitter faces +Z.</summary>
        private static void SchoolChair()
        {
            SB(SM.Wood, 0f, 0.44f, 0f, 0.38f, 0.025f, 0.38f);
            SB(SM.Wood, 0f, 0.74f, -0.185f, 0.38f, 0.2f, 0.02f);
            for (int s = -1; s <= 1; s += 2)
            {
                SB(SM.Metal, s * 0.17f, 0.215f, 0.17f, 0.025f, 0.43f, 0.025f, FaceSides);
                SB(SM.Metal, s * 0.17f, 0.42f, -0.185f, 0.025f, 0.84f, 0.025f, FaceSides);
            }
            SC(0f, 0.42f, 0f, 0.4f, 0.84f, 0.4f);
        }

        /// <summary>The teacher's desk: +Z faces the class.</summary>
        private static void SchoolTeacherDesk()
        {
            SB(SM.Wood, 0f, 0.75f, 0f, 1.5f, 0.04f, 0.7f);
            for (int s = -1; s <= 1; s += 2)
            {
                SB(SM.WoodDark, s * 0.52f, 0.365f, 0f, 0.42f, 0.73f, 0.62f, FaceSides);
                for (int d = 0; d < 3; d++) SB(SM.Metal, s * 0.52f, 0.2f + d * 0.2f, -0.315f, 0.12f, 0.02f, 0.02f);
            }
            SB(SM.WoodDark, 0f, 0.45f, 0.3f, 0.62f, 0.5f, 0.02f);
            SC(0f, 0.385f, 0f, 1.5f, 0.77f, 0.7f);
        }

        /// <summary>A two-door cupboard, 1 m wide and 2 m high; open: one door swung out, binders on the shelves.</summary>
        private static void SchoolCabinet(bool open)
        {
            if (!open)
            {
                SB(SM.Wood, 0f, 1f, 0f, 1f, 2f, 0.45f, FaceNoBottom);
                SB(SM.WoodDark, 0f, 1f, 0.226f, 0.012f, 1.92f, 0.004f);
                SB(SM.Metal, -0.06f, 1.05f, 0.235f, 0.02f, 0.14f, 0.02f);
                SB(SM.Metal, 0.06f, 1.05f, 0.235f, 0.02f, 0.14f, 0.02f);
            }
            else
            {
                SB(SM.Wood, 0f, 1f, -0.215f, 1f, 2f, 0.02f);
                SB(SM.Wood, -0.49f, 1f, 0f, 0.02f, 2f, 0.45f);
                SB(SM.Wood, 0.49f, 1f, 0f, 0.02f, 2f, 0.45f);
                SB(SM.Wood, 0f, 1.99f, 0f, 1f, 0.02f, 0.45f);
                SB(SM.Wood, 0f, 0.05f, 0f, 1f, 0.1f, 0.45f);
                for (int i = 0; i < 3; i++)
                {
                    float h = 0.52f + i * 0.47f;
                    SB(SM.Wood, 0f, h, 0f, 0.96f, 0.02f, 0.42f);
                    if (i != 1) for (int b = 0; b < 4 - i; b++) SB(SM.Books[(b * 2 + i) % SM.Books.Length], -0.4f + b * 0.085f, h + 0.17f, -0.03f, 0.07f, 0.31f, 0.26f);
                }
                SBR(SM.Paper, 0.1f, 0.115f, 0.05f, 0.3f, 0.02f, 0.22f, 0f, 20f, 0f);
                SB(SM.Wood, 0.25f, 1.04f, 0.215f, 0.49f, 1.88f, 0.02f);
                SBR(SM.Wood, -0.584f, 1.04f, 0.455f, 0.49f, 1.88f, 0.02f, 0f, -110f, 0f);
            }
            SC(0f, 1f, 0f, 1f, 2f, 0.45f);
        }

        /// <summary>A green blackboard in a wooden frame with a chalk tray; origin on the wall line, +Z = out of the wall.</summary>
        private static void SchoolBlackboard()
        {
            SB(SM.Board, 0f, 1.55f, 0.025f, 3.2f, 1.15f, 0.03f);
            SB(SM.WoodDark, 0f, 2.15f, 0.03f, 3.3f, 0.05f, 0.05f);
            SB(SM.WoodDark, 0f, 0.95f, 0.03f, 3.3f, 0.05f, 0.05f);
            SB(SM.WoodDark, -1.625f, 1.55f, 0.03f, 0.05f, 1.25f, 0.05f);
            SB(SM.WoodDark, 1.625f, 1.55f, 0.03f, 0.05f, 1.25f, 0.05f);
            SB(SM.WoodDark, 0f, 0.91f, 0.08f, 3f, 0.025f, 0.1f);
            SB(SM.White, 0.5f, 0.932f, 0.08f, 0.08f, 0.014f, 0.014f);
            SB(SM.Yellow, -0.9f, 0.945f, 0.08f, 0.13f, 0.04f, 0.07f);
        }

        /// <summary>A bank of four pupils' lockers (1.4 m); <paramref name="open"/>: one stands open and empty.</summary>
        private static void SchoolLocker(Material paint, bool open)
        {
            SB(SM.MetalDark, 0f, 0.05f, 0f, 1.36f, 0.1f, 0.4f, FaceSides);
            SB(paint, 0f, 0.975f, 0f, 1.4f, 1.75f, 0.45f);
            for (int i = 0; i < 4; i++)
            {
                float cx = -0.525f + i * 0.35f;
                if (i > 0) SB(SM.MetalDark, cx - 0.175f, 0.975f, 0.226f, 0.012f, 1.72f, 0.004f);
                if (open && i == 2)
                {
                    SB(SM.Black, cx, 0.975f, 0.2262f, 0.32f, 1.68f, 0.003f, 16);
                    SBR(paint, cx - 0.165f - 0.05f, 0.975f, 0.225f + 0.158f, 0.33f, 1.7f, 0.015f, 0f, -108f, 0f);
                    continue;
                }
                SB(SM.MetalDark, cx, 1.6f, 0.2262f, 0.2f, 0.07f, 0.003f, 16);
                SB(SM.White, cx, 1.74f, 0.2262f, 0.08f, 0.035f, 0.003f, 16);
                SB(SM.Metal, cx + 0.12f, 1f, 0.235f, 0.02f, 0.1f, 0.02f);
            }
            SC(0f, 0.925f, 0f, 1.4f, 1.85f, 0.45f);
        }

        /// <summary>A slatted bench on steel legs, 1.8 m.</summary>
        private static void SchoolBench()
        {
            for (int i = -1; i <= 1; i++) SB(SM.Planks, 0f, 0.43f, i * 0.125f, 1.8f, 0.04f, 0.11f);
            SB(SM.MetalDark, -0.75f, 0.205f, 0f, 0.05f, 0.41f, 0.34f);
            SB(SM.MetalDark, 0.75f, 0.205f, 0f, 0.05f, 0.41f, 0.34f);
            SC(0f, 0.225f, 0f, 1.8f, 0.45f, 0.38f);
        }

        private static void SchoolBin()
        {
            SCyl(SM.Metal, Vector3.zero, new Vector3(0f, 0.42f, 0f), 0.16f, 10);
            SCyl(SM.MetalDark, new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0.43f, 0f), 0.17f, 10, false);
            SCyl(SM.Black, new Vector3(0f, 0.421f, 0f), new Vector3(0f, 0.424f, 0f), 0.14f, 10);
            SC(0f, 0.21f, 0f, 0.3f, 0.42f, 0.3f);
        }

        /// <summary>A fire extinguisher on its wall bracket (decoration); origin on the wall line.</summary>
        private static void SchoolExtinguisher()
        {
            SB(SM.Metal, 0f, 1.15f, 0.012f, 0.14f, 0.34f, 0.02f);
            SCyl(SM.Red, new Vector3(0f, 0.9f, 0.1f), new Vector3(0f, 1.35f, 0.1f), 0.075f, 8);
            SCyl(SM.MetalDark, new Vector3(0f, 1.35f, 0.1f), new Vector3(0f, 1.43f, 0.1f), 0.028f, 6);
            SB(SM.Black, 0.08f, 1.25f, 0.1f, 0.02f, 0.28f, 0.02f);
            SB(SM.White, 0f, 1.12f, 0.176f, 0.09f, 0.1f, 0.003f, 16);
        }

        /// <summary>A wall display case with what was left in it (cups, papers); origin on the wall line.</summary>
        private static void SchoolShowcase()
        {
            SB(SM.WoodDark, 0f, 1.5f, 0.02f, 1.7f, 1.2f, 0.03f);
            SB(SM.WoodDark, 0f, 2.09f, 0.08f, 1.7f, 0.04f, 0.14f);
            SB(SM.WoodDark, 0f, 0.91f, 0.08f, 1.7f, 0.04f, 0.14f);
            SB(SM.WoodDark, -0.83f, 1.5f, 0.08f, 0.04f, 1.2f, 0.14f);
            SB(SM.WoodDark, 0.83f, 1.5f, 0.08f, 0.04f, 1.2f, 0.14f);
            SB(SM.Wood, 0f, 1.5f, 0.08f, 1.62f, 0.02f, 0.12f);
            SCyl(SM.Yellow, new Vector3(-0.5f, 1.51f, 0.08f), new Vector3(-0.5f, 1.72f, 0.08f), 0.045f, 7);
            SCyl(SM.Yellow, new Vector3(-0.25f, 1.51f, 0.08f), new Vector3(-0.25f, 1.66f, 0.08f), 0.035f, 7);
            SCyl(SM.Steel, new Vector3(0.45f, 0.93f, 0.08f), new Vector3(0.45f, 1.18f, 0.08f), 0.05f, 7);
            SBR(SM.Paper, 0.3f, 1.8f, 0.04f, 0.21f, 0.3f, 0.004f, 0f, 0f, 4f);
            SBR(SM.Paper, 0.6f, 1.76f, 0.04f, 0.21f, 0.3f, 0.004f, 0f, 0f, -6f);
            SBR(SM.Paper, -0.2f, 1.2f, 0.04f, 0.3f, 0.21f, 0.004f, 0f, 0f, 2f);
        }

        /// <summary>A cork notice board with curling papers; origin on the wall line.</summary>
        private static void SchoolNoticeBoard()
        {
            SB(SM.Cardboard, 0f, 1.55f, 0.012f, 1.6f, 1f, 0.02f);
            SB(SM.WoodDark, 0f, 2.06f, 0.015f, 1.66f, 0.04f, 0.03f);
            SB(SM.WoodDark, 0f, 1.04f, 0.015f, 1.66f, 0.04f, 0.03f);
            for (int i = 0; i < 7; i++)
                SBR(i % 3 == 1 ? SM.Yellow : SM.Paper, -0.6f + (i % 4) * 0.4f, 1.3f + (i / 4) * 0.42f + (i % 2) * 0.06f, 0.026f, 0.21f, 0.3f, 0.003f, 0f, 0f, (i * 37 % 13) - 6f);
        }

        /// <summary>A plain table on four legs.</summary>
        private static void SchoolTable(float w, float d, float h, Material top)
        {
            SB(top, 0f, h - 0.02f, 0f, w, 0.04f, d);
            SB(SM.WoodDark, 0f, h - 0.09f, 0f, w - 0.12f, 0.1f, d - 0.12f, FaceSides);
            SLegs(SM.WoodDark, w * 0.5f - 0.06f, d * 0.5f - 0.06f, h - 0.04f, 0.05f);
            SC(0f, h * 0.5f, 0f, w, h, d);
        }

        /// <summary>A double-sided bookcase, 2 x 2 x 0.4 m; <paramref name="sparse"/>: half of the books gone, some lying flat.</summary>
        private static void SchoolBookcase(bool sparse)
        {
            SB(SM.WoodDark, -0.99f, 1f, 0f, 0.03f, 2f, 0.4f);
            SB(SM.WoodDark, 0.99f, 1f, 0f, 0.03f, 2f, 0.4f);
            SB(SM.WoodDark, 0f, 1.985f, 0f, 2f, 0.03f, 0.4f);
            SB(SM.WoodDark, 0f, 1f, 0f, 1.96f, 2f, 0.012f, 48);
            for (int s = 0; s < 5; s++)
            {
                float h = 0.08f + s * 0.385f;
                SB(SM.WoodDark, 0f, h, 0f, 1.96f, 0.025f, 0.38f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = -0.95f;
                    for (int b = 0; b < 5 && x < 0.7f; b++)
                    {
                        int k = s * 11 + b * 5 + (side + 1) * 3;
                        float bw = 0.22f + Hash01(k * 7 + 1) * 0.3f, bh = 0.2f + Hash01(k * 13 + 2) * 0.11f;
                        bool gone = Hash01(k * 3 + 5) < (sparse ? 0.55f : 0.12f);
                        if (!gone) SB(SM.Books[k % SM.Books.Length], x + bw * 0.5f, h + 0.0125f + bh * 0.5f, side * 0.1f, bw, bh, 0.16f);
                        else if (sparse && k % 3 == 0) SBR(SM.Books[k % SM.Books.Length], x + 0.14f, h + 0.04f, side * 0.1f, 0.22f, 0.05f, 0.16f, 0f, k * 17f, 0f);
                        x += bw + 0.02f;
                    }
                }
            }
            SC(0f, 1f, 0f, 2f, 2f, 0.4f);
        }

        /// <summary>
        /// Steel store shelving, 1.8 x 2 x 0.5 m; <paramref name="load"/>: 0 cardboard boxes, 1 crates and cans,
        /// 2 binders (the archive), 3 nearly empty.
        /// </summary>
        private static void SchoolRack(int load)
        {
            SLegs(SM.Metal, 0.88f, 0.23f, 2f, 0.04f);
            for (int s = 0; s < 4; s++)
            {
                float h = 0.12f + s * 0.58f;
                SB(SM.Metal, 0f, h, 0f, 1.8f, 0.03f, 0.5f);
                float x = -0.82f;
                for (int b = 0; b < 6 && x < 0.6f; b++)
                {
                    int k = s * 7 + b * 3 + load * 31;
                    float r = Hash01(k * 5 + 3), bw = load == 2 ? 0.07f + r * 0.03f : 0.3f + r * 0.25f;
                    if (r < (load == 3 ? 0.8f : 0.2f)) { x += bw + 0.05f; continue; }
                    if (load == 2)
                    {
                        // a run of binders
                        for (int n = 0; n < 6; n++) SB(SM.Books[(k + n) % SM.Books.Length], x + n * (bw + 0.006f) + bw * 0.5f, h + 0.175f, 0f, bw, 0.32f, 0.28f);
                        x += 6 * (bw + 0.006f) + 0.08f;
                        continue;
                    }
                    float bh = 0.22f + Hash01(k * 11 + 7) * 0.2f;
                    if (load == 1 && b % 2 == 1) SCyl(SM.Steel, new Vector3(x + 0.12f, h + 0.015f, 0f), new Vector3(x + 0.12f, h + 0.3f, 0f), 0.11f, 8);
                    else SBR(load == 1 ? SM.Crate : SM.Cardboard, x + bw * 0.5f, h + 0.015f + bh * 0.5f, 0f, bw, bh, 0.38f, 0f, (r - 0.5f) * 14f, 0f);
                    x += bw + 0.06f;
                }
            }
            SC(0f, 1f, 0f, 1.8f, 2f, 0.5f);
        }

        /// <summary>A worn three-seat sofa.</summary>
        private static void SchoolSofa()
        {
            SB(SM.Seat, 0f, 0.22f, 0f, 1.9f, 0.44f, 0.8f);
            SB(SM.Seat, 0f, 0.62f, -0.32f, 1.9f, 0.5f, 0.18f);
            SB(SM.Seat, -0.88f, 0.4f, 0f, 0.16f, 0.6f, 0.8f);
            SB(SM.Seat, 0.88f, 0.4f, 0f, 0.16f, 0.6f, 0.8f);
            SC(0f, 0.43f, 0f, 1.9f, 0.86f, 0.8f);
        }

        /// <summary>An iron cot with a mattress (the nurse's room; <paramref name="bunk"/>: two levels, the shelter).</summary>
        private static void SchoolBed(bool bunk)
        {
            int levels = bunk ? 2 : 1;
            for (int l = 0; l < levels; l++)
            {
                float h = 0.42f + l * 0.95f;
                SB(SM.Metal, 0f, h, 0f, 0.85f, 0.04f, 1.95f);
                SB(l == 0 ? SM.Paper : SM.Cardboard, 0f, h + 0.08f, 0f, 0.8f, 0.12f, 1.88f);
                if (!bunk) SB(SM.White, 0f, h + 0.17f, -0.75f, 0.5f, 0.08f, 0.3f);
            }
            SLegs(SM.Metal, 0.42f, 0.96f, bunk ? 1.75f : 0.8f, 0.04f);
            SC(0f, bunk ? 0.85f : 0.3f, 0f, 0.88f, bunk ? 1.7f : 0.6f, 1.98f);
        }
    }
}
