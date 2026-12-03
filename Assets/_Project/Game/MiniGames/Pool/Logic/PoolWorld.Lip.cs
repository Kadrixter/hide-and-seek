using UnityEngine;

namespace HideAndSeek.Game.MiniGames.Pool
{
    /// <summary>
    /// Pocket lips (2026-12-03): the cloth is rounded over the edge of each hole, so a ball whose centre gets within
    /// <see cref="LipW"/> of the hole is on a slope and rolls in - it can never stop there half over the hole (before,
    /// a slow ball stopped with its centre a millimetre short of the edge and "hung" over the pocket). The lip only
    /// exists past the cushion noses (in the jaws), never on the open cloth. A ball that somehow stays on a lip for
    /// <see cref="LipMaxTime"/> drops anyway. Deterministic like the rest of <see cref="PoolWorld"/>.
    /// </summary>
    internal sealed partial class PoolWorld
    {
        /// <summary>Width of the rounded edge round each hole (m): a little under a ball radius.</summary>
        const float LipW = PoolRails.LipW;
        /// <summary>Pull towards the hole: g x (LipMin at the outer edge of the lip .. LipMin + LipMax at the hole).</summary>
        const float LipMin = 0.12f, LipMax = 0.5f;
        const float LipMaxTime = 1.5f;

        readonly float[] lipTime = new float[N];

        /// <summary>Hole whose lip ball i is on (-1 = none), its unit direction towards the hole centre and how deep (0..1).</summary>
        int OnLip(int i, out Vector2 dir, out float depth)
        {
            dir = Vector2.zero;
            depth = 0f;
            Vector2 q = p[i];
            if (Mathf.Abs(q.x) <= PoolRails.FieldX && Mathf.Abs(q.y) <= PoolRails.FieldY) return -1;
            for (int k = 0; k < 6; k++)
            {
                Vector2 d = PoolRails.Hole[k] - q;
                float l2 = d.sqrMagnitude, outer = PoolRails.HoleR[k] + LipW;
                if (l2 >= outer * outer) continue;
                float l = Mathf.Sqrt(l2);
                if (l < 1e-6f) return k;
                dir = d / l;
                depth = Mathf.Clamp01((outer - l) / LipW);
                return k;
            }
            return -1;
        }

        /// <summary>After the cloth friction: balls on a lip are pulled into their hole (as rolling, the slope turns the ball).</summary>
        void Lips(float dt)
        {
            for (int i = 0; i < N; i++)
            {
                if (!Active(i)) continue;
                int k = OnLip(i, out Vector2 dir, out float depth);
                if (k < 0)
                {
                    lipTime[i] = 0f;
                    continue;
                }
                lipTime[i] += dt;
                if (lipTime[i] >= LipMaxTime)
                {
                    Pocket(i, k);
                    continue;
                }
                Vector2 dv = dir * (G * (LipMin + LipMax * depth) * dt);
                v[i] += dv;
                w[i] += dv;
            }
        }
    }
}
