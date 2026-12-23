using System.Collections.Generic;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>Which effects make the player aim their card at an enemy.</summary>
    public class ChosenEnemyTests
    {
        [Test]
        public void SwayAloneNeedsNoEnemy()
        {
            Assert.IsFalse(Sway().NeedsChosenEnemy);
            Assert.IsFalse(If(EffectContextValue.CardsPulledThisTurn, Sway()).NeedsChosenEnemy);
            Assert.IsFalse(Guard(HostilityCondition.AnyEnemyReceptive, Sway()).NeedsChosenEnemy);
        }

        [Test]
        public void ReadingTheTargetNeedsAnEnemy()
        {
            Assert.IsTrue(Sway(EffectContextValue.TargetGuilt).NeedsChosenEnemy);
            Assert.IsTrue(If(EffectContextValue.TargetIsHostile, Sway()).NeedsChosenEnemy);
            Assert.IsTrue(Guard(HostilityCondition.TargetIsReceptive, Sway()).NeedsChosenEnemy);
        }

        [Test]
        public void ActingOnTheTargetNeedsAnEnemy()
        {
            var soothe = Make<ReduceHostilityEffect>(("_target", TargetType.Opponent));
            var sootheAll = Make<ReduceHostilityEffect>(("_target", TargetType.AllOpponents));
            Assert.IsTrue(soothe.NeedsChosenEnemy);
            Assert.IsFalse(sootheAll.NeedsChosenEnemy);
            Assert.IsTrue(If(EffectContextValue.CardsPulledThisTurn, soothe).NeedsChosenEnemy);
        }

        private static BattleEffect Sway(EffectContextValue perX = EffectContextValue.None) =>
            Make<ApplyOpinionEffect>(("_target", TargetType.Opponent), ("_perXSource", perX));

        private static BattleEffect If(EffectContextValue value, BattleEffect then) =>
            Make<IfContextValueEffect>(("_value", value), ("_then", new List<BattleEffect> { then }));

        private static BattleEffect Guard(HostilityCondition condition, BattleEffect then) =>
            Make<HostilityGuardEffect>(("_condition", condition), ("_effects", new List<BattleEffect> { then }));

        private static T Make<T>(params (string field, object value)[] fields)
            where T : new()
        {
            var item = new T();
            foreach (var (field, value) in fields)
                typeof(T).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(item, value);
            return item;
        }
    }
}
