using System.Linq;
using UnityEngine;
using static HideAndSeek.Map.Editor.CarShapes;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Softer saloon body than the shared parked-car keys: flanks tucked under at the sill and curving in to the
    /// shoulder, a character line along the doors, a crowned bonnet and boot lid with rounded edges, corners rounded
    /// off in plan at both ends, a boot lid falling away to the tail and a rounder roof. The belt stays where the greenhouse sits.
    /// </summary>
    internal sealed partial class Sedan
    {
        protected override float RoofRound => 1.7f;
        protected override int[] SharpRings => new[] { BDeck1, BMax };

        protected override BodyKey[] BodyKeys() => ParkedBodyKeys().Select(Soften).ToArray();

        private BodyKey Soften(BodyKey q)
        {
            // corners rounded off in plan over the last half metre at each end
            float end = Mathf.Min(ZF - q.Z, q.Z - ZR);
            float plan = (q.Z < 0f ? 0.07f : 0.05f) * Mathf.Pow(Mathf.Clamp01(1f - end / 0.6f), 2f);
            q.WBot -= plan; q.WMax -= plan; q.WSh -= plan;
            // tuck under at the sill
            q.WBot = Mathf.Min(q.WBot, q.WMax - 0.05f);
            // the boot lid falls away a little towards the tail
            if (q.Z < GlassEndZ - 0.05f && q.YTop > DeckH - 0.03f)
            {
                float drop = 0.045f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GlassEndZ - 0.05f, ZR + 0.09f, q.Z));
                q.YTop -= drop; q.YSh -= drop;
            }
            bool deck = q.Z > ScreenZ + 0.05f || q.Z < GlassEndZ - 0.05f;
            if (deck)
            {
                // bonnet / boot lid: more tumblehome and a deeper crown, so the top edges round over
                q.WSh = Mathf.Min(q.WSh, q.WMax - 0.065f);
                q.YSh = Mathf.Max(q.YMax + 0.06f, Mathf.Min(q.YSh, q.YTop - 0.042f));
                q.Round = Mathf.Max(q.Round, 0.9f);
            }
            else
                q.WSh = Mathf.Min(q.WSh, q.WMax - 0.048f);
            // character line: the flank above the widest line is drawn in a little along the doors
            float mid = Mathf.Clamp01(1f - Mathf.Abs(q.Z - (ScreenZ + GlassEndZ) * 0.5f) / 1.9f);
            q.Concave = 0.008f * Mathf.SmoothStep(0f, 1f, mid * 1.6f);
            return q;
        }
    }
}
