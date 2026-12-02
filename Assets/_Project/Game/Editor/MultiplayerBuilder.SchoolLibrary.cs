using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the library (bookcases in close rows - good hiding - with the librarian's desk by the door), the
    /// reading room, the school radio room and the attic full of old desks.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static GameObject FBookcase(float u, float v, float rel, bool sparse, float clear = 1.5f) =>
            FPut(sparse ? "BookcaseSparse" : "Bookcase", () => SchoolBookcase(sparse), u, v, rel, 0f, clear);

        /// <summary>A small pile of books dropped on the floor.</summary>
        private static void SchoolBookPile(Vector2 p, int n)
        {
            if (!SchoolFree(p, 0.6f)) return;
            float yaw = Rn(0f, 180f);
            SchoolInline(() =>
            {
                for (int i = 0; i < n; i++)
                    SBox(SM.Books[_rnd.Next(SM.Books.Length)], new Vector3(Rn(-0.25f, 0.25f), 0.025f + (i % 3) * 0.045f, Rn(-0.25f, 0.25f)), new Vector3(0.22f, 0.045f, 0.16f), Quaternion.Euler(0f, Rn(0f, 180f), 0f), FaceNoBottom);
            }, SP(p.x, p.y), Quaternion.Euler(0f, yaw, 0f));
        }

        private static void SchoolLibrary()
        {
            float l = _fr.L;
            bool leaned = false;
            for (float u = 2.2f; u < l - 2.4f; u += 1.7f)
            {
                var a = FBookcase(u, 1.5f, 0f, Chance(0.3f));
                FBookcase(u, 3.55f, 0f, Chance(0.3f));
                if (Mathf.Abs(u - 14f) > 4.2f) FBookcase(u, 7.65f, 0f, Chance(0.4f));
                if (a != null && !leaned && u > 9f && u < l - 6f)
                {
                    // one has gone over and rests on the next row
                    leaned = true;
                    a.transform.rotation *= Quaternion.Euler(-36f, 0f, 0f);
                    a.transform.position += Vector3.up * 0.1f;
                    SchoolBookPile(_fr.P(u + 0.9f, 1.4f), 9);
                }
                if (Chance(0.4f)) SchoolBookPile(_fr.P(u + 0.85f, Rn(4.9f, 6.2f)), _rnd.Next(2, 6));
            }
            // the librarian's desk by the door, the card index behind it
            FPut(SchoolTeacherDesk, 12.2f, 7.8f, 180f, 0f, 1.2f);
            SchoolNudge(FPut(SchoolChair, 11.4f, 7.8f, 180f, 0f, 0.8f), 0.1f, 30f);
            FCabinet(10.4f, 8.57f, 270f, false);
            FCabinet(17.8f, 8.57f, 270f, true);
        }

        private static void SchoolReadingRoom()
        {
            float l = _fr.L;
            for (float u = 3.2f; u < l - 2.2f; u += 3.3f)
            foreach (float v in new[] { 2.5f, 6.3f })
            {
                var table = FTable(u, v, 90f, 1.6f, 0.9f, 0.75f, 1.3f);
                if (table == null) continue;
                SchoolNudge(table, 0.1f, 8f);
                for (int i = 0; i < 4; i++)
                {
                    if (Chance(0.25f)) continue;
                    float side = i < 2 ? -1f : 1f;
                    var chair = FPut(SchoolChair, u + (i % 2 == 0 ? -0.4f : 0.4f), v + side * 0.78f, side < 0f ? 90f : 270f, 0f, 0.8f);
                    if (Chance(0.15f)) SchoolTopple(chair, 0.2f);
                    else SchoolNudge(chair, 0.12f, 30f);
                }
                if (Chance(0.5f)) SchoolBookPile(_fr.P(u + 1.4f, v + Rn(-0.5f, 0.5f)), 3);
            }
            for (float v = 1.6f; v < 8f; v += 2.1f) FBookcase(0.42f, v, 0f, Chance(0.5f), 1.1f);
            var g = _fr.P(3.2f, 2.5f);
            Put(SchoolGlobe, g.x, g.y, 30f, 0.75f);
        }

        /// <summary>The school radio: a mixing desk with a microphone, a reel recorder, loudspeakers, an equipment rack.</summary>
        private static void SchoolRadioRoom()
        {
            float w = _fr.Wd;
            FTable(0.68f, w * 0.5f, 0f, 2.4f, 0.8f, 0.75f, 0f);
            var d = _fr.P(0.68f, w * 0.5f);
            SchoolInline(() =>
            {
                SBR(SM.MetalDark, 0f, 0.07f, 0f, 1.2f, 0.1f, 0.5f, -12f, 0f, 0f);
                for (int i = 0; i < 24; i++)
                    SB(i % 5 == 0 ? SM.Red : i % 3 == 0 ? SM.Yellow : SM.White, -0.5f + (i % 8) * 0.14f, 0.13f + (i / 8) * 0.03f, -0.15f + (i / 8) * 0.14f, 0.03f, 0.03f, 0.03f);
                SCyl(SM.MetalDark, new Vector3(-0.85f, 0f, 0.1f), new Vector3(-0.85f, 0.3f, 0.1f), 0.012f, 5);
                SBall(SM.Metal, new Vector3(-0.85f, 0.34f, 0.08f), Vector3.one * 0.045f, 6);
                SB(SM.Metal, 0.9f, 0.14f, 0.1f, 0.42f, 0.28f, 0.34f);
                SCyl(SM.White, new Vector3(0.8f, 0.2f, -0.08f), new Vector3(0.8f, 0.2f, -0.06f), 0.09f, 10);
                SCyl(SM.White, new Vector3(1f, 0.2f, -0.08f), new Vector3(1f, 0.2f, -0.06f), 0.09f, 10);
            }, SP(d.x, d.y, 0.75f), Quaternion.Euler(0f, _fr.Yaw + 180f, 0f));
            SchoolNudge(FPut(SchoolChair, 1.5f, w * 0.5f, 0f, 0f, 0.8f), 0.15f, 40f);
            foreach (float v in new[] { 0.65f, w - 0.65f })
            {
                var p = _fr.P(0.6f, v);
                SchoolInline(() =>
                {
                    SSolid(SM.Black, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 1f, 0.4f));
                    SCyl(SM.MetalDark, new Vector3(0f, 0.7f, 0.2f), new Vector3(0f, 0.7f, 0.21f), 0.17f, 10);
                    SCyl(SM.MetalDark, new Vector3(0f, 0.3f, 0.2f), new Vector3(0f, 0.3f, 0.21f), 0.1f, 10);
                }, SP(p.x, p.y), Quaternion.Euler(0f, _fr.Yaw + 180f, 0f));
            }
            // the equipment rack with its dead lamps, tapes on a shelf, the bell button
            var rk = _fr.P(4.5f, w - 0.55f);
            SchoolInline(() =>
            {
                SSolid(SM.MetalDark, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.6f));
                for (int i = 0; i < 5; i++)
                {
                    SB(SM.Metal, 0f, 0.3f + i * 0.3f, 0.302f, 0.52f, 0.22f, 0.004f, 16);
                    SB(i % 2 == 0 ? SM.Red : SM.Green, -0.18f, 0.3f + i * 0.3f, 0.306f, 0.03f, 0.03f, 0.004f, 16);
                }
            }, SP(rk.x, rk.y), Quaternion.Euler(0f, _fr.Yaw + 270f, 0f));
            FRack(_fr.L - 0.47f, w * 0.5f, 0f, 0);
            var bell = _fr.P(0.21f, 1.7f);
            SBox(SM.Red, SP(bell.x, bell.y, 1.4f), new Vector3(0.16f, 0.16f, 0.06f));
            var label = Label3D("Bell", _scProps, SP(_fr.P(0.215f, 1.7f).x, _fr.P(0.215f, 1.7f).y, 1.62f), Quaternion.Euler(0f, _fr.Yaw, 0f), "BELL", new Color(0.9f, 0.88f, 0.8f, 1f), 0.02f, new Vector2(0.5f, 0.12f));
            SchoolBack(label, SM.Plate, 0.42f, 0.13f, 0.012f);
            label.gameObject.isStatic = false;
        }

        /// <summary>The attic: timber posts, stacks of written-off desks and chairs, boxes, old boards leaning on the walls.</summary>
        private static void SchoolAttic()
        {
            float l = _fr.L, w = _fr.Wd;
            for (float u = 5f; u < l - 2f; u += 6f)
            foreach (float v in new[] { 6f, 12f })
            {
                var p = _fr.P(u, v);
                SchoolInline(() =>
                {
                    SSolid(SM.Planks, new Vector3(0f, 1.75f, 0f), new Vector3(0.2f, 3.5f, 0.2f), null, FaceSides);
                    SBox(SM.Planks, new Vector3(0.45f, 3f, 0f), new Vector3(0.12f, 1.3f, 0.12f), Quaternion.Euler(0f, 0f, 45f));
                    SBox(SM.Planks, new Vector3(-0.45f, 3f, 0f), new Vector3(0.12f, 1.3f, 0.12f), Quaternion.Euler(0f, 0f, -45f));
                }, SP(p.x, p.y), Quaternion.Euler(0f, _fr.Yaw, 0f));
            }
            // junk stacked along the back wall only: the middle stays a walkway
            for (int i = 0; i < 10; i++)
            {
                float u = Rn(1.5f, l - 1.5f), v = Rn(w - 2.1f, w - 1.3f), yaw = Rn(-15f, 15f);
                if (!SchoolFree(_fr.P(u, v), 1.6f)) continue;
                if (i % 3 == 0)
                {
                    // chairs stacked into one another
                    for (int k = 0; k < _rnd.Next(3, 6); k++) FPut(SchoolChair, u, v, yaw, k * 0.13f, 0f);
                }
                else
                {
                    FPut(SchoolDesk, u, v, yaw, 0f, 0f);
                    var up = FPut(SchoolDesk, u, v, yaw + Rn(-12f, 12f), 0f, 0f);
                    up.transform.rotation *= Quaternion.Euler(180f, 0f, 0f);
                    up.transform.position += Vector3.up * 1.5f;
                    if (Chance(0.4f)) SchoolTopple(FPut(SchoolChair, u + 0.9f, v + 0.3f, yaw, 0f, 0f), 0.2f, true);
                }
            }
            for (int i = 0; i < 9; i++) { float s = Rn(0.45f, 0.75f); SchoolCrate(_fr.P(Rn(1f, l - 1f), 0.25f + s * 0.75f), s, Rn(-10f, 10f), i % 2 == 0); } // boxes by the side wall
            // two old blackboards and a spare door leaning on the back wall
            for (int i = 0; i < 2; i++)
            {
                var board = FPut(SchoolBlackboard, l - 0.55f, 4f + i * 6.5f, 0f, -0.75f, 0.5f);
                if (board != null) board.transform.rotation *= Quaternion.Euler(-12f, 0f, i * 3f);
            }
        }
    }
}
