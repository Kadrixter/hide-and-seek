using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Vinyl record on the turntable platter (2026-12-02, replaces a square textured quad): a round 12" disc with a
    /// raised rim bead and a thin edge, planar UVs over a radial texture (label with a paper ring, fine grooves split
    /// into tracks, glossy run-out area, dust).
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private const float VinylR = 0.149f;

        /// <summary>Adds the record (child of the spinning platter) with its bottom at local height <paramref name="y"/>.</summary>
        private static GameObject VinylRecord(Transform platter, float y)
        {
            var mat = Mat("LobbyVinyl", Color.white, VinylTex(), 0.82f, Vector2.one);
            return MeshObj("Record", platter, SaveMesh(VinylMesh(), "VinylRecord2"), mat, new Vector3(0f, y, 0f));
        }

        /// <summary>Rings (radius, height, normal tilt) from the centre out; then the edge down to the bottom.</summary>
        private static Mesh VinylMesh()
        {
            const int seg = 96;
            // label slightly raised, grooved area, raised rim bead, rounded edge
            var rings = new List<(float r, float h, float tilt)>
            {
                (0f, 0.0022f, 0f), (0.048f, 0.0022f, 0f), (0.0505f, 0.0017f, 0f), (0.1425f, 0.0017f, 0f),
                (0.1445f, 0.0021f, -0.25f), (0.1465f, 0.0024f, 0f), (0.1482f, 0.0019f, 0.5f), (VinylR, 0.001f, 1.2f),
            };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            for (int k = 0; k < rings.Count; k++)
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                var (r, h, tilt) = rings[k];
                v.Add(new Vector3(c * r, h, s * r));
                n.Add(new Vector3(c * tilt, 1f, s * tilt).normalized);
                uv.Add(new Vector2(0.5f + c * r / (2f * VinylR), 0.5f + s * r / (2f * VinylR)));
            }
            int w = seg + 1;
            for (int k = 0; k < rings.Count - 1; k++)
            for (int i = 0; i < seg; i++)
            {
                int a = k * w + i, b = a + 1, c2 = a + w, d = c2 + 1;
                tri.Add(a); tri.Add(b); tri.Add(c2);
                tri.Add(b); tri.Add(d); tri.Add(c2);
            }
            // edge: straight down to the bottom (the underside rests on the platter, not drawn)
            int e0 = v.Count;
            for (int j = 0; j < 2; j++)
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f, c = Mathf.Cos(a), s = Mathf.Sin(a);
                v.Add(new Vector3(c * VinylR, j == 0 ? 0.001f : 0f, s * VinylR));
                n.Add(new Vector3(c, 0f, s));
                uv.Add(new Vector2(0.5f + c * 0.499f, 0.5f + s * 0.499f));
            }
            for (int i = 0; i < seg; i++)
            {
                int a = e0 + i, b = a + 1, c2 = a + w, d = c2 + 1;
                tri.Add(a); tri.Add(b); tri.Add(c2);
                tri.Add(b); tri.Add(d); tri.Add(c2);
            }
            var m = new Mesh { name = "VinylRecord" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetUVs(0, uv);
            m.SetTriangles(tri, 0);
            FixWinding(v, n, tri);
            m.SetTriangles(tri, 0);
            m.RecalculateBounds();
            m.RecalculateTangents();
            return m;
        }

        /// <summary>Radial record texture: r = 1 at the edge of the disc.</summary>
        private static Texture2D VinylTex() => SmoothTex("lobby3_vinyl2", 512, 512, (x, y) =>
        {
            float u = (x + 0.5f) / 256f - 1f, v = (y + 0.5f) / 256f - 1f, r = Mathf.Sqrt(u * u + v * v);
            float ang = Mathf.Atan2(v, u);
            float lab = 0.048f / VinylR;
            if (r < 0.03f) return new Color(0.05f, 0.05f, 0.05f);
            if (r < lab)
            {
                // paper label: faded red, cream ring, printed lines, a little wear
                var red = new Color(0.62f, 0.12f, 0.1f) * (0.9f + Hash01(x * 31 + y * 977) * 0.1f);
                if (r > lab * 0.86f && r < lab * 0.9f) return new Color(0.86f, 0.78f, 0.6f);
                if (r > lab * 0.55f && r < lab * 0.72f && v > 0.05f && Mathf.Repeat(ang * 9f, 1f) < 0.7f && Mathf.Abs(Mathf.Repeat(r * 70f, 1f) - 0.5f) < 0.22f)
                    return new Color(0.9f, 0.84f, 0.7f); // title lettering band
                if (r > lab * 0.42f && r < lab * 0.5f && v < -0.02f) return new Color(0.88f, 0.8f, 0.62f); // catalogue no.
                float wear = Mathf.PerlinNoise(u * 40f, v * 40f) > 0.72f ? 0.85f : 1f;
                return red * wear;
            }
            if (r > 0.995f) return new Color(0.08f, 0.08f, 0.085f);
            // grooves: very fine rings, track gaps (smooth, darker), lead-in near the rim, run-out by the label
            float g = 0.045f + 0.02f * (0.5f + 0.5f * Mathf.Sin(r * 1400f)) + 0.012f * Mathf.Sin(r * 310f);
            float[] gaps = { 0.47f, 0.58f, 0.7f, 0.81f, 0.9f };
            foreach (float gp in gaps) if (Mathf.Abs(r - gp) < 0.0045f) g = 0.03f;
            if (r < 0.39f) g = 0.032f + 0.004f * Mathf.Sin(r * 200f); // run-out
            if (r > 0.955f) g = 0.06f;
            // sheen: two soft bright sectors (light catching the grooves), dust
            g *= 1f + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Cos(ang)), 6f);
            if (Hash01(x * 7919 + y * 104729) > 0.9994f) g = 0.16f; // a little dust
            return new Color(g, g, g * 1.05f);
        });
    }
}
