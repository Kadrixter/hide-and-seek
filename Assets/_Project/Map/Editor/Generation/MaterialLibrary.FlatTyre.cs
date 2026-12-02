using UnityEngine;

namespace HideAndSeek.Map.Editor
{
    /// <summary>
    /// Material of a deflated tyre cover: the very rubber of the car's own tyres (plain or its dusty copy). The squashed
    /// rubber faces upwards, so a dusty copy gets the dust of the sidewalls on its upward faces too; otherwise the
    /// cover came out much paler than the tyre it belongs to.
    /// </summary>
    internal sealed partial class MaterialLibrary
    {
        public Material FlatTyre(Material tyre)
        {
            if (tyre == null) return this["Rubber"];
            if (tyre.shader == null || tyre.shader.name != "Hns/CarDust") return tyre;
            var mat = Custom(tyre.name + "_Flat", DustFolder, "Hns/CarDust");
            mat.CopyPropertiesFromMaterial(tyre);
            mat.SetFloat("_DustTop", Mathf.Min(tyre.GetFloat("_DustTop"), tyre.GetFloat("_DustSide")));
            return mat;
        }
    }
}
