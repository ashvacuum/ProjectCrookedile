using System;
using System.Collections.Generic;
using Crookedile.Gameplay.Input;
using UnityEngine;

namespace Crookedile.UI.Input
{
    [Serializable]
    public struct ControllerPromptGlyph
    {
        public InputDeviceFamily Family;
        public InputPromptControl Control;
        public Sprite Sprite;
    }

    /// <summary>Sprite set used by focused buttons to show the active controller's control labels.</summary>
    [CreateAssetMenu(menuName = "Crookedile/UI/Controller Prompt Glyphs")]
    public class ControllerPromptGlyphCatalog : ScriptableObject
    {
        [SerializeField]
        private List<ControllerPromptGlyph> _glyphs = new List<ControllerPromptGlyph>();

        public Sprite Get(InputDeviceFamily family, InputPromptControl control)
        {
            Sprite sprite = Find(family, control);
            if (sprite != null)
                return sprite;

            sprite = Find(InputDeviceFamily.GenericGamepad, control);
            return sprite != null ? sprite : Find(InputDeviceFamily.Xbox, control);
        }

        public void ReplaceGlyphs(IEnumerable<ControllerPromptGlyph> glyphs)
        {
            _glyphs = new List<ControllerPromptGlyph>(glyphs);
        }

        /// <summary>The family's own sprite for the control, with no fallback; null when it has none.</summary>
        public Sprite Find(InputDeviceFamily family, InputPromptControl control)
        {
            foreach (var glyph in _glyphs)
                if (glyph.Family == family && glyph.Control == control)
                    return glyph.Sprite;

            return null;
        }
    }
}
