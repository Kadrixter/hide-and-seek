using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static HideAndSeek.Map.Editor.CarShapes;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Van body: the upper body sits flush on the lower one (no shoulder ledge), a painted band runs between the side
    /// glass and the generously rounded, crowned roof, the windscreen rakes straight and rolls into the roof, and the
    /// tail is one near-vertical wall (rounded corners in plan) with two rear door windows in a painted frame.
    /// </summary>
    internal sealed partial class Van
    {
        /// <summary>Rear face: roof edge, top and bottom of the rear door glass, base (z).</summary>
        private float RearRoofZ => ZR + 0.14f;
        private float RearGlassTopZ => ZR + 0.125f;
        private float RearGlassBotZ => ZR + 0.108f;
        private float RearGlassTopY => RoofH - 0.2f;
        private float RearGlassBotY => Belt + 0.07f;

        protected override float SideFullness => 0.2f;
        protected override float RoofRound => 2.5f;
        protected override float CabinFrame => 0.13f;

        protected override BodyKey[] BodyKeys()
        {
            float s = Sill, w = W, ym = Sill + 0.37f;
            // front half of the shared keys, own tail: the load floor stays low (tub) right to the rear doors
            var k = ParkedBodyKeys().Where(q => q.Z > RearAxle + 0.2f).Select(q =>
            {
                // nose corners rounded off in plan, flanks tucked under at the sill
                float plan = 0.045f * Mathf.Pow(Mathf.Clamp01(1f - (ZF - q.Z) / 0.6f), 2f);
                q.WBot = Mathf.Min(q.WBot - plan, q.WMax - plan - 0.03f); q.WMax -= plan; q.WSh -= plan;
                return q;
            }).ToList();
            k.Add(K(RearAxle + 0.1f, s, w - 0.015f, w, ym, w - 0.03f, Belt - 0.01f, Belt, 1f));
            k.Add(K(ZR + 0.3f, s + 0.01f, w - 0.018f, w - 0.004f, ym, w - 0.034f, Belt - 0.01f, Belt, 1f));
            k.Add(K(ZR + 0.17f, s + 0.03f, w - 0.036f, w - 0.022f, ym, w - 0.052f, Belt - 0.01f, Belt, 1f));
            k.Add(K(ZR + 0.1f, s + 0.05f, w - 0.07f, w - 0.056f, ym, w - 0.086f, Belt - 0.012f, Belt - 0.002f, 0f, 0.7f));
            k.Add(K(ZR + 0.065f, s + 0.07f, w - 0.1f, w - 0.086f, ym, w - 0.12f, Bump + 0.08f, Bump + 0.09f, 0f, 0.8f));
            k.Add(K(ZR + 0.03f, s + 0.1f, w - 0.14f, w - 0.125f, ym, w - 0.18f, Bump, Bump + 0.01f, 0f, 1f));
            k.Add(K(ZR, s + 0.15f, w - 0.2f, w - 0.19f, s + 0.3f, w - 0.24f, Bump - 0.06f, Bump - 0.05f, 0f, 1f));
            var sorted = k.OrderByDescending(q => q.Z).ToList();
            var outList = new List<BodyKey>();
            foreach (var q in sorted)
                if (outList.Count == 0 || outList[outList.Count - 1].Z - q.Z > 0.006f) outList.Add(q);
            return outList.ToArray();
        }

        protected override CabinKey[] CabinKeys()
        {
            // belt flush with the body shoulder, a little tumblehome up to the roof
            float wb = W - 0.04f, wr = wb - Tumble;
            return new[]
            {
                new CabinKey(ScreenZ, Cowl, wb - 0.06f, Cowl, wr - 0.1f),
                new CabinKey(1.2f, Belt, wb - 0.02f, 1.555f, wr - 0.05f),
                new CabinKey(0.95f, Belt, wb - 0.005f, 1.865f, wr - 0.018f),
                new CabinKey(RoofFrontZ, Belt, wb, RoofH - 0.01f, wr),
                new CabinKey(-0.8f, Belt, wb, RoofH, wr),
                new CabinKey(ZR + 0.45f, Belt, wb, RoofH - 0.004f, wr),
                new CabinKey(ZR + 0.22f, Belt, wb - 0.02f, RoofH - 0.018f, wr - 0.03f),
                new CabinKey(RearRoofZ, Belt, wb - 0.045f, RoofH - 0.06f, wr - 0.07f),
                new CabinKey(RearGlassTopZ, Belt, wb - 0.05f, RearGlassTopY, wr - 0.08f),
                new CabinKey(RearGlassBotZ, Belt, wb - 0.054f, RearGlassBotY, wr - 0.086f),
                new CabinKey(GlassEndZ, Belt, wb - 0.056f, Belt + 0.006f, wr - 0.09f),
            };
        }

        /// <summary>Painted band over the side glass; the rear wall is paint with the door glass in its middle band.</summary>
        protected override Material CabinMat(int seg, float z)
        {
            if (seg == CGlassTop) return Paint;
            if (seg >= CRoofEdge && z < RearRoofZ) return z > RearGlassBotZ && z < RearGlassTopZ ? Glass : Paint;
            return base.CabinMat(seg, z);
        }

        /// <summary>Crisp edge where the top of the tail wall meets the load bay floor dropping inside (no smoothed normals
        /// across the fold: they darkened the top of the tail).</summary>
        protected override void ShapeBody()
        {
            base.ShapeBody();
            for (int j = 0; j < Body.Stations; j++)
                if (Mathf.Abs(Body.Z[j] - (ZR + 0.1f)) < 0.004f) Body.SharpStation.Add(j);
        }

        protected override void Details()
        {
            base.Details();
            float glassEnd = Cargo ? BPillar - 0.045f : DPillar;
            // dark rubber seal along the top of the side glass
            GlassOverlay(glassEnd, ScreenZ - 0.05f, t => new Vector2(0.955f, 1f), Trim, 24);
            foreach (float s in new[] { -1f, 1f })
            {
                // sliding door rail on the rear quarter, just under the window line
                SideBand(s, ZR + 0.32f, RearDoorZ - 0.03f, Belt - 0.055f, Belt - 0.03f, 0.007f, Plastic);
                if (!Cargo) continue;
                // the doors' shut lines carry on up the plain panel to the top of the door
                float top = GlassY(BPillar).y;
                foreach (float z in new[] { BPillar - 0.06f, RearDoorZ })
                    Cabin.PatchY(Mb, s, z - 0.0025f, z + 0.0025f, t => new Vector2(Belt + 0.004f, top), CBelt, CFrame, 0.0012f, Seam, 1, 8);
                Cabin.PatchY(Mb, s, RearDoorZ, BPillar - 0.06f, t => new Vector2(top - 0.0025f, top + 0.0025f), CBelt, CFrame, 0.0012f, Seam, 12, 1);
            }
        }

        /// <summary>Split rear doors: the shut line from the bumper to the roof, a painted mullion between the two windows.</summary>
        protected override void RearExtras()
        {
            Body.ProjectedPatch(Mb, CarLoft.RectAt(0.0025f, (Bump + Belt) * 0.5f, 0.005f, Belt - Bump - 0.04f, 0.001f), -1f, 1f, 0.0015f, Seam, 2, 0.2f);
            float zc = (RearGlassBotZ + RearGlassTopZ) * 0.5f, depth = RearGlassTopZ - RearGlassBotZ + 0.016f;
            float y0 = RearGlassBotY - 0.01f, y1 = RearGlassTopY + 0.05f;
            Mb.Box(new Vector3(0f, (y0 + y1) * 0.5f, zc), new Vector3(0.07f, y1 - y0, depth), Paint);
            Mb.Box(new Vector3(0f, (Belt + RoofH - 0.07f) * 0.5f, zc), new Vector3(0.005f, RoofH - 0.07f - Belt, depth + 0.004f), Seam);
        }
    }
}
