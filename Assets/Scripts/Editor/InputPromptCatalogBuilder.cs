using System.Collections.Generic;
using System.Linq;
using Crookedile.Gameplay.Input;
using Crookedile.UI.Input;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Xml.Linq;

namespace Crookedile.Editor
{
    /// <summary>Builds the runtime glyph catalog from the project's imported controller art.</summary>
    public static class InputPromptCatalogBuilder
    {
        private const string CatalogPath = "Assets/Resources/InputPrompts/ControllerPromptGlyphs.asset";

        private static readonly Dictionary<InputDeviceFamily, string> FamilyFolders = new()
        {
            { InputDeviceFamily.Xbox, "Xbox Series" },
            { InputDeviceFamily.PlayStation, "PlayStation Series" },
            { InputDeviceFamily.Nintendo, "Nintendo Switch" },
            { InputDeviceFamily.SteamDeck, "Steam Deck" },
        };

        [MenuItem("Crookedile/Input Prompts/Build Glyph Catalog and Update Buttons")]
        public static void BuildCatalogAndButtons()
        {
            EnsureFolder("Assets/Resources", "InputPrompts");
            var catalog = AssetDatabase.LoadAssetAtPath<ControllerPromptGlyphCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ControllerPromptGlyphCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var glyphs = new List<ControllerPromptGlyph>();
            foreach (var pair in FamilyFolders)
                AddFaceGlyphs(glyphs, pair.Key, pair.Value);

            catalog.ReplaceGlyphs(glyphs);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" }))
                AddPromptToButtonPrefab(AssetDatabase.GUIDToAssetPath(guid));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void AddFaceGlyphs(List<ControllerPromptGlyph> glyphs, InputDeviceFamily family, string folder)
        {
            string atlasName = family switch
            {
                InputDeviceFamily.Xbox => "xbox-series",
                InputDeviceFamily.PlayStation => "playstation-series",
                InputDeviceFamily.Nintendo => "nintendo-switch",
                InputDeviceFamily.SteamDeck => "steam-deck",
                _ => string.Empty,
            };
            string atlasPath = $"Assets/Art/Input/{folder}/{atlasName}_sheet_default.png";
            string xmlPath = $"Assets/Art/Input/{folder}/{atlasName}_sheet_default.xml";

            string[] spriteNames = family switch
            {
                InputDeviceFamily.Xbox => new[]
                {
                    "xbox_button_a", "xbox_button_b", "xbox_button_x", "xbox_button_y",
                },
                InputDeviceFamily.PlayStation => new[]
                {
                    "playstation_button_cross", "playstation_button_circle",
                    "playstation_button_square", "playstation_button_triangle",
                },
                InputDeviceFamily.Nintendo => new[]
                {
                    "switch_button_b", "switch_button_a", "switch_button_y", "switch_button_x",
                },
                InputDeviceFamily.SteamDeck => new[]
                {
                    "steamdeck_button_a", "steamdeck_button_b", "steamdeck_button_x", "steamdeck_button_y",
                },
                _ => new string[0],
            };

            InputPromptControl[] controls =
            {
                InputPromptControl.FaceSouth,
                InputPromptControl.FaceEast,
                InputPromptControl.FaceWest,
                InputPromptControl.FaceNorth,
            };

            var sprites = AssetDatabase.LoadAllAssetsAtPath(atlasPath).OfType<Sprite>().ToDictionary(x => x.name);
            string[] subTextureNames = XDocument.Load(xmlPath)
                .Root.Elements("SubTexture")
                .Select(x => (string)x.Attribute("name"))
                .ToArray();

            for (int i = 0; i < controls.Length; i++)
            {
                int index = System.Array.IndexOf(subTextureNames, spriteNames[i]);
                Sprite sprite = index >= 0 && sprites.TryGetValue($"{atlasName}_sheet_default_{index}", out var found)
                    ? found
                    : null;
                if (sprite != null)
                    glyphs.Add(new ControllerPromptGlyph
                    {
                        Family = family,
                        Control = controls[i],
                        Sprite = sprite,
                    });
            }
        }

        private static void AddPromptToButtonPrefab(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;
                foreach (Button button in root.GetComponentsInChildren<Button>(true))
                    if (
                        !PrefabUtility.IsPartOfPrefabInstance(button)
                        && button.GetComponent<InputPromptDisplay>() == null
                    )
                    {
                        button.gameObject.AddComponent<InputPromptDisplay>();
                        changed = true;
                    }

                if (changed)
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }
    }
}
