using System;
using HideAndSeek.Game.MiniGames.Pool;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Pocket lips (2026-12-03, "bile wiszą nad dziurami"): thousands of slow lone balls rolled at the six pockets
    /// from random spots. No ball may come to rest hanging over a hole (its centre within the hole radius plus a
    /// third of a ball radius), and balls rolled straight into the mouth must drop at every speed.
    /// </summary>
    public static partial class PoolSimCheck
    {
        static void PocketLips()
        {
            var rng = new System.Random(2024);
            int shots = 0, hanging = 0, potted = 0, jawStops = 0;
            string first = "";
            for (int pk = 0; pk < 6; pk++)
            {
                Vector3 c3 = PoolTableModel.PocketCentre(pk);
                Vector2 hole = new Vector2(c3.x, c3.z);
                float hr = PoolTableModel.PocketRadius(pk);
                for (int k = 0; k < 700; k++)
                {
                    // From a random spot on the cloth towards a random point round the mouth, mostly slow.
                    var start = new Vector2((float)(rng.NextDouble() * 2 - 1) * (FieldX - 0.05f), (float)(rng.NextDouble() * 2 - 1) * (FieldY - 0.05f));
                    Vector2 aim = hole + new Vector2((float)(rng.NextDouble() * 2 - 1), (float)(rng.NextDouble() * 2 - 1)) * 0.09f;
                    float power = k % 4 == 0 ? (float)rng.NextDouble() : (float)(rng.NextDouble() * 0.35);
                    var pos = new Vector2[16];
                    pos[0] = start;
                    ushort down = (ushort)(0xFFFF & ~1);
                    var r = PoolSim.Run(pos, down, new PoolShot(Mathf.Atan2(aim.y - start.y, aim.x - start.x), power,
                        (float)(rng.NextDouble() * 2 - 1) * 0.5f, (float)(rng.NextDouble() * 2 - 1) * 0.5f));
                    shots++;
                    if (r.Pocketed.Contains(0)) { potted++; continue; }
                    Vector2 q = r.FinalPos[0];
                    bool inJaws = Mathf.Abs(q.x) > FieldX + 2e-4f || Mathf.Abs(q.y) > FieldY + 2e-4f;
                    if (inJaws) jawStops++;
                    for (int h = 0; h < 6; h++)
                    {
                        Vector3 hc = PoolTableModel.PocketCentre(h);
                        float d = (q - new Vector2(hc.x, hc.z)).magnitude;
                        if (d >= PoolTableModel.PocketRadius(h) + R * 0.34f) continue;
                        hanging++;
                        if (first.Length == 0) first = $"pocket {h}: ball rests {(d - PoolTableModel.PocketRadius(h)) * 1000f:0.0} mm from the hole edge at {q.x:0.0000},{q.y:0.0000}";
                    }
                }
                _ = hr;
            }
            Check("no ball hangs over a hole", hanging == 0, $"{hanging}/{shots} {first}; potted {potted}, stopped in the jaws {jawStops}");

            // Straight into the middle of each mouth at very low speeds: the ball must drop, never stop on the lip.
            int slowOk = 0, slowAll = 0;
            string slowFirst = "";
            for (int pk = 0; pk < 6; pk++)
            {
                bool side = pk % 3 == 1;
                Vector3 c3 = PoolTableModel.PocketCentre(pk);
                Vector2 hole = new Vector2(c3.x, c3.z);
                Vector2 into = side ? new Vector2(0f, Mathf.Sign(hole.y)) : new Vector2(Mathf.Sign(hole.x), Mathf.Sign(hole.y)).normalized;
                for (int k = 0; k < 40; k++)
                {
                    float dist = 0.12f + k * 0.01f;
                    var pos = new Vector2[16];
                    pos[0] = hole - into * (dist + 0.08f);
                    ushort down = (ushort)(0xFFFF & ~1);
                    // Just enough speed to reach somewhere round the lip (rolling ~0.11 m/s^2 + drag).
                    float v = Mathf.Sqrt(2f * 0.13f * dist) * (0.9f + 0.006f * k);
                    float power = Mathf.Sqrt(Mathf.Max(0f, (v - PoolSim.MinSpeed) / (PoolSim.MaxSpeed - PoolSim.MinSpeed)));
                    var r = PoolSim.Run(pos, down, new PoolShot(Mathf.Atan2(into.y, into.x), power, 0f, 0f));
                    Vector2 q = r.FinalPos[0];
                    float d = (q - hole).magnitude - PoolTableModel.PocketRadius(pk);
                    slowAll++;
                    if (r.Pocketed.Contains(0) || d > R * 0.9f) slowOk++;
                    else if (slowFirst.Length == 0) slowFirst = $"pocket {pk} power {power:0.000}: rests {d * 1000f:0.0} mm from the hole edge";
                }
            }
            Check("slow balls never stop on a pocket lip", slowOk == slowAll, $"{slowOk}/{slowAll} {slowFirst}");
        }
    }
}
