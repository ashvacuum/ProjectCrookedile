using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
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
    /// The portrait is the origin's VN pose set when it has one (<see cref="PlayerPoses"/>): Idle at rest, Worried at
    /// rest while Opinion is low, and a pose held briefly for each card played, push
    /// taken and enemy won over, then Win or Lose for good when the battle ends. Poses dissolve into one another like a
    /// visual novel's sprite swaps, with a small pop in size, and the figure breathes at rest. A push of at least the big-push size, either way, is a courtroom-drama
    /// beat: <see cref="ScreenImpact"/> shakes and flashes the screen and the Attack or Hit pose is held longer.
    ///
    /// Self-wiring: takes its portrait from <see cref="BattleStartedEvent"/> and repaints from
    /// <see cref="BattlePanel.Battle"/> whenever battle state changes.
    /// </summary>
    public class PlayerSlotUI : BattlePanel, IReadableFigure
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
            "Mirror the portrait. Off for pose art, which tools/pose_cut.py makes face right, toward the crowd; on only for art drawn facing left."
        )]
        [SerializeField]
        private bool _mirrorPortrait;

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

        [Header("Poses")]
        [Tooltip("Seconds a card's pose (Talk, Attack, Persuade) is held before the figure returns to rest.")]
        [SerializeField]
        [Min(0f)]
        private float _cardPoseSeconds = 1.2f;

        [Tooltip("Seconds the Hit pose is held after a push lands.")]
        [SerializeField]
        [Min(0f)]
        private float _hitPoseSeconds = 0.7f;

        [Tooltip("Seconds the Smug pose is held after an enemy turns receptive or is converted.")]
        [SerializeField]
        [Min(0f)]
        private float _smugPoseSeconds = 1.4f;

        [Tooltip("Share of the Opinion Meter below which the resting pose is Worried instead of Idle.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _worriedBelow = 0.25f;

        [Tooltip("Seconds one pose dissolves into the next, as a visual novel swaps sprites. 0 = cut.")]
        [SerializeField]
        [Min(0f)]
        private float _dissolveSeconds = 0.25f;

        [Tooltip("How much the figure swells on each breath at rest, as a share of its size. 0 = still.")]
        [SerializeField]
        [Range(0f, 0.05f)]
        private float _breathe = 0.008f;

        [Tooltip("Seconds one breath takes, in and out.")]
        [SerializeField]
        [Min(0.1f)]
        private float _breathSeconds = 3.5f;

        [Tooltip("How much the figure pops up in size when its pose changes, as a share of its size, settling back. 0 = none.")]
        [SerializeField]
        [Range(0f, 0.2f)]
        private float _posePop = 0.035f;

        [Tooltip("Seconds a pose-change pop takes to settle.")]
        [SerializeField]
        [Min(0f)]
        private float _popSeconds = 0.3f;

        [Header("Big moments")]
        [Tooltip("Opinion a single push must move, either way, to set off a courtroom-drama impact: screen shake, flash and a held pose.")]
        [SerializeField]
        [Min(1)]
        private int _bigPush = 20;

        [Tooltip("Screen shake strength at the start of an impact, in pixels of a 1080-high screen.")]
        [SerializeField]
        [Min(0f)]
        private float _impactShake = 22f;

        [Tooltip("Seconds an impact's shake takes to settle.")]
        [SerializeField]
        [Min(0f)]
        private float _impactSeconds = 0.45f;

        [Tooltip("Opacity the impact's white flash starts at. 0 = no flash.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _impactFlash = 0.55f;

        [Tooltip("Seconds the Attack or Hit pose is held after an impact.")]
        [SerializeField]
        [Min(0f)]
        private float _impactPoseSeconds = 1.6f;

        [Tooltip("Height of the face in the figure's rect, 0 = feet, 1 = top. The loading iris opens on the battle from here.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _faceHeight = 0.85f;

        private PlayerPoses _poses;
        private PlayerPoses _originPoses;
        private Image _dissolve;
        private float _poseUntil;
        private bool _battleOver;
        private float _pop;
        private Vector3 _portraitScale = Vector3.one;

        private Vector2 _portraitRest;
        private Color _portraitColor = Color.white;

        private Image _outline;
        private PolicyTrayUI _policies;

        /// <summary>
        /// The root RectTransform of this slot.
        /// Used by VFXManager and FloatingTextManager as the spawn anchor for effects targeted at the player.
        /// </summary>
        public RectTransform SlotRect => (RectTransform)transform;

        #region Reading
        public bool CanRead => Battle != null && Battle.PlayerStatusEffects != null;

        public string ReadName { get; private set; } = string.Empty;

        public RectTransform ReadAnchor => SlotRect;

        /// <summary>Policies in play, then statuses: the order of the chips in the row.</summary>
        public List<(string title, string description)> ReadOut()
        {
            var entries = FigureReading.Statuses(Battle?.PlayerStatusEffects);
            if (_policies == null)
                _policies = GetComponentInChildren<PolicyTrayUI>();
            if (_policies != null)
                entries.InsertRange(0, _policies.ReadOut());
            return entries;
        }

        public void SetRead(bool read)
        {
            if (_statusEffectPanel != null)
                _statusEffectPanel.SetExpanded(read);
        }
        #endregion

        private void OnEnable()
        {
            On<BattleStartedEvent>(OnBattleStarted);
            On<ActionPointsChangedEvent>(evt =>
            {
                if (evt.IsPlayer)
                    QueueRefresh();
            });
            On<DamageDealtEvent>(OnPushed);
            On<DamageDealtEvent>(evt =>
            {
                if (evt.Applied < _bigPush || !isActiveAndEnabled)
                    return;
                ScreenImpact.Play(_impactShake, _impactSeconds, _impactFlash);
                Hold(evt.IsToPlayer ? PlayerPose.Hit : PlayerPose.Attack, _impactPoseSeconds);
            });
            On<CardPlayedEvent>(evt =>
            {
                if (evt.IsPlayer && evt.Card != null)
                    Hold(CardPose(evt.Card.CardType), _cardPoseSeconds);
            });
            On<EnemyBecameReceptiveEvent>(_ => Hold(PlayerPose.Smug, _smugPoseSeconds));
            On<EnemyConvertedEvent>(_ => Hold(PlayerPose.Smug, _smugPoseSeconds));
            On<BattleEndedEvent>(evt =>
            {
                Show(evt.Result != null && evt.Result.isVictory ? PlayerPose.Win : PlayerPose.Lose, _dissolveSeconds);
                _battleOver = true;
            });
            RefreshOnBattleChanges();
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            Sprite face = evt.Setup.GetPlayerIcon();
            if (_plateFace != null && face != null)
                _plateFace.sprite = face;
            ReadName = evt.Setup.GetPlayerName();
            if (_plateName != null)
                _plateName.SetText(ReadName);
            _originPoses = evt.Setup.GetPlayerPoses();
            _poses = _originPoses;
            if (_poses?.Idle == null)
                _poses = null;
            _battleOver = false;
            _poseUntil = 0f;
            // ponytail: the Character rect is sized for the pose canvas (1100x1640); an origin without poses shows its
            // Portrait in that rect slightly off. Give every origin poses, or a rect per art kind if one must go without.
            Sprite portrait = _poses != null ? _poses.Idle : evt.Setup.GetPlayerPortrait();
            if (_portrait != null && portrait != null)
                _portrait.sprite = portrait;
            if (_portrait == null)
                return;
            var rect = _portrait.rectTransform;
            var scale = rect.localScale;
            scale.x = Mathf.Abs(scale.x);
            rect.localScale = scale;
            _portraitScale = scale;
            _portraitRest = rect.anchoredPosition;
            _portraitColor = _portrait.color;
            LoadingScreen.OpenFrom = FaceOnScreen(rect);
        }

        // Where the figure's face is on screen: centred, near the top of the pose canvas.
        private Vector2 FaceOnScreen(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Vector3 face = Vector3.Lerp(Vector3.Lerp(corners[0], corners[3], 0.5f), Vector3.Lerp(corners[1], corners[2], 0.5f), _faceHeight);
            Canvas canvas = _portrait.canvas != null ? _portrait.canvas.rootCanvas : null;
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(camera, face);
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

            if (evt.Applied > 0)
                Hold(PlayerPose.Hit, _hitPoseSeconds);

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

        private void Update()
        {
            if (_poses == null)
                return;
            Breathe();
            if (_battleOver || Time.time < _poseUntil)
                return;
            var battle = Battle;
            bool low = battle != null && battle.MaxOpinion > 0 && battle.CurrentOpinion < battle.MaxOpinion * _worriedBelow;
            Show(low ? PlayerPose.Worried : PlayerPose.Idle, _dissolveSeconds);
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            FigureFx.ShowOutline(ref _outline, _portrait, ReferenceEquals(FigureReading.Current, this));
        }

        // The figure's scale: a slow breath, times the settling pop of its last pose change.
        private void Breathe()
        {
            if (_portrait == null)
                return;
            float k = FigureFx.Breath(_breathe, _breathSeconds) * (1f + _pop);
            _portrait.rectTransform.localScale = new Vector3(_portraitScale.x * k, _portraitScale.y * k, _portraitScale.z);
        }

        private static PlayerPose CardPose(CardType type) =>
            type switch
            {
                CardType.Pressure or CardType.Heckle => PlayerPose.Attack,
                CardType.Policy => PlayerPose.Persuade,
                _ => PlayerPose.Talk,
            };

        /// <summary>Shows a pose and keeps it up for a while before the figure returns to rest.</summary>
        private void Hold(PlayerPose pose, float seconds)
        {
            if (_poses == null || _battleOver)
                return;
            Show(pose, _dissolveSeconds);
            _poseUntil = Time.time + seconds;
        }

        /// <summary>
        /// Swaps to a pose. With a dissolve, a copy of the old pose on top of the figure fades out over the new one, so
        /// the change reads as a visual-novel sprite swap rather than a jump; it rides on the figure through hit shakes.
        /// </summary>
        private void Show(PlayerPose pose, float dissolve)
        {
            bool turned = false;
            if (_portrait != null)
            {
                bool mirror = _mirrorPortrait ^ (_originPoses?.IsMirrored(pose) ?? false);
                var scale = _portraitScale;
                scale.x = Mathf.Abs(scale.x) * (mirror ? -1f : 1f);
                turned = scale.x != _portraitScale.x;
                _portraitScale = scale;
            }

            Sprite sprite = _poses?.Get(pose);
            if (sprite == null || _portrait == null || _portrait.sprite == sprite)
                return;
            if (dissolve > 0f && _portrait.sprite != null)
            {
                if (_dissolve == null)
                    _dissolve = FigureFx.Overlay(_portrait, "Dissolve");
                // The copy rides on the figure's scale; when the new pose faces the other way, it keeps the old facing.
                _dissolve.rectTransform.localScale = new Vector3(turned ? -1f : 1f, 1f, 1f);
                FigureFx.FadeOut(_dissolve, _portrait.sprite, _portraitColor, dissolve);
            }
            _portrait.sprite = sprite;
            if (_posePop > 0f && _popSeconds > 0f)
            {
                DOTween.Kill(this);
                _pop = _posePop;
                DOTween.To(() => _pop, v => _pop = v, 0f, _popSeconds).SetEase(Ease.OutBack).SetTarget(this).SetLink(gameObject);
            }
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
