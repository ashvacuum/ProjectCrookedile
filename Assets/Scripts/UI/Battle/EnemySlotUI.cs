using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// UI panel representing one enemy in a multi-enemy room.
    /// Displays the enemy's name, hostility state, Denial shield, and current intent.
    /// A card played on this enemy makes it the focus, which its outline marks.
    ///
    /// The slot is one seat of the audience panel: a chair, the enemy's figure, and its stretch of the shared desk, whose
    /// front carries the labels. <see cref="EnemyRowPanel"/> sets the seats side by side. The figure rests in its stance
    /// pose, breathing, and strikes a move's pose for each move it makes (docs/enemy-visuals.md).
    ///
    /// Spawned at runtime by BattleUI.BuildEnemySlots() for each enemy in the battle.
    /// Designed to be used as a prefab: assign text/button/image references in the Inspector.
    /// </summary>
    [Debuggable("Card", LogLevel.Info)]
    public class EnemySlotUI
        : MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler,
            IPointerClickHandler,
            IReadableFigure
    {
        [Header("Display")]
        [SerializeField]
        private TMP_Text nameText;

        [Tooltip("The enemy's picture: its current pose, filling Figure.")]
        [SerializeField]
        private Image enemySprite;

        [Header("Seat")]
        [Tooltip("Holds the enemy's picture, sized to the pose canvas and pivoted at the desk's edge. Lunges and hops move this.")]
        [SerializeField]
        private RectTransform _figure;

        [Tooltip("The chair behind the figure, pivoted at the desk's edge.")]
        [SerializeField]
        private RectTransform _chair;

        [Tooltip("The desk's left end, shown on the first seat only.")]
        [SerializeField]
        private GameObject _deskLeftEnd;

        [Tooltip("The desk's right end, shown on the last seat only.")]
        [SerializeField]
        private GameObject _deskRightEnd;

        [Header("Info")]

        [SerializeField]
        private EnemyIntentDisplay _intentDisplay;

        [SerializeField]
        private StatusEffectPanelUI _statusEffectPanel;

        [Header("Hostility Bar")]
        [Tooltip("Right-half fill — grows rightward as hostility goes positive. Tint red/orange.")]
        [SerializeField]
        private Image _hostileFill;

        [Tooltip("Left-half fill — grows leftward as hostility goes negative. Tint green.")]
        [SerializeField]
        private Image _receptiveFill;

        [Tooltip("Seconds for the hostility bar fills to tween to their new amount.")]
        [SerializeField]
        private float _hostilityBarDuration = 0.25f;

        [Header("Stance Badge")]
        [Tooltip(
            "Label reading Hostile / Neutral / Receptive, derived from hostility vs NeutralZone."
        )]
        [SerializeField]
        private TMP_Text _stanceText;

        [Tooltip("Background behind the stance label — tinted by the stance colors below.")]
        [SerializeField]
        private Image _stanceBackground;

        [SerializeField]
        private Color _hostileStanceColor = new Color(0.75f, 0.18f, 0.18f);

        [SerializeField]
        private Color _neutralStanceColor = new Color(0.35f, 0.35f, 0.38f);

        [SerializeField]
        private Color _receptiveStanceColor = new Color(0.18f, 0.6f, 0.3f);

        [Tooltip(
            "TMPEffects animator on the stance label. Optional — without it the label still "
                + "updates, just without the grow animation."
        )]
        [SerializeField]
        private TMPEffects.Components.TMPAnimator _stanceAnimator;

        [Tooltip(
            "TMPEffects show-animation tag replayed whenever the stance changes. "
                + "Tune the grow with parameters, e.g. <+grow d=0.25 start=0.4>."
        )]
        [SerializeField]
        private string _stanceGrowTag = "<+grow>";

        [Header("Poses")]
        [Tooltip("Seconds a move's pose is held before the enemy returns to its resting pose.")]
        [SerializeField]
        [Min(0f)]
        private float _movePoseSeconds = 1.1f;

        [Tooltip("Seconds one pose dissolves into the next. 0 = cut.")]
        [SerializeField]
        [Min(0f)]
        private float _dissolveSeconds = 0.2f;

        [Tooltip("How much the figure pops up in size when its pose changes, as a share of its size. 0 = none.")]
        [SerializeField]
        [Range(0f, 0.3f)]
        private float _posePop = 0.06f;

        [Tooltip("How much it pops up as it makes a move.")]
        [SerializeField]
        [Range(0f, 0.3f)]
        private float _movePop = 0.14f;

        [Tooltip("Seconds a pop takes to settle.")]
        [SerializeField]
        [Min(0f)]
        private float _popSeconds = 0.35f;

        [Tooltip("Pixels it hops toward the player as it makes a move.")]
        [SerializeField]
        [Min(0f)]
        private float _moveHop = 26f;

        [Tooltip("Seconds that hop takes, out and back. Keep it under the 0.5 s before the move lands, when an attack lunges.")]
        [SerializeField]
        [Min(0f)]
        private float _moveHopSeconds = 0.4f;

        [Tooltip("How much the figure swells on each breath at rest, as a share of its size. 0 = still.")]
        [SerializeField]
        [Range(0f, 0.05f)]
        private float _breathe = 0.014f;

        [Tooltip("Seconds one breath takes, in and out. Neighbours breathe out of step.")]
        [SerializeField]
        [Min(0.1f)]
        private float _breathSeconds = 3.2f;

        [Tooltip("Seconds a summoned enemy takes to rise from behind the desk.")]
        [SerializeField]
        [Min(0f)]
        private float _riseSeconds = 0.45f;

        [Header("Reactions")]
        [Tooltip("Draws a flash as a solid silhouette of the pose (GUI/Text Shader: the sprite's alpha, one flat colour).")]
        [SerializeField]
        private Material _silhouette;

        [Tooltip(
            "Hit: shake strength in pixels for a 1-Opinion push; it grows with the push up to the max."
        )]
        [SerializeField]
        private float _hitShakePerOpinion = 1.5f;

        [Tooltip("Hit: shake strength cap in pixels.")]
        [SerializeField]
        private float _hitShakeMax = 22f;

        [Tooltip("Hit: shake length in seconds.")]
        [SerializeField]
        private float _hitDuration = 0.28f;

        [Tooltip("Hit: colour that flashes over the portrait (alpha = how strong).")]
        [SerializeField]
        private Color _hitFlash = new Color(1f, 1f, 1f, 0.7f);

        [Tooltip("Angered: shake strength in pixels.")]
        [SerializeField]
        private float _angerShake = 10f;

        [Tooltip("Angered: how much the portrait swells (0.1 = 10%).")]
        [SerializeField]
        private float _angerSwell = 0.12f;

        [Tooltip("Angered: length in seconds.")]
        [SerializeField]
        private float _angerDuration = 0.45f;

        [Tooltip("Angered: colour that flashes over the portrait (alpha = how strong).")]
        [SerializeField]
        private Color _angerTint = new Color(1f, 0.15f, 0.1f, 0.65f);

        [Tooltip("Angered: times the portrait blinks out, like taking damage. 0 = no blink.")]
        [SerializeField]
        private int _angerBlinks = 3;

        [Tooltip("Calmed: how far the portrait sinks in pixels before settling back.")]
        [SerializeField]
        private float _calmSink = 8f;

        [Tooltip("Calmed: length in seconds.")]
        [SerializeField]
        private float _calmDuration = 0.7f;

        [Tooltip("Calmed: colour that flashes over the portrait (alpha = how strong).")]
        [SerializeField]
        private Color _calmTint = new Color(0.3f, 1f, 0.5f, 0.55f);

        [Tooltip("Outline behind the enemy's picture, shown while the targeting arrow is on this enemy or a gamepad is reading it, or it is the focus and neither is on anybody.")]
        [SerializeField]
        private Image selectionHighlight;

        private bool _selected;

        private int _enemyIndex;
        private BattleManager _battleManager;

        // The portrait's rest pose and colour, restored before each reaction so tweens never drift.
        private Vector2 _portraitRest;
        private Color _portraitColor = Color.white;
        private Image _flashOverlay;
        private Image _dissolve;

        private EnemyData _data;
        private float _poseUntil;
        private float _pop;

        // The seat as authored in the prefab; SetSeat scales the art from these.
        private Vector2 _seatSize;
        private Vector2 _figureSize;
        private Vector2 _figureRest;
        private Vector2 _chairSize;

        /// <summary>The seat's authored width: how wide it is when the row has room.</summary>
        public float SeatWidth => _seatSize.x;

        /// <summary>The part of the seat that is the enemy itself: what lunges and flinches, leaving the desk still.</summary>
        public RectTransform Figure => _figure;

        /// <summary>The enemy slot currently targeted by the card targeting arrow, or null.</summary>
        public static EnemySlotUI TargetedSlot { get; private set; }

        /// <summary>
        /// The RectTransform of the most recently targeted or hovered enemy slot.
        /// Set on pointer-enter during targeting and on PlayCardOnEnemy.
        /// Read by BattleManager to position VFX on the enemy rather than the card.
        /// </summary>
        public static RectTransform LastTargetedRect { get; private set; }

        /// <summary>
        /// Clears the targeted slot, which hands the outline back to the focus.
        /// Called by <c>CardButton.ExitTargetingMode</c>.
        /// </summary>
        public static void ClearTargetedSlot() => TargetedSlot = null;

        #region Initialization
        private void Awake()
        {
            _seatSize = ((RectTransform)transform).sizeDelta;
            _figureSize = _figure.sizeDelta;
            _figureRest = _figure.anchoredPosition;
            _chairSize = _chair.sizeDelta;
        }

        /// <summary>
        /// Called by BattleUI when spawning this slot. Must be called before the first frame.
        /// </summary>
        public void Initialize(int index, BattleManager manager, EnemyData enemyData)
        {
            _enemyIndex = index;
            _battleManager = manager;

            SetSelected(false);

            _intentDisplay?.ShowIntent(null); // hidden until intent is declared

            _statusEffectPanel?.Clear(); // reset any icons left over from a previously pooled slot
            _currentStanceLabel = null; // first Refresh writes the badge without animating it
            Refresh();

            _data = enemyData;
            _poseUntil = 0f;
            _pop = 0f;
            DOTween.Kill(this);
            _figure.DOKill();
            _figure.anchoredPosition = _figureRest;
            _figure.localScale = Vector3.one;

            if (enemySprite != null)
            {
                var rect = enemySprite.rectTransform;
                rect.DOKill();
                enemySprite.DOKill();
                rect.localScale = Vector3.one;
                enemySprite.sprite = enemyData.GetPose(RestPose()); // no dissolve from the last enemy in this slot
                // No portrait: transparent, not disabled, so the slot still takes clicks.
                _portraitColor = enemyData.Portrait != null ? Color.white : Color.clear;
                enemySprite.color = _portraitColor;
                rect.anchoredPosition = _portraitRest = Vector2.zero;
            }
        }

        /// <summary>
        /// Sizes the seat and says which ends of the desk it holds. The figure and chair shrink with a narrower seat and
        /// the intent comes down with them; the desk keeps its height, so the labels on it stay readable.
        /// </summary>
        public void SetSeat(float width, bool first, bool last)
        {
            float k = width / _seatSize.x;
            ((RectTransform)transform).sizeDelta = _seatSize * k;
            _figure.sizeDelta = _figureSize * k;
            _chair.sizeDelta = _chairSize * k;
            _deskLeftEnd.SetActive(first);
            _deskRightEnd.SetActive(last);
        }

        #endregion

        #region Public API
        /// <summary>
        /// Reads the latest stats from BattleManager and updates all display elements.
        /// </summary>
        public void Refresh()
        {
            if (_battleManager == null || _enemyIndex >= _battleManager.Enemies.Count)
                return;
            var enemy = _battleManager.Enemies[_enemyIndex];
            if (enemy.IsDefeated)
                return;

            if (nameText != null)
                nameText.SetText(enemy.EnemyData.EnemyName);

            // Hostility split bar
            var h = enemy.Stats.CurrentHostility;
            float posT =
                enemy.EnemyData.MaxHostility > 0
                    ? Mathf.Clamp01((float)Mathf.Max(0, h) / enemy.EnemyData.MaxHostility)
                    : 0f;
            float negT =
                enemy.EnemyData.MinHostility < 0
                    ? Mathf.Clamp01((float)Mathf.Max(0, -h) / -enemy.EnemyData.MinHostility)
                    : 0f;

            TweenFill(_hostileFill, posT);
            TweenFill(_receptiveFill, negT);

            UpdateStanceBadge(enemy.Stats);

            // Buff/debuff icons
            var effects = _battleManager?.Enemies[_enemyIndex]?.StatusEffects;
            if (effects != null)
                _statusEffectPanel?.Refresh(effects);
        }

        /// <summary>
        /// Names the enemy's stance in words and colors the badge behind it. The signed number
        /// tells you how far past the line they are; this tells you which side of it they're on.
        /// Refresh() runs on every stat change, so the text/color writes are skipped when the
        /// stance hasn't actually moved — otherwise the grow animation would replay constantly.
        /// </summary>
        private void UpdateStanceBadge(Crookedile.Gameplay.BattleStats stats)
        {
            string label =
                stats.IsHostile ? "Hostile"
                : stats.IsReceptive ? "Receptive"
                : "Neutral";
            if (label == _currentStanceLabel)
                return;

            bool firstWrite = _currentStanceLabel == null;
            _currentStanceLabel = label;

            if (_stanceBackground != null)
                _stanceBackground.color =
                    stats.IsHostile ? _hostileStanceColor
                    : stats.IsReceptive ? _receptiveStanceColor
                    : _neutralStanceColor;

            if (_stanceAnimator != null && _stanceAnimator.isActiveAndEnabled)
            {
                // Go through the animator, not the TMP_Text — it owns the tag parsing. ShowAll
                // drives every character back through the show animation, which is what replays
                // the grow; SetText alone leaves them already "shown".
                _stanceAnimator.SetText(_stanceGrowTag + label);
                if (!firstWrite)
                    _stanceAnimator.ShowAll();
            }
            else if (_stanceText != null)
                _stanceText.SetText(label);
        }

        // Last stance word written to the badge; null until the first Refresh.
        private string _currentStanceLabel;

        /// <summary>
        /// Updates the intent display when the enemy declares their next move.
        /// Passes the enemy's live status effects so Weakened/Strength are reflected in the damage preview.
        /// </summary>
        public void UpdateIntent(EnemyMoveData move)
        {
            var statusEffects =
                (_battleManager != null && _enemyIndex < _battleManager.Enemies.Count)
                    ? _battleManager.Enemies[_enemyIndex].StatusEffects
                    : null;
            var targetStatus = _battleManager?.PlayerStatusEffects;
            _intentDisplay?.ShowIntent(move, statusEffects, targetStatus);
        }

        /// <summary>
        /// Recomputes the shown intent's numbers against the current statuses (Guilt, Strength,
        /// the player's Vulnerable…). No-op while the intent is hidden.
        /// </summary>
        public void RefreshIntent()
        {
            if (_intentDisplay?.CurrentMove != null)
                UpdateIntent(_intentDisplay.CurrentMove);
        }

        /// <summary>
        /// Highlights or un-highlights this slot to show it is the current focus target.
        /// </summary>
        public void SetSelected(bool selected) => _selected = selected;

        /// <summary>
        /// Briefly scales the hostility bar to signal a change.
        /// Punches the active bar half (or the bar root if both are inactive).
        /// </summary>
        public void PulseHostility()
        {
            var target =
                _hostileFill != null && _hostileFill.fillAmount > 0 ? _hostileFill.transform
                : _receptiveFill != null && _receptiveFill.fillAmount > 0 ? _receptiveFill.transform
                : _hostileFill?.transform.parent ?? _hostileFill?.transform;
            if (target != null)
                PulseTransform(target);
        }

        /// <summary>The enemy makes its move: it hops toward the player into the move's pose and holds it.</summary>
        public void PlayMove(EnemyMoveData move)
        {
            if (move == null || move.Pose == EnemyPose.Idle)
                return;
            ShowPose(move.Pose, _movePop);
            _poseUntil = Time.time + _movePoseSeconds;
            _figure.DOComplete();
            _figure
                .DOPunchAnchorPos(Vector2.left * _moveHop, _moveHopSeconds, vibrato: 0, elasticity: 0f)
                .SetLink(gameObject);
        }

        /// <summary>A summoned enemy rises from behind the desk.</summary>
        public void PlayRise()
        {
            // Grown from the desk's edge rather than slid up: the figure is taller than the desk that would hide it.
            _figure.DOKill();
            _figure.localScale = new Vector3(1f, 0f, 1f);
            _figure.DOScaleY(1f, _riseSeconds).SetEase(Ease.OutBack).SetLink(gameObject);
        }

        /// <summary>A push of <paramref name="opinion"/> landed on this enemy: a sharp shake and a flash.</summary>
        public void PlayHit(int opinion)
        {
            if (!ResetPortrait(out var rect))
                return;
            float strength = Mathf.Min(_hitShakeMax, Mathf.Max(1, opinion) * _hitShakePerOpinion);
            rect.DOShakeAnchorPos(
                    _hitDuration,
                    new Vector2(strength, strength * 0.35f),
                    24,
                    90f,
                    false,
                    true
                )
                .SetLink(gameObject);
            Flash(_hitFlash, _hitDuration);
        }

        /// <summary>This enemy's Hostility rose: a damage blink, a red flash, a jitter and a swell.</summary>
        public void PlayAngered()
        {
            if (!ResetPortrait(out var rect))
                return;
            if (_angerBlinks > 0 && _portraitColor.a > 0f)
                enemySprite
                    .DOFade(0.15f, _angerDuration / (_angerBlinks * 2))
                    .SetLoops(_angerBlinks * 2, LoopType.Yoyo)
                    .SetLink(gameObject);
            rect.DOShakeAnchorPos(_angerDuration, _angerShake, 30, 90f, false, true)
                .SetLink(gameObject);
            Pop(_angerSwell, _angerDuration);
            Flash(_angerTint, _angerDuration);
        }

        /// <summary>This enemy's Hostility fell: a green tint and a slow settle, like a breath out.</summary>
        public void PlayCalmed()
        {
            if (!ResetPortrait(out var rect))
                return;
            rect.DOPunchAnchorPos(Vector2.down * _calmSink, _calmDuration, 1, 0.2f)
                .SetEase(Ease.OutSine)
                .SetLink(gameObject);
            Flash(_calmTint, _calmDuration);
        }

        /// <summary>
        /// Briefly scales the intent display to signal this enemy is about to act.
        /// </summary>
        public void PulseIntent()
        {
            if (_intentDisplay != null)
                PulseTransform(_intentDisplay.transform);
        }

        /// <summary>
        /// Hides the intent panel after the enemy's move resolves.
        /// The panel will reappear when the next EnemyIntentDeclaredEvent fires.
        /// </summary>
        public void ClearIntent() => _intentDisplay?.ShowIntent(null);

        #endregion

        #region Targeting Handlers
        /// <summary>
        /// Sets this enemy as the focused target and plays the given card.
        /// Called by <c>CardButton.OnEndDrag</c> when the targeting arrow is released over this slot.
        /// </summary>
        public void PlayCardOnEnemy(CardButton card)
        {
            if (_battleManager == null || card == null)
                return;
            if (
                _enemyIndex < _battleManager.Enemies.Count
                && _battleManager.Enemies[_enemyIndex].IsDefeated
            )
                return;

            LastTargetedRect = GetComponent<RectTransform>();
            GameLogger.LogInfo(
                "Card",
                $"'{card.CardData?.CardName}' targeted at enemy slot [{_enemyIndex}]  LastTargetedRect set",
                this
            );
            _battleManager.SetFocusedEnemy(_enemyIndex);
            card.ConfirmPlay();
        }

        /// <summary>
        /// Click-to-target play: if a card is armed (clicked in hand), play it on this enemy.
        /// With no armed card a click is ignored — focus advances via gameplay, not manual clicks.
        /// </summary>
        public void OnPointerClick(PointerEventData eventData) => PlayArmedCard();

        /// <summary>Plays the armed card (clicked or gamepad-confirmed in hand) on this enemy, if any.</summary>
        public void PlayArmedCard()
        {
            CardButton armed = CardButton.ArmedCard;
            if (armed == null)
                return;

            // Hide the arrow before the play triggers a hand rebuild, then play on this slot.
            CardButton.DisarmCurrent();
            PlayCardOnEnemy(armed);
        }

        /// <summary>False once the enemy is defeated; a card can't be aimed at it.</summary>
        public bool IsTargetable =>
            _battleManager != null
            && _enemyIndex < _battleManager.Enemies.Count
            && !_battleManager.Enemies[_enemyIndex].IsDefeated;

        /// <summary>The living enemy in this slot, or null.</summary>
        public EnemyController Enemy => IsTargetable ? _battleManager.Enemies[_enemyIndex] : null;

        /// <summary>Shows the targeting highlight when the arrow enters this slot during targeting mode.</summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (CardButton.IsTargeting)
                SetTargeted(true);
        }

        /// <summary>Hides the targeting highlight and clears this slot as the target when the cursor leaves.</summary>
        public void OnPointerExit(PointerEventData eventData) => SetTargeted(false);

        /// <summary>
        /// Makes this slot the arrow's target (highlight on) or drops it (highlight off). Pointer
        /// hover and gamepad target cycling both go through here.
        /// </summary>
        public void SetTargeted(bool targeted)
        {
            if (targeted)
            {
                if (TargetedSlot != this)
                    Pop(_posePop, _popSeconds);
                TargetedSlot = this;
                LastTargetedRect = GetComponent<RectTransform>();
                GameLogger.LogVerbose("Card", $"Arrow on enemy slot [{_enemyIndex}]", this);
            }
            else if (TargetedSlot == this)
            {
                GameLogger.LogVerbose("Card", $"Arrow left enemy slot [{_enemyIndex}]", this);
                TargetedSlot = null;
            }
        }

        #endregion

        #region Reading
        public bool CanRead => _data != null && IsTargetable;

        public string ReadName => _data != null ? _data.EnemyName : string.Empty;

        public RectTransform ReadAnchor => (RectTransform)transform;

        public List<(string title, string description)> ReadOut() =>
            FigureReading.Statuses(IsTargetable ? _battleManager.Enemies[_enemyIndex].StatusEffects : null);

        public void SetRead(bool read)
        {
            if (_statusEffectPanel != null)
                _statusEffectPanel.SetExpanded(read);
        }
        #endregion

        #region Poses
        private void Update()
        {
            if (_data == null || enemySprite == null)
                return;
            enemySprite.rectTransform.localScale =
                Vector3.one * (FigureFx.Breath(_breathe, _breathSeconds, _enemyIndex * 0.37f) * (1f + _pop));
            if (Time.time >= _poseUntil)
                ShowPose(RestPose(), _posePop);
        }

        // One figure is outlined at a time: the enemy under the targeting arrow, otherwise whoever a gamepad is reading
        // (which may be the player or the rival), otherwise the focused enemy. The outline sits behind
        // the picture, so it can't be its child: it copies the picture's pose and movement.
        private void LateUpdate()
        {
            if (selectionHighlight == null || enemySprite == null)
                return;
            bool lit =
                TargetedSlot != null ? TargetedSlot == this
                : FigureReading.Current != null ? ReferenceEquals(FigureReading.Current, this)
                : _selected;
            selectionHighlight.enabled = lit && _portraitColor.a > 0f;
            if (!selectionHighlight.enabled)
                return;
            selectionHighlight.sprite = enemySprite.sprite;
            selectionHighlight.rectTransform.anchoredPosition = enemySprite.rectTransform.anchoredPosition;
            selectionHighlight.rectTransform.localScale = enemySprite.rectTransform.localScale;
        }

        // The stance pose; Defend while a Counter is waiting. A Fanatic is loyal whatever its Hostility reads.
        private EnemyPose RestPose()
        {
            if (_intentDisplay?.CurrentMove?.MoveType == EnemyMoveType.Counter)
                return EnemyPose.Defend;
            if (_battleManager == null || _enemyIndex >= _battleManager.Enemies.Count)
                return EnemyPose.Idle;
            var stats = _battleManager.Enemies[_enemyIndex].Stats;
            return stats.IsFanatic || stats.IsReceptive ? EnemyPose.Receptive
                : stats.IsHostile ? EnemyPose.Hostile
                : EnemyPose.Idle;
        }

        // Swaps to a pose: the old one dissolves away on top of the new, which pops up a little and settles.
        private void ShowPose(EnemyPose pose, float pop)
        {
            Sprite sprite = _data != null ? _data.GetPose(pose) : null;
            if (sprite == null || enemySprite == null || enemySprite.sprite == sprite)
                return;
            if (_dissolveSeconds > 0f)
            {
                if (_dissolve == null)
                    _dissolve = FigureFx.Overlay(enemySprite, "Dissolve");
                FigureFx.FadeOut(_dissolve, enemySprite.sprite, _portraitColor, _dissolveSeconds);
            }
            enemySprite.sprite = sprite;
            if (_flashOverlay != null)
                _flashOverlay.sprite = sprite; // a flash under way keeps to the new outline
            Pop(pop, _popSeconds);
        }

        // Swells the figure at once and lets it settle. Update applies it, on top of the breath.
        private void Pop(float amount, float seconds)
        {
            DOTween.Kill(this);
            _pop = amount;
            DOTween.To(() => _pop, v => _pop = v, 0f, seconds).SetEase(Ease.OutBack).SetTarget(this).SetLink(gameObject);
        }

        #endregion

        #region Private
        // Stops any running reaction and puts the portrait back at rest. False with no portrait to move.
        private bool ResetPortrait(out RectTransform rect)
        {
            rect = enemySprite != null ? enemySprite.rectTransform : null;
            if (rect == null || !isActiveAndEnabled)
                return false;
            rect.DOKill(true);
            enemySprite.DOKill(true);
            _flashOverlay?.DOKill(true);
            rect.anchoredPosition = _portraitRest;
            enemySprite.color = _portraitColor;
            return true;
        }

        // Lays a solid silhouette of the pose over it and fades it out. An overlay rather than a multiply:
        // some figures are dark, so a multiplied tint barely shows. A missing portrait gets none.
        private void Flash(Color tint, float duration)
        {
            if (_portraitColor.a <= 0f)
                return;
            if (_flashOverlay == null)
                _flashOverlay = FigureFx.Overlay(enemySprite, "Flash", _silhouette);
            FigureFx.FadeOut(_flashOverlay, enemySprite.sprite, tint, duration).SetEase(Ease.InCubic); // holds, then fades
        }

        private static void PulseTransform(Transform t)
        {
            t.DOKill();
            t.DOPunchScale(Vector3.one * 0.2f, 0.3f, 1, 0f).SetLink(t.gameObject);
        }

        private void TweenFill(Image img, float target)
        {
            if (img == null)
                return;
            DOTween.Kill(img);
            DOTween
                .To(() => img.fillAmount, x => img.fillAmount = x, target, _hostilityBarDuration)
                .SetEase(Ease.OutQuad)
                .SetLink(gameObject);
        }

        #endregion
    }
}
