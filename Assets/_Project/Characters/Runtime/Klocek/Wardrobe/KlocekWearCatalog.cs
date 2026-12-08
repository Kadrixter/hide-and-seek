using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The 52 wearables of the Klocek 2.0 wardrobe (13 per <see cref="WearSlot"/>), each a handful of bevelled boxes
    /// written in root space around the body parts of <see cref="KlocekShape"/> (<see cref="KlocekWearBuilder"/>).
    /// Layering keeps clear of z-fighting: torso clothes stand >= 15 mm off the torso (0.43 x 0.275 m), trousers
    /// >= 7 mm off the legs (0.214 x 0.225 m), shoes outside the trouser hems, hats over the hair slab; details
    /// (stripes, pockets, buttons) stand >= 3 mm proud of their garment. The items live in the slot files
    /// (this file: shared pieces; .Torso.cs, .Legs.cs, .Feet.cs; items 9..13 in .Torso2.cs, .Legs2.cs, .Feet2.cs; items 14..21 in .Torso3.cs, .Legs3.cs, .Feet3.cs).
    /// </summary>
    public static partial class KlocekWearCatalog
    {
        struct Item
        {
            public string Name;
            public Color32 Color;
            public Action<KlocekWearBuilder> Build;
        }

        static Item I(string name, int rgb, Action<KlocekWearBuilder> build) =>
            new Item { Name = name, Color = KlocekWear.Hex(rgb), Build = build };

        static Item[][] items;
        static readonly Dictionary<int, Mesh[]> Cache = new Dictionary<int, Mesh[]>();

        static Item[] Slot(WearSlot slot)
        {
            items ??= new[]
            {
                Join(HeadItems(), HeadGearItems()),
                Join(Join(TorsoItems(), MoreTorsoItems()), ExtraTorsoItems()),
                Join(Join(LegItems(), MoreLegItems()), ExtraLegItems()),
                Join(Join(FeetItems(), MoreFeetItems()), ExtraFeetItems()),
            };
            return items[(int)slot];
        }

        static bool Valid(WearSlot slot, int item) => (int)slot < KlocekWear.SlotCount && item >= 1 && item <= Slot(slot).Length;

        /// <summary>Number of wearables in a slot.</summary>
        public static int Count(WearSlot slot) => Slot(slot).Length;

        public static string Name(WearSlot slot, int item) => Valid(slot, item) ? Slot(slot)[item - 1].Name : "Brak";

        public static Color32 DefaultColor(WearSlot slot, int item) => Valid(slot, item) ? Slot(slot)[item - 1].Color : KlocekWear.Swatches[14];

        /// <summary>Meshes of an item, one per <see cref="WearJoint"/> (null entries = nothing on that joint); null for "nothing".</summary>
        public static Mesh[] Meshes(WearSlot slot, int item)
        {
            if (!Valid(slot, item)) return null;
            int key = (int)slot * 64 + item;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var b = new KlocekWearBuilder(slot);
            Slot(slot)[item - 1].Build(b);
            m = b.ToMeshes("Wear_" + slot + "_" + item);
            Cache[key] = m;
            return m;
        }

        /// <summary>A fresh builder with the item's boxes (not cached, not turned into meshes): the z-fighting check.</summary>
        public static KlocekWearBuilder BuildRaw(WearSlot slot, int item)
        {
            if (!Valid(slot, item)) return null;
            var b = new KlocekWearBuilder(slot);
            Slot(slot)[item - 1].Build(b);
            return b;
        }

        // ------------------------------------------------------------------ shared garment pieces

        const WearJoint Body = WearJoint.Body, Pelvis = WearJoint.Pelvis, Head = WearJoint.Head;
        const WearJoint UpperArm = WearJoint.UpperArmR, LowerArm = WearJoint.LowerArmR, UpperLeg = WearJoint.UpperLegR, LowerLeg = WearJoint.LowerLegR;
        const float ArmX = KlocekWearBuilder.ArmX, LegX = 0.108f;

        /// <summary>Torso shell (0.43 x 0.66 x 0.275, x +-0.215, z +-0.1375, y 0.665..1.325).</summary>
        static void Shirt(KlocekWearBuilder b, WearTone tone, float bevel = 0.045f) =>
            b.Box(Body, 0f, 0.995f, 0f, 0.43f, 0.66f, 0.275f, bevel, tone);

        /// <summary>Upper sleeves (both arms): the upper arm runs from the elbow (0.995) up to the torso top (1.33).</summary>
        static void ShortSleeves(KlocekWearBuilder b, WearTone tone) =>
            b.Pair(UpperArm, ArmX, 1.1675f, 0f, 0.17f, 0.355f, 0.17f, 0.035f, tone);

        /// <summary>Upper + lower sleeves with the elbow covered and a cuff above the hand.</summary>
        static void LongSleeves(KlocekWearBuilder b, WearTone tone, WearTone cuff)
        {
            ShortSleeves(b, tone);
            b.Pair(LowerArm, ArmX, 1.0125f, 0f, 0.15f, 0.15f, 0.15f, 0.05f, tone);
            b.Pair(LowerArm, ArmX, 0.885f, 0f, 0.16f, 0.25f, 0.16f, 0.035f, tone);
            b.Pair(LowerArm, ArmX, 0.78f, 0f, 0.168f, 0.04f, 0.168f, 0.012f, cuff);
        }

        /// <summary>Trousers: hips, thighs, knee cover and shins down to the shoe top (y 0.08).</summary>
        static void Trousers(KlocekWearBuilder b, WearTone tone, float thighW = 0.214f, float shinW = 0.214f)
        {
            b.Box(Pelvis, 0f, 0.635f, 0f, 0.42f, 0.14f, 0.22f, 0.03f, tone);
            b.Pair(UpperLeg, LegX, 0.50f, 0f, thighW, 0.36f, thighW + 0.011f, 0.035f, tone);
            b.Pair(LowerLeg, LegX, 0.3375f, 0f, 0.206f, 0.21f, 0.212f, 0.06f, tone);
            b.Pair(LowerLeg, LegX, 0.215f, 0f, shinW, 0.27f, shinW + 0.011f, 0.035f, tone);
        }

        /// <summary>Low shoe shell around the base shoe (y -0.0025..0.1025, z -0.115..0.185) with a sole.</summary>
        static void LowShoe(KlocekWearBuilder b, WearTone upper, WearTone sole, float soleH = 0.028f)
        {
            b.Pair(LowerLeg, 0.105f, 0.05f, 0.035f, 0.226f, 0.105f, 0.30f, 0.035f, upper);
            b.Pair(LowerLeg, 0.105f, soleH * 0.5f - 0.005f, 0.035f, 0.232f, soleH, 0.31f, 0.008f, sole);
        }
    }
}
