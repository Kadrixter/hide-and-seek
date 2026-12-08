using System;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Shared shoe details: straps over a last or round a shaft, bands, heel blocks, a bare foot with toes.</summary>
    public static partial class KlocekWearCatalog
    {
        /// <summary>
        /// A flat strap across a last at <paramref name="z"/> from <paramref name="d0"/> to <paramref name="d1"/> degrees
        /// round it (0 = outer side, 90 = top, 180 = inner side), <paramref name="lift"/> off the surface.
        /// </summary>
        static void Strap(KlocekWearBuilder b, WearTone tone, Last l, float z, float halfW, float halfT = 0.0025f, float lift = 0.004f, float d0 = -15f, float d1 = 195f, int pts = 7, float lean = 0f)
        {
            var path = new Vector3[pts];
            for (int i = 0; i < pts; i++)
            {
                var p = l.Around(z, Mathf.Lerp(d0, d1, i / (pts - 1f)), lift);
                p.z += lean * (p.y - 0.06f);
                path[i] = p;
            }
            b.Tube(LowerLeg, tone, 4, new[] { halfT }, path, true, 1, halfW / halfT, 4f, Vector3.forward);
        }

        /// <summary>A flat strap round a shaft / the ankle at height y (rounded-box path round (cx, cz)), from a0 to a1 degrees (90 = front).</summary>
        static void Loop(KlocekWearBuilder b, WearTone tone, float cx, float cz, float rx, float rz, float y, float halfW, float halfT = 0.0025f, float a0 = -200f, float a1 = 20f, int pts = 11, float n = 4f)
        {
            var path = new Vector3[pts];
            for (int i = 0; i < pts; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (pts - 1f)) * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), n) + Mathf.Pow(Mathf.Abs(s), n), 1f / n);
                path[i] = V(cx + c / d * rx, y, cz + s / d * rz);
            }
            b.Tube(LowerLeg, tone, 4, new[] { halfT }, path, true, 1, halfW / halfT, 4f, Vector3.up);
        }

        /// <summary>A raised band round a shaft (from <see cref="Shaft"/>), y0..y1, <paramref name="grow"/> proud; its open edges sink into the shaft.</summary>
        static void Band(KlocekWearBuilder b, WearTone tone, Vector4 s, float y0, float y1, float grow = 0.004f, int seg = 14, float n = 4f)
        {
            b.Loft(LowerLeg, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(s.x, y0, s.y, s.z - 0.003f, s.w - 0.003f, n),
                KlocekWearBuilder.Ring(s.x, y0, s.y, s.z + grow, s.w + grow, n),
                KlocekWearBuilder.Ring(s.x, y1, s.y, s.z + grow, s.w + grow, n),
                KlocekWearBuilder.Ring(s.x, y1, s.y, s.z - 0.003f, s.w - 0.003f, n),
            }, true);
        }

        /// <summary>A heel block under the back of a sole: from the heel to <paramref name="front"/>, up to <paramref name="top"/>.</summary>
        static void HeelBlock(KlocekWearBuilder b, WearTone tone, Last sole, float front, float top, float grow = 0.003f)
        {
            var h = sole.Grow(grow, _ => top, _ => -0.0065f); // 2.5 mm under the sole: the two undersides never share a plane
            h.Toe = front;
            h.Taper = 0f;
            h.N = 8f;
            h.Stations = 6;
            h.Seg = 12;
            Foot(b, tone, h);
        }

        /// <summary>
        /// A bare foot over the base shoe (sandals, flip-flops): a skin last ending at z 0.18 and five toes in front of it.
        /// Returns the last (straps lie on it).
        /// </summary>
        static Last BareFoot(KlocekWearBuilder b)
        {
            var foot = LowLast(-0.004f, 0.05f, 3.4f);
            foot.Toe = 0.192f;
            foot.Taper = 0.04f;
            b.Plain();
            Foot(b, WearTone.Skin, foot);
            // Big toe on the inner side, the little one on the outer side.
            for (int i = 0; i < 5; i++)
            {
                float x = ShX - 0.078f + i * 0.04f + (i == 0 ? 0f : 0.006f), r = i == 0 ? 0.024f : 0.018f - i * 0.0015f;
                float z = 0.186f - i * i * 0.0016f;
                b.Ball(LowerLeg, WearTone.Skin, x, 0.022f + r * 0.45f, z, r, r * 0.9f, r * 1.1f, 6, 3, 2f, true);
            }
            return foot;
        }

        /// <summary>
        /// A toe cap over the front of a last from <paramref name="from"/> forward, <paramref name="grow"/> proud: its back
        /// edge is rounded like a real cap.
        /// </summary>
        static void ToeCap(KlocekWearBuilder b, WearTone tone, Last up, float from, float grow = 0.003f, Func<Vector3, Vector3> extra = null)
        {
            var c = up.Grow(grow, z => up.Top(z) + grow, z => up.Bot(z) - grow);
            c.Heel = from;
            c.HeelP = 2.6f;
            c.Stations = 7;
            Foot(b, tone, c, extra);
        }

        /// <summary>A fluffy fur roll round the top of a shaft (bottom ring <paramref name="s"/>, flare, top), <paramref name="h"/> tall.</summary>
        static void FurRoll(KlocekWearBuilder b, WearTone tone, Vector4 s, float flare, float top, float h = 0.05f, float puff = 0.018f, int seg = 16)
        {
            var r = ShaftAt(s, flare, top, top);
            Func<Vector3, Vector3> fluff = q =>
            {
                float a = Mathf.Atan2(q.z - r.y, q.x - r.x);
                float k = 1f + 0.05f * Mathf.Sin(a * 7f + q.y * 60f) + 0.03f * Mathf.Sin(a * 11f - q.y * 90f);
                return new Vector3(r.x + (q.x - r.x) * k, q.y + 0.003f * Mathf.Sin(a * 5f), r.y + (q.z - r.y) * k);
            };
            float y0 = top - h + 0.012f;
            b.Loft(LowerLeg, tone, seg, new[]
            {
                KlocekWearBuilder.Ring(r.x, y0, r.y, r.z - 0.004f, r.w - 0.004f, 4f),
                KlocekWearBuilder.Ring(r.x, y0 - 0.002f, r.y, r.z + puff * 0.7f, r.w + puff * 0.7f, 3.5f),
                KlocekWearBuilder.Ring(r.x, y0 + h * 0.45f, r.y, r.z + puff, r.w + puff, 3.5f),
                KlocekWearBuilder.Ring(r.x, top + 0.012f, r.y, r.z + puff * 0.6f, r.w + puff * 0.6f, 3.5f),
                KlocekWearBuilder.Ring(r.x, top + 0.016f, r.y, r.z - 0.006f, r.w - 0.006f, 4f),
                KlocekWearBuilder.Ring(r.x, top - 0.01f, r.y, r.z - 0.014f, r.w - 0.014f, 4f),
                KlocekWearBuilder.Ring(r.x, top - 0.01f, r.y, 0f, 0f, 4f),
            }, true, false, fluff);
        }
    }
}
