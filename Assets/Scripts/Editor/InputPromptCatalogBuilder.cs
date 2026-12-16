using System.Collections.Generic;
using System.Linq;
using Crookedile.Gameplay.Input;
using Crookedile.UI.Input;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.Editor
{
    /// <summary>Builds the runtime glyph catalog from the project's imported controller art.</summary>
    public static class InputPromptCatalogBuilder
    {
        private const string CatalogPath = "Assets/Resources/InputPrompts/ControllerPromptGlyphs.asset";

        /// <summary>
        /// Each family's art folder and glyph file per control (Default/<name>.png), in <see cref="InputPromptControl"/>
        /// order: south, east, west, north, start, select, left stick, right stick, d-pad, left and
        /// right shoulder, left and right trigger, d-pad left and right. Positions, not letters: Switch's south button is B.
        /// Generic pads and keyboards have no lettered face art and fall back to Xbox.
        /// </summary>
        public static readonly Dictionary<InputDeviceFamily, (string Folder, string[] Sprites)> Families =
            new()
            {
                {
                    InputDeviceFamily.Xbox,
                    ("Xbox Series", new[]
                    {
                        "xbox_button_a", "xbox_button_b", "xbox_button_x", "xbox_button_y",
                        "xbox_button_menu", "xbox_button_view", "xbox_stick_l", "xbox_stick_r", "xbox_dpad",
                        "xbox_lb", "xbox_rb", "xbox_lt", "xbox_rt", "xbox_dpad_left", "xbox_dpad_right",
                    })
                },
                {
                    InputDeviceFamily.PlayStation,
                    ("PlayStation Series", new[]
                    {
                        "playstation_button_cross", "playstation_button_circle",
                        "playstation_button_square", "playstation_button_triangle",
                        "playstation5_button_options", "playstation5_button_create",
                        "playstation_stick_l", "playstation_stick_r", "playstation_dpad",
                        "playstation_trigger_l1", "playstation_trigger_r1",
                        "playstation_trigger_l2", "playstation_trigger_r2", "playstation_dpad_left", "playstation_dpad_right",
                    })
                },
                {
                    InputDeviceFamily.Nintendo,
                    ("Nintendo Switch", new[]
                    {
                        "switch_button_b", "switch_button_a", "switch_button_y", "switch_button_x",
                        "switch_button_plus", "switch_button_minus", "switch_stick_l", "switch_stick_r",
                        "switch_dpad", "switch_button_l", "switch_button_r", "switch_button_zl", "switch_button_zr", "switch_dpad_left", "switch_dpad_right",
                    })
                },
                {
                    InputDeviceFamily.SteamDeck,
                    ("Steam Deck", new[]
                    {
                        "steamdeck_button_a", "steamdeck_button_b", "steamdeck_button_x", "steamdeck_button_y",
                        "steamdeck_button_options", "steamdeck_button_view", "steamdeck_stick_l", "steamdeck_stick_r",
                        "steamdeck_dpad", "steamdeck_button_l1", "steamdeck_button_r1",
                        "steamdeck_button_l2", "steamdeck_button_r2", "steamdeck_dpad_left", "steamdeck_dpad_right",
                    })
                },
                {
                    InputDeviceFamily.SteamController,
                    ("Steam Controller", new[]
                    {
                        "steam_button_a", "steam_button_b", "steam_button_x", "steam_button_y",
                        "steam_button_start_icon", "steam_button_back_icon", "steam_stick", "steam_pad",
                        "steam_dpad", "steam_lb", "steam_rb", "steam_lt", "steam_rt", "steam_dpad_left", "steam_dpad_right",
                    })
                },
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
            foreach (var pair in Families)
                AddGlyphs(glyphs, pair.Key, pair.Value.Folder, pair.Value.Sprites);

            catalog.ReplaceGlyphs(glyphs);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI" }))
                AddPromptToButtonPrefab(AssetDatabase.GUIDToAssetPath(guid));

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void AddGlyphs(
            List<ControllerPromptGlyph> glyphs,
            InputDeviceFamily family,
            string folder,
            string[] spriteNames
        )
        {
            for (int i = 0; i < spriteNames.Length; i++)
            {
                Sprite sprite = GlyphSprite(folder, spriteNames[i]);
                if (sprite == null)
                    continue;
                glyphs.Add(new ControllerPromptGlyph
                {
                    Family = family,
                    Control = (InputPromptControl)i,
                    Sprite = sprite,
                });
            }
        }

        /// <summary>
        /// The glyph's own Kenney PNG, <c>Assets/Art/Input/&lt;folder&gt;/Default/&lt;name&gt;.png</c>, imported as one
        /// sprite. The packed sheets are not used: Unity's slices of them don't follow the XML order.
        /// </summary>
        public static Sprite GlyphSprite(string folder, string name)
        {
            string path = $"Assets/Art/Input/{folder}/Default/{name}.png";
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
            if (sprites.Count == 1)
                return sprites[0];
            Debug.LogWarning(
                sprites.Count == 0
                    ? $"Input prompts: no sprite at {path}"
                    : $"Input prompts: {path} is sliced into {sprites.Count} sprites; import it as Single"
            );
            return null;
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
