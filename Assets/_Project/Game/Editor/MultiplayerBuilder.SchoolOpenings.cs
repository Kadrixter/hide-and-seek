using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: what stands in the wall openings. Doors: a casing round the opening, the leaf (swung open, ajar or
    /// shut for good - then it blocks the way), a name plate over it on the outer side. Windows: frame, dirty glass
    /// (some broken, some boarded up), sills, a radiator below; a collider fills the opening - nobody climbs out.
    /// Leaves, casings, window frames and radiators are prototypes (one mesh each, placed many times).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static int _scFloor;                 // the storey being built
        private static Transform _scProps;           // parent of the placed prototypes and labels of that storey
        private static List<SchoolRoom> _scRooms;
        private static List<SchoolGap> _scGaps;

        /// <summary>World point from plan coordinates and the height above the current storey's floor.</summary>
        private static Vector3 SP(float px, float py, float h = 0f) => SchoolPlan.ToWorld(px, py, SchoolPlan.FloorY(_scFloor) + h);

        private static GameObject Put(string key, Action build, float px, float py, float yaw, float h = 0f) =>
            SchoolPlace(key, build, _scProps, SP(px, py, h), Quaternion.Euler(0f, yaw, 0f));

        private static GameObject Put(Action build, float px, float py, float yaw, float h = 0f) => Put(build.Method.Name, build, px, py, yaw, h);

        /// <summary>Short forms for prototype recipes: a box / a rotated box / a collider by centre and size.</summary>
        private static void SB(Material m, float x, float y, float z, float sx, float sy, float sz, int faces = FaceAll) =>
            SBox(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), null, faces);

        private static void SBR(Material m, float x, float y, float z, float sx, float sy, float sz, float rx, float ry, float rz) =>
            SBox(m, new Vector3(x, y, z), new Vector3(sx, sy, sz), Quaternion.Euler(rx, ry, rz));

        private static void SC(float x, float y, float z, float sx, float sy, float sz) => SCol(new Vector3(x, y, z), new Vector3(sx, sy, sz));

        private static float SchoolHash(float a, float b, int salt = 0) =>
            Hash01(Mathf.RoundToInt(a * 10f) * 7919 + Mathf.RoundToInt(b * 10f) * 104729 + _scFloor * 31 + salt * 977);

        /// <summary>Yaw that turns a prototype's +Z towards the inside of the room owning <paramref name="side"/>.</summary>
        private static float SchoolInYaw(char side) => side == 'N' ? 180f : side == 'S' ? 0f : side == 'W' ? 90f : 270f;

        private static Quaternion SchoolFacing(char side) =>
            side == 'N' ? Quaternion.Euler(0f, 180f, 0f) : side == 'S' ? Quaternion.identity : side == 'E' ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.Euler(0f, 90f, 0f);

        private static void SchoolOpenings(List<SchoolRoom> rooms)
        {
            foreach (var r in rooms)
            foreach (var g in r.Gaps)
            {
                if (g.Window) SchoolWindow(r, g);
                else SchoolDoor(rooms, r, g);
            }
        }

        private static void SchoolDoor(List<SchoolRoom> rooms, SchoolRoom r, SchoolGap g)
        {
            float t = SchoolPlan.Wall, w = g.Width, hgt = g.Top - g.Bottom;
            int inDir = g.Side == 'N' || g.Side == 'W' ? 1 : -1;
            float outs = g.C - inDir * 0.3f;
            var nb = g.Horizontal ? SchoolPlan.Neighbour(rooms, g.Mid, outs, r) : SchoolPlan.Neighbour(rooms, outs, g.Mid, r);
            bool ownWall = r.Kind == SchoolKind.Room || r.Kind == SchoolKind.Stair || nb == null;
            bool nbWall = SchoolDrawsWall(nb, SchoolOpposite(g.Side), g.C);
            float d0 = g.C - (nbWall ? inDir * t : 0f), d1 = g.C + (ownWall ? inDir * t : 0f), dm = (d0 + d1) * 0.5f, depth = Mathf.Abs(d1 - d0);
            float yaw = g.Horizontal ? 0f : 90f;
            Vector2 At(float along, float across) => g.Horizontal ? new Vector2(along, across) : new Vector2(across, along);

            var mid = At(g.Mid, dm);
            Put(SKey($"Casing_{w:0.00}_{hgt:0.00}_{depth:0.0}"), () =>
            {
                SB(SM.Frame, -w * 0.5f - 0.03f, hgt * 0.5f, 0f, 0.08f, hgt, depth + 0.05f);
                SB(SM.Frame, w * 0.5f + 0.03f, hgt * 0.5f, 0f, 0.08f, hgt, depth + 0.05f);
                SB(SM.Frame, 0f, hgt + 0.03f, 0f, w + 0.14f, 0.08f, depth + 0.05f);
            }, mid.x, mid.y, yaw, g.Bottom);
            bool hatch = g.Bottom > 0.05f && g.Bottom < 3f;
            if (hatch) // a serving hatch: a counter board on the sill
                SchoolInline(() => SSolid(SM.Wood, new Vector3(0f, -0.02f, 0f), new Vector3(w + 0.1f, 0.05f, depth + 0.4f)), SP(mid.x, mid.y, g.Bottom), Quaternion.Euler(0f, yaw, 0f));

            bool exit = g.Sign != null && (g.Sign.StartsWith("EXIT") || g.Sign.StartsWith("EMERGENCY"));
            if (g.Leaf != SchoolLeaf.None)
            {
                bool two = w > 1.6f, steel = r.Use == SchoolUse.Shelter;
                float lw = two ? w * 0.5f - 0.012f : w - 0.024f, lh = hgt - 0.012f, hc = ownWall ? g.C + inDir * t * 0.5f : g.C - inDir * t * 0.5f;
                float rnd = SchoolHash(g.Mid, g.C, 1);
                float ang = g.Leaf == SchoolLeaf.Locked ? 0f : g.Leaf == SchoolLeaf.Open ? 96f + rnd * 22f : 56f + rnd * 12f;
                var mat = steel ? SM.DoorSteel : exit || r.Floor < 0 || r.Use == SchoolUse.Wc || r.Use == SchoolUse.Kitchen ? SM.DoorGrey : SM.DoorWood;
                string key = SKey($"Leaf_{lw:0.00}_{lh:0.00}_{mat.name}{(exit ? "_Exit" : "")}");
                void Leaf()
                {
                    float th = steel ? 0.12f : 0.045f;
                    SB(mat, lw * 0.5f, lh * 0.5f, 0f, lw, lh, th);
                    SC(lw * 0.5f, lh * 0.5f, 0f, lw, lh, Mathf.Max(th, 0.08f));
                    if (steel)
                    {
                        // a blast door: riveted bands, a locking wheel, two big hinges
                        SB(SM.Rust, lw * 0.5f, lh * 0.25f, 0f, lw + 0.02f, 0.1f, th + 0.02f);
                        SB(SM.Rust, lw * 0.5f, lh * 0.75f, 0f, lw + 0.02f, 0.1f, th + 0.02f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            SCyl(SM.MetalDark, new Vector3(lw * 0.55f, lh * 0.5f, s * (th * 0.5f)), new Vector3(lw * 0.55f, lh * 0.5f, s * (th * 0.5f + 0.1f)), 0.03f, 6);
                            for (int k = 0; k < 8; k++)
                            {
                                float a0 = k * Mathf.PI / 4f, a1 = (k + 1) * Mathf.PI / 4f;
                                SCyl(SM.MetalDark, new Vector3(lw * 0.55f + Mathf.Cos(a0) * 0.2f, lh * 0.5f + Mathf.Sin(a0) * 0.2f, s * (th * 0.5f + 0.09f)),
                                    new Vector3(lw * 0.55f + Mathf.Cos(a1) * 0.2f, lh * 0.5f + Mathf.Sin(a1) * 0.2f, s * (th * 0.5f + 0.09f)), 0.018f, 5, false);
                            }
                        }
                        return;
                    }
                    SB(SM.WoodDark, lw * 0.5f, lh * 0.72f, 0f, lw - 0.28f, lh * 0.38f, 0.055f, FaceSides);
                    SB(SM.WoodDark, lw * 0.5f, lh * 0.27f, 0f, lw - 0.28f, lh * 0.34f, 0.055f, FaceSides);
                    SB(SM.Metal, lw - 0.09f, 1.03f, 0f, 0.13f, 0.03f, 0.14f);
                    if (exit) SB(SM.Metal, lw * 0.5f, 1.0f, -0.05f, lw - 0.1f, 0.05f, 0.05f); // push bar
                }
                float yawA, yawB;
                if (g.Horizontal) { yawA = inDir > 0 ? ang : -ang; yawB = inDir > 0 ? 180f - ang : 180f + ang; }
                else { yawA = inDir > 0 ? 90f - ang : 90f + ang; yawB = inDir > 0 ? 270f + ang : 270f - ang; }
                var ha = At(g.From + 0.012f, hc);
                Put(key, Leaf, ha.x, ha.y, yawA, g.Bottom + 0.006f);
                if (two)
                {
                    // the second leaf of a double door stays shut unless the door stands wide open
                    var hb = At(g.To - 0.012f, hc);
                    float yb = g.Leaf == SchoolLeaf.Open ? yawB : g.Horizontal ? 180f : 270f;
                    Put(key, Leaf, hb.x, hb.y, yb, g.Bottom + 0.006f);
                }
                if (g.Leaf == SchoolLeaf.Locked && exit) SchoolChain(At(g.Mid, hc + inDir * 0.09f), yaw, g.Bottom + 1.0f);
            }

            if (g.Sign == null) return;
            // name plate: outside the owning room; inside when the room is a corridor (the door leads out of it) and for the exits (lit green)
            bool within = exit || r.Kind == SchoolKind.Open;
            char face = within ? SchoolOpposite(g.Side) : g.Side;
            float plane = within ? d1 + inDir * 0.012f : d0 - inDir * 0.012f, ph = g.Bottom + hgt + 0.24f;
            float pw = Mathf.Clamp(g.Sign.Length * 0.085f + 0.25f, 0.6f, 2.4f);
            var pp = At(g.Mid, plane);
            SBox(exit ? SM.ExitSign : SM.Plate, SP(pp.x, pp.y, ph), g.Horizontal ? new Vector3(pw, 0.2f, 0.02f) : new Vector3(0.02f, 0.2f, pw));
            var tp = At(g.Mid, plane + (within ? inDir : -inDir) * 0.014f);
            var label = Label3D("Plate_" + g.Sign, _scProps, SP(tp.x, tp.y, ph), SchoolFacing(face), g.Sign, new Color(0.9f, 0.88f, 0.8f, 1f), 0.022f, new Vector2(pw - 0.1f, 0.15f));
            label.gameObject.isStatic = false;
        }

        /// <summary>A chain with a padlock across a door that stays shut (the exits).</summary>
        private static void SchoolChain(Vector2 at, float yaw, float h)
        {
            SchoolInline(() =>
            {
                SBR(SM.MetalDark, 0f, 0f, 0f, 0.9f, 0.035f, 0.035f, 0f, 0f, 22f);
                SBR(SM.MetalDark, 0f, 0f, 0f, 0.9f, 0.035f, 0.035f, 0f, 0f, -22f);
                SB(SM.Yellow, 0f, -0.07f, 0f, 0.09f, 0.11f, 0.05f);
            }, SP(at.x, at.y, h), Quaternion.Euler(0f, yaw, 0f));
        }

        private static void SchoolWindow(SchoolRoom r, SchoolGap g)
        {
            float t = SchoolPlan.Wall, w = g.Width, hh = g.Top - g.Bottom;
            int inDir = g.Side == 'N' || g.Side == 'W' ? 1 : -1;
            float yaw = SchoolInYaw(g.Side), plane = g.C + inDir * t * 0.5f, rnd = SchoolHash(g.Mid, g.C, 2);
            Vector2 At(float along, float across) => g.Horizontal ? new Vector2(along, across) : new Vector2(across, along);
            bool big = hh > 2.4f;
            // 0 = glazed, 1 = broken (no glass), 2 = boards across, 3 = boarded up
            float boarded = _scFloor == 0 ? 0.3f : 0.12f;
            int variant = big ? (rnd < 0.25f ? 1 : 0) : rnd < boarded * 0.5f ? 3 : rnd < boarded ? 2 : rnd < boarded + 0.16f ? 1 : 0;
            var c = At(g.Mid, plane);
            Put(SKey($"Window_{w:0.0}_{hh:0.0}_{variant}"), () =>
            {
                SB(SM.Frame, 0f, 0.03f, 0f, w, 0.06f, 0.07f);
                SB(SM.Frame, 0f, hh - 0.03f, 0f, w, 0.06f, 0.07f);
                SB(SM.Frame, -w * 0.5f + 0.03f, hh * 0.5f, 0f, 0.06f, hh, 0.07f);
                SB(SM.Frame, w * 0.5f - 0.03f, hh * 0.5f, 0f, 0.06f, hh, 0.07f);
                int bars = big ? 3 : 1;
                for (int i = 1; i <= bars; i++) SB(SM.Frame, -w * 0.5f + w * i / (bars + 1), hh * 0.5f, 0f, 0.05f, hh, 0.06f, FaceSides);
                SB(SM.Frame, 0f, hh * (big ? 0.5f : 0.68f), 0f, w, 0.05f, 0.06f);
                SB(SM.Sill, 0f, -0.02f, 0.19f, w + 0.1f, 0.04f, 0.2f);
                SB(SM.Sill, 0f, -0.02f, -0.13f, w + 0.06f, 0.03f, 0.08f);
                if (variant == 2)
                {
                    SBR(SM.Planks, 0f, hh * 0.3f, 0.07f, w + 0.25f, 0.17f, 0.025f, 0f, 0f, 5f);
                    SBR(SM.Planks, 0.03f, hh * 0.62f, 0.07f, w + 0.25f, 0.15f, 0.025f, 0f, 0f, -7f);
                }
                else if (variant == 3)
                    for (int i = 0; i < 6; i++)
                        SBR(SM.Planks, -w * 0.5f + (i + 0.5f) * w / 6f, hh * 0.5f + (i % 2) * 0.04f, 0.07f, w / 6f - 0.02f, hh + 0.2f, 0.025f, 0f, 0f, (i % 3 - 1) * 1.5f);
                SC(0f, hh * 0.5f, 0f, w, hh, 0.14f);
            }, c.x, c.y, yaw, g.Bottom);

            var rot = Quaternion.Euler(0f, yaw, 0f);
            if (variant != 1)
                SchoolInline(() => SBox(SM.GlassDirty, new Vector3(0f, hh * 0.5f, 0f), new Vector3(w - 0.1f, hh - 0.1f, 0.012f), null, 48), SP(c.x, c.y, g.Bottom), rot);
            else if (rnd > 0.1f) // jagged leftovers in the lower panes
                SchoolInline(() => SBox(SM.GlassDirty, new Vector3(-w * 0.22f, hh * 0.2f, 0f), new Vector3(w * 0.4f, hh * 0.36f, 0.012f), Quaternion.Euler(0f, 0f, 9f), 48), SP(c.x, c.y, g.Bottom), rot);
            if (!big && variant == 1) // glass on the floor under a broken window
                for (int i = 0; i < 4; i++)
                {
                    var sp = At(g.Mid + (SchoolHash(g.Mid, i, 7) - 0.5f) * w, g.C + inDir * (t + 0.15f + SchoolHash(g.Mid, i, 8) * 0.7f));
                    float s = 0.1f + SchoolHash(g.Mid, i, 9) * 0.22f;
                    SCard(SM.GlassDirty, SP(sp.x, sp.y, 0.006f), Quaternion.Euler(0f, i * 50f, 0f) * Vector3.forward * s, Quaternion.Euler(0f, i * 50f, 0f) * Vector3.right * s * 0.7f, false);
                }
            if (!big && _scFloor >= 0 && r.Kind == SchoolKind.Room && r.Use != SchoolUse.Wc && r.Use != SchoolUse.Kitchen && r.Use != SchoolUse.Canteen && SchoolHash(g.Mid, g.C, 4) < 0.45f)
            {
                // what is left of a curtain, pushed to one side
                float side = SchoolHash(g.Mid, g.C, 5) < 0.5f ? -1f : 1f, cw = 0.35f + SchoolHash(g.Mid, g.C, 6) * 0.4f;
                var cloth = SchoolHash(g.Mid, g.C, 6) < 0.5f ? SM.Paper : SM.Seat;
                SchoolInline(() =>
                {
                    SBox(cloth, new Vector3(side * (w * 0.5f + 0.05f - cw * 0.5f), hh * 0.5f - 0.03f, 0.31f), new Vector3(cw, hh + 0.26f, 0.02f), Quaternion.Euler(0f, 0f, side * 1.5f), 48);
                    SCyl(SM.MetalDark, new Vector3(-w * 0.5f - 0.15f, hh + 0.12f, 0.31f), new Vector3(w * 0.5f + 0.15f, hh + 0.12f, 0.31f), 0.012f, 5, false);
                }, SP(c.x, c.y, g.Bottom), rot);
            }
            if (big) // the gym: a wire guard in front of the panes
                SchoolInline(() => SBox(SM.Mesh, new Vector3(0f, hh * 0.5f, 0.09f), new Vector3(w, hh, 0.01f), null, 48), SP(c.x, c.y, g.Bottom), rot);
            else if (g.Bottom < 1.3f && r.Use != SchoolUse.Stairs && SchoolHash(g.Mid, g.C, 3) < 0.8f)
            {
                var rp = At(g.Mid, g.C + inDir * (t + 0.02f));
                Put(SchoolRadiator, rp.x, rp.y, yaw);
            }
        }

        /// <summary>A cast-iron radiator: ribs on two feet, the pipes going into the floor. +Z = into the room.</summary>
        private static void SchoolRadiator()
        {
            for (int i = 0; i < 11; i++) SB(SM.White, -0.45f + i * 0.09f, 0.42f, 0.09f, 0.06f, 0.6f, 0.13f);
            SB(SM.White, 0f, 0.68f, 0.09f, 1f, 0.05f, 0.06f);
            SB(SM.White, 0f, 0.16f, 0.09f, 1f, 0.05f, 0.06f);
            SCyl(SM.Rust, new Vector3(0.56f, 0f, 0.09f), new Vector3(0.56f, 0.68f, 0.09f), 0.018f, 6);
            SCyl(SM.Rust, new Vector3(-0.56f, 0f, 0.09f), new Vector3(-0.56f, 0.16f, 0.09f), 0.018f, 6);
            SC(0f, 0.37f, 0.09f, 1.05f, 0.74f, 0.16f);
        }
    }
}
