using UnityEditor;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Every image in the class art and UI kit folders imports the same way: a single UI sprite with clean
    /// transparency, no mipmaps (it is drawn at screen size) and high-quality compression, so it all matches in
    /// sharpness. Class art comes from <c>tools/class_art.py</c>; kit pieces are cut from the UI sprite sheets
    /// (<c>docs/reference/ui-sprite-sheet-prompt.md</c>), and their 9-slice borders live in their own .meta files.
    /// </summary>
    public sealed class OriginArtImporter : AssetPostprocessor
    {
        private static readonly string[] Folders = { "Assets/Art/AI/Characters/Origins/", "Assets/Art/AI/UI/Kit/" };

        private void OnPreprocessTexture()
        {
            if (!System.Array.Exists(Folders, folder => assetPath.StartsWith(folder)))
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
