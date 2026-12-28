using Crookedile.Gameplay.Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Displays the shared Opinion Meter as three side-by-side elements inside a HorizontalLayoutGroup:
    ///   [BarFill] [Support bar] [Denial bar]
    /// BarFill spans the FULL current opinion (so the fill never under-reports the label).
    /// The Support bar sits at the fill's right edge — incoming drops bite there first.
    /// The Denial bar sits beyond it — player gains must chew through it before the
    /// fill grows. Both bars render in the unfilled region; the background track shows
    /// through whatever remains. Widths tween smoothly on change.
    ///
    /// HorizontalLayoutGroup on _barContainer must have childControlWidth and childForceExpandWidth disabled.
    /// The Judgment tick is the win indicator; its "Need X to win" label shows only while the meter is hovered.
    /// </summary>
    public class OpinionMeterUI : BattlePanel, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Bar Container")]
        [Tooltip(
            "RectTransform with HorizontalLayoutGroup — parent of the Support bar, BarFill, Denial bar."
        )]
        [SerializeField]
        private RectTransform _barContainer;

        [Header("Bar Elements")]
        [Tooltip(
            "Support segment — rendered at the fill's right edge (drops bite there first). Width clamped to the unfilled region."
        )]
        [FormerlySerializedAs("_playerShield")]
        [SerializeField]
        private RectTransform _playerSupportBar;

        [Tooltip("Opinion fill — plain Image (not fill-method). Width = full current opinion.")]
        [SerializeField]
        private Image _barFill;

        [Tooltip(
            "Denial segment — rendered after Support (gains chew through it). Width clamped to the remaining unfilled region."
        )]
        [FormerlySerializedAs("_enemyShield")]
        [SerializeField]
        private RectTransform _enemyDenialBar;

        [Header("Animation")]
        [Tooltip("Seconds for segment widths to tween to their new size. 0 = snap.")]
        [SerializeField]
        private float _tweenDuration = 0.25f;

        [Header("Juice")]
        [Tooltip(
            "Optional 'chip' bar drawn BEHIND the fill, outside the layout group: same parent and "
                + "left edge as the bar container, pivot x = 0. On a drop it holds the old width, "
                + "then drains; on a gain it jumps ahead and the fill catches up."
        )]
        [SerializeField]
        private Image _ghostFill;

        [Tooltip("Ghost tint while draining after a drop.")]
        [SerializeField]
        private Color _ghostLossColor = new Color(1f, 0.85f, 0.3f);

        [Tooltip("Ghost tint while leading a gain.")]
        [SerializeField]
        private Color _ghostGainColor = new Color(0.75f, 1f, 0.75f);

        [Tooltip("Seconds the ghost lingers at the old width before draining.")]
        [SerializeField]
        private float _ghostDelay = 0.35f;

        [Tooltip(
            "Seconds the ghost takes to drain, and the value label to count to its new number."
        )]
        [SerializeField]
        private float _ghostDuration = 0.45f;

        [Tooltip("Shift (as a fraction of max Opinion) at which shake/punch reach full strength.")]
        [Range(0.01f, 1f)]
        [SerializeField]
        private float _fullJuiceShift = 0.15f;

        [Tooltip("Pixels the meter shakes on a full-strength drop.")]
        [SerializeField]
        private float _shakeStrength = 18f;

        [Tooltip("Scale punch on a full-strength gain.")]
        [SerializeField]
        private float _punchScale = 0.12f;

        [Tooltip("Color the fill flashes to on any shift before settling back.")]
        [SerializeField]
        private Color _flashColor = Color.white;

        [Header("Chevrons")]
        [Tooltip(
            "Arrow strip pointing right. On every Opinion shift it streams out of the fill's new edge "
                + "the way the push went (flipped for drops). None = no chevrons."
        )]
        [SerializeField]
        private Sprite _chevronSprite;

        [Tooltip("Chevron tint when Opinion rises.")]
        [SerializeField]
        private Color _chevronGainColor = new Color(1f, 0.8f, 0.3f);

        [Tooltip("Chevron tint when Opinion falls.")]
        [SerializeField]
        private Color _chevronLossColor = new Color(0.85f, 0.25f, 0.2f);

        [Tooltip("Height of the chevron strip in canvas units; width follows the sprite.")]
        [SerializeField]
        private float _chevronHeight = 22f;

        [Tooltip("How far each chevron pulse travels in canvas units.")]
        [SerializeField]
        private float _chevronTravel = 70f;

        [Tooltip("Seconds one pulse takes to travel and fade.")]
        [SerializeField]
        private float _chevronDuration = 0.5f;

        [Tooltip("Seconds between pulses of one shift.")]
        [SerializeField]
        private float _chevronStagger = 0.12f;

        [Tooltip("Pulses for a full-strength shift (see Full Juice Shift); small shifts send one.")]
        [Min(1)]
        [SerializeField]
        private int _chevronMaxPulses = 3;

        [Header("Overlays")]
        [Tooltip("The arrow on the fill's edge. The segment beside the fill starts at its tip.")]
        [SerializeField]
        private RectTransform _edgeArrow;

        [Tooltip("Marks the Judgment win line; Refresh moves it to BattleManager.JudgmentWinLine.")]
        [SerializeField]
        private RectTransform _thresholdMarker;

        [Tooltip("Text label showing 'X / Y'.")]
        [SerializeField]
        private TMP_Text _valueText;

        [Tooltip(
            "Text label showing 'Turn X · Judgment in Y'. Hidden when there is no turn limit."
        )]
        [SerializeField]
        private TMP_Text _turnsText;

        [Tooltip("Optional: the pill behind the turn text, shown and hidden with it.")]
        [SerializeField]
        private GameObject _turnsPlate;

        [Tooltip("Optional: the Support badge's number (left of the bar).")]
        [SerializeField]
        private TMP_Text _supportText;

        [Tooltip("Optional: the Denial badge's number (right of the bar).")]
        [SerializeField]
        private TMP_Text _denialText;

        [Tooltip(
            "Optional: the Opinion still missing, e.g. '12 more to win', then '30 more to landslide'. Shown while the meter is hovered."
        )]
        [SerializeField]
        private TMP_Text _winLineText;

        [Tooltip("Optional: the tag that names the echo chamber and what it costs. Shown only while the room is one.")]
        [SerializeField]
        private GameObject _echoTag;

        [Tooltip("Optional: the echo chamber tag's text.")]
        [SerializeField]
        private TMP_Text _echoText;

        [Header("Heckle preview")]
        [Tooltip("The end of the fill the audience will take at turn end flashes this colour, with the number beside it.")]
        [SerializeField]
        private Color _heckleColor = new Color(0.98f, 0.4f, 0.24f);

        [Tooltip("How see-through the slice gets between flashes. 1 = steady.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _heckleFlashLow = 0.35f;

        [Tooltip("Seconds from one flash to the next.")]
        [SerializeField, Min(0.1f)]
        private float _heckleFlashSeconds = 1f;

        [Tooltip("Font size of the number beside the slice.")]
        [SerializeField, Min(1f)]
        private float _heckleTextSize = 26f;

        [Header("Colors")]
        [SerializeField]
        private Color _normalBarColor = new Color(0.2f, 0.75f, 0.35f);

        [SerializeField]
        private Color _dangerBarColor = new Color(0.85f, 0.2f, 0.2f);

        [SerializeField]
        private Color _normalColor = Color.white;

        [SerializeField]
        private Color _urgentColor = new Color(0.9f, 0.2f, 0.2f);

        #region Runtime

        // True after the first successful Refresh — the first paint snaps instead of
        // tweening from whatever stale widths the scene serialized.
        private bool _hasPainted;

        private float _lastFillWidth;

        // Number the value label currently reads; counts toward the real value.
        private int _displayedOpinion;

        [Header("Shield arrows")]
        [Tooltip("Chevrons sliding without stop inside the Support segment, so the shield reads as a live barrier. Uses the chevron sprite above.")]
        [SerializeField]
        private bool _shieldArrows = true;

        [Tooltip("The sliding chevrons' tint: the Support teal, a little see-through, so they read on the segment.")]
        [SerializeField]
        private Color _shieldArrowColor = new Color(0.22f, 0.6f, 0.66f, 0.75f);

        [Tooltip("Gap between one chevron and the next, in canvas units.")]
        [SerializeField]
        [Min(0f)]
        private float _shieldArrowGap = 8f;

        private float _shieldArrowStep;

        [Tooltip("Canvas units per second the chevrons slide. Positive slides right, away from the fill, holding the line.")]
        [SerializeField]
        private float _shieldArrowSpeed = 40f;

        private readonly System.Collections.Generic.List<RectTransform> _shieldStrip =
            new System.Collections.Generic.List<RectTransform>();

        [Tooltip("Seconds the Support and Denial numbers take to count to a new value.")]
        [SerializeField]
        private float _badgeCountDuration = 0.35f;

        // Support and Denial on screen; -1 until the first refresh, which snaps.
        private int _shownSupport = -1;
        private int _shownDenial = -1;

        private void UpdateBadge(TMPro.TMP_Text text, ref int shown, int value)
        {
            if (text == null)
                return;
            bool first = shown < 0;
            UITween.Count(
                text,
                first ? value : shown,
                value,
                first ? 0f : _badgeCountDuration,
                v => v.ToString()
            );
            if (!first && value != shown)
                UITween.Punch(
                    text.transform.parent != null ? text.transform.parent : text.transform,
                    0.25f
                );
            shown = value;
        }

        private int _countTarget = -1;

        // Canvas units the arrow sticks out past the fill. It is a quarter turn round, so its height is its length.
        private float ArrowReach =>
            _edgeArrow != null ? Mathf.Max(0f, _edgeArrow.anchoredPosition.x + _edgeArrow.sizeDelta.y * 0.5f) : 0f;

        private void Awake()
        {
            // Left to right the track reads fill, Support, Denial. The layout runs in reverse so the fill is drawn
            // last and the arrow on its edge covers the segments beside it.
            _enemyDenialBar?.SetSiblingIndex(0);
            _playerSupportBar?.SetSiblingIndex(1);
            _barFill?.rectTransform.SetSiblingIndex(2);
            if (_barContainer != null && _barContainer.TryGetComponent<HorizontalLayoutGroup>(out var layout))
                layout.reverseArrangement = true;
            ShowWinLine(false);
            BuildShieldArrows();
            BuildHecklePreview();
        }

        // The end slice of the fill the audience is about to take, and its number just left of it. A child of the fill,
        // so it stays on the fill's edge while the width tweens.
        private Image _heckleSlice;
        private TMP_Text _heckleText;

        private void BuildHecklePreview()
        {
            if (_barFill == null || _valueText == null)
                return;
            _heckleSlice = new GameObject("Heckle Preview", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            var slice = _heckleSlice.rectTransform;
            slice.SetParent(_barFill.rectTransform, false);
            slice.SetAsFirstSibling();
            slice.anchorMin = new Vector2(1f, 0f);
            slice.anchorMax = Vector2.one;
            slice.pivot = new Vector2(1f, 0.5f);
            slice.sizeDelta = Vector2.zero;
            _heckleSlice.raycastTarget = false;
            _heckleSlice.color = _heckleColor;
            _heckleSlice.DOFade(_heckleFlashLow, _heckleFlashSeconds * 0.5f).SetLoops(-1, LoopType.Yoyo).SetLink(_heckleSlice.gameObject);

            _heckleText = new GameObject("Damage", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            var text = _heckleText.rectTransform;
            text.SetParent(slice, false);
            text.anchorMin = Vector2.zero;
            text.anchorMax = new Vector2(0f, 1f);
            text.pivot = new Vector2(1f, 0.5f);
            text.anchoredPosition = new Vector2(-6f, 0f);
            text.sizeDelta = new Vector2(80f, 0f);
            _heckleText.font = _valueText.font;
            _heckleText.fontSharedMaterial = _valueText.fontSharedMaterial;
            _heckleText.fontSize = _heckleTextSize;
            _heckleText.alignment = TextAlignmentOptions.MidlineRight;
            _heckleText.textWrappingMode = TextWrappingModes.NoWrap;
            _heckleText.raycastTarget = false;
            _heckleSlice.gameObject.SetActive(false);
        }

        // Before the turn ends the slice is what the audience will take; while their heckles fly, what they still carry.
        private void ShowHecklePreview(int opinion, int maxOpinion, float total)
        {
            if (_heckleSlice == null)
                return;
            var battle = Battle;
            bool canStillAct = battle != null && battle.IsEchoChamber && battle.CurrentState == BattleState.PlayerTurn;
            int damage = Mathf.Min(canStillAct ? battle.HeckleDamage : _inFlight, opinion);
            bool show = damage > 0 && maxOpinion > 0;
            _heckleSlice.gameObject.SetActive(show);
            if (!show)
                return;
            _heckleSlice.rectTransform.sizeDelta = new Vector2((float)damage / maxOpinion * total, 0f);
            _heckleText.SetText($"-{damage}");
        }

        // A masked row of chevrons inside the Support segment; Update slides them and wraps them round.
        private void BuildShieldArrows()
        {
            if (!_shieldArrows || _chevronSprite == null || _playerSupportBar == null)
                return;
            var mask = (RectTransform)new GameObject("Shield Arrows", typeof(RectTransform), typeof(RectMask2D)).transform;
            mask.SetParent(_playerSupportBar, false);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            mask.offsetMin = new Vector2(ArrowReach, 0f);
            mask.offsetMax = Vector2.zero;
            float height = _playerSupportBar.rect.height > 0f ? _playerSupportBar.rect.height * 0.8f : _chevronHeight;
            var r = _chevronSprite.rect;
            float barWidth = _barContainer != null ? _barContainer.rect.width : 900f;
            float width = height * r.width / r.height;
            _shieldArrowStep = width + _shieldArrowGap;
            int count = Mathf.CeilToInt(barWidth / _shieldArrowStep) + 2;
            for (int i = 0; i < count; i++)
            {
                var img = new GameObject("Arrow", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                var rt = img.rectTransform;
                rt.SetParent(mask, false);
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(width, height);
                rt.localScale = new Vector3(Mathf.Sign(_shieldArrowSpeed == 0f ? 1f : _shieldArrowSpeed), 1f, 1f);
                img.sprite = _chevronSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = _shieldArrowColor;
                _shieldStrip.Add(rt);
            }
        }

        private void Update()
        {
            if (_shieldStrip.Count == 0)
                return;
            float loop = _shieldStrip.Count * _shieldArrowStep;
            float shift = Mathf.Repeat(Time.time * _shieldArrowSpeed, loop);
            for (int i = 0; i < _shieldStrip.Count; i++)
            {
                float x = Mathf.Repeat(i * _shieldArrowStep + shift, loop) - _shieldArrowStep;
                _shieldStrip[i].anchoredPosition = new Vector2(x, 0f);
            }
        }

        // ponytail: hover only; a gamepad focus state on the meter would also call ShowWinLine.
        public void OnPointerEnter(PointerEventData eventData) => ShowWinLine(true);

        public void OnPointerExit(PointerEventData eventData) => ShowWinLine(false);

        private void ShowWinLine(bool show)
        {
            if (_winLineText != null)
                _winLineText.gameObject.SetActive(show);
        }

        #endregion

        #region Public API

        /// <summary>
        /// Anchor for VFX / floating numbers that target the meter itself (e.g. an Opinion shift,
        /// which moves this bar rather than depleting an enemy). Falls back to this transform.
        /// </summary>
        public RectTransform AnchorTransform =>
            _barFill != null ? _barFill.rectTransform
            : _barContainer != null ? _barContainer
            : (RectTransform)transform;

        // Opinion already lost that the meter still shows, because the heckles carrying it haven't landed.
        private int _inFlight;

        /// <summary>Keeps showing a loss of this size until <see cref="Land"/> takes it off.</summary>
        public void HoldBack(int loss) => _inFlight += loss;

        // Starting Opinion the district's voters gave or took that the meter leaves out until it is announced.
        private int _headStart;

        private int ShownOpinion => Battle.CurrentOpinion + _inFlight - _headStart;

        /// <summary>
        /// Moves the meter by what the district's Poll Rating gave or took, with its impact. Until then it reads the
        /// battle's own start.
        /// </summary>
        public void CountHeadStart()
        {
            if (Battle == null || _headStart == 0)
                return;
            int before = ShownOpinion;
            _headStart = 0;
            Refresh();
            Kick(before, ShownOpinion, Battle.MaxOpinion);
        }

        /// <summary>One heckle hits: this much of the held-back loss comes off the meter, with its impact.</summary>
        public void Land(int hit)
        {
            if (Battle == null)
                return;
            int before = ShownOpinion;
            _inFlight = Mathf.Max(0, _inFlight - hit);
            Refresh();
            Kick(before, ShownOpinion, Battle.MaxOpinion);
        }

        private void OnEnable()
        {
            On<BattleStartedEvent>(evt =>
            {
                _inFlight = 0;
                _headStart = evt.Setup?.communityOpinion ?? 0;
            });
            RefreshOnBattleChanges();
        }

        protected override void Refresh()
        {
            if (Battle == null)
                return;
            Paint(
                ShownOpinion,
                Battle.MaxOpinion,
                Battle.PlayerTurnsElapsed,
                Battle.MaxTurns,
                Battle.CurrentSupport,
                Battle.CurrentDenial
            );
        }

        /// <summary>Recalculates all three element widths (tweened) and updates text labels.</summary>
        private void Paint(
            int currentOpinion,
            int maxOpinion,
            int turnsElapsed,
            int maxTurns,
            int playerSupport = 0,
            int enemyDenial = 0
        )
        {
            if (_barContainer == null)
                return;

            // The segments share the track's width inside its layout padding.
            var layout = _barContainer.GetComponent<HorizontalLayoutGroup>();
            int padding = layout != null ? layout.padding.horizontal : 0;
            float total = _barContainer.rect.width - padding;
            if (total <= 0f)
            {
                // First-frame call before the canvas layout pass — force a layout so the
                // container has a real width instead of painting an empty bar.
                LayoutRebuilder.ForceRebuildLayoutImmediate(_barContainer);
                total = _barContainer.rect.width - padding;
                if (total <= 0f)
                    return;
            }

            float pct = maxOpinion > 0 ? Mathf.Clamp01((float)currentOpinion / maxOpinion) : 0f;

            // The marker sits on the Judgment win line, not the scene's authored 50%.
            var battle = BattleManager.Current;
            if (_thresholdMarker != null && maxOpinion > 0 && battle != null)
            {
                float line = Mathf.Clamp01((float)battle.JudgmentWinLine / maxOpinion);
                _thresholdMarker.anchorMin = new Vector2(line, _thresholdMarker.anchorMin.y);
                _thresholdMarker.anchorMax = new Vector2(line, _thresholdMarker.anchorMax.y);
            }
            if (_winLineText != null && battle != null)
                _winLineText.SetText(GoalText(currentOpinion, battle.JudgmentWinLine, maxOpinion));
            ShowEchoTag(battle);
            UpdateBadge(_supportText, ref _shownSupport, playerSupport);
            UpdateBadge(_denialText, ref _shownDenial, enemyDenial);

            // Fill = full current opinion; Support/Denial bars live in the unfilled region to its right.
            float barFillWidth = pct * total;
            float unfilled = total - barFillWidth;

            float playerSupportWidth =
                maxOpinion > 0
                    ? Mathf.Min((float)playerSupport / maxOpinion * total, unfilled)
                    : 0f;
            // The segment beside the fill starts under the arrow, so it gets the arrow's length on top of its own.
            if (playerSupportWidth > 0f)
                playerSupportWidth = Mathf.Min(playerSupportWidth + ArrowReach, unfilled);
            float enemyDenialWidth =
                maxOpinion > 0
                    ? Mathf.Min(
                        (float)enemyDenial / maxOpinion * total,
                        unfilled - playerSupportWidth
                    )
                    : 0f;
            if (enemyDenialWidth > 0f && playerSupportWidth <= 0f)
                enemyDenialWidth = Mathf.Min(enemyDenialWidth + ArrowReach, unfilled);

            if (_barFill != null && !Mathf.Approximately(barFillWidth, _lastFillWidth))
            {
                AnimateGhost(_lastFillWidth, barFillWidth);
                AnimateWidth(_barFill.rectTransform, barFillWidth);
                _lastFillWidth = barFillWidth;
            }
            ShowHecklePreview(currentOpinion, maxOpinion, total);
            AnimateWidth(_playerSupportBar, playerSupportWidth);
            AnimateWidth(_enemyDenialBar, enemyDenialWidth);

            // Kick() owns the color while its flash is running.
            if (_barFill != null && !DOTween.IsTweening(_barFill))
                _barFill.color = BarColor(pct);

            CountValueText(currentOpinion, maxOpinion);
            _hasPainted = true;

            RefreshTurnCountdown(turnsElapsed, maxTurns);
        }

        /// <summary>The Opinion still missing: to the win line, and once past it to a full meter, a landslide.</summary>
        public static string GoalText(int opinion, int winLine, int maxOpinion) =>
            opinion < winLine ? $"{winLine - opinion} more to win"
            : opinion < maxOpinion ? $"{maxOpinion - opinion} more to landslide"
            : "Landslide!";

        // The heckle damage the tag names; -1 while it is hidden.
        private int _shownHeckle = -1;

        private void ShowEchoTag(BattleManager battle)
        {
            if (_echoTag == null)
                return;
            // Once the turn is over the tag keeps the damage just dealt; the next number shows with the next turn.
            int damage =
                battle == null || !battle.IsEchoChamber ? -1
                : _shownHeckle >= 0 && battle.CurrentState != BattleState.PlayerTurn ? _shownHeckle
                : battle.HeckleDamage;
            _echoTag.SetActive(damage >= 0);
            if (damage == _shownHeckle)
                return;
            _shownHeckle = damage;
            if (damage < 0)
                return;
            if (_echoText != null)
                _echoText.SetText(
                    $"Echo chamber: gains -{battle.EchoChamberGainCut}%"
                        + (damage > 0 ? $", -{damage} this turn" : string.Empty)
                );
            UITween.Punch(_echoTag.transform, 0.25f);
        }

        /// <summary>
        /// One-shot impact for an Opinion shift: shake on a drop, punch on a gain, fill flash,
        /// value-label punch. Strength scales with the shift relative to max Opinion. The bar
        /// widths themselves move through <see cref="Paint"/>.
        /// </summary>
        public void Kick(int oldValue, int newValue, int maxValue)
        {
            int delta = newValue - oldValue;
            if (delta == 0 || maxValue <= 0)
                return;
            float strength = Mathf.Clamp01(Mathf.Abs(delta) / (maxValue * _fullJuiceShift));
            strength = Mathf.Lerp(0.3f, 1f, strength); // small shifts still register

            var root = (RectTransform)transform;
            root.DOComplete();
            if (delta < 0)
                root.DOShakeAnchorPos(0.35f, _shakeStrength * strength, vibrato: 20)
                    .SetLink(gameObject);
            else
                root.DOPunchScale(Vector3.one * _punchScale * strength, 0.35f, vibrato: 8)
                    .SetLink(gameObject);

            if (_barFill != null)
            {
                DOTween.Kill(_barFill);
                _barFill.color = _flashColor;
                _barFill
                    .DOColor(BarColor((float)newValue / maxValue), 0.3f)
                    .SetTarget(_barFill)
                    .SetLink(gameObject);
            }

            if (_valueText != null)
            {
                _valueText.transform.DOComplete();
                _valueText
                    .transform.DOPunchScale(Vector3.one * 0.25f * strength, 0.3f)
                    .SetLink(gameObject);
            }

            PlayChevrons(delta, newValue, maxValue);
        }

        // Pulses of the chevron strip sliding out of the new fill edge in the push's direction.
        private void PlayChevrons(int delta, int newValue, int maxValue)
        {
            if (_chevronSprite == null)
                return;
            float strength = Mathf.Clamp01(Mathf.Abs(delta) / (maxValue * _fullJuiceShift));
            int pulses = Mathf.Max(1, Mathf.RoundToInt(strength * _chevronMaxPulses));
            float dir = Mathf.Sign(delta);
            var root = (RectTransform)transform;
            Vector3 start = root.InverseTransformPoint(EdgeWorldPosition(newValue, maxValue));
            var color = delta > 0 ? _chevronGainColor : _chevronLossColor;

            for (int i = 0; i < pulses; i++)
            {
                var img = TakeChevron();
                var rt = img.rectTransform;
                rt.localPosition = start;
                rt.localScale = new Vector3(dir, 1f, 1f);
                img.color = new Color(color.r, color.g, color.b, 0f);
                float delay = i * _chevronStagger;
                DOTween
                    .Sequence()
                    .SetTarget(img)
                    .SetLink(img.gameObject)
                    .SetDelay(delay)
                    .Append(rt.DOLocalMoveX(start.x + dir * _chevronTravel, _chevronDuration).SetEase(Ease.OutQuad))
                    .Insert(0f, img.DOFade(color.a, _chevronDuration * 0.25f))
                    .Insert(_chevronDuration * 0.5f, img.DOFade(0f, _chevronDuration * 0.5f))
                    .OnComplete(() => img.gameObject.SetActive(false));
            }
        }

        private readonly System.Collections.Generic.List<Image> _chevrons =
            new System.Collections.Generic.List<Image>();

        private Image TakeChevron()
        {
            foreach (var c in _chevrons)
                if (!c.gameObject.activeSelf)
                {
                    c.gameObject.SetActive(true);
                    c.transform.SetAsLastSibling();
                    return c;
                }
            var go = new GameObject("Chevron", typeof(RectTransform), typeof(Image));
            var img = go.GetComponent<Image>();
            img.rectTransform.SetParent(transform, false);
            img.sprite = _chevronSprite;
            img.raycastTarget = false;
            img.preserveAspect = true;
            var r = _chevronSprite.rect;
            img.rectTransform.sizeDelta = new Vector2(_chevronHeight * r.width / r.height, _chevronHeight);
            _chevrons.Add(img);
            return img;
        }

        /// <summary>World position of the fill's leading edge at <paramref name="value"/> — where
        /// an Opinion shift visibly lands, for VFX that should spark there.</summary>
        public Vector3 EdgeWorldPosition(int value, int maxValue)
        {
            var c = new Vector3[4];
            (_barContainer != null ? _barContainer : (RectTransform)transform).GetWorldCorners(c);
            float pct = maxValue > 0 ? Mathf.Clamp01((float)value / maxValue) : 0f;
            // Corners: 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right.
            return Vector3.Lerp((c[0] + c[1]) * 0.5f, (c[3] + c[2]) * 0.5f, pct);
        }

        #endregion

        #region Private

        private Color BarColor(float pct) => pct < 0.30f ? _dangerBarColor : _normalBarColor;

        /// <summary>
        /// Drop: ghost holds the old width, then drains to the new one. Gain: ghost jumps to the
        /// new width and the (slower) fill catches up to it.
        /// </summary>
        private void AnimateGhost(float from, float to)
        {
            if (_ghostFill == null)
                return;
            var rt = _ghostFill.rectTransform;
            DOTween.Kill(rt);

            if (!_hasPainted || to >= from)
            {
                _ghostFill.color = _ghostGainColor;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, to);
                return;
            }

            _ghostFill.color = _ghostLossColor;
            // A drop landing mid-drain keeps draining from wherever the ghost is now.
            float start = Mathf.Max(rt.rect.width, from);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, start);
            DOTween
                .To(
                    () => rt.rect.width,
                    w => rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w),
                    to,
                    _ghostDuration
                )
                .SetDelay(_ghostDelay)
                .SetEase(Ease.InQuad)
                .SetTarget(rt)
                .SetLink(gameObject);
        }

        /// <summary>Rolls the value label toward <paramref name="value"/> instead of snapping.</summary>
        private void CountValueText(int value, int maxValue)
        {
            if (_valueText == null || value == _countTarget)
                return;
            _countTarget = value;
            DOTween.Kill(_valueText);
            if (!_hasPainted || _ghostDuration <= 0f)
            {
                _displayedOpinion = value;
                _valueText.text = $"{value} / {maxValue}";
                return;
            }
            DOTween
                .To(
                    () => _displayedOpinion,
                    v =>
                    {
                        _displayedOpinion = v;
                        _valueText.text = $"{v} / {maxValue}";
                    },
                    value,
                    _ghostDuration
                )
                .SetEase(Ease.OutCubic)
                .SetTarget(_valueText)
                .SetLink(gameObject);
        }

        /// <summary>
        /// Tweens a segment to <paramref name="width"/>, re-flowing the layout group each
        /// frame so siblings slide along. Snaps on the first paint and when tweening is off.
        /// </summary>
        private void AnimateWidth(RectTransform rt, float width)
        {
            if (rt == null)
                return;
            width = Mathf.Max(0f, width);

            DOTween.Kill(rt);

            if (!_hasPainted || _tweenDuration <= 0f)
            {
                rt.sizeDelta = new Vector2(width, rt.sizeDelta.y);
                LayoutRebuilder.MarkLayoutForRebuild(_barContainer);
                return;
            }

            DOTween
                .To(
                    () => rt.sizeDelta.x,
                    x =>
                    {
                        rt.sizeDelta = new Vector2(x, rt.sizeDelta.y);
                        LayoutRebuilder.MarkLayoutForRebuild(_barContainer);
                    },
                    width,
                    _tweenDuration
                )
                .SetEase(Ease.OutQuad)
                .SetTarget(rt)
                .SetLink(gameObject);
        }

        private void RefreshTurnCountdown(int turnsElapsed, int maxTurns)
        {
            if (_turnsText == null)
                return;

            if (maxTurns <= 0)
            {
                _turnsText.gameObject.SetActive(false);
                if (_turnsPlate != null)
                    _turnsPlate.SetActive(false);
                return;
            }

            _turnsText.gameObject.SetActive(true);
            if (_turnsPlate != null)
                _turnsPlate.SetActive(true);
            // turnsElapsed counts finished turns, so the turn being played is one more.
            int remaining = Mathf.Max(0, maxTurns - turnsElapsed);
            int turn = Mathf.Min(turnsElapsed + 1, maxTurns);
            _turnsText.text =
                remaining <= 1
                    ? $"Turn {turn} · Judgment this turn"
                    : $"Turn {turn} · Judgment in {remaining}";
            _turnsText.color = remaining <= 2 ? _urgentColor : _normalColor;
        }

        #endregion
    }
}
