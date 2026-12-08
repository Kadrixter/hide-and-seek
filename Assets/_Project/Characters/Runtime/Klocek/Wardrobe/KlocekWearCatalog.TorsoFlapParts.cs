using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>Pieces of the wearables in .TorsoFlaps.cs: solid panels that follow the front of a torso shell.</summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>Radii and exponent of an upright shell at height <paramref name="y"/> (below its widest hem ring: that ring).</summary>
        static void ShellAt(IReadOnlyList<TRing> rings, float y, out float rx, out float rz, out float n)
        {
            rx = rz = 0f;
            n = 6f;
            bool first = true;
            for (int i = 0; i + 1 < rings.Count; i++)
            {
                TRing a = rings[i], c = rings[i + 1];
                if (c.C.y - a.C.y < 1e-5f) continue;
                if (first && y <= c.C.y)
                {
                    rx = c.Rx;
                    rz = c.Rz;
                    n = c.N;
                    return;
                }
                first = false;
                rx = c.Rx;
                rz = c.Rz;
                n = c.N;
                if (y > c.C.y) continue;
                float t = (y - a.C.y) / (c.C.y - a.C.y);
                rx = Mathf.Lerp(a.Rx, c.Rx, t);
                rz = Mathf.Lerp(a.Rz, c.Rz, t);
                n = Mathf.Lerp(a.N, c.N, t);
                return;
            }
        }

        /// <summary>
        /// Section of a panel on the front of a shell at height <paramref name="y"/>: the shell's own outline grown by
        /// <paramref name="g"/>, cut off at x = +-<paramref name="halfW"/>, <paramref name="thick"/> deep.
        /// </summary>
        static TRing FrontWall(IReadOnlyList<TRing> rings, float y, float halfW, float g, float thick)
        {
            ShellAt(rings, y, out float rx, out float rz, out float n);
            TRing r = TR(y, rx + g, rz + g, n);
            float lo = 0f, hi = 90f;
            for (int i = 0; i < 18; i++)
            {
                float m = (lo + hi) * 0.5f;
                if (KlocekMeshBuilder.RingPoint(r, m * Mathf.Deg2Rad).x > halfW) lo = m; else hi = m;
            }
            return r.Wall(hi, 180f - hi, thick);
        }

        /// <summary>Solid through wall sections given bottom to top, both ends closed flat.</summary>
        static void WallLoft(KlocekWearBuilder b, WearJoint joint, WearTone tone, int seg, IReadOnlyList<TRing> walls)
        {
            TRing Closed(TRing r)
            {
                r.Rx -= r.Thick * 0.5f;
                r.Rz -= r.Thick * 0.5f;
                return r.Wall(r.A0 * Mathf.Rad2Deg, r.A1 * Mathf.Rad2Deg, 0f);
            }
            var list = new List<TRing>(walls.Count + 4) { Closed(walls[0]), walls[0] };
            list.AddRange(walls);
            list.Add(walls[walls.Count - 1]);
            list.Add(Closed(walls[walls.Count - 1]));
            b.Loft(joint, tone, seg, list);
        }

        /// <summary>
        /// Solid panel lying on the front of a shell (an apron bib, a plastron): <paramref name="rows"/> = (height, half
        /// width) from the bottom up, its face <paramref name="g"/> off the shell, <paramref name="thick"/> deep.
        /// Patterns run straight down it while the width stays the same (they follow the outline where it changes).
        /// </summary>
        static void FrontPanel(KlocekWearBuilder b, WearJoint joint, WearTone tone, IReadOnlyList<TRing> rings, float g, float thick, int seg, params (float y, float halfW)[] rows)
        {
            var walls = new List<TRing>(rows.Length);
            foreach (var (y, halfW) in rows) walls.Add(FrontWall(rings, y, halfW, g, thick));
            WallLoft(b, joint, tone, seg, walls);
        }
    }
}
