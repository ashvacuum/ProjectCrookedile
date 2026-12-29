using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign's one answer-me popup: a title, an optional picture, a body, an optional result line and a list
    /// of choices, each with a detail line under it. Events, their results, card and ally picks and the end of a run
    /// all show in it; <see cref="CampaignFlow"/> fills it. A locked choice stays listed, unpressable, its detail
    /// saying why, so a gamepad (which can't hover) still reads it. Escape closes it only when it was opened to be
    /// read; every other state it shows needs an answer. The first open choice is selected, so a gamepad can answer straight away.
    /// </summary>
    public class ChoicePopup : UIView
    {
        /// <summary>One answer: its label, the line under it, whether it can be chosen now, and what choosing does.</summary>
        public readonly struct Choice
        {
            public readonly string Label;
            public readonly string Detail;
            public readonly bool Enabled;
            public readonly Action OnChosen;

            public Choice(string label, string detail, bool enabled, Action onChosen)
            {
                Label = label;
                Detail = detail;
                Enabled = enabled;
                OnChosen = onChosen;
            }
        }

        [Tooltip("Optional picture at the top; hidden when the content has none.")]
        [SerializeField]
        private Image _image;

        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private TMP_Text _body;

        [Tooltip("What just happened (an event's result); hidden when empty.")]
        [SerializeField]
        private TMP_Text _result;

        [Tooltip("Layout the choice buttons are added to (the scroll list's Content).")]
        [SerializeField]
        private RectTransform _choices;

        [Tooltip("The scroll list holding the choices.")]
        [SerializeField]
        private ScrollRect _scroll;

        [Tooltip("The scroll list's layout height, sized to its choices up to the cap below.")]
        [SerializeField]
        private LayoutElement _scrollHeight;

        [Tooltip("Tallest the choice list grows before it scrolls, in canvas units.")]
        [SerializeField, Min(100f)]
        private float _maxChoicesHeight = 520f;

        [Tooltip("Choice Button prefab: a Button with Label and Detail texts.")]
        [SerializeField]
        private GameObject _choicePrefab;

        private readonly List<Button> _buttons = new List<Button>();

        private bool _escapeCloses;

        public override bool EscapeClosable => _escapeCloses;

        private void Awake() => gameObject.SetActive(false);

        /// <summary>
        /// Shows (or refills, if already open) the popup with this content. <paramref name="escapeCloses"/> is for
        /// content that is only read and needs no answer.
        /// </summary>
        public void Open(
            string title,
            string body,
            Sprite image,
            string result,
            IReadOnlyList<Choice> choices,
            bool escapeCloses = false
        )
        {
            _escapeCloses = escapeCloses;
            // Shown first: an inactive layout measures nothing, and the list is sized below.
            if (!IsOnStack)
                PushAsPopup();

            _title.text = title;
            _body.text = body ?? string.Empty;
            // The box around the text goes with it, or it stays behind as an empty strip.
            _body.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(body));
            _result.text = result ?? string.Empty;
            _result.gameObject.SetActive(!string.IsNullOrEmpty(result));
            _image.sprite = image;
            _image.gameObject.SetActive(image != null);

            foreach (var button in _buttons)
            {
                // Inactive at once, so the list's height below no longer counts it; destroyed at the frame's end.
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            _buttons.Clear();
            foreach (var choice in choices)
                _buttons.Add(Spawn(choice, _choices));

            // The list is as tall as its choices, up to the cap; past it, it scrolls.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_choices);
            _scrollHeight.preferredHeight = Mathf.Min(_maxChoicesHeight, LayoutUtility.GetPreferredHeight(_choices));
            _scroll.verticalNormalizedPosition = 1f;
            SelectFirst();
        }

        /// <summary>Closes the popup if it is open.</summary>
        public void Close()
        {
            if (IsOnStack)
                CloseAsPopup();
        }

        public override void OnPopped() => EventSystem.current?.SetSelectedGameObject(null);

        // Scrolls the list so a choice the gamepad selected is never hidden.
        private void Update()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null || !selected.transform.IsChildOf(_choices))
                return;
            var viewport = _scroll.viewport;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, selected.transform);
            if (bounds.max.y > viewport.rect.yMax)
                _choices.anchoredPosition -= new Vector2(0f, bounds.max.y - viewport.rect.yMax);
            else if (bounds.min.y < viewport.rect.yMin)
                _choices.anchoredPosition += new Vector2(0f, viewport.rect.yMin - bounds.min.y);
        }

        /// <summary>A choice button under <paramref name="parent"/>, built from the choice prefab.</summary>
        protected Button Spawn(Choice choice, Transform parent)
        {
            var go = Instantiate(_choicePrefab, parent);
            go.name = choice.Label;
            go.transform.Find("Label").GetComponent<TMP_Text>().text = choice.Label;
            var detail = go.transform.Find("Detail").GetComponent<TMP_Text>();
            detail.text = choice.Detail ?? string.Empty;
            detail.gameObject.SetActive(!string.IsNullOrEmpty(choice.Detail));
            var button = go.GetComponent<Button>();
            button.interactable = choice.Enabled;
            var onChosen = choice.OnChosen;
            button.onClick.AddListener(() => onChosen?.Invoke());
            return button;
        }

        private void SelectFirst()
        {
            var first = _buttons.Find(b => b.interactable);
            EventSystem.current?.SetSelectedGameObject(first != null ? first.gameObject : null);
        }
    }
}
