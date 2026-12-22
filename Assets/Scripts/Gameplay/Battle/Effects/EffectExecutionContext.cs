using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Runtime context for a single card play or enemy move.
    /// Passed to every <see cref="BattleEffect.Execute"/> call so effects can resolve
    /// targets, read battle state, and accumulate results for triggered effects.
    ///
    /// Created once per card/move by <see cref="EffectResolver.CreateContext"/>.
    /// Carries all dependencies and accumulated state for effect resolution.
    /// </summary>
    public class EffectExecutionContext
    {
        #region Identities
        /// <summary>
        /// The effect caster — player's BattleStats for player cards;
        /// focused enemy's BattleStats for enemy moves.
        /// </summary>
        public BattleStats Caster { get; }

        /// <summary>
        /// The primary target — focused enemy for player cards; player for enemy moves.
        /// </summary>
        public BattleStats Target { get; }

        /// <summary>
        /// Always the player's BattleStats regardless of card direction.
        /// Used for multi-target resolution and <c>IsToPlayer</c> checks in events.
        /// </summary>
        public BattleStats PlayerStats { get; }

        /// <summary>True for player cards; false for enemy moves.</summary>
        public bool IsPlayerCard { get; }
        public bool IsBossMove { get; }

        #endregion

        #region Services / dependencies
        /// <summary>
        /// The player's deck — the only deck in the game, so this is the target of all card
        /// manipulation regardless of caster. Enemy moves use it too (e.g. shuffling a curse into
        /// the player's deck, forcing a discard). Only null in test harnesses with no deck;
        /// effects still guard against null and return early.
        /// </summary>
        public DeckManager Deck { get; }

        /// <summary>All battle enemies — used for multi-target resolution.</summary>
        public IReadOnlyList<EnemyController> AllEnemies { get; }

        /// <summary>
        /// The active BattleManager — used by effects that operate on session-level stats
        /// (Support, Denial, Opinion) rather than per-combatant stats.
        /// </summary>
        public BattleManager BattleManager { get; }

        /// <summary>Status manager for the caster.</summary>
        public StatusEffectManager CasterStatusEffects { get; }

        /// <summary>Status manager for the primary target.</summary>
        public StatusEffectManager TargetStatusEffects { get; }

        /// <summary>Always the player's StatusEffectManager (direction-independent).</summary>
        public StatusEffectManager PlayerStatusEffects { get; }
        private readonly IReadOnlyDictionary<TargetType, int> _fixedAudienceTargets;

        #endregion

        #region Attacker metadata
        /// <summary>Display name of the attacker — "Player" or an enemy name.</summary>
        internal string AttackerName { get; }

        /// <summary>
        /// Enemy index of the attacker, or −1 if the player is attacking.
        /// Used by <see cref="DamageDealtEvent"/> for floating-text positioning.
        /// </summary>
        internal int AttackerEnemyIndex { get; }

        #endregion

        #region Accumulated results (mutable during resolution)
        /// <summary>Total opinion-meter pressure applied by this card's effects.</summary>
        public int LastDamageDealt { get; set; }
        public int SwayMultiplier { get; set; } = 1;

        /// <summary>Total Opinion raised directly by this card's effects.</summary>
        public int LastHealAmount { get; set; }

        /// <summary>Total Support gained by this card's effects.</summary>
        public int LastSupportGained { get; set; }

        /// <summary>Total Support lost by this card's effects.</summary>
        public int LastSupportLost { get; set; }

        /// <summary>True if any target was defeated during this card's resolution.</summary>
        public bool LastTargetDied { get; set; }

        /// <summary>Hostility actually added by this card's effects (post Fanatic/Devotion/Ward).</summary>
        public int LastHostilityGained { get; set; }

        /// <summary>Hostility actually removed by this card's effects (post Hardened/Ward).</summary>
        public int LastHostilityLost { get; set; }

        /// <summary>
        /// For passive dispatches on an enemy push: the Opinion it took off the meter after
        /// Support absorbed what it could. Set by PassiveResolver.
        /// </summary>
        public int LastDamageTaken { get; set; }

        /// <summary>Enemies this card's effects pushed from non-Receptive into Receptive.</summary>
        public int TurnedReceptive { get; set; }

        /// <summary>Enemies this card's effects pushed into Hostile (Callout's Glamour payoff).</summary>
        public int TurnedHostile { get; set; }

        /// <summary>Raises <paramref name="stats"/>' Hostility and counts a flip into Hostile.</summary>
        public int GainHostilityCounted(BattleStats stats, int amount)
        {
            bool wasHostile = stats.IsHostile;
            int gained = stats.GainHostility(amount);
            if (!wasHostile && stats.IsHostile)
                TurnedHostile++;
            LastHostilityGained += gained;
            return gained;
        }

        /// <summary>
        /// For passive dispatches: the card the triggering event names (played, resolved or
        /// replayed), or null when the event names no card. Set by PassiveResolver.
        /// </summary>
        public CardData TriggeringCard { get; set; }

        /// <summary>
        /// Set by <see cref="ExhaustThisCardEffect"/> so <c>BattleManager</c>
        /// can move the card from the discard pile to the exhaust pile after all effects resolve.
        /// </summary>
        public bool ShouldExhaust { get; set; }

        /// <summary>
        /// The card these effects are printed on: the played card during card resolution
        /// (set by EffectResolver), or the passive's owning card during card-sourced passive
        /// dispatches (set by PassiveResolver). Lets effects act on their own card
        /// (CardSelectionMode.ThisCard, <see cref="MoveOwnerCardEffect"/>). Null for enemy
        /// moves and origin/ally passives.
        /// </summary>
        public CardData OwnerCard { get; set; }

        /// <summary>
        /// For passive dispatches: the roster index of the enemy the triggering event happened
        /// to (e.g. who just received the status), or -1 when the event names no enemy.
        /// Resolved by <see cref="TargetType.TriggeringEnemy"/>. Set by PassiveResolver.
        /// </summary>
        public int TriggeringEnemyIndex { get; set; } = -1;

        #endregion

        #region Constructor
        public EffectExecutionContext(
            BattleStats caster,
            BattleStats target,
            BattleStats playerStats,
            bool isPlayerCard,
            DeckManager deck,
            IReadOnlyList<EnemyController> allEnemies,
            StatusEffectManager casterStatusEffects,
            StatusEffectManager targetStatusEffects,
            StatusEffectManager playerStatusEffects,
            BattleManager battleManager = null,
            string attackerName = "Player",
            int attackerEnemyIndex = -1,
            IReadOnlyDictionary<TargetType, int> fixedAudienceTargets = null,
            bool isBossMove = false
        )
        {
            Caster = caster;
            Target = target;
            PlayerStats = playerStats;
            IsPlayerCard = isPlayerCard;
            Deck = deck;
            AllEnemies = allEnemies;
            CasterStatusEffects = casterStatusEffects;
            TargetStatusEffects = targetStatusEffects;
            PlayerStatusEffects = playerStatusEffects;
            BattleManager = battleManager;
            AttackerName = attackerName;
            AttackerEnemyIndex = attackerEnemyIndex;
            _fixedAudienceTargets = fixedAudienceTargets;
            IsBossMove = isBossMove;
        }

        #endregion

        #region Target resolution
        /// <summary>
        /// Resolves a <see cref="TargetType"/> into a list of (BattleStats, StatusEffectManager) pairs.
        /// Single-target types return 1 element; multi-target types return N (one per living combatant).
        /// Absorbs the logic previously in <c>EffectResolver.ResolveTargetPairs</c>.
        /// </summary>
        public List<(BattleStats stats, StatusEffectManager statusMgr)> GetTargets(
            TargetType targetType
        )
        {
            var pairs = new List<(BattleStats, StatusEffectManager)>();

            if (
                _fixedAudienceTargets != null
                && _fixedAudienceTargets.TryGetValue(targetType, out int fixedIndex)
            )
            {
                AddEnemyAt(pairs, fixedIndex);
                return pairs;
            }

            switch (targetType)
            {
                case TargetType.Self:
                    pairs.Add((Caster, CasterStatusEffects));
                    break;

                case TargetType.Opponent:
                    pairs.Add((Target, TargetStatusEffects));
                    break;

                case TargetType.Random:
                    if (IsPlayerCard)
                    {
                        // Player card: pick a random living enemy
                        if (AllEnemies != null)
                        {
                            var living = new List<(BattleStats, StatusEffectManager)>();
                            foreach (var e in AllEnemies)
                                if (!e.IsDefeated)
                                    living.Add((e.Stats, e.StatusEffects));
                            if (living.Count > 0)
                                pairs.Add(living[BattleRandom.Range(0, living.Count)]);
                        }
                    }
                    else
                    {
                        // Enemy card: always targets the player
                        pairs.Add((Target, TargetStatusEffects));
                    }
                    break;

                case TargetType.All:
                    // Player + every living enemy
                    pairs.Add((PlayerStats, PlayerStatusEffects));
                    if (AllEnemies != null)
                        foreach (var e in AllEnemies)
                            if (!e.IsDefeated)
                                pairs.Add((e.Stats, e.StatusEffects));
                    break;

                case TargetType.AllOpponents:
                    if (IsPlayerCard)
                    {
                        // Hit all living enemies
                        if (AllEnemies != null)
                            foreach (var e in AllEnemies)
                                if (!e.IsDefeated)
                                    pairs.Add((e.Stats, e.StatusEffects));
                    }
                    else
                    {
                        // Enemy card — only one player to target
                        pairs.Add((PlayerStats, PlayerStatusEffects));
                    }
                    break;

                case TargetType.AllAllies:
                    if (!IsPlayerCard)
                    {
                        // Buff all living enemies
                        if (AllEnemies != null)
                            foreach (var e in AllEnemies)
                                if (!e.IsDefeated)
                                    pairs.Add((e.Stats, e.StatusEffects));
                    }
                    else
                    {
                        // Player has no other allies — same as Self
                        pairs.Add((PlayerStats, PlayerStatusEffects));
                    }
                    break;

                case TargetType.Adjacent:
                    // Focused enemy + immediate living neighbours (the player has no row neighbours).
                    if (
                        IsPlayerCard
                        && AllEnemies != null
                        && Target != null
                        && Target.OwnerEnemyIndex >= 0
                    )
                    {
                        int idx = Target.OwnerEnemyIndex;
                        AddEnemyAt(pairs, idx - 1);
                        AddEnemyAt(pairs, idx);
                        AddEnemyAt(pairs, idx + 1);
                    }
                    else if (!IsPlayerCard && AllEnemies != null && AttackerEnemyIndex >= 0)
                    {
                        // Enemy move: the caster and its immediate living neighbours in the row
                        // (e.g. an Amplifier spreading a status to whoever stands beside it).
                        AddEnemyAt(pairs, AttackerEnemyIndex - 1);
                        AddEnemyAt(pairs, AttackerEnemyIndex);
                        AddEnemyAt(pairs, AttackerEnemyIndex + 1);
                    }
                    else
                    {
                        pairs.Add((Target, TargetStatusEffects));
                    }
                    break;

                case TargetType.Neighbours:
                    if (
                        IsPlayerCard
                        && AllEnemies != null
                        && Target != null
                        && Target.OwnerEnemyIndex >= 0
                    )
                    {
                        AddEnemyAt(pairs, Target.OwnerEnemyIndex - 1);
                        AddEnemyAt(pairs, Target.OwnerEnemyIndex + 1);
                    }
                    else if (!IsPlayerCard && AllEnemies != null && AttackerEnemyIndex >= 0)
                    {
                        AddEnemyAt(pairs, AttackerEnemyIndex - 1);
                        AddEnemyAt(pairs, AttackerEnemyIndex + 1);
                    }
                    break;

                case TargetType.AdjacentAllies:
                    // Protector ward: the caster's immediate living neighbours, never the caster
                    // itself (warding yourself would make the Protector un-pacifiable).
                    if (!IsPlayerCard && AllEnemies != null && AttackerEnemyIndex >= 0)
                    {
                        AddEnemyAt(pairs, AttackerEnemyIndex - 1);
                        AddEnemyAt(pairs, AttackerEnemyIndex + 1);
                    }
                    else
                    {
                        // Player has no row neighbours — degrade to Self.
                        pairs.Add((Caster, CasterStatusEffects));
                    }
                    break;

                case TargetType.TriggeringEnemy:
                    // The enemy the triggering passive event happened to. Outside passive
                    // dispatch (or when the event named no enemy) degrade to the focused target
                    // so a mis-authored card still does something sensible.
                    if (
                        AllEnemies != null
                        && TriggeringEnemyIndex >= 0
                        && TriggeringEnemyIndex < AllEnemies.Count
                    )
                        AddEnemyAt(pairs, TriggeringEnemyIndex);
                    else
                        pairs.Add((Target, TargetStatusEffects));
                    break;

                case TargetType.AllHostile:
                    // The hostile dissenters in the crowd (the enemy row), regardless of caster.
                    AddLivingEnemiesWhere(pairs, e => e.Stats.IsHostile);
                    break;

                case TargetType.AllReceptive:
                    // The receptive supporters in the crowd (the enemy row), regardless of caster.
                    AddLivingEnemiesWhere(pairs, e => e.Stats.IsReceptive);
                    break;

                case TargetType.RandomReceptive:
                    // One random receptive enemy (e.g. an enemy Sway converting a supporter).
                    AddRandomEnemyWhere(pairs, e => e.Stats.IsReceptive);
                    break;

                case TargetType.RandomHostile:
                    // One random hostile enemy (e.g. per-Fanatic Silence on a random heckler).
                    AddRandomEnemyWhere(pairs, e => e.Stats.IsHostile);
                    break;

                case TargetType.MostHostile:
                    int most = int.MinValue;
                    if (AllEnemies != null)
                        foreach (var e in AllEnemies)
                            if (!e.IsDefeated && e.Stats.IsHostile)
                                most = Mathf.Max(most, e.Stats.CurrentHostility);
                    AddRandomEnemyWhere(
                        pairs,
                        e => e.Stats.IsHostile && e.Stats.CurrentHostility == most
                    );
                    break;

                default:
                    GameLogger.LogWarning<EffectExecutionContext>(
                        $"Unhandled TargetType {targetType} — falling back to Opponent"
                    );
                    pairs.Add((Target, TargetStatusEffects));
                    break;
            }

            return pairs;
        }

        /// <summary>Adds the living enemy at <paramref name="index"/> (if in range) to the target list.</summary>
        private void AddEnemyAt(List<(BattleStats, StatusEffectManager)> pairs, int index)
        {
            if (AllEnemies == null || index < 0 || index >= AllEnemies.Count)
                return;
            var enemy = AllEnemies[index];
            if (!enemy.IsDefeated)
                pairs.Add((enemy.Stats, enemy.StatusEffects));
        }

        /// <summary>Adds every living enemy matching <paramref name="predicate"/> to the target list.</summary>
        private void AddLivingEnemiesWhere(
            List<(BattleStats, StatusEffectManager)> pairs,
            System.Func<EnemyController, bool> predicate
        )
        {
            if (AllEnemies == null)
                return;
            foreach (var enemy in AllEnemies)
                if (!enemy.IsDefeated && predicate(enemy))
                    pairs.Add((enemy.Stats, enemy.StatusEffects));
        }

        /// <summary>Adds one random living enemy matching <paramref name="predicate"/> (none if no match).</summary>
        private void AddRandomEnemyWhere(
            List<(BattleStats, StatusEffectManager)> pairs,
            System.Func<EnemyController, bool> predicate
        )
        {
            if (AllEnemies == null)
                return;
            var matches = new List<EnemyController>();
            foreach (var enemy in AllEnemies)
                if (!enemy.IsDefeated && predicate(enemy))
                    matches.Add(enemy);
            if (matches.Count == 0)
                return;
            var chosen = matches[BattleRandom.Range(0, matches.Count)];
            pairs.Add((chosen.Stats, chosen.StatusEffects));
        }

        /// <summary>
        /// Looks up the <see cref="StatusEffectManager"/> for any <see cref="BattleStats"/>
        /// in the current battle — needed by multi-target effects to get the right manager
        /// per target, not just for the focused opponent.
        /// </summary>
        public StatusEffectManager GetStatusEffectManager(BattleStats stats)
        {
            if (stats == Caster)
                return CasterStatusEffects;
            if (stats == Target)
                return TargetStatusEffects;

            if (stats == PlayerStats)
                return PlayerStatusEffects;

            if (AllEnemies != null)
                foreach (var enemy in AllEnemies)
                    if (enemy.Stats == stats)
                        return enemy.StatusEffects;

            GameLogger.LogWarning<EffectExecutionContext>(
                "GetStatusEffectManager: unknown BattleStats — returning null"
            );
            return null;
        }

        /// <summary>
        /// Retrieves the integer value indicated by <paramref name="source"/>.
        /// Returns 0 for <see cref="EffectContextValue.FixedAmount"/> — the caller
        /// should use the authored amount on the effect in that case.
        /// </summary>
        public int GetValue(EffectContextValue source) =>
            source switch
            {
                EffectContextValue.LastDamageDealt => LastDamageDealt,
                EffectContextValue.LastHealAmount => LastHealAmount,
                EffectContextValue.LastSupportGained => LastSupportGained,
                EffectContextValue.LastSupportLost => LastSupportLost,
                EffectContextValue.CurrentSupport => BattleManager?.CurrentSupport ?? 0,
                EffectContextValue.CurrentHostility => Target?.CurrentHostility ?? 0,
                EffectContextValue.HostileEnemyCount => CountLivingEnemies(e => e.Stats.IsHostile),
                EffectContextValue.ReceptiveEnemyCount => CountLivingEnemies(e =>
                    e.Stats.IsReceptive
                ),
                EffectContextValue.ConversionsThisTurn => BattleManager?.ConversionsThisTurn ?? 0,
                EffectContextValue.ScandalsInHand => CountScandalsInHand(),
                EffectContextValue.ScandalsDrawnThisTurn => Deck?.ScandalsDrawnThisTurn ?? 0,
                EffectContextValue.LastHostilityGained => LastHostilityGained,
                EffectContextValue.LastHostilityLost => LastHostilityLost,
                EffectContextValue.CardsPlayedThisTurn => BattleManager?.CardsPlayedThisTurn ?? 0,
                EffectContextValue.PressurePlayedThisTurn => BattleManager?.CountPlayedThisTurn(
                    CardType.Pressure
                ) ?? 0,
                EffectContextValue.RhetoricPlayedThisTurn => BattleManager?.CountPlayedThisTurn(
                    CardType.Rhetoric
                ) ?? 0,
                EffectContextValue.PolicyPlayedThisTurn => BattleManager?.CountPlayedThisTurn(
                    CardType.Policy
                ) ?? 0,
                EffectContextValue.HostilityGainedThisTurn => BattleManager?.HostilityGainedThisTurn
                    ?? 0,
                EffectContextValue.HostilityLostThisTurn => BattleManager?.HostilityLostThisTurn
                    ?? 0,
                EffectContextValue.CurrentGlamour => BattleManager?.CurrentGlamour ?? 0,
                EffectContextValue.CardsExhaustedThisBattle => Deck?.ExhaustCount ?? 0,
                EffectContextValue.CardsPulledThisTurn => Deck?.CardsPulledThisTurn ?? 0,
                EffectContextValue.CardsDiscardedThisTurn => Deck?.CardsDiscardedThisTurn ?? 0,
                EffectContextValue.TurnedReceptiveByThisCard => TurnedReceptive,
                EffectContextValue.LastDamageTaken => LastDamageTaken,
                EffectContextValue.EnergyPaidForCard => BattleManager?.CardPlay?.LastEnergyPaid
                    ?? 0,
                EffectContextValue.RoomFullyReceptive => BattleManager != null
                && BattleManager.IsEchoChamber
                    ? 1
                    : 0,
                EffectContextValue.OpinionLostThisBattle => BattleManager
                    ?.Opinion
                    ?.OpinionLostThisBattle
                    ?? 0,
                EffectContextValue.OpinionLostLastEnemyTurn =>
                    BattleManager?.OpinionLostLastEnemyTurn ?? 0,
                EffectContextValue.PlayerBehind => BattleManager != null
                && BattleManager.IsPlayerBehind
                    ? 1
                    : 0,
                EffectContextValue.TurnedHostileByThisCard => TurnedHostile,
                EffectContextValue.TargetIsHostile => Target != null && Target.IsHostile ? 1 : 0,
                EffectContextValue.ThisCardAllowance => Deck?.GetAllowance(OwnerCard) ?? 0,
                EffectContextValue.GlamourOwed => BattleManager?.Celebrity.GlamourOwedTotal ?? 0,
                EffectContextValue.GlamourOverpromisedThisTurn => BattleManager
                    ?.Celebrity
                    .OverpromisedThisTurn
                    ?? 0,
                EffectContextValue.GlamourSpentThisTurn => BattleManager?.Celebrity.SpentThisTurn
                    ?? 0,
                EffectContextValue.GlamourSpentThisTurnPer2 => (
                    BattleManager?.Celebrity.SpentThisTurn ?? 0
                ) / 2,
                EffectContextValue.ThisCardAllowanceFull => Deck != null
                && OwnerCard != null
                && OwnerCard.BaseAllowance > 0
                && Deck.GetAllowance(OwnerCard) >= Deck.FullAllowance(OwnerCard)
                    ? 1
                    : 0,
                EffectContextValue.LinesPlayedThisTurn => BattleManager
                    ?.Celebrity
                    .LinesPlayedThisTurn
                    ?? 0,
                EffectContextValue.LinesPlayedThisBattle => BattleManager
                    ?.Celebrity
                    .LinesPlayedThisBattle
                    ?? 0,
                EffectContextValue.LineBonus => BattleManager?.Celebrity.LineBonus ?? 0,
                EffectContextValue.TargetGuilt => TargetStatusEffects?.GetStacks<GuiltStatus>()
                    ?? 0,
                EffectContextValue.TargetIsReceptive => Target != null && Target.IsReceptive
                    ? 1
                    : 0,
                EffectContextValue.TargetTurnedReceptiveThisTurn => Target != null
                && BattleManager != null
                && BattleManager.EnemyTurnedReceptiveThisTurn(Target.OwnerEnemyIndex)
                    ? 1
                    : 0,
                EffectContextValue.TurnedReceptiveThisBattle =>
                    BattleManager?.TurnedReceptiveThisBattle ?? 0,
                EffectContextValue.FanaticCount => BattleManager?.Fanatics?.Count ?? 0,
                EffectContextValue.OpinionLostPer5 => (
                    BattleManager?.Opinion?.OpinionLostThisBattle ?? 0
                ) / 5,
                EffectContextValue.AllowanceInHand => SumHand(c => Deck.GetAllowance(c)),
                EffectContextValue.SpentAllowanceCardsInHand => SumHand(c =>
                    c.BaseAllowance > 0 && Deck.GetAllowance(c) == 0 ? 1 : 0
                ),
                _ => 0, // FixedAmount / None — use authored value
            };

        /// <summary>
        /// What <paramref name="source"/> will read when <see cref="OwnerCard"/> is played, after its Glamour cost.
        /// Null when that depends on the target, the Energy paid or the play itself.
        /// </summary>
        public int? PreviewValue(EffectContextValue source)
        {
            int glamourCost = BattleManager?.CardPlay?.GetEffectiveGlamourCost(OwnerCard) ?? 0;
            return source switch
            {
                EffectContextValue.LastDamageDealt
                or EffectContextValue.LastHealAmount
                or EffectContextValue.LastSupportGained
                or EffectContextValue.LastSupportLost
                or EffectContextValue.LastHostilityGained
                or EffectContextValue.LastHostilityLost
                or EffectContextValue.LastDamageTaken
                or EffectContextValue.CardsPlayedThisTurn
                or EffectContextValue.PressurePlayedThisTurn
                or EffectContextValue.RhetoricPlayedThisTurn
                or EffectContextValue.PolicyPlayedThisTurn
                or EffectContextValue.TurnedReceptiveByThisCard
                or EffectContextValue.TurnedHostileByThisCard
                or EffectContextValue.EnergyPaidForCard
                or EffectContextValue.CurrentHostility
                or EffectContextValue.TargetIsHostile
                or EffectContextValue.TargetIsReceptive
                or EffectContextValue.TargetTurnedReceptiveThisTurn
                or EffectContextValue.TargetGuilt => null,
                EffectContextValue.CurrentGlamour => Mathf.Max(0, GetValue(source) - glamourCost),
                EffectContextValue.GlamourSpentThisTurn => GetValue(source) + glamourCost,
                EffectContextValue.GlamourSpentThisTurnPer2 =>
                    (GetValue(EffectContextValue.GlamourSpentThisTurn) + glamourCost) / 2,
                _ => GetValue(source),
            };
        }

        /// <summary>
        /// Counts living enemies matching <paramref name="predicate"/>.
        /// Returns 0 if <see cref="AllEnemies"/> is null (e.g. enemy move context).
        /// </summary>
        private int SumHand(System.Func<CardData, int> value)
        {
            if (Deck == null)
                return 0;
            int sum = 0;
            foreach (var card in Deck.Hand)
                if (card != null)
                    sum += value(card);
            return sum;
        }

        /// <summary>Counts Scandal cards currently in the player's hand (Celebrity Scandal line).</summary>
        private int CountScandalsInHand()
        {
            if (Deck == null)
                return 0;
            int count = 0;
            foreach (var card in Deck.Hand)
                if (card != null && card.CardType == CardType.Scandal)
                    count++;
            return count;
        }

        private int CountLivingEnemies(System.Func<EnemyController, bool> predicate)
        {
            if (AllEnemies == null)
                return 0;
            int count = 0;
            foreach (var enemy in AllEnemies)
                if (!enemy.IsDefeated && predicate(enemy))
                    count++;
            return count;
        }
        #endregion
    }
}
