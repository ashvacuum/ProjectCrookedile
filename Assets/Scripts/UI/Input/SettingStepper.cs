using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Input
{
    /// <summary>
    /// Turns a Settings value button into a left/right selector: left steps back and right steps forward on a
    /// gamepad or keyboard; a click on the button's left half steps back, on its right half forward; Submit steps
    /// forward. Up and down still move between rows.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class SettingStepper : MonoBehaviour, IMoveHandler, IPointerDownHandler
    {
        private Action<int> _step;
        private int _clickDirection = 1;

        /// <summary>Wires <paramref name="button"/> to call <paramref name="step"/> with -1 or +1.</summary>
        public static void Attach(Button button, Action<int> step)
        {
            if (button == null)
                return;
            var stepper = button.GetComponent<SettingStepper>() ?? button.gameObject.AddComponent<SettingStepper>();
            stepper._step = step;
            // Left/right belong to the value now, so the button only navigates up and down.
            button.navigation = new Navigation { mode = Navigation.Mode.Vertical };
            button.onClick.AddListener(() =>
            {
                int direction = stepper._clickDirection;
                stepper._clickDirection = 1; // Submit, which has no pointer, steps forward
                step(direction);
            });
        }

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir is not (MoveDirection.Left or MoveDirection.Right))
                return;
            if (!GetComponent<Button>().IsInteractable())
                return;
            _step?.Invoke(eventData.moveDir == MoveDirection.Left ? -1 : 1);
            eventData.Use();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            var rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out var local);
            _clickDirection = local.x < rect.rect.center.x ? -1 : 1;
        }

        /// <summary>"&lt; value &gt;": the arrows say the row steps both ways.</summary>
        public static string Label(string value) => $"<noparse><</noparse>  {value}  <noparse>></noparse>";
    }
}
