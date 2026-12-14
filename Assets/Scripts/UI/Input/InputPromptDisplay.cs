using Crookedile.Gameplay.Input;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Input
{
    /// <summary>
    /// Shows the glyph for this button's Gamepad binding while it has gamepad focus. One shared
    /// component on the button prefabs keeps all UI prompts in the same place and style.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public class InputPromptDisplay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("Input System action whose Gamepad binding this button displays.")]
        [SerializeField]
        private string _actionPath = "UI/Submit";

        [Tooltip("Glyph art by controller family. Loaded from Resources when left empty.")]
        [SerializeField]
        private ControllerPromptGlyphCatalog _catalog;

        private bool _showWhenUnfocused;

        private Button _button;
        private TMP_Text _label;
        private Image _image;
        private GameObject _glyphObject;
        private Vector4 _labelMargin;
        private bool _hasLabelMargin;
        private bool _wasVisible;
        private bool _pointerFocused;

        private void Awake()
        {
            _button = GetComponent<Button>();
            _label = GetComponentInChildren<TMP_Text>(true);
            if (_label != null)
            {
                _labelMargin = _label.margin;
                _hasLabelMargin = true;
            }

            if (_catalog == null)
                _catalog = Resources.Load<ControllerPromptGlyphCatalog>("InputPrompts/ControllerPromptGlyphs");

            CreateGlyphObject();
        }

        private void LateUpdate()
        {
            var device = InputDeviceActivity.LastDevice;
            bool selected = EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject == gameObject;
            selected |= _pointerFocused;
            Sprite sprite = null;
            bool show = _button != null
                && _button.IsInteractable()
                && (selected || _showWhenUnfocused)
                && device is Gamepad
                && TryGetGlyph(device, out sprite);

            if (show)
            {
                if (_image.sprite != sprite)
                    _image.sprite = sprite;
            }

            if (_glyphObject.activeSelf != show)
                _glyphObject.SetActive(show);

            if (_hasLabelMargin && _wasVisible != show)
            {
                Vector4 margin = _labelMargin;
                if (show)
                    margin.x += 34f;
                _label.margin = margin;
                _wasVisible = show;
            }
        }

        public void SetActionPath(string actionPath)
        {
            if (!string.IsNullOrWhiteSpace(actionPath))
                _actionPath = actionPath;
        }

        public void SetShowWhenUnfocused(bool showWhenUnfocused) => _showWhenUnfocused = showWhenUnfocused;

        private bool TryGetGlyph(InputDevice device, out Sprite sprite)
        {
            sprite = null;
            if (_catalog == null)
                return false;

            var action = InputSystem.actions?.FindAction(_actionPath);
            if (action == null || !TryGetPromptControl(action, device, out var control))
                return false;

            sprite = _catalog.Get(InputDeviceFamilyResolver.Resolve(device), control);
            return sprite != null;
        }

        /// <summary>
        /// The prompt for the first of <paramref name="action"/>'s bindings that resolves to a control
        /// on <paramref name="device"/>. Resolving against the device covers usage bindings
        /// (<c>*/{Submit}</c>), device-specific layouts and binding overrides (remapping).
        /// </summary>
        public static bool TryGetPromptControl(
            InputAction action,
            InputDevice device,
            out InputPromptControl prompt
        )
        {
            prompt = default;
            if (action == null || device == null)
                return false;

            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath))
                    continue;

                // A composite part like rightStick/up shows its parent's glyph (the stick).
                for (
                    InputControl control = InputControlPath.TryFindControl(device, binding.effectivePath);
                    control != null && control != device;
                    control = control.parent
                )
                    if (TryMapControlName(control.name, out prompt))
                        return true;
            }

            return false;
        }

        private static bool TryMapControlName(string name, out InputPromptControl prompt)
        {
            switch (name.ToLowerInvariant())
            {
                case "buttonsouth": prompt = InputPromptControl.FaceSouth; return true;
                case "buttoneast": prompt = InputPromptControl.FaceEast; return true;
                case "buttonwest": prompt = InputPromptControl.FaceWest; return true;
                case "buttonnorth": prompt = InputPromptControl.FaceNorth; return true;
                case "start": prompt = InputPromptControl.Start; return true;
                case "select": prompt = InputPromptControl.Select; return true;
                case "leftstick": prompt = InputPromptControl.LeftStick; return true;
                case "rightstick": prompt = InputPromptControl.RightStick; return true;
                case "dpad": prompt = InputPromptControl.Dpad; return true;
                case "leftshoulder": prompt = InputPromptControl.LeftShoulder; return true;
                case "rightshoulder": prompt = InputPromptControl.RightShoulder; return true;
                case "lefttrigger": prompt = InputPromptControl.LeftTrigger; return true;
                case "righttrigger": prompt = InputPromptControl.RightTrigger; return true;
                default: prompt = default; return false;
            }
        }

        private void CreateGlyphObject()
        {
            var glyphTransform = transform.Find("ControllerPromptGlyph");
            if (glyphTransform == null)
            {
                _glyphObject = new GameObject("ControllerPromptGlyph", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                _glyphObject.transform.SetParent(transform, false);
            }
            else
                _glyphObject = glyphTransform.gameObject;

            var rect = (RectTransform)_glyphObject.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(8f, 0f);
            rect.sizeDelta = new Vector2(24f, 24f);

            _image = _glyphObject.GetComponent<Image>();
            _image.preserveAspect = true;
            _image.raycastTarget = false;
            _glyphObject.SetActive(false);
        }

        public void OnPointerEnter(PointerEventData eventData) => _pointerFocused = true;

        public void OnPointerExit(PointerEventData eventData) => _pointerFocused = false;
    }
}
