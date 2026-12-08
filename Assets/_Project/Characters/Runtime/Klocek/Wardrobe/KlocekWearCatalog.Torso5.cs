using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>Torso items 15..19 (varsity jacket, denim jacket, argyle jumper, basketball jersey, racing suit) and the stroke font of their glyphs; pieces in .TorsoParts5.cs.</summary>
    public static partial class KlocekWearCatalog
    {
        static Vector2 XY(float x, float y) => new Vector2(x, y);

        /// <summary>
        /// Varsity jacket: boiled-wool body bloused over a striped rib hem, cream leather sleeves, striped rib collar and
        /// cuffs, a row of metal snaps, a chenille letter on the chest, leather-trimmed welt pockets, a big number on the back.
        /// </summary>
        static void VarsityJacket(KlocekWearBuilder b)
        {
            var t = TorsoRings(0.70f, 0.012f, -0.006f, 0.002f);
            b.Tex(WearTex.Wool, null, 1f);
            TorsoShell(b, WearTone.Main, t);
            b.Tex(WearTex.Leather, null, 1f);
            UpperSleeves(b, WearTone.Cream, 0.995f, 0.093f, 0f, 10);
            LowerSleeves(b, WearTone.Cream, 0.81f, 0.09f, 0f, 10);
            b.Tex(WearTex.StripesH, WearTone.Cream, 0.3f);
            Band(b, Body, WearTone.Main, 24, 0f, 0f, 0.652f, 0.712f, 0.229f, 0.152f, 6f, 0.016f);
            Band(b, LowerArm, WearTone.Main, 8, ArmX, 0f, 0.762f, 0.822f, 0.085f, 0.085f, 4f, 0.021f, true);
            RibCollar(b, WearTone.Main, 0.15f, 0.13f, 1.346f);
            // Snap front: the seam and five snaps.
            b.Tex(WearTex.Wool, null, 0.6f);
            Line(b, WearTone.Deep, t, new[] { XY(0f, 0.712f), XY(0f, 1.0f), XY(0f, 1.305f) }, new[] { 0.0025f }, 0.0025f);
            b.Tex(WearTex.Metal);
            for (int i = 0; i < 5; i++)
            {
                float y = 0.765f + i * 0.122f;
                RimButton(b, WearTone.Silver, 0f, y, Fz(t, 0f, y) + 0.001f, 0.011f);
            }
            // Welt pockets: leather welt with a dark opening.
            for (int s = -1; s <= 1; s += 2)
            {
                b.Tex(WearTex.Leather);
                Line(b, WearTone.Cream, t, new[] { XY(s * 0.155f, 0.755f), XY(s * 0.125f, 0.885f) }, new[] { 0.011f }, 0.006f, 1f, 0f);
                b.Plain();
                Line(b, WearTone.Deep, t, new[] { XY(s * 0.1535f, 0.765f), XY(s * 0.1265f, 0.875f) }, new[] { 0.0025f }, 0.0045f, 1f, 0.004f);
            }
            // Chenille letter on the left chest, a big number on the back.
            Glyphs(b, WearTone.Cream, WearTone.Deep, "K", -0.105f, 1.135f, 0.125f, PlaneZ(t, -0.105f, 1.135f, 0.09f, 0.125f), 1f,
                0.12f, 0.007f, 0.72f, 0.1f, WearTex.Fur, WearTex.Felt);
            Glyphs(b, WearTone.Cream, WearTone.Deep, "47", 0f, 1.0f, 0.2f, PlaneZ(t, 0f, 1.0f, 0.24f, 0.2f, -1f), -1f,
                0.1f, 0.008f, 0.6f, 0.14f, WearTex.Felt, WearTex.Felt);
            // Arched lettering over the number (the reader's left to right = +X on the back).
            for (int i = 0; i < 3; i++)
            {
                float lx = (i - 1) * 0.08f, ly = i == 1 ? 1.198f : 1.176f;
                Glyphs(b, WearTone.Cream, null, "HNS".Substring(i, 1), lx, ly, 0.066f, PlaneZ(t, lx, ly, 0.06f, 0.066f, -1f), -1f, 0.13f, 0f, 0.72f, 0f, WearTex.Felt);
            }
        }

        /// <summary>
        /// Trucker denim jacket: pointed chest flaps with copper buttons, V seams down to the waistband, tan stitching,
        /// adjuster tabs, buttoned cuffs with a slit, a red tag, back yoke and seams, a leather patch and a sherpa collar.
        /// </summary>
        static void DenimJacket(KlocekWearBuilder b)
        {
            var t = TorsoRings(0.67f, 0.006f, 0.006f);
            b.Tex(WearTex.Denim, WearTone.Light, 1.1f);
            TorsoShell(b, WearTone.Main, t, 20);
            b.Tex(WearTex.Denim, null, 1.1f);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.09f, 0f, 8);
            LowerSleeves(b, WearTone.Main, 0.8f, 0.086f, 0f, 8);
            Band(b, LowerArm, WearTone.Main, 8, ArmX, 0f, 0.762f, 0.812f, 0.091f, 0.091f, 4f, 0.027f, true);
            BandOn(b, WearTone.Main, t, 0.655f, 0.71f, 0.003f, 16);
            // Pointed chest flaps (finer weave) with copper buttons.
            // Pointed chest flaps and the placket, worn lighter at the edges.
            b.Tex(WearTex.Denim, null, 0.6f);
            for (int s = -1; s <= 1; s += 2)
                Line(b, WearTone.Light, t, new[] { XY(s * 0.1f, 1.185f), XY(s * 0.1f, 1.152f), XY(s * 0.1f, 1.122f) }, new[] { 0.047f, 0.047f, 0.006f }, 0.007f, 1f, 0.003f);
            Line(b, WearTone.Light, t, new[] { XY(0f, 0.712f), XY(0f, 1.3f) }, new[] { 0.021f }, 0.004f);
            // Tan double stitching: front yoke, placket edges, V seams; back yoke and panel seams.
            b.Tex(WearTex.Cotton, null, 0.5f);
            const float sw = 0.0022f, st = 0.0026f;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int k = 0; k < 2; k++)
                    Line(b, WearTone.Tan, t, new[] { XY(s * 0.022f, 1.21f - k * 0.007f), XY(s * 0.205f, 1.245f - k * 0.007f) }, new[] { sw }, st);
                Line(b, WearTone.Tan, t, new[] { XY(s * 0.014f, 0.712f), XY(s * 0.014f, 1.3f) }, new[] { sw }, st, 1f, 0.0052f);
                Line(b, WearTone.Tan, t, new[] { XY(s * 0.1f - 0.039f, 1.152f), XY(s * 0.1f, 1.131f), XY(s * 0.1f + 0.039f, 1.152f) }, new[] { sw }, st, 1f, 0.0102f);
                Line(b, WearTone.Tan, t, new[] { XY(s * 0.1f, 1.118f), XY(s * 0.058f, 0.712f) }, new[] { sw }, st);
                Line(b, WearTone.Tan, t, new[] { XY(s * 0.1f, 1.118f), XY(s * 0.152f, 0.712f) }, new[] { sw }, st);
                Line(b, WearTone.Tan, t, new[] { XY(s * 0.085f, 1.175f), XY(s * 0.085f, 0.712f) }, new[] { sw }, st, -1f);
            }
            Line(b, WearTone.Tan, t, new[] { XY(-0.215f, 1.225f), XY(0f, 1.175f), XY(0.215f, 1.225f) }, new[] { sw }, st, -1f);
            Line(b, WearTone.Tan, t, new[] { XY(-0.215f, 1.217f), XY(0f, 1.167f), XY(0.215f, 1.217f) }, new[] { sw }, st, -1f);
            // Copper buttons: placket, flaps.
            b.Tex(WearTex.Metal);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.78f + i * 0.135f;
                RimButton(b, WearTone.Rust, 0f, y, Fz(t, 0f, y) + 0.003f, 0.011f, 1f, 5);
            }
            for (int s = -1; s <= 1; s += 2) b.Ball(Body, WearTone.Rust, s * 0.1f, 1.14f, Fz(t, s * 0.1f, 1.14f) + 0.0105f, 0.009f, 0.009f, 0.004f, 6, 2);
            // Cuff buttons and slits, waistband tabs.
            b.Ball(LowerArm, WearTone.Rust, ArmX + 0.093f, 0.787f, -0.035f, 0.004f, 0.009f, 0.009f, 4, 2, 2f, true);
            b.Tex(WearTex.Denim, null, 0.6f);
            b.Pair(LowerArm, ArmX + 0.0845f, 0.84f, -0.05f, 0.004f, 0.055f, 0.005f, 0.0012f, WearTone.Deep);
            float sx = Surf(t, TV(0f, 0.683f, -0.07f), Vector3.right).x + 0.003f;
            b.Pair(Body, sx + 0.004f, 0.683f, -0.07f, 0.012f, 0.03f, 0.06f, 0.004f, WearTone.Main);
            // Red tag at the left pocket, leather patch on the back over the waistband.
            b.Plain();
            b.Box(Body, -0.151f, 1.16f, Fz(t, -0.14f, 1.16f) + 0.001f, 0.014f, 0.02f, 0.006f, 0.002f, WearTone.Red);
            b.Tex(WearTex.Leather, null, 0.5f);
            Patch(b, WearTone.Brown, t, 0.1f, 0.745f, 0.065f, 0.035f, 0.004f, 0.012f, 0.004f, -1f);
            // Sherpa collar: one fleece band from the nape round the sides of the neck to two wide pointed lapels on the
            // yoke beside the placket, each lapel on a darker denim rim that outlines it.
            b.Tex(WearTex.Denim, null, 0.6f);
            Line(b, WearTone.Deep, t, new[] { XY(0.093f, 1.312f), XY(0.1f, 1.255f), XY(0.118f, 1.186f) }, new[] { 0.051f, 0.042f, 0.008f }, 0.004f, 1f, 0.001f, true);
            b.Tex(WearTex.Fur, null, 0.5f);
            var p = new[]
            {
                TopPoint(t, 0f, -0.136f), TopPoint(t, 0.125f, -0.105f), TopPoint(t, 0.15f, 0.02f),
                TV(0.093f, 1.312f, Fz(t, 0.093f, 1.312f)), TV(0.1f, 1.255f, Fz(t, 0.1f, 1.255f)), TV(0.115f, 1.193f, Fz(t, 0.115f, 1.193f)),
            };
            BandOver(b, WearTone.Cream, t, p, new[] { 0.03f, 0.029f, 0.028f, 0.045f, 0.036f, 0.005f }, 0.009f, 0.003f, true);
        }

        /// <summary>Argyle V-neck jumper: knit diamonds, a ribbed V framing bare skin, rib hem and cuffs.</summary>
        static void ArgyleJumper(KlocekWearBuilder b)
        {
            var t = TorsoRings(0.668f, 0.004f, 0.004f);
            b.Tex(WearTex.Argyle, WearTone.Pale, 1.15f);
            TorsoShell(b, WearTone.Main, t);
            b.Tex(WearTex.Knit, null, 1f);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.088f);
            LowerSleeves(b, WearTone.Main, 0.8f, 0.083f);
            b.Tex(WearTex.Knit, null, 0.45f);
            Band(b, Body, WearTone.Dark, 24, 0f, 0f, 0.655f, 0.71f, 0.232f, 0.155f, 6f);
            Cuffs(b, WearTone.Dark, 0.762f, 0.815f, 0.087f);
            SkinV(b, t, 0.058f, 1.14f);
            b.Tex(WearTex.Knit, null, 0.35f);
            VBands(b, WearTone.Dark, t, 0.058f, 1.14f, 0.016f, 0.0075f);
        }

        /// <summary>
        /// Basketball jersey: sleeveless mesh with two-tone bindings round the V-neck and the armholes, patterned side
        /// panels with slits, an outlined number front and back, an arched name bar, a league badge and a hem tag.
        /// </summary>
        static void BasketballJersey(KlocekWearBuilder b)
        {
            var t = TorsoRings(0.655f, 0.002f, 0.002f);
            b.Tex(WearTex.Mesh, null, 0.6f);
            TorsoShell(b, WearTone.Main, t, 20);
            SkinV(b, t, 0.05f, 1.255f);
            b.Tex(WearTex.Cotton, null, 0.6f);
            VBands(b, WearTone.Accent, t, 0.05f, 1.255f, 0.012f, 0.005f);
            Armholes(b, WearTone.Accent, t, 0.15f, 0.27f, 0.013f, 0.005f, 0.001f, 10);
            BandOn(b, WearTone.Accent, t, 0.652f, 0.678f, 0.002f, 24);
            b.Plain();
            Armholes(b, WearTone.White, t, 0.15f, 0.27f, 0.0042f, 0.0045f, 0.005f, 10);
            VBands(b, WearTone.White, t, 0.05f, 1.255f, 0.0042f, 0.0045f, 0.005f, false);
            // Side panels with a zigzag, slits at the hem.
            b.Tex(WearTex.Zigzag, WearTone.White, 0.45f);
            SideLine(b, WearTone.Accent, t, new[] { XY(0f, 0.68f), XY(0f, 0.86f), XY(0f, 1.03f) }, new[] { 0.042f, 0.04f, 0.03f }, 0.004f);
            b.Plain();
            SideLine(b, WearTone.Deep, t, new[] { XY(0f, 0.653f), XY(0f, 0.705f) }, new[] { 0.0035f }, 0.004f, 0.004f);
            // Numbers, the arched name bar, the badge and the tag.
            Glyphs(b, WearTone.Accent, WearTone.White, "24", 0f, 0.97f, 0.15f, PlaneZ(t, 0f, 0.97f, 0.18f, 0.15f), 1f, 0.11f, 0.007f);
            Glyphs(b, WearTone.Accent, WearTone.White, "24", 0f, 0.97f, 0.22f, PlaneZ(t, 0f, 0.97f, 0.26f, 0.22f, -1f), -1f, 0.1f, 0.008f);
            b.Tex(WearTex.Cotton, null, 0.5f);
            Line(b, WearTone.Accent, t, new[] { XY(-0.12f, 1.135f), XY(-0.06f, 1.162f), XY(0f, 1.17f), XY(0.06f, 1.162f), XY(0.12f, 1.135f) }, new[] { 0.014f }, 0.005f, -1f);
            b.Plain();
            Line(b, WearTone.White, t, new[] { XY(-0.11f, 1.138f), XY(-0.06f, 1.162f), XY(0f, 1.17f), XY(0.06f, 1.162f), XY(0.11f, 1.138f) }, new[] { 0.0035f }, 0.0045f, -1f, 0.0045f);
            Line(b, WearTone.Accent, t, new[] { XY(-0.105f, 1.205f), XY(-0.105f, 1.18f), XY(-0.105f, 1.155f) }, new[] { 0.021f, 0.021f, 0.003f }, 0.005f);
            Line(b, WearTone.White, t, new[] { XY(-0.105f, 1.2f), XY(-0.105f, 1.18f), XY(-0.105f, 1.164f) }, new[] { 0.014f, 0.014f, 0.002f }, 0.0045f, 1f, 0.0045f);
            Patch(b, WearTone.White, t, 0.13f, 0.7f, 0.04f, 0.026f, 0.004f, 0.012f, 0.003f);
            Patch(b, WearTone.Black, t, 0.13f, 0.7f, 0.028f, 0.012f, 0.0072f, 0.012f, 0.002f);
        }

        /// <summary>
        /// Racing suit top: quilted panels, two-tone wedges on the sides and sleeves, a checkered chest band, shoulder
        /// epaulettes, a stand collar with a tab, a zip under a placket, a belt, sponsor patches, numbers in white roundels.
        /// </summary>
        static void RacingSuit(KlocekWearBuilder b)
        {
            var t = TorsoRings(0.665f, 0.006f, 0.008f);
            b.Tex(WearTex.Quilt, null, 0.7f);
            TorsoShell(b, WearTone.Main, t, 20);
            b.Tex(WearTex.Canvas, null, 1.4f);
            UpperSleeves(b, WearTone.Main, 0.995f, 0.09f, 0f, 8);
            LowerSleeves(b, WearTone.Main, 0.8f, 0.085f, 0f, 8);
            // Contrast wedges on the sides and the outer sleeves.
            SideLine(b, WearTone.Deep, t, new[] { XY(0f, 0.67f), XY(0f, 0.86f), XY(0f, 1.07f) }, new[] { 0.085f, 0.06f, 0.006f }, 0.004f);
            FlatStrip(b, UpperArm, WearTone.Deep, new[] { TV(ArmX + 0.0905f, 1.27f, 0f), TV(ArmX + 0.0905f, 1.13f, 0f), TV(ArmX + 0.0905f, 1.0f, 0f) },
                new[] { Vector3.right, Vector3.right, Vector3.right }, new[] { 0.06f, 0.04f, 0.006f }, 0.004f, true, 4);
            b.Tex(WearTex.Rubber);
            Band(b, Body, WearTone.Deep, 16, 0f, 0.004f, 1.302f, 1.346f, 0.152f, 0.135f, 3.4f, 0.024f, false, 0.004f);
            Band(b, LowerArm, WearTone.Deep, 8, ArmX, 0f, 0.762f, 0.81f, 0.089f, 0.089f, 4f, 0.025f, true);
            BandOn(b, WearTone.Deep, t, 0.86f, 0.905f, 0.004f, 20);
            b.Tex(WearTex.Canvas, null, 0.5f);
            b.Box(Body, -0.02f, 1.326f, 0.147f, 0.05f, 0.02f, 0.008f, 0.003f, WearTone.Black);
            b.Box(Body, 0.07f, 0.8825f, Fz(t, 0.07f, 0.8825f) + 0.006f, 0.045f, 0.034f, 0.008f, 0.003f, WearTone.Black);
            // Checkered chest band (split by the placket), the placket and its zip slider.
            b.Tex(WearTex.Checker, WearTone.Black, 0.2f);
            float zc = PlaneZ(t, 0.09f, 1.2f, 0.13f, 0.03f);
            b.Pair(Body, 0.09f, 1.2f, zc - 0.004f, 0.13f, 0.03f, 0.016f, 0.003f, WearTone.White);
            b.Tex(WearTex.Canvas, null, 1.4f);
            Line(b, WearTone.Dark, t, new[] { XY(0f, 0.905f), XY(0f, 1.1f), XY(0f, 1.3f) }, new[] { 0.016f }, 0.0055f);
            b.Tex(WearTex.Metal);
            float zp = Fz(t, 0f, 1.285f) + 0.0045f;
            b.Box(Body, 0f, 1.285f, zp + 0.002f, 0.012f, 0.016f, 0.006f, 0.002f, WearTone.Silver);
            // Epaulettes over the sleeve caps (clear of the head) with a button.
            b.Tex(WearTex.Canvas, null, 0.6f);
            FlatStrip(b, UpperArm, WearTone.Deep, new[] { TV(ArmX + 0.03f, 1.3465f, 0f), TV(ArmX + 0.055f, 1.341f, 0f), TV(ArmX + 0.075f, 1.326f, 0f), TV(ArmX + 0.088f, 1.296f, 0f) },
                new[] { TV(0.1f, 1f, 0f).normalized, TV(0.25f, 1f, 0f).normalized, TV(0.6f, 0.8f, 0f).normalized, TV(0.97f, 0.25f, 0f).normalized }, new[] { 0.02f }, 0.0055f, true, 4);
            // Name bar, sponsor patches (oval, striped bar, shield), numbers in white roundels.
            b.Plain();
            Patch(b, WearTone.White, t, -0.11f, 1.255f, 0.075f, 0.024f, 0.004f, 0.012f, 0.004f);
            Patch(b, WearTone.White, t, 0f, 1.22f, 0.2f, 0.034f, 0.004f, 0.012f, 0.005f, -1f);
            Patch(b, WearTone.Black, t, -0.11f, 1.255f, 0.052f, 0.008f, 0.0072f, 0.012f, 0.002f);
            float zo = PlaneZ(t, -0.11f, 1.12f, 0.07f, 0.04f);
            DiscS(b, WearTone.Yellow, -0.11f, 1.12f, zo - 0.004f, zo + 0.004f, 0.038f, 0.022f, 12);
            DiscS(b, WearTone.Red, -0.11f, 1.12f, zo, zo + 0.007f, 0.027f, 0.013f, 12);
            Patch(b, WearTone.Navy, t, -0.11f, 1.0f, 0.075f, 0.035f, 0.004f, 0.012f, 0.004f);
            Patch(b, WearTone.Sky, t, -0.11f, 0.993f, 0.075f, 0.01f, 0.0072f, 0.012f, 0.002f);
            Line(b, WearTone.Black, t, new[] { XY(0.12f, 0.995f), XY(0.12f, 0.97f), XY(0.12f, 0.945f) }, new[] { 0.024f, 0.024f, 0.003f }, 0.005f);
            Line(b, WearTone.Gold, t, new[] { XY(0.12f, 0.99f), XY(0.12f, 0.97f), XY(0.12f, 0.953f) }, new[] { 0.016f, 0.016f, 0.002f }, 0.0045f, 1f, 0.0045f);
            float zf = PlaneZ(t, 0.11f, 1.09f, 0.09f, 0.09f), zb = PlaneZ(t, 0f, 1.06f, 0.18f, 0.18f, -1f);
            DiscS(b, WearTone.Deep, 0.11f, 1.09f, zf - 0.006f, zf + 0.003f, 0.051f, 0.051f, 14);
            DiscS(b, WearTone.White, 0.11f, 1.09f, zf - 0.004f, zf + 0.0065f, 0.045f, 0.045f, 14);
            DiscS(b, WearTone.Deep, 0f, 1.06f, zb - 0.006f, zb + 0.003f, 0.091f, 0.091f, 16, 2f, -1f);
            DiscS(b, WearTone.White, 0f, 1.06f, zb - 0.004f, zb + 0.0065f, 0.084f, 0.084f, 16, 2f, -1f);
            Glyphs(b, WearTone.Black, null, "7", 0.11f, 1.09f, 0.062f, zf + 0.0085f, 1f, 0.12f);
            Glyphs(b, WearTone.Black, null, "7", 0f, 1.06f, 0.115f, zb + 0.0085f, -1f, 0.12f);
        }

        /// <summary>Superellipse arc (u right, v up) from a0 to a1 degrees in n steps.</summary>
        static IEnumerable<Vector2> Arc(float cu, float cv, float ru, float rv, float a0, float a1, int n, float e = 2.6f)
        {
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(a0, a1, i / (float)n) * Mathf.Deg2Rad;
                float c = Mathf.Cos(a), s = Mathf.Sin(a);
                float d = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), e) + Mathf.Pow(Mathf.Abs(s), e), 1f / e);
                yield return new Vector2(cu + c / d * ru, cv + s / d * rv);
            }
        }

        /// <summary>Cuts every sharp corner of a polyline into a short bevel (the strokes keep their width round it).</summary>
        static Vector2[] Soften(IList<Vector2> p, float r = 0.08f)
        {
            var o = new List<Vector2> { p[0] };
            for (int i = 1; i + 1 < p.Count; i++)
            {
                Vector2 a = p[i] - p[i - 1], c = p[i + 1] - p[i];
                if (Vector2.Angle(a, c) < 35f) { o.Add(p[i]); continue; }
                float k = Mathf.Min(r, Mathf.Min(a.magnitude, c.magnitude) * 0.35f);
                o.Add(p[i] - a.normalized * k);
                o.Add(p[i] + c.normalized * k);
            }
            o.Add(p[p.Count - 1]);
            return o.ToArray();
        }

        static Vector2 G(float u, float v) => new Vector2(u, v);

        /// <summary>Stroke centre lines of a glyph in its cell (u 0..1 to the reader's right, v 0..1 up).</summary>
        static List<Vector2[]> GlyphStrokes(char c)
        {
            var r = new List<Vector2[]>();
            List<Vector2> L(params Vector2[] q) => new List<Vector2>(q);
            switch (c)
            {
                case '0': { var p = L(); p.AddRange(Arc(0.5f, 0.5f, 0.5f, 0.5f, 90f, 450f, 12)); p.Add(p[1]); r.Add(p.ToArray()); break; }
                case '1': r.Add(Soften(L(G(0.12f, 0.78f), G(0.62f, 1f), G(0.62f, 0f)))); break;
                case '2': { var p = L(); p.AddRange(Arc(0.5f, 0.7f, 0.5f, 0.3f, 165f, -30f, 4)); p.Add(G(0f, 0f)); p.Add(G(1f, 0f)); r.Add(Soften(p)); break; }
                case '3':
                {
                    var p = L(); p.AddRange(Arc(0.47f, 0.75f, 0.47f, 0.25f, 155f, -90f, 5)); p.Add(G(0.25f, 0.5f)); r.Add(p.ToArray());
                    var q = L(G(0.25f, 0.5f)); q.AddRange(Arc(0.47f, 0.26f, 0.53f, 0.26f, 90f, -155f, 5)); r.Add(q.ToArray());
                    break;
                }
                case '4': r.Add(Soften(L(G(0.74f, 0f), G(0.74f, 1f), G(0f, 0.3f), G(1f, 0.3f)), 0.06f)); break;
                case '5': { var p = L(G(0.95f, 1f), G(0.1f, 1f), G(0.04f, 0.56f)); p.AddRange(Arc(0.48f, 0.32f, 0.52f, 0.32f, 135f, -150f, 6)); r.Add(Soften(p)); break; }
                case '6': { var p = L(G(0.9f, 0.94f), G(0.45f, 1f), G(0.08f, 0.72f), G(0f, 0.32f)); p.AddRange(Arc(0.5f, 0.31f, 0.5f, 0.31f, 180f, -175f, 8)); r.Add(p.ToArray()); break; }
                case '7': r.Add(Soften(L(G(0f, 1f), G(1f, 1f), G(0.36f, 0f)))); break;
                case '8':
                {
                    var p = L(); p.AddRange(Arc(0.5f, 0.77f, 0.4f, 0.23f, -90f, 280f, 8)); r.Add(p.ToArray());
                    var q = L(); q.AddRange(Arc(0.5f, 0.27f, 0.5f, 0.27f, 90f, 460f, 9)); r.Add(q.ToArray());
                    break;
                }
                case '9': { var p = L(G(0.1f, 0.06f), G(0.55f, 0f), G(0.92f, 0.28f), G(1f, 0.68f)); p.AddRange(Arc(0.5f, 0.69f, 0.5f, 0.31f, 0f, -355f, 8)); r.Add(p.ToArray()); break; }
                case 'K':
                    r.Add(L(G(0f, 0f), G(0f, 1f)).ToArray());
                    r.Add(L(G(1f, 1f), G(0.04f, 0.4f)).ToArray());
                    r.Add(L(G(0.34f, 0.6f), G(1f, 0f)).ToArray());
                    break;
                case 'N': r.Add(Soften(L(G(0f, 0f), G(0f, 1f), G(1f, 0f), G(1f, 1f)), 0.05f)); break;
                case 'S':
                {
                    var p = L(); p.AddRange(Arc(0.5f, 0.75f, 0.48f, 0.25f, 10f, 270f, 5));
                    bool first = true;
                    foreach (var q in Arc(0.5f, 0.25f, 0.5f, 0.25f, 90f, -170f, 5)) { if (!first) p.Add(q); first = false; }
                    r.Add(p.ToArray());
                    break;
                }
                case 'H':
                    r.Add(L(G(0f, 0f), G(0f, 1f)).ToArray());
                    r.Add(L(G(1f, 0f), G(1f, 1f)).ToArray());
                    r.Add(L(G(0f, 0.5f), G(1f, 0.5f)).ToArray());
                    break;
            }
            return r;
        }
    }
}
