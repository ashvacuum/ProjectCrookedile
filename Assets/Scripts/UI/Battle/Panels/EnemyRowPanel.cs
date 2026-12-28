using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Owns the enemy row: slot instantiation/pooling and every per-slot event reaction
    /// (intent badges, hostility pulses, defeat teardown, summon spawns, acting signals,
    /// status refreshes, turncoat pulses). Extracted from BattleUI.
    ///
    /// The slots are seats at one shared desk: side by side, no gaps, the desk's ends on the first and last.
    ///
    /// Self-subscribes to enemy events and repaints every slot on
    /// battle changes; <see cref="GetSlotTransform"/> serves VFX aiming.
    /// </summary>
    public class EnemyRowPanel : BattlePanel
    {
        [Header("Enemy Slots")]
        [Tooltip("Parent transform that enemy slot panels are spawned into.")]
        [SerializeField]
        private Transform enemySlotContainer;

        [Tooltip(
            "Width of the enemy row in a boss fight, in canvas units: the gap between the player's figure and the rival's. Other fights keep the container's own width."
        )]
        [SerializeField]
        [Min(0f)]
        private float _faceOffWidth = 780f;

        [Tooltip(
            "How far left the first seat may reach, in canvas units from the middle. The row is centred until it would pass this, then shifts right, so the desk stays clear of the player's figure."
        )]
        [SerializeField]
        private float _leftLimit = -375f;

        private readonly List<EnemySlotUI> _slots = new List<EnemySlotUI>();
        private float _crowdWidth;

        #region Event subscription

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ =>
            {
                BuildSlots();
                if (CardFlyAnimator.Instance != null)
                    CardFlyAnimator.Instance.EnemySlot = GetSlotTransform;
            });
            On<EnemyIntentDeclaredEvent>(OnIntentDeclared);
            On<HostilityChangedEvent>(OnHostilityChanged);
            On<EnemyDefeatedEvent>(OnEnemyDefeated);
            On<EnemySummonedEvent>(OnEnemySummoned);
            On<EnemyActingEvent>(OnEnemyActing);
            On<StatusEffectAppliedEvent>(OnStatusEffectApplied);
            On<EnemyTurncoatEvent>(OnEnemyTurncoat);
            On<DamageDealtEvent>(OnDamageDealt);
            OnLatchMoved(RefreshIntents);
            RefreshOnBattleChanges();
        }

        private void RefreshIntents()
        {
            foreach (var slot in _slots)
                slot?.RefreshIntent();
        }

        private void OnIntentDeclared(EnemyIntentDeclaredEvent evt)
        {
            if (evt.EnemyIndex < _slots.Count)
                _slots[evt.EnemyIndex]?.UpdateIntent(evt.Move);
        }

        private void OnHostilityChanged(HostilityChangedEvent evt)
        {
            // Player hostility (index -1) has no slot; only refresh real enemy slots.
            if (evt.EnemyIndex < 0 || evt.EnemyIndex >= _slots.Count)
                return;
            _slots[evt.EnemyIndex]?.Refresh();
            _slots[evt.EnemyIndex]?.PulseHostility();
            if (evt.NewValue > evt.OldValue)
                _slots[evt.EnemyIndex]?.PlayAngered();
            else if (evt.NewValue < evt.OldValue)
                _slots[evt.EnemyIndex]?.PlayCalmed();
        }

        private void OnDamageDealt(DamageDealtEvent evt)
        {
            if (evt.IsToPlayer || evt.Amount <= 0)
                return;
            if (evt.TargetEnemyIndex < 0 || evt.TargetEnemyIndex >= _slots.Count)
                return;
            _slots[evt.TargetEnemyIndex]?.PlayHit(evt.Amount);
        }

        private void OnEnemyDefeated(EnemyDefeatedEvent evt)
        {
            if (evt.EnemyIndex >= _slots.Count)
                return;

            var slot = _slots[evt.EnemyIndex];
            if (slot == null)
                return;

            if (BattlePoolManager.Instance != null)
                BattlePoolManager.Instance.ReturnSlot(slot);
            else
                Destroy(slot.gameObject);

            _slots[evt.EnemyIndex] = null;
            LayoutSeats();
        }

        private void OnEnemySummoned(EnemySummonedEvent evt) => AddSlot(evt.EnemyIndex);

        private void OnEnemyActing(EnemyActingEvent evt)
        {
            if (evt.EnemyIndex >= _slots.Count)
                return;
            _slots[evt.EnemyIndex]?.PulseIntent();
            _slots[evt.EnemyIndex]?.ClearIntent();
            _slots[evt.EnemyIndex]?.PlayMove(evt.Move);
        }

        private void OnStatusEffectApplied(StatusEffectAppliedEvent evt)
        {
            // A player status changes what every enemy's attack would do to them.
            if (evt.IsToPlayer)
            {
                RefreshIntents();
                return;
            }
            if (evt.EnemyIndex < 0 || evt.EnemyIndex >= _slots.Count)
                return;

            _slots[evt.EnemyIndex]?.Refresh();
            _slots[evt.EnemyIndex]?.RefreshIntent();

            // Stunning an enemy neutralises its turn — clear the intent immediately so the
            // player sees the threat is handled rather than a move that will never fire.
            if (evt.Behavior is StunnedStatus && evt.Stacks > 0)
                _slots[evt.EnemyIndex]?.ClearIntent();
        }

        private void OnEnemyTurncoat(EnemyTurncoatEvent evt)
        {
            if (evt.EnemyIndex < 0 || evt.EnemyIndex >= _slots.Count)
                return;
            _slots[evt.EnemyIndex]?.Refresh();
            _slots[evt.EnemyIndex]?.PulseHostility();
        }

        #endregion

        #region Public API

        /// <summary>Slots by enemy index; an entry is null once that enemy is defeated.</summary>
        public IReadOnlyList<EnemySlotUI> Slots => _slots;

        /// <summary>Refreshes every slot.</summary>
        protected override void Refresh()
        {
            if (Battle == null)
                return;
            foreach (var slot in _slots)
                slot?.Refresh();
        }

        /// <summary>
        /// RectTransform of the slot at <paramref name="index"/>, or null when out of range
        /// or torn down. Used by BattleFeedbackController to aim VFX at enemy panels.
        /// </summary>
        public RectTransform GetSlotTransform(int index)
        {
            if (index < 0 || index >= _slots.Count || _slots[index] == null)
                return null;
            return _slots[index].GetComponent<RectTransform>();
        }

        /// <summary>The enemy's figure in the slot at <paramref name="index"/>, or null as above: what moves when it attacks or flinches.</summary>
        public RectTransform GetFigure(int index) =>
            index < 0 || index >= _slots.Count || _slots[index] == null ? null : _slots[index].Figure;

        #endregion

        #region Slot lifecycle

        private void BuildSlots()
        {
            // Return all current slots to the pool.
            foreach (var slot in _slots)
                if (slot != null)
                    BattlePoolManager.Instance?.ReturnSlot(slot);

            _slots.Clear();

            if (enemySlotContainer == null || Battle == null)
                return;

            for (int i = 0; i < Battle.Enemies.Count; i++)
                SpawnSlot(i);
            FitRow();
        }

        private void AddSlot(int index)
        {
            if (enemySlotContainer == null || Battle == null)
                return;
            if (index >= Battle.Enemies.Count)
                return;
            SpawnSlot(index);
            LayoutSeats();
            if (index < _slots.Count)
                _slots[index]?.PlayRise();
        }

        /// <summary>
        /// A boss fight is a face-off, player on the left and rival on the right, so the row narrows to the gap
        /// between the two figures. Every other fight gives the crowd its full width.
        /// </summary>
        private void FitRow()
        {
            var row = (RectTransform)enemySlotContainer;
            if (_crowdWidth <= 0f)
                _crowdWidth = row.sizeDelta.x;
            row.sizeDelta = new Vector2(
                Battle.Boss != null ? _faceOffWidth : _crowdWidth,
                row.sizeDelta.y
            );
            LayoutSeats();
        }

        // Seats every living enemy side by side: full-width seats while they fit, narrower ones when they don't.
        private void LayoutSeats()
        {
            var seats = _slots.FindAll(s => s != null);
            if (seats.Count == 0)
                return;
            var row = (RectTransform)enemySlotContainer;
            float width = Mathf.Min(seats[0].SeatWidth, row.sizeDelta.x / seats.Count);
            for (int i = 0; i < seats.Count; i++)
                seats[i].SetSeat(width, i == 0, i == seats.Count - 1);
            row.anchoredPosition = new Vector2(
                Mathf.Max(0f, _leftLimit + width * seats.Count * 0.5f),
                row.anchoredPosition.y
            );
        }

        private void SpawnSlot(int index)
        {
            EnemySlotUI slot = BattlePoolManager.Instance?.RentSlot(enemySlotContainer);
            if (slot == null)
            {
                GameLogger.LogWarning(
                    "EnemyRow",
                    "BattlePoolManager missing — the pool is REQUIRED, enemy slot not spawned"
                );
                return;
            }

            slot.Initialize(index, Battle, Battle.Enemies[index].EnemyData);
            _slots.Add(slot);
        }

        #endregion
    }
}
