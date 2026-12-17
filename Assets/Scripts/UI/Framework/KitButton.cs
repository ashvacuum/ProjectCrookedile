using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// A <see cref="Button"/> that shows the UI kit's art for its pressed and disabled states while keeping the colour
    /// tint for hover and focus, which Unity's single transition can't do. Set the pressed and disabled colours to white
    /// so the art isn't tinted twice. Art set from code (an open tab) is taken as the new normal art.
    /// </summary>
    public class KitButton : Button
    {
        [Tooltip("Shown while the button is held down. Empty = the normal art.")]
        [SerializeField]
        private Sprite _pressedSprite;

        [Tooltip("Shown while the button can't be used. Empty = the normal art.")]
        [SerializeField]
        private Sprite _disabledSprite;

        private Sprite _normalSprite;

        protected override void Awake()
        {
            base.Awake();
            if (image != null)
                _normalSprite = image.sprite;
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            if (image == null)
                return;
            // Art someone else set (a tab bar marking the open tab) becomes the normal art, not something to undo.
            if (image.sprite != null && image.sprite != _pressedSprite && image.sprite != _disabledSprite)
                _normalSprite = image.sprite;
            if (_normalSprite == null)
                return;
            Sprite sprite = state switch
            {
                SelectionState.Pressed => _pressedSprite,
                SelectionState.Disabled => _disabledSprite,
                _ => null,
            };
            image.sprite = sprite != null ? sprite : _normalSprite;
        }
    }
}
