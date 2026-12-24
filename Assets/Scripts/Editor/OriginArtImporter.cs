using UnityEditor;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Every image in the class art, UI kit and card part folders imports the same way: a single UI sprite with clean
    /// transparency and high-quality compression, so it all matches in sharpness. Only the battle icons and card parts
    /// get mipmaps: they are drawn far below their own size, where the rest is drawn close to it. Class art comes from
    /// <c>tools/class_art.py</c>; kit pieces are cut from the UI sprite sheets
    /// (<c>docs/reference/ui-sprite-sheet-prompt.md</c>), and their 9-slice borders live in their own .meta files; card
    /// parts come from <c>tools/card_lab/export_parts.py</c> until painted ones replace them.
    /// </summary>
    public sealed class OriginArtImporter : AssetPostprocessor
    {
        private const string CardParts = "Assets/Art/AI/Card Parts/";
        private const string CardWindows = "Assets/Art/AI/Card Windows/";

        private static readonly string[] Folders =
        {
            "Assets/Art/AI/Characters/Origins/",
            "Assets/Art/AI/UI/Kit/",
            CardParts,
            CardWindows,
        };

        // The start of the path of everything drawn small: card parts, and the status, intent and badge icons.
        private static readonly string[] DrawnSmall =
        {
            CardParts,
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
            importer.mipmapEnabled = System.Array.Exists(DrawnSmall, start => assetPath.StartsWith(start));
            importer.maxTextureSize = 2048;
            importer.filterMode = UnityEngine.FilterMode.Bilinear;
            // The windows are stencil masks: compression would leave specks outside the shape that let the art through.
            importer.textureCompression = assetPath.StartsWith(CardWindows)
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.CompressedHQ;
            if (!assetPath.StartsWith(CardParts))
                return;
            // Whole rectangles: the card's light is drawn from a sprite's corners.
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = UnityEngine.SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
    }
}
