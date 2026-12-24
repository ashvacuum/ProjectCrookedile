using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Faith Leader conversion engine, extracted from BattleManager. Conversion is
    /// CARD-DRIVEN: <see cref="ConvertPacifiedEffect"/> calls <see cref="TryConvert"/> when an
    /// explicit conversion card is played (the old auto-convert on pacify-status application
    /// was removed by design). When the target's total pacify stacks reach
    /// <c>FaithLeaderConfig.ConversionThreshold + its Jaded stacks</c>, the pacify statuses are
    /// consumed and the enemy converts:
    /// <list type="bullet">
    ///   <item>Hardened enemy — can't be converted; silenced instead (no awards).</item>
    ///   <item>Any other enemy — reverts to neutral; the conversion card then awards its statuses,
    ///   usually Fanatic. Conversion itself pays nothing: the value is what the Fanatic does
    ///   (<see cref="FanaticFollowers"/>).</item>
    /// </list>
    /// </summary>
    [Debuggable("PacifyConversion", LogLevel.Info)]
    public class PacifyConversionEngine
    {
        private readonly BattleStats _playerStats;

        public PacifyConversionEngine(BattleStats playerStats)
        {
            _playerStats = playerStats;
        }

        /// <summary>
        /// Pacify conversions made during the current player turn — read by Sermon-style
        /// harvest cards via <c>EffectContextValue.ConversionsThisTurn</c>.
        /// </summary>
        public int ConversionsThisTurn { get; private set; }

        /// <summary>Resets the per-turn conversion tally. Call at the start of each player turn.</summary>
        public void ResetTurnTally() => ConversionsThisTurn = 0;

        /// <summary>Conversions made this battle (the engine lives for one battle).</summary>
        public int ConversionsThisBattle { get; private set; }

        private readonly HashSet<int> _convertedEnemies = new HashSet<int>();

        /// <summary>True once the enemy at <paramref name="enemyIndex"/> has been converted this battle.</summary>
        public bool HasConverted(int enemyIndex) => _convertedEnemies.Contains(enemyIndex);

        /// <summary>The default conversion fuel: Guilt, Faith Leader's one pacify status.</summary>
        private static readonly StatusBehavior[] DefaultPacifyStatuses =
        {
            StatusRegistry.Get<GuiltStatus>(),
        };

        /// <summary>
        /// Runs the conversion check. No-op when the threshold isn't met. Player target is ignored.
        /// </summary>
        /// <param name="statuses">
        /// Which statuses count toward (and are consumed by) this conversion. Null/empty =
        /// the default pacify fuel (Guilt).
        /// </param>
        /// <summary>What a conversion attempt did — the caller applies awards on Converted.</summary>
        public enum Outcome
        {
            NotReady = 0, // threshold unmet — nothing happened
            Silenced = 1, // Hardened target: fuel consumed, silenced, no awards
            Converted = 2, // full conversion: reverted to neutral, ready for awards
        }

        /// <summary>
        /// Pacify stacks the enemy needs to convert: the config threshold + its stacks of the
        /// buffer (escalator) status. Null buffer = Jaded.
        /// </summary>
        public static int Threshold(StatusEffectManager mgr, StatusBehavior bufferStatus) =>
            FaithLeaderConfig.Current.ConversionThreshold
            + mgr.GetStacks(bufferStatus ?? StatusRegistry.Get<JadedStatus>());

        /// <param name="bufferStatus">
        /// The escalator status: the threshold is the config threshold + the target's stacks of it.
        /// Null = the default Jaded. The CALLER is responsible for awarding it on success —
        /// the engine only reads it.
        /// </param>
        /// <param name="consumed">Fuel stacks actually consumed (0 on NotReady).</param>
        public Outcome TryConvert(
            BattleStats enemyStats,
            StatusEffectManager mgr,
            IReadOnlyList<StatusBehavior> statuses,
            StatusBehavior bufferStatus,
            out int consumed
        )
        {
            consumed = 0;
            if (enemyStats == null || mgr == null || enemyStats == _playerStats)
                return Outcome.NotReady;

            if (statuses == null || statuses.Count == 0)
                statuses = DefaultPacifyStatuses;

            int total = 0;
            foreach (var status in statuses)
                if (status != null)
                    total += mgr.GetStacks(status);

            if (total < Threshold(mgr, bufferStatus))
                return Outcome.NotReady;

            int idx = enemyStats.OwnerEnemyIndex;

            // Consume ALL selected fuel (authored order) — spent whether we convert or
            // (Hardened) silence.
            foreach (var status in statuses)
            {
                if (status == null)
                    continue;
                int stacks = mgr.GetStacks(status);
                if (stacks <= 0)
                    continue;
                mgr.RemoveStacksNotify(status, stacks);
                consumed += stacks;
            }

            // A true non-believer can't be converted — shut them up instead.
            if (enemyStats.IsHardened)
            {
                mgr.ApplyStatus(
                    StatusRegistry.Get<SilencedStatus>(),
                    1,
                    StatusDurationType.DecreasePerTurn
                );
                GameLogger.LogInfo<PacifyConversionEngine>(
                    $"Enemy [{idx}] is Hardened — pacify failed, silenced instead"
                );
                EventBus.Publish(new EnemyConvertedEvent { EnemyIndex = idx, WasSilenced = true });
                return Outcome.Silenced;
            }

            // Revert to neutral. Awards (buffer/Jaded, Fanatic, ...) are the CALLER's job —
            // ConvertPacifiedEffect applies its authored award list on Outcome.Converted.
            enemyStats.SetHostility(0);

            ConversionsThisTurn++;
            ConversionsThisBattle++;
            _convertedEnemies.Add(idx);

            GameLogger.LogInfo<PacifyConversionEngine>(
                $"Enemy [{idx}] converted — {consumed} pacify stacks consumed"
            );
            EventBus.Publish(new EnemyConvertedEvent { EnemyIndex = idx, WasSilenced = false });
            return Outcome.Converted;
        }
    }
}
