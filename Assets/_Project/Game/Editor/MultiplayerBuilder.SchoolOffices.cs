using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the rooms of the staff on the ground floor - the secretary's office with the key cabinet, the
    /// headmaster's office, the staff room, the nurse's room, the tuck shop and the porter's lodge.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>Small things standing on a table top at a frame point (batched, no colliders).</summary>
        private static void SchoolOnTop(float u, float v, float h, float rel, System.Action build)
        {
            var p = _fr.P(u, v);
            if (h > 0.3f && h < 1.3f && !SchoolSupported(SP(p.x, p.y, h))) { _sUnsupported++; Debug.Log($"[SchoolCheck] nothing under {build.Method.Name} at plan ({p.x:0.0}, {p.y:0.0}) h {h:0.00} floor {_scFloor}"); return; } // its table was left out (doorway): it would float
            SchoolInline(build, SP(p.x, p.y, h), Quaternion.Euler(0f, _fr.Yaw + rel, 0f));
        }

        /// <summary>Something hanging on a wall: built at the frame point with +Z out of the wall.</summary>
        private static void SchoolOnWall(float u, float v, float h, float rel, System.Action build, float clear = 0.8f)
        {
            var p = _fr.P(u, v);
            if (clear > 0f && !SchoolFree(p, clear)) return;
            var rot = Quaternion.Euler(0f, _fr.Yaw + rel, 0f);
            // no wall behind it (an open side, a window): it would hang in the air
            if (!SchoolWallBehind(SP(p.x, p.y, h), rot * Vector3.forward)) { _sNoWall++; Debug.Log($"[SchoolCheck] no wall behind {build.Method.Name} at plan ({p.x:0.0}, {p.y:0.0}) h {h:0.00} floor {_scFloor}"); return; }
            SchoolInline(build, SP(p.x, p.y, h), rot);
        }

        private static void SchoolPhone() { SB(SM.Black, 0f, 0.04f, 0f, 0.2f, 0.08f, 0.16f); SBR(SM.Black, 0f, 0.1f, 0f, 0.24f, 0.04f, 0.05f, 0f, 20f, 0f); }

        private static void SchoolTypewriter() { SB(SM.Metal, 0f, 0.06f, 0f, 0.38f, 0.12f, 0.32f); SB(SM.Black, 0f, 0.14f, 0.08f, 0.4f, 0.05f, 0.06f); SB(SM.Paper, 0f, 0.2f, 0.1f, 0.22f, 0.16f, 0.004f); }

        private static void SchoolOffice(SchoolRoom r)
        {
            float l = _fr.L, w = _fr.Wd;
            if (r.Use == SchoolUse.Office)
            {
                // the secretary: two desks facing the door side, filing cupboards, the key cabinet, a bench for the waiting
                FPut(SchoolTeacherDesk, 4.2f, 6.4f, 270f, 0f, 1.2f);
                SchoolNudge(FPut(SchoolChair, 4.2f, 7.15f, 270f, 0f, 0.8f), 0.1f, 30f);
                SchoolOnTop(4.2f, 6.4f, 0.77f, 90f, SchoolTypewriter);
                SchoolOnTop(4.75f, 6.3f, 0.77f, 60f, SchoolPhone);
                FPut("Computer", () => SchoolComputer(true), 8f, 6.5f, 270f, 0f, 1.2f);
                SchoolTopple(FPut(SchoolChair, 8.1f, 7.4f, 270f, 0f, 0.8f), 0.2f);
                for (int i = 0; i < 4; i++) FCabinet(0.43f, 3.4f + i * 1.05f, 180f, i == 2);
                FPut(SchoolBench, 8.6f, 0.45f, 90f, 0f, 1f);
                SchoolOnWall(5.4f, 0.2f, 1.5f, 90f, () =>
                {
                    // the key cabinet: an open steel box with rows of hooks, most keys gone
                    SB(SM.Metal, 0f, 0f, 0.04f, 0.9f, 0.7f, 0.08f);
                    SB(SM.Black, 0f, 0f, 0.082f, 0.84f, 0.64f, 0.003f, 16);
                    SBR(SM.Metal, -0.62f, 0f, 0.3f, 0.45f, 0.7f, 0.015f, 0f, -70f, 0f);
                    for (int i = 0; i < 24; i++)
                        if (i % 3 != 1) SB(SM.Yellow, -0.35f + (i % 8) * 0.1f, 0.2f - (i / 8) * 0.2f, 0.09f, 0.02f, 0.07f, 0.008f);
                });
                var kp = _fr.P(5.4f, 0.215f);
                var kl = Label3D("Keys", _scProps, SP(kp.x, kp.y, 1.98f), Quaternion.Euler(0f, _fr.Yaw + 270f, 0f), "KEYS", new Color(0.9f, 0.88f, 0.8f, 1f), 0.02f, new Vector2(0.6f, 0.12f));
                SchoolBack(kl, SM.Plate, 0.5f, 0.14f, 0.012f);
                kl.gameObject.isStatic = false;
                var nb = _fr.P(l - 0.2f, 2.2f);
                if (SchoolFree(nb, 1.2f)) Put(SchoolNoticeBoard, nb.x, nb.y, _fr.Yaw);
                SchoolPlant(_fr.P(11f, 8.2f).x, _fr.P(11f, 8.2f).y, 1.3f);
                return;
            }
            // the headmaster: a big desk under the emblem, visitors' chairs, a sofa, bookcases, the safe
            FPut(SchoolTeacherDesk, 2.3f, 3.6f, 180f, 0f, 1.2f);
            SchoolNudge(FPut(SchoolChair, 1.5f, 3.6f, 180f, 0f, 0.8f), 0.15f, 50f);
            SchoolOnTop(2.3f, 3.2f, 0.77f, 200f, SchoolPhone);
            FPut(SchoolChair, 3.4f, 3.1f, 0f, 0f, 0.8f);
            SchoolTopple(FPut(SchoolChair, 3.5f, 4.3f, 0f, 0f, 0.8f), 0.2f, true);
            FBookcase(0.42f, 6.4f, 0f, true, 1f);
            FPut(SchoolSofa, 6.4f, w - 0.62f, 270f, 0f, 1.2f);
            FTable(6.4f, w - 1.7f, 90f, 1f, 0.5f, 0.45f, 1f);
            FCabinet(l - 0.43f, 1.2f, 0f, false);
            FCabinet(l - 0.43f, 7.3f, 0f, true);
            SchoolOnWall(0.2f, 3.6f, 2.35f, 180f, () =>
            {
                SB(SM.Red, 0f, 0f, 0.012f, 0.5f, 0.6f, 0.02f);
                SB(SM.White, 0f, 0.02f, 0.024f, 0.26f, 0.34f, 0.006f);
                SB(SM.White, 0f, 0.1f, 0.026f, 0.42f, 0.1f, 0.006f);
            }, 0f);
            var safe = _fr.P(l - 0.6f, 4.9f);
            if (SchoolFree(safe, 1.2f)) SchoolInline(() =>
            {
                SSolid(SM.MetalDark, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.9f, 0.6f));
                SCyl(SM.Steel, new Vector3(0f, 0.5f, 0.3f), new Vector3(0f, 0.5f, 0.33f), 0.06f, 8);
                SB(SM.Steel, 0.15f, 0.5f, 0.31f, 0.03f, 0.14f, 0.03f);
            }, SP(safe.x, safe.y), Quaternion.Euler(0f, _fr.Yaw, 0f));
            // a flag on a stand in the corner, a carpet
            SchoolOnTop(0.6f, 0.8f, 0f, 0f, () =>
            {
                SCyl(SM.WoodDark, Vector3.zero, new Vector3(0f, 2.1f, 0f), 0.02f, 6);
                SCyl(SM.MetalDark, Vector3.zero, new Vector3(0f, 0.04f, 0f), 0.16f, 8);
                SBR(SM.White, 0.28f, 1.75f, 0f, 0.6f, 0.3f, 0.01f, 0f, 0f, -14f);
                SBR(SM.Red, 0.2f, 1.47f, 0f, 0.6f, 0.3f, 0.01f, 0f, 0f, -14f);
            });
            SchoolOnTop(4.6f, 4.2f, 0f, 0f, () => SB(SM.Seat, 0f, 0.006f, 0f, 3.2f, 0.012f, 4.4f, FaceNoBottom));
        }

        private static void SchoolStaffRoom()
        {
            float l = _fr.L, w = _fr.Wd;
            foreach (float u in new[] { 6.4f, 8.85f }) FTable(u, 4.2f, 90f, 2.4f, 1.2f, 0.75f, 1.2f);
            for (int i = 0; i < 12; i++)
            {
                if (Chance(0.2f)) continue;
                float side = i < 6 ? -1f : 1f, u = 5.5f + (i % 6) * 0.85f;
                var chair = FPut(SchoolChair, u, 4.2f + side * 0.95f, side < 0f ? 90f : 270f, 0f, 0.8f);
                if (Chance(0.15f)) SchoolTopple(chair, 0.2f);
                else SchoolNudge(chair, 0.12f, 35f);
            }
            SchoolOnTop(6.2f, 4.1f, 0.75f, 20f, () => { SB(SM.Paper, 0f, 0.01f, 0f, 0.6f, 0.02f, 0.42f); SCyl(SM.White, new Vector3(0.5f, 0f, 0.2f), new Vector3(0.5f, 0.09f, 0.2f), 0.04f, 7); });
            SchoolOnTop(8.9f, 4.4f, 0.75f, -30f, () => { SB(SM.Books[1], 0f, 0.03f, 0f, 0.3f, 0.06f, 0.22f); SCyl(SM.White, new Vector3(-0.4f, 0f, 0.1f), new Vector3(-0.4f, 0.09f, 0.1f), 0.04f, 7); });
            FPut(SchoolSofa, 0.65f, 4.5f, 180f, 0f, 1.2f);
            FTable(1.7f, 4.5f, 0f, 1f, 0.5f, 0.45f, 1f);
            FBookcase(l - 0.42f, 2.6f, 0f, true, 1f);
            FBookcase(l - 0.42f, 4.7f, 0f, false, 1f);
            for (float u = 4f; u < 12.5f; u += 1.05f) FCabinet(u, w - 0.43f, 270f, Chance(0.25f));
            var nb = _fr.P(l - 0.2f, 7.2f);
            Put(SchoolNoticeBoard, nb.x, nb.y, _fr.Yaw);
            var tp = _fr.P(l - 0.24f, 7.2f);
            var plan = Label3D("Timetable", _scProps, SP(tp.x, tp.y, 2.2f), Quaternion.Euler(0f, _fr.Yaw + 180f, 0f), "TIMETABLE", new Color(0.9f, 0.88f, 0.8f, 1f), 0.025f, new Vector2(1.4f, 0.14f));
            SchoolBack(plan, SM.Plate, 1.2f, 0.17f, 0.012f);
            plan.gameObject.isStatic = false;
        }

        private static void SchoolNurse()
        {
            float l = _fr.L;
            FPut("Bed", () => SchoolBed(false), l - 0.68f, 6.6f, 90f, 0f, 1f);
            // a folding screen in front of the cot
            SchoolOnTop(l - 1.9f, 6.4f, 0f, 90f, () =>
            {
                for (int i = 0; i < 3; i++)
                {
                    var rot = Quaternion.Euler(0f, i % 2 == 0 ? 18f : -18f, 0f);
                    SSolid(SM.White, new Vector3(-0.85f + i * 0.85f, 0.95f, 0f), new Vector3(0.85f, 1.5f, 0.02f), rot);
                    SCyl(SM.Metal, new Vector3(-1.27f + i * 0.85f, 0f, 0f), new Vector3(-1.27f + i * 0.85f, 1.75f, 0f), 0.012f, 5);
                }
            });
            // the medicine cupboard with a red cross
            var mc = _fr.P(0.42f, 6.6f);
            SchoolInline(() =>
            {
                SSolid(SM.White, new Vector3(0f, 0.95f, 0f), new Vector3(0.9f, 1.9f, 0.42f));
                SB(SM.Red, 0f, 1.5f, 0.213f, 0.26f, 0.08f, 0.004f, 16);
                SB(SM.Red, 0f, 1.5f, 0.213f, 0.08f, 0.26f, 0.004f, 16);
                SB(SM.Metal, 0f, 0.95f, 0.212f, 0.012f, 1.8f, 0.004f, 16);
            }, SP(mc.x, mc.y), Quaternion.Euler(0f, _fr.Yaw + 180f, 0f));
            FPut(SchoolTeacherDesk, 4.2f, 7.4f, 270f, 0f, 1.2f);
            SchoolNudge(FPut(SchoolChair, 4.2f, 8.15f, 270f, 0f, 0.8f), 0.1f, 30f);
            FPut(SchoolChair, 4.3f, 6.2f, 90f, 0f, 0.8f);
            // scales and the eye chart
            SchoolOnTop(6.2f, 1f, 0f, 90f, () =>
            {
                SSolid(SM.White, new Vector3(0f, 0.05f, 0f), new Vector3(0.4f, 0.1f, 0.55f));
                SCyl(SM.Metal, new Vector3(0f, 0.1f, -0.22f), new Vector3(0f, 1.5f, -0.22f), 0.02f, 6);
                SB(SM.Metal, 0f, 1.5f, -0.2f, 0.4f, 0.05f, 0.05f);
            });
            SchoolOnWall(5.2f, 0.2f, 1.6f, 90f, () =>
            {
                SB(SM.White, 0f, 0f, 0.008f, 0.5f, 0.9f, 0.012f);
                for (int i = 0; i < 7; i++) SB(SM.Black, 0f, 0.36f - i * 0.11f, 0.016f, 0.38f - i * 0.03f, 0.06f - i * 0.006f, 0.003f, 16);
            });
            var sink = _fr.P(l - 0.2f, 2.4f);
            if (SchoolFree(sink, 0.9f)) Put(SchoolSink, sink.x, sink.y, _fr.Yaw);
            FCabinet(l - 0.43f, 4f, 0f, true);
        }

        private static void SchoolShop()
        {
            float w = _fr.Wd;
            // the counter across the room, goods on the shelves behind it
            SchoolOnTop(5.2f, 6f, 0f, 0f, () =>
            {
                SSolid(SM.Wood, new Vector3(0f, 0.5f, 0f), new Vector3(11f, 1f, 0.6f), null, FaceSides);
                SB(SM.WoodDark, 0f, 1.02f, 0f, 11.1f, 0.04f, 0.7f);
                SB(SM.Metal, 2.5f, 1.14f, 0f, 0.4f, 0.2f, 0.4f);
                SB(SM.Black, 2.5f, 1.27f, -0.08f, 0.3f, 0.06f, 0.2f);
                SCyl(SM.White, new Vector3(-1.5f, 1.04f, 0.05f), new Vector3(-1.5f, 1.3f, 0.05f), 0.09f, 8);
                SCyl(SM.Orange, new Vector3(-2.2f, 1.04f, -0.05f), new Vector3(-2.2f, 1.24f, -0.05f), 0.07f, 8);
                SBR(SM.Paper, 0.5f, 0.6f, -0.305f, 0.6f, 0.4f, 0.004f, 0f, 0f, 3f);
            });
            for (float v = 1.3f; v < w - 1f; v += 1.95f) FRack(0.47f, v, 180f, Chance(0.5f) ? 1 : Chance(0.5f) ? 0 : 3);
            // a fridge with its door hanging open, crates of empties
            SchoolOnTop(2.6f, w - 0.6f, 0f, 90f, () =>
            {
                SSolid(SM.White, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.8f, 0.65f));
                SB(SM.Black, 0f, 0.95f, 0.327f, 0.6f, 1.6f, 0.004f, 16);
                SBR(SM.White, -0.52f, 0.95f, 0.62f, 0.66f, 1.7f, 0.04f, 0f, -75f, 0f);
            });
            for (int i = 0; i < 4; i++) SchoolCrate(_fr.P(3.2f + (i % 2) * 0.5f, 2f + i * 0.9f), 0.45f, i * 20f, i == 3, i == 1 ? 0.45f : 0f);
            var sp = _fr.P(5.515f, 6.5f);
            var sign = Label3D("ShopSign", _scProps, SP(sp.x, sp.y, 0.62f), Quaternion.Euler(0f, _fr.Yaw, 3f), "CLOSED", new Color(0.2f, 0.1f, 0.08f, 1f), 0.03f, new Vector2(0.55f, 0.2f));
            SchoolBack(sign, SM.Cardboard, 0.6f, 0.26f, 0.006f);
            sign.gameObject.isStatic = false;
        }

        private static void SchoolPorter()
        {
            float l = _fr.L, w = _fr.Wd;
            FTable(0.72f, 2.8f, 0f, 2.4f, 0.7f, 0.8f, 0f);
            SchoolOnTop(0.72f, 3.3f, 0.8f, 180f, () =>
            {
                // the monitor of the cameras, a telephone, the key ledger
                SB(SM.Plastic, 0f, 0.17f, 0f, 0.4f, 0.34f, 0.36f);
                SB(SM.Screen, 0f, 0.18f, 0.182f, 0.32f, 0.25f, 0.004f, 16);
                SSub(SchoolPhone, new Vector3(0.7f, 0f, 0.05f), 20f);
                SBR(SM.Books[0], 1.2f, 0.02f, 0.05f, 0.3f, 0.04f, 0.22f, 0f, -10f, 0f);
            });
            SchoolNudge(Put(SchoolChair, _fr.P(1.55f, 2.8f).x, _fr.P(1.55f, 2.8f).y, _fr.Yaw), 0.1f, 40f);
            // the board with the keys of every room
            SchoolOnWall(3.2f, 0.2f, 1.5f, 90f, () =>
            {
                SB(SM.WoodDark, 0f, 0f, 0.012f, 1.4f, 0.9f, 0.02f);
                for (int i = 0; i < 40; i++)
                {
                    SB(SM.White, -0.6f + (i % 10) * 0.133f, 0.34f - (i / 10) * 0.21f, 0.024f, 0.06f, 0.035f, 0.003f, 16);
                    if (i % 4 != 2) SB(SM.Yellow, -0.6f + (i % 10) * 0.133f, 0.27f - (i / 10) * 0.21f, 0.028f, 0.02f, 0.07f, 0.008f);
                }
            }, 0f);
            FPut("Bed", () => SchoolBed(false), l - 0.68f, 4.4f, 90f, 0f, 0.8f);
            FPut("Locker_" + SM.LockerC.name, () => SchoolLocker(SM.LockerC, false), 4.8f, 0.43f, 90f, 0f, 0.8f);
            FTable(l - 0.6f, 7.6f, 90f, 0.9f, 0.6f, 0.75f, 0.8f);
            SchoolOnTop(l - 0.6f, 7.6f, 0.75f, 70f, () =>
            {
                SB(SM.WoodDark, 0f, 0.1f, 0f, 0.34f, 0.2f, 0.12f);
                SCyl(SM.Steel, new Vector3(0.14f, 0.2f, 0f), new Vector3(0.3f, 0.6f, 0f), 0.005f, 4);
                SCyl(SM.Steel, new Vector3(-0.35f, 0f, 0.1f), new Vector3(-0.35f, 0.2f, 0.1f), 0.07f, 8);
            });
        }
    }
}
