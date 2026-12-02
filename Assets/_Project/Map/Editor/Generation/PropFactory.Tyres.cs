using UnityEngine;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Loose car tyres (the same model as the tyre stack / tyre table in the lobby garage,
    /// Game/Editor/MultiplayerBuilder.LobbyGarageLamps.cs TyreWithTread): a lathed carcass with rounded shoulders and
    /// a bead hole, plus tread blocks - two staggered chevron rows in the middle and shoulder lugs on the curve.
    /// </summary>
    internal sealed partial class PropFactory
    {
        /// <summary>Tyre cross-section (x = radius, y = height), closed loop through the bead hole; axis = local Y.</summary>
        private static readonly Vector2[] TyreProfile =
        {
            new Vector2(0.21f, -0.09f), new Vector2(0.27f, -0.1f), new Vector2(0.32f, -0.085f), new Vector2(0.335f, -0.05f),
            new Vector2(0.335f, 0.05f), new Vector2(0.32f, 0.085f), new Vector2(0.27f, 0.1f), new Vector2(0.21f, 0.09f),
            new Vector2(0.2f, 0f), new Vector2(0.21f, -0.09f),
        };

        /// <summary>Height of one tyre lying flat (profile -0.1 .. 0.1 plus the shoulder lugs).</summary>
        public const float TyreHeight = 0.205f;

        /// <summary>A stack of <paramref name="count"/> worn tyres lying flat, each a little off-centre and tilted.</summary>
        public PropMesh TireStack(int count) => Get("Tires" + count, (mb, pm) =>
        {
            var rubber = M("Tyre_Rubber");
            var rnd = new System.Random(5100 + count);
            float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                var c = new Vector3(F(-0.035f, 0.035f), 0.1f + i * TyreHeight, F(-0.035f, 0.035f));
                var rot = Quaternion.Euler(F(-2f, 2f), F(0f, 360f), F(-2f, 2f));
                Tyre(mb, c, rot, 32, rubber);
            }
            float h = count * TyreHeight;
            pm.Colliders.Add(B(new Vector3(0f, h * 0.5f, 0f), new Vector3(0.72f, h, 0.72f)));
        });

        /// <summary>One tyre centred at <paramref name="c"/>, axis = rot * up.</summary>
        public static void Tyre(MeshBuilder mb, Vector3 c, Quaternion rot, int sides, Material m)
        {
            CarWheels.Lathe(mb, c, rot * Vector3.up, TyreProfile, sides, m);
            const int n = 40;
            for (int i = 0; i < n; i++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    // centre rows: half a pitch apart, tilted opposite ways (chevron)
                    float a = (i + (side > 0 ? 0.5f : 0f)) / n * 360f;
                    var dir = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), 0f, Mathf.Sin(a * Mathf.Deg2Rad));
                    mb.Box(c + rot * (dir * 0.339f + Vector3.up * (side * 0.024f)), new Vector3(0.012f, 0.03f, 0.034f), m,
                        rot * Quaternion.Euler(0f, -a, 0f) * Quaternion.Euler(side * 16f, 0f, 0f));
                    // shoulder lugs, following the curve of the sidewall
                    float b = (i + 0.25f) / n * 360f;
                    var d2 = new Vector3(Mathf.Cos(b * Mathf.Deg2Rad), 0f, Mathf.Sin(b * Mathf.Deg2Rad));
                    mb.Box(c + rot * (d2 * 0.332f + Vector3.up * (side * 0.062f)), new Vector3(0.012f, 0.024f, 0.026f), m,
                        rot * Quaternion.Euler(0f, -b, 0f) * Quaternion.Euler(0f, 0f, side * 28f));
                }
            }
        }
    }
}
