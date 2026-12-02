using UnityEngine;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Roller shutters of the loading dock (north wall, facing -Z): steel guide rails, the coil housing at the top, a
    /// curtain of real profiled slats (each a little out of line, one shutter dented) and the bottom bar with a rubber
    /// seal, two pull handles and the lock.
    /// </summary>
    internal sealed partial class ParkingGarageBuilder
    {
        private const float SlatPitch = 0.1f;

        /// <summary>Slat cross-section (height in the slat, depth towards the room) from one hinge groove to the next.</summary>
        private static readonly Vector2[] SlatProfile =
        {
            new Vector2(0f, 0f), new Vector2(0.012f, 0.009f), new Vector2(0.03f, 0.015f), new Vector2(0.07f, 0.015f),
            new Vector2(0.088f, 0.009f), new Vector2(SlatPitch, 0f),
        };

        /// <summary>Shutter in the wall face z = <paramref name="zWall"/> between x0 and x1, from yBot up to yTop.</summary>
        private void DockShutter(ChunkedBuilder b, float x0, float x1, float yBot, float yTop, float zWall, int seed)
        {
            var rnd = new System.Random(8800 + seed);
            var paint = M("Shutter");
            var rail = M("PM_DarkGrey");
            var galv = M("Metal_Galvanized");
            var steel = M("Metal_Steel");
            const float housingH = 0.34f, barH = 0.075f;
            float zc = zWall - 0.05f; // curtain plane (grooves), the slats bulge 15 mm towards the room
            // guide rails: U channels, curtain ends run inside them
            foreach (float x in new[] { x0, x1 })
            {
                float s = x == x0 ? -1f : 1f;
                b.BoxMinMax(new Vector3(x - 0.035f, yBot, zWall - 0.1f), new Vector3(x + 0.035f, yTop - housingH, zWall), rail,
                    MeshBuilder.Faces.All & ~MeshBuilder.Faces.PosZ);
                b.BoxMinMax(new Vector3(x + s * 0.035f, yBot, zWall - 0.02f), new Vector3(x + s * 0.075f, yTop - housingH, zWall), rail,
                    MeshBuilder.Faces.All & ~MeshBuilder.Faces.PosZ);
                for (float y = yBot + 0.3f; y < yTop - housingH - 0.1f; y += 0.6f)
                    b.Cylinder(new Vector3(x + s * 0.055f, y, zWall - 0.02f), new Vector3(x + s * 0.055f, y, zWall - 0.028f), 0.009f, 8, steel);
            }
            // coil housing with a rounded front and end plates
            float hy0 = yTop - housingH;
            b.BoxMinMax(new Vector3(x0 - 0.06f, hy0 + 0.05f, zWall - 0.3f), new Vector3(x1 + 0.06f, yTop, zWall), paint,
                MeshBuilder.Faces.All & ~MeshBuilder.Faces.PosZ);
            b.Cylinder(new Vector3(x0 - 0.06f, hy0 + 0.1f, zWall - 0.25f), new Vector3(x1 + 0.06f, hy0 + 0.1f, zWall - 0.25f), 0.05f, 12, paint);
            b.BoxMinMax(new Vector3(x0 - 0.06f, hy0, zWall - 0.25f), new Vector3(x1 + 0.06f, hy0 + 0.1f, zWall), paint,
                MeshBuilder.Faces.All & ~MeshBuilder.Faces.PosZ);
            foreach (float x in new[] { x0 - 0.07f, x1 + 0.07f })
                b.BoxMinMax(new Vector3(x - 0.01f, hy0, zWall - 0.31f), new Vector3(x + 0.01f, yTop, zWall), rail);
            // curtain
            bool dented = seed % 4 == 1;
            float cBot = yBot + barH, cTop = hy0;
            var mb = b.At(new Vector3((x0 + x1) * 0.5f, (cBot + cTop) * 0.5f, zc));
            float xa = x0 + 0.01f, xb = x1 - 0.01f;
            int slats = Mathf.CeilToInt((cTop - cBot) / SlatPitch);
            for (int k = 0; k < slats; k++)
            {
                float yk = cBot + k * SlatPitch;
                float off = ((float)rnd.NextDouble() - 0.5f) * 0.006f;
                // a dent pushed into the lower slats of one shutter
                float dent = dented && k >= 1 && k <= 4 ? 0.025f * Mathf.Sin(k / 5f * Mathf.PI) : 0f;
                const int cols = 6;
                for (int c = 0; c < cols; c++)
                {
                    float xl = Mathf.Lerp(xa, xb, c / (float)cols), xr = Mathf.Lerp(xa, xb, (c + 1f) / cols);
                    float dl = DentAt(xl, x0, x1) * dent, dr = DentAt(xr, x0, x1) * dent;
                    for (int p = 0; p < SlatProfile.Length - 1; p++)
                    {
                        Vector2 a = SlatProfile[p], q = SlatProfile[p + 1];
                        float ya = Mathf.Min(yk + a.x, cTop), yq = Mathf.Min(yk + q.x, cTop);
                        if (yq <= ya) continue;
                        var na = SlatNormal(p);
                        var nq = SlatNormal(p + 1);
                        mb.Quad(new Vector3(xl, ya, zc - a.y - off + dl), new Vector3(xr, ya, zc - a.y - off + dr),
                            new Vector3(xr, yq, zc - q.y - off + dr), new Vector3(xl, yq, zc - q.y - off + dl), na, na, nq, nq, paint);
                    }
                }
            }
            // bottom bar: aluminium angle, rubber seal, lock in the middle and two pull handles
            b.BoxMinMax(new Vector3(x0 + 0.01f, yBot + 0.012f, zc - 0.035f), new Vector3(x1 - 0.01f, yBot + barH, zWall - 0.02f), galv,
                MeshBuilder.Faces.All & ~MeshBuilder.Faces.PosZ);
            b.BoxMinMax(new Vector3(x0 + 0.01f, yBot, zc - 0.025f), new Vector3(x1 - 0.01f, yBot + 0.012f, zWall - 0.02f), M("Rubber"),
                MeshBuilder.Faces.All & ~MeshBuilder.Faces.PosZ);
            float xm = (x0 + x1) * 0.5f, yh = yBot + barH * 0.5f + 0.006f, zf = zc - 0.035f;
            b.Cylinder(new Vector3(xm, yh, zf), new Vector3(xm, yh, zf - 0.012f), 0.022f, 12, steel);
            b.Box(new Vector3(xm, yh, zf - 0.013f), new Vector3(0.006f, 0.02f, 0.002f), M("Plastic_Black"));
            foreach (float x in new[] { x0 + 0.45f, x1 - 0.45f })
            {
                b.Box(new Vector3(x - 0.06f, yh, zf - 0.02f), new Vector3(0.018f, 0.02f, 0.04f), steel);
                b.Box(new Vector3(x + 0.06f, yh, zf - 0.02f), new Vector3(0.018f, 0.02f, 0.04f), steel);
                b.Cylinder(new Vector3(x - 0.07f, yh, zf - 0.045f), new Vector3(x + 0.07f, yh, zf - 0.045f), 0.01f, 8, steel);
            }
        }

        /// <summary>Vertex normal of the slat profile at point p (average of the two segments), facing the room (-Z).</summary>
        private static Vector3 SlatNormal(int p)
        {
            Vector3 Seg(int k)
            {
                k = Mathf.Clamp(k, 0, SlatProfile.Length - 2);
                Vector2 d = SlatProfile[k + 1] - SlatProfile[k]; // (height, depth towards the room = -Z)
                return new Vector3(0f, -d.y, -d.x).normalized;
            }
            return (Seg(p - 1) + Seg(p)).normalized;
        }

        /// <summary>Shape of the dent across the shutter: deepest a third of the way in.</summary>
        private static float DentAt(float x, float x0, float x1)
        {
            float t = (x - x0) / (x1 - x0);
            return Mathf.Clamp01(1f - Mathf.Abs(t - 0.35f) / 0.25f);
        }
    }
}
