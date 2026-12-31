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
        private bool _alwaysShow;

        private Button _button;
        private TMP_Text _label;
        private Image _image;
        private GameObject _glyphObject;
        private Vector4 _labelMargin;
        private bool _hasLabelMargin;
        private bool _wasVisible;
        private bool _pointerFocused;
        private bool _authoredGlyph;
        private float _glyphSize = 24f;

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
            var device = InputDeviceActivity.LastDevice as Gamepad;
            if (_alwaysShow && device == null)
                device = Gamepad.current;
            bool selected = EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject == gameObject;
            selected |= _pointerFocused;
            Sprite sprite = null;
            bool show = _button != null
                && !Hidden
                && (_alwaysShow || _button.IsInteractable() && (selected || _showWhenUnfocused) && device != null)
                && TryGetGlyph(device, out sprite);

            if (show)
            {
                if (_image.sprite != sprite)
                    _image.sprite = sprite;
                // Kenney glyphs are white: draw them in the label's rendered color (style tags included), so they
                // read on light and dark buttons alike. An authored glyph keeps its own color.
                if (!_authoredGlyph && _label != null && _label.textInfo != null && _label.textInfo.characterCount > 0)
                    _image.color = _label.textInfo.characterInfo[0].color;
            }

            if (_glyphObject.activeSelf != show)
            {
                if (show && _showWhenUnfocused && !_authoredGlyph)
                    FillButtonHeight();
                _glyphObject.SetActive(show);
            }

            if (_hasLabelMargin && _wasVisible != show)
            {
                Vector4 margin = _labelMargin;
                if (show)
                    margin.z += _glyphSize + 10f; // the glyph sits at the right edge
                _label.margin = margin;
                _wasVisible = show;
            }
        }

        // As the glyph comes up rather than on setup, when a layout may not have sized the button yet.
        private void FillButtonHeight()
        {
            _glyphSize = Mathf.Clamp(((RectTransform)transform).rect.height - 18f, 24f, 36f);
            ((RectTransform)_glyphObject.transform).sizeDelta = new Vector2(_glyphSize, _glyphSize);
        }

        public void SetActionPath(string actionPath)
        {
            if (!string.IsNullOrWhiteSpace(actionPath))
                _actionPath = actionPath;
        }

        /// <summary>
        /// Shows the glyph without focus too, as tall as the button leaves room for: nothing else points it out.
        /// </summary>
        public void SetShowWhenUnfocused(bool showWhenUnfocused) => _showWhenUnfocused = showWhenUnfocused;

        /// <summary>
        /// Puts <paramref name="actionPath"/>'s glyph on <paramref name="button"/> whenever a gamepad is in use,
        /// focused or not: for buttons with a shortcut of their own (End Turn on Start, the menu on Select).
        /// </summary>
        public static InputPromptDisplay ShowShortcut(Button button, string actionPath)
        {
            var prompt = button.GetComponent<InputPromptDisplay>();
            if (prompt == null)
                prompt = button.gameObject.AddComponent<InputPromptDisplay>();
            prompt.SetActionPath(actionPath);
            prompt.SetShowWhenUnfocused(true);
            return prompt;
        }

        /// <summary>Hides the glyph whatever else holds, e.g. while a rebind waits for the new button.</summary>
        public bool Hidden { get; set; }

        /// <summary>
        /// Shows the glyph whatever the focus and the last device, for screens where the button is the content
        /// (the controls list): the connected pad's art, or Xbox art with no pad.
        /// </summary>
        public void SetAlwaysShow(bool alwaysShow) => _alwaysShow = alwaysShow;

        /// <summary>Shows only binding <paramref name="index"/> of the action (e.g. one part of a composite); -1 = any.</summary>
        public void SetBindingIndex(int index) => _bindingIndex = index;

        private int _bindingIndex = -1;

        private bool TryGetGlyph(InputDevice device, out Sprite sprite)
        {
            sprite = null;
            if (_catalog == null)
                return false;

            var action = InputSystem.actions?.FindAction(_actionPath);
            if (action == null || !TryGetPromptControl(action, device, out var control, _bindingIndex))
                return false;

            sprite = _catalog.Get(InputDeviceFamilyResolver.Resolve(device), control);
            return sprite != null;
        }

        /// <summary>
        /// The prompt for the first of <paramref name="action"/>'s bindings that resolves to a control
        /// on <paramref name="device"/>. Resolving against the device covers usage bindings
        /// (<c>*/{Submit}</c>), device-specific layouts and binding overrides (remapping). With no device,
        /// explicit <c>&lt;Gamepad&gt;/</c> paths resolve by name and the Submit / Cancel usages to the south / east
        /// buttons every gamepad layout gives them. <paramref name="bindingIndex"/> limits it to one binding.
        /// </summary>
        public static bool TryGetPromptControl(
            InputAction action,
            InputDevice device,
            out InputPromptControl prompt,
            int bindingIndex = -1
        )
        {
            prompt = default;
            if (action == null)
                return false;

            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var binding = bindings[i];
                if (bindingIndex >= 0 && i != bindingIndex)
                    continue;
                if (binding.isComposite || string.IsNullOrEmpty(binding.effectivePath))
                    continue;

                if (device == null)
                {
                    const string gamepad = "<Gamepad>/";
                    string path = binding.effectivePath;
                    if (path.StartsWith(gamepad) && TryMapControlName(path.Substring(gamepad.Length).Split('/')[0], out prompt))
                        return true;
                    if (path.EndsWith("{Submit}") || path.EndsWith("{Cancel}"))
                    {
                        prompt = path.EndsWith("{Submit}") ? InputPromptControl.FaceSouth : InputPromptControl.FaceEast;
                        return true;
                    }
                    continue;
                }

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
            // An authored ControllerPromptGlyph child keeps its own layout (e.g. centred in a glyph-only button) and
            // the label stays put; otherwise the glyph is made at the button's right and the label moves aside.
            var glyphTransform = transform.Find("ControllerPromptGlyph");
            if (glyphTransform != null)
            {
                _glyphObject = glyphTransform.gameObject;
                _authoredGlyph = true;
                _hasLabelMargin = false;
            }
            else
            {
                _glyphObject = new GameObject(
                    "ControllerPromptGlyph",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image),
                    typeof(LayoutElement)
                );
                _glyphObject.transform.SetParent(transform, false);
                // Out of the button's own layout group, or a stacked button would grow a row for it.
                _glyphObject.GetComponent<LayoutElement>().ignoreLayout = true;
                var rect = (RectTransform)_glyphObject.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.anchoredPosition = new Vector2(-8f, 0f);
                rect.sizeDelta = new Vector2(24f, 24f);
            }

            _image = _glyphObject.GetComponent<Image>();
            _image.preserveAspect = true;
            _image.raycastTarget = false;
            _glyphObject.SetActive(false);
        }

        public void OnPointerEnter(PointerEventData eventData) => _pointerFocused = true;

        public void OnPointerExit(PointerEventData eventData) => _pointerFocused = false;
    }
}
