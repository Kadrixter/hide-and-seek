using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>More shared torso pieces: side stripes, block numbers, quilted (puffer) profiles, a coat skirt.</summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>Flat stripe down both sides of a shell (x = +-its width) from y0 to y1.</summary>
        static void SideStrip(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, float y0, float y1, float halfW, float halfT, float lift = 0.001f, int steps = 3)
        {
            var path = new Vector3[steps + 1];
            var nrm = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float y = Mathf.Lerp(y0, y1, i / (float)steps);
                nrm[i] = Vector3.right;
                path[i] = Surf(rings, TV(0f, y, 0f), Vector3.right, lift);
            }
            FlatStrip(b, Body, tone, path, nrm, new[] { halfW }, halfT * 2f, true);
        }

        // Seven-segment digits: a top, b upper right, c lower right, d bottom, e lower left, f upper left, g middle.
        static readonly string[] DigitSegments = { "abcdef", "bc", "abdeg", "abcdg", "bcfg", "acdfg", "acdefg", "abc", "abcdefg", "abcdfg" };

        /// <summary>
        /// Block number (e.g. "10") on the front (side 1) or the back (side -1) of a shell, centred on (x, y),
        /// <paramref name="h"/> tall, read from outside; full-height sides are merged into one bar.
        /// </summary>
        static void Number(KlocekWearBuilder b, WearTone tone, IReadOnlyList<TRing> rings, string text, float x, float y, float h, float side = 1f, float proud = 0.004f)
        {
            float w = h * 0.56f, th = h * 0.18f, gap = h * 0.2f;
            float total = text.Length * w + (text.Length - 1) * gap;
            float right = -side; // the viewer's right in root X
            for (int i = 0; i < text.Length; i++)
            {
                int dgt = text[i] - '0';
                if (dgt < 0 || dgt > 9) continue;
                string s = DigitSegments[dgt];
                float cx = x + right * (-total * 0.5f + w * 0.5f + i * (w + gap));
                float xr = cx + right * (w * 0.5f - th * 0.5f), xl = cx - right * (w * 0.5f - th * 0.5f);
                void V(float vx, bool up, bool down)
                {
                    if (up && down) Patch(b, tone, rings, vx, y, th, h, proud, 0.012f, 0.003f, side);
                    else if (up) Patch(b, tone, rings, vx, y + h * 0.25f, th, h * 0.5f + th * 0.5f, proud, 0.012f, 0.003f, side);
                    else if (down) Patch(b, tone, rings, vx, y - h * 0.25f, th, h * 0.5f + th * 0.5f, proud, 0.012f, 0.003f, side);
                }
                V(xr, s.Contains("b"), s.Contains("c"));
                V(xl, s.Contains("f"), s.Contains("e"));
                float hw = w; // full width: the corners overlap the uprights (same colour, same pattern)
                if (s.Contains("a")) Patch(b, tone, rings, cx, y + h * 0.5f - th * 0.5f, hw, th, proud + 0.0005f, 0.012f, 0.003f, side);
                if (s.Contains("g")) Patch(b, tone, rings, cx, y, hw, th, proud + 0.0005f, 0.012f, 0.003f, side);
                if (s.Contains("d")) Patch(b, tone, rings, cx, y - h * 0.5f + th * 0.5f, hw, th, proud + 0.0005f, 0.012f, 0.003f, side);
            }
        }

        /// <summary>Flat disc facing forward (+Z) from z0 (back) to z1 (front face): prints, badges, eyes; n = 2 round, higher = squarer.</summary>
        static void Disc(KlocekWearBuilder b, WearTone tone, float x, float y, float z0, float z1, float rx, float ry, int seg = 16, float n = 2f, WearJoint joint = WearJoint.Body)
        {
            b.Loft(joint, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(x, y, z0, 0f, 0f, n, 90f), KlocekWearBuilder.Ring(x, y, z0, rx, ry, n, 90f),
                KlocekWearBuilder.Ring(x, y, z1, rx, ry, n, 90f), KlocekWearBuilder.Ring(x, y, z1, 0f, 0f, n, 90f),
            });
        }

        /// <summary>
        /// Quilted (puffer) torso rings: <paramref name="count"/> puffs between the hem and the shoulders, each
        /// <paramref name="puff"/> proud of the seams, on a shell grown by <paramref name="g"/>.
        /// </summary>
        static List<TRing> PuffyTorsoRings(float hem, float g, int count, float puff)
        {
            float X = 0.224f + g, Z = 0.147f + g;
            var r = new List<TRing> { TR(hem + 0.02f, 0f, 0f), TR(hem, X - 0.02f, Z - 0.02f) };
            float top = 1.29f, step = (top - hem) / count;
            for (int i = 0; i < count; i++)
            {
                float y = hem + i * step;
                r.Add(TR(y + 0.004f, X - 0.004f, Z - 0.004f));
                r.Add(TR(y + step * 0.5f, X + puff, Z + puff));
            }
            r.Add(TR(top, X, Z));
            r.Add(TR(1.32f, X - 0.024f - g * 0.3f, Z - 0.014f - g * 0.3f, 5f));
            r.Add(TR(1.338f, 0.17f + g * 0.5f, 0.118f + g * 0.5f, 4f));
            r.Add(TR(1.325f, 0f, 0f));
            return r;
        }

        /// <summary>Quilted sleeve rings round the right arm from y0 (lower end) to y1 with <paramref name="count"/> puffs.</summary>
        static void PuffRings(List<TRing> list, float y0, float y1, int count, float r, float puff)
        {
            float step = (y1 - y0) / count;
            for (int i = 0; i < count; i++)
            {
                list.Add(AR(y0 + i * step + 0.003f, r - 0.003f));
                list.Add(AR(y0 + (i + 0.5f) * step, r + puff));
            }
            list.Add(AR(y1, r));
        }

        /// <summary>
        /// Coat skirt below the torso: a flared ring on the pelvis (y 0.70 down to <paramref name="y1"/>) and a panel
        /// round each thigh down to <paramref name="hem"/>, so the tails swing with the legs.
        /// </summary>
        static void CoatSkirt(KlocekWearBuilder b, WearTone tone, float y1 = 0.6f, float hem = 0.42f, float g = 0f)
        {
            b.Loft(Pelvis, tone, 24, new[]
            {
                TR(y1, 0.205f, 0.118f), TR(y1, 0.243f + g, 0.166f + g), TR(0.70f, 0.231f + g, 0.154f + g), TR(0.70f, 0.205f, 0.12f),
            });
            b.Loft(UpperLeg, tone, 12, new[]
            {
                TR(hem + 0.01f, 0.1f, 0.112f, 4f, 0.112f), TR(hem, 0.122f + g, 0.14f + g, 4f, 0.112f), TR(0.6f, 0.118f + g, 0.136f + g, 4f, 0.112f),
                TR(0.66f, 0.1f, 0.12f, 4f, 0.112f),
            }, true);
        }
    }
}
