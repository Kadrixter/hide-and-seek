using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Body shape of the minibus. Car space: origin on the ground between the axles, +Z forward, +X right, metres.
    /// A long-nose van of the nineties (5.0 m body, 3.2 m wheelbase, 2.0 m wide, 2.05 m tall): short sloping hood,
    /// a windscreen raked from the front axle, a long flat roof, a near-vertical tailgate; front doors on both sides,
    /// a sliding door on the right, fixed windows on the left. The silhouette comes from key curves along z; every
    /// cross-section has fixed ring indices so panels, doors and windows can be addressed.
    /// </summary>
    public static partial class VanModel
    {
        // ---- body ends (the bumpers are separate and stick out further)
        public const float ZF = 2.48f, ZR = -2.48f, ZNose = ZF;
        public const float BumperF = 2.58f, BumperR = -2.58f;
        // ---- hood, windscreen, roof
        public const float ZCowlF = 1.66f, ZCowl = 1.58f, ZRoofF = 0.86f, ZRoofR = -2.3f;
        // ---- doors and pillars (z of the edges)
        public const float ZDoorF = 1.6f, ZAGlass = 1.4f, ZDoorR = 0.48f, ZBpR = 0.36f;
        public const float ZSlideF = 0.34f, ZSlideR = -0.98f, ZCpR = -1.1f, ZDivF = -1.7f, ZDivR = -1.78f, ZDpF = -2.28f;
        /// <summary>Door frames round the glass (front door rear, sliding door both ends).</summary>
        public const float FrameW = 0.07f;

        // ---- wheels / arches
        public const float WheelR = 0.34f, WheelW = 0.215f, TrackX = 0.86f, AxleF = 1.6f, AxleR = -1.6f, ArchR = 0.42f;
        public const float HalfW = 1.0f;

        // ---- inside
        /// <summary>The floor and the seats came down with the roof so the blocky heads still clear the headliner.</summary>
        public const float SeatDrop = 0.1f;
        public const float YFloor = 0.5f - SeatDrop, ZDash = 1.5f, ZInR = -2.42f;

        // ---- ring indices of a half section
        internal const int RBC = 0, RWI = 1, RWT = 2, RLip = 3, RRk = 4, RLow = 5, RMax = 6, RSh = 7, RGB = 8, RGM = 9, RGT = 10, RRE = 11, RRM = 12, RC = 13;

        static readonly Vector2[] KW =
        {
            new(ZR, 0.955f), new(-2.44f, 0.985f), new(-2.36f, 0.998f), new(-2.2f, HalfW), new(2.1f, HalfW), new(2.3f, 0.99f),
            new(2.4f, 0.97f), new(2.45f, 0.95f), new(ZF, 0.925f),
        };
        static readonly Vector2[] KBot =
        {
            new(ZR, 0.4f), new(-2.4f, 0.33f), new(-2.25f, 0.3f), new(2.25f, 0.3f), new(2.4f, 0.33f), new(ZF, 0.38f),
        };
        static readonly Vector2[] KBelt =
        {
            new(ZR, 1.1f), new(-2.4f, 1.115f), new(-2.2f, 1.12f), new(ZCowl, 1.12f), new(1.75f, 1.09f), new(2.0f, 1.03f),
            new(2.25f, 0.97f), new(2.4f, 0.93f), new(ZF, 0.9f),
        };
        /// <summary>Centre line: tailgate top, roof, windscreen, cowl, hood.</summary>
        static readonly Vector2[] KRoof =
        {
            new(ZR, 1.88f), new(-2.46f, 1.93f), new(-2.42f, 1.975f), new(-2.36f, 2.01f), new(ZRoofR, 2.025f), new(-1.0f, 2.045f),
            new(0.2f, 2.042f), new(0.6f, 2.03f), new(ZRoofF, 1.995f), new(0.95f, 1.9f), new(1.1f, 1.73f), new(1.3f, 1.5f),
            new(1.45f, 1.32f), new(1.53f, 1.21f), new(ZCowl, 1.15f), new(ZCowlF, 1.13f), new(1.8f, 1.11f), new(2.0f, 1.07f),
            new(2.2f, 1.02f), new(2.35f, 0.985f), new(2.44f, 0.955f), new(ZF, 0.93f),
        };
        static readonly Vector2[] KRoofW =
        {
            new(ZR, 0.8f), new(-2.4f, 0.86f), new(-2.3f, 0.885f), new(0.5f, 0.885f), new(ZRoofF, 0.88f), new(1.0f, 0.86f),
            new(ZCowl, 0.84f), new(2.0f, 0.84f), new(2.4f, 0.82f), new(ZF, 0.8f),
        };
        static readonly float[] Arches = { AxleF, AxleR };

        internal static float W(float z) => Smooth(KW, z);
        internal static float YBot(float z) => Smooth(KBot, z);
        internal static float YBelt(float z) => Smooth(KBelt, z);
        /// <summary>How much the roof was brought down from the first cut (the van looked too tall); fades out down the windscreen.</summary>
        public const float RoofDrop = 0.08f;
        internal static float YRoof(float z) => Mathf.Max(Smooth(KRoof, z) - RoofDrop * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ZRoofF, 1.32f, z))), YBelt(z) + 0.004f);
        internal static float RoofW(float z) => Smooth(KRoofW, z);
        /// <summary>Height of the headliner over the centre line at z (inside the cabin).</summary>
        public static float RoofInside(float z) => YRoof(z) - 0.06f;

        /// <summary>Top of the wheel opening at z (-inf outside the arches).</summary>
        internal static float ArchTop(float z)
        {
            float best = float.NegativeInfinity;
            foreach (float a in Arches)
            {
                float d = z - a;
                if (Mathf.Abs(d) < ArchR) best = Mathf.Max(best, WheelR + Mathf.Sqrt(ArchR * ArchR - d * d));
            }
            return best;
        }

        /// <summary>Stations that must exist exactly (panel and door edges).</summary>
        static readonly float[] Breaks =
        {
            ZCowlF, ZCowl, ZRoofF, ZRoofR, ZDoorF, ZAGlass, ZDoorR, ZDoorR + FrameW, ZBpR, ZSlideF, ZSlideF - FrameW,
            ZSlideR, ZSlideR + FrameW, ZCpR, ZDivF, ZDivR, ZDpF, ZDash, ZInR, -2.46f, -2.42f, -2.36f, 2.4f, 2.44f,
        };

        internal static VanLoft BuildLoft()
        {
            var zs = new List<float>();
            const float step = 0.06f;
            int n = Mathf.CeilToInt((ZF - ZR) / step);
            for (int i = 0; i <= n; i++) zs.Add(Mathf.Lerp(ZR, ZF, i / (float)n));
            var breaks = new List<float>(Breaks) { ZR + 0.012f, ZF - 0.012f, ZR + 0.03f, ZF - 0.03f };
            foreach (float a in Arches)
            {
                breaks.Add(a - ArchR - 0.004f); breaks.Add(a - ArchR + 0.004f);
                breaks.Add(a + ArchR - 0.004f); breaks.Add(a + ArchR + 0.004f);
                for (int k = -9; k <= 9; k++) breaks.Add(a + ArchR * k / 10f);
            }
            foreach (float b in breaks) if (b > ZR && b < ZF) zs.Add(b);
            zs.Sort();
            var clean = new List<float>();
            foreach (float z in zs)
            {
                if (clean.Count == 0 || z - clean[clean.Count - 1] > 0.006f) clean.Add(z);
                else if (System.Array.IndexOf(Breaks, z) >= 0) clean[clean.Count - 1] = z; // an exact edge wins over a grid station
            }
            var secs = new List<Vector2[]>();
            foreach (float z in clean) secs.Add(Section(z));
            var loft = new VanLoft(clean, secs);
            foreach (int r in new[] { RWI, RWT, RLip, RBC + 1, RGB }) loft.SharpRing.Add(r);
            loft.Prepare();
            return loft;
        }

        /// <summary>Half cross-section at z, bottom centre -&gt; top centre (fixed ring indices).</summary>
        static Vector2[] Section(float z)
        {
            float w = W(z), yb = YBot(z), yBelt = YBelt(z), yRoof = YRoof(z), wr = Mathf.Min(RoofW(z), w - 0.06f);
            float aY = ArchTop(z);
            bool arch = aY > yb + 0.002f;
            var p = new Vector2[14];
            float wellX = w - 0.3f;
            p[RBC] = new Vector2(0f, yb);
            p[RWI] = new Vector2(wellX, yb);
            if (arch)
            {
                p[RWT] = new Vector2(wellX, aY);
                p[RLip] = new Vector2(w - 0.008f, aY);
                p[RRk] = new Vector2(w - 0.001f, aY + 0.014f);
            }
            else
            {
                p[RWT] = new Vector2(wellX, yb);
                p[RLip] = new Vector2(w - 0.035f, yb + 0.002f);
                p[RRk] = new Vector2(w - 0.007f, yb + 0.03f);
                aY = yb;
            }
            float ySh = yBelt - 0.03f;
            float yLow = Mathf.Min(Mathf.Max(Mathf.Lerp(yb, yBelt, 0.24f), aY + 0.03f), ySh - 0.06f);
            float yMax = Mathf.Min(Mathf.Max(Mathf.Lerp(yb, yBelt, 0.62f), aY + 0.06f), ySh - 0.025f);
            yLow = Mathf.Max(yLow, p[RRk].y + 0.005f);
            yMax = Mathf.Max(yMax, yLow + 0.005f);
            ySh = Mathf.Max(ySh, yMax + 0.005f);
            // a flat flank with a faint crease at the middle and a little tuck under at the sill
            p[RLow] = new Vector2(w - 0.004f, yLow);
            p[RMax] = new Vector2(w, yMax);
            p[RSh] = new Vector2(w - 0.003f, ySh);

            float h = Mathf.Max(yRoof - yBelt, 0.004f);
            float f = Mathf.Clamp01(h / 0.35f);
            float wb = w - 0.018f - 0.01f * (1f - f);
            p[RGB] = new Vector2(wb, yBelt + 0.006f * f + 0.002f);
            var gt = new Vector2(Mathf.Min(wr + 0.05f * f + 0.02f, wb - 0.006f), yRoof - Mathf.Min(0.085f, h * 0.2f));
            p[RGM] = new Vector2(Mathf.Lerp(p[RGB].x, gt.x, 0.5f) + 0.006f * f, Mathf.Lerp(p[RGB].y, gt.y, 0.5f));
            p[RGT] = gt;
            p[RRE] = new Vector2(wr + 0.012f * f, yRoof - Mathf.Min(0.02f, h * 0.04f));
            p[RRM] = new Vector2(wr * 0.55f, yRoof - 0.004f);
            p[RC] = new Vector2(0f, yRoof);
            for (int i = RGB; i <= RC; i++) p[i].y = Mathf.Max(p[i].y, p[i - 1].y + 0.0005f * (i <= RGT ? 1f : 0f));
            // Hood: one smooth crown from the fender line to the centre.
            if (z > ZCowl - 0.03f)
            {
                float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ZCowl - 0.03f, ZCowlF + 0.06f, z));
                float y0 = p[RGB].y, rise = Mathf.Max(0f, yRoof - y0);
                for (int i = RGM; i <= RC; i++)
                {
                    float kx = (RC - i) / (float)(RC - RGB);
                    var hood = new Vector2(p[RGB].x * kx, y0 + rise * (1f - Mathf.Pow(kx, 2.2f)));
                    p[i] = Vector2.Lerp(p[i], hood, t);
                }
            }
            return p;
        }

        // ================================================================ curves

        /// <summary>Monotone cubic (Fritsch-Carlson) through the keys - smooth without overshoot.</summary>
        static float Smooth(Vector2[] k, float x)
        {
            int n = k.Length;
            if (x <= k[0].x) return k[0].y;
            if (x >= k[n - 1].x) return k[n - 1].y;
            int i = 0;
            while (i < n - 2 && x > k[i + 1].x) i++;
            float Slope(int a) => (k[a + 1].y - k[a].y) / (k[a + 1].x - k[a].x);
            float Tan(int a)
            {
                if (a == 0) return Slope(0);
                if (a == n - 1) return Slope(n - 2);
                float s0 = Slope(a - 1), s1 = Slope(a);
                if (s0 * s1 <= 0f) return 0f;
                return 2f / (1f / s0 + 1f / s1);
            }
            float hx = k[i + 1].x - k[i].x, t = (x - k[i].x) / hx;
            float t2 = t * t, t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * k[i].y + (t3 - 2f * t2 + t) * hx * Tan(i) +
                   (-2f * t3 + 3f * t2) * k[i + 1].y + (t3 - t2) * hx * Tan(i + 1);
        }
    }
}
