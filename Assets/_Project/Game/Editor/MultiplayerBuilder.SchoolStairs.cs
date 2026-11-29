using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: the staircases (<see cref="SchoolPlan.Wells"/>). Per storey two flights with a half landing; the
    /// player walks on a smooth slope (a tilted box collider, about 24 degrees), the steps are only looks. A solid
    /// spine wall runs between the flights, a railing closes the open half of the well on the top storey.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const int SchoolSteps = 12;

        /// <summary>A tilted box whose top surface runs from <paramref name="a"/> to <paramref name="b"/>, with its collider.</summary>
        private static void SchoolSlope(Material m, Vector3 a, Vector3 b, float width, float thick)
        {
            var dir = b - a;
            var rot = Quaternion.LookRotation(dir.normalized, Vector3.up);
            var c = (a + b) * 0.5f - rot * Vector3.up * (thick * 0.5f);
            var size = new Vector3(width, thick, dir.magnitude);
            SBox(m, c, size, rot);
            SCol(c, size, rot);
        }

        private static void SchoolStairs()
        {
            _sGroup = "Stairs";
            float fh = SchoolPlan.FloorH;
            for (int wi = 0; wi < SchoolPlan.Wells.Length; wi++)
            {
                var w = SchoolPlan.Wells[wi];
                bool alongX = w.Dir == 'E' || w.Dir == 'W';
                float len = alongX ? w.R.width : w.R.height, wid = alongX ? w.R.height : w.R.width, half = wid * 0.5f;
                // Plan point at u (from the door end) and v (across the well).
                Vector2 P(float u, float v) => w.Dir switch
                {
                    'E' => new Vector2(w.R.xMin + u, w.R.yMin + v),
                    'W' => new Vector2(w.R.xMax - u, w.R.yMin + v),
                    'N' => new Vector2(w.R.xMin + v, w.R.yMax - u),
                    _ => new Vector2(w.R.xMin + v, w.R.yMin + u),
                };
                Vector3 At(float u, float v, float y) { var p = P(u, v); return SchoolPlan.ToWorld(p.x, p.y, y); }
                void Block(Material m, float ua, float va, float ub, float vb, float lo, float hi)
                {
                    Vector2 a = P(ua, va), b = P(ub, vb);
                    SchoolBoxP(m, a.x, a.y, b.x, b.y, lo, hi, FaceAll, true);
                }
                const float spine = 0.14f;
                float u0 = w.Strip, run = Mathf.Min(0.36f, (len - u0 - 1.6f) / SchoolSteps), u1 = u0 + run * SchoolSteps;
                float rise = fh * 0.5f / SchoolSteps, fw = half - spine * 0.5f - 0.03f, va = fw * 0.5f + 0.015f, vb = wid - va;

                for (int f = w.Bottom; f < w.Top; f++)
                {
                    float y = SchoolPlan.FloorY(f), mid = y + fh * 0.5f, top = y + fh;
                    // The slope starts half a step up (feet sit between the tread and the nosing), the looks are the steps.
                    SchoolSlope(SM.FloorTerrazzo, At(u0, va, y + rise * 0.5f), At(u1, va, mid), fw, 0.22f);
                    SchoolSlope(SM.FloorTerrazzo, At(u1, vb, mid + rise * 0.5f), At(u0, vb, top), fw, 0.22f);
                    Block(SM.FloorTerrazzo, u1, 0f, len, wid, mid - 0.2f, mid);
                    Block(SM.WallGreen, u0, half - spine * 0.5f, u1, half + spine * 0.5f, y, f == w.Top - 1 ? top + 1f : top);
                    for (int i = 0; i < SchoolSteps; i++)
                    {
                        Step(At(u0 + (i + 0.5f) * run, va, y + (i + 0.5f) * rise));
                        Step(At(u1 - (i + 0.5f) * run, vb, mid + (i + 0.5f) * rise));
                    }
                    // a handrail along the spine on both flights
                    SCyl(SM.Rail, At(u0, half - spine * 0.5f - 0.05f, y + 0.95f), At(u1, half - spine * 0.5f - 0.05f, mid + 0.95f), 0.025f, 6);
                    SCyl(SM.Rail, At(u1, half + spine * 0.5f + 0.05f, mid + 0.95f), At(u0, half + spine * 0.5f + 0.05f, top + 0.95f), 0.025f, 6);
                }
                // top storey: the half of the well above the first flight is open - a railing along the strip
                float ty = SchoolPlan.FloorY(w.Top);
                Block(SM.Rail, u0, 0f, u0 + 0.06f, half - spine * 0.5f, ty + 0.92f, ty + 1f);
                Block(SM.Rail, u0, 0f, u0 + 0.06f, half - spine * 0.5f, ty + 0.45f, ty + 0.5f);
                for (int i = 0; i < 4; i++)
                {
                    float v = (half - spine * 0.5f) * i / 4f;
                    Block(SM.Rail, u0, v, u0 + 0.06f, v + 0.06f, ty, ty + 0.92f);
                }
                var ra = P(u0, 0f);
                var rb = P(u0 + 0.06f, half);
                SchoolColP(ra.x, ra.y, rb.x, rb.y, ty, ty + 1f);

                void Step(Vector3 centre) => SBox(SM.FloorTerrazzo, centre, alongX ? new Vector3(run, rise, fw) : new Vector3(fw, rise, run), null, FaceNoBottom);
            }
            // The gym well stands free in the hall: close the slit between its walls of the two storeys where no slab
            // does it, and give the hut on the roof its own lid.
            float s1 = SchoolPlan.FloorY(1), s3 = SchoolPlan.FloorY(3);
            SchoolBoxP(SM.WallGreen, 104f, 51f, 104.2f, 54f, s1 - SchoolPlan.Slab, s1, FaceSides, true);
            SchoolBoxP(SM.WallGreen, 104f, 53.8f, 110f, 54f, s1 - SchoolPlan.Slab, s1, FaceSides, true);
            SchoolBoxP(SM.Roof, 103.9f, 45.9f, 110.1f, 54.1f, s3 - SchoolPlan.Slab, s3, FaceAll, true);
        }
    }
}
