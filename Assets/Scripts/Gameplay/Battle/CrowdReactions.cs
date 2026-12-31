using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Owns how the room (the enemy crowd) reacts during a battle (playing a card never shifts
    /// Hostility by itself; every raise or drop is an explicit effect on the card):
    ///   • the Echo Chamber rule (all-receptive → smaller gains + decay),
    ///   • the Turncoat cascade (a receptive enemy flipping hostile),
    ///   • the answers of Agreeable and Disagreeable enemies to each card that pushes the meter.
    ///
    /// BattleManager owns the battle <i>flow</i> and decides <i>when</i> each of these happens;
    /// this class owns the <i>behavior</i>. It holds no turn/FSM logic. The enemy list is the same
    /// live reference BattleManager holds, so summoned enemies are seen automatically.
    /// </summary>
    [Debuggable("CrowdReactions", LogLevel.Info)]
    public class CrowdReactions
    {
        private readonly IReadOnlyList<EnemyController> _enemies;
        private OpinionLedger _opinion; // attached after construction (ledger needs IsEchoChamber)

        // Tunables, passed from BattleManager's serialized fields.
        private readonly int _heckleDamage;
        private readonly float _heckleGrowth;
        private readonly int _turncoatStacks;
        private readonly int _turncoatOpinionHit;
        private readonly int _turncoatAdjacentNudge;
        private readonly int _supportOnBecomingReceptive;
        private readonly int _hecklesPerTurn;

        // More than any meter holds; keeps the growth inside an int in a battle with no turn limit.
        private const double MaxHeckleDamage = 9999;

        private bool _echoChamberActive;

        // Player turns the standing echo chamber has already been heckled through.
        private int _echoChamberTurns;
        private bool _resolvingTurncoat;

        public CrowdReactions(
            IReadOnlyList<EnemyController> enemies,
            int heckleDamage,
            float heckleGrowth,
            int turncoatStacks,
            int turncoatOpinionHit,
            int turncoatAdjacentNudge,
            int supportOnBecomingReceptive,
            int hecklesPerTurn = 3
        )
        {
            _enemies = enemies;
            _heckleDamage = heckleDamage;
            _heckleGrowth = heckleGrowth;
            _turncoatStacks = turncoatStacks;
            _turncoatOpinionHit = turncoatOpinionHit;
            _turncoatAdjacentNudge = turncoatAdjacentNudge;
            _supportOnBecomingReceptive = supportOnBecomingReceptive;
            _hecklesPerTurn = hecklesPerTurn;
        }

        /// <summary>
        /// Winning someone over pays at once: Support the moment an enemy turns receptive, the
        /// mirror to an enemy turning hostile earning a draw. Staying receptive pays again each
        /// turn start (BattleManager's per-receptive-enemy Support).
        /// </summary>
        public void PayReceptiveSupport()
        {
            if (_supportOnBecomingReceptive > 0)
                _opinion?.GainSupport(_supportOnBecomingReceptive);
        }

        #region Turn hostility tallies

        /// <summary>Total enemy hostility gained this player turn, from ANY source.</summary>
        public int HostilityGainedThisTurn { get; private set; }

        /// <summary>Total enemy hostility lost this player turn, from ANY source.</summary>
        public int HostilityLostThisTurn { get; private set; }

        /// <summary>Resets the per-turn hostility tallies. Called at player turn start.</summary>
        public void ResetTurnTallies()
        {
            HostilityGainedThisTurn = 0;
            HostilityLostThisTurn = 0;
        }

        /// <summary>Adds one enemy hostility shift to this turn's tallies.</summary>
        public void RecordHostilityShift(int oldValue, int newValue)
        {
            int delta = newValue - oldValue;
            if (delta > 0)
                HostilityGainedThisTurn += delta;
            else if (delta < 0)
                HostilityLostThisTurn -= delta;
        }

        #endregion

        /// <summary>
        /// Supplies the opinion ledger. Called by BattleManager after the ledger is built (the ledger
        /// is constructed with <see cref="IsEchoChamber"/> as its gain-cut predicate, so it can't be
        /// passed into the constructor).
        /// </summary>
        public void AttachLedger(OpinionLedger opinion) => _opinion = opinion;

        private IEnumerable<EnemyController> LivingEnemies => _enemies.Where(e => !e.IsDefeated);

        #region Echo Chamber

        /// <summary>
        /// True when the room is an echo chamber: at least one enemy is present and EVERY living
        /// enemy is receptive (hostility &lt; 0). A single neutral or hostile enemy breaks it.
        /// </summary>
        public bool IsEchoChamber()
        {
            bool anyLiving = false;
            foreach (var enemy in LivingEnemies)
            {
                anyLiving = true;
                if (!enemy.Stats.IsReceptive)
                    return false;
            }
            return anyLiving;
        }

        /// <summary>Recomputes echo-chamber state and publishes a transition event only when it changes.</summary>
        public void RefreshEchoChamberState()
        {
            bool now = IsEchoChamber();
            if (now == _echoChamberActive)
                return;
            _echoChamberActive = now;
            _echoChamberTurns = 0;
            EventBus.Publish(new EchoChamberChangedEvent { Active = now });
            GameLogger.LogInfo<CrowdReactions>(
                now
                    ? "Echo chamber formed — opinion gains cut, meter will decay."
                    : "Echo chamber broken."
            );
        }

        /// <summary>
        /// Opinion the audience takes at the next player turn end if the room is an echo chamber then: a base,
        /// multiplied by the growth for every turn the chamber has already stood. A broken chamber starts over.
        /// </summary>
        public int HeckleDamage =>
            (int)Math.Round(Math.Min(MaxHeckleDamage, _heckleDamage * Math.Pow(_heckleGrowth, _echoChamberTurns)));

        /// <summary>
        /// The audience heckles at player turn end while the room is an echo chamber: <see cref="HeckleDamage"/>
        /// Opinion, split at random between the heckles.
        /// </summary>
        public void ApplyTurnEndDecay()
        {
            if (_opinion == null || !IsEchoChamber())
                return;
            int cost = Math.Min(HeckleDamage, _opinion.CurrentOpinion);
            _echoChamberTurns++;
            if (cost <= 0)
                return;
            var hits = Split(cost, _hecklesPerTurn);
            EventBus.Publish(new EchoChamberHeckledEvent { Hits = hits });
            // One loss, however many heckles carry it, so a loss guard or an on-loss passive answers it once.
            _opinion.DecayOpinion(cost);
            GameLogger.LogInfo<CrowdReactions>($"Echo chamber heckles: -{string.Join(", -", hits)} opinion");
        }

        /// <summary>Cuts a total into random shares of at least 1 that add up to it; fewer shares when it is too small.</summary>
        public static int[] Split(int total, int parts)
        {
            parts = Math.Max(1, Math.Min(parts, total));
            var edges = new SortedSet<int> { 0, total };
            while (edges.Count < parts + 1)
                edges.Add(BattleRandom.Range(1, total));
            return edges.Skip(1).Zip(edges, (end, start) => end - start).ToArray();
        }

        #endregion

        #region Answers

        /// <summary>
        /// Enemies answer a card that pushed the meter, once however many of them it addressed: every Agreeable one adds
        /// to it, then every Disagreeable one takes some back through Support. An echo chamber has no answers, and
        /// neither does a card that ended the battle.
        /// </summary>
        public void AnswerCard(EffectExecutionContext card)
        {
            if (_opinion == null || IsEchoChamber() || card.LastDamageDealt + card.LastHealAmount <= 0)
                return;
            foreach (var enemy in LivingEnemies.Where(e => e.Stats.IsReceptive).ToList())
                Answer(enemy, enemy.StatusEffects.GetStacks<AgreeableStatus>());
            foreach (var enemy in LivingEnemies.Where(e => !e.Stats.IsReceptive).ToList())
                Answer(enemy, -enemy.StatusEffects.GetStacks<DisagreeableStatus>());
        }

        private void Answer(EnemyController enemy, int amount)
        {
            bool battleDecided = _opinion.CurrentOpinion <= 0 || _opinion.CurrentOpinion >= _opinion.MaxOpinion;
            if (amount == 0 || battleDecided)
                return;
            EventBus.Publish(new EnemyAnsweredEvent { EnemyIndex = enemy.Stats.OwnerEnemyIndex, Amount = amount });
            if (amount > 0)
                _opinion.RaiseDirect(amount);
            else
                // Names no enemy: talking back is not one of its hits, so it strips no Glamour.
                _opinion.ApplyOpinionShift(
                    -amount,
                    toPlayer: true,
                    attackerName: enemy.EnemyData.EnemyName,
                    sourceEnemyIndex: -1,
                    targetEnemyIndex: -1
                );
        }

        /// <summary>
        /// Each receptive Off-Putting enemy hardens random enemies who aren't won over, until the next enemy turn ends.
        /// </summary>
        public void PutOthersOff()
        {
            foreach (var enemy in LivingEnemies.Where(e => e.Stats.IsReceptive).ToList())
                for (int i = enemy.StatusEffects.GetStacks<OffPuttingStatus>(); i > 0; i--)
                {
                    var unconvinced = LivingEnemies
                        .Where(e => !e.Stats.IsReceptive && !e.Stats.IsHardened)
                        .ToList();
                    if (unconvinced.Count == 0)
                        return;
                    Harden(unconvinced[BattleRandom.Range(0, unconvinced.Count)]);
                }
        }

        private static void Harden(EnemyController enemy)
        {
            var hardened = StatusRegistry.Get<HardenedStatus>();
            enemy.StatusEffects.ApplyStatus(hardened, 1, StatusDurationType.DecreasePerTurn);
            EventBus.Publish(
                new StatusEffectAppliedEvent
                {
                    Behavior = hardened,
                    Stacks = 1,
                    IsToPlayer = false,
                    EnemyIndex = enemy.Stats.OwnerEnemyIndex,
                }
            );
        }

        #endregion

        #region Turncoat

        /// <summary>
        /// Reacts to a receptive enemy flipping hostile: applies the Turncoat status, takes a small
        /// opinion hit (the crowd noticed), nudges immediate neighbours toward hostility (contagion),
        /// and forces the betrayer's next intent aggressive.
        /// </summary>
        public void ResolveTurncoat(int idx)
        {
            if (_resolvingTurncoat)
                return;

            if (idx < 0 || idx >= _enemies.Count)
                return;
            var enemy = _enemies[idx];
            if (enemy.IsDefeated)
                return;

            _resolvingTurncoat = true;
            try
            {
                // 1. Turncoat status — hits harder than a natural hostile for a turn or two.
                if (_turncoatStacks > 0)
                {
                    enemy.StatusEffects.ApplyStatus(
                        StatusRegistry.Get<TurncoatStatus>(),
                        _turncoatStacks,
                        StatusDurationType.DecreasePerTurn
                    );
                    EventBus.Publish(
                        new StatusEffectAppliedEvent
                        {
                            Behavior = StatusRegistry.Get<TurncoatStatus>(),
                            Stacks = _turncoatStacks,
                            IsToPlayer = false,
                            EnemyIndex = idx,
                        }
                    );
                }

                // 2. The crowd noticed the betrayal — small direct opinion hit (bypasses Support).
                if (_turncoatOpinionHit > 0)
                    _opinion?.DecayOpinion(_turncoatOpinionHit);

                // 3. Betrayal is contagious — nudge immediate neighbours' hostility.
                if (_turncoatAdjacentNudge > 0)
                {
                    NudgeNeighbourHostility(idx - 1);
                    NudgeNeighbourHostility(idx + 1);
                }

                // 4. Lash out — force an aggressive next intent and re-declare it for the UI.
                enemy.FlagForcedAggressiveIntent();
                var intent = enemy.SelectNextMove(_enemies);
                if (intent != null)
                    EventBus.Publish(
                        new EnemyIntentDeclaredEvent { Move = intent, EnemyIndex = idx }
                    );

                GameLogger.LogInfo<CrowdReactions>(
                    $"Turncoat! [{idx}] {enemy.EnemyData.EnemyName} turned on you."
                );
            }
            finally
            {
                _resolvingTurncoat = false;
            }

            // Contagion may have changed the room's echo-chamber status.
            RefreshEchoChamberState();
        }

        private void NudgeNeighbourHostility(int index)
        {
            if (index < 0 || index >= _enemies.Count)
                return;
            var neighbour = _enemies[index];
            if (!neighbour.IsDefeated)
                neighbour.Stats.GainHostility(_turncoatAdjacentNudge);
        }

        #endregion
    }
}
