using System;
using System.Collections.Generic;
using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Shared data of the low poly human (Comp-3 Interactive "Low Poly Human Mesh", CC0; source, licence and the
    /// Blender / Python scripts that make the files: Characters/Models/LowPolyHuman/Source~). The mesh is stored
    /// already fitted onto the blocky rig (arms down, joints on <see cref="BlockyCharacter"/>'s rest joints) in
    /// Resources/LowPolyHuman/LowPolyHumanMesh.json, one part per renderer, 2 bones per vertex; the three looks are
    /// LowPolyHuman_1..3.png. Meshes and materials are built once and shared by every character.
    /// </summary>
    public static class LowPolyHumanData
    {
        public const int VariantCount = 3;
        public const string Folder = "LowPolyHuman";

        /// <summary>Polish names of the looks (index 1..3; 0 = the blocky character).</summary>
        public static readonly string[] Names = { "Klocki", "Dres", "Robotnik", "Kurtka" };

        /// <summary>Parts in the file, in this order.</summary>
        public enum Part { Torso, Head, ArmR, ArmL, LegR, LegL }

        [Serializable]
        class PartJson
        {
            public string name;
            public float[] pos;
            public float[] uv;
            public int[] bi;
            public float[] bw;
            public int[] tri;
        }

        [Serializable]
        class FileJson
        {
            public string[] bones;
            public PartJson[] parts;
        }

        static string[] boneNames;
        static Mesh[] meshes;
        static readonly Dictionary<int, Material> Materials = new Dictionary<int, Material>();
        static bool failed;

        /// <summary>Bone names used by the meshes (index = bone index): Torso, Head, ShoulderR, ElbowR, ...</summary>
        public static string[] BoneNames
        {
            get { Load(); return boneNames; }
        }

        /// <summary>The 6 part meshes (null when the resource is missing).</summary>
        public static Mesh[] Meshes
        {
            get { Load(); return meshes; }
        }

        public static bool Available => Meshes != null;

        /// <summary>Rest position of a rig joint in the character root space (feet at 0, +Z forward).</summary>
        public static Vector3 RestPosition(string bone)
        {
            Vector3 pelvis = BlockyCharacter.PelvisRest;
            switch (bone)
            {
                case "Torso": return pelvis;
                case "Head": return pelvis + BlockyCharacter.NeckRest;
                case "ShoulderR": return pelvis + BlockyCharacter.ShoulderRightRest;
                case "ElbowR": return pelvis + BlockyCharacter.ShoulderRightRest + BlockyCharacter.ElbowRest;
                case "ShoulderL": return pelvis + BlockyCharacter.ShoulderLeftRest;
                case "ElbowL": return pelvis + BlockyCharacter.ShoulderLeftRest + BlockyCharacter.ElbowRest;
                case "HipR": return pelvis + BlockyCharacter.HipRightRest;
                case "KneeR": return pelvis + BlockyCharacter.HipRightRest + BlockyCharacter.KneeRest;
                case "HipL": return pelvis + BlockyCharacter.HipLeftRest;
                case "KneeL": return pelvis + BlockyCharacter.HipLeftRest + BlockyCharacter.KneeRest;
                default: return pelvis;
            }
        }

        static void Load()
        {
            if (meshes != null || failed) return;
            var ta = Resources.Load<TextAsset>(Folder + "/LowPolyHumanMesh");
            if (ta == null)
            {
                failed = true;
                Debug.LogWarning("[LowPolyHuman] Resources/LowPolyHuman/LowPolyHumanMesh.json missing");
                return;
            }
            var file = JsonUtility.FromJson<FileJson>(ta.text);
            boneNames = file.bones;
            var bind = new Matrix4x4[boneNames.Length];
            for (int i = 0; i < boneNames.Length; i++) bind[i] = Matrix4x4.Translate(-RestPosition(boneNames[i]));
            meshes = new Mesh[file.parts.Length];
            for (int p = 0; p < file.parts.Length; p++) meshes[p] = BuildMesh(file.parts[p], bind);
        }

        static Mesh BuildMesh(PartJson part, Matrix4x4[] bind)
        {
            int n = part.pos.Length / 3;
            var v = new Vector3[n];
            var uv = new Vector2[n];
            var w = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                v[i] = new Vector3(part.pos[i * 3], part.pos[i * 3 + 1], part.pos[i * 3 + 2]);
                uv[i] = new Vector2(part.uv[i * 2], part.uv[i * 2 + 1]);
                w[i] = new BoneWeight
                {
                    boneIndex0 = part.bi[i * 2], weight0 = part.bw[i * 2],
                    boneIndex1 = part.bi[i * 2 + 1], weight1 = part.bw[i * 2 + 1],
                };
            }
            var m = new Mesh { name = "LowPolyHuman_" + part.name, hideFlags = HideFlags.DontSave };
            m.vertices = v;
            m.uv = uv;
            m.triangles = part.tri;
            m.boneWeights = w;
            m.bindposes = bind;
            m.RecalculateNormals(); // flat: 3 vertices per triangle
            m.RecalculateBounds();
            m.UploadMeshData(false);
            return m;
        }

        /// <summary>Material of look <paramref name="variant"/> (1..3), on the same lit shader as the blocky skins.</summary>
        public static Material MaterialFor(int variant)
        {
            variant = Mathf.Clamp(variant, 1, VariantCount);
            if (Materials.TryGetValue(variant, out var mat) && mat != null) return mat;
            var tex = Resources.Load<Texture2D>($"{Folder}/LowPolyHuman_{variant}");
            var skin = SkinLibrary.GetSkin(0);
            Material template = skin != null ? skin.Material : null;
            mat = template != null ? new Material(template) : new Material(Shader.Find("Standard"));
            mat.name = "LowPolyHuman_" + Names[variant];
            mat.hideFlags = HideFlags.DontSave;
            mat.color = Color.white;
            mat.mainTextureScale = Vector2.one;
            mat.mainTextureOffset = Vector2.zero;
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                mat.mainTexture = tex;
            }
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.12f);
            Materials[variant] = mat;
            return mat;
        }
    }
}
