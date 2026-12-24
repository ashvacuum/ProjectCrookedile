using UnityEditor;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Every image in the class art and UI kit folders imports the same way: a single UI sprite with clean
    /// transparency and high-quality compression, so it all matches in sharpness. Only the battle icons get mipmaps:
    /// they are drawn far below their own size, where the rest is drawn close to it. Class art comes from <c>tools/class_art.py</c>; kit pieces are cut from the UI sprite sheets
    /// (<c>docs/reference/ui-sprite-sheet-prompt.md</c>), and their 9-slice borders live in their own .meta files.
    /// </summary>
    public sealed class OriginArtImporter : AssetPostprocessor
    {
        private static readonly string[] Folders = { "Assets/Art/AI/Characters/Origins/", "Assets/Art/AI/UI/Kit/" };

        // The start of the file name of every icon a battle draws small: statuses, intents and badges.
        private static readonly string[] BattleIcons =
        {
            "Assets/Art/AI/UI/Kit/Icons/status-",
            "Assets/Art/AI/UI/Kit/Icons/intent-",
            "Assets/Art/AI/UI/Kit/Icons/badge-",
        };

        private void OnPreprocessTexture()
        {
            if (!System.Array.Exists(Folders, folder => assetPath.StartsWith(folder)))
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = System.Array.Exists(BattleIcons, start => assetPath.StartsWith(start));
            importer.maxTextureSize = 2048;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
