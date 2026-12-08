using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Garage pegboard (2026-12-02 rebuild): a 6 mm hardboard sheet with a real edge and a thin wooden frame on two
    /// battens, bent-wire J / L hooks in the holes and modelled tools hanging on them: six combination spanners (ring
    /// and open end), a claw hammer, four screwdrivers in a drilled rack, pliers with dipped grips, a hand saw with
    /// teeth and a D handle, a roll of duct tape. Built facing +Z, turned to face the room (+X).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void Pegboard(Transform parent, Vector3 wallPos)
        {
            var p = new GameObject("Pegboard").transform;
            p.SetParent(parent, false);
            var board = Mat("GaragePegboard", Color.white, PegboardTex(), 0.18f, new Vector2(2.5f, 2f));
            board.SetTexture("_BumpMap", PegboardNormal());
            board.SetTextureScale("_BumpMap", new Vector2(2.5f, 2f));
            board.EnableKeyword("_NORMALMAP");
            var batten = Mat("LobbyCrateBand", new Color(0.4f, 0.28f, 0.16f), Tex("lobby_wood", TexKind.Wood), 0.15f, new Vector2(0.3f, 0.3f));
            var chrome = Mat("LobbySilver", new Color(0.78f, 0.78f, 0.8f), null, 0.8f, Vector2.one, 0.9f);
            var steel = Mat("GarageToolSteel", new Color(0.42f, 0.43f, 0.45f), null, 0.55f, Vector2.one, 0.75f);
            var wood = Mat("LobbyDarkWood", new Color(0.55f, 0.4f, 0.3f), Tex("lobby_wood", TexKind.Wood), 0.5f, new Vector2(1, 1));
            var red = Mat("GarageToolRed", new Color(0.7f, 0.08f, 0.06f), null, 0.5f, Vector2.one);
            var yellow = Mat("GarageToolYellow", new Color(0.9f, 0.7f, 0.1f), null, 0.5f, Vector2.one);
            var tapeMat = Mat("GarageDuctTape", new Color(0.6f, 0.61f, 0.62f), null, 0.55f, Vector2.one, 0.3f);
            var card = Mat("LobbyCardboard", new Color(0.55f, 0.42f, 0.27f), null, 0.1f, Vector2.one);
            const float bw = 1.0f, bh = 0.8f, z0 = 0.03f; // z0 = board front face

            // board, battens, a thin frame round the edge
            foreach (float y in new[] { -0.3f, 0.3f })
                LocalBox(p, "Batten", new Vector3(0f, y, 0.01f), new Vector3(bw - 0.04f, 0.05f, 0.02f), batten);
            RBox(p, "Board", new Vector3(0f, 0f, z0 - 0.0065f), new Vector3(bw, bh, 0.006f), board, 0.002f); // back face 4.5 mm clear of the frame back
            var frame = new ProcMesh();
            foreach (var (c, s) in new[] { (new Vector3(0f, bh * 0.5f, 0f), new Vector3(bw + 0.03f, 0.02f, 0.014f)), (new Vector3(0f, -bh * 0.5f, 0f), new Vector3(bw + 0.03f, 0.02f, 0.014f)),
                                         (new Vector3(-bw * 0.5f, 0f, 0f), new Vector3(0.02f, bh - 0.01f, 0.014f)), (new Vector3(bw * 0.5f, 0f, 0f), new Vector3(0.02f, bh - 0.01f, 0.014f)) })
                frame.At(c + new Vector3(0f, 0f, z0 + 0.002f)).RoundBox(s, 0.004f, 3);
            GMeshObj("Frame", p, frame, "PegFrame", wood, Vector3.zero);

            var metal = new ProcMesh(); // hooks, spanners, shafts, blades (chrome)
            var dark = new ProcMesh();  // hammer head, pliers rivet
            var wd = new ProcMesh();    // handles, rack
            var redM = new ProcMesh();
            var yelM = new ProcMesh();
            float hz = z0 + 0.012f; // tool plane

            // bent wire hook out of a hole: straight out, then up
            void Hook(float x, float y, float reach = 0.045f) =>
                metal.At(Vector3.zero).Tube(new List<Vector3> { new(x, y, z0 - 0.004f), new(x, y, z0 + reach * 0.7f), new(x, y + 0.006f, z0 + reach), new(x, y + 0.02f, z0 + reach + 0.004f) }, 0.0024f, 6);

            // six combination spanners on hooks through their ring ends, longest left
            for (int i = 0; i < 6; i++)
            {
                float len = 0.25f - i * 0.022f, w = 0.017f - i * 0.0012f, x = -0.41f + i * 0.052f, top = 0.33f;
                float ringR = w * 0.95f, ringY = top - ringR;
                metal.At(new Vector3(x, ringY, hz), Quaternion.Euler(90f, 0f, 0f)).Torus(ringR, w * 0.32f, 18, 6);
                metal.At(new Vector3(x, ringY - ringR - len * 0.5f + 0.004f, hz)).RoundBox(new Vector3(w * 0.62f, len - 0.008f, 0.0045f), 0.0018f, 2);
                // open end: a C facing down
                metal.At(new Vector3(x, ringY - ringR - len - ringR * 0.5f, hz), Quaternion.Euler(90f, 0f, 0f)).Torus(ringR * 1.05f, w * 0.33f, 14, 6, 140f, 400f);
                Hook(x, ringY + ringR - 0.004f);
            }

            // claw hammer on two hooks under its head
            {
                float x = 0.02f, headY = 0.3f;
                wd.At(new Vector3(x, headY - 0.3f, hz + 0.008f)).Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.011f, 0.002f), new Vector2(0.0135f, 0.03f), new Vector2(0.0115f, 0.12f), new Vector2(0.0095f, 0.22f), new Vector2(0.0105f, 0.29f), new Vector2(0f, 0.292f) }, 12);
                dark.At(new Vector3(x + 0.01f, headY + 0.004f, hz + 0.008f)).RoundBox(new Vector3(0.075f, 0.026f, 0.026f), 0.005f, 3);
                dark.At(new Vector3(x + 0.05f, headY + 0.004f, hz + 0.008f), Quaternion.Euler(0f, 0f, 90f)).Lathe(new[] { new Vector2(0f, -0.012f), new Vector2(0.015f, -0.012f), new Vector2(0.015f, 0.01f), new Vector2(0f, 0.01f) }, 14);
                foreach (float s in new[] { -0.006f, 0.006f })
                    dark.At(Vector3.zero).Tube(new List<Vector3> { new(x - 0.025f, headY + 0.004f, hz + 0.008f + s), new(x - 0.045f, headY + 0.0f, hz + 0.008f + s), new(x - 0.06f, headY - 0.012f, hz + 0.008f + s), new(x - 0.066f, headY - 0.028f, hz + 0.008f + s) }, 0.0045f, 6);
                Hook(x - 0.03f, headY - 0.02f, 0.05f);
                Hook(x + 0.04f, headY - 0.02f, 0.05f);
            }

            // screwdrivers dropped through a drilled rack
            wd.At(new Vector3(0.29f, 0.235f, z0 + 0.03f)).RoundBox(new Vector3(0.28f, 0.018f, 0.055f), 0.004f, 3);
            for (int i = 0; i < 4; i++)
            {
                float x = 0.19f + i * 0.066f, shaft = 0.13f - i * 0.015f;
                var pm = i % 2 == 0 ? redM : yelM;
                pm.At(new Vector3(x, 0.245f, z0 + 0.03f)).Lathe(new[] { new Vector2(0f, 0f), new Vector2(0.008f, 0f), new Vector2(0.012f, 0.012f), new Vector2(0.0135f, 0.07f), new Vector2(0.011f, 0.088f), new Vector2(0f, 0.092f) }, 10);
                metal.At(new Vector3(x, 0.245f - shaft, z0 + 0.03f)).Lathe(new[] { new Vector2(0f, -0.006f), new Vector2(0.0025f, 0f), new Vector2(0.003f, shaft), new Vector2(0f, shaft + 0.001f) }, 8);
            }

            // pliers hanging jaws up from a hook at the pivot
            {
                float x = 0.36f, y = -0.02f;
                foreach (float s in new[] { -1f, 1f })
                {
                    metal.At(Vector3.zero).Tube(new List<Vector3> { new(x + s * 0.004f, y + 0.07f, hz), new(x + s * 0.009f, y + 0.03f, hz), new(x, y, hz), new(x - s * 0.016f, y - 0.05f, hz), new(x - s * 0.03f, y - 0.11f, hz) }, 0.0045f, 6);
                    redM.At(Vector3.zero).Tube(new List<Vector3> { new(x - s * 0.018f, y - 0.055f, hz), new(x - s * 0.026f, y - 0.09f, hz), new(x - s * 0.032f, y - 0.135f, hz) }, 0.0075f, 8);
                }
                dark.At(new Vector3(x, y, hz), Quaternion.Euler(90f, 0f, 0f)).Lathe(new[] { new Vector2(0f, -0.007f), new Vector2(0.007f, -0.007f), new Vector2(0.007f, 0.007f), new Vector2(0f, 0.007f) }, 10);
                Hook(x, y + 0.012f);
            }

            // hand saw on one hook through the handle
            var saw = new GameObject("Saw").transform;
            saw.SetParent(p, false);
            saw.localPosition = new Vector3(-0.2f, -0.15f, hz - 0.006f);
            saw.localRotation = Quaternion.Euler(0f, 0f, -6f);
            MeshObj("SawBlade", saw, SaveMesh(SawBladeMesh(), "PegSawBlade"), steel, Vector3.zero);
            var handle = new ProcMesh();
            // D handle: a closed loop of rounded bars
            handle.At(new Vector3(-0.2f, 0.02f, 0f)).RoundBox(new Vector3(0.02f, 0.11f, 0.02f), 0.006f, 3);
            handle.At(new Vector3(-0.255f, 0.02f, 0f)).RoundBox(new Vector3(0.022f, 0.12f, 0.02f), 0.008f, 3);
            handle.At(new Vector3(-0.228f, 0.072f, 0f)).RoundBox(new Vector3(0.07f, 0.022f, 0.02f), 0.007f, 3);
            handle.At(new Vector3(-0.228f, -0.034f, 0f)).RoundBox(new Vector3(0.07f, 0.022f, 0.02f), 0.007f, 3);
            GMeshObj("SawHandle", saw, handle, "PegSawHandle", wood, Vector3.zero);
            Hook(-0.2f + (-0.228f), -0.15f + 0.05f);

            // duct tape roll on a hook
            {
                float x = 0.1f, y = -0.13f;
                var tape = new ProcMesh().At(new Vector3(x, y, z0 + 0.026f), Quaternion.Euler(90f, 0f, 0f));
                tape.Lathe(new[] { new Vector2(0.034f, -0.023f), new Vector2(0.05f, -0.023f), new Vector2(0.052f, -0.02f), new Vector2(0.052f, 0.02f), new Vector2(0.05f, 0.023f), new Vector2(0.034f, 0.023f) }, 32);
                GMeshObj("DuctTape", p, tape, "PegTape", tapeMat, Vector3.zero);
                var core = new ProcMesh().At(new Vector3(x, y, z0 + 0.026f), Quaternion.Euler(90f, 0f, 0f));
                core.Lathe(new[] { new Vector2(0.034f, 0.0235f), new Vector2(0.034f, -0.0235f) }, 32);
                GMeshObj("DuctTapeCore", p, core, "PegTapeCore", card, Vector3.zero);
                Hook(x, y + 0.03f, 0.06f);
            }

            GMeshObj("Hooks", p, metal, "PegMetal", chrome, Vector3.zero);
            GMeshObj("ToolSteel", p, dark, "PegSteel", steel, Vector3.zero);
            GMeshObj("ToolWood", p, wd, "PegWood", wood, Vector3.zero);
            GMeshObj("ToolRed", p, redM, "PegRed", red, Vector3.zero);
            GMeshObj("ToolYellow", p, yelM, "PegYellow", yellow, Vector3.zero);
            p.SetPositionAndRotation(wallPos, Quaternion.Euler(0f, 90f, 0f));
        }

        /// <summary>Saw blade (local: handle end at x = -0.2, tip at +0.17), 1 mm thick, teeth along the bottom.</summary>
        private static Mesh SawBladeMesh()
        {
            var outline = new List<Vector2> { new(-0.21f, 0.06f), new(0.17f, 0.012f), new(0.17f, -0.03f) };
            const int teeth = 34;
            for (int i = 0; i <= teeth; i++)
            {
                float x = Mathf.Lerp(0.17f, -0.21f, i / (float)teeth);
                outline.Add(new Vector2(x, -0.03f));
                if (i < teeth) outline.Add(new Vector2(x - 0.0056f * 0.3f, -0.037f));
            }
            outline.Add(new Vector2(-0.21f, -0.03f));
            return Slab(outline, 0.001f);
        }

        /// <summary>Flat prism from a polygon that is star-shaped round its centroid (front / back fan + side walls).</summary>
        private static Mesh Slab(List<Vector2> poly, float thick)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            Vector2 c = Vector2.zero;
            foreach (var q in poly) c += q;
            c /= poly.Count;
            foreach (float side in new[] { 1f, -1f })
            {
                int b = v.Count;
                v.Add(new Vector3(c.x, c.y, side * thick * 0.5f)); n.Add(new Vector3(0f, 0f, side));
                foreach (var q in poly) { v.Add(new Vector3(q.x, q.y, side * thick * 0.5f)); n.Add(new Vector3(0f, 0f, side)); }
                for (int i = 0; i < poly.Count; i++)
                {
                    int a = b + 1 + i, d = b + 1 + (i + 1) % poly.Count;
                    t.Add(b); t.Add(a); t.Add(d);
                }
            }
            for (int i = 0; i < poly.Count; i++)
            {
                Vector2 a = poly[i], d = poly[(i + 1) % poly.Count];
                Vector2 e = (d - a).normalized;
                Vector3 nn = new Vector3(e.y, -e.x, 0f);
                if (Vector2.Dot(new Vector2(nn.x, nn.y), (a + d) * 0.5f - c) < 0f) nn = -nn;
                int b = v.Count;
                v.Add(new Vector3(a.x, a.y, thick * 0.5f)); v.Add(new Vector3(d.x, d.y, thick * 0.5f));
                v.Add(new Vector3(d.x, d.y, -thick * 0.5f)); v.Add(new Vector3(a.x, a.y, -thick * 0.5f));
                for (int k = 0; k < 4; k++) n.Add(nn);
                t.Add(b); t.Add(b + 1); t.Add(b + 2); t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }
            FixWinding(v, n, t);
            var m = new Mesh();
            m.SetVertices(v);
            m.SetNormals(n);
            var uv = new List<Vector2>();
            foreach (var q in v) uv.Add(new Vector2(q.x, q.y));
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Pegboard: brown hardboard, 25 mm hole grid with a pressed rim, grime (1 repeat = 0.4 m).</summary>
        private static Texture2D PegboardTex() => SmoothTex("garage_pegboard2", 512, 512, (x, y) =>
        {
            int lx = x % 32, ly = y % 32;
            float d = new Vector2(lx - 15.5f, ly - 15.5f).magnitude;
            float g = 0.82f + Fbm(x / 60f, y / 60f) * 0.25f + (Hash01(x * 17 + y * 131) - 0.5f) * 0.05f;
            float grime = Mathf.Clamp01(Fbm(x / 140f + 5f, y / 140f, 3) * 1.6f - 0.6f);
            var board = Color.Lerp(new Color(0.55f, 0.4f, 0.25f), new Color(0.3f, 0.22f, 0.15f), grime) * g;
            Color c;
            if (d < 3.6f) c = Color.Lerp(new Color(0.02f, 0.015f, 0.01f), new Color(0.08f, 0.06f, 0.04f), d / 3.6f);
            else if (d < 5.2f) c = board * Mathf.Lerp(0.72f, 0.95f, (d - 3.6f) / 1.6f); // pressed rim
            else c = board;
            c.a = 1f;
            return c;
        });

        private static Texture2D PegboardNormal() => SmoothTex("garage_pegboard2_n", 512, 512, (x, y) =>
        {
            int lx = x % 32, ly = y % 32;
            Vector2 o = new Vector2(lx - 15.5f, ly - 15.5f);
            float d = o.magnitude;
            Vector2 slope = d > 3.6f && d < 5.6f ? o / d * -0.55f * Mathf.Sin((d - 3.6f) / 2f * Mathf.PI) : Vector2.zero;
            var n = new Vector3(slope.x, slope.y, 1f).normalized;
            return new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
        }, true);
    }
}
