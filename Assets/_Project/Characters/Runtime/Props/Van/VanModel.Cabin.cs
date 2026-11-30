using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The life lived in the old minibus: a lucky cat waving on the dash (its paw is a separate node the rig swings),
    /// cassette tapes and sunglasses on the dash top, a paper coffee cup in a clip-on holder, a full ashtray pulled
    /// out, a CB radio under the dash with its coiled cord and the mic on a hook, receipts under a strap on the
    /// driver's sun visor, a parking permit in the windscreen corner, rubber mats in the footwells (the driver's worn
    /// through at the heel), round speakers in the headliner, coat hooks, a fire extinguisher by the sliding door,
    /// and the warning triangle case and a jump lead behind the last row.
    /// </summary>
    public static partial class VanModel
    {
        /// <summary>Lucky cat on the dash (car space, the base under its feet; it faces the cabin).</summary>
        static readonly Vector3 CatAt = new Vector3(0.16f, 1.2f, 1.43f);
        /// <summary>The waving paw's shoulder pivot, relative to <see cref="CatAt"/>.</summary>
        static readonly Vector3 CatPawPivot = new Vector3(-0.022f, 0.062f, -0.004f);

        static void AddCabinClutter(VanMesh m)
        {
            LuckyCat(m);
            DashTop(m);
            UnderDash(m);
            Visor(m);
            Floor(m);
            Ceiling(m);
        }

        static void LuckyCat(VanMesh m)
        {
            Vector3 c = CatAt;
            m.Cyl(c, c + new Vector3(0f, 0.006f, 0f), 0.036f, MRed, 16);                                     // cushion
            m.RoundSlab(c + new Vector3(0f, 0.036f, 0f), new Vector3(0.052f, 0.06f, 0.044f), Quaternion.identity, 0.02f, MCeramic, 3);
            m.Sphere(c + new Vector3(0f, 0.086f, -0.002f), 0.029f, MCeramic, 14, 9);
            foreach (float s in new[] { -1f, 1f })
            {
                // ears, red inside; the eyes and the whiskers; a front paw on the lap
                var ear = Quaternion.Euler(0f, 0f, s * 20f);
                m.Box(c + new Vector3(s * 0.016f, 0.114f, 0f), new Vector3(0.014f, 0.016f, 0.008f), ear, MCeramic, 0.4f);
                m.Box(c + new Vector3(s * 0.016f, 0.113f, -0.0045f), new Vector3(0.008f, 0.01f, 0.002f), ear, MRed, 0.2f);
                m.Box(c + new Vector3(s * 0.011f, 0.091f, -0.029f), new Vector3(0.008f, 0.003f, 0.002f), Quaternion.Euler(0f, 0f, s * -12f), MInk, 0.1f);
                for (int k = 0; k < 2; k++)
                    m.Box(c + new Vector3(s * 0.021f, 0.079f + k * 0.005f, -0.026f), new Vector3(0.014f, 0.0012f, 0.001f), Quaternion.Euler(0f, 0f, s * (k == 0 ? -8f : 8f)), MInk, 0.1f);
            }
            m.Sphere(c + new Vector3(0f, 0.08f, -0.03f), 0.004f, MRed, 8, 5);                                 // nose
            m.Cyl(c + new Vector3(0f, 0.063f, 0f), c + new Vector3(0f, 0.069f, 0f), 0.026f, MRed, 16);        // collar
            m.Sphere(c + new Vector3(0f, 0.06f, -0.026f), 0.006f, MAmber, 8, 5);                               // bell
            m.RoundSlab(c + new Vector3(0.014f, 0.03f, -0.022f), new Vector3(0.022f, 0.03f, 0.012f), Quaternion.Euler(10f, 0f, 0f), 0.006f, MAmber, 3); // koban coin
            m.Sphere(c + new Vector3(0.015f, 0.05f, -0.022f), 0.008f, MCeramic, 8, 5);
        }

        /// <summary>The waving paw (own mesh): origin at the shoulder, the forearm up along +Y.</summary>
        static Mesh BuildCatPaw()
        {
            var m = new VanMesh(Slots);
            m.RoundSlab(new Vector3(0f, 0.012f, 0f), new Vector3(0.014f, 0.03f, 0.014f), Quaternion.identity, 0.006f, MCeramic, 3);
            m.Sphere(new Vector3(0f, 0.03f, -0.001f), 0.009f, MCeramic, 10, 6);
            m.Sphere(new Vector3(0f, 0.031f, -0.009f), 0.0035f, MRed, 6, 4);
            return m.ToMesh("Van_CatPaw");
        }

        static void DashTop(VanMesh m)
        {
            // two cassettes and a case, sunglasses folded by the driver's side
            float y = 1.203f;
            m.Box(new Vector3(-0.12f, y + 0.006f, 1.45f), new Vector3(0.11f, 0.012f, 0.07f), Quaternion.Euler(-8f, 12f, 0f), MInk, 0.2f);
            m.Box(new Vector3(-0.12f, y + 0.0125f, 1.449f), new Vector3(0.07f, 0.001f, 0.04f), Quaternion.Euler(-8f, 12f, 0f), MPaper, 0.1f);
            m.Box(new Vector3(-0.1f, y + 0.02f, 1.455f), new Vector3(0.1f, 0.011f, 0.064f), Quaternion.Euler(-8f, -20f, 0f), MLens, 0.3f);
            m.Box(new Vector3(-0.1f, y + 0.026f, 1.455f), new Vector3(0.06f, 0.001f, 0.036f), Quaternion.Euler(-8f, -20f, 0f), MRed, 0.1f);
            Vector3 g = new Vector3(-0.66f, y + 0.008f, 1.47f);
            var gr = Quaternion.Euler(-8f, 25f, 0f);
            foreach (float s in new[] { -1f, 1f })
            {
                m.Cyl(g + gr * new Vector3(s * 0.033f, 0f, 0f), g + gr * new Vector3(s * 0.033f, 0.004f, 0f), 0.024f, MInk, 14);
                m.Box(g + gr * new Vector3(s * 0.062f, 0.003f, 0.03f), new Vector3(0.004f, 0.003f, 0.07f), gr, MChrome, 0.2f);
            }
            m.Box(g + gr * new Vector3(0f, 0.004f, 0f), new Vector3(0.02f, 0.003f, 0.004f), gr, MChrome, 0.2f);
            // parking permit in the bottom left corner of the windscreen
            m.Box(new Vector3(-0.78f, 1.24f, 1.49f), new Vector3(0.09f, 0.06f, 0.001f), Quaternion.Euler(-45f, 0f, 0f), MPaper, 0.1f);
            m.Box(new Vector3(-0.78f, 1.247f, 1.4955f), new Vector3(0.06f, 0.012f, 0.0012f), Quaternion.Euler(-45f, 0f, 0f), MGreen, 0.1f);
        }

        static void UnderDash(VanMesh m)
        {
            // paper cup in a clip-on holder on the passenger's dash face
            Vector3 cup = new Vector3(0.74f, 0.99f, 1.29f);
            m.Box(cup + new Vector3(0f, -0.015f, 0.03f), new Vector3(0.02f, 0.05f, 0.02f), Quaternion.identity, MInk, 0.3f);
            m.Tube(Ring(cup + new Vector3(0f, 0.015f, 0f), 0.043f, 14), 0.004f, MInk, 5);
            m.Cyl(cup + new Vector3(0f, -0.03f, 0f), cup + new Vector3(0f, 0.07f, 0f), 0.033f, MPaper, 16, true, 0.041f);
            m.Cyl(cup + new Vector3(0f, 0.07f, 0f), cup + new Vector3(0f, 0.078f, 0f), 0.043f, MInk, 16);
            m.Box(cup + new Vector3(0f, 0.02f, -0.038f), new Vector3(0.035f, 0.045f, 0.002f), Quaternion.Euler(-6f, 0f, 0f), MRed, 0.1f);
            // the ashtray pulled out, full of butts
            Vector3 a = new Vector3(0.09f, 0.905f, 1.375f);
            m.BoxMinMax(a + new Vector3(-0.06f, -0.018f, -0.045f), a + new Vector3(0.06f, -0.012f, 0.04f), MDark, 0.3f);
            m.Box(a + new Vector3(0f, 0f, -0.045f), new Vector3(0.12f, 0.035f, 0.004f), Quaternion.identity, MChrome, 0.3f);
            m.Box(a + new Vector3(0f, -0.006f, -0.002f), new Vector3(0.105f, 0.01f, 0.07f), Quaternion.identity, MUnder, 0.6f);
            for (int k = 0; k < 6; k++)
            {
                var r = Quaternion.Euler(0f, k * 47f + 10f, (k % 2) * 12f);
                Vector3 p = a + new Vector3(-0.035f + (k % 3) * 0.035f, 0.002f, -0.022f + (k / 3) * 0.034f);
                m.Cyl(p + r * new Vector3(-0.016f, 0f, 0f), p + r * new Vector3(0.004f, 0f, 0f), 0.0045f, MPaper, 6);
                m.Cyl(p + r * new Vector3(0.004f, 0f, 0f), p + r * new Vector3(0.016f, 0f, 0f), 0.0046f, MAmber, 6);
            }
            // CB radio hung under the dash in the middle, the coiled cord down to the mic on its hook
            Vector3 cb = new Vector3(0.12f, 0.8f, 1.38f);
            m.Box(cb, new Vector3(0.17f, 0.05f, 0.13f), Quaternion.identity, MInk, 0.3f);
            m.Box(cb + new Vector3(0f, 0f, -0.066f), new Vector3(0.16f, 0.042f, 0.003f), Quaternion.identity, MDark, 0.2f);
            m.Box(cb + new Vector3(-0.035f, 0.006f, -0.068f), new Vector3(0.05f, 0.016f, 0.002f), Quaternion.identity, MAmber, 0.1f);
            for (int k = 0; k < 2; k++) m.Cyl(cb + new Vector3(0.03f + k * 0.035f, 0f, -0.067f), cb + new Vector3(0.03f + k * 0.035f, 0f, -0.08f), 0.008f, MChrome, 8);
            foreach (float s in new[] { -1f, 1f }) m.Box(cb + new Vector3(s * 0.09f, 0.03f, 0f), new Vector3(0.006f, 0.08f, 0.04f), Quaternion.identity, MDark, 0.3f);
            Vector3 hook = new Vector3(0.27f, 0.935f, 1.395f), mic = hook + new Vector3(0f, -0.055f, -0.012f);
            m.Box(hook, new Vector3(0.02f, 0.03f, 0.01f), Quaternion.identity, MChrome, 0.3f);
            m.RoundSlab(mic, new Vector3(0.05f, 0.075f, 0.03f), Quaternion.Euler(0f, 0f, 4f), 0.012f, MInk, 3);
            m.Box(mic + new Vector3(0.026f, 0.005f, 0f), new Vector3(0.006f, 0.025f, 0.014f), Quaternion.identity, MDark, 0.3f);
            Coil(m, cb + new Vector3(0.05f, -0.02f, -0.065f), mic + new Vector3(0f, -0.04f, 0f), 0.11f);
        }

        static List<Vector3> Ring(Vector3 c, float r, int n)
        {
            var o = new List<Vector3>();
            for (int k = 0; k <= n; k++)
            {
                float a = k * Mathf.PI * 2f / n;
                o.Add(c + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
            return o;
        }

        /// <summary>A coiled cord hanging from a to b, sagging by <paramref name="sag"/>.</summary>
        static void Coil(VanMesh m, Vector3 a, Vector3 b, float sag)
        {
            var pts = new List<Vector3>();
            const int n = 150;
            Vector3 prev = a;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 c = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;
                Vector3 tan = (Vector3.Lerp(a, b, t + 0.01f) + Vector3.down * Mathf.Sin((t + 0.01f) * Mathf.PI) * sag - c).normalized;
                Vector3 u = Vector3.Cross(tan, Vector3.forward).normalized, v = Vector3.Cross(tan, u);
                float ang = t * 22f * Mathf.PI * 2f;
                pts.Add(c + (u * Mathf.Cos(ang) + v * Mathf.Sin(ang)) * 0.008f);
            }
            m.Tube(pts, 0.0022f, MInk, 4);
        }

        static void Visor(VanMesh m)
        {
            // receipts and a fuel card tucked under an elastic strap on the driver's visor (the side facing the driver)
            float vy = YRoof(0.8f) - 0.08f, vz = 0.8f - 0.012f;
            m.Box(new Vector3(-0.42f, vy + 0.02f, vz), new Vector3(0.36f, 0.018f, 0.003f), Quaternion.identity, MDark, 0.2f);
            float[] xs = { -0.5f, -0.44f, -0.35f };
            float[] rz = { 8f, -5f, 12f };
            for (int k = 0; k < 3; k++)
                m.Box(new Vector3(xs[k], vy + 0.045f - k * 0.006f, vz + 0.001f - k * 0.0006f), new Vector3(0.055f, 0.12f, 0.0012f), Quaternion.Euler(0f, 0f, rz[k]), k == 2 ? MAmber : MPaper, 0.1f);
        }

        static void Floor(VanMesh m)
        {
            // rubber mats in the front footwells; the driver's worn through at the heel
            foreach (float x in new[] { -SeatX, SeatX })
                m.BoxMinMax(new Vector3(x - 0.2f, YFloor, 0.98f), new Vector3(x + 0.2f, YFloor + 0.007f, 1.4f), MFloor, 0.2f);
            m.Cyl(new Vector3(-0.42f, YFloor + 0.0072f, 1.25f), new Vector3(-0.42f, YFloor + 0.0076f, 1.25f), 0.05f, MCarpet, 14);
            // fire extinguisher in its bracket by the sliding door
            Vector3 e = new Vector3(0.8f, YFloor + 0.02f, 0.42f);
            m.Cyl(e, e + new Vector3(0f, 0.27f, 0f), 0.045f, MRed, 16);
            m.Sphere(e + new Vector3(0f, 0.27f, 0f), 0.044f, MRed, 14, 6);
            m.Cyl(e + new Vector3(0f, 0.3f, 0f), e + new Vector3(0f, 0.335f, 0f), 0.014f, MChrome, 10);
            m.Box(e + new Vector3(-0.012f, 0.35f, 0f), new Vector3(0.06f, 0.01f, 0.018f), Quaternion.Euler(0f, 0f, 12f), MInk, 0.3f);
            m.Tube(new List<Vector3> { e + new Vector3(0.012f, 0.33f, 0f), e + new Vector3(0.05f, 0.3f, -0.01f), e + new Vector3(0.05f, 0.1f, -0.02f) }, 0.006f, MInk, 6);
            foreach (float h in new[] { 0.08f, 0.2f }) m.Tube(Ring(e + new Vector3(0f, h, 0f), 0.048f, 14), 0.004f, MDark, 5);
            // behind the last row: the warning triangle case leaning on the tailgate, a jump lead
            m.Box(new Vector3(-0.66f, YFloor + 0.13f, -2.37f), new Vector3(0.45f, 0.24f, 0.05f), Quaternion.Euler(-10f, 0f, 2f), MRed, 0.4f);
            m.Tube(new List<Vector3> { new(0.3f, YFloor + 0.01f, -2.36f), new(0.42f, YFloor + 0.012f, -2.3f), new(0.56f, YFloor + 0.01f, -2.36f), new(0.44f, YFloor + 0.014f, -2.39f), new(0.34f, YFloor + 0.012f, -2.33f) }, 0.007f, MRed, 6);
            m.Tube(new List<Vector3> { new(0.32f, YFloor + 0.024f, -2.34f), new(0.47f, YFloor + 0.026f, -2.29f), new(0.6f, YFloor + 0.022f, -2.35f) }, 0.007f, MInk, 6);
        }

        static void Ceiling(VanMesh m)
        {
            // round speakers in the headliner over the second row, coat hooks over the sliding door
            foreach (float x in new[] { -0.55f, 0.55f })
            {
                float y = YRoof(-0.25f) - 0.067f;
                m.Cyl(new Vector3(x, y, -0.25f), new Vector3(x, y - 0.006f, -0.25f), 0.06f, MDark, 18);
                m.Cyl(new Vector3(x, y - 0.006f, -0.25f), new Vector3(x, y - 0.007f, -0.25f), 0.05f, MInk, 18);
                for (int k = -3; k <= 3; k++) m.Box(new Vector3(x + k * 0.013f, y - 0.0075f, -0.25f), new Vector3(0.004f, 0.001f, 0.09f * Mathf.Sqrt(1f - k * k / 12.5f)), Quaternion.identity, MDark, 0.1f);
            }
            foreach (float z in new[] { -1.04f, -1.74f })
            {
                Vector3 h = new Vector3(0.84f, YRoof(z) - 0.2f, z);
                m.Box(h, new Vector3(0.012f, 0.04f, 0.025f), Quaternion.identity, MDark, 0.3f);
                m.Tube(new List<Vector3> { h + new Vector3(-0.006f, -0.01f, 0f), h + new Vector3(-0.03f, -0.025f, 0f), h + new Vector3(-0.034f, -0.005f, 0f) }, 0.004f, MChrome, 5);
            }
        }
    }
}
