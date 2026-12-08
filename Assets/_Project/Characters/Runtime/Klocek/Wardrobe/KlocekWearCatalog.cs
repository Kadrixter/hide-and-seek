using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// The wearables of the Klocek 2.0 wardrobe (9 hats, 21 per other <see cref="WearSlot"/>), each built from smooth
    /// lofts, tubes and bevelled boxes written in root space around the body parts of <see cref="KlocekShape"/>
    /// (<see cref="KlocekWearBuilder"/>), with a surface pattern per shape (<see cref="KlocekWearPatterns"/>).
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
            Flaps[key] = b.Flap;
            return m;
        }

        static readonly Dictionary<int, WearFlap?> Flaps = new Dictionary<int, WearFlap?>();

        /// <summary>How the item's cloth on <see cref="WearJoint.Flap"/> hangs (null = the item has none).</summary>
        public static WearFlap? FlapOf(WearSlot slot, int item)
        {
            if (Meshes(slot, item) == null) return null;
            return Flaps.TryGetValue((int)slot * 64 + item, out var f) ? f : null;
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

        const WearJoint Body = WearJoint.Body, Pelvis = WearJoint.Pelvis, Head = WearJoint.Head, Flap = WearJoint.Flap;
        const WearJoint UpperArm = WearJoint.UpperArmR, LowerArm = WearJoint.LowerArmR, UpperLeg = WearJoint.UpperLegR, LowerLeg = WearJoint.LowerLegR;
        const float ArmX = KlocekWearBuilder.ArmX, LegX = 0.108f;
    }
}
