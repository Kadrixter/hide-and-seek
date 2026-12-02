using System.IO;
using UnityEngine;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// School scene: every material in one place (<see cref="SM"/>), made by <see cref="SchoolMaterials"/>. Textured ones
    /// say how many metres one repeat of the texture covers - the meshes carry UVs in metres. A few reuse the lobby's
    /// generators (<c>Tex</c> / <c>TexKind</c>: planks, crates, concrete), the rest come from SchoolTextures.
    /// </summary>
    public static partial class MultiplayerBuilder
    {
        private static partial class SM
        {
            // structure
            public static Material WallGreen, WallCream, WallBlue, WallTile, WallBasement, WallBrick, Facade, Ceiling, CeilingRaw;
            public static Material FloorLino, FloorParquet, FloorGym, FloorTile, FloorTerrazzo, FloorConcrete, FloorAttic, Roof, Asphalt, Grass, Dirt;
            public static Material Rail, Frame, DoorWood, DoorGrey, DoorSteel, Sill;
            // props
            public static Material Wood, WoodDark, Planks, Crate, Cardboard, Metal, MetalDark, Steel, Rust, Copper;
            public static Material LockerA, LockerB, LockerC, White, Black, Red, Yellow, Blue, Green, Orange, Paper, Board, Curtain, Seat;
            public static Material Plastic, Screen, Bone, Coal, Leaf, Bark, LampOff, LampOn, LampWarm, LineWhite, LineYellow, ExitSign, Plate;
            public static Material Glass, GlassDirty, Mesh, Net, Stain, Weeds, Graffiti, Blood, SignBoard, SignWhite, Banner;
            public static Material[] Books;
        }

        private static void SchoolMaterials()
        {
            Directory.CreateDirectory(SchoolArtDir);
            var plaster = new Color(0.8f, 0.77f, 0.68f);
            SM.WallGreen = SchoolMat("WallGreen", Color.white, SchoolWallTex("wall_green", new Color(0.3f, 0.46f, 0.36f), plaster, 1), SchoolPlan.FloorH);
            SM.WallCream = SchoolMat("WallCream", Color.white, SchoolWallTex("wall_cream", new Color(0.66f, 0.52f, 0.28f), plaster, 2), SchoolPlan.FloorH);
            SM.WallBlue = SchoolMat("WallBlue", Color.white, SchoolWallTex("wall_blue", new Color(0.33f, 0.43f, 0.54f), new Color(0.76f, 0.76f, 0.72f), 3), SchoolPlan.FloorH);
            SM.WallTile = SchoolMat("WallTile", Color.white, SchoolTileTex("wall_tile", 24, new Color(0.8f, 0.8f, 0.74f), new Color(0.76f, 0.78f, 0.72f), 4, 0.05f), 3.6f, 0.3f);
            SM.WallBasement = SchoolMat("WallBasement", Color.white, SchoolBlockWallTex(), SchoolPlan.FloorH);
            SM.WallBrick = SchoolMat("WallBrick", Color.white, SchoolBrickTex(), 2f);
            SM.Facade = SchoolMat("Facade", Color.white, SchoolFacadeTex(), SchoolPlan.FloorH);
            SM.Ceiling = SchoolMat("Ceiling", Color.white, SchoolCeilingTex(), 6f);
            SM.CeilingRaw = SchoolMat("CeilingRaw", new Color(0.5f, 0.5f, 0.48f), Tex("school_concrete", TexKind.Concrete), 4f);

            SM.FloorLino = SchoolMat("FloorLino", Color.white, SchoolTileTex("floor_lino", 4, new Color(0.34f, 0.4f, 0.33f), new Color(0.42f, 0.44f, 0.36f), 6, 0f), 2f, 0.25f);
            SM.FloorParquet = SchoolMat("FloorParquet", Color.white, SchoolBoardTex("floor_parquet", 8, new Color(0.5f, 0.34f, 0.18f), 7), 1.6f, 0.2f);
            SM.FloorGym = SchoolMat("FloorGym", Color.white, SchoolBoardTex("floor_gym", 8, new Color(0.7f, 0.52f, 0.3f), 8), 2f, 0.4f);
            SM.FloorTile = SchoolMat("FloorTile", Color.white, SchoolTileTex("floor_tile", 8, new Color(0.62f, 0.56f, 0.44f), new Color(0.4f, 0.3f, 0.22f), 9, 0.03f), 2.4f, 0.3f);
            SM.FloorTerrazzo = SchoolMat("FloorTerrazzo", Color.white, SchoolPlainTex("floor_terrazzo", new Color(0.5f, 0.49f, 0.45f), new Color(0.33f, 0.32f, 0.3f), 10, 0.5f, 0.12f), 2f, 0.3f);
            SM.FloorConcrete = SchoolMat("FloorConcrete", Color.white, SchoolPlainTex("floor_concrete", new Color(0.36f, 0.36f, 0.35f), new Color(0.17f, 0.17f, 0.16f), 11, 1.5f), 4f);
            SM.FloorAttic = SchoolMat("FloorAttic", Color.white, SchoolBoardTex("floor_attic", 6, new Color(0.36f, 0.3f, 0.22f), 12), 1.8f);
            SM.Roof = SchoolMat("RoofFelt", Color.white, SchoolPlainTex("roof_felt", new Color(0.14f, 0.14f, 0.15f), new Color(0.24f, 0.24f, 0.22f), 13, 0.8f, 0.05f), 4f);
            SM.Asphalt = SchoolMat("Asphalt", Color.white, SchoolPlainTex("asphalt", new Color(0.2f, 0.2f, 0.21f), new Color(0.13f, 0.13f, 0.13f), 14, 2.2f, 0.08f, new Color(0.15f, 0.24f, 0.08f)), 6f);
            SM.Grass = SchoolMat("Grass", Color.white, SchoolPlainTex("grass", new Color(0.14f, 0.24f, 0.08f), new Color(0.3f, 0.28f, 0.13f), 15, 0f, 0.2f), 3f);
            SM.Dirt = SchoolMat("Dirt", Color.white, SchoolPlainTex("dirt", new Color(0.2f, 0.17f, 0.12f), new Color(0.11f, 0.12f, 0.08f), 16, 0f, 0.1f), 4f);

            SM.Rail = SchoolMat("Rail", new Color(0.12f, 0.13f, 0.14f), null, 1f, 0.4f, 0.5f);
            SM.Frame = SchoolMat("Frame", new Color(0.55f, 0.52f, 0.44f));
            SM.DoorWood = SchoolMat("DoorWood", Color.white, SchoolBoardTex("door_wood", 2, new Color(0.42f, 0.3f, 0.18f), 17), 2f, 0.15f);
            SM.DoorGrey = SchoolMat("DoorGrey", new Color(0.4f, 0.43f, 0.42f), null, 1f, 0.2f);
            SM.DoorSteel = SchoolMat("DoorSteel", Color.white, SchoolPlainTex("steel_door", new Color(0.24f, 0.28f, 0.26f), new Color(0.33f, 0.18f, 0.09f), 18, 0.6f), 2f, 0.3f, 0.4f);
            SM.Sill = SchoolMat("Sill", new Color(0.6f, 0.58f, 0.52f), null, 1f, 0.2f);

            SM.Wood = SchoolMat("Wood", Color.white, SchoolBoardTex("wood_light", 3, new Color(0.68f, 0.54f, 0.34f), 19), 0.9f, 0.2f);
            SM.WoodDark = SchoolMat("WoodDark", Color.white, SchoolBoardTex("wood_dark", 3, new Color(0.32f, 0.21f, 0.12f), 20), 0.9f, 0.15f);
            SM.Planks = SchoolMat("Planks", new Color(0.9f, 0.85f, 0.75f), Tex("school_planks", TexKind.Wood), 1.2f);
            SM.Crate = SchoolMat("Crate", Color.white, Tex("school_crate", TexKind.Crate), 0.7f);
            SM.Cardboard = SchoolMat("Cardboard", new Color(0.5f, 0.38f, 0.24f));
            SM.Metal = SchoolMat("Metal", new Color(0.33f, 0.35f, 0.36f), null, 1f, 0.3f, 0.3f);
            SM.MetalDark = SchoolMat("MetalDark", new Color(0.1f, 0.1f, 0.11f), null, 1f, 0.35f, 0.5f);
            SM.Steel = SchoolMat("Steel", new Color(0.56f, 0.57f, 0.58f), null, 1f, 0.5f, 0.35f);
            SM.Rust = SchoolMat("Rust", Color.white, SchoolPlainTex("rust", new Color(0.36f, 0.2f, 0.1f), new Color(0.2f, 0.16f, 0.13f), 21, 0f, 0.15f), 1.5f, 0.1f, 0.2f);
            SM.Copper = SchoolMat("Copper", new Color(0.45f, 0.27f, 0.16f), null, 1f, 0.4f, 0.6f);
            SM.LockerA = SchoolMat("LockerA", new Color(0.24f, 0.34f, 0.44f), null, 1f, 0.3f, 0.2f);
            SM.LockerB = SchoolMat("LockerB", new Color(0.3f, 0.42f, 0.3f), null, 1f, 0.3f, 0.2f);
            SM.LockerC = SchoolMat("LockerC", new Color(0.58f, 0.55f, 0.45f), null, 1f, 0.3f, 0.2f);
            SM.White = SchoolMat("White", new Color(0.78f, 0.78f, 0.74f), null, 1f, 0.5f);
            SM.Black = SchoolMat("Black", new Color(0.05f, 0.05f, 0.055f), null, 1f, 0.3f);
            SM.Red = SchoolMat("Red", new Color(0.6f, 0.1f, 0.08f), null, 1f, 0.4f);
            SM.Yellow = SchoolMat("Yellow", new Color(0.75f, 0.6f, 0.12f), null, 1f, 0.2f);
            SM.Blue = SchoolMat("Blue", new Color(0.12f, 0.24f, 0.5f), null, 1f, 0.25f);
            SM.Green = SchoolMat("Green", new Color(0.14f, 0.36f, 0.2f), null, 1f, 0.2f);
            SM.Orange = SchoolMat("Orange", new Color(0.72f, 0.33f, 0.1f), null, 1f, 0.2f);
            SM.Paper = SchoolMat("Paper", new Color(0.8f, 0.78f, 0.7f));
            SM.Board = SchoolMat("Blackboard", Color.white, SchoolPlainTex("blackboard", new Color(0.09f, 0.2f, 0.15f), new Color(0.3f, 0.38f, 0.34f), 22), 2.5f, 0.2f);
            SM.Curtain = SchoolMat("Curtain", Color.white, SchoolTex("curtain", 256, (u, v) =>
                Shade(new Color(0.5f, 0.07f, 0.08f), (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 6f))) * (0.8f + 0.3f * SFbm(u, v, 4, 23)))), 1.2f);
            SM.Seat = SchoolMat("SeatFabric", new Color(0.36f, 0.08f, 0.09f));
            SM.Plastic = SchoolMat("Plastic", new Color(0.66f, 0.62f, 0.5f), null, 1f, 0.3f);
            SM.Screen = SchoolMat("Screen", new Color(0.03f, 0.05f, 0.05f), null, 1f, 0.85f);
            SM.Bone = SchoolMat("Bone", new Color(0.78f, 0.74f, 0.6f), null, 1f, 0.2f);
            SM.Coal = SchoolMat("Coal", new Color(0.03f, 0.03f, 0.035f), null, 1f, 0.05f);
            SM.Leaf = SchoolMat("Leaf", Color.white, SchoolPlainTex("leaf", new Color(0.1f, 0.2f, 0.07f), new Color(0.2f, 0.24f, 0.08f), 24, 0f, 0.3f), 1f);
            SM.Bark = SchoolMat("Bark", new Color(0.16f, 0.12f, 0.09f));
            SM.LampOff = SchoolMat("LampOff", new Color(0.5f, 0.5f, 0.47f), null, 1f, 0.3f);
            SM.LampOn = SchoolGlow(SchoolMat("LampOn", new Color(0.9f, 0.95f, 1f)), new Color(0.75f, 0.88f, 1f) * 2.2f);
            SM.LampWarm = SchoolGlow(SchoolMat("LampWarm", new Color(1f, 0.9f, 0.7f)), new Color(1f, 0.78f, 0.48f) * 2.2f);
            SM.LineWhite = SchoolMat("LineWhite", new Color(0.78f, 0.78f, 0.72f), null, 1f, 0.3f);
            SM.LineYellow = SchoolMat("LineYellow", new Color(0.7f, 0.56f, 0.1f), null, 1f, 0.3f);
            SM.ExitSign = SchoolGlow(SchoolMat("ExitSign", new Color(0.08f, 0.4f, 0.16f)), new Color(0.05f, 0.5f, 0.15f) * 0.9f);
            SM.Plate = SchoolMat("DoorPlate", new Color(0.1f, 0.11f, 0.12f), null, 1f, 0.3f);

            SM.Glass = SchoolBlend(SchoolMat("Glass", new Color(0.45f, 0.55f, 0.55f, 0.16f), null, 1f, 0.9f), 3);
            SM.GlassDirty = SchoolBlend(SchoolMat("GlassDirty", Color.white, SchoolAlphaTex("glass_dirt"), 1.8f, 0.6f), 2);
            SM.Mesh = SchoolBlend(SchoolMat("WireMesh", Color.white, SchoolAlphaTex("mesh"), 0.5f, 0.3f, 0.4f), 1);
            SM.Net = SchoolBlend(SchoolMat("Net", Color.white, SchoolAlphaTex("net"), 0.6f), 1);
            SM.Stain = SchoolBlend(SchoolMat("Stain", Color.white, SchoolAlphaTex("stain")), 2);
            SM.Weeds = SchoolBlend(SchoolMat("Weeds", Color.white, SchoolAlphaTex("weeds")), 1);
            SM.Graffiti = SchoolBlend(SchoolMat("Graffiti", Color.white, SchoolGraffitiAtlas(), 1f, 0.25f), 2); // MultiplayerBuilder.SchoolGraffitiArt.cs
            SM.Blood = SchoolBlend(SchoolMat("Blood", Color.white, SchoolBloodAtlas(), 1f, 0.35f), 2);            // MultiplayerBuilder.SchoolBloodArt.cs
            SM.SignBoard = SchoolMat("SignBoard", Color.white, SchoolPlainTex("signboard", new Color(0.16f, 0.2f, 0.26f), new Color(0.3f, 0.26f, 0.2f), 61, 0.2f, 0.3f), 1.2f, 0.25f);
            SM.SignWhite = SchoolMat("SignWhite", Color.white, SchoolPlainTex("signwhite", new Color(0.82f, 0.8f, 0.74f), new Color(0.45f, 0.4f, 0.32f), 62, 0.3f, 0.4f), 1.2f, 0.3f);
            SM.Banner = SchoolMat("Banner", Color.white, SchoolPlainTex("banner", new Color(0.42f, 0.08f, 0.07f), new Color(0.2f, 0.12f, 0.08f), 63, 0f, 0.3f), 2f, 0.05f);
            var books = new[] { new Color(0.45f, 0.12f, 0.1f), new Color(0.14f, 0.26f, 0.4f), new Color(0.2f, 0.36f, 0.2f), new Color(0.55f, 0.45f, 0.25f), new Color(0.3f, 0.2f, 0.32f), new Color(0.62f, 0.6f, 0.52f) };
            SM.Books = new Material[books.Length];
            for (int i = 0; i < books.Length; i++) SM.Books[i] = SchoolMat("Book" + i, books[i]);
            SchoolSportMaterials(); // MultiplayerBuilder.SchoolSportArt.cs
        }
    }
}
