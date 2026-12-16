using Crookedile.Gameplay.Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// UI panel representing the player character in battle.
    /// Displays the player's AP and active buff/debuff icons.
    /// Support/Denial are session-level and shown on OpinionMeterUI, not here.
    ///
    /// Provides <see cref="SlotRect"/> as a stable <see cref="RectTransform"/> anchor
    /// so VFXManager and FloatingTextManager can position effects at the player's on-screen location.
    ///
    /// Self-wiring: takes its portrait from <see cref="BattleStartedEvent"/> and repaints from
    /// <see cref="BattlePanel.Battle"/> whenever battle state changes.
    /// </summary>
    public class PlayerSlotUI : BattlePanel
    {
        [Header("Display")]
        [Tooltip("Character portrait image for the active player origin.")]
        [SerializeField]
        private Image _portrait;

        [SerializeField]
        private TMP_Text _apText;

        [SerializeField]
        private StatusEffectPanelUI _statusEffectPanel;

        [Tooltip(
            "Mirror the portrait. Origin art is drawn facing left; mirrored, the player faces the crowd on the right."
        )]
        [SerializeField]
        private bool _mirrorPortrait = true;

        [Header("Plate")]
        [Tooltip("Optional: the round face in the top-left player plate (the origin's Icon).")]
        [SerializeField]
        private Image _plateFace;

        [Tooltip("Optional: the player plate's name banner (the origin's display name).")]
        [SerializeField]
        private TMP_Text _plateName;

        [Header("Hit reaction")]
        [Tooltip("Pixels the portrait is knocked back (away from the enemies) by a push that lands.")]
        [SerializeField]
        private float _hitKnockback = 26f;

        [Tooltip("Shake strength in pixels for a 1-Opinion push; grows with the push up to the max.")]
        [SerializeField]
        private float _hitShakePerOpinion = 2f;

        [Tooltip("Shake strength cap in pixels.")]
        [SerializeField]
        private float _hitShakeMax = 24f;

        [Tooltip("Times the portrait blinks out on a push that lands, like taking damage. 0 = no blink.")]
        [SerializeField]
        private int _hitBlinks = 3;

        [Tooltip("Seconds the whole reaction lasts.")]
        [SerializeField]
        private float _hitDuration = 0.45f;

        [Tooltip("Shake strength in pixels when Support absorbs the whole push.")]
        [SerializeField]
        private float _blockedShake = 6f;

        private Vector2 _portraitRest;
        private Color _portraitColor = Color.white;

        /// <summary>
        /// The root RectTransform of this slot.
        /// Used by VFXManager and FloatingTextManager as the spawn anchor for effects targeted at the player.
        /// </summary>
        public RectTransform SlotRect => (RectTransform)transform;

        private void OnEnable()
        {
            On<BattleStartedEvent>(OnBattleStarted);
            On<ActionPointsChangedEvent>(evt =>
            {
                if (evt.IsPlayer)
                    QueueRefresh();
            });
            On<DamageDealtEvent>(OnPushed);
            RefreshOnBattleChanges();
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            Sprite face = evt.Setup.GetPlayerIcon();
            if (_plateFace != null && face != null)
                _plateFace.sprite = face;
            if (_plateName != null)
                _plateName.SetText(evt.Setup.GetPlayerName());
            Sprite portrait = evt.Setup.GetPlayerPortrait();
            if (_portrait != null && portrait != null)
                _portrait.sprite = portrait;
            if (_portrait == null)
                return;
            var rect = _portrait.rectTransform;
            var scale = rect.localScale;
            scale.x = Mathf.Abs(scale.x) * (_mirrorPortrait ? -1f : 1f);
            rect.localScale = scale;
            _portraitRest = rect.anchoredPosition;
            _portraitColor = _portrait.color;
        }

        /// <summary>
        /// An enemy push reached the meter: the player is knocked back, shakes and blinks out, harder for bigger
        /// pushes. A push Support absorbed whole only jolts them.
        /// </summary>
        private void OnPushed(DamageDealtEvent evt)
        {
            if (!evt.IsToPlayer || _portrait == null || !isActiveAndEnabled)
                return;
            if (evt.Applied <= 0 && evt.Absorbed <= 0)
                return;
            var rect = _portrait.rectTransform;
            rect.DOKill(true);
            _portrait.DOKill(true);
            rect.anchoredPosition = _portraitRest;
            _portrait.color = _portraitColor;

            if (evt.Applied <= 0)
            {
                rect.DOShakeAnchorPos(_hitDuration * 0.6f, new Vector2(_blockedShake, 0f), 18, 90f, false, true)
                    .SetLink(gameObject);
                return;
            }

            float shake = Mathf.Min(_hitShakeMax, Mathf.Max(1, evt.Applied) * _hitShakePerOpinion);
            DOTween
                .Sequence()
                .SetTarget(rect)
                .SetLink(gameObject)
                .Append(rect.DOAnchorPos(_portraitRest + Vector2.left * _hitKnockback, _hitDuration * 0.2f).SetEase(Ease.OutQuad))
                .Append(rect.DOShakeAnchorPos(_hitDuration * 0.5f, new Vector2(shake, shake * 0.35f), 24, 90f, false, false))
                .Append(rect.DOAnchorPos(_portraitRest, _hitDuration * 0.3f).SetEase(Ease.OutQuad));
            if (_hitBlinks > 0 && _portraitColor.a > 0f)
                _portrait
                    .DOFade(0.15f, _hitDuration / (_hitBlinks * 2))
                    .SetLoops(_hitBlinks * 2, LoopType.Yoyo)
                    .SetLink(gameObject);
        }

        protected override void Refresh()
        {
            var stats = Battle?.PlayerStats;
            if (stats == null)
                return;

            if (_apText != null)
                _apText.SetText(stats.CurrentActionPoints.ToString()); // the pips under the draw pile show out of how many

            _statusEffectPanel?.Refresh(Battle.PlayerStatusEffects);
        }
    }
}
