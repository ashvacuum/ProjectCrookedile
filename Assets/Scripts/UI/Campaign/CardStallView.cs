using System;
using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.UI.Battle;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The card ukay-ukay: the stall's cards stand in bins like records, sunk so only a sliver shows
    /// above the bin's front. Filler cards that aren't for sale stand among them, and no sliver shows
    /// a price, so finding the stock means rifling through. A page of bins stands in rows, like a table.
    /// Highlighting a card lifts it out, with its price tag if it's for sale, and the side pane shows
    /// it with its price and Buy. The last highlighted card stays up when the pointer leaves, so the
    /// pointer can reach Buy.
    ///
    /// Gamepad and keyboard: left/right rifles card by card across the page and onto the next or
    /// previous page at its ends; up/down moves to the row of bins behind or in front; Submit buys the card that's up; Cancel goes back. The view
    /// reads these itself and keeps the EventSystem off its buttons, so one press never acts twice.
    ///
    /// Cards are rented from <see cref="BattlePoolManager"/> like the card picker's, only for the
    /// page on screen. The crate and preview carry a CanvasGroup that blocks no raycasts, so the cards' own
    /// hand hover stays off and the stall hit-tests the cards itself.
    /// </summary>
    public class CardStallView : UIView
    {
        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private TMP_Text _wallet;

        [Tooltip("Where the cards stand. Cards are placed along its bottom edge, left to right.")]
        [SerializeField]
        private RectTransform _crate;

        [Tooltip(
            "A bin's front panel; drawn over the resting cards, hiding all but their slivers. Cloned for each bin on screen."
        )]
        [SerializeField]
        private RectTransform _crateFront;

        [Tooltip(
            "Which bins are on screen, e.g. \"Bins 3–4 of 4\". Each bin's own number is written on its front."
        )]
        [SerializeField]
        private TMP_Text _binLabel;

        [SerializeField]
        private Button _prevBin;

        [SerializeField]
        private Button _nextBin;

        [Tooltip("Holds the large copy of the highlighted card.")]
        [SerializeField]
        private RectTransform _previewSlot;

        [SerializeField]
        private TMP_Text _price;

        [SerializeField]
        private Button _buy;

        [SerializeField]
        private TMP_Text _buyLabel;

        [SerializeField]
        private Button _back;

        [Tooltip("Price tag font and colour are copied from this text.")]
        [SerializeField]
        private TMP_Text _tagStyle;

        [Tooltip(
            "Widest horizontal distance between neighbouring cards, in canvas units; a full bin packs them closer."
        )]
        [SerializeField]
        private float _spacing = 150f;

        [Tooltip("How much of a resting card shows above the bin's front, in canvas units.")]
        [SerializeField]
        private float _sliver = 70f;

        [Tooltip("How far a highlighted card rises out of the bin, in canvas units.")]
        [SerializeField]
        private float _lift = 190f;

        [Tooltip("Scale of the cards in the bin.")]
        [SerializeField]
        private float _cardScale = 0.9f;

        [Tooltip("Scale of the preview card.")]
        [SerializeField]
        private float _previewScale = 1.15f;

        [Tooltip("How quickly cards ease toward their resting or lifted height.")]
        [SerializeField]
        private float _ease = 14f;

        [Tooltip("Stick or d-pad deflection (0-1) that counts as one gamepad step.")]
        [Range(0.1f, 1f)]
        [SerializeField]
        private float _stepThreshold = 0.5f;

        [Tooltip(
            "Bins shown side by side. The arrows, up/down and rifling past the last card move through the rest."
        )]
        [Min(1)]
        [SerializeField]
        private int _binsAcross = 2;

        [Tooltip("Gap between neighbouring bins, in canvas units.")]
        [SerializeField]
        private float _binGap = 24f;

        [Tooltip(
            "Rows of bins on a page, like a market table: the first row stands at the back, raised, partly behind the rows in front."
        )]
        [Min(1)]
        [SerializeField]
        private int _rows = 2;

        [Tooltip("How much higher each row behind stands, in canvas units.")]
        [SerializeField]
        private float _rowRise = 150f;

        private readonly List<(CardData card, int slot)> _entries =
            new List<(CardData card, int slot)>();
        private readonly List<CardButton> _cards = new List<CardButton>();
        private readonly List<int> _slots = new List<int>();
        private readonly List<int> _cardBin = new List<int>();
        private readonly List<RectTransform> _fronts = new List<RectTransform>();
        private float _frontHeight = 220f;
        private TMP_Text _tag;
        private CardButton _preview;
        private int _bins = 1;
        private int _page;
        private int _highlight = -1;
        private Vector2Int _lastStep;
        private int _openedFrame = -1;

        private int _funds;
        private Func<CardData, int> _priceOf;
        private Action<int> _onBuy;
        private Action _onBack;

        private InputAction _navigate;
        private InputAction _submit;
        private InputAction _cancel;

        // Cancel is read here, so it always runs Back and the shop returns to its hub.
        public override bool EscapeClosable => false;

        /// <summary>The stall drives its own card focus, so the router never selects inside it.</summary>
        public override GameObject DefaultSelection => null;

        private void Awake()
        {
            _buy.onClick.AddListener(Buy);
            _back.onClick.AddListener(Back);
            _prevBin.onClick.AddListener(() => StepPage(-1));
            _nextBin.onClick.AddListener(() => StepPage(1));
            foreach (var button in new[] { _buy, _back, _prevBin, _nextBin })
                button.navigation = new Navigation { mode = Navigation.Mode.None };
            InputActionAsset actions = InputSystem.actions;
            _navigate = actions?.FindAction("UI/Navigate");
            _submit = actions?.FindAction("UI/Submit");
            _cancel = actions?.FindAction("UI/Cancel");
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Shows (or refills, keeping the bin and card that are up) the stall. <paramref name="crate"/>
        /// is every card left to right across the bins, each with its stock slot or -1 for filler, and
        /// a null card for a sold slot, which leaves a gap so the bins keep their contents.
        /// <paramref name="onBuy"/> receives the bought slot.
        /// </summary>
        public void Open(
            string title,
            int funds,
            IReadOnlyList<(CardData card, int slot)> crate,
            int bins,
            Func<CardData, int> priceOf,
            Action<int> onBuy,
            Action onBack
        )
        {
            if (!IsOnStack)
            {
                PushAsPopup();
                _page = 0;
                _highlight = 0;
                // The press that opened the stall must not also buy or go back.
                _openedFrame = Time.frameCount;
                EventSystem.current?.SetSelectedGameObject(null);
            }
            _title.text = title;
            _wallet.text = $"Wallet {NumberText.Pesos(funds)}";
            _funds = funds;
            _priceOf = priceOf;
            _onBuy = onBuy;
            _onBack = onBack;
            _entries.Clear();
            _entries.AddRange(crate);
            _bins = Mathf.Max(1, bins);
            ShowPage(_page, _highlight);
        }

        public void Close()
        {
            if (IsOnStack)
                CloseAsPopup();
        }

        public override void OnPopped()
        {
            Clear();
            _highlight = -1;
        }

        private int BinSize => Mathf.Max(1, Mathf.CeilToInt(_entries.Count / (float)_bins));
        private int Across => Mathf.Clamp(_binsAcross, 1, _bins);
        private int PerPage =>
            Across * Mathf.Clamp(_rows, 1, Mathf.CeilToInt(_bins / (float)Across));
        private int Pages => Mathf.CeilToInt(_bins / (float)PerPage);
        private int FirstBin => _page * PerPage;
        private int LastBin => Mathf.Min(_bins, FirstBin + PerPage);
        private int RowsShown => Mathf.CeilToInt((LastBin - FirstBin) / (float)Across);

        private int RowOf(int bin) => (bin - FirstBin) / Across;

        // The back row (row 0) stands highest; the last row sits on the crate's floor.
        private float BaseOf(int bin) => (RowsShown - 1 - RowOf(bin)) * _rowRise;

        /// <summary>Shows the page of bins holding <paramref name="page"/>, side by side.</summary>
        private void ShowPage(int page, int highlight)
        {
            _page = Mathf.Clamp(page, 0, Pages - 1);
            Clear();
            int lastBin = LastBin;
            for (int bin = FirstBin; bin < lastBin; bin++)
            {
                int end = Mathf.Min(_entries.Count, (bin + 1) * BinSize);
                for (int i = bin * BinSize; i < end; i++)
                    if (_entries[i].card != null)
                        Add(_entries[i].card, _entries[i].slot, bin);
            }

            // Each front stands tall enough to hide a resting card below its sliver.
            if (_cards.Count > 0)
                _frontHeight =
                    ((RectTransform)_cards[0].transform).rect.height * _cardScale - _sliver + 8f;
            LayOutFronts(lastBin - FirstBin);

            _binLabel.text =
                PerPage == 1 ? $"Bin {FirstBin + 1} / {_bins}"
                : lastBin - FirstBin == 1 ? $"Bin {FirstBin + 1} of {_bins}"
                : $"Bins {FirstBin + 1}–{lastBin} of {_bins}";
            _prevBin.interactable = _page > 0;
            _nextBin.interactable = _page < Pages - 1;
            Highlight(_cards.Count == 0 ? -1 : Mathf.Clamp(highlight, 0, _cards.Count - 1));
            SnapToTargets();
        }

        // One front per bin on the page, each over its own column and row of the crate, labelled on its face.
        private void LayOutFronts(int shown)
        {
            if (_fronts.Count == 0)
                _fronts.Add(_crateFront);
            while (_fronts.Count < shown)
                _fronts.Add((RectTransform)Instantiate(_crateFront.gameObject, _crate).transform);

            for (int col = 0; col < _fronts.Count; col++)
            {
                var front = _fronts[col];
                front.gameObject.SetActive(col < shown);
                if (col >= shown)
                    continue;
                int bin = FirstBin + col;
                int column = col % Across;
                front.anchorMin = new Vector2(column / (float)Across, 0f);
                front.anchorMax = new Vector2((column + 1) / (float)Across, 0f);
                front.pivot = new Vector2(0.5f, 0f);
                front.offsetMin = new Vector2(_binGap * 0.5f, BaseOf(bin));
                front.offsetMax = new Vector2(-_binGap * 0.5f, BaseOf(bin) + _frontHeight);

                var label = FrontLabel(front);
                label.text = _cardBin.Contains(bin) ? $"Bin {bin + 1}" : $"Bin {bin + 1} · empty";
            }
        }

        private TMP_Text FrontLabel(RectTransform front)
        {
            var label = front.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
                return label;
            var go = new GameObject("Bin Label", typeof(RectTransform));
            go.transform.SetParent(front, false);
            label = go.AddComponent<TextMeshProUGUI>();
            label.font = _binLabel.font;
            label.color = _binLabel.color;
            label.fontSize = _binLabel.fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            var rect = (RectTransform)go.transform;
            // The upper half, which a back row keeps clear of the slivers in front of it.
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return label;
        }

        private void StepPage(int dir)
        {
            if (_page + dir >= 0 && _page + dir < Pages)
                ShowPage(_page + dir, 0);
        }

        /// <summary>To the first card of the bin <paramref name="delta"/> bins on, turning the page when it's off screen.</summary>
        private void StepBin(int delta)
        {
            int bin = (_highlight >= 0 ? _cardBin[_highlight] : FirstBin) + delta;
            if (bin < 0 || bin >= _bins)
                return;
            if (bin / PerPage != _page)
                ShowPage(bin / PerPage, 0);
            int first = _cardBin.IndexOf(bin);
            if (first >= 0)
                Highlight(first);
        }

        /// <summary>One card along the page; past either end, onto the neighbouring page.</summary>
        private void StepCard(int dir)
        {
            int next = _highlight + dir;
            if (next >= 0 && next < _cards.Count)
                Highlight(next);
            else if (_page + dir >= 0 && _page + dir < Pages)
                ShowPage(_page + dir, dir > 0 ? 0 : int.MaxValue);
        }

        private void Add(CardData card, int slot, int bin)
        {
            CardButton button = BattlePoolManager.Instance?.RentCard(card.CardType, _crate);
            if (button == null)
                return;
            // Pivot before Initialize: Initialize centres the card's visual on the pivot.
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            button.Initialize(card, int.MaxValue, BaseCost(card));
            button.SetPickerMode(true);
            rect.localScale = Vector3.one * _cardScale;
            _cards.Add(button);
            _slots.Add(slot);
            _cardBin.Add(bin);
        }

        private static int BaseCost(CardData card) =>
            card.Costs != null && card.Costs.Count > 0 ? card.Costs[0].BaseAmount : 0;

        // ponytail: the tag is a plain text over the lifted card; a clipped paper tag sprite comes with the art pass.
        private TMP_Text Tag
        {
            get
            {
                if (_tag != null)
                    return _tag;
                var go = new GameObject("Price Tag", typeof(RectTransform));
                go.transform.SetParent(_crate, false);
                _tag = go.AddComponent<TextMeshProUGUI>();
                _tag.font = _tagStyle.font;
                _tag.color = _tagStyle.color;
                _tag.fontSize = _tagStyle.fontSize;
                _tag.alignment = TextAlignmentOptions.Center;
                _tag.textWrappingMode = TextWrappingModes.NoWrap;
                _tag.raycastTarget = false;
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 0f);
                rect.sizeDelta = new Vector2(120f, 40f);
                return _tag;
            }
        }

        private void Clear()
        {
            foreach (var card in _cards)
                if (card != null)
                    BattlePoolManager.Instance?.ReturnCard(card);
            if (_preview != null)
                BattlePoolManager.Instance?.ReturnCard(_preview);
            _preview = null;
            _cards.Clear();
            _slots.Clear();
            _cardBin.Clear();
            Tag.gameObject.SetActive(false);
        }

        private void Highlight(int index)
        {
            _highlight = index;
            if (_preview != null)
                BattlePoolManager.Instance?.ReturnCard(_preview);
            _preview = null;

            CardData card = index >= 0 ? _cards[index].CardData : null;
            if (card != null)
            {
                _preview = BattlePoolManager.Instance?.RentCard(card.CardType, _previewSlot);
                if (_preview != null)
                {
                    var rect = (RectTransform)_preview.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                    _preview.Initialize(card, int.MaxValue, BaseCost(card));
                    _preview.SetPickerMode(true);
                    rect.anchoredPosition = Vector2.zero;
                    rect.localScale = Vector3.one * _previewScale;
                }
            }

            bool forSale = card != null && _slots[index] >= 0;
            int price = forSale ? _priceOf(card) : 0;
            _price.text =
                forSale ? NumberText.Pesos(price)
                : card != null ? "Not for sale"
                : "";
            // Only the card that's up shows a price, so the stock is found by rifling.
            Tag.text = NumberText.Pesos(price);
            Tag.gameObject.SetActive(forSale);
            Restack();
            bool affordable = forSale && _funds >= price;
            _buy.interactable = affordable;
            _buyLabel.text =
                !forSale ? "Not for sale"
                : affordable ? "Buy card"
                : $"Need {NumberText.Pesos(price)}";
        }

        private void Buy()
        {
            if (_highlight < 0 || !_buy.interactable)
                return;
            _onBuy?.Invoke(_slots[_highlight]);
        }

        private void Back()
        {
            var back = _onBack;
            Close();
            back?.Invoke();
        }

        private void Update()
        {
            // A clicked button stays selected in the EventSystem, which would submit it again on the
            // next Submit press; this view reads its own input instead.
            var selected =
                EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected.transform.IsChildOf(transform))
                EventSystem.current.SetSelectedGameObject(null);

            HoverFromPointer();
            if (Time.frameCount != _openedFrame)
                ReadInput();
            EaseToTargets(Time.unscaledDeltaTime);
        }

        // The cards are hit-tested here rather than through their own raycasts: the lifted card keeps
        // the pointer while over it, otherwise the rightmost card under the pointer wins, as it draws on top.
        private void HoverFromPointer()
        {
            if (
                _cards.Count == 0
                || Mouse.current == null
                || Mouse.current.delta.ReadValue().sqrMagnitude < 0.01f
            )
                return;
            Vector2 screen = Mouse.current.position.ReadValue();
            Camera cam = null;
            var canvas = _crate.GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = canvas.worldCamera;
            if (_highlight >= 0 && Contains(_highlight, screen, cam))
                return;
            for (int i = _cards.Count - 1; i >= 0; i--)
                if (Contains(i, screen, cam))
                {
                    Highlight(i);
                    return;
                }
        }

        private bool Contains(int i, Vector2 screen, Camera cam) =>
            RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)_cards[i].transform,
                screen,
                cam
            );

        private void ReadInput()
        {
            if (_navigate != null)
            {
                Vector2 stick = _navigate.ReadValue<Vector2>();
                var dir = new Vector2Int(Dir(stick.x), Dir(stick.y));
                // ponytail: one step per press, no hold-to-repeat, same as the card picker.
                if (dir.x != 0 && dir.x != _lastStep.x)
                    StepCard(dir.x);
                else if (dir.y != 0 && dir.y != _lastStep.y)
                    StepBin(-dir.y * Across); // up to the row behind, down to the row in front
                _lastStep = dir;
            }
            if (_submit != null && _submit.WasPressedThisFrame())
                Buy();
            else if (_cancel != null && _cancel.WasPressedThisFrame())
                Back();
        }

        private int Dir(float axis) =>
            axis > _stepThreshold ? 1
            : axis < -_stepThreshold ? -1
            : 0;

        private Vector2 Target(int i)
        {
            // Each bin has a column of the crate; spacing tightens to fit a full bin inside it.
            int bin = _cardBin[i];
            int col = (bin - FirstBin) % Across;
            int first = _cardBin.IndexOf(bin);
            int count = _cardBin.LastIndexOf(bin) - first + 1;
            float colWidth = _crate.rect.width / Across;
            float room =
                colWidth - _binGap - ((RectTransform)_cards[0].transform).rect.width * _cardScale;
            float spacing = count > 1 ? Mathf.Min(_spacing, room / (count - 1)) : 0f;
            float x = colWidth * (col + 0.5f) + (i - first - (count - 1) * 0.5f) * spacing;
            // The card's top edge stands a sliver above the front; its pivot is its centre.
            float y =
                BaseOf(bin) + _frontHeight + _sliver - HalfHeight + (i == _highlight ? _lift : 0f);
            return new Vector2(x, y);
        }

        private float HalfHeight =>
            ((RectTransform)_cards[0].transform).rect.height * _cardScale * 0.5f;

        private void SnapToTargets() => EaseToTargets(float.PositiveInfinity);

        private void EaseToTargets(float dt)
        {
            float t = float.IsPositiveInfinity(dt) ? 1f : 1f - Mathf.Exp(-_ease * dt);
            for (int i = 0; i < _cards.Count; i++)
            {
                var rect = (RectTransform)_cards[i].transform;
                rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, Target(i), t);
                if (i == _highlight)
                    ((RectTransform)Tag.transform).anchoredPosition =
                        rect.anchoredPosition + new Vector2(0f, HalfHeight + 20f);
            }
        }

        // Row by row from the back: a row's resting cards left to right, each over its left
        // neighbour, then that row's fronts over their bodies; the pulled-out card and its tag over everything.
        private void Restack()
        {
            int order = 0;
            for (int row = 0; row < RowsShown; row++)
            {
                for (int i = 0; i < _cards.Count; i++)
                    if (RowOf(_cardBin[i]) == row)
                        _cards[i].transform.SetSiblingIndex(order++);
                for (int col = 0; col < _fronts.Count; col++)
                    if (col / Across == row)
                        _fronts[col].SetSiblingIndex(order++);
            }
            if (_highlight >= 0)
                _cards[_highlight].transform.SetAsLastSibling();
            Tag.transform.SetAsLastSibling();
        }
    }
}
