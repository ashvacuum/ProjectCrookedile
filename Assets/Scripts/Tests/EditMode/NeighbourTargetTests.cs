using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// Who stands beside whom in a row of three enemies: counted from the focused enemy for a player's card, and
    /// from the acting enemy for an enemy's move. -1 is a mover outside the row.
    /// </summary>
    public class NeighbourTargetTests
    {
        private readonly List<EnemyData> _data = new List<EnemyData>();

        [TearDown]
        public void TearDown()
        {
            foreach (var data in _data)
                Object.DestroyImmediate(data);
            _data.Clear();
        }

        [TestCase(TargetType.Adjacent, 0, "0 1")]
        [TestCase(TargetType.Adjacent, 1, "0 1 2")]
        [TestCase(TargetType.Adjacent, 2, "1 2")]
        [TestCase(TargetType.Neighbours, 0, "1")]
        [TestCase(TargetType.Neighbours, 1, "0 2")]
        [TestCase(TargetType.Neighbours, 2, "1")]
        [TestCase(TargetType.AdjacentAllies, 1, "player")]
        public void PlayerCard(TargetType type, int focused, string expected)
        {
            var (player, statuses, row) = Battle();
            var context = new EffectExecutionContext(
                player,
                row[focused].Stats,
                player,
                true,
                null,
                row,
                statuses,
                row[focused].StatusEffects,
                statuses
            );
            Assert.AreEqual(expected, Names(context, type, player));
        }

        [TestCase(TargetType.Adjacent, 0, "0 1")]
        [TestCase(TargetType.Adjacent, 1, "0 1 2")]
        [TestCase(TargetType.Adjacent, -1, "player")]
        [TestCase(TargetType.Neighbours, 1, "0 2")]
        [TestCase(TargetType.Neighbours, 2, "1")]
        [TestCase(TargetType.Neighbours, -1, "")]
        [TestCase(TargetType.AdjacentAllies, 0, "1")]
        [TestCase(TargetType.AdjacentAllies, 1, "0 2")]
        [TestCase(TargetType.AdjacentAllies, -1, "mover")]
        public void EnemyMove(TargetType type, int mover, string expected)
        {
            var (player, statuses, row) = Battle();
            var enemy = mover >= 0 ? row[mover] : Enemy(-1);
            var context = new EffectExecutionContext(
                enemy.Stats,
                player,
                player,
                false,
                null,
                row,
                enemy.StatusEffects,
                statuses,
                statuses,
                attackerEnemyIndex: mover
            );
            Assert.AreEqual(expected, Names(context, type, player));
        }

        private (BattleStats player, StatusEffectManager statuses, List<EnemyController> row) Battle()
        {
            var player = new BattleStats(3, true);
            return (player, new StatusEffectManager("Player", player), Enumerable.Range(0, 3).Select(Enemy).ToList());
        }

        private EnemyController Enemy(int index)
        {
            var data = ScriptableObject.CreateInstance<EnemyData>();
            _data.Add(data);
            var enemy = new EnemyController(data);
            enemy.Stats.SetOwnerEnemyIndex(index);
            return enemy;
        }

        private static string Names(EffectExecutionContext context, TargetType type, BattleStats player) =>
            string.Join(
                " ",
                context
                    .GetTargets(type)
                    .Select(t =>
                        t.stats == player ? "player"
                        : t.stats.OwnerEnemyIndex < 0 ? "mover"
                        : t.stats.OwnerEnemyIndex.ToString()
                    )
            );
    }
}
