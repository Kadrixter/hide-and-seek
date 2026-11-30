using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: extra small details per room after the furniture and the decay - stopped wall clocks, old posters
    /// and notices (some torn, hanging askew), empty spray cans at the foot of the walls, broken glass under windows,
    /// and now and then the remains of somebody camping in the abandoned school (mattress, blanket, candles, bottles).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void SchoolDetails(SchoolRoom r)
        {
            if (r.Use == SchoolUse.Tunnel || r.Kind == SchoolKind.Roof || r.Kind == SchoolKind.Deck || r.Kind == SchoolKind.Stair) return;
            var q = r.R;
            float area = q.width * q.height;
            bool teaching = r.Use == SchoolUse.Class || r.Use == SchoolUse.Chem || r.Use == SchoolUse.Bio || r.Use == SchoolUse.Staff;
            bool corridor = r.Use == SchoolUse.Corridor || r.Use == SchoolUse.Hall || r.Use == SchoolUse.BackCorridor;

            // wall clock
            if ((teaching || r.Use == SchoolUse.Canteen || (corridor && Chance(0.5f))) && SchoolWallSpot(r, 0.5f, out var ca, out _, out var cn, out var cal))
                SchoolClock(SP(ca.x, ca.y, 2.45f), cn, cal);

            // posters and notices
            int posters = corridor ? Mathf.Clamp(Mathf.RoundToInt(area / 45f), 2, 8) : teaching ? 1 + _rnd.Next(3) : Chance(0.3f) ? 1 : 0;
            for (int i = 0, t = 0; i < posters && t < posters * 4; t++)
            {
                if (!SchoolWallSpot(r, 0.45f, out var pa, out _, out var pn, out var pal)) continue;
                SchoolPoster(SP(pa.x, pa.y, Rn(1.35f, 1.75f)), pn, pal);
                i++;
            }

            // spray cans dropped by the walls (where there is graffiti)
            if ((corridor || r.Use == SchoolUse.Wc || r.Floor < 0) && Chance(0.6f))
                for (int i = 0, n = 1 + _rnd.Next(3); i < n; i++)
                {
                    if (!SchoolWallSpot(r, 0.3f, out var sa, out _, out var sn, out _)) continue;
                    SchoolSprayCan(SP(sa.x, sa.y) + sn * Rn(0.08f, 0.5f));
                }

            // broken glass on the floor under the windows
            for (int i = 0, t = 0, n = Mathf.Min(14, Mathf.CeilToInt(area / 10f)); i < n && t < n * 5; t++)
            {
                var p = new Vector2(Rn(q.xMin + 0.3f, q.xMax - 0.3f), Rn(q.yMin + 0.3f, q.yMax - 0.3f));
                if (!SchoolByWindow(p, 1.0f) || !SchoolFree(p, 0.25f)) continue;
                for (int k = 0; k < 4; k++)
                    SBox(SM.Glass, SP(p.x + Rn(-0.25f, 0.25f), p.y + Rn(-0.25f, 0.25f), 0.004f), new Vector3(Rn(0.03f, 0.12f), 0.004f, Rn(0.02f, 0.08f)), Quaternion.Euler(Rn(-4f, 4f), Rn(0f, 180f), 0f), FaceNoBottom);
                i++;
            }

            // a squatter's corner
            float camp = r.Floor < 0 ? 0.22f : r.Use == SchoolUse.Class ? 0.07f : r.Use == SchoolUse.Staff || r.Use == SchoolUse.Archive ? 0.2f : 0f;
            if (Chance(camp))
                for (int t = 0; t < 12; t++)
                {
                    var p = new Vector2(Rn(q.xMin + 1.3f, q.xMax - 1.3f), Rn(q.yMin + 1.3f, q.yMax - 1.3f));
                    if (!SchoolFree(p, 1.4f)) continue;
                    SchoolCamp(SP(p.x, p.y), Rn(0f, 360f));
                    break;
                }
        }

        private static void SchoolClock(Vector3 c, Vector3 n, Vector3 along)
        {
            SCyl(SM.Black, c, c + n * 0.045f, 0.18f, 20);
            SCyl(SM.White, c + n * 0.01f, c + n * 0.05f, 0.155f, 20);
            for (int i = 0; i < 12; i++)
            {
                var d = Quaternion.AngleAxis(i * 30f, n) * Vector3.up;
                SBox(SM.Black, c + n * 0.052f + d * 0.13f, new Vector3(0.008f, i % 3 == 0 ? 0.03f : 0.015f, 0.003f), Quaternion.LookRotation(-n, d));
            }
            // stopped at some random time
            float hAng = Rn(0f, 360f), mAng = Rn(0f, 360f);
            var hd = Quaternion.AngleAxis(hAng, n) * Vector3.up;
            var md = Quaternion.AngleAxis(mAng, n) * Vector3.up;
            SBox(SM.Black, c + n * 0.056f + hd * 0.045f, new Vector3(0.012f, 0.09f, 0.003f), Quaternion.LookRotation(-n, hd));
            SBox(SM.Black, c + n * 0.058f + md * 0.06f, new Vector3(0.008f, 0.12f, 0.003f), Quaternion.LookRotation(-n, md));
        }

        private static void SchoolPoster(Vector3 c, Vector3 n, Vector3 along)
        {
            float w = Rn(0.32f, 0.55f), h = w * Rn(1.2f, 1.45f), roll = Chance(0.3f) ? Rn(-14f, 14f) : Rn(-3f, 3f);
            var up = Quaternion.AngleAxis(roll, n) * Vector3.up;
            var rot = Quaternion.LookRotation(-n, up);
            var right = Vector3.Cross(up, -n).normalized;
            bool torn = Chance(0.3f);
            float hh = torn ? h * Rn(0.45f, 0.7f) : h;
            Vector3 centre = c + n * 0.004f + up * (h - hh) * 0.5f;
            SBox(SM.Paper, centre, new Vector3(w, hh, 0.003f), rot);
            var head = _rnd.Next(4) switch { 0 => SM.Red, 1 => SM.Blue, 2 => SM.Green, _ => SM.Orange };
            SBox(head, c + n * 0.007f + up * (h * 0.5f - h * 0.12f), new Vector3(w * 0.86f, h * 0.14f, 0.002f), rot);
            for (int l = 0; l < 4; l++)
            {
                float y = h * 0.2f - l * h * 0.11f;
                if (torn && y < h * 0.5f - hh) break;
                SBox(SM.Black, c + n * 0.007f + up * y - right * w * 0.05f * (l % 2), new Vector3(w * Rn(0.45f, 0.75f), 0.012f, 0.002f), rot);
            }
            // a strip of tape at the top corners
            SBox(SM.Paper, c + n * 0.008f + up * (h * 0.5f - 0.01f) - right * w * 0.42f, new Vector3(0.07f, 0.025f, 0.002f), rot * Quaternion.Euler(0f, 0f, 35f));
            SBox(SM.Paper, c + n * 0.008f + up * (h * 0.5f - 0.01f) + right * w * 0.42f, new Vector3(0.07f, 0.025f, 0.002f), rot * Quaternion.Euler(0f, 0f, -35f));
        }

        private static void SchoolSprayCan(Vector3 floor)
        {
            var body = _rnd.Next(5) switch { 0 => SM.Red, 1 => SM.Blue, 2 => SM.Yellow, 3 => SM.Black, _ => SM.Green };
            if (Chance(0.5f))
            {
                SCyl(body, floor, floor + Vector3.up * 0.17f, 0.032f, 10);
                SCyl(SM.Steel, floor + Vector3.up * 0.17f, floor + Vector3.up * 0.2f, 0.024f, 10);
            }
            else
            {
                var d = Quaternion.Euler(0f, Rn(0f, 360f), 0f) * Vector3.forward;
                var a = floor + Vector3.up * 0.032f;
                SCyl(body, a, a + d * 0.17f, 0.032f, 10);
                SCyl(SM.Steel, a + d * 0.17f, a + d * 0.2f, 0.024f, 10);
            }
        }

        private static void SchoolCamp(Vector3 at, float yaw)
        {
            var rot = Quaternion.Euler(0f, yaw, 0f);
            Vector3 L(float x, float y, float z) => at + rot * new Vector3(x, y, z);
            SBox(SM.Seat, L(0f, 0.08f, 0f), new Vector3(0.9f, 0.16f, 1.9f), rot);                                  // mattress
            SBox(SM.Curtain, L(0.08f, 0.17f, 0.25f), new Vector3(0.85f, 0.03f, 1.1f), rot * Quaternion.Euler(0f, 7f, 2f)); // blanket
            SBox(SM.Cardboard, L(0f, 0.012f, 1.35f), new Vector3(0.7f, 0.02f, 0.6f), rot);                           // cardboard floor
            for (int i = 0; i < 3; i++)
            {
                var cp = L(-0.75f + i * 0.08f, 0f, 0.9f + (i % 2) * 0.12f);
                SCyl(SM.White, cp, cp + Vector3.up * (0.05f + i * 0.03f), 0.022f, 8);
                SCyl(SM.White, cp, cp + Vector3.up * 0.008f, 0.04f, 8); // wax puddle
            }
            for (int i = 0; i < 3; i++)
            {
                var bp = L(0.65f + Rn(-0.1f, 0.1f), 0f, -0.6f + i * 0.2f);
                if (i == 2) { var d = rot * Vector3.right; SCyl(SM.Green, bp + Vector3.up * 0.035f, bp + Vector3.up * 0.035f + d * 0.28f, 0.035f, 8); }
                else SCyl(SM.Green, bp, bp + Vector3.up * 0.28f, 0.035f, 8);
            }
            SCol(L(0f, 0.08f, 0f), new Vector3(0.9f, 0.16f, 1.9f), rot);
        }
    }
}
