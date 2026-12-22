using System;
using System.Collections;
using System.Collections.Generic;
using Crookedile.Data.Localization;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Input;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Input
{
    /// <summary>
    /// The settings popup: Controls, Audio and Graphics tabs (LB / RB or click to switch), each a two-column list,
    /// names on the left and their inputs on the right. Controls lists every gamepad control the game uses as its
    /// Kenney glyph; pressing a remappable one waits for the next gamepad button and binds it
    /// (<see cref="InputRebinding"/>; B or Escape cancels, with a hint shown only then), and sticks and the shared
    /// Confirm / Back show greyed. Audio
    /// has volume sliders; Graphics cycles window mode, resolution, VSync and language (<see cref="GameSettings"/>). Reset
    /// restores the bindings, volumes and VSync. B closes it.
    /// </summary>
    public class SettingsView : UIView
    {
        [Serializable]
        private struct Entry
        {
            [Tooltip("Action as Map/Action in the project-wide input actions, e.g. Battle/EndTurn.")]
            public string Action;

            [Tooltip("Name shown in the left column.")]
            public string Label;

            [Tooltip(
                "Authored path of the one binding this row shows, e.g. <Gamepad>/rightTrigger for one side of "
                    + "Zoom. Empty = the action's first gamepad binding."
            )]
            public string Binding;

            [Tooltip(
                "Off for controls shown but not remappable: sticks, and the menu Confirm / Back every device shares."
            )]
            public bool Rebindable;
        }

        [Header("Controls")]
        [Tooltip("Every gamepad control the game uses, in row order.")]
        [SerializeField]
        private Entry[] _entries =
        {
            new Entry { Action = "Battle/EndTurn", Label = "End turn", Rebindable = true },
            new Entry { Action = "Battle/Menu", Label = "Battle menu", Rebindable = true },
            new Entry { Action = "Campaign/Menu", Label = "Campaign menu", Rebindable = true },
            new Entry { Action = "Campaign/Wait", Label = "Wait", Rebindable = true },
            new Entry { Action = "Campaign/EndDay", Label = "End day", Rebindable = true },
            new Entry { Action = "Campaign/Zoom", Label = "Zoom in", Binding = "<Gamepad>/rightTrigger", Rebindable = true },
            new Entry { Action = "Campaign/Zoom", Label = "Zoom out", Binding = "<Gamepad>/leftTrigger", Rebindable = true },
            new Entry { Action = "Campaign/Pan", Label = "Pan map" },
            new Entry { Action = "UI/Submit", Label = "Confirm" },
            new Entry { Action = "UI/Cancel", Label = "Back" },
            new Entry { Action = "UI/Navigate", Label = "Move selection", Binding = "<Gamepad>/dpad" },
        };

        [Tooltip(
            "Hidden row cloned per entry: a Name label and a Button holding a ControllerPromptGlyph image."
        )]
        [SerializeField]
        private GameObject _controlRowTemplate;

        [Header("Audio")]
        [SerializeField]
        private Slider _masterVolume;

        [SerializeField]
        private Slider _musicVolume;

        [SerializeField]
        private Slider _sfxVolume;

        [Tooltip("Toggles whether sound pauses while the game is in the background.")]
        [SerializeField]
        private Button _backgroundSound;

        [Tooltip("Toggles first-time hints (GameSettings.ShowTips).")]
        [SerializeField]
        private Button _tips;

        [Header("Focus")]
        [Tooltip("Colour of the focused row's label and the selected slider's handle, so a controller shows where it is.")]
        [SerializeField]
        private Color _focusColor = new Color(0.95f, 0.73f, 0.21f);

        [Header("Graphics")]
        [Tooltip("Cycles Fullscreen / Windowed.")]
        [SerializeField]
        private Button _windowMode;

        [Tooltip("Cycles through the screen's resolutions.")]
        [SerializeField]
        private Button _resolution;

        [SerializeField]
        private Button _vsync;

        [Tooltip("Cycles the frame-rate cap (30 / 60 / 120 / 144 / Unlimited). Locked while VSync is on.")]
        [SerializeField]
        private Button _frameRate;

        [Tooltip("Cycles the language. Works only when opened from the title screen; locked with a note in a run.")]
        [SerializeField]
        private Button _language;

        [Tooltip("The Language row's name label, which also carries the note while the row is locked.")]
        [SerializeField]
        private TMP_Text _languageLabel;

        [Header("Tabs")]
        [Tooltip("Tab buttons, in the same order as the pages.")]
        [SerializeField]
        private Button[] _tabs;

        [SerializeField]
        private GameObject[] _pages;

        [Tooltip("Button sprite of the open tab; the other tabs use the closed one.")]
        [SerializeField]
        private Sprite _openTabSprite;

        [SerializeField]
        private Sprite _closedTabSprite;

        [Tooltip("Glyph buttons at the ends of the tab bar, showing UI/PreviousTab and UI/NextTab.")]
        [SerializeField]
        private Button _previousTabButton;

        [SerializeField]
        private Button _nextTabButton;

        [Header("Cancel hint")]
        [Tooltip("Shown only while a rebind waits for a button: [glyph] Cancel.")]
        [SerializeField]
        private GameObject _cancelHint;

        [Tooltip("The hint's glyph: B on the pad in use after gamepad input, else this image's own Escape key.")]
        [SerializeField]
        private Image _cancelGlyph;

        [Tooltip("Glyph art by controller family. Loaded from Resources when left empty.")]
        [SerializeField]
        private ControllerPromptGlyphCatalog _catalog;

        [Header("Buttons")]
        [SerializeField]
        private Button _resetButton;

        [SerializeField]
        private Button _closeButton;

        private const string Scheme = "Gamepad";

        private readonly List<ControlRow> _rows = new();
        private InputActionRebindingExtensions.RebindingOperation _rebinding;

        // Screen changes land next frame, so the buttons show what was asked for until the view reopens.
        private bool _fullscreen;
        private Vector2Int _size;

        private sealed class ControlRow
        {
            public Button Button;
            public InputPromptDisplay Prompt;
            public TMP_Text Waiting;
            public InputAction Action;
            public int Binding;
        }

        // The press that cancels a rebind (B or Escape) must not also close the popup that frame.
        private int _rebindEndedFrame = -1;
        private Sprite _escapeSprite;

        private bool Rebinding => _rebinding != null || Time.frameCount == _rebindEndedFrame;

        public override bool EscapeClosable => !Rebinding;

        private void Awake()
        {
            if (_catalog == null)
                _catalog = Resources.Load<ControllerPromptGlyphCatalog>("InputPrompts/ControllerPromptGlyphs");
            _escapeSprite = _cancelGlyph.sprite;
            _cancelHint.SetActive(false);

            _closeButton.onClick.AddListener(CloseAsPopup);
            _resetButton.onClick.AddListener(() =>
            {
                InputRebinding.ResetAll();
                GameSettings.ResetAudioAndFrameRate();
                Refresh();
            });

            SetUpFocusCues();
            _masterVolume.onValueChanged.AddListener(v => GameSettings.MasterVolume = v);
            _musicVolume.onValueChanged.AddListener(v => GameSettings.MusicVolume = v);
            _sfxVolume.onValueChanged.AddListener(v => GameSettings.SfxVolume = v);

            // Every choice row steps both ways (left/right, or a click on either half), so a missed option is
            // one press back rather than a full lap.
            SettingStepper.Attach(_windowMode, _ =>
            {
                _fullscreen = !_fullscreen;
                GameSettings.Fullscreen = _fullscreen;
                RefreshGraphics();
            });
            SettingStepper.Attach(_resolution, dir =>
            {
                var sizes = GameSettings.Resolutions();
                if (sizes.Count == 0)
                    return;
                _size = sizes[Wrap(sizes.IndexOf(_size) + dir, sizes.Count)];
                GameSettings.Resolution = _size;
                RefreshGraphics();
            });
            SettingStepper.Attach(_backgroundSound, _ =>
            {
                GameSettings.PauseSoundInBackground = !GameSettings.PauseSoundInBackground;
                RefreshGraphics();
            });
            SettingStepper.Attach(_tips, _ =>
            {
                GameSettings.ShowTips = !GameSettings.ShowTips;
                RefreshGraphics();
            });
            SettingStepper.Attach(_vsync, _ =>
            {
                GameSettings.VSync = !GameSettings.VSync;
                RefreshGraphics();
            });
            SettingStepper.Attach(_frameRate, dir =>
            {
                var caps = GameSettings.FrameRateCaps;
                GameSettings.FrameRateCap = caps[Wrap(System.Array.IndexOf(caps, GameSettings.FrameRateCap) + dir, caps.Length)];
                RefreshGraphics();
            });

            SettingStepper.Attach(_language, dir =>
            {
                int current = 0;
                for (int i = 0; i < Loc.Languages.Count; i++)
                    if (Loc.Languages[i] == Loc.Current)
                        current = i;
                Loc.SetLanguage(Loc.Languages[Wrap(current + dir, Loc.Languages.Count)]).Forget();
                RefreshGraphics();
            });

            for (int i = 0; i < _tabs.Length; i++)
            {
                int tab = i;
                _tabs[i].onClick.AddListener(() => ShowTab(tab));
            }
            ConfigureTabGlyph(_previousTabButton, "UI/PreviousTab", -1);
            ConfigureTabGlyph(_nextTabButton, "UI/NextTab", 1);

            _controlRowTemplate.SetActive(false);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// <see cref="Open"/> with the language unlocked. Only the title screen calls it: a run's screens don't
        /// rebuild their text halfway through.
        /// </summary>
        public void OpenFromTitle()
        {
            _languageUnlocked = true;
            Open();
        }

        private bool _languageUnlocked;

        /// <summary>Fills every row from the current settings and shows the popup on its first tab.</summary>
        public void Open()
        {
            if (_rows.Count == 0)
                BuildControlRows();
            _fullscreen = GameSettings.Fullscreen;
            _size = GameSettings.Resolution;
            Refresh();
            PushAsPopup();
        }

        public override void OnPushed() => ShowTab(0);

        public override void OnPopped()
        {
            _rebinding?.Cancel();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void Update()
        {
            if (!IsOnStack)
                return;
            HighlightFocusedRow();
            // A gamepad rebind ignores the keyboard, so Escape (UI/Cancel) cancels it from here.
            if (_rebinding != null && InputSystem.actions?.FindAction("UI/Cancel")?.WasPressedThisFrame() == true)
                _rebinding.Cancel();
            if (Rebinding)
                return;
            // Cancel closes it through the router.
            if (InputSystem.actions?.FindAction("UI/PreviousTab")?.WasPressedThisFrame() == true)
                ShowTab(_tab - 1);
            else if (InputSystem.actions?.FindAction("UI/NextTab")?.WasPressedThisFrame() == true)
                ShowTab(_tab + 1);
        }

        private int _tab;

        // Each settings row's label and its resting colour, for the focus highlight.
        private readonly List<(Transform row, TMP_Text label, Color rest)> _rowLabels = new();

        /// <summary>
        /// Gives every row a focus cue (its label turns <see cref="_focusColor"/>) and each volume
        /// slider a gold handle when selected and a live percentage beside it.
        /// </summary>
        private void SetUpFocusCues()
        {
            foreach (var page in _pages)
                if (page != null)
                    foreach (Transform row in page.transform)
                        if (row.Find("Name") is { } name && name.TryGetComponent(out TMP_Text label))
                            _rowLabels.Add((row, label, label.color));

            foreach (var slider in new[] { _masterVolume, _musicVolume, _sfxVolume })
            {
                if (slider == null)
                    continue;
                var colors = slider.colors;
                colors.selectedColor = _focusColor;
                colors.highlightedColor = _focusColor;
                slider.colors = colors;

                var name = slider.transform.parent.Find("Name");
                if (name == null || slider.transform.parent.Find("Value") != null)
                    continue;
                var value = Instantiate(name.gameObject, slider.transform.parent);
                value.name = "Value";
                var text = value.GetComponent<TMP_Text>();
                text.alignment = TextAlignmentOptions.MidlineRight;
                if (value.TryGetComponent(out LayoutElement layout))
                {
                    layout.minWidth = layout.preferredWidth = 80f;
                    layout.flexibleWidth = 0f;
                }
                void Show(float v) => text.text = $"{Mathf.RoundToInt(v * 100f)}%";
                Show(slider.value);
                slider.onValueChanged.AddListener(Show);
            }
        }

        private void HighlightFocusedRow()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            foreach (var (row, label, rest) in _rowLabels)
                label.color = selected != null && selected.transform.IsChildOf(row) ? _focusColor : rest;
        }

        /// <summary>Opens page <paramref name="index"/> (wrapping) and selects its first live control.</summary>
        private void ShowTab(int index)
        {
            _tab = (index % _pages.Length + _pages.Length) % _pages.Length;
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].SetActive(i == _tab);
                _tabs[i].image.sprite = i == _tab ? _openTabSprite : _closedTabSprite;
            }

            foreach (var selectable in _pages[_tab].GetComponentsInChildren<Selectable>())
                if (selectable.IsInteractable())
                {
                    EventSystem.current?.SetSelectedGameObject(selectable.gameObject);
                    return;
                }
            EventSystem.current?.SetSelectedGameObject(_tabs[_tab].gameObject);
        }

        private void ConfigureTabGlyph(Button button, string action, int step)
        {
            var prompt = button.GetComponent<InputPromptDisplay>();
            if (prompt == null)
                prompt = button.gameObject.AddComponent<InputPromptDisplay>();
            prompt.SetActionPath(action);
            prompt.SetAlwaysShow(true);
            button.onClick.AddListener(() => ShowTab(_tab + step));
        }

        private void BuildControlRows()
        {
            foreach (var entry in _entries)
            {
                var action = InputSystem.actions?.FindAction(entry.Action);
                int binding = action == null ? -1 : InputRebinding.FindBinding(action, Scheme, entry.Binding);
                if (binding < 0)
                    continue;

                // Straight after the template and the rows already made.
                var go = Instantiate(_controlRowTemplate, _controlRowTemplate.transform.parent);
                go.transform.SetSiblingIndex(_controlRowTemplate.transform.GetSiblingIndex() + 1 + _rows.Count);
                go.name = entry.Label;
                go.SetActive(true);
                go.transform.Find("Name").GetComponent<TMP_Text>().text = entry.Label;

                var button = go.GetComponentInChildren<Button>(true);
                var prompt = button.GetComponent<InputPromptDisplay>();
                if (prompt == null)
                    prompt = button.gameObject.AddComponent<InputPromptDisplay>();
                prompt.SetActionPath(entry.Action);
                prompt.SetBindingIndex(binding);
                prompt.SetAlwaysShow(true);
                button.interactable = entry.Rebindable;

                var row = new ControlRow
                {
                    Button = button,
                    Prompt = prompt,
                    Waiting = button.GetComponentInChildren<TMP_Text>(true),
                    Action = action,
                    Binding = binding,
                };
                button.onClick.AddListener(() => StartCoroutine(Rebind(row)));
                _rows.Add(row);
            }
        }

        private void Refresh()
        {
            foreach (var row in _rows)
            {
                row.Prompt.Hidden = false;
                row.Waiting.text = string.Empty;
            }
            _masterVolume.SetValueWithoutNotify(GameSettings.MasterVolume);
            _musicVolume.SetValueWithoutNotify(GameSettings.MusicVolume);
            _sfxVolume.SetValueWithoutNotify(GameSettings.SfxVolume);
            RefreshGraphics();
        }

        private void RefreshGraphics()
        {
            SetLabel(_windowMode, _fullscreen ? "Fullscreen" : "Windowed");
            SetLabel(_resolution, $"{_size.x} × {_size.y}");
            SetLabel(_vsync, GameSettings.VSync ? "On" : "Off");
            if (_backgroundSound != null)
                SetLabel(_backgroundSound, GameSettings.PauseSoundInBackground ? "Pause" : "Keep playing");
            if (_tips != null)
                SetLabel(_tips, GameSettings.ShowTips ? "On" : "Off");
            int cap = GameSettings.FrameRateCap;
            SetLabel(_frameRate, GameSettings.VSync ? "Monitor" : cap > 0 ? $"{cap} FPS" : "Unlimited");
            _frameRate.interactable = !GameSettings.VSync;
            string language = Loc.Get("ui.settings.language");
            _languageLabel.text = _languageUnlocked
                ? language
                : $"{language}\n<size=60%>{Loc.Get("ui.settings.language_locked")}</size>";
            SetLabel(_language, Loc.NameOf(Loc.Current));
            _language.interactable = _languageUnlocked;
        }

        private static void SetLabel(Button button, string text) => SettingStepper.SetValue(button, text);

        private static int Wrap(int index, int count) => ((index % count) + count) % count;

        private IEnumerator Rebind(ControlRow row)
        {
            if (_rebinding != null)
                yield break;
            row.Prompt.Hidden = true;
            row.Waiting.text = "…";

            // The press that chose this row must not become the new binding, and navigation must not move
            // the selection while the player picks a button.
            var events = EventSystem.current;
            if (events != null)
                events.sendNavigationEvents = false;
            yield return new WaitUntil(() => Gamepad.current == null || !Gamepad.current.buttonSouth.isPressed);

            ShowCancelHint(true);
            _rebinding = InputRebinding.Rebind(
                row.Action,
                row.Binding,
                _ =>
                {
                    _rebinding = null;
                    _rebindEndedFrame = Time.frameCount;
                    ShowCancelHint(false);
                    if (events != null)
                        events.sendNavigationEvents = true;
                    Refresh();
                }
            );
        }

        /// <summary>The cancel hint, in the art of the device last used: B on that pad, or the Escape key.</summary>
        private void ShowCancelHint(bool show)
        {
            _cancelHint.SetActive(show);
            if (!show)
                return;
            Sprite pad =
                InputDeviceActivity.LastDevice is Gamepad gamepad && _catalog != null
                    ? _catalog.Get(InputDeviceFamilyResolver.Resolve(gamepad), InputPromptControl.FaceEast)
                    : null;
            _cancelGlyph.sprite = pad != null ? pad : _escapeSprite;
        }
    }
}
