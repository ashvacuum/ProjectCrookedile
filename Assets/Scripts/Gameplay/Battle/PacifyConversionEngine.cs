using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Utilities;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Faith Leader conversion, run by <see cref="ConvertPacifiedEffect"/>. An enemy whose Guilt reaches the threshold
    /// spends all of it and goes neutral, then takes the effect's awards, usually Fanatic. A Hardened enemy can't be
    /// converted: it is silenced instead, with no awards. Converting pays nothing by itself; the value is what the
    /// Fanatic does (<see cref="FanaticFollowers"/>).
    /// </summary>
    [Debuggable("PacifyConversion", LogLevel.Info)]
    public class PacifyConversionEngine
    {
        private static readonly StatusBehavior[] DefaultFuel = { StatusRegistry.Get<GuiltStatus>() };

        private readonly BattleStats _playerStats;
        private readonly HashSet<int> _convertedEnemies = new HashSet<int>();

        // Converting moves Hostility and awards statuses, which passives can turn into the fuel to convert the same
        // enemy again. Within one chain reaction of passives each enemy converts once, or it would never end.
        private readonly HashSet<int> _convertedInChain = new HashSet<int>();
        private bool _inChain;

        public PacifyConversionEngine(BattleStats playerStats)
        {
            _playerStats = playerStats;
        }

        public int ConversionsThisTurn { get; private set; }

        public int ConversionsThisBattle { get; private set; }

        /// <summary>True once the enemy at <paramref name="enemyIndex"/> has been converted this battle.</summary>
        public bool HasConverted(int enemyIndex) => _convertedEnemies.Contains(enemyIndex);

        /// <summary>Call at the start of each player turn.</summary>
        public void ResetTurnTally() => ConversionsThisTurn = 0;

        /// <summary>An event set off passives. Until <see cref="EndChain"/> each enemy converts at most once.</summary>
        public void BeginChain() => _inChain = true;

        /// <summary>Every passive the event set off, directly or through another, has fired.</summary>
        public void EndChain()
        {
            _inChain = false;
            _convertedInChain.Clear();
        }

        /// <summary>
        /// Fuel the enemy needs to convert: the config threshold plus its stacks of the buffer status (null = Jaded).
        /// </summary>
        public static int Threshold(StatusEffectManager mgr, StatusBehavior bufferStatus) =>
            FaithLeaderConfig.Current.ConversionThreshold
            + mgr.GetStacks(bufferStatus ?? StatusRegistry.Get<JadedStatus>());

        /// <summary>Converts the enemy, or silences a Hardened one, if it carries enough fuel.</summary>
        /// <param name="fuel">The statuses that count toward the threshold and are spent. Null or empty = Guilt.</param>
        /// <param name="bufferStatus">Raises the threshold by its stacks (see <see cref="Threshold"/>).</param>
        /// <param name="award">Runs last, and only on a conversion, with the fuel stacks spent.</param>
        public void TryConvert(
            BattleStats enemyStats,
            StatusEffectManager mgr,
            IReadOnlyList<StatusBehavior> fuel,
            StatusBehavior bufferStatus,
            Action<int> award
        )
        {
            if (enemyStats == null || mgr == null || enemyStats == _playerStats)
                return;
            if (fuel == null || fuel.Count == 0)
                fuel = DefaultFuel;

            int total = 0;
            foreach (var status in fuel)
                if (status != null)
                    total += mgr.GetStacks(status);
            if (total < Threshold(mgr, bufferStatus))
                return;

            int idx = enemyStats.OwnerEnemyIndex;
            if (_inChain && !_convertedInChain.Add(idx))
                return;

            int spent = 0;
            foreach (var status in fuel)
            {
                if (status == null)
                    continue;
                int stacks = mgr.GetStacks(status);
                if (stacks <= 0)
                    continue;
                mgr.RemoveStacksNotify(status, stacks);
                spent += stacks;
            }

            if (enemyStats.IsHardened)
            {
                mgr.ApplyStatus(
                    StatusRegistry.Get<SilencedStatus>(),
                    1,
                    StatusDurationType.DecreasePerTurn
                );
                GameLogger.LogInfo<PacifyConversionEngine>($"Enemy [{idx}] is Hardened — silenced instead");
                EventBus.Publish(new EnemyConvertedEvent { EnemyIndex = idx, WasSilenced = true });
                return;
            }

            enemyStats.SetHostility(0);
            ConversionsThisTurn++;
            ConversionsThisBattle++;
            _convertedEnemies.Add(idx);
            GameLogger.LogInfo<PacifyConversionEngine>($"Enemy [{idx}] converted — {spent} fuel stacks spent");
            EventBus.Publish(new EnemyConvertedEvent { EnemyIndex = idx, WasSilenced = false });
            award?.Invoke(spent);
        }
    }
}
