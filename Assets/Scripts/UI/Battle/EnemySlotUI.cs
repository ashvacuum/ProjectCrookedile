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
    /// Clicking the panel focuses this enemy as the player's target.
    ///
    /// Spawned at runtime by BattleUI.BuildEnemySlots() for each enemy in the battle.
    /// Designed to be used as a prefab: assign text/button/image references in the Inspector.
    /// </summary>
    [Debuggable("Card", LogLevel.Info)]
    public class EnemySlotUI
        : MonoBehaviour,
            IPointerEnterHandler,
            IPointerExitHandler,
            IPointerClickHandler
    {
        [Header("Display")]
        [SerializeField]
        private TMP_Text nameText;

        [SerializeField]
        private Image enemySprite;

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

        [Header("Reactions")]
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

        [SerializeField]
        private Image selectionHighlight;

        [SerializeField]
        private Image dragDropHighlight;

        [SerializeField]
        private GameObject defeatedOverlay;

        private int _enemyIndex;
        private BattleManager _battleManager;

        // The portrait's rest pose and colour, restored before each reaction so tweens never drift.
        private Vector2 _portraitRest;
        private Color _portraitColor = Color.white;
        private Image _flashOverlay;

        /// <summary>The enemy slot currently targeted by the card targeting arrow, or null.</summary>
        public static EnemySlotUI TargetedSlot { get; private set; }

        /// <summary>
        /// The RectTransform of the most recently targeted or hovered enemy slot.
        /// Set on pointer-enter during targeting and on PlayCardOnEnemy.
        /// Read by BattleManager to position VFX on the enemy rather than the card.
        /// </summary>
        public static RectTransform LastTargetedRect { get; private set; }

        /// <summary>
        /// Clears the targeted slot and removes its drag-drop highlight.
        /// Called by <c>CardButton.ExitTargetingMode</c>.
        /// </summary>
        public static void ClearTargetedSlot()
        {
            if (TargetedSlot != null && TargetedSlot.dragDropHighlight != null)
                TargetedSlot.dragDropHighlight.enabled = false;
            TargetedSlot = null;
        }

        #region Initialization
        /// <summary>
        /// Called by BattleUI when spawning this slot. Must be called before the first frame.
        /// </summary>
        public void Initialize(int index, BattleManager manager, EnemyData enemyData)
        {
            _enemyIndex = index;
            _battleManager = manager;

            if (defeatedOverlay != null)
                defeatedOverlay.SetActive(false);
            if (selectionHighlight != null)
                selectionHighlight.enabled = false;
            if (dragDropHighlight != null)
                dragDropHighlight.enabled = false;

            // A pooled slot may come back from MarkDefeated: everything it hid shows again.
            if (nameText != null)
            {
                nameText.gameObject.SetActive(true);
                nameText.alpha = 1f;
            }
            if (_stanceBackground != null)
                _stanceBackground.gameObject.SetActive(true);
            else if (_stanceText != null)
                _stanceText.gameObject.SetActive(true);
            if (_intentDisplay != null)
                _intentDisplay.gameObject.SetActive(true);

            _intentDisplay?.ShowIntent(null); // hidden until intent is declared

            _statusEffectPanel?.Clear(); // reset any icons left over from a previously pooled slot
            _currentStanceLabel = null; // first Refresh writes the badge without animating it
            Refresh();

            if (enemySprite != null)
            {
                var rect = enemySprite.rectTransform;
                rect.DOKill();
                enemySprite.DOKill();
                rect.localScale = Vector3.one;
                enemySprite.sprite = enemyData.Portrait;
                // No portrait: transparent, not disabled, so the slot still takes clicks.
                _portraitColor = enemyData.Portrait != null ? Color.white : Color.clear;
                enemySprite.color = _portraitColor;
                _portraitRest = rect.anchoredPosition;
            }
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
        public void SetSelected(bool selected)
        {
            if (selectionHighlight != null)
                selectionHighlight.enabled = selected;
        }

        /// <summary>
        /// Shows the defeated overlay and disables the select button.
        /// Called when this enemy is removed from active combat.
        /// </summary>
        public void MarkDefeated()
        {
            // Hide all live display elements
            if (nameText != null)
                nameText.gameObject.SetActive(false);

            if (_stanceBackground != null)
                _stanceBackground.gameObject.SetActive(false);
            else if (_stanceText != null)
                _stanceText.gameObject.SetActive(false);
            if (_intentDisplay != null)
                _intentDisplay.gameObject.SetActive(false);
            if (selectionHighlight != null)
                selectionHighlight.enabled = false;
            if (dragDropHighlight != null)
                dragDropHighlight.enabled = false;

            // Show defeated state
            if (defeatedOverlay != null)
                defeatedOverlay.SetActive(true);
        }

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
            rect.DOPunchScale(Vector3.one * _angerSwell, _angerDuration, 4, 0.5f)
                .SetLink(gameObject);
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
            if (dragDropHighlight != null)
                dragDropHighlight.enabled = targeted;
            if (targeted)
            {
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
            rect.localScale = Vector3.one;
            enemySprite.color = _portraitColor;
            return true;
        }

        // Lays a solid colour over the portrait and fades it out. An overlay rather than a multiply:
        // the portraits are dark, so a multiplied tint barely shows. A missing portrait gets none.
        private void Flash(Color tint, float duration)
        {
            if (_portraitColor.a <= 0f)
                return;
            if (_flashOverlay == null)
            {
                var go = new GameObject("Flash", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(enemySprite.rectTransform, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                _flashOverlay = go.GetComponent<Image>();
                _flashOverlay.raycastTarget = false;
            }
            _flashOverlay.color = tint;
            _flashOverlay.DOFade(0f, duration).SetEase(Ease.InCubic).SetLink(gameObject); // holds, then fades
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
