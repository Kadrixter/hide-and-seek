using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: sprayed graffiti (tiles of <see cref="SchoolGraffitiAtlas"/>) and old blood (<see cref="SchoolBloodAtlas"/>)
    /// as decals - flat quads a centimetre off the wall / floor, written into the merged meshes like every other card.
    /// Lots of graffiti in corridors, stairwells, toilets, the gym, the basement and on the outside walls, a few in the
    /// rooms; blood here and there: a hand print or runs on a wall, a splatter or a drag mark on the floor.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        /// <summary>A flat quad centred on <paramref name="c"/>, facing <paramref name="normal"/>, its width along <paramref name="right"/>; UVs = <paramref name="uv"/>.</summary>
        private static void SDecal(Material m, Vector3 c, Vector3 normal, Vector3 right, float w, float h, Rect uv)
        {
            bool proto = _sCapture != null;
            Vector3 X(Vector3 p) => proto ? p : _sXf.MultiplyPoint3x4(p);
            right = right.normalized;
            // Seen from the normal side: u runs along right, v along up (Unity is left-handed: right x up = into the wall).
            Vector3 up = Vector3.Cross(right, normal.normalized).normalized;
            Vector3 a = X(c - right * w * 0.5f - up * h * 0.5f), b = X(c + right * w * 0.5f - up * h * 0.5f);
            Vector3 d = X(c + right * w * 0.5f + up * h * 0.5f), e = X(c - right * w * 0.5f + up * h * 0.5f);
            var n = normal.normalized;
            var buf = SBuf(m, (a + d) * 0.5f);
            int i = buf.V.Count;
            buf.V.Add(a); buf.V.Add(b); buf.V.Add(d); buf.V.Add(e);
            for (int k = 0; k < 4; k++) buf.N.Add(n);
            buf.U.Add(new Vector2(uv.xMin, uv.yMin)); buf.U.Add(new Vector2(uv.xMax, uv.yMin)); buf.U.Add(new Vector2(uv.xMax, uv.yMax)); buf.U.Add(new Vector2(uv.xMin, uv.yMax));
            buf.T.Add(i); buf.T.Add(i + 2); buf.T.Add(i + 1); buf.T.Add(i); buf.T.Add(i + 3); buf.T.Add(i + 2);
        }

        /// <summary>How many graffiti a room gets (by use and size).</summary>
        private static int SchoolGraffitiCount(SchoolRoom r, float perimeter)
        {
            switch (r.Use)
            {
                case SchoolUse.Corridor: case SchoolUse.BackCorridor: case SchoolUse.Hall: return Mathf.Clamp(Mathf.RoundToInt(perimeter / 9f), 3, 16);
                case SchoolUse.Wc: case SchoolUse.Lockers: case SchoolUse.Shelter: return Mathf.Clamp(Mathf.RoundToInt(perimeter / 8f), 2, 7);
                case SchoolUse.Gym: case SchoolUse.Canteen: return 6;
                case SchoolUse.Class: return Chance(0.6f) ? 1 + _rnd.Next(2) : 0;
                default: return r.Floor < 0 ? Mathf.Clamp(Mathf.RoundToInt(perimeter / 14f), 1, 5) : Chance(0.35f) ? 1 : 0;
            }
        }

        /// <summary>A random free spot on a wall of the room: plan point on the face, the side and the world normal into the room.</summary>
        private static bool SchoolWallSpot(SchoolRoom r, float clear, out Vector2 at, out char side, out Vector3 normal, out Vector3 along)
        {
            var q = r.R;
            at = default; normal = default; along = default;
            side = "NSWE"[_rnd.Next(4)];
            bool h = side == 'N' || side == 'S';
            float span = h ? q.width : q.height;
            if (span < clear * 2f + 0.4f) return false;
            float a = h ? Rn(q.xMin + clear, q.xMax - clear) : Rn(q.yMin + clear, q.yMax - clear), face = SchoolWallFace(r, side, a);
            if (float.IsNaN(face)) return false;
            float into = side == 'N' || side == 'W' ? 1f : -1f;
            at = h ? new Vector2(a, face + into * 0.016f) : new Vector2(face + into * 0.016f, a);
            if (!SchoolFree(at, clear) || SchoolByWindow(at, clear)) return false;
            Vector2 inPlan = h ? new Vector2(0f, into) : new Vector2(into, 0f);
            normal = (SP(at.x + inPlan.x, at.y + inPlan.y) - SP(at.x, at.y)).normalized;
            along = Vector3.Cross(normal, Vector3.up).normalized; // reads left to right seen from the room
            return true;
        }

        private static void SchoolGraffitiAndBlood(SchoolRoom r)
        {
            if (r.Use == SchoolUse.Tunnel) return;
            var q = r.R;
            float perimeter = 2f * (q.width + q.height), ceil = SchoolCeilY(r) - SchoolPlan.FloorY(_scFloor);
            int want = SchoolGraffitiCount(r, perimeter);
            for (int tries = 0; want > 0 && tries < want * 14; tries++)
            {
                int tile = _rnd.Next(GraffitiTiles);
                bool symbol = tile >= GraffitiTiles - GraffitiSymbols;
                float w = symbol ? Rn(0.9f, 1.5f) : Rn(1.3f, 2.8f), hgt = w * 0.5f;
                if (!SchoolWallSpot(r, w * 0.5f + 0.2f, out var at, out _, out var n, out var along)) continue;
                float y = Mathf.Min(Rn(0.55f, 1.55f) + hgt * 0.5f, ceil - hgt * 0.5f - 0.15f);
                SDecal(SM.Graffiti, SP(at.x, at.y, y), n, Quaternion.AngleAxis(Rn(-6f, 6f), n) * along, w, hgt, GraffitiUv(tile));
                want--;
                _scGraffitiCount++;
            }
            if (r.Floor == 0 && r.Kind != SchoolKind.Roof) SchoolFacadeGraffiti(r);
            // Blood: here and there (about one room in four, more in the basement and the toilets).
            float chance = r.Floor < 0 || r.Use == SchoolUse.Wc || r.Use == SchoolUse.Nurse ? 0.55f : r.Use == SchoolUse.Corridor ? 0.45f : 0.22f;
            if (!Chance(chance)) return;
            int marks = 1 + _rnd.Next(r.Use == SchoolUse.Corridor ? 3 : 2);
            for (int i = 0, tries = 0; i < marks && tries < 12; tries++)
            {
                if (Chance(0.45f) || r.Kind == SchoolKind.Stair)
                {
                    // on a wall: a hand print at hand height or runs from shoulder height
                    bool hand = Chance(0.5f);
                    float s = hand ? Rn(0.28f, 0.36f) : Rn(0.7f, 1.2f);
                    if (!SchoolWallSpot(r, s * 0.5f + 0.15f, out var at, out _, out var n, out var along)) continue;
                    float y = hand ? Rn(0.9f, 1.5f) : Rn(0.8f, 1.3f);
                    SDecal(SM.Blood, SP(at.x, at.y, y), n, Quaternion.AngleAxis(hand ? Rn(-25f, 25f) : 0f, n) * along, s, hand ? s * 1.1f : s * 1.3f, BloodUv(hand ? 2 : 3));
                    if (hand && Chance(0.5f)) // a second, smeared print next to it
                        SDecal(SM.Blood, SP(at.x, at.y, y - 0.12f) + along * 0.32f + n * 0.001f, n, Quaternion.AngleAxis(Rn(-40f, 10f), n) * along, s, s * 1.2f, BloodUv(2));
                }
                else
                {
                    var p = new Vector2(Rn(q.xMin + 0.8f, q.xMax - 0.8f), Rn(q.yMin + 0.8f, q.yMax - 0.8f));
                    if (!SchoolFree(p, 0.9f)) continue;
                    bool drag = Chance(0.35f);
                    float s = drag ? Rn(1.4f, 2.6f) : Rn(0.6f, 1.3f);
                    var dir = Quaternion.Euler(0f, Rn(0f, 360f), 0f) * Vector3.forward;
                    SDecal(SM.Blood, SP(p.x, p.y, 0.006f + i * 0.0015f), Vector3.up, dir, s, drag ? s * 0.45f : s, BloodUv(drag ? 1 : 0));
                }
                i++;
                _scBloodCount++;
            }
        }

        private static int _scGraffitiCount, _scBloodCount;

        /// <summary>Ground floor: tags on the outside of the walls where the room meets the yard / the street.</summary>
        private static void SchoolFacadeGraffiti(SchoolRoom r)
        {
            var q = r.R;
            for (int tries = 0, want = Chance(0.7f) ? 1 + _rnd.Next(2) : 0; want > 0 && tries < 16; tries++)
            {
                char side = "NSWE"[_rnd.Next(4)];
                bool h = side == 'N' || side == 'S';
                int tile = _rnd.Next(GraffitiTiles);
                float w = tile >= GraffitiTiles - GraffitiSymbols ? Rn(1.2f, 2f) : Rn(1.8f, 3.4f), hgt = w * 0.5f;
                float span = h ? q.width : q.height;
                if (span < w + 0.6f) continue;
                float a = h ? Rn(q.xMin + w * 0.5f + 0.3f, q.xMax - w * 0.5f - 0.3f) : Rn(q.yMin + w * 0.5f + 0.3f, q.yMax - w * 0.5f - 0.3f);
                float c = r.Coord(side), into = side == 'N' || side == 'W' ? 1f : -1f;
                Vector2 outside = h ? new Vector2(a, c - into * 0.4f) : new Vector2(c - into * 0.4f, a);
                if (SchoolPlan.Indoor(_scRooms, outside.x, outside.y, null)) continue;
                Vector2 at = h ? new Vector2(a, c - into * 0.014f) : new Vector2(c - into * 0.014f, a);
                if (SchoolByWindow(at, w * 0.5f + 0.25f) || !SchoolFree(at, w * 0.5f + 0.2f)) continue;
                var n = (SP(outside.x, outside.y) - SP(at.x, at.y)).normalized;
                var along = Vector3.Cross(n, Vector3.up).normalized;
                SDecal(SM.Graffiti, SP(at.x, at.y, Rn(0.35f, 0.9f) + hgt * 0.5f), n, Quaternion.AngleAxis(Rn(-5f, 5f), n) * along, w, hgt, GraffitiUv(tile));
                want--;
                _scGraffitiCount++;
            }
        }
    }
}
