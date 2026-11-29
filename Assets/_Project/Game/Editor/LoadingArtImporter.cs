using UnityEditor;

namespace HideAndSeek.Game.Editor
{
    /// <summary>
    /// Pictures of the loading screen (Resources/Loading/*.jpg, dark game shots): BC7 high quality (DXT1 bands the
    /// dark gradients), no mipmaps (always drawn full screen), up to 2048 px wide.
    /// </summary>
    public sealed class LoadingArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/Loading/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = false;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.maxTextureSize = 2048;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
        }
    }
}
