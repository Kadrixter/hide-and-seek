using System.Collections.Generic;
using UnityEngine;
using TRing = HideAndSeek.Characters.KlocekMeshBuilder.Ring;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Torso wearables with cloth hanging from the hips (<see cref="WearJoint.Flap"/>, moved by
    /// <see cref="KlocekWearFlapSim"/>): the butcher's apron (item 5) and the wizard robe (item 21).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        static void Apron(KlocekWearBuilder b)
        {
            // Striped butcher's apron (bib, neck strap, ties with a bow at the back, skirt that moves with the legs) over a white tee.
            var t = TorsoRings(0.665f);
            b.Tex(WearTex.Cotton, null, 1.2f);
            TorsoShell(b, WearTone.White, t);
            UpperSleeves(b, WearTone.White, 1.08f, 0.088f, 0.004f);
            RibCollar(b, WearTone.White);
            b.Tex(WearTex.Pinstripe, WearTone.Deep, 1.2f);
            Patch(b, WearTone.Main, t, 0f, 1.04f, 0.22f, 0.37f, 0.008f, 0.014f, 0.006f);
            Patch(b, WearTone.Main, t, 0f, 0.765f, 0.41f, 0.2f, 0.012f, 0.014f, 0.006f);
            b.Pair(UpperLeg, 0.1f, 0.535f, 0.144f, 0.205f, 0.29f, 0.012f, 0.005f, WearTone.Main);
            b.Tex(WearTex.Canvas, null, 0.6f);
            BandOn(b, WearTone.Main, t, 0.84f, 0.862f, 0.003f, 24, 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                var path = new System.Collections.Generic.List<Vector3> { TV(s * 0.095f, 1.205f, Fz(t, s * 0.095f, 1.205f) + 0.009f) };
                var nrm = new System.Collections.Generic.List<Vector3> { Vector3.forward };
                for (int d = 30; d <= 150; d += 30)
                {
                    Vector3 dir = TV(0f, Mathf.Sin(d * Mathf.Deg2Rad), Mathf.Cos(d * Mathf.Deg2Rad));
                    path.Add(Surf(t, TV(s * 0.15f, 1.22f, 0f), dir, 0.001f));
                    nrm.Add(dir);
                }
                path.Add(TV(s * 0.02f, 1.29f, Fz(t, 0f, 1.29f, -1f) - 0.001f));
                nrm.Add(Vector3.back);
                FlatStrip(b, Body, WearTone.Main, path, nrm, new[] { 0.009f }, 0.004f);
            }
            float zb = Fz(t, 0f, 0.85f, -1f) - 0.01f;
            b.Ball(Body, WearTone.Main, 0.03f, 0.855f, zb, 0.03f, 0.018f, 0.01f, 8, 3, 2f, true);
            b.Pair(Body, 0.02f, 0.80f, zb, 0.016f, 0.09f, 0.008f, 0.003f, WearTone.Main);
            b.Tex(WearTex.Canvas, null, 0.6f);
            Patch(b, WearTone.Main, t, -0.045f, 1.10f, 0.08f, 0.085f, 0.013f, 0.012f, 0.004f);
            b.Tex(WearTex.Plastic);
            b.Tube(Body, WearTone.Black, 6, new[] { 0.0055f }, new[] { TV(-0.025f, 1.12f, Fz(t, -0.025f, 1.12f) + 0.012f), TV(-0.025f, 1.18f, Fz(t, -0.025f, 1.18f) + 0.012f) }, false, 2);
            b.Plain();
            foreach (var (x, y, r) in new[] { (0.09f, 0.97f, 0.022f), (-0.12f, 0.82f, 0.015f), (0.05f, 1.15f, 0.01f), (0.14f, 0.74f, 0.012f) })
                b.Ball(Body, WearTone.Red, x, y, Fz(t, x, y) + 0.01f + (y < 0.865f ? 0.004f : 0f), r, r * 0.8f, 0.003f, 8, 3);
            b.Ball(UpperLeg, WearTone.Red, 0.07f, 0.48f, 0.15f, 0.02f, 0.014f, 0.003f, 8, 3);
        }

        static void WizardRobe(KlocekWearBuilder b)
        {
            // Wizard robe: star-strewn cloth, wide bell sleeves with gold trim, gold-edged front and neckline, a rope
            // belt with a tassel, the robe running on over the thighs.
            var t = TorsoRings(0.64f, 0.008f, 0.004f);
            b.Tex(WearTex.Stars, WearTone.Gold, 0.9f);
            TorsoShell(b, WearTone.Main, t);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.092f);
            LowerSleeves(b, WearTone.Main, 0.79f, 0.086f, 0.05f);
            CoatSkirt(b, WearTone.Main, 0.58f, 0.44f, 0.01f);
            b.Tex(WearTex.Felt);
            Band(b, LowerArm, WearTone.Gold, 12, ArmX, 0f, 0.784f, 0.804f, 0.14f, 0.14f, 4f, 0.007f, true);
            Strip(b, WearTone.Gold, t, new[] { new Vector2(0f, 0.645f), new Vector2(0f, 1.15f) }, new[] { 0.014f }, 0.002f, 1f, 0.001f);
            for (int s = -1; s <= 1; s += 2)
                Strip(b, WearTone.Gold, t, new[] { new Vector2(s * 0.13f, 1.336f), new Vector2(s * 0.07f, 1.24f), new Vector2(s * 0.003f, 1.15f) }, new[] { 0.013f }, 0.002f, 1f, 0.001f);
            RibCollar(b, WearTone.Gold, 0.135f, 0.12f, 1.344f);
            b.Tex(WearTex.Canvas, null, 0.4f);
            BandOn(b, WearTone.Gold, t, 0.84f, 0.858f, 0.003f, 20, 0.004f);
            float z = Fz(t, -0.07f, 0.85f);
            b.Tube(Body, WearTone.Gold, 6, new[] { 0.006f, 0.005f }, new[] { TV(-0.07f, 0.85f, z + 0.008f), TV(-0.075f, 0.79f, z + 0.01f), TV(-0.07f, 0.73f, z + 0.009f) }, false, 1);
            b.Tex(WearTex.Fur, null, 0.4f);
            b.Ball(Body, WearTone.Gold, -0.07f, 0.71f, z + 0.01f, 0.014f, 0.028f, 0.014f, 8, 4);
        }
    }
}
