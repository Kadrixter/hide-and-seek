using UnityEngine;

namespace HideAndSeek.Characters
{
    /// <summary>
    /// Look of the first-person arms: the blocky boxes with the skin texture (default), or the Klocek 2.0 arms
    /// (<see cref="KlocekMeshes"/>, colours from the same skin through <see cref="KlocekPalette"/>) when the player
    /// wears that model. The Klocek arm meshes are centred on the joint line (here they are not moved in to a torso),
    /// so the fist is exactly where the held item is and every first-person hand animation stays as it was.
    /// </summary>
    public partial class FirstPersonViewModel
    {
        bool klocek;

        /// <summary>True while the arms are shown in the Klocek 2.0 shape.</summary>
        public bool Klocek => klocek;

        public void SetKlocek(bool on)
        {
            if (on == klocek) return;
            klocek = on;
            ApplyArmLook();
        }

        /// <summary>Meshes and material of the four arm parts for the current look and skin.</summary>
        void ApplyArmLook()
        {
            if (shR == null) return;
            Material mat = klocek ? KlocekPalette.MaterialFor(customSkin, lastSkinIndex) : skinMaterial;
            Dress(shR, klocek ? KlocekMeshes.Get(KlocekMeshes.Part.UpperArm) : BlockyMeshBuilder.GetMesh(BlockyMeshBuilder.Part.UpperArmRight), mat);
            Dress(elR, klocek ? KlocekMeshes.Get(KlocekMeshes.Part.LowerArm) : BlockyMeshBuilder.GetMesh(BlockyMeshBuilder.Part.LowerArmRight), mat);
            Dress(shL, klocek ? KlocekMeshes.Get(KlocekMeshes.Part.UpperArm) : BlockyMeshBuilder.GetMesh(BlockyMeshBuilder.Part.UpperArmLeft), mat);
            Dress(elL, klocek ? KlocekMeshes.Get(KlocekMeshes.Part.LowerArm) : BlockyMeshBuilder.GetMesh(BlockyMeshBuilder.Part.LowerArmLeft), mat);
        }

        static void Dress(Transform t, Mesh mesh, Material mat)
        {
            if (t == null) return;
            var mf = t.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != mesh) mf.sharedMesh = mesh;
            var r = t.GetComponent<MeshRenderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }
}
