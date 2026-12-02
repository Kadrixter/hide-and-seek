using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: textures and materials of the sports kit and the basement walls - balls wrapped round a sphere
    /// (equirectangular: u = longitude, v = latitude; basketball, football, volleyball, medicine ball), the vinyl of the
    /// gym mats and the whitewashed block walls of the basement with a dark oil-paint dado (so they differ from the
    /// bare concrete floor).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static partial class SM
        {
            public static Material BallBasket, BallFoot, BallVolley, BallMedicine, BallMedicineRed, MatBlue, MatRed, MatStrap;
        }

        private static void SchoolSportMaterials()
        {
            SM.BallBasket = SchoolMat("BallBasket", Color.white, SchoolBallTex("ball_basket", 0), 1f, 0.25f);
            SM.BallFoot = SchoolMat("BallFoot", Color.white, SchoolBallTex("ball_foot", 1), 1f, 0.35f);
            SM.BallVolley = SchoolMat("BallVolley", Color.white, SchoolBallTex("ball_volley", 2), 1f, 0.3f);
            SM.BallMedicine = SchoolMat("BallMedicine", Color.white, SchoolBallTex("ball_medicine", 3), 1f, 0.15f);
            SM.BallMedicineRed = SchoolMat("BallMedicineRed", Color.white, SchoolBallTex("ball_medicine_red", 4), 1f, 0.15f);
            SM.MatBlue = SchoolMat("MatBlue", Color.white, SchoolPlainTex("mat_blue", new Color(0.13f, 0.25f, 0.5f), new Color(0.12f, 0.15f, 0.22f), 71, 0f, 0.012f), 1.2f, 0.3f);
            SM.MatRed = SchoolMat("MatRed", Color.white, SchoolPlainTex("mat_red", new Color(0.5f, 0.1f, 0.09f), new Color(0.22f, 0.12f, 0.1f), 72, 0f, 0.012f), 1.2f, 0.3f);
            SM.MatStrap = SchoolMat("MatStrap", new Color(0.07f, 0.07f, 0.08f), null, 1f, 0.2f);
        }

        /// <summary>Unit direction on the sphere for a texel (u = longitude, v = latitude from the south pole).</summary>
        private static Vector3 SBallDir(float u, float v)
        {
            float th = (1f - v) * Mathf.PI, ph = u * Mathf.PI * 2f;
            return new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
        }

        private static Vector3[] _sIcoVerts;

        /// <summary>The 12 vertices of an icosahedron (pentagon centres of a football) followed by its 20 face centres (hexagons).</summary>
        private static Vector3[] SchoolFootballCentres()
        {
            if (_sIcoVerts != null) return _sIcoVerts;
            float g = (1f + Mathf.Sqrt(5f)) * 0.5f;
            var v = new System.Collections.Generic.List<Vector3>();
            foreach (float a in new[] { -1f, 1f })
            foreach (float b in new[] { -g, g })
            {
                v.Add(new Vector3(0f, a, b).normalized); v.Add(new Vector3(a, b, 0f).normalized); v.Add(new Vector3(b, 0f, a).normalized);
            }
            int n = v.Count;
            float edge = Vector3.Distance(v[0], v[0]) + 99f;
            for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) edge = Mathf.Min(edge, Vector3.Distance(v[i], v[j]));
            for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            for (int k = j + 1; k < n; k++)
                if (Vector3.Distance(v[i], v[j]) < edge * 1.01f && Vector3.Distance(v[j], v[k]) < edge * 1.01f && Vector3.Distance(v[i], v[k]) < edge * 1.01f)
                    v.Add((v[i] + v[j] + v[k]).normalized);
            return _sIcoVerts = v.ToArray();
        }

        /// <summary>0 basketball, 1 football, 2 volleyball, 3 medicine ball (dark leather), 4 medicine ball (red leather).</summary>
        private static Texture2D SchoolBallTex(string name, int kind) => SchoolTex(name, 512, (u, v) =>
        {
            var d = SBallDir(u, v);
            float grime = SFbm(u, v, 6, 80 + kind, 4), fine = SNoise(u, v, 160, 80, 90 + kind);
            switch (kind)
            {
                case 0:
                {
                    // pebbled orange rubber; the seams: two great circles and the two curved lines
                    var c = Shade(new Color(0.75f, 0.33f, 0.1f), (0.78f + 0.12f * fine) * (0.7f + 0.45f * grime));
                    float curve = Mathf.Abs(Mathf.Abs(d.x) - 0.62f - 0.25f * d.y * d.y);
                    if (Mathf.Abs(d.y) < 0.018f || Mathf.Abs(d.z) < 0.018f || curve < 0.02f) c = Shade(new Color(0.06f, 0.05f, 0.05f), 0.8f + 0.3f * grime);
                    return c;
                }
                case 1:
                {
                    // truncated icosahedron: nearest centre is the panel, a thin dark seam where two are nearly as close
                    var cs = SchoolFootballCentres();
                    float best = -2f, second = -2f;
                    int bi = 0;
                    for (int i = 0; i < cs.Length; i++)
                    {
                        float dot = Vector3.Dot(d, cs[i]) * (i < 12 ? 1.012f : 1f); // pentagons a little smaller than hexagons
                        if (dot > best) { second = best; best = dot; bi = i; }
                        else if (dot > second) second = dot;
                    }
                    var c = bi < 12 ? new Color(0.06f, 0.06f, 0.07f) : new Color(0.82f, 0.8f, 0.74f);
                    c = Shade(c, (0.88f + 0.1f * fine) * (0.65f + 0.45f * grime));
                    if (best - second < 0.008f) c = Shade(new Color(0.25f, 0.24f, 0.22f), 0.8f + 0.2f * grime);
                    return c;
                }
                case 2:
                {
                    // six faces of three strips each, alternating white / yellow / blue
                    var a = new Vector3(Mathf.Abs(d.x), Mathf.Abs(d.y), Mathf.Abs(d.z));
                    int axis = a.x >= a.y && a.x >= a.z ? 0 : a.y >= a.z ? 1 : 2;
                    float across = axis == 0 ? d.y / a.x : axis == 1 ? d.z / a.y : d.x / a.z; // -1..1 over the face
                    int strip = Mathf.Clamp(Mathf.FloorToInt((across + 1f) * 1.5f), 0, 2);
                    float edge = Mathf.Abs((across + 1f) * 1.5f - Mathf.Round((across + 1f) * 1.5f));
                    var cols = new[] { new Color(0.85f, 0.83f, 0.76f), new Color(0.82f, 0.66f, 0.12f), new Color(0.14f, 0.27f, 0.58f) };
                    var c = Shade(cols[(strip + axis) % 3], (0.86f + 0.1f * fine) * (0.65f + 0.45f * grime));
                    float top = axis == 0 ? a.x : axis == 1 ? a.y : a.z, next = axis == 0 ? Mathf.Max(a.y, a.z) : axis == 1 ? Mathf.Max(a.x, a.z) : Mathf.Max(a.x, a.y);
                    float faceEdge = top - next;
                    if (edge < 0.025f || faceEdge < 0.012f) c = Shade(c, 0.45f);
                    return c;
                }
                default:
                {
                    // stitched leather panels (like a basketball's, but sewn): darker seams with stitch marks
                    var leather = kind == 3 ? new Color(0.2f, 0.15f, 0.11f) : new Color(0.42f, 0.09f, 0.07f);
                    var c = Shade(leather, (0.7f + 0.25f * fine) * (0.65f + 0.5f * grime));
                    float curve = Mathf.Abs(Mathf.Abs(d.x) - 0.62f - 0.25f * d.y * d.y);
                    float seam = Mathf.Min(Mathf.Abs(d.y), Mathf.Min(Mathf.Abs(d.z), curve));
                    if (seam < 0.022f) c = Shade(c, 0.45f);
                    else if (seam < 0.04f && Mathf.Repeat((u + v) * 180f, 1f) < 0.35f) c = Shade(new Color(0.7f, 0.66f, 0.55f), 0.7f + 0.3f * grime);
                    return c;
                }
            }
        });

        /// <summary>
        /// Basement walls, one storey high (v 0 = floor): painted cinder blocks (0.475 x 0.24 m) - a dark grey-green oil
        /// dado to 1.3 m, whitewash above it gone grey and blotchy with damp; flaked spots show the bare block.
        /// </summary>
        private static Texture2D SchoolBlockWallTex() => SchoolTex("wall_basement_block", 512, (u, v) =>
        {
            float hgt = v * SchoolPlan.FloorH;
            const float bw = SchoolPlan.FloorH / 8f, bh = SchoolPlan.FloorH / 16f; // whole blocks per repeat: it tiles
            float across = u * SchoolPlan.FloorH;  // the texture covers FloorH x FloorH metres
            int row = Mathf.FloorToInt(hgt / bh);
            float x = across / bw + (row % 2) * 0.5f, fx = x - Mathf.Floor(x), fy = hgt / bh - row;
            int block = Mathf.FloorToInt(x) * 31 + row * 17;
            float grime = SFbm(u, v, 4, 205, 5), fine = SNoise(u, v, 128, 128, 207), damp = SFbm(u, v, 3, 211, 4);
            float jx = Mathf.Min(fx, 1f - fx) * bw, jy = Mathf.Min(fy, 1f - fy) * bh; // distance to a joint in metres
            bool joint = jx < 0.008f || jy < 0.008f;
            Color c;
            if (hgt < 0.08f) c = Shade(new Color(0.16f, 0.15f, 0.14f), 0.7f + 0.4f * grime);          // skirting of tar
            else if (hgt < 1.3f) c = Shade(new Color(0.24f, 0.3f, 0.27f), (0.75f + 0.3f * grime) * (0.92f + 0.08f * fine));
            else if (hgt < 1.33f) c = Shade(new Color(0.16f, 0.2f, 0.18f), 0.8f);
            else
            {
                c = Shade(new Color(0.56f, 0.55f, 0.5f), (0.7f + 0.35f * grime) * (0.93f + 0.07f * fine));
                if (damp > 0.52f) c = Color.Lerp(c, new Color(0.3f, 0.3f, 0.22f), Mathf.Clamp01((damp - 0.52f) * 3f)); // damp blotches
            }
            c = Shade(c, 0.94f + 0.08f * Hash01(block));                                               // each block takes the paint a bit differently
            if (joint) c = Shade(c, hgt < 1.33f ? 0.62f : 0.78f);
            else if (jx < 0.02f || jy < 0.02f) c = Shade(c, 0.9f);
            float flake = SFbm(u, v, 5, 223, 4);
            if (hgt > 0.1f && flake > 0.73f) c = Shade(new Color(0.34f, 0.33f, 0.31f), 0.75f + 0.3f * fine);
            else if (hgt > 0.1f && flake > 0.715f) c = Shade(c, 0.7f); // paint flaked off
            if (hgt > SchoolPlan.FloorH - 0.35f) c = Shade(c, 1f - (hgt - SchoolPlan.FloorH + 0.35f) * 1.2f);
            return c;
        });
    }
}
