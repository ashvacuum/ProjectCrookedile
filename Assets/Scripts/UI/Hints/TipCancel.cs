using Crookedile.UI.Battle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crookedile.UI.Hints
{
    /// <summary>
    /// Escape, or a gamepad's Cancel, as the way to dismiss a tip, on the frames nothing else wants the press: no popup
    /// is open, no card is being aimed or dragged and the gamepad isn't walking the board. Judged by how the last frame
    /// ended, so the press that closes a popup or calls off an aim never dismisses a tip as well.
    /// </summary>
    internal sealed class TipCancel
    {
        private InputAction _action;
        private UIRouter _router;
        private bool _free;

        /// <summary>Notes whether the next frame's press is free. Call every LateUpdate.</summary>
        public void Track()
        {
            if (_router == null)
                _router = Object.FindFirstObjectByType<UIRouter>();
            _free =
                (_router == null || !_router.HasOpenPopup)
                && CardButton.ArmedCard == null
                && CardButton.DraggedCard == null
                && !BattleGamepadInput.OnBoard;
        }

        /// <summary>Cancel was pressed this frame and is the tip's to take.</summary>
        public bool Pressed()
        {
            _action ??= InputSystem.actions?.FindAction("UI/Cancel");
            return _free && _action != null && _action.WasPressedThisFrame();
        }
    }
}
