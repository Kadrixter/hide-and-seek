using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Cork board on the east wall (2026-12-02 rebuild): a moulded wooden frame round a granular cork sheet with faded
    /// patches and pin holes where papers used to hang; pinned on it with real push pins: three CCTV polaroids joined
    /// by sagging red yarn, a "missing" poster, a parking plan with a red circle, a lined notebook page and sticky
    /// notes. Local space: X along the wall (viewer's right), Y up, -Z out of the wall towards the room.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static void CorkBoard(Transform p, Vector3 pos, Texture2D[] photos, Material trim)
        {
            var b = new GameObject("CorkBoard").transform;
            b.SetParent(p, false);
            b.SetPositionAndRotation(pos, Quaternion.Euler(0f, 90f, 0f)); // local +Z into the wall (east)
            var face = b.rotation;
            const float W = 1.6f, H = 1.0f, corkZ = -0.002f; // corkZ = cork front face (local)
            var cork = Mat("LobbyCork", Color.white, CorkTex(), 0.08f, Vector2.one);
            var wood = Mat("LobbyCorkFrame", new Color(0.36f, 0.24f, 0.15f), Tex("lobby_wood", TexKind.Wood), 0.35f, new Vector2(1f, 0.3f));
            RBox(b, "Cork", new Vector3(0f, 0f, corkZ + 0.01f), new Vector3(W, H, 0.02f), cork, 0.002f).isStatic = false;
            var frame = new ProcMesh();
            const float fw = 0.055f;
            foreach (var (c, s) in new[] { (new Vector3(0f, (H + fw) * 0.5f - 0.01f, 0f), new Vector3(W + fw * 2f - 0.02f, fw, 0.032f)), (new Vector3(0f, -(H + fw) * 0.5f + 0.01f, 0f), new Vector3(W + fw * 2f - 0.02f, fw, 0.032f)),
                                         (new Vector3((W + fw) * 0.5f - 0.01f, 0f, 0f), new Vector3(fw, H, 0.032f)), (new Vector3(-(W + fw) * 0.5f + 0.01f, 0f, 0f), new Vector3(fw, H, 0.032f)) })
                frame.At(c + new Vector3(0f, 0f, corkZ + 0.002f)).RoundBox(s, 0.008f, 3);
            GMeshObj("Frame", b, frame, "CorkFrame", wood, Vector3.zero).isStatic = false;

            var pins = new[] { new ProcMesh(), new ProcMesh(), new ProcMesh(), new ProcMesh() };
            var pinMats = new[]
            {
                Mat("LobbyPin", new Color(0.85f, 0.1f, 0.1f), null, 0.7f, Vector2.one), Mat("LobbyPinYellow", new Color(0.95f, 0.78f, 0.1f), null, 0.7f, Vector2.one),
                Mat("LobbyPinBlue", new Color(0.12f, 0.3f, 0.85f), null, 0.7f, Vector2.one), Mat("LobbyPinGreen", new Color(0.15f, 0.6f, 0.2f), null, 0.7f, Vector2.one),
            };
            var pinProfile = new[] { new Vector2(0f, 0f), new Vector2(0.0065f, 0f), new Vector2(0.0065f, 0.0025f), new Vector2(0.0032f, 0.004f), new Vector2(0.0028f, 0.009f),
                                     new Vector2(0.0048f, 0.0105f), new Vector2(0.0052f, 0.015f), new Vector2(0.004f, 0.0165f), new Vector2(0f, 0.0168f) };
            int pinN = 0;
            // push pin through a sheet whose front is at depth z (pointing out of the board, -Z)
            Vector3 Pin(float x, float y, float z, int color = -1)
            {
                int c = color >= 0 ? color : pinN++ % 4;
                pins[c].At(new Vector3(x, y, z), Quaternion.Euler(-90f, 0f, 0f)).Lathe(pinProfile, 12);
                return new Vector3(x, y, z - 0.013f);
            }
            // paper sheet (thin rounded slab), tilted by `rot` degrees round the board normal, lifted by `layer`
            Transform Sheet(string name, float x, float y, Vector2 size, float rot, Material m, float layer = 0f)
            {
                var g = RBox(b, name, new Vector3(x, y, corkZ - 0.0012f - layer), new Vector3(size.x, size.y, 0.0012f), m, 0.0005f);
                g.isStatic = false;
                g.transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                return g.transform;
            }
            Vector3 OnSheet(Transform s, float x, float y, float dz = -0.0012f) => b.InverseTransformPoint(s.TransformPoint(new Vector3(x, y, 0f))) + new Vector3(0f, 0f, dz);
            void Text(Transform s, float x, float y, string txt, Color col, float size, Vector2 fit, FontStyle st = FontStyle.Normal)
            {
                var lp = OnSheet(s, x, y, -0.0016f);
                Label3D("Text", b, b.TransformPoint(lp), face * s.localRotation, txt, col, size, fit, st);
            }

            // CCTV polaroids joined by red yarn
            var paper = Mat("LobbyPaper", new Color(0.95f, 0.94f, 0.9f), null, 0.1f, Vector2.one);
            var spots = new[] { (-0.5f, 0.24f, 5f), (-0.1f, 0.3f, -4f), (-0.38f, -0.2f, -3f) };
            var tops = new List<Vector3>();
            for (int i = 0; i < spots.Length && i < photos.Length; i++)
            {
                var (x, y, rot) = spots[i];
                var s = Sheet("Polaroid", x, y, new Vector2(0.3f, 0.26f), rot, paper, 0.001f * i);
                var ph = QuadAt("Photo", b, b.TransformPoint(OnSheet(s, 0f, 0.02f, -0.0014f)), face * s.localRotation, new Vector2(0.26f, 0.17f), Mat("LobbyPhoto" + i, Color.white, photos[i], 0.25f, Vector2.one));
                ph.isStatic = false;
                var pp = OnSheet(s, 0f, 0.11f);
                tops.Add(Pin(pp.x, pp.y, pp.z, 0));
            }
            var yarnPm = new ProcMesh();
            void Yarn(Vector3 a, Vector3 c)
            {
                var pts = new List<Vector3>();
                for (int k = 0; k <= 10; k++)
                {
                    float t = k / 10f;
                    var q = Vector3.Lerp(a, c, t);
                    q.y -= Mathf.Sin(t * Mathf.PI) * 0.025f; // sags a little
                    q.z = Mathf.Lerp(a.z, c.z, t) + Mathf.Sin(t * Mathf.PI) * 0.006f; // and lies back on the photos
                    pts.Add(q);
                }
                yarnPm.At(Vector3.zero).Tube(pts, 0.0016f, 5);
            }
            if (tops.Count >= 3) { Yarn(tops[0], tops[1]); Yarn(tops[1], tops[2]); Yarn(tops[0], tops[2]); }
            GMeshObj("Yarn", b, yarnPm, "CorkYarn", Mat("LobbyYarn", new Color(0.75f, 0.05f, 0.05f), null, 0.2f, Vector2.one), Vector3.zero).isStatic = false;

            // missing poster (A4)
            var poster = Sheet("Poster", 0.33f, 0.16f, new Vector2(0.21f, 0.297f), 2f, paper);
            Text(poster, 0f, 0.115f, "ZAGINĄŁ", new Color(0.7f, 0.05f, 0.05f), 0.006f, new Vector2(0.19f, 0.045f), FontStyle.Bold);
            var mug = QuadAt("PosterPhoto", b, b.TransformPoint(OnSheet(poster, 0f, 0.02f, -0.0014f)), face * poster.localRotation, new Vector2(0.11f, 0.12f), Mat("LobbyPosterPhoto", new Color(0.32f, 0.31f, 0.3f), null, 0.1f, Vector2.one));
            mug.isStatic = false;
            Text(poster, 0f, -0.075f, "ostatnio widziany\nna poziomie -2\nnagroda", new Color(0.12f, 0.12f, 0.12f), 0.0035f, new Vector2(0.18f, 0.07f));
            var pp1 = OnSheet(poster, 0f, 0.13f); Pin(pp1.x, pp1.y, pp1.z, 2);
            var pp2 = OnSheet(poster, 0.085f, -0.13f); Pin(pp2.x, pp2.y, pp2.z, 2);

            // parking plan with a red circle
            var plan = Sheet("Plan", 0.56f, -0.22f, new Vector2(0.3f, 0.21f), -3f, Mat("LobbyPlanSheet", Color.white, PlanTex(), 0.1f, Vector2.one));
            Text(plan, 0f, 0.088f, "POZIOM -2", new Color(0.95f, 0.95f, 0.95f), 0.0035f, new Vector2(0.12f, 0.016f), FontStyle.Bold);
            var pq = OnSheet(plan, -0.13f, 0.09f); Pin(pq.x, pq.y, pq.z, 1);
            pq = OnSheet(plan, 0.13f, 0.09f); Pin(pq.x, pq.y, pq.z, 1);

            // lined notebook page
            var page = Sheet("NotebookPage", 0.07f, -0.26f, new Vector2(0.2f, 0.27f), 4f, Mat("LobbyNotebook", Color.white, NotebookTex(), 0.1f, Vector2.one));
            Text(page, 0.01f, 0.02f, "- bezpieczniki?\n- klucz do bramy\n- NIE schodzić\n  na -3 sam\n- latarka!!", new Color(0.12f, 0.16f, 0.45f), 0.0034f, new Vector2(0.16f, 0.17f));
            var pn = OnSheet(page, 0f, 0.12f); Pin(pn.x, pn.y, pn.z, 3);

            // sticky notes
            var sticky = Mat("LobbySticky", new Color(1f, 0.9f, 0.3f), null, 0.1f, Vector2.one);
            var notes = new[] { (0.66f, 0.36f, 6f, "nie chodź\nsam na -2"), (-0.68f, -0.38f, -5f, "kto ma\npiłę??"), (0.2f, 0.4f, -7f, "winda\nnie działa?!") };
            foreach (var (x, y, rot, txt) in notes)
            {
                var n = Sheet("Note", x, y, new Vector2(0.12f, 0.12f), rot, sticky);
                Text(n, 0f, -0.005f, txt, new Color(0.15f, 0.15f, 0.4f), 0.0042f, new Vector2(0.1f, 0.08f));
                var q = OnSheet(n, 0f, 0.045f); Pin(q.x, q.y, q.z);
            }
            // a few loose pins with nothing on them
            Pin(-0.7f, 0.42f, corkZ); Pin(0.48f, 0.43f, corkZ); Pin(-0.2f, -0.43f, corkZ);
            for (int i = 0; i < 4; i++) GMeshObj("Pins" + i, b, pins[i], "CorkPins" + i, pinMats[i], Vector3.zero).isStatic = false;
            _ = trim;
        }

        /// <summary>Cork: fine granules, warm brown, faded rectangles where sheets hung, pin holes (whole board = 1 repeat).</summary>
        private static Texture2D CorkTex() => SmoothTex("lobby3_cork", 640, 400, (x, y) =>
        {
            float g = Hash01(x * 13 + y * 7919), g2 = Hash01((x / 2) * 31 + (y / 2) * 337);
            var c = new Color(0.63f, 0.43f, 0.25f) * (0.78f + 0.18f * g2 + 0.12f * g);
            if (g > 0.965f) c = new Color(0.36f, 0.22f, 0.12f);
            c *= 0.9f + Mathf.PerlinNoise(x / 50f, y / 50f) * 0.18f;
            // faded patches (sun-bleached round old sheets)
            foreach (var (x0, y0, x1, y1) in new[] { (420, 230, 520, 360), (60, 40, 170, 150), (300, 60, 380, 120) })
                if (x >= x0 && x < x1 && y >= y0 && y < y1) c = Color.Lerp(c, new Color(0.72f, 0.55f, 0.36f), 0.35f);
            if (Hash01(x * 104729 + y * 15485863) > 0.9993f) c = new Color(0.12f, 0.07f, 0.04f); // pin holes
            c.a = 1f;
            return c;
        });

        /// <summary>Printed parking plan: grey bays and ramps, blue frame, a red pen circle.</summary>
        private static Texture2D PlanTex() => SmoothTex("lobby3_plan2", 300, 210, (x, y) =>
        {
            var c = new Color(0.93f, 0.92f, 0.88f) * (0.97f + Hash01(x * 17 + y * 131) * 0.03f);
            if (x < 5 || x > 294 || y < 5 || y > 204) return new Color(0.2f, 0.3f, 0.6f);
            if (y > 182) return new Color(0.2f, 0.3f, 0.6f); // title band (text on top)
            bool laneH = y > 84 && y < 112, laneV = x > 132 && x < 162;
            if (laneH || laneV)
            {
                c = new Color(0.78f, 0.78f, 0.8f);
                if (laneH && Mathf.Abs(y - 98) < 2 && (x / 10) % 2 == 0) c = new Color(0.95f, 0.85f, 0.2f);
            }
            else if (x % 24 < 2 && (y < 70 || y > 126) || Mathf.Abs(y - 70) < 2 || Mathf.Abs(y - 126) < 2 || Mathf.Abs(y - 20) < 2 || Mathf.Abs(y - 168) < 2)
                c = new Color(0.3f, 0.3f, 0.34f);
            float d = new Vector2(x - 222f, y - 45f).magnitude;
            if (Mathf.Abs(d - 24f + Mathf.Sin(Mathf.Atan2(y - 45f, x - 222f) * 3f) * 2f) < 2.6f) c = new Color(0.8f, 0.08f, 0.06f);
            if (Mathf.Abs((x - 40) - (y - 140)) < 3 && x > 28 && x < 60 || Mathf.Abs((x - 40) + (y - 150)) < 3 && x > 28 && x < 60) c = new Color(0.8f, 0.08f, 0.06f); // X
            return c;
        });

        /// <summary>Notebook page: ruled blue lines, a red margin, punched holes along the left edge.</summary>
        private static Texture2D NotebookTex() => SmoothTex("lobby3_notebook3", 200, 270, (x, y) =>
        {
            var c = new Color(0.96f, 0.95f, 0.91f) * (0.97f + Hash01(x * 17 + y * 131) * 0.03f);
            if (y < 236 && y % 14 < 2) c = new Color(0.36f, 0.46f, 0.78f);
            if (x >= 30 && x <= 32) c = new Color(0.85f, 0.3f, 0.3f);
            if (x < 22 && (new Vector2(x - 10f, (y % 45) - 22f).magnitude < 5f)) c = new Color(0.36f, 0.24f, 0.14f);
            c.a = 1f;
            return c;
        });
    }
}
