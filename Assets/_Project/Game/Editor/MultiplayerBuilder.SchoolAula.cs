using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the assembly hall on +2 - a stage with steps, the red curtain drawn to the sides, a lectern and
    /// what is left of the last school assembly, rows of folding seats with a cross aisle between the two doors, and
    /// the control booth at the back (mixing desk, two spotlights on stands).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void SchoolAula(SchoolRoom r)
        {
            float w = _fr.Wd, l = _fr.L, top = SchoolCeilY(r) - SchoolPlan.FloorY(_scFloor);
            const float stage = 0.9f, edge = 5.6f;
            // the stage, with steps at both ends of its front edge
            SchoolOnTop((0.2f + edge) * 0.5f, w * 0.5f, 0f, 0f, () =>
            {
                SSolid(SM.FloorParquet, new Vector3(0f, stage * 0.5f, 0f), new Vector3(w - 0.4f, stage, edge - 0.2f), null, FaceNoBottom);
                SB(SM.WoodDark, 0f, stage * 0.5f, -(edge - 0.2f) * 0.5f - 0.011f, w - 0.4f, stage, 0.02f, 32 | FaceTop);
                foreach (float x in new[] { -8f, 8f })
                    for (int s = 0; s < 2; s++)
                        SSolid(SM.WoodDark, new Vector3(x, (0.6f - s * 0.3f) * 0.5f, -(edge - 0.2f) * 0.5f - 0.185f - s * 0.35f), new Vector3(2f, 0.6f - s * 0.3f, 0.35f), null, FaceNoBottom);
            });
            // curtains: the back cloth, the main curtain drawn to both sides, a pelmet across
            SchoolOnTop(0.45f, w * 0.5f, stage, 0f, () => SBox(SM.Curtain, new Vector3(0f, (top - stage) * 0.5f, 0f), new Vector3(w - 1f, top - stage, 0.06f)));
            SchoolOnTop(edge - 0.5f, w * 0.5f, stage, 0f, () =>
            {
                foreach (float x in new[] { -14.2f, 14.2f })
                {
                    SSolid(SM.Curtain, new Vector3(x, (top - stage) * 0.5f, 0f), new Vector3(9f, top - stage, 0.1f));
                    SBox(SM.Curtain, new Vector3(x * 0.72f, (top - stage) * 0.5f, 0.06f), new Vector3(1.4f, top - stage, 0.1f), Quaternion.Euler(0f, 0f, x > 0f ? 4f : -4f));
                }
                SBox(SM.Curtain, new Vector3(0f, top - stage - 0.35f, -0.08f), new Vector3(w - 0.6f, 0.7f, 0.08f));
            });
            var bp = _fr.P(0.5f, w * 0.5f);
            var banner = Label3D("Banner", _scProps, SP(bp.x, bp.y, 2.75f), Quaternion.Euler(0f, _fr.Yaw, 0f), "END OF SCHOOL YEAR", new Color(0.85f, 0.7f, 0.3f, 0.95f), 0.07f, new Vector2(14f, 0.6f));
            SchoolBack(banner, SM.Banner, 10.5f, 0.95f, 0.01f, SM.Wood);
            banner.gameObject.isStatic = false;
            // on the stage: a lectern, chairs of the presidium, a piano in the wing
            SchoolOnTop(4.2f, w * 0.5f - 4f, stage, 180f, () =>
            {
                SSolid(SM.WoodDark, new Vector3(0f, 0.55f, 0f), new Vector3(0.6f, 1.1f, 0.45f));
                SBR(SM.Wood, 0f, 1.13f, 0f, 0.66f, 0.03f, 0.5f, -14f, 0f, 0f);
                SCyl(SM.MetalDark, new Vector3(0.15f, 1.15f, 0f), new Vector3(0.15f, 1.4f, 0.1f), 0.008f, 4);
            });
            for (int i = 0; i < 5; i++)
            {
                var chair = FPut(SchoolChair, 2.4f, w * 0.5f + 1f + i * 0.9f, 180f, stage, 0f);
                if (i == 1 || i == 4) SchoolTopple(chair, 0.2f, i == 4);
            }
            FPut(SchoolPiano, 2.2f, 4.2f, 150f, stage, 0f);
            // rows of seats: three blocks either side of the centre aisle, a cross aisle between the doors
            foreach (float u in new[] { 7.8f, 8.95f, 10.1f, 13.9f, 15.05f, 16.2f, 17.35f, 18.5f })
            for (int b = 0; b < 6; b++)
            {
                if (Chance(0.06f)) continue;
                float v = b < 3 ? 3.4f + 2.6f + b * 5.22f : w - 3.4f - 2.6f - (b - 3) * 5.22f;
                bool worn = Chance(0.35f);
                FPut(worn ? "AulaSeatsWorn" : "AulaSeats", () => SchoolAulaSeats(worn), u, v, 0f, 0f, 0f);
            }
            // the control booth at the back: a low partition, the mixing desk, two spotlights
            float bu = l - 2.2f, bv = w * 0.5f;
            SchoolOnTop(bu, bv, 0f, 180f, () =>
            {
                SSolid(SM.WoodDark, new Vector3(0f, 0.55f, -1.5f), new Vector3(7f, 1.1f, 0.08f));
                SSolid(SM.WoodDark, new Vector3(-3.5f, 0.55f, -0.2f), new Vector3(0.08f, 1.1f, 2.6f));
                SSolid(SM.WoodDark, new Vector3(3.5f, 0.55f, -0.65f), new Vector3(0.08f, 1.1f, 1.7f));
                SB(SM.Wood, 0f, 1.12f, -1.5f, 7.1f, 0.04f, 0.3f);
                // the desk with the lighting board
                SSolid(SM.Wood, new Vector3(0f, 0.4f, -0.95f), new Vector3(3.2f, 0.8f, 0.8f));
                SBR(SM.MetalDark, 0f, 0.88f, -0.95f, 1.6f, 0.1f, 0.6f, 12f, 0f, 0f);
                for (int i = 0; i < 30; i++)
                    SB(i % 6 == 0 ? SM.Red : i % 4 == 0 ? SM.Yellow : SM.White, -0.65f + (i % 10) * 0.145f, 0.96f - (i / 10) * 0.04f, -1.12f + (i / 10) * 0.17f, 0.03f, 0.04f, 0.05f);
                SB(SM.Metal, 1.25f, 0.92f, -0.9f, 0.5f, 0.24f, 0.4f);
                foreach (float x in new[] { -2.6f, 2.6f })
                {
                    SCyl(SM.MetalDark, new Vector3(x, 0f, -0.6f), new Vector3(x, 1.9f, -0.6f), 0.025f, 6);
                    for (int k = 0; k < 3; k++) SCyl(SM.MetalDark, new Vector3(x, 0.3f, -0.6f), new Vector3(x, 0f, -0.6f) + Quaternion.Euler(0f, k * 120f, 0f) * new Vector3(0.4f, 0f, 0f), 0.015f, 4);
                    SCyl(SM.Black, new Vector3(x, 2f, -0.35f), new Vector3(x, 1.86f, -0.95f), 0.14f, 10);
                    SCyl(SM.LampOff, new Vector3(x, 1.858f, -0.955f), new Vector3(x, 1.855f, -0.965f), 0.12f, 10);
                }
            });
            SchoolNudge(FPut(SchoolChair, bu + 0.2f, bv, 0f, 0f, 0f), 0.2f, 60f);
            var plate = _fr.P(bu - 1.55f, bv);
            var booth = Label3D("Booth", _scProps, SP(plate.x, plate.y, 0.75f), Quaternion.Euler(0f, _fr.Yaw + 180f, 0f), "CONTROL BOOTH", new Color(0.85f, 0.82f, 0.7f, 1f), 0.03f, new Vector2(1.6f, 0.2f));
            SchoolBack(booth, SM.Plate, 1.75f, 0.3f, 0.015f, null, true);
            booth.gameObject.isStatic = false;
            // bunting left hanging across the hall
            for (int i = 0; i < 26; i++)
            {
                float v = 2f + i * 1.42f, sag = Mathf.Sin(i / 25f * Mathf.PI) * 0.5f;
                SchoolOnTop(11.5f, v, top - 0.25f - sag, 0f, () => SBR(i % 3 == 0 ? SM.Red : i % 3 == 1 ? SM.Yellow : SM.Blue, 0f, -0.15f, 0f, 0.26f, 0.3f, 0.005f, 0f, 0f, 45f));
            }
        }
    }
}
