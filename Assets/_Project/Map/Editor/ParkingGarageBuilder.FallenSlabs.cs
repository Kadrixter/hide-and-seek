using UnityEngine;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Fallen ceiling slabs in the collapsed area of P -2. They used to be boxes tilted round two axes 0.5 m above the
    /// floor, so a corner or a whole end hung in the air; now a slab lies with its low edge sunk into the floor and
    /// the raised end rests on a heap of broken concrete, with a few smaller chunks round the low edge.
    /// </summary>
    internal sealed partial class ParkingGarageBuilder
    {
        /// <param name="floor">point on the floor under the slab centre</param>
        /// <param name="flip">old pitch draw (-18..18): its sign picks which end is raised</param>
        /// <param name="tiltDraw">old roll draw (10..25), mapped to a 7..14 degree lean</param>
        private void FallenSlab(int lv, Vector3 floor, float lx, float lz, float flip, float yaw, float tiltDraw, int index)
        {
            const float T = 0.35f, sink = 0.04f;
            var b = _walls[lv];
            var rnd = new System.Random(7300 + lv * 31 + index);
            float Rn(float a, float c) => a + (float)rnd.NextDouble() * (c - a);
            float t = Mathf.Lerp(7f, 14f, Mathf.InverseLerp(10f, 25f, tiltDraw)) * Mathf.Deg2Rad;
            float dir = flip < 0f ? -1f : 1f;                 // which end (local +-X) is up
            var qYaw = Quaternion.Euler(0f, yaw, 0f);
            var qSlab = qYaw * Quaternion.Euler(0f, 0f, dir * t * Mathf.Rad2Deg);
            float sin = Mathf.Sin(t), cos = Mathf.Cos(t);
            // low bottom edge just under the floor
            float cy = lx * 0.5f * sin + T * 0.5f * cos - sink;
            b.Box(floor + new Vector3(0f, cy, 0f), new Vector3(lx, T, lz), CeilMat(lv), qSlab);

            // underside height above the floor at local x u (measured along the slab, + towards the raised end)
            float Under(float u) => cy + u * sin - T * 0.5f * cos;
            Vector3 Local(float x, float y, float z) => floor + qYaw * new Vector3(x * dir, y, z);
            var rubble = M("Rubble");

            // heap under the raised end: a big chunk up to the slab, smaller ones round it
            float u0 = lx * 0.5f - 0.45f, w = 0.6f;
            float hTop = Under(u0 + w * 0.5f);
            float xs = u0 * cos + T * 0.5f * sin;
            if (hTop > 0.55f)
            {
                float hLow = hTop * Rn(0.5f, 0.6f);
                b.Box(Local(xs, hLow * 0.5f, 0f), new Vector3(w + 0.12f, hLow, lz * 0.6f), rubble, qYaw * Quaternion.Euler(0f, Rn(-8f, 8f), 0f));
                float hUp = Under(u0 + w * 0.45f) - hLow;
                b.Box(Local(xs + Rn(-0.04f, 0.04f), hLow + hUp * 0.5f, Rn(-0.1f, 0.1f)), new Vector3(w, hUp + 0.03f, lz * 0.45f), rubble,
                    qYaw * Quaternion.Euler(Rn(-3f, 3f), Rn(-14f, 14f), Rn(-3f, 3f)));
            }
            else
                b.Box(Local(xs, hTop * 0.5f, 0f), new Vector3(w, hTop + 0.02f, lz * 0.55f), rubble, qYaw * Quaternion.Euler(0f, Rn(-10f, 10f), 0f));
            for (int k = 0; k < 4; k++)
            {
                float s = Rn(0.14f, 0.3f);
                float zz = (k % 2 == 0 ? -1f : 1f) * Rn(lz * 0.2f, lz * 0.4f);
                b.Box(Local(xs + Rn(-0.5f, 0.4f), s * 0.35f, zz), new Vector3(s, s * 0.75f, s * 0.9f), rubble,
                    qYaw * Quaternion.Euler(Rn(-12f, 12f), Rn(0f, 90f), Rn(-12f, 12f)));
            }
            // chips along the low edge where it hit the floor
            float xl = -lx * 0.5f * cos;
            for (int k = 0; k < 3; k++)
            {
                float s = Rn(0.1f, 0.22f);
                b.Box(Local(xl - Rn(0.1f, 0.35f), s * 0.3f, Rn(-lz * 0.45f, lz * 0.45f)), new Vector3(s, s * 0.6f, s * 0.8f), rubble,
                    qYaw * Quaternion.Euler(Rn(-15f, 15f), Rn(0f, 90f), Rn(-15f, 15f)));
            }
        }
    }
}
