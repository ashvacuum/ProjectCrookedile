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
            if (action == null)
                return false;

            InputPromptControl? control = FindGamepadControl(action);
            if (!control.HasValue)
                return false;

            sprite = _catalog.Get(InputDeviceFamilyResolver.Resolve(device), control.Value);
            return sprite != null;
        }

        private static InputPromptControl? FindGamepadControl(InputAction action)
        {
            foreach (var binding in action.bindings)
            {
                if (binding.isComposite || !HasGamepadGroup(binding.groups))
                    continue;

                string path = string.IsNullOrEmpty(binding.effectivePath) ? binding.path : binding.effectivePath;
                if (string.IsNullOrEmpty(path))
                    continue;

                int slash = path.LastIndexOf('/');
                string control = slash >= 0 ? path.Substring(slash + 1) : path;
                switch (control.ToLowerInvariant())
                {
                    case "buttonsouth":
                        return InputPromptControl.FaceSouth;
                    case "buttoneast":
                        return InputPromptControl.FaceEast;
                    case "buttonwest":
                        return InputPromptControl.FaceWest;
                    case "buttonnorth":
                        return InputPromptControl.FaceNorth;
                    case "start":
                        return InputPromptControl.Start;
                    case "select":
                        return InputPromptControl.Select;
                    case "leftstick":
                        return InputPromptControl.LeftStick;
                    case "rightstick":
                        return InputPromptControl.RightStick;
                    case "dpad":
                        return InputPromptControl.Dpad;
                    case "leftshoulder":
                        return InputPromptControl.LeftShoulder;
                    case "rightshoulder":
                        return InputPromptControl.RightShoulder;
                    case "lefttrigger":
                        return InputPromptControl.LeftTrigger;
                    case "righttrigger":
                        return InputPromptControl.RightTrigger;
                }
            }

            return null;
        }

        private static bool HasGamepadGroup(string groups)
        {
            if (string.IsNullOrEmpty(groups))
                return false;

            foreach (string group in groups.Split(';'))
                if (group == "Gamepad")
                    return true;

            return false;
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
