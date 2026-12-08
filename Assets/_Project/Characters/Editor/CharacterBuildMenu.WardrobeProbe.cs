using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace HideAndSeek.Characters.Editor
{
    /// <summary>
    /// Clearance check of the Klocek 2.0 wardrobe poses and fidgets (<see cref="CharacterBuildMenu.RecordWardrobe"/>):
    /// every sampled frame measures how far the hands (box surface points), forearms and elbows (with the thickest
    /// sleeve) and the shoes (largest wardrobe shoe) are from the forbidden zones: the hat zone around the head (a
    /// 0.38 m cylinder from 1.40 m up + the night-vision goggles in front of the face) or the bare head, the torso in
    /// the down jacket, the hips, the legs in thick trousers, the floor, the other hand / shoe / leg. Negative = inside.
    /// </summary>
    public static partial class CharacterBuildMenu
    {
        sealed class WardProbe
        {
            public readonly struct Limit
            {
                public readonly float Tol;
                public readonly bool Info;
                public Limit(float tol, bool info = false) { Tol = tol; Info = info; }
            }

            public static readonly Dictionary<string, Limit> Limits = new Dictionary<string, Limit>
            {
                { "dlon-glowa", new Limit(0f) }, { "przedramie/lokiec-glowa", new Limit(0f) },
                { "dlon-tulow", new Limit(-0.01f) }, { "dlon-biodra", new Limit(-0.01f) }, { "dlon-nogi", new Limit(-0.01f) },
                { "przedramie-nogi", new Limit(-0.01f) }, { "dlon-dlon", new Limit(-0.005f) },
                { "but-podloga", new Limit(-0.003f) }, { "but-but", new Limit(0f) }, { "noga-noga", new Limit(0f) },
                { "przedramie-tulow(bok)", new Limit(-0.035f, true) }, { "lokiec-tulow(bok)", new Limit(-0.035f, true) },
            };

            readonly Dictionary<string, (float v, string where)> worst = new Dictionary<string, (float, string)>();
            readonly List<Vector3> prev = new List<Vector3>(), prev2 = new List<Vector3>();
            public float MaxJerk; public string JerkWhere = "";
            public float MaxStep;

            public void Note(string key, float v, string where)
            {
                if (!worst.TryGetValue(key, out var w) || v < w.v) worst[key] = (v, where);
            }

            /// <summary>Shoe / leg values only reported (the feet are the animator's own standing pose).</summary>
            public bool FeetInfo;

            public bool Pass(out string report)
            {
                var sb = new StringBuilder();
                bool ok = true;
                foreach (var kv in Limits)
                {
                    if (!worst.TryGetValue(kv.Key, out var w)) continue;
                    bool good = w.v >= kv.Value.Tol;
                    bool info = kv.Value.Info || (FeetInfo && (kv.Key.StartsWith("but") || kv.Key.StartsWith("noga")));
                    if (!info) ok &= good;
                    sb.Append($"    {kv.Key,-26} min {w.v * 100f,7:0.0} cm  (granica {kv.Value.Tol * 100f:0.0}){(good ? "" : info ? "  [info]" : "  <-- FAIL")}  @ {w.where}\n");
                }
                sb.Append($"    ciaglosc: max krok {MaxStep * 100f:0.0} cm/klatke, max 2. roznica {MaxJerk * 100f:0.00} cm @ {JerkWhere}\n");
                report = sb.ToString();
                return ok;
            }

            /// <summary>Second difference of the tracked points (a jump or a snap shows as a large value).</summary>
            public void Track(List<Vector3> pts, string where)
            {
                if (prev.Count == pts.Count && prev2.Count == pts.Count)
                    for (int i = 0; i < pts.Count; i++)
                    {
                        float j = (pts[i] - 2f * prev[i] + prev2[i]).magnitude;
                        if (j > MaxJerk) { MaxJerk = j; JerkWhere = where + " pkt " + i; }
                        MaxStep = Mathf.Max(MaxStep, (pts[i] - prev[i]).magnitude);
                    }
                prev2.Clear(); prev2.AddRange(prev);
                prev.Clear(); prev.AddRange(pts);
            }

            public void ResetTrack() { prev.Clear(); prev2.Clear(); }
        }

        // ------------------------------------------------------------------ geometry

        const float HatR = 0.38f, HatFrom = 1.40f - 1.35f; // head-local: the neck joint is at 1.35 m
        static readonly Vector3 GogglesC = new Vector3(0f, 0.24f, 0.30f), GogglesH = new Vector3(0.17f, 0.09f, 0.10f);
        static readonly Vector3 BareHeadC = new Vector3(0f, 0.2225f, 0.003f), BareHeadH = new Vector3(0.223f, 0.2275f, 0.206f);
        static readonly Vector3 TorsoC = new Vector3(0f, 0.325f, 0f), TorsoH = new Vector3(0.226f, 0.33f, 0.1485f);
        static readonly Vector3 PelvisC = new Vector3(0f, -0.04f, 0f), PelvisH = new Vector3(0.215f, 0.06f, 0.115f);
        static readonly Vector3 ThighH = new Vector3(0.115f, 0.17f, 0.12f), ShinH = new Vector3(0.115f, 0.15f, 0.12f);
        static readonly Vector3 ShoeH = new Vector3(0.12f, 0.065f, 0.16f);
        static Vector3 ThighC(int leg) => new Vector3(leg == 0 ? -0.0075f : 0.0075f, -0.175f, 0f);
        static Vector3 ShinC(int leg) => new Vector3(leg == 0 ? -0.0075f : 0.0075f, -0.1375f, 0f);
        static Vector3 ShoeC(int leg) => new Vector3(leg == 0 ? -0.0075f : 0.0075f, -0.3375f + 0.068f, 0.03f);

        static float BoxSd(Transform t, Vector3 c, Vector3 h, Vector3 world)
        {
            Vector3 q = t.InverseTransformPoint(world) - c;
            q = new Vector3(Mathf.Abs(q.x) - h.x, Mathf.Abs(q.y) - h.y, Mathf.Abs(q.z) - h.z);
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(Mathf.Max(q.x, Mathf.Max(q.y, q.z)), 0f);
        }

        static float HeadSd(BlockyCharacter c, bool hat, Vector3 world)
        {
            if (!hat) return BoxSd(c.Head, BareHeadC, BareHeadH, world);
            Vector3 h = c.Head.InverseTransformPoint(world);
            float dr = new Vector2(h.x, h.z).magnitude - HatR, dy = HatFrom - h.y;
            float cyl = dr <= 0f && dy <= 0f ? Mathf.Max(dr, dy) : new Vector2(Mathf.Max(dr, 0f), Mathf.Max(dy, 0f)).magnitude;
            return Mathf.Min(cyl, BoxSd(c.Head, GogglesC, GogglesH, world));
        }

        static float LegsSd(BlockyCharacter c, Vector3 w)
        {
            float d = float.MaxValue;
            for (int leg = 0; leg < 2; leg++)
            {
                d = Mathf.Min(d, BoxSd(leg == 0 ? c.HipRight : c.HipLeft, ThighC(leg), ThighH, w));
                d = Mathf.Min(d, BoxSd(leg == 0 ? c.KneeRight : c.KneeLeft, ShinC(leg), ShinH, w));
            }
            return d;
        }

        static readonly List<Vector3> handPts = new List<Vector3>(), tracked = new List<Vector3>();

        /// <summary>Hand box surface (3x3x3 grid minus the middle) of one arm, world space, with the arm shift of the look.</summary>
        static void HandPoints(BlockyCharacter c, int arm, List<Vector3> pts)
        {
            pts.Clear();
            var el = arm == 0 ? c.ElbowRight : c.ElbowLeft;
            Vector3 sh = c.ArmShiftWorld(arm);
            for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
            for (int z = -1; z <= 1; z++)
                if (x != 0 || y != 0 || z != 0) pts.Add(el.TransformPoint(new Vector3(0.07f * x, -0.2875f + 0.05f * y, 0.07f * z)) + sh);
        }

        /// <summary>Samples one frame: every clearance into <paramref name="pr"/>, the tracked points for the continuity check.</summary>
        static void ProbeFrame(BlockyCharacter c, bool hat, WardProbe pr, string where, bool feet = true)
        {
            tracked.Clear();
            for (int arm = 0; arm < 2; arm++)
            {
                var el = arm == 0 ? c.ElbowRight : c.ElbowLeft;
                Vector3 sh = c.ArmShiftWorld(arm);
                string side = arm == 0 ? "P" : "L";
                HandPoints(c, arm, handPts);
                var other = arm == 0 ? c.ElbowLeft : c.ElbowRight;
                Vector3 osh = c.ArmShiftWorld(1 - arm);
                foreach (var w in handPts)
                {
                    pr.Note("dlon-glowa", HeadSd(c, hat, w), where + " " + side);
                    pr.Note("dlon-tulow", BoxSd(c.Torso, TorsoC, TorsoH, w), where + " " + side);
                    pr.Note("dlon-biodra", BoxSd(c.Pelvis, PelvisC, PelvisH, w), where + " " + side);
                    pr.Note("dlon-nogi", LegsSd(c, w), where + " " + side);
                    pr.Note("dlon-dlon", BoxSd(other, new Vector3(0f, -0.2875f, 0f), new Vector3(0.07f, 0.05f, 0.07f), w - osh), where + " " + side);
                }
                Vector3 elbow = el.position + sh;
                pr.Note("przedramie/lokiec-glowa", HeadSd(c, hat, elbow) - 0.095f, where + " lokiec " + side);
                pr.Note("lokiec-tulow(bok)", BoxSd(c.Torso, TorsoC, TorsoH, elbow) - 0.066f, where + " " + side);
                for (int i = 1; i <= 5; i++)
                {
                    Vector3 f = el.TransformPoint(new Vector3(0f, -0.047f * i, 0f)) + sh;
                    pr.Note("przedramie/lokiec-glowa", HeadSd(c, hat, f) - 0.095f, where + " przedr " + side);
                    pr.Note("przedramie-nogi", LegsSd(c, f) - 0.095f, where + " " + side);
                    pr.Note("przedramie-tulow(bok)", BoxSd(c.Torso, TorsoC, TorsoH, f) - 0.07f, where + " " + side);
                }
                tracked.Add(el.TransformPoint(CharacterPose.HandLocal) + sh);
                tracked.Add(elbow);
            }
            for (int leg = 0; leg < 2; leg++)
            {
                var knee = leg == 0 ? c.KneeRight : c.KneeLeft;
                var oKnee = leg == 0 ? c.KneeLeft : c.KneeRight;
                string side = leg == 0 ? "P" : "L";
                for (int i = 0; i < 8; i++)
                {
                    var loc = ShoeC(leg) + Vector3.Scale(ShoeH, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                    Vector3 w = knee.TransformPoint(loc);
                    if (feet) pr.Note("but-podloga", w.y - c.transform.position.y, where + " " + side);
                    if (feet) pr.Note("but-but", BoxSd(oKnee, ShoeC(1 - leg), ShoeH, w), where + " " + side);
                    if (feet) pr.Note("noga-noga", BoxSd(oKnee, ShinC(1 - leg), ShinH, w), where + " but " + side);
                }
                for (int i = 0; i <= 4; i++)
                {
                    Vector3 w = knee.TransformPoint(new Vector3(leg == 0 ? -0.1225f : 0.1225f, -0.07f * i, 0f));
                    if (feet) pr.Note("noga-noga", BoxSd(oKnee, ShinC(1 - leg), ShinH, w), where + " lydka " + side);
                }
                tracked.Add(knee.TransformPoint(ShoeC(leg)));
            }
            tracked.Add(c.Head.TransformPoint(new Vector3(0f, 0.66f, 0f))); // top of the dummy hat
            tracked.Add(c.Head.TransformPoint(new Vector3(0f, 0.24f, 0.40f))); // front of the goggles
            pr.Track(tracked, where);
        }

        /// <summary>Points watched by the stillness check (hands, elbows, shoes, hat top, goggles).</summary>
        static List<Vector3> TrackedNow => tracked;
    }
}
