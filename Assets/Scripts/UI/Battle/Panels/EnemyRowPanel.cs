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
    /// Self-subscribes to enemy events and repaints every slot (stats + focus highlight) on
    /// battle changes; <see cref="GetSlotTransform"/> serves VFX aiming.
    /// </summary>
    public class EnemyRowPanel : BattlePanel
    {
        [Header("Enemy Slots")]
        [Tooltip("Parent transform that enemy slot panels are spawned into.")]
        [SerializeField]
        private Transform enemySlotContainer;
        private readonly List<EnemySlotUI> _slots = new List<EnemySlotUI>();

        // The rival's podium; it lives outside this panel until a boss fight pulls it into the row.
        private BossPanel _bossPanel;

        #region Event subscription

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => BuildSlots());
            On<EnemyIntentDeclaredEvent>(OnIntentDeclared);
            On<HostilityChangedEvent>(OnHostilityChanged);
            On<EnemyDefeatedEvent>(OnEnemyDefeated);
            On<EnemySummonedEvent>(OnEnemySummoned);
            On<EnemyActingEvent>(OnEnemyActing);
            On<StatusEffectAppliedEvent>(OnStatusEffectApplied);
            On<EnemyTurncoatEvent>(OnEnemyTurncoat);
            On<DamageDealtEvent>(OnDamageDealt);
            RefreshOnBattleChanges();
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
            PlaceBoss();
        }

        private void OnEnemySummoned(EnemySummonedEvent evt) => AddSlot(evt.EnemyIndex);

        private void OnEnemyActing(EnemyActingEvent evt)
        {
            if (evt.EnemyIndex >= _slots.Count)
                return;
            _slots[evt.EnemyIndex]?.PulseIntent();
            _slots[evt.EnemyIndex]?.ClearIntent();
        }

        private void OnStatusEffectApplied(StatusEffectAppliedEvent evt)
        {
            // A player status changes what every enemy's attack would do to them.
            if (evt.IsToPlayer)
            {
                foreach (var s in _slots)
                    s?.RefreshIntent();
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

        /// <summary>Refreshes every slot and applies the focus highlight.</summary>
        protected override void Refresh()
        {
            if (Battle == null)
                return;
            int focusedEnemyIndex = Battle.FocusedEnemyIndex;
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i]?.Refresh();
                _slots[i]?.SetSelected(i == focusedEnemyIndex);
            }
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
            PlaceBoss();
        }

        private void AddSlot(int index)
        {
            if (enemySlotContainer == null || Battle == null)
                return;
            if (index >= Battle.Enemies.Count)
                return;
            SpawnSlot(index);
            PlaceBoss();
        }

        /// <summary>
        /// A boss fight puts the rival's podium in the middle of the row, half the living
        /// audience on each side (the extra one on the left when odd).
        /// </summary>
        private void PlaceBoss()
        {
            if (Battle?.Boss == null || enemySlotContainer == null)
                return;
            if (_bossPanel == null)
                _bossPanel = FindFirstObjectByType<BossPanel>(FindObjectsInactive.Include);
            if (_bossPanel == null)
                return;

            var podium = _bossPanel.transform;
            if (podium.parent != enemySlotContainer)
                podium.SetParent(enemySlotContainer, false);

            int living = 0;
            foreach (var slot in _slots)
                if (slot != null)
                    living++;
            int before = (living + 1) / 2;
            // Index among the other children, which is the podium's index once moved there.
            int index = 0;
            foreach (Transform child in enemySlotContainer)
            {
                if (before == 0)
                    break;
                if (child == podium)
                    continue;
                index++;
                if (child.gameObject.activeSelf)
                    before--;
            }
            podium.SetSiblingIndex(index);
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
