using Crookedile.Gameplay.Input;
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Input
{
    /// <summary>
    /// Turns a Settings value button into a left/right selector. Left and right (d-pad, stick or arrow keys) step
    /// the value back and forward; with a mouse, a click on the button's left half steps back and on its right
    /// half forward. Submit does nothing: a choice row changes only sideways. Up and down still move between rows.
    /// While a gamepad is in use the focused row shows the pad's d-pad left/right glyphs at its edges; otherwise
    /// it reads "&lt; value &gt;".
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class SettingStepper : MonoBehaviour, IMoveHandler, IPointerDownHandler
    {
        private const float GlyphSize = 24f;
        private const float GlyphInset = 8f;

        private Action<int> _step;
        private int? _clickDirection;
        private Button _button;
        private TMP_Text _label;
        private Image _left;
        private Image _right;
        private string _value = "";
        private bool _padShown;
        private Vector4 _labelMargin;
        private ControllerPromptGlyphCatalog _catalog;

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
                // Only a pointer click steps; Submit (no pointer) leaves the value alone.
                if (stepper._clickDirection is int direction)
                    step(direction);
                stepper._clickDirection = null;
            });
            // The d-pad glyphs replace the Submit prompt on this row.
            if (button.TryGetComponent(out InputPromptDisplay prompt))
                prompt.Hidden = true;
        }

        /// <summary>Shows <paramref name="value"/> on the button, with arrows or glyphs around it.</summary>
        public static void SetValue(Button button, string value)
        {
            var stepper = button.GetComponent<SettingStepper>();
            if (stepper == null)
            {
                button.GetComponentInChildren<TMP_Text>(true).text = value;
                return;
            }
            stepper._value = value;
            stepper.Render();
        }

        private void Awake()
        {
            _button = GetComponent<Button>();
            _label = GetComponentInChildren<TMP_Text>(true);
            _labelMargin = _label != null ? _label.margin : Vector4.zero;
            _catalog = Resources.Load<ControllerPromptGlyphCatalog>("InputPrompts/ControllerPromptGlyphs");
            _left = MakeGlyph("PadLeft", 0f, GlyphInset);
            _right = MakeGlyph("PadRight", 1f, -GlyphInset);
        }

        private Image MakeGlyph(string name, float anchorX, float x)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(transform, false);
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(anchorX, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(GlyphSize, GlyphSize);
            var image = go.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            // Kept in the art's own colours, so the highlighted arm still says which way; an outline lifts the
            // white pad off the light button.
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.08f, 0.06f, 0.9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            go.SetActive(false);
            return image;
        }

        private void LateUpdate()
        {
            var pad = InputDeviceActivity.LastDevice as Gamepad;
            bool focused = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
            bool show = pad != null && focused && _button.IsInteractable() && _catalog != null;
            if (show)
            {
                var family = InputDeviceFamilyResolver.Resolve(pad);
                _left.sprite = _catalog.Get(family, InputPromptControl.DpadLeft);
                _right.sprite = _catalog.Get(family, InputPromptControl.DpadRight);
                show = _left.sprite != null && _right.sprite != null;
            }
            if (show == _padShown)
                return;
            _padShown = show;
            Render();
        }

        private void Render()
        {
            if (_left == null || _label == null)
                return;
            _left.gameObject.SetActive(_padShown);
            _right.gameObject.SetActive(_padShown);
            if (_padShown)
            {
                var margin = _labelMargin;
                margin.x += GlyphSize + GlyphInset;
                margin.z += GlyphSize + GlyphInset;
                _label.margin = margin;
                _label.text = _value;
            }
            else
            {
                _label.margin = _labelMargin;
                _label.text = $"<noparse><</noparse>  {_value}  <noparse>></noparse>";
            }
        }

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir is not (MoveDirection.Left or MoveDirection.Right))
                return;
            if (!_button.IsInteractable())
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
    }
}
