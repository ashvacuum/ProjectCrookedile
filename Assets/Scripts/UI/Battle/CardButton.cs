using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// 2D UI card component. Displays a card in the player's hand using Canvas/UI elements.
    /// Handles artwork, frames, cost display, hover state, and click-to-play.
    /// Replaces the old Card3DView + CardButton split. This is now the single card view component.
    /// </summary>
    [Debuggable("Card", LogLevel.Info)]
    public class CardButton
        : MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler,
            IPointerClickHandler,
            IBeginDragHandler,
            IDragHandler,
            IEndDragHandler
    {
        #region UI Structure References
        [Header("Card Art")]
        [Tooltip("Shows the card's artwork sprite from CardData")]
        [SerializeField]
        private Image artworkImage;

        [Tooltip("Border frame image — set by card type (Diplomacy/Hostility/Manipulate)")]
        [SerializeField]
        private Image typeFrameImage;

        [Tooltip("Rarity overlay image — set by card rarity (Basic/Enhanced/Rare)")]
        [SerializeField]
        private Image rarityOverlayImage;

        [Header("Card Text")]
        [SerializeField]
        private TMP_Text cardNameText;

        [SerializeField]
        private TMP_Text cardCostText;

        [Tooltip(
            "Optional: root of the cost badge (background image + number). Hidden entirely on cards "
                + "with no cost item. Falls back to hiding just the cost text when left unassigned."
        )]
        [SerializeField]
        private GameObject _costBadge;

        [Tooltip(
            "Optional: the card's keyword badge (Glamour cost, Allowance left, Owed). Left empty, "
                + "a copy of the cost badge is made below it at runtime."
        )]
        [SerializeField]
        private TMP_Text _keywordBadgeText;

        [SerializeField]
        private TMP_Text cardDescriptionText;

        [Tooltip("Bottom line: who the card aims at (\"1 Target\", \"Adjacent\", \"All\"...).")]
        [SerializeField]
        [UnityEngine.Serialization.FormerlySerializedAs("flavorText")]
        private TMP_Text targetText;

        #endregion

        #region Visual Settings
        [Header("Visual Settings")]
        [Tooltip("Optional: reference to CardVisualSettings for frame/rarity sprites")]
        [SerializeField]
        private CardVisualSettings visualSettings;

        [Tooltip(
            "Default color for the cost text when no discount is active. "
                + "Should match the prefab's TMP default color."
        )]
        [SerializeField]
        private Color _defaultCostColor = Color.white;

        #endregion

        #region Hover / Scale
        [Header("Hover Behaviour")]
        [Tooltip("How much to scale up on hover (1.1 = 10% bigger)")]
        [SerializeField]
        private float hoverScale = 1.12f;

        [Tooltip("Duration in seconds for hover scale/lift/rotation tweens.")]
        [SerializeField]
        private float hoverTweenDuration = 0.15f;

        [Tooltip(
            "Gap in pixels between the card's bottom edge and the screen bottom when hovered. "
                + "All cards share this height regardless of their arc position."
        )]
        [SerializeField]
        private float hoverEdgePadding = 6f;

        #endregion

        #region Drag to Play
        [Header("Drag to Play")]
        [Tooltip(
            "How many pixels upward the card must travel to trigger a play when not dropped on an enemy."
        )]
        [SerializeField]
        private float dragUpThreshold = 100f;

        #endregion


        #region Selection (CardChoicePanel)
        [Header("Selection")]
        [Tooltip(
            "Overlay Image shown when this card is selected in a CardChoicePanel. Assign a colored border child."
        )]
        [SerializeField]
        private Image _selectionOutline;

        #endregion

        #region Condition Highlight
        [Header("Condition Highlight")]
        [Tooltip("Rim colour drawn around the card frame while a condition on the card is met.")]
        [SerializeField]
        private Color _conditionHighlightColor = new Color(1f, 0.85f, 0.3f, 1f);

        [Tooltip("Rim thickness in pixels (x right, y down).")]
        [SerializeField]
        private Vector2 _conditionHighlightDistance = new Vector2(6f, -6f);

        [Tooltip("Lowest rim alpha while breathing, as a fraction of the colour's alpha (0-1).")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _conditionBreathMinAlpha = 0.25f;

        [Tooltip("Seconds for one fade (dim to bright); a full breath is twice this.")]
        [SerializeField]
        private float _conditionBreathDuration = 0.8f;

        // ponytail: a UI Outline on the frame stands in for a glow; swap for a glow-texture Image
        // once art exists.
        private Outline _conditionHighlight;
        private Tween _conditionBreath;

        #endregion

        #region Card Back
        [Header("Card Back")]
        [Tooltip(
            "Overlay covering the card face, shown while a drawn card is still face-down in "
                + "flight. Its sprite is swapped to the player's origin back at draw time."
        )]
        [SerializeField]
        private Image _cardBack;

        #endregion

        #region Editor Preview
        [Header("Editor Preview")]
        [Tooltip(
            "Assign a card to showcase it on this prefab in the editor, without entering Play mode."
        )]
        [SerializeField]
        private CardData previewCard;

        private void OnValidate()
        {
            if (Application.isPlaying || previewCard == null)
                return;
            cardData = previewCard;
            _effectiveCost = previewCard.Costs is { Count: > 0 }
                ? previewCard.Costs[0].CurrentAmount
                : 0;
            isPlayable = true;
            UpdateDisplay();
        }

        #endregion

        #region Runtime State
        private CardData cardData;
        private int handIndex;

        // Picker preview: builds what this card turns into, shown while focused (an upgrade pick).
        private Func<CardData> _makeFocusPreview;
        private CardData _focusPreview;

        /// <summary>Read-only access to the card data — used by HandPanel.ExtractCard to match buttons.</summary>
        public CardData CardData => cardData;

        private Action onClickCallback;

        private bool isHovered;
        private bool isPlayable;

        // Cached cost values from Initialize so CanAfford and RefreshVisuals use the same numbers
        // as the AP-spend validation in BattleManager (status effect modifiers applied).
        private int _effectiveCost;
        private bool _forceUnplayable; // true when Silenced blocks a Rhetoric card, etc.
        private bool _isCostDiscounted; // true when a battle effect has reduced/zeroed the cost

        private Vector3 baseScale;
        private Vector3 basePosition;
        private Quaternion baseRotation;

        private int baseSiblingIndex;

        // Hover and the hand's hover spread move only this child, which holds every graphic. The
        // root keeps its hand slot and carries the hit area, so lifting or spreading never changes
        // which card the pointer is over. Built from the prefab's children in Awake.
        // ponytail: split at runtime so neither card prefab needs editing; bake it into the
        // prefabs if another tool needs to see the split in the editor.
        private RectTransform _visual;

        // Covers the lifted visual while hovered, so hover holds while the pointer is over the
        // raised card, not just its slot.
        private Image _hoverHitArea;

        // True once SetBasePosition() has been called explicitly. Hover spread waits for it, so a
        // card the layout has not placed yet is never pushed relative to a stale slot.
        private bool _basePositionSet;

        // Picker mode: card is a plain selectable button (reward / choose-a-card grids), not a
        // hand card. Suppresses hover-lift-to-canvas-bottom and drag-to-play; a plain click
        // fires onClickCallback instead. Set by RewardScreen / CardChoicePanel after Initialize.
        private bool _pickerMode;

        // Drag / targeting state
        private bool _isDragging;
        private bool _isTargeting;
        private Vector2 _dragStartScreenPos;

        /// <summary>The card currently being dragged, or null.</summary>
        public static CardButton DraggedCard { get; private set; }

        /// <summary>The card currently armed for click-to-target play (clicked in hand), or null.</summary>
        public static CardButton ArmedCard { get; private set; }

        /// <summary>True while a card drag has crossed the upward threshold and targeting mode is active.</summary>
        public static bool IsTargeting { get; private set; }

        /// <summary>
        /// The RectTransform of the most recently played card. Set just before the play callback
        /// fires so <c>BattleManager</c> can use it as the VFX spawn origin without the event
        /// needing to carry UI references.
        /// </summary>
        public static RectTransform LastPlayedRect { get; private set; }

        /// <summary>Whether this card can currently be played (enough AP).</summary>
        public bool IsPlayable => isPlayable;

        /// <summary>
        /// Set by <see cref="Initialize"/>. <see cref="BattlePoolManager"/> reads this in
        /// <c>ReturnCard</c> to route the button back to the correct pool without callers
        /// needing to track which pool a button was rented from.
        /// </summary>
        public CardType PooledCardType { get; private set; }

        #endregion

        // Cached parent lookups — hover enter/exit is the hottest input path, so avoid
        // walking the hierarchy on every pointer event. Invalidated on re-parenting
        // (pool rent/return moves cards between containers).
        private Canvas _parentCanvasCache;
        private CardHandLayout _handLayoutCache;

        private Canvas ParentCanvas
        {
            get
            {
                if (_parentCanvasCache == null)
                    _parentCanvasCache = GetComponentInParent<Canvas>();
                return _parentCanvasCache;
            }
        }

        private CardHandLayout HandLayout
        {
            get
            {
                if (_handLayoutCache == null)
                    _handLayoutCache = GetComponentInParent<CardHandLayout>();
                return _handLayoutCache;
            }
        }

        #region Unity Lifecycle
        private void Awake()
        {
            BuildVisualSplit();
            baseScale = Vector3.one;
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;
        }

        private void OnTransformParentChanged()
        {
            _parentCanvasCache = null;
            _handLayoutCache = null;
        }

        private void OnDisable()
        {
            // A pooled card must be inert: no hover or spread tween left driving its visual.
            if (_visual != null)
                _visual.DOKill();

            // Returning to the pool / leaving play must not strand an armed-targeting session.
            // Clear statics directly — no tweens on a deactivating object.
            if (ArmedCard != this)
                return;

            ArmedCard = null;
            _isTargeting = false;
            IsTargeting = false;
            CardTargetingArrow.Instance?.Hide();
            EnemySlotUI.ClearTargetedSlot();
        }

        #endregion

        #region Public API
        /// <summary>
        /// Initialize the card with data, current AP, pre-computed effective cost, optional flags
        /// (force-unplayable e.g. Silenced; cost-discounted e.g. MakeCardFree), and a click callback.
        /// </summary>
        public void Initialize(
            CardData card,
            int index,
            int currentActionPoints,
            int effectiveCost,
            bool forceUnplayable = false,
            bool isCostDiscounted = false,
            Action onClick = null
        )
        {
            PooledCardType = card.CardType;
            SetFocusPreview(null); // a pooled button must not keep the last pick's preview
            cardData = card;
            _descriptionNow = null; // only a card in hand shows amounts as they stand
            handIndex = index;
            onClickCallback = onClick;
            _effectiveCost = effectiveCost;
            _forceUnplayable = forceUnplayable;
            _isCostDiscounted = isCostDiscounted;
            isPlayable = !forceUnplayable && CanAfford(currentActionPoints);

            transform.DOKill();
            SetVisualPose(Vector3.zero, Quaternion.identity, Vector3.one, animated: false);
            baseScale = Vector3.one;
            basePosition = transform.localPosition;
            baseRotation = transform.localRotation;
            _basePositionSet = false;
            _pickerMode = false; // default to hand behavior; pickers re-enable after Initialize
            isHovered = false; // a pooled button may come back from a play made while focused
            SetFaceDown(false);
            SetConditionHighlight(false); // pooled buttons must not carry the last card's rim

            UpdateDisplay();
        }

        /// <summary>
        /// Refreshes a card that stays on screen through a hand change: its hand index, cost,
        /// playability and click callback. Leaves its transform, hover and highlight alone, so it
        /// carries on from where it is.
        /// </summary>
        public void Rebind(
            int index,
            int currentActionPoints,
            int effectiveCost,
            bool forceUnplayable,
            bool isCostDiscounted,
            Action onClick
        )
        {
            handIndex = index;
            onClickCallback = onClick;
            _effectiveCost = effectiveCost;
            _forceUnplayable = forceUnplayable;
            _isCostDiscounted = isCostDiscounted;
            isPlayable = !forceUnplayable && CanAfford(currentActionPoints);
            UpdateDisplay();
        }

        private string _descriptionNow;

        /// <summary>
        /// Shows <paramref name="marked"/>, the card's text with amounts as they stand in this battle, until the next
        /// <see cref="Initialize"/>. The hover tooltip then spells out the formula.
        /// </summary>
        public void SetDescriptionNow(string marked)
        {
            _descriptionNow = marked;
            if (cardDescriptionText != null)
                cardDescriptionText.text = Crookedile.Gameplay.Battle.KeywordGlossary.Linkify(marked);
        }

        /// <summary>Rims the card frame while a condition on the card is met.</summary>
        public void SetConditionHighlight(bool on)
        {
            if (typeFrameImage == null)
                return;
            if (_conditionHighlight == null)
            {
                if (!on)
                    return;
                _conditionHighlight = typeFrameImage.gameObject.AddComponent<Outline>();
            }
            if (on == _conditionHighlight.enabled && (!on || _conditionBreath.IsActive()))
                return; // already in this state; don't restart the breath every recheck

            _conditionBreath?.Kill();
            _conditionHighlight.effectDistance = _conditionHighlightDistance;
            _conditionHighlight.effectColor = _conditionHighlightColor;
            _conditionHighlight.enabled = on;
            if (!on)
                return;

            // Breathe: fade the rim's alpha down and back up forever.
            Color dim = _conditionHighlightColor;
            dim.a *= _conditionBreathMinAlpha;
            var rim = _conditionHighlight;
            _conditionBreath = DOTween
                .To(() => rim.effectColor, c => rim.effectColor = c, dim, _conditionBreathDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetLink(gameObject);
        }

        /// <summary>Shows the card back over the face (true) or reveals the face (false).</summary>
        public void SetFaceDown(bool faceDown)
        {
            if (_cardBack != null)
                _cardBack.gameObject.SetActive(faceDown);
        }

        /// <summary>Uses <paramref name="origin"/>'s card back from <see cref="CardVisualSettings"/>.</summary>
        public void SetCardBackForOrigin(OriginType origin)
        {
            if (_cardBack == null || visualSettings == null)
                return;
            Sprite back = visualSettings.GetCardBackForOrigin(origin);
            if (back != null)
                _cardBack.sprite = back;
        }

        /// <summary>
        /// Switches this button to picker mode (reward / choose-a-card grids): hover just pops
        /// the scale, drag-to-play is disabled, and a plain click fires the onClick callback.
        /// Call AFTER <see cref="Initialize"/> (which resets it to hand behavior).
        /// </summary>
        public void SetPickerMode(bool on) => _pickerMode = on;

        /// <summary>
        /// Refreshes all visuals — call when AP changes mid-turn so affordability updates.
        /// Uses cached _effectiveCost and _forceUnplayable from Initialize.
        /// </summary>
        public void RefreshVisuals(int currentActionPoints)
        {
            if (cardData == null)
                return;
            isPlayable = !_forceUnplayable && CanAfford(currentActionPoints);
            UpdateDisplay();
        }

        /// <summary>
        /// While focused in a picker, render what <paramref name="makePreview"/> returns (built on
        /// first focus) instead of the card; the card itself stays the one picked. Null turns it off.
        /// </summary>
        public void SetFocusPreview(Func<CardData> makePreview)
        {
            _makeFocusPreview = makePreview;
            if (_focusPreview != null)
                Destroy(_focusPreview);
            _focusPreview = null;
        }

        // Renders the preview (or the card) without changing which card this button stands for.
        private void ShowFocusPreview(bool show)
        {
            if (_makeFocusPreview == null || cardData == null)
                return;
            if (show && _focusPreview == null)
                _focusPreview = _makeFocusPreview();
            if (show && _focusPreview == null)
                return; // nothing to preview (no upgrade)
            var real = cardData;
            cardData = show ? _focusPreview : real;
            UpdateDisplay();
            cardData = real;
        }

        /// <summary>
        /// Shows or hides the selection outline overlay.
        /// Called by CardChoicePanel to indicate whether this card is currently selected.
        /// </summary>
        public void SetSelected(bool selected)
        {
            if (_selectionOutline != null)
                _selectionOutline.enabled = selected;
        }

        /// <summary>
        /// Shows this card at a hover-spread spot (<paramref name="localPos"/>, <paramref name="angleDeg"/>,
        /// in the hand container's space) by easing its visual there. The card's slot and hit area
        /// stay put, so the spread never moves cards out from under the pointer. The hovered card
        /// keeps its hover pose. Called by <see cref="CardHandLayout.SetHoverSpread"/>.
        /// </summary>
        public void SetLayoutTarget(Vector3 localPos, float angleDeg)
        {
            if (HoldsHighlightPose || !_basePositionSet)
                return;
            Quaternion toSlot = Quaternion.Inverse(baseRotation);
            SetVisualPose(
                toSlot * (localPos - basePosition),
                toSlot * Quaternion.Euler(0f, 0f, -angleDeg),
                Vector3.one,
                animated: true
            );
        }

        /// <summary>Drops any hover-spread offset: the visual eases back onto the slot. Leaves a hovered card alone.</summary>
        public void ClearSpread()
        {
            if (!HoldsHighlightPose)
                SetVisualPose(Vector3.zero, Quaternion.identity, Vector3.one, animated: true);
        }

        /// <summary>Where the targeting line starts: the lifted visual when there is one, else the card.</summary>
        private RectTransform AimOrigin => _visual as RectTransform ?? (RectTransform)transform;

        /// <summary>Hovered or aiming: the hand's spread and reflow leave this card's lifted pose alone.</summary>
        private bool HoldsHighlightPose => isHovered || _isTargeting;

        /// <summary>
        /// Updates the card's resting position after arc layout is applied.
        /// Called by CardHandLayout after it positions each card so hover-lift
        /// knows where to return the card when the mouse leaves.
        /// </summary>
        public void SetBasePosition(Vector3 position)
        {
            _basePositionSet = true;
            basePosition = position;
            // Capture the arc-tilt rotation that CardHandLayout wrote to localRotation.
            baseRotation = transform.localRotation;
            // Card is already at this position (placed by ApplyToCard). A hovered card re-aims its
            // lift from the new slot so it stays upright at the hover height.
            if (HoldsHighlightPose && !_pickerMode)
                ShowHoverPose();
        }

        /// <summary>
        /// Records the canonical sibling index assigned by CardHandLayout.
        /// Called immediately after SetSiblingIndex so OnPointerExit can restore it.
        /// </summary>
        public void SetBaseSiblingIndex(int index)
        {
            baseSiblingIndex = index;
        }

        #endregion

        #region Focus (pointer hover and gamepad share these)
        public void OnPointerEnter(PointerEventData eventData) => Focus();

        public void OnPointerExit(PointerEventData eventData) => Unfocus();

        /// <summary>
        /// Hover pose: lift, scale up, spread the hand, show keyword tooltips. Never while another
        /// card is dragged: the dragged card stops blocking raycasts, so the pointer reaches the hand under it.
        /// </summary>
        public void Focus()
        {
            if (isHovered || _isDragging || (DraggedCard != null && DraggedCard != this))
                return;
            isHovered = true;
            ShowKeywordTooltips();

            if (_pickerMode)
            {
                // Plain selectable: pop the scale only — no lift to the canvas bottom, no spread.
                TweenTo(baseScale * hoverScale);
                DrawAboveGrid(true);
                ShowFocusPreview(true);
                return;
            }

            ShowHoverPose();

            // Bring this card in front of all its neighbours while hovered.
            transform.SetAsLastSibling();

            HandLayout?.SetHoverSpread(true, this);
        }

        /// <summary>
        /// A picker's grid lays its cards out by sibling order, so the focused card draws over its neighbours
        /// through a sorting override on its own Canvas instead of moving last, which would reflow the grid.
        /// The Canvas (and the raycaster it needs to stay clickable) stays on the pooled card, inert when off.
        /// </summary>
        private void DrawAboveGrid(bool on)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                if (!on)
                    return;
                canvas = gameObject.AddComponent<Canvas>();
                gameObject.AddComponent<GraphicRaycaster>();
            }
            canvas.overrideSorting = on;
            if (on)
                canvas.sortingOrder =
                    (canvas.rootCanvas != null ? canvas.rootCanvas.sortingOrder : 0) + 1;
        }

        /// <summary>
        /// Keyword tooltips: one box per distinct keyword link in the description, stacked
        /// beside the card, in the order the keywords appear.
        /// </summary>
        private void ShowKeywordTooltips()
        {
            if (cardDescriptionText == null || BattleTooltipUI.Instance == null)
                return;

            var textInfo = cardDescriptionText.textInfo;
            var seen = new HashSet<string>();
            var entries = new List<(string title, string description)>();
            if (_descriptionNow != null && cardData != null && _descriptionNow != cardData.MarkedDescription)
            {
                // The card shows "Sway 8": say where the 8 comes from, with every keyword of the full text.
                entries.Add((cardData.LocalizedName, cardData.Description));
                foreach (var entry in Crookedile.Gameplay.Battle.KeywordGlossary.Definitions(cardData.MarkedDescription))
                    entries.Add(entry);
                _showingKeywordTooltips = true;
                BattleTooltipUI.Instance.ShowBeside(
                    _visual != null ? _visual : (RectTransform)transform,
                    entries
                );
                return;
            }
            for (int i = 0; i < textInfo.linkCount; i++)
            {
                string linkId = textInfo.linkInfo[i].GetLinkID();
                if (
                    seen.Add(linkId)
                    && Crookedile.Gameplay.Battle.KeywordGlossary.TryGet(
                        linkId,
                        out string title,
                        out string description
                    )
                )
                    entries.Add((title, description));
            }
            if (entries.Count == 0)
                return;

            _showingKeywordTooltips = true;
            // Beside the raised visual, where the card is drawn, not its slot.
            BattleTooltipUI.Instance.ShowBeside(
                _visual != null ? _visual : (RectTransform)transform,
                entries
            );
        }

        private bool _showingKeywordTooltips;

        private void HideKeywordTooltip()
        {
            if (!_showingKeywordTooltips)
                return;
            _showingKeywordTooltips = false;
            BattleTooltipUI.Instance?.Hide();
        }

        /// <summary>Leaves the hover pose and returns the card to its hand slot.</summary>
        public void Unfocus()
        {
            HideKeywordTooltip();
            if (!isHovered)
                return;
            isHovered = false;

            if (_pickerMode)
            {
                TweenTo(baseScale);
                DrawAboveGrid(false);
                ShowFocusPreview(false);
                return;
            }

            ReturnToRest();
            transform.SetSiblingIndex(baseSiblingIndex);

            HandLayout?.SetHoverSpread(false);
        }

        /// <summary>
        /// Returns the local Y position that places this card's bottom edge just above the
        /// canvas bottom boundary by <see cref="hoverEdgePadding"/> pixels.
        /// Uniform across all cards regardless of arc position.
        /// Falls back to <see cref="basePosition"/>.y when no Canvas ancestor is found.
        /// </summary>
        private float ComputeHoverY()
        {
            Canvas canvas = ParentCanvas;
            if (canvas == null)
                return basePosition.y;

            var canvasRect = canvas.GetComponent<RectTransform>();
            var myRect = GetComponent<RectTransform>();

            // Bottom edge of the canvas converted to this card's parent local space
            Vector3 bottomWorld = canvas.transform.TransformPoint(
                new Vector3(0f, canvasRect.rect.yMin, 0f)
            );
            float bottomLocal = transform.parent.InverseTransformPoint(bottomWorld).y;

            // Position card centre so its bottom edge sits hoverEdgePadding above the canvas edge.
            // Multiply by baseScale.y * hoverScale because the card is scaled up on hover —
            // rect.height alone is the unscaled size and would place the card too low.
            return bottomLocal
                + myRect.rect.height * 0.5f * baseScale.y * hoverScale
                + hoverEdgePadding;
        }

        /// <summary>
        /// Hybrid hand input that coexists with drag-to-play:
        ///  • Targeted card → a click arms it; the arrow follows the cursor until an enemy slot
        ///    is clicked. Clicking the card again, empty space, or Esc cancels.
        ///  • Non-targeted card → plays by drag only; a click does nothing.
        /// Picker grids keep their plain single-click selection.
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (_pickerMode)
            {
                onClickCallback?.Invoke();
                return;
            }

            if (_isDragging)
                return; // a drag already handled this interaction

            if (!isPlayable)
            {
                PlayUnplayableNudge();
                return;
            }

            if (!RequiresSpecificTarget())
                return; // AOE / self cards play by drag only

            // Click toggles the armed targeting state.
            if (ArmedCard == this)
                Disarm();
            else
                ArmForTargeting(eventData.pressEventCamera);
        }

        /// <summary>
        /// Gamepad confirm: plays an untargeted card at once, arms a targeted one (the caller then
        /// picks an enemy and plays it with <see cref="EnemySlotUI.PlayArmedCard"/>), and fires
        /// the callback in picker grids. Returns false when the card can't be played.
        /// </summary>
        public bool TryPlay()
        {
            if (_pickerMode)
            {
                onClickCallback?.Invoke();
                return true;
            }

            if (!isPlayable)
            {
                PlayUnplayableNudge();
                return false;
            }

            if (RequiresSpecificTarget())
            {
                Canvas canvas = ParentCanvas;
                ArmForTargeting(
                    canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                        ? canvas.worldCamera
                        : null
                );
                return true;
            }

            Unfocus();
            ConfirmPlay();
            return true;
        }

        #endregion

        #region Drag Handlers
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_pickerMode)
                return; // pickers select by click, never drag-to-play

            HideKeywordTooltip();

            // A drag overrides any click-armed targeting.
            DisarmCurrent();

            if (!isPlayable)
            {
                PlayUnplayableNudge(); // visible "nope" so a rejected drag reads as unplayable
                return;
            }

            _isDragging = true;
            _isTargeting = false;
            _dragStartScreenPos = eventData.position;
            DraggedCard = this;
            GameLogger.LogInfo("Card", $"Drag started: {cardData?.CardName}", this);

            // Clear hover state; card stays at its arc position (no re-parenting or cursor-follow).
            isHovered = false;
            TweenTo(baseScale, rotation: Quaternion.identity);
            SetVisualPose(Vector3.zero, Quaternion.identity, Vector3.one, animated: true);

            // Drag bypasses OnPointerExit so we must collapse the spread manually here.
            HandLayout?.SetHoverSpread(false);

            // Disable raycasts so enemy slots above the hand can receive pointer events.
            CanvasGroup cg = GetComponent<CanvasGroup>();
            if (cg != null)
                cg.blocksRaycasts = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;

            float yDelta = eventData.position.y - _dragStartScreenPos.y;

            if (yDelta >= dragUpThreshold && !_isTargeting)
            {
                GameLogger.LogInfo(
                    "Card",
                    $"Targeting mode entered (yDelta={yDelta:F0}, threshold={dragUpThreshold})",
                    this
                );
                EnterTargetingMode(eventData);
            }
            else if (yDelta < dragUpThreshold && _isTargeting)
                ExitTargetingMode();

            if (_isTargeting)
                UpdateTargetingArrow(eventData.position);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_isDragging)
                return;
            _isDragging = false;

            // Snapshot TargetedSlot BEFORE ExitTargetingMode, which calls ClearTargetedSlot
            // and would wipe it before we get a chance to act on it.
            EnemySlotUI targetedSlot = EnemySlotUI.TargetedSlot;
            bool wasTargeting = _isTargeting;

            GameLogger.LogInfo(
                "Card",
                $"OnEndDrag: card={cardData?.CardName}  wasTargeting={wasTargeting}  targetedSlot={targetedSlot?.name ?? "none"}  requiresTarget={RequiresSpecificTarget()}  callback={(onClickCallback != null ? "set" : "null")}",
                this
            );

            if (_isTargeting)
                ExitTargetingMode();

            DraggedCard = null;

            CanvasGroup cg = GetComponent<CanvasGroup>();
            if (cg != null)
                cg.blocksRaycasts = true;

            if (wasTargeting)
            {
                if (targetedSlot != null)
                {
                    GameLogger.LogInfo(
                        "Card",
                        $"Playing '{cardData?.CardName}' on enemy slot: {targetedSlot.name}",
                        this
                    );
                    targetedSlot.PlayCardOnEnemy(this);
                }
                else if (!RequiresSpecificTarget())
                {
                    GameLogger.LogInfo(
                        "Card",
                        $"AOE/self card '{cardData?.CardName}' — playing on current focus",
                        this
                    );
                    ConfirmPlay();
                }
                else
                {
                    GameLogger.LogWarning(
                        "Card",
                        $"Single-target '{cardData?.CardName}' released in empty space — cancelled",
                        this
                    );
                    ReturnToRest();
                }
            }
            else
            {
                GameLogger.LogVerbose(
                    "Card",
                    $"Drag ended below threshold for '{cardData?.CardName}' — cancelled",
                    this
                );
                ReturnToRest();
            }
        }

        #endregion

        #region Targeting API (called by EnemySlotUI)
        /// <summary>
        /// Plays this card on the current focus. Single play entry shared by drag-release (AOE)
        /// and — via <see cref="EnemySlotUI.PlayCardOnEnemy"/> — targeted plays
        /// (the caller sets the focused enemy first when a specific target was chosen).
        /// </summary>
        public void ConfirmPlay()
        {
            LastPlayedRect = GetComponent<RectTransform>();
            GameLogger.LogInfo(
                "Card",
                $"ConfirmPlay: '{cardData?.CardName}' (callback={(onClickCallback != null ? "set" : "null")})",
                this
            );
            onClickCallback?.Invoke();
        }

        #endregion

        #region Targeting Helpers
        private void EnterTargetingMode(PointerEventData eventData)
        {
            _isTargeting = true;
            IsTargeting = true;

            ShowAimPose();

            CardTargetingArrow.Instance?.Show(AimOrigin, eventData.pressEventCamera);
            CardTargetingArrow.Instance?.UpdateEndPoint(eventData.position);
        }

        private void ExitTargetingMode()
        {
            _isTargeting = false;
            IsTargeting = false;

            LeaveAimPose(backToDrag: _isDragging);

            CardTargetingArrow.Instance?.Hide();
            EnemySlotUI.ClearTargetedSlot();
        }

        /// <summary>
        /// While a card aims it holds its highlighted pose: lifted, upright, at hover size, drawn in
        /// front of the hand with its neighbours spread aside, so the card being played stays obvious.
        /// </summary>
        private void ShowAimPose()
        {
            TweenTo(baseScale, basePosition, baseRotation);
            ShowHoverPose();
            transform.SetAsLastSibling();
            HandLayout?.SetHoverSpread(true, this);
        }

        /// <summary>
        /// Ends the aim pose: back to the plain drag pose while still dragging, to the hover pose
        /// while the pointer is still on the card, otherwise back to its slot in the hand.
        /// </summary>
        private void LeaveAimPose(bool backToDrag)
        {
            if (backToDrag)
            {
                TweenTo(baseScale, rotation: Quaternion.identity);
                SetVisualPose(Vector3.zero, Quaternion.identity, Vector3.one, animated: true);
                HandLayout?.SetHoverSpread(false);
                return;
            }
            if (isHovered)
            {
                ShowHoverPose();
                return;
            }
            ReturnToRest();
            transform.SetSiblingIndex(baseSiblingIndex);
            HandLayout?.SetHoverSpread(false);
        }

        /// <summary>
        /// Arrow upkeep shared by drag and click targeting: snap to the hovered enemy slot,
        /// otherwise follow the cursor.
        /// </summary>
        private static void UpdateTargetingArrow(Vector2 screenPos)
        {
            EnemySlotUI snap = EnemySlotUI.TargetedSlot;
            if (snap != null)
                CardTargetingArrow.Instance?.SnapTo(snap.GetComponent<RectTransform>());
            else
                CardTargetingArrow.Instance?.Unsnap();

            CardTargetingArrow.Instance?.UpdateEndPoint(screenPos);
        }

        /// <summary>
        /// Returns true if any effect on this card requires aiming at a specific enemy
        /// (i.e. has TargetType.Opponent). AOE and self-targeting cards return false.
        /// </summary>
        private bool RequiresSpecificTarget()
        {
            if (cardData?.Effects == null)
                return false;
            // An Opinion shift moves the shared meter, so it alone never asks for a target; it
            // lands on the focused enemy (whose statuses still apply).
            foreach (var effect in cardData.Effects)
                if (
                    effect != null
                    && effect.Target == TargetType.Opponent
                    && effect is not Crookedile.Gameplay.Battle.ApplyOpinionEffect
                )
                    return true;
            return false;
        }

        #endregion

        #region Click-to-Target (hybrid input)
        /// <summary>
        /// Per-frame upkeep for the armed card only: the targeting arrow tracks the cursor and
        /// snaps to a hovered enemy slot; Esc or a press on empty space cancels. Every other
        /// card early-outs on the first line, so this stays cheap.
        /// </summary>
        private void Update()
        {
            if (ArmedCard != this)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Disarm();
                return;
            }

            if (Mouse.current == null)
                return;

            UpdateTargetingArrow(Mouse.current.position.ReadValue());

            // A press on empty space (no UI raycast target under the cursor) cancels. Presses on
            // a card or an enemy slot are handled by their own click handlers instead.
            bool pressedEmptySpace =
                Mouse.current.leftButton.wasPressedThisFrame
                && (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            if (pressedEmptySpace)
                Disarm();
        }

        /// <summary>
        /// Arms this card for click-targeting: scales it up, shows the arrow, and flips the
        /// shared <see cref="IsTargeting"/> flag so enemy slots highlight on hover.
        /// </summary>
        private void ArmForTargeting(Camera eventCamera)
        {
            if (ArmedCard != null && ArmedCard != this)
                ArmedCard.Disarm();

            ArmedCard = this;
            _isTargeting = true;
            IsTargeting = true;

            ShowAimPose();

            CardTargetingArrow.Instance?.Show(AimOrigin, eventCamera);
        }

        /// <summary>Cancels this card's armed targeting and restores its resting scale.</summary>
        private void Disarm()
        {
            if (ArmedCard == this)
                ArmedCard = null;

            _isTargeting = false;
            IsTargeting = false;

            LeaveAimPose(backToDrag: false);

            CardTargetingArrow.Instance?.Hide();
            EnemySlotUI.ClearTargetedSlot();
        }

        /// <summary>Static cancel — drops whatever card is currently armed, if any.</summary>
        public static void DisarmCurrent()
        {
            if (ArmedCard != null)
                ArmedCard.Disarm();
        }

        /// <summary>
        /// Kills running tweens and eases to <paramref name="scale"/>, plus position and rotation
        /// when given.
        /// </summary>
        private void TweenTo(Vector3 scale, Vector3? position = null, Quaternion? rotation = null)
        {
            transform.DOKill();
            transform.DOScale(scale, hoverTweenDuration).SetEase(Ease.OutQuad);
            if (position.HasValue)
                transform.DOLocalMove(position.Value, hoverTweenDuration).SetEase(Ease.OutQuad);
            if (rotation.HasValue)
                transform
                    .DOLocalRotateQuaternion(rotation.Value, hoverTweenDuration)
                    .SetEase(Ease.OutQuad);
        }

        /// <summary>Eases back to the resting hand slot, with the visual back on the slot.</summary>
        private void ReturnToRest()
        {
            TweenTo(baseScale, basePosition, baseRotation);
            SetVisualPose(Vector3.zero, Quaternion.identity, Vector3.one, animated: true);
        }

        /// <summary>
        /// Raises the visual to the hover pose: upright, scaled up, at the shared hover height
        /// above this card's slot. The slot and its hit area don't move; the hover hit area covers
        /// the raised card so hover holds over it.
        /// </summary>
        private void ShowHoverPose()
        {
            Quaternion toSlot = Quaternion.Inverse(baseRotation);
            Vector3 lift = new Vector3(0f, ComputeHoverY() - basePosition.y, 0f);
            SetVisualPose(toSlot * lift, toSlot, Vector3.one * hoverScale, animated: true);
            if (_hoverHitArea != null)
                _hoverHitArea.enabled = true;
        }

        /// <summary>
        /// Places the visual relative to the card's root (its slot). Any pose other than the hover
        /// pose turns the hover hit area off, so only the slot catches the pointer.
        /// </summary>
        private void SetVisualPose(
            Vector3 localPosition,
            Quaternion localRotation,
            Vector3 localScale,
            bool animated
        )
        {
            if (_visual == null)
                return;
            if (_hoverHitArea != null)
                _hoverHitArea.enabled = false;

            _visual.DOKill();
            if (!animated)
            {
                _visual.localPosition = localPosition;
                _visual.localRotation = localRotation;
                _visual.localScale = localScale;
                return;
            }

            _visual.DOLocalMove(localPosition, hoverTweenDuration).SetEase(Ease.OutQuad);
            _visual
                .DOLocalRotateQuaternion(localRotation, hoverTweenDuration)
                .SetEase(Ease.OutQuad);
            _visual.DOScale(localScale, hoverTweenDuration).SetEase(Ease.OutQuad);
        }

        /// <summary>
        /// Moves the prefab's children under a new full-size Visual child and gives the root an
        /// invisible hit area. Child graphics stop catching the pointer, so the slot-sized root
        /// decides hover (and the hover hit area on the Visual, while hovered).
        /// </summary>
        private void BuildVisualSplit()
        {
            if (_visual != null)
                return;

            var root = (RectTransform)transform;
            var children = new List<Transform>(root.childCount);
            foreach (Transform child in root)
                children.Add(child);

            _visual = new GameObject("Visual", typeof(RectTransform)).GetComponent<RectTransform>();
            _visual.SetParent(root, false);
            _visual.anchorMin = Vector2.zero;
            _visual.anchorMax = Vector2.one;
            _visual.pivot = root.pivot;
            _visual.offsetMin = Vector2.zero;
            _visual.offsetMax = Vector2.zero;
            foreach (Transform child in children)
                child.SetParent(_visual, false);

            foreach (Graphic graphic in _visual.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;

            if (!TryGetComponent(out Graphic slotHitArea))
                slotHitArea = gameObject.AddComponent<Image>();
            slotHitArea.color = Color.clear;
            slotHitArea.raycastTarget = true;
            slotHitArea.canvasRenderer.cullTransparentMesh = true;

            _hoverHitArea = _visual.gameObject.AddComponent<Image>();
            _hoverHitArea.color = Color.clear;
            _hoverHitArea.raycastTarget = true;
            _hoverHitArea.canvasRenderer.cullTransparentMesh = true;
            _hoverHitArea.enabled = false;
        }

        /// <summary>Visible "nope" punch when an unplayable card is clicked or dragged.</summary>
        private void PlayUnplayableNudge()
        {
            transform.DOKill();
            transform.localRotation = baseRotation;
            transform
                .DOPunchRotation(new Vector3(0f, 0f, 6f), 0.3f, vibrato: 8, elasticity: 1f)
                .SetLink(gameObject);
        }

        #endregion

        #region Internal Display
        private void UpdateDisplay()
        {
            if (cardData == null)
                return;

            UpdateArtwork();
            UpdateFrames();
            UpdateText();
            UpdateAffordability();
        }

        private void UpdateArtwork()
        {
            if (artworkImage == null)
                return;

            Sprite artwork = cardData.GetArtwork();
            artworkImage.sprite = artwork;
            artworkImage.enabled = artwork != null;
        }

        private void UpdateFrames()
        {
            if (visualSettings == null)
                return;

            // Type frame
            if (typeFrameImage != null)
            {
                Sprite frame = visualSettings.GetFrameForType(cardData.CardType);
                typeFrameImage.sprite = frame;
                typeFrameImage.enabled = frame != null;
            }

            // Rarity overlay
            if (rarityOverlayImage != null)
            {
                Sprite rarity = visualSettings.GetFrameForRarity(cardData.Rarity);
                rarityOverlayImage.sprite = rarity;
                rarityOverlayImage.enabled = rarity != null;
            }
        }

        private void UpdateText()
        {
            if (cardNameText != null)
            {
                string suffix = visualSettings != null ? visualSettings.UpgradedNameSuffix : "+";
                cardNameText.text = cardData.GetDisplayName(suffix);

                if (
                    visualSettings != null
                    && cardData.IsUpgraded
                    && visualSettings.UpgradedNameColor.a > 0f
                )
                    cardNameText.color = visualSettings.UpgradedNameColor;
            }

            if (cardCostText != null)
            {
                // Show the cost only for cards that carry an Energy cost. Cards with no
                // cost item at all (empty Costs) have nothing to pay, so the whole cost badge is
                // hidden rather than rendered as a "0"/"Free" label. Playable Scandals/Status that
                // DO have a real cost keep it. Toggling both the badge root and the text covers any
                // prefab layout, and re-shows the cost when a pooled button is reused by a normal card.
                bool hasCost = HasDisplayableCost();
                cardCostText.gameObject.SetActive(hasCost);
                if (_costBadge != null && _costBadge != cardCostText.gameObject)
                    _costBadge.SetActive(hasCost);

                if (hasCost)
                {
                    cardCostText.text = GetCostString();

                    if (
                        _isCostDiscounted
                        && visualSettings != null
                        && visualSettings.DiscountedCostColor.a > 0f
                    )
                        cardCostText.color = visualSettings.DiscountedCostColor;
                    else
                        cardCostText.color = _defaultCostColor;
                }
            }

            UpdateKeywordBadge();

            if (cardDescriptionText != null)
                cardDescriptionText.text = Crookedile.Gameplay.Battle.KeywordGlossary.Linkify(
                    _descriptionNow ?? cardData.MarkedDescription
                );

            if (targetText != null)
                targetText.text = GetTargetLabel();
        }

        /// <summary>
        /// The one shared badge slot: a Glamour cost, the Allowance left on this copy, or the Owed
        /// marker, in that order. Hidden when the card has none.
        /// </summary>
        private void UpdateKeywordBadge()
        {
            string text = KeywordBadgeString(out Color color);
            if (text == null)
            {
                if (_keywordBadgeRoot != null)
                    _keywordBadgeRoot.SetActive(false);
                return;
            }
            EnsureKeywordBadge();
            if (_keywordBadgeText == null)
                return;
            _keywordBadgeRoot.SetActive(true);
            _keywordBadgeText.text = text;
            _keywordBadgeText.color = color;
        }

        private string KeywordBadgeString(out Color color)
        {
            color = Color.white;
            var battle = Crookedile.Gameplay.Battle.BattleManager.Current;
            foreach (var cost in cardData.Costs)
                if (cost.CostType == CostType.Glamour)
                {
                    int glamour =
                        battle?.CardPlay != null
                            ? battle.CardPlay.GetEffectiveGlamourCost(cardData)
                            : cost.BaseAmount;
                    color = new Color(1f, 0.8f, 0.3f);
                    return $"{glamour}G";
                }
            if (cardData.BaseAllowance > 0)
            {
                int left = battle?.PlayerDeck?.GetAllowance(cardData) ?? cardData.BaseAllowance;
                color = left > 0 ? new Color(0.55f, 0.9f, 0.55f) : Color.gray;
                return $"{left}A";
            }
            if (cardData.IsOwed)
            {
                color = new Color(0.75f, 0.6f, 1f);
                return "OWED";
            }
            return null;
        }

        // ponytail: the badge is a runtime copy of the cost badge with text, no icon art; give
        // the prefab a designed badge (assign _keywordBadgeText) when the card frame is restyled.
        private GameObject _keywordBadgeRoot;

        private void EnsureKeywordBadge()
        {
            if (_keywordBadgeText != null && _keywordBadgeRoot == null)
                _keywordBadgeRoot = _keywordBadgeText.gameObject;
            if (_keywordBadgeText != null || cardCostText == null)
                return;
            var source = _costBadge != null ? _costBadge : cardCostText.gameObject;
            var copy = Instantiate(source, source.transform.parent);
            copy.name = "KeywordBadge";
            var rect = copy.transform as RectTransform;
            var sourceRect = source.transform as RectTransform;
            if (rect != null && sourceRect != null)
                rect.anchoredPosition =
                    sourceRect.anchoredPosition - new Vector2(0f, sourceRect.rect.height * 1.1f);
            _keywordBadgeRoot = copy;
            _keywordBadgeText = copy.GetComponentInChildren<TMP_Text>(true);
            if (_keywordBadgeText != null)
                _keywordBadgeText.enableAutoSizing = true;
        }

        /// <summary>
        /// Bottom line of the card: who it aims at. Cards whose effects only touch the player's
        /// own opinion meter (Self / AllAllies) have nothing to aim at, so they show their card
        /// type instead. Multi-effect cards use the first aimed effect — mixed targets are rare
        /// and the description spells them out anyway.
        /// </summary>
        private string GetTargetLabel()
        {
            if (cardData.Effects != null)
            {
                foreach (var effect in cardData.Effects)
                {
                    if (effect == null)
                        continue;
                    if (effect.Target == TargetType.Self || effect.Target == TargetType.AllAllies)
                        continue;

                    return effect.Target switch
                    {
                        TargetType.Opponent or TargetType.TriggeringEnemy => "1 Target",
                        TargetType.Adjacent => "Adjacent",
                        TargetType.Random
                        or TargetType.RandomHostile
                        or TargetType.RandomReceptive => "Random",
                        TargetType.AllHostile => "All Hostile",
                        TargetType.MostHostile => "Most Hostile",
                        TargetType.AllReceptive => "All Receptive",
                        _ => "All",
                    };
                }
            }

            return cardData.CardType.ToString();
        }

        private void UpdateAffordability()
        {
            var group = GetComponent<CanvasGroup>();
            if (group == null)
                return;

            // Inherently-unplayable cards (Scandals, Status — IsUnplayable) must NOT borrow the
            // "can't afford" dim; that reads as "playable once you have more energy", which is
            // wrong. They stay at full opacity (and show no cost). Cards merely blocked this turn
            // (Silenced Rhetoric) still dim, signalling a temporary block — as does a card you
            // genuinely can't afford.
            if (cardData.IsUnplayable)
                group.alpha = 1f;
            else
                group.alpha = isPlayable ? 1f : 0.5f;
        }

        /// <summary>
        /// The card's Energy (ActionPoints) cost entry, or null. The cost badge, its text and
        /// affordability all read this one entry; cards without it show no cost and are free.
        /// </summary>
        private CardCost EnergyCost()
        {
            if (cardData?.Costs == null)
                return null;
            foreach (var cost in cardData.Costs)
                if (cost.CostType == CostType.ActionPoints)
                    return cost;
            return null;
        }

        private bool HasDisplayableCost() => EnergyCost() != null;

        // Energy shows the effective cost (post Focus/Energized/Entangled).
        private string GetCostString() =>
            EnergyCost().IsXCost ? "X" : Mathf.Max(0, _effectiveCost).ToString();

        // _effectiveCost is pre-computed by BattleManager.GetEffectiveCardCost, so status
        // modifiers are respected.
        private bool CanAfford(int currentAP) =>
            EnergyCost() == null || currentAP >= _effectiveCost;

        #endregion

        #region Cleanup
        private void OnDestroy()
        {
            transform.DOKill();
            if (DraggedCard == this)
                DraggedCard = null;
            if (ArmedCard == this)
                ArmedCard = null;
            if (_isTargeting)
            {
                IsTargeting = false;
                CardTargetingArrow.Instance?.Hide();
            }

            onClickCallback = null;
        }

        #endregion
    }
}
