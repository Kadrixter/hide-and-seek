using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Light cloth for the part of a wearable on <see cref="WearJoint.Flap"/> (apron skirt, robe skirt). The cloth is a
    /// small grid of strands (round the legs or across the front) by <see cref="Levels"/> rows; every point only moves
    /// out along its strand's direction. Each frame the point is hung below the one above and pushed out of the leg
    /// boxes (that is its floor), a damped spring lets it fall back to the floor, a rising floor throws it on a little
    /// (the hem flies up after a kick and settles), movement makes it trail, and a slow ripple runs along the hem. The
    /// mesh (an own copy) is bent to the grid; pushing a row out also lifts it, as cloth of a fixed length would.
    /// Costs a few hundred box tests and one small vertex upload per drawn cloth and frame, nothing while it rests.
    /// </summary>
    public sealed class KlocekWearFlapSim
    {
        /// <summary>Rows of the grid below the line the cloth hangs from (the meshes have a ring of vertices at each).</summary>
        public const int Levels = 6;
        const int Rows = Levels + 1, RingStrands = 24, ArcStrands = 21, PanelStrands = 7;
        /// <summary>The cloth stays this far off the leg boxes (room for trousers).</summary>
        const float Margin = 0.025f;
        // Heavy, calm cloth: it follows the leg, overshoots a little and is back at rest in about half a second.
        const float Spring = 110f, Damp = 12f, Carry = 0.22f, Loose = 0.22f, Tent = 0.8f;
        /// <summary>Furthest a point goes out (a crouched knee lifts the front of a skirt like a tent).</summary>
        const float MaxOut = 0.6f;
        /// <summary>How high a pushed top row rises (to just over a level thigh).</summary>
        const float LapLift = 0.11f;

        struct LegBox
        {
            public Vector3 C, H;
        }

        // Thigh, shin and shoe of the right leg, then of the left, each in the space of the joint it hangs on.
        static readonly LegBox[] Boxes = MakeBoxes();

        static LegBox[] MakeBoxes()
        {
            var r = new LegBox[6];
            var src = new[] { (KlocekShape.UpperLeg, KlocekShape.HipJoint), (KlocekShape.LowerLeg, KlocekShape.KneeJoint), (KlocekShape.Shoe, KlocekShape.KneeJoint) };
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = src[i].Item1.Center - src[i].Item2, h = src[i].Item1.Size * 0.5f + Vector3.one * Margin;
                r[i] = new LegBox { C = c, H = h };
                r[i + 3] = new LegBox { C = new Vector3(-c.x, c.y, c.z), H = h };
            }
            return r;
        }

        readonly WearFlap spec;
        readonly int strands;
        /// <summary>Ring all round (strand 0 next to the last one); false = a panel or an open arc.</summary>
        readonly bool closed;
        readonly float arcFrom, arcSpan;
        readonly float seg;
        readonly Vector3[] rest, restNormal, pos, nrm, dirV, strandDir, sample;
        readonly float[] vertU, vertL, offset, speed, floorAt, need, spread, shown, lift, slope, sent, sentLift;
        readonly Matrix4x4[] toBox = new Matrix4x4[6];
        Vector3 lastPos, vel;
        bool hasLast;
        float clock;

        /// <summary>The bent copy of the wearable's mesh (destroy it with the renderer).</summary>
        public Mesh Mesh { get; }
        /// <summary>Bounds of the cloth hanging at rest (the mesh's own bounds leave room for its swing).</summary>
        public Bounds RestBounds { get; }

        public KlocekWearFlapSim(WearFlap flap, Mesh source)
        {
            spec = flap;
            bool arc = flap.Ring && flap.ArcTo > flap.ArcFrom;
            closed = flap.Ring && !arc;
            strands = !flap.Ring ? PanelStrands : arc ? ArcStrands : RingStrands;
            arcFrom = arc ? flap.ArcFrom * Mathf.Deg2Rad : 0f;
            arcSpan = arc ? (flap.ArcTo - flap.ArcFrom) * Mathf.Deg2Rad : Mathf.PI * 2f;
            Vector3 o = KlocekWearBuilder.Origin(WearJoint.Flap);
            float top = flap.Top - o.y, height = Mathf.Max(0.02f, flap.Top - flap.Bottom);
            seg = height / Levels;

            Mesh = Object.Instantiate(source);
            Mesh.name = source.name + "_Bent";
            Mesh.hideFlags = HideFlags.DontSave;
            Mesh.MarkDynamic();
            rest = Mesh.vertices;
            restNormal = Mesh.normals;
            int n = rest.Length;
            pos = new Vector3[n];
            nrm = new Vector3[n];
            dirV = new Vector3[n];
            vertU = new float[n];
            vertL = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = Mathf.Clamp01((top - rest[i].y) / height);
                // Above the line it hangs from (the lap ring at the waist, hidden in the body): never moves.
                vertL[i] = rest[i].y > top + 0.005f ? -1f : t * Levels;
                if (flap.Ring)
                {
                    float a = Mathf.Atan2((rest[i].z - flap.CenterZ) / Mathf.Lerp(flap.TopZ, flap.BottomZ, t), rest[i].x / Mathf.Lerp(flap.TopX, flap.BottomX, t));
                    vertU[i] = closed ? Mathf.Repeat(a / (Mathf.PI * 2f), 1f) * strands
                        // Open arc: angle from its first strand (a little before it still counts as its edge).
                        : Mathf.Clamp(Mathf.Repeat(a - arcFrom + 0.3f, Mathf.PI * 2f) - 0.3f, 0f, arcSpan) / arcSpan * (strands - 1);
                    dirV[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                }
                else
                {
                    float hw = Mathf.Max(0.01f, Mathf.Lerp(flap.TopX, flap.BottomX, t));
                    vertU[i] = Mathf.Clamp01((rest[i].x / hw + 1f) * 0.5f) * (strands - 1);
                    dirV[i] = Vector3.forward;
                }
            }
            var b = Mesh.bounds;
            RestBounds = b;
            b.Expand(new Vector3(1f, 0.5f, 1f)); // the cloth never leaves this: no bounds to recalculate
            Mesh.bounds = b;

            strandDir = new Vector3[strands];
            sample = new Vector3[strands * Rows];
            for (int k = 0; k < strands; k++)
            {
                float a = closed ? k * Mathf.PI * 2f / strands : arcFrom + arcSpan * k / (strands - 1), c = Mathf.Cos(a), s = Mathf.Sin(a);
                strandDir[k] = flap.Ring ? new Vector3(c, 0f, s) : Vector3.forward;
                for (int l = 0; l < Rows; l++)
                {
                    float t = l / (float)Levels, y = top - l * seg;
                    float x = Mathf.Lerp(flap.TopX, flap.BottomX, t), z = Mathf.Lerp(flap.TopZ, flap.BottomZ, t);
                    if (flap.Ring)
                    {
                        float e = Mathf.Max(flap.N, 1f);
                        float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), e) + Mathf.Pow(Mathf.Abs(s), e), 1f / e);
                        sample[k * Rows + l] = new Vector3(c * x / d, y, flap.CenterZ + s * z / d);
                    }
                    else sample[k * Rows + l] = new Vector3(x * (2f * k / (strands - 1) - 1f), y, z);
                }
            }
            int cells = strands * Rows;
            offset = new float[cells];
            speed = new float[cells];
            floorAt = new float[cells];
            shown = new float[cells];
            lift = new float[cells];
            need = new float[cells];
            slope = new float[cells];
            spread = new float[strands];
            sent = new float[cells];
            sentLift = new float[cells];
            for (int i = 0; i < cells; i++) sent[i] = -1f;
        }

        /// <summary>How far a point must move along <paramref name="n"/> to be outside every leg box.</summary>
        float Exit(Vector3 p, Vector3 n, bool right, bool left)
        {
            float total = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                float best = 0f;
                for (int b = 0; b < 6; b++)
                {
                    if (b < 3 ? !right : !left) continue;
                    Vector3 q = toBox[b].MultiplyPoint3x4(p) - Boxes[b].C, h = Boxes[b].H;
                    if (Mathf.Abs(q.x) >= h.x || Mathf.Abs(q.y) >= h.y || Mathf.Abs(q.z) >= h.z) continue;
                    Vector3 d = toBox[b].MultiplyVector(n);
                    float s = float.MaxValue;
                    if (Mathf.Abs(d.x) > 1e-4f) s = Mathf.Min(s, ((d.x > 0f ? h.x : -h.x) - q.x) / d.x);
                    if (Mathf.Abs(d.y) > 1e-4f) s = Mathf.Min(s, ((d.y > 0f ? h.y : -h.y) - q.y) / d.y);
                    if (Mathf.Abs(d.z) > 1e-4f) s = Mathf.Min(s, ((d.z > 0f ? h.z : -h.z) - q.z) / d.z);
                    if (s < 1f) best = Mathf.Max(best, s);
                }
                if (best <= 0f) break;
                total += best + 0.0005f;
                p += n * (best + 0.0005f);
            }
            return total;
        }

        /// <summary>
        /// One frame: <paramref name="flap"/> = the transform the mesh hangs on, then the hip and knee joints of both
        /// legs (a leg that is gone pushes nothing). <paramref name="settle"/> = no motion, the cloth lies where it
        /// comes to rest in this pose (previews). <paramref name="groundY"/> = world height of the floor under the
        /// wearer: a hem that would sink into it is gathered up instead.
        /// </summary>
        public void Simulate(Transform flap, Transform hipR, Transform kneeR, Transform hipL, Transform kneeL, float dt, bool settle = false, bool right = true, bool left = true, float groundY = float.NegativeInfinity)
        {
            Matrix4x4 l2w = flap.localToWorldMatrix;
            toBox[0] = hipR.worldToLocalMatrix * l2w;
            toBox[1] = toBox[2] = kneeR.worldToLocalMatrix * l2w;
            toBox[3] = hipL.worldToLocalMatrix * l2w;
            toBox[4] = toBox[5] = kneeL.worldToLocalMatrix * l2w;
            dt = Mathf.Clamp(dt, 0.001f, 0.05f);

            Vector3 at = flap.position;
            Vector3 v = hasLast && !settle ? (at - lastPos) / dt : Vector3.zero;
            if (v.sqrMagnitude > 144f) v = Vector3.zero; // a teleport, not a run
            lastPos = at;
            hasLast = true;
            vel = settle ? Vector3.zero : Vector3.Lerp(vel, flap.InverseTransformDirection(v), 1f - Mathf.Exp(-10f * dt));
            Vector3 down = flap.InverseTransformDirection(Vector3.down);
            float downY = Mathf.Max(0.35f, -down.y);
            float pace = Mathf.Clamp01(vel.magnitude / 4f);
            clock += dt * (1f + pace);

            // 1. Where the legs leave room: every point hangs below the one above and is pushed out of the leg boxes.
            // Half way between two rows is tested too: the straight cloth between them must clear a knee corner there.
            for (int k = 0; k < strands; k++)
            {
                Vector3 n = strandDir[k];
                // The top row hangs inside the hem of the body, but a knee lifted to the hips (crouching, a jump)
                // comes out in front of it: then the cloth goes out over the knee from the top (it is lifted by it).
                float hang = need[k * Rows] = Mathf.Min(Exit(sample[k * Rows], n, right, left), MaxOut);
                for (int l = 1; l < Rows; l++)
                {
                    int i = k * Rows + l;
                    Vector3 mid = (sample[i] + sample[i - 1]) * 0.5f;
                    float m = hang + Exit(mid + n * hang, n, right, left);
                    float here = hang + Exit(sample[i] + n * hang, n, right, left);
                    here = Mathf.Max(here, 2f * m - hang);
                    if (here > hang) here = Mathf.Max(here, here + Exit(sample[i] + n * here, n, right, left)); // the far side of a box
                    hang = need[i] = Mathf.Min(here, MaxOut);
                }
            }
            // The cloth is one piece: a pushed strand takes its neighbours most of the way (a tent round the knee, no
            // chord between two strands cutting into its corner), those theirs a little less.
            for (int pass = 0; pass < 3; pass++)
            for (int l = 0; l < Rows; l++)
            {
                for (int k = 0; k < strands; k++) spread[k] = need[k * Rows + l];
                for (int k = 0; k < strands; k++)
                {
                    float a = closed ? spread[(k + strands - 1) % strands] : spread[Mathf.Max(k - 1, 0)];
                    float c = closed ? spread[(k + 1) % strands] : spread[Mathf.Min(k + 1, strands - 1)];
                    need[k * Rows + l] = Mathf.Max(spread[k], Mathf.Max(a, c) * Tent);
                }
            }

            // 2. Motion: a floor that rises carries the cloth along and throws it on a little; above the floor a
            // damped spring lets it fall back. It also hangs towards the ground and trails behind the movement.
            for (int k = 0; k < strands; k++)
            {
                Vector3 n = strandDir[k];
                float step = (down.x * n.x + down.z * n.z) / downY * seg - (vel.x * n.x + vel.z * n.z) * spec.Sway / Levels;
                float heldAbove = offset[k * Rows] = need[k * Rows];
                for (int l = 1; l < Rows; l++)
                {
                    int i = k * Rows + l;
                    float depth = seg * l;
                    // The leg moves the cloth at once (any lag lets a fast knee through it).
                    float f = need[i];
                    float rise = Mathf.Min((f - floorAt[i]) / dt, 4f);
                    floorAt[i] = f;
                    // Where it would hang still: on the leg, or below the row above leaning with gravity and the wind.
                    float held = Mathf.Max(f, Mathf.Clamp(heldAbove + step, 0f, depth * 0.8f));
                    // It is drawn there, and half way after the row above while that one swings.
                    float want = held + (l > 1 ? Mathf.Max(0f, offset[i - 1] - heldAbove) * 0.5f : 0f);
                    heldAbove = held;
                    if (settle)
                    {
                        offset[i] = held;
                        speed[i] = 0f;
                        continue;
                    }
                    speed[i] += ((want - offset[i]) * Spring - speed[i] * Damp) * dt;
                    offset[i] += speed[i] * dt;
                    if (offset[i] < f)
                    {
                        offset[i] = f;
                        speed[i] = Mathf.Max(speed[i], Mathf.Max(0f, rise) * Carry);
                    }
                    else if (offset[i] > held + depth * Loose + 0.01f && offset[i] > f)
                    {
                        // The cloth cannot fly far off what holds it.
                        offset[i] = Mathf.Max(f, held + depth * Loose + 0.01f);
                        speed[i] = Mathf.Min(speed[i], 0f);
                    }
                }
            }

            // 3. What is drawn: the ripple along the hem, the lift of pushed-out rows, a hem kept off the floor.
            bool changed = false;
            float phase = Mathf.PI * 2f * (spec.Ring ? 3f * strands / 12f : 1f) / strands;
            float upScale = l2w.MultiplyVector(Vector3.up).y;
            // Lying or on all fours the cloth runs along the floor: lifting it "up" the body would fling it away.
            bool floorCheck = !float.IsNegativeInfinity(groundY) && upScale > 0.6f;
            for (int k = 0; k < strands; k++)
            {
                // A top row pushed out by a knee also rides up over the thigh (the lap above it covers the leg).
                int i = k * Rows;
                shown[i] = offset[i];
                lift[i] = Mathf.Min(shown[i] * 0.6f, LapLift);
                if (Mathf.Abs(shown[i] - sent[i]) > 0.0002f || Mathf.Abs(lift[i] - sentLift[i]) > 0.0002f) changed = true;
            }
            for (int k = 0; k < strands; k++)
            for (int l = 1; l < Rows; l++)
            {
                int i = k * Rows + l;
                float t = l / (float)Levels;
                float wave = settle ? 0f : spec.Wave * t * t * (0.5f + 0.5f * Mathf.Sin(clock * 2.6f + k * phase + l * 0.8f)) * (1f + pace);
                shown[i] = offset[i] + wave;
                float d = Mathf.Min(Mathf.Abs(shown[i] - shown[i - 1]), seg * 0.94f);
                lift[i] = lift[i - 1] + seg - Mathf.Sqrt(seg * seg - d * d);
                if (floorCheck)
                {
                    float y = l2w.MultiplyPoint3x4(sample[i] + strandDir[k] * shown[i] + new Vector3(0f, lift[i], 0f)).y;
                    float sunk = (groundY + 0.012f - y) / upScale;
                    if (sunk > 0f)
                    {
                        lift[i] += sunk;
                        shown[i] += sunk * 0.6f; // cloth lying on the floor spreads out
                    }
                }
                if (Mathf.Abs(shown[i] - sent[i]) > 0.0002f || Mathf.Abs(lift[i] - sentLift[i]) > 0.0002f) changed = true;
            }
            if (changed) Bend();
        }

        void Bend()
        {
            System.Array.Copy(shown, sent, shown.Length);
            System.Array.Copy(lift, sentLift, lift.Length);
            // How much the cloth leans out per metre down, at every grid point (central difference: smooth shading).
            for (int k = 0; k < strands; k++)
            for (int l = 0; l < Rows; l++)
            {
                int i = k * Rows + l, up = l > 0 ? i - 1 : i, dn = l < Levels ? i + 1 : i;
                slope[i] = (shown[dn] - shown[up]) / ((dn - up) * seg);
            }
            for (int i = 0; i < rest.Length; i++)
            {
                if (vertL[i] < 0f)
                {
                    pos[i] = rest[i];
                    nrm[i] = restNormal[i];
                    continue;
                }
                int k0 = Mathf.Min((int)vertU[i], strands - 1), k1 = closed ? (k0 + 1) % strands : Mathf.Min(k0 + 1, strands - 1);
                float fu = vertU[i] - k0;
                int l0 = Mathf.Min((int)vertL[i], Levels - 1), l1 = l0 + 1;
                float fl = vertL[i] - l0;
                int a = k0 * Rows + l0, b = k0 * Rows + l1, c = k1 * Rows + l0, d = k1 * Rows + l1;
                float o = Mathf.Lerp(Mathf.Lerp(shown[a], shown[b], fl), Mathf.Lerp(shown[c], shown[d], fl), fu);
                float up = Mathf.Lerp(Mathf.Lerp(lift[a], lift[b], fl), Mathf.Lerp(lift[c], lift[d], fl), fu);
                float lean = Mathf.Lerp(Mathf.Lerp(slope[a], slope[b], fl), Mathf.Lerp(slope[c], slope[d], fl), fu);
                pos[i] = rest[i] + dirV[i] * o + new Vector3(0f, up, 0f);
                // A surface leaning out towards its hem faces more upwards.
                Vector3 n = restNormal[i];
                n.y += Vector3.Dot(dirV[i], n) * lean;
                nrm[i] = n.normalized;
            }
            Mesh.SetVertices(pos);
            Mesh.SetNormals(nrm);
        }
    }
}
