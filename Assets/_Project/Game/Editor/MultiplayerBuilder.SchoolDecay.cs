using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: neglect, spread over every room by its size - damp stains on floors and walls, patches where the
    /// plaster has come off down to the brick with the rubble below, scattered papers, bottles and boxes, wires
    /// hanging from the ceiling; in the corridors also lost schoolbags, a toppled chair, writing on the walls.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static readonly string[] SchoolGraffiti = { "TU BYŁEM", "NIE WCHODZIĆ", "KTO SZUKA, TEN ZNAJDZIE", "CISZA", "WRACAJ", "ONI JUŻ WIEDZĄ", "KONIEC LEKCJI", "ZA TOBĄ" };

        /// <summary>A damp patch lying on the floor.</summary>
        private static void SchoolPuddle(Vector2 p, float s) => SCard(SM.Stain, SP(p.x - s * 0.5f, p.y, 0.004f), Vector3.forward * s, Vector3.right * s, false);

        private static void SchoolDecay(SchoolRoom r)
        {
            var q = r.R;
            float area = q.width * q.height, ceil = SchoolCeilY(r) - SchoolPlan.FloorY(_scFloor);
            bool paperwork = r.Use == SchoolUse.Class || r.Use == SchoolUse.Office || r.Use == SchoolUse.Corridor || r.Use == SchoolUse.Archive || r.Use == SchoolUse.Library ||
                             r.Use == SchoolUse.Staff || r.Use == SchoolUse.Head || r.Use == SchoolUse.Reading || r.Use == SchoolUse.Hall;
            Vector2 Any(float margin) => new(Rn(q.xMin + margin, q.xMax - margin), Rn(q.yMin + margin, q.yMax - margin));

            for (int i = 0, n = Mathf.Min(26, Mathf.CeilToInt(area / 24f)); i < n; i++) SchoolPuddle(Any(1.4f), Rn(0.8f, 2.4f));
            for (int i = 0, n = Mathf.Min(60, Mathf.CeilToInt(area / (paperwork ? 6f : 22f))); i < n; i++)
            {
                var p = Any(0.5f);
                SBox(SM.Paper, SP(p.x, p.y, 0.003f), new Vector3(0.21f, 0.002f, 0.3f), Quaternion.Euler(0f, Rn(0f, 180f), 0f), FaceTop);
            }
            for (int i = 0, n = Mathf.Min(8, Mathf.CeilToInt(area / 45f)); i < n; i++)
            {
                var p = Any(0.6f);
                float k = Rn(0f, 1f), yaw = Rn(0f, 180f);
                SchoolInline(() =>
                {
                    if (k < 0.4f) SCyl(k < 0.2f ? SM.Green : SM.Bone, new Vector3(-0.11f, 0.035f, 0f), new Vector3(0.11f, 0.035f, 0f), 0.035f, 6);
                    else if (k < 0.6f) SCyl(SM.Steel, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.11f, 0f), 0.033f, 6);
                    else if (k < 0.8f) SBox(SM.Cardboard, new Vector3(0f, 0.09f, 0f), new Vector3(0.32f, 0.18f, 0.24f));
                    else SBox(SM.WallBrick, new Vector3(0f, 0.035f, 0f), new Vector3(0.25f, 0.065f, 0.12f));
                }, SP(p.x, p.y), Quaternion.Euler(0f, yaw, 0f));
            }
            // wires hanging out of the ceiling, and what came down with them
            for (int i = 0, n = Mathf.CeilToInt(area / 70f); i < n; i++)
            {
                var p = Any(1f);
                float len = Rn(0.3f, 1.2f);
                SCyl(SM.Black, SP(p.x, p.y, ceil), SP(p.x + Rn(-0.15f, 0.15f), p.y + Rn(-0.15f, 0.15f), ceil - len), 0.008f, 4, false);
                if (!Chance(0.4f) || !SchoolFree(p, 0.8f)) continue;
                for (int k = 0; k < 5; k++)
                    SBox(SM.Ceiling, SP(p.x + Rn(-0.5f, 0.5f), p.y + Rn(-0.5f, 0.5f), 0.02f), new Vector3(Rn(0.12f, 0.4f), 0.035f, Rn(0.12f, 0.3f)), Quaternion.Euler(0f, Rn(0f, 180f), 0f), FaceNoBottom);
            }
            // the walls: stains, patches of bare brick with rubble at their foot
            float perimeter = 2f * (q.width + q.height);
            int graffiti = r.Use == SchoolUse.Corridor && r.Floor >= 0 ? 2 : r.Use == SchoolUse.Shelter || r.Use == SchoolUse.Gym ? 1 : 0;
            for (int i = 0, n = Mathf.Min(40, Mathf.CeilToInt(perimeter / 6f)); i < n; i++)
            {
                char side = "NSWE"[_rnd.Next(4)];
                bool h = side == 'N' || side == 'S';
                float along = h ? Rn(q.xMin + 0.8f, q.xMax - 0.8f) : Rn(q.yMin + 0.8f, q.yMax - 0.8f), face = SchoolWallFace(r, side, along);
                if (float.IsNaN(face)) continue;
                float into = side == 'N' || side == 'W' ? 1f : -1f;
                Vector2 At(float a, float off) => h ? new Vector2(a, face + into * off) : new Vector2(face + into * off, a);
                var at = At(along, 0.012f);
                if (!SchoolFree(at, 1.1f) || SchoolByWindow(at, 1.1f)) continue;
                var right = h ? Vector3.right : Vector3.forward;
                float kind = Rn(0f, 1f);
                if (graffiti > 0 && kind < 0.5f && !SchoolByWindow(at, 2.4f) && SchoolFree(at, 2.4f))
                {
                    graffiti--;
                    var tp = At(along, 0.014f);
                    var text = Label3D("Graffiti", _scProps, SP(tp.x, tp.y, Rn(1.3f, 1.9f)), SchoolFacing(SchoolOpposite(side)) * Quaternion.Euler(0f, 0f, Rn(-7f, 7f)),
                        SchoolGraffiti[_rnd.Next(SchoolGraffiti.Length)], Chance(0.5f) ? new Color(0.35f, 0.05f, 0.04f, 0.85f) : new Color(0.06f, 0.06f, 0.07f, 0.85f), 0.07f, new Vector2(3f, 0.5f), FontStyle.Normal);
                    text.gameObject.isStatic = false;
                }
                else if (kind < 0.6f)
                {
                    float s = Rn(0.8f, 1.9f);
                    SCard(SM.Stain, SP(at.x, at.y, Rn(0.1f, Mathf.Max(0.2f, ceil - s * 1.4f - 0.1f))), right * s, Vector3.up * s * 1.4f);
                }
                else if (r.Floor >= 0 && r.Use != SchoolUse.Wc && r.Use != SchoolUse.Kitchen && r.Use != SchoolUse.Attic)
                {
                    // plaster gone: two overlapping slabs of brick showing, chunks on the floor
                    float w0 = Rn(0.5f, 1.3f), h0 = Rn(0.5f, 1.2f), base0 = Rn(0.3f, Mathf.Max(0.4f, ceil - 1.6f));
                    var p0 = At(along, 0.004f);
                    var p1 = At(along + w0 * 0.35f, 0.005f);
                    int show = h ? (into > 0f ? 32 : 16) : (into > 0f ? 1 : 2); // only the face towards the room
                    SBox(SM.WallBrick, SP(p0.x, p0.y, base0 + h0 * 0.5f), h ? new Vector3(w0, h0, 0.01f) : new Vector3(0.01f, h0, w0), null, show);
                    SBox(SM.WallBrick, SP(p1.x, p1.y, base0 + h0 * 0.8f), h ? new Vector3(w0 * 0.7f, h0 * 0.8f, 0.012f) : new Vector3(0.012f, h0 * 0.8f, w0 * 0.7f), null, show);
                    for (int k = 0; k < 3; k++)
                    {
                        var c = At(along + Rn(-0.5f, 0.5f), Rn(0.1f, 0.45f));
                        SBox(SM.Ceiling, SP(c.x, c.y, 0.025f), new Vector3(Rn(0.08f, 0.25f), 0.045f, Rn(0.08f, 0.2f)), Quaternion.Euler(0f, Rn(0f, 180f), 0f), FaceNoBottom);
                    }
                }
            }
            if (r.Use != SchoolUse.Corridor) return;
            // lost schoolbags and a chair lying in the way
            for (int i = 0, n = Mathf.CeilToInt(area / 140f); i < n; i++)
            {
                var p = Any(1.2f);
                var m = i % 3 == 0 ? SM.Red : i % 3 == 1 ? SM.Blue : SM.Green;
                float yaw = Rn(0f, 360f);
                SchoolInline(() =>
                {
                    SBox(m, new Vector3(0f, 0.1f, 0f), new Vector3(0.32f, 0.2f, 0.42f));
                    SBox(SM.MetalDark, new Vector3(0f, 0.12f, 0.22f), new Vector3(0.24f, 0.14f, 0.05f));
                    SBox(SM.MetalDark, new Vector3(0.1f, 0.21f, -0.05f), new Vector3(0.04f, 0.015f, 0.4f), Quaternion.Euler(0f, 12f, 0f));
                }, SP(p.x, p.y), Quaternion.Euler(0f, yaw, 0f));
                var c = Any(1.5f);
                if (r.Floor >= 0 && SchoolFree(c, 1.2f)) SchoolTopple(Put(SchoolChair, c.x, c.y, Rn(0f, 360f)), 0.2f, i % 2 == 0);
            }
        }
    }
}
