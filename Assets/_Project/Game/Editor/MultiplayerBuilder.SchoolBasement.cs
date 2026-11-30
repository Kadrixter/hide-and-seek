using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the technical basement - the boiler room (two boilers, pipes, tank, pump), the coal store with its
    /// heaps, the switch room (cabinets, a caged transformer), the air-raid shelter (bunks, benches, supplies, the
    /// ventilator) and the low service tunnel under the courtyard with its pipes.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>A pipe run in world space, cut into 4 m lengths with flanges at the joints.</summary>
        private static void SchoolPipe(Material m, Vector3 a, Vector3 b, float r, bool flanges = true)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / 4f));
            var dir = (b - a).normalized;
            for (int i = 0; i < n; i++)
            {
                var p = Vector3.Lerp(a, b, i / (float)n);
                SCyl(m, p, Vector3.Lerp(a, b, (i + 1) / (float)n), r, 8, false);
                if (flanges && i > 0) SCyl(SM.MetalDark, p - dir * 0.03f, p + dir * 0.03f, r * 1.4f, 8);
            }
        }

        /// <summary>A hand wheel of a valve: a ring with spokes round the +Z axis.</summary>
        private static void SchoolValve(Vector3 c, float r)
        {
            for (int k = 0; k < 10; k++)
            {
                float a0 = k * Mathf.PI / 5f, a1 = (k + 1) * Mathf.PI / 5f;
                SCyl(SM.Red, c + new Vector3(Mathf.Cos(a0), Mathf.Sin(a0), 0f) * r, c + new Vector3(Mathf.Cos(a1), Mathf.Sin(a1), 0f) * r, r * 0.12f, 5, false);
            }
            SCyl(SM.Red, c + Vector3.left * r, c + Vector3.right * r, r * 0.08f, 4, false);
            SCyl(SM.Red, c + Vector3.down * r, c + Vector3.up * r, r * 0.08f, 4, false);
            SCyl(SM.MetalDark, c, c - Vector3.forward * 0.15f, r * 0.15f, 5);
        }

        /// <summary>A solid-fuel boiler: a drum on cradles, the fire door and gauges on its +Z face, the flue going up.</summary>
        private static void SchoolBoiler()
        {
            SCyl(SM.Rust, new Vector3(0f, 1.25f, -1.6f), new Vector3(0f, 1.25f, 1.6f), 1.05f, 14);
            SB(SM.FloorConcrete, 0f, 0.2f, -1f, 1.6f, 0.4f, 0.4f);
            SB(SM.FloorConcrete, 0f, 0.2f, 1f, 1.6f, 0.4f, 0.4f);
            SB(SM.MetalDark, 0f, 1.05f, 1.62f, 0.7f, 0.5f, 0.06f);
            SB(SM.Black, 0f, 0.45f, 1.62f, 0.5f, 0.25f, 0.06f);
            SB(SM.Metal, 0.25f, 1.05f, 1.67f, 0.05f, 0.3f, 0.05f);
            SCyl(SM.White, new Vector3(-0.5f, 1.75f, 1.6f), new Vector3(-0.5f, 1.75f, 1.64f), 0.11f, 10);
            SCyl(SM.White, new Vector3(0.5f, 1.75f, 1.6f), new Vector3(0.5f, 1.75f, 1.64f), 0.08f, 10);
            SCyl(SM.MetalDark, new Vector3(0f, 2.2f, -1.1f), new Vector3(0f, 3.5f, -1.1f), 0.3f, 10, false);
            SCyl(SM.Copper, new Vector3(0f, 2.25f, 0.6f), new Vector3(0f, 2.9f, 0.6f), 0.08f, 8, false);
            SC(0f, 1.15f, 0f, 2.1f, 2.3f, 3.3f);
        }

        /// <summary>A switch cabinet, 0.8 x 2 m; shut (meters, lamps, a lever) or open (rows of fuses, loose wires).</summary>
        private static void SchoolSwitchCabinet(bool open)
        {
            SB(SM.Metal, 0f, 1f, 0f, 0.8f, 2f, 0.4f, FaceNoBottom);
            if (!open)
            {
                SB(SM.MetalDark, 0f, 1f, 0.202f, 0.7f, 1.9f, 0.004f, FaceSides);
                SB(SM.White, -0.17f, 1.6f, 0.206f, 0.16f, 0.16f, 0.004f, 16);
                SB(SM.White, 0.17f, 1.6f, 0.206f, 0.16f, 0.16f, 0.004f, 16);
                SB(SM.Red, -0.2f, 1.32f, 0.206f, 0.05f, 0.05f, 0.004f, 16);
                SB(SM.Green, 0f, 1.32f, 0.206f, 0.05f, 0.05f, 0.004f, 16);
                SB(SM.Yellow, 0.2f, 1.32f, 0.206f, 0.05f, 0.05f, 0.004f, 16);
                SB(SM.Black, 0.22f, 1f, 0.23f, 0.05f, 0.22f, 0.06f);
                SB(SM.Yellow, -0.1f, 0.6f, 0.206f, 0.22f, 0.2f, 0.004f, 16);
            }
            else
            {
                SB(SM.Black, 0f, 1f, 0.202f, 0.72f, 1.9f, 0.004f, 16);
                for (int i = 0; i < 18; i++)
                    if (i % 5 != 3) SB(SM.White, -0.26f + (i % 6) * 0.105f, 1.6f - (i / 6) * 0.3f, 0.215f, 0.05f, 0.14f, 0.03f);
                SCyl(SM.Red, new Vector3(-0.2f, 0.9f, 0.21f), new Vector3(-0.3f, 0.35f, 0.3f), 0.008f, 4);
                SCyl(SM.Yellow, new Vector3(0f, 0.9f, 0.21f), new Vector3(0.1f, 0.25f, 0.34f), 0.008f, 4);
                SCyl(SM.Blue, new Vector3(0.2f, 0.9f, 0.21f), new Vector3(0.05f, 0.5f, 0.28f), 0.008f, 4);
                SBR(SM.Metal, 0.52f, 1f, 0.56f, 0.76f, 1.94f, 0.015f, 0f, 72f, 0f);
            }
            SC(0f, 1f, 0f, 0.8f, 2f, 0.4f);
        }

        private static void SchoolWheelbarrow()
        {
            SBR(SM.Rust, 0f, 0.45f, 0f, 0.6f, 0.25f, 0.9f, -8f, 0f, 0f);
            SCyl(SM.Black, new Vector3(-0.04f, 0.18f, 0.6f), new Vector3(0.04f, 0.18f, 0.6f), 0.18f, 10);
            foreach (float x in new[] { -0.3f, 0.3f })
            {
                SCyl(SM.Metal, new Vector3(x * 0.4f, 0.2f, 0.6f), new Vector3(x, 0.55f, -1f), 0.015f, 5);
                SCyl(SM.Metal, new Vector3(x, 0f, -0.4f), new Vector3(x, 0.4f, -0.3f), 0.015f, 5);
            }
            SC(0f, 0.3f, 0f, 0.6f, 0.6f, 1.3f);
        }

        private static void SchoolBoilerRoom()
        {
            float l = _fr.L, w = _fr.Wd;
            FPut(SchoolBoiler, 7f, 2.5f, 90f, 0f, 0f);
            FPut(SchoolBoiler, 12.6f, 2.5f, 90f, 0f, 0f);
            // pipes: two mains under the ceiling along the north wall, drops to the boilers with valves, a run to the door wall
            Vector3 W(float u, float v, float h) { var p = _fr.P(u, v); return SP(p.x, p.y, h); }
            SchoolPipe(SM.Rust, W(1f, 0.5f, 3f), W(l - 1f, 0.5f, 3f), 0.1f);
            SchoolPipe(SM.Copper, W(1f, 0.8f, 2.75f), W(l - 1f, 0.8f, 2.75f), 0.07f);
            foreach (float u in new[] { 7f, 12.6f, 18.5f })
            {
                SchoolPipe(SM.Rust, W(u + 0.5f, 0.5f, 3f), W(u + 0.5f, 3.1f, 3f), 0.07f, false);
                SchoolPipe(SM.Copper, W(u - 0.5f, 0.8f, 2.75f), W(u - 0.5f, 0.8f, 0.3f), 0.05f, false);
                SchoolInline(() => SchoolValve(Vector3.zero, 0.14f), W(u - 0.5f, 0.95f, 1.3f), Quaternion.Euler(0f, _fr.Yaw + 270f, 0f));
            }
            SchoolPipe(SM.Rust, W(16f, 0.5f, 3f), W(16f, w - 0.3f, 3f), 0.09f);
            // the expansion tank on legs, a pump, the control cabinet, a small heap of coal with a wheelbarrow
            SchoolOnTop(18.5f, 1.3f, 0f, 0f, () =>
            {
                SCyl(SM.Metal, new Vector3(0f, 0.5f, 0f), new Vector3(0f, 2.6f, 0f), 0.55f, 12);
                for (int i = 0; i < 3; i++) SCyl(SM.MetalDark, Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.4f, 0f, 0f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0.4f, 0.6f, 0f), 0.03f, 5);
                SCol(new Vector3(0f, 1.3f, 0f), new Vector3(1f, 2.6f, 1f));
            });
            SchoolOnTop(16f, 5.4f, 0f, 30f, () =>
            {
                SCyl(SM.Green, new Vector3(-0.3f, 0.25f, 0f), new Vector3(0.3f, 0.25f, 0f), 0.2f, 10);
                SB(SM.MetalDark, 0.5f, 0.2f, 0f, 0.4f, 0.4f, 0.4f);
                SB(SM.FloorConcrete, 0.1f, 0.03f, 0f, 1.2f, 0.06f, 0.6f);
                SCol(new Vector3(0.1f, 0.22f, 0f), new Vector3(1.2f, 0.45f, 0.5f));
            });
            FPut("SwitchCabinet", () => SchoolSwitchCabinet(false), 17f, w - 0.42f, 270f, 0f, 1f);
            SchoolCoalHeap(9.6f, 5.6f, 0.9f, 1.1f, 0.5f);
            SchoolNudge(FPut(SchoolWheelbarrow, 3f, 6.3f, 200f, 0f, 1f), 0f, 20f);
            SchoolOnTop(5.2f, 0.45f, 0f, 0f, () => { SCyl(SM.Wood, new Vector3(0f, 0f, 0.1f), new Vector3(0.05f, 1.4f, -0.12f), 0.018f, 5); SBR(SM.Metal, 0f, 0.14f, 0.12f, 0.24f, 0.3f, 0.02f, 14f, 0f, 0f); });
        }

        /// <summary>A heap of coal at a frame point: a dark mound covered in lumps (radii along u and v, height).</summary>
        private static void SchoolCoalHeap(float u, float v, float ru, float rv, float h)
        {
            SchoolOnTop(u, v, 0f, 0f, () =>
            {
                SBall(SM.Coal, new Vector3(0f, -h * 0.25f, 0f), new Vector3(rv * 0.92f, h * 1.15f, ru * 0.92f), 10);
                for (int i = 0, n = Mathf.CeilToInt(ru * rv * 9f); i < n; i++)
                {
                    float a = Rn(0f, Mathf.PI * 2f), dist = Mathf.Sqrt(Rn(0f, 1f)), s = Rn(0.18f, 0.42f);
                    var p = new Vector3(Mathf.Cos(a) * dist * rv, Mathf.Max(0.06f, h * 0.9f * (1f - dist * dist)), Mathf.Sin(a) * dist * ru);
                    SBox(SM.Coal, p, new Vector3(s, s * 0.7f, s * 1.1f), Quaternion.Euler(Rn(0f, 90f), Rn(0f, 180f), Rn(0f, 90f)));
                }
                SCol(new Vector3(0f, h * 0.3f, 0f), new Vector3(rv * 1.4f, h * 0.6f, ru * 1.4f));
            });
        }

        private static void SchoolCoalStore()
        {
            float l = _fr.L, w = _fr.Wd;
            SchoolCoalHeap(4.5f, 3.4f, 3f, 2.6f, 1.5f);
            SchoolCoalHeap(9.3f, 2.4f, 2.1f, 1.9f, 1.1f);
            SchoolCoalHeap(6.5f, 6.2f, 1.6f, 1.3f, 0.7f);
            for (int i = 0; i < 40; i++)
            {
                float s = Rn(0.1f, 0.28f);
                var p = _fr.P(Rn(1f, l - 2.5f), Rn(0.8f, w - 1.2f));
                if (SchoolFree(p, 0.7f)) SBox(SM.Coal, SP(p.x, p.y, s * 0.4f), new Vector3(s, s * 0.8f, s * 1.2f), Quaternion.Euler(Rn(0f, 60f), Rn(0f, 180f), Rn(0f, 60f)));
            }
            // a board wall holding the heap back, the chute from the hatch in the outer wall
            SchoolOnTop(11.7f, 1.6f, 0f, 0f, () => { for (int i = 0; i < 5; i++) SSolid(SM.Planks, new Vector3(0f, 0.13f + i * 0.25f, 0f), new Vector3(2.8f, 0.23f, 0.05f)); });
            SchoolOnWall(4.5f, 0.2f, 2.5f, 90f, () =>
            {
                SB(SM.Rust, 0f, 0f, 0.02f, 1f, 0.8f, 0.04f);
                SBR(SM.Rust, 0f, -0.75f, 0.75f, 0.9f, 0.04f, 1.8f, 42f, 0f, 0f);
            }, 0f);
            FPut(SchoolWheelbarrow, l - 2f, 6.5f, 100f, 0f, 1.2f);
            SchoolOnTop(l - 0.5f, 7.6f, 0f, 0f, () => { SCyl(SM.Wood, new Vector3(0f, 0f, 0f), new Vector3(0.12f, 1.4f, 0.1f), 0.018f, 5); SBR(SM.Metal, 0f, 0.14f, 0.02f, 0.24f, 0.3f, 0.02f, 10f, 0f, 0f); });
        }

        private static void SchoolSwitchRoom()
        {
            float w = _fr.Wd;
            for (int i = 0; i < 9; i++)
            {
                bool open = i == 3 || i == 7;
                FPut(open ? "SwitchCabinetOpen" : "SwitchCabinet", () => SchoolSwitchCabinet(open), 0.42f, 1.5f + i * 0.84f, 180f, 0f, 0f);
            }
            SchoolOnTop(1.2f, w * 0.5f, 0f, 0f, () => SB(SM.Black, 0f, 0.008f, 0f, 7.6f, 0.016f, 0.9f, FaceNoBottom));
            // the transformer behind wire mesh
            SchoolOnTop(5.6f, 7.2f, 0f, 0f, () =>
            {
                SSolid(SM.Metal, new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 1.6f, 1f));
                for (int i = 0; i < 7; i++) SB(SM.MetalDark, -0.6f + i * 0.2f, 0.8f, 0.56f, 0.03f, 1.3f, 0.12f);
                for (int i = 0; i < 3; i++) SCyl(SM.White, new Vector3(-0.4f + i * 0.4f, 1.6f, 0f), new Vector3(-0.4f + i * 0.4f, 1.9f, 0f), 0.06f, 8);
                foreach (float z in new[] { -1.1f, 1.1f }) { SBox(SM.Mesh, new Vector3(0f, 1.05f, z), new Vector3(2.8f, 2.1f, 0.01f), null, 48); SCol(new Vector3(0f, 1.05f, z), new Vector3(2.8f, 2.1f, 0.06f)); }
                foreach (float x in new[] { -1.4f, 1.4f }) { SBox(SM.Mesh, new Vector3(x, 1.05f, 0f), new Vector3(0.01f, 2.1f, 2.2f), null, 3); SCol(new Vector3(x, 1.05f, 0f), new Vector3(0.06f, 2.1f, 2.2f)); }
                for (int i = 0; i < 4; i++) SB(SM.Metal, i % 2 == 0 ? -1.4f : 1.4f, 1.05f, i < 2 ? -1.1f : 1.1f, 0.05f, 2.1f, 0.05f);
                SB(SM.Yellow, 0f, 1.4f, -1.12f, 0.6f, 0.4f, 0.006f);
            });
            var sp = _fr.P(6.735f, 7.2f);
            var sign = Label3D("HighVoltage", _scProps, SP(sp.x, sp.y, 1.4f), Quaternion.Euler(0f, _fr.Yaw, 0f), "DANGER!\nHIGH VOLTAGE", new Color(0.05f, 0.05f, 0.05f, 1f), 0.02f, new Vector2(0.55f, 0.34f));
            sign.gameObject.isStatic = false;
            // cable trays under the ceiling
            Vector3 W(float u, float v, float h) { var p = _fr.P(u, v); return SP(p.x, p.y, h); }
            SBox(SM.MetalDark, W(0.9f, w * 0.5f, 3f), _fr.Yaw % 180f == 0f ? new Vector3(w - 0.6f, 0.05f, 0.4f) : new Vector3(0.4f, 0.05f, w - 0.6f));
            for (int i = 0; i < 4; i++) SchoolPipe(SM.Black, W(0.8f + i * 0.07f, 0.4f, 3.05f), W(0.8f + i * 0.07f, w - 0.4f, 3.05f), 0.015f, false);
            SchoolOnWall(5f, 0.2f, 1.4f, 90f, () =>
            {
                // the fuse box
                SB(SM.Metal, 0f, 0f, 0.06f, 0.6f, 0.8f, 0.12f);
                SB(SM.Black, 0f, 0f, 0.122f, 0.52f, 0.72f, 0.003f, 16);
                for (int i = 0; i < 8; i++) SB(i == 5 ? SM.Black : SM.White, -0.18f + (i % 4) * 0.12f, 0.15f - (i / 4) * 0.3f, 0.13f, 0.06f, 0.16f, 0.02f);
                SBR(SM.Metal, -0.48f, 0f, 0.3f, 0.6f, 0.8f, 0.012f, 0f, -65f, 0f);
            });
        }

        private static void SchoolShelter()
        {
            float l = _fr.L, w = _fr.Wd;
            for (float u = 2f; u < l - 6f; u += 2.25f) FPut("Bunk", () => SchoolBed(true), u, 0.66f, 0f, 0f, 1f);
            for (float u = 3f; u < l - 2f; u += 2.2f) FPut(SchoolBench, u, w - 0.45f, 270f, 0f, 1.2f);
            foreach (float u in new[] { 8f, 15.5f })
            {
                FTable(u, 4.7f, 90f, 2.4f, 0.9f, 0.75f, 1f);
                for (int i = 0; i < 4; i++)
                {
                    var chair = FPut(SchoolChair, u + (i % 2 == 0 ? -0.6f : 0.6f), 4.7f + (i < 2 ? -0.8f : 0.8f), i < 2 ? 90f : 270f, 0f, 0.8f);
                    if (i == 3) SchoolTopple(chair, 0.2f);
                }
            }
            // supplies: crates, water drums, shelves of tins; the hand-cranked ventilator with its filters
            for (int i = 0; i < 7; i++) SchoolCrate(_fr.P(0.75f + (i / 4) * 0.2f, 1.2f + (i % 4) * 0.85f), 0.7f, Rn(-6f, 6f), false, (i / 4) * 0.7f);
            for (int i = 0; i < 4; i++)
                SchoolOnTop(1f + (i % 2) * 0.7f, 6.4f + (i / 2) * 0.7f, 0f, 0f, () =>
                {
                    SCyl(SM.Blue, Vector3.zero, new Vector3(0f, 0.9f, 0f), 0.29f, 12);
                    SCol(new Vector3(0f, 0.45f, 0f), new Vector3(0.52f, 0.9f, 0.52f));
                });
            FRack(l - 0.47f, 6.6f, 0f, 1);
            FRack(l - 0.47f, 4.6f, 0f, 0);
            SchoolOnTop(l - 0.9f, 1.8f, 0f, 0f, () =>
            {
                SCyl(SM.Green, new Vector3(0f, 0f, 0f), new Vector3(0f, 1.1f, 0f), 0.3f, 10);
                SCyl(SM.Green, new Vector3(0.8f, 0f, 0f), new Vector3(0.8f, 1.1f, 0f), 0.3f, 10);
                SCyl(SM.Metal, new Vector3(0f, 1.1f, 0f), new Vector3(0f, 2.2f, 0f), 0.12f, 8, false);
                SCyl(SM.Metal, new Vector3(0f, 2.2f, 0f), new Vector3(0f, 2.2f, -0.8f), 0.12f, 8, false);
                SB(SM.MetalDark, 0.4f, 1.3f, 0.1f, 0.5f, 0.4f, 0.4f);
                SSub(() => SchoolValve(Vector3.zero, 0.2f), new Vector3(0.4f, 1.3f, 0.45f));
                SCol(new Vector3(0.4f, 0.6f, 0f), new Vector3(1.5f, 1.2f, 0.7f));
            });
            var tp = _fr.P(11f, 0.22f);
            var text = Label3D("ShelterText", _scProps, SP(tp.x, tp.y, 2.6f), Quaternion.Euler(0f, _fr.Yaw + 270f, 0f), "FALLOUT SHELTER - 60 PERSONS\nSTAY CALM", new Color(0.75f, 0.72f, 0.6f, 0.8f), 0.045f, new Vector2(5f, 0.8f));
            SchoolBack(text, SM.SignWhite, 5.4f, 1.15f, 0.02f, SM.MetalDark, true);
            text.gameObject.isStatic = false;
        }

        /// <summary>The service tunnel under the courtyard: three pipes along the north wall, cables on the other, puddles, one lamp alive.</summary>
        private static void SchoolTunnel(SchoolRoom r)
        {
            float x0 = r.R.xMin + 0.3f, x1 = r.R.xMax - 0.3f, yn = r.R.yMin + 0.2f, ys = r.R.yMax - 0.2f;
            SchoolPipe(SM.Rust, SP(x0, yn + 0.14f, 0.3f), SP(x1, yn + 0.14f, 0.3f), 0.1f);
            SchoolPipe(SM.Copper, SP(x0, yn + 0.12f, 0.65f), SP(x1, yn + 0.12f, 0.65f), 0.075f);
            SchoolPipe(SM.Metal, SP(x0, yn + 0.1f, 0.95f), SP(x1, yn + 0.1f, 0.95f), 0.05f);
            SchoolColP(x0, yn, x1, yn + 0.28f, SchoolPlan.FloorY(_scFloor), SchoolPlan.FloorY(_scFloor) + 1.1f);
            for (float x = x0 + 2f; x < x1; x += 4f) SchoolBoxP(SM.MetalDark, x - 0.03f, yn, x + 0.03f, yn + 0.26f, SchoolPlan.FloorY(_scFloor), SchoolPlan.FloorY(_scFloor) + 1.05f);
            foreach (float x in new[] { 36f, 52f, 68f }) SchoolInline(() => SchoolValve(Vector3.zero, 0.12f), SP(x, yn + 0.32f, 0.65f), Quaternion.Euler(0f, 180f, 0f));
            for (int i = 0; i < 3; i++) SchoolPipe(SM.Black, SP(x0, ys - 0.03f, 1.2f + i * 0.07f), SP(x1, ys - 0.03f, 1.2f + i * 0.07f), 0.014f, false);
            for (float x = x0 + 5f; x < x1; x += 7.5f)
            {
                bool on = Mathf.Abs(x - 52f) < 4f;
                SBox(on ? SM.LampWarm : SM.LampOff, SP(x, ys - 0.6f, 1.42f), new Vector3(0.22f, 0.12f, 0.12f));
                SBox(SM.MetalDark, SP(x, ys - 0.6f, 1.48f), new Vector3(0.3f, 0.04f, 0.2f));
                if (!on) continue;
                var lamp = PointLight("TunnelLamp", _scProps, SP(x, ys - 0.6f, 1.25f), new Color(1f, 0.75f, 0.45f), 1.3f, 8f);
                SchoolFlicker(lamp, null, false, true, 91);
            }
            for (int i = 0; i < 9; i++)
            {
                SchoolPuddle(new Vector2(Rn(x0 + 2f, x1 - 2f), ys - 0.9f), Rn(0.8f, 1.5f));
            }
            foreach (float x in new[] { 31f, 46f, 61f, 74f })
                SBox(SM.WallBrick, SP(x, ys - 0.3f, 0.06f), new Vector3(0.25f, 0.12f, 0.12f), Quaternion.Euler(0f, x * 37f, 0f));
        }
    }
}
