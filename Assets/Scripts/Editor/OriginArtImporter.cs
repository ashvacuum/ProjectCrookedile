using UnityEditor;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Every image in the class art folder imports the same way: a single UI sprite with clean transparency, no
    /// mipmaps (it is drawn at screen size) and high-quality compression, so portraits and icons match in sharpness.
    /// The images themselves come from <c>tools/class_art.py</c>.
    /// </summary>
    public sealed class OriginArtImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Art/Characters/Origins/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder))
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
