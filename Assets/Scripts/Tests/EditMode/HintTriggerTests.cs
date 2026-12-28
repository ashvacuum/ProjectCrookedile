using System.Collections.Generic;
using System.Reflection;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Hints;
using Crookedile.Data.Save;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>A hint trigger fires on its moment only, and stops once disarmed.</summary>
    public class HintTriggerTests
    {
        [Test]
        public void EnergySpentFiresOnTheLastPointOnlyUntilDisarmed()
        {
            var trigger = new EnergySpentTrigger();
            int fired = 0;
            trigger.Arm(() => fired++);
            try
            {
                EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = true, OldValue = 3, NewValue = 2 });
                EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = false, OldValue = 1, NewValue = 0 });
                Assert.AreEqual(0, fired, "spending some energy, or an enemy's, is not the moment");

                EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = true, OldValue = 1, NewValue = 0 });
                Assert.AreEqual(1, fired);
            }
            finally
            {
                trigger.Disarm();
            }
            EventBus.Publish(new ActionPointsChangedEvent { IsPlayer = true, OldValue = 1, NewValue = 0 });
            Assert.AreEqual(1, fired, "a disarmed trigger stays quiet");
        }

        [Test]
        public void ReceptiveFiresWhenAnEnemyTurnsReceptive() =>
            FiresOnlyOn(new EnemyTurnsReceptiveTrigger(), new EnemyBecameHostileEvent(), new EnemyBecameReceptiveEvent());

        [Test]
        public void HostileFiresWhenAnEnemyTurnsHostile() =>
            FiresOnlyOn(new EnemyTurnsHostileTrigger(), new EnemyBecameReceptiveEvent(), new EnemyBecameHostileEvent());

        [Test]
        public void ClassMechanicTriggers_FireOnTheirOwnMoment()
        {
            FiresOnlyOn(new GlamourKnockedOffTrigger(), new GlamourSpentEvent { Amount = 1 }, new GlamourStrippedEvent { Amount = 1 });
            FiresOnlyOn(new GlamourBorrowedTrigger(), new OwedGlamourChangedEvent(), new OwedGlamourChangedEvent { Owed = 2 });
            FiresOnlyOn(new OwedCardPlaysItselfTrigger(), new CardDiscardedEvent(), new OwedCardPlayedEvent());
            FiresOnlyOn(new AllowanceChangesTrigger(), new CardPlayedEvent(), new AllowanceChangedEvent());
        }

        [Test]
        public void EchoChamberFiresWhenItStartsNotWhenItBreaks() =>
            FiresOnlyOn(
                new EchoChamberStartsTrigger(),
                new EchoChamberChangedEvent { Active = false },
                new EchoChamberChangedEvent { Active = true }
            );

        [Test]
        public void AllyPassiveFiresForItsOwnAllyOnly()
        {
            var relic = ScriptableObject.CreateInstance<AllyData>();
            var other = ScriptableObject.CreateInstance<AllyData>();
            try
            {
                var trigger = new AllyPassiveFiresTrigger();
                Set(trigger, "_ally", relic);
                FiresOnlyOn(trigger, new AllyPassiveFiredEvent { Ally = other }, new AllyPassiveFiredEvent { Ally = relic });
            }
            finally
            {
                Object.DestroyImmediate(relic);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void AnAllysPassivePublishesItsAllyWhenItFires()
        {
            var relic = ScriptableObject.CreateInstance<AllyData>();
            var passive = new BattlePassive();
            Set(passive, "_trigger", new BattleStartTrigger());
            var heard = new List<AllyData>();
            void Hear(AllyPassiveFiredEvent e) => heard.Add(e.Ally);
            EventBus.Subscribe<AllyPassiveFiredEvent>(Hear);
            try
            {
                var player = new BattleStats(3);
                using var resolver = new PassiveResolver(
                    player,
                    new EffectResolver(player, null, null),
                    runPassives: new[] { passive },
                    allyByPassive: new Dictionary<BattlePassive, AllyData> { [passive] = relic }
                );
                resolver.FireBattleStart(null);

                CollectionAssert.AreEqual(new[] { relic }, heard);
            }
            finally
            {
                EventBus.Unsubscribe<AllyPassiveFiredEvent>(Hear);
                Object.DestroyImmediate(relic);
            }
        }

        [Test]
        public void AHintWaitsForItsNumberOfBattles()
        {
            var hint = ScriptableObject.CreateInstance<HintData>();
            try
            {
                var run = RunState.Create(OriginType.FaithLeader, null);
                Assert.IsTrue(hint.IsDue(run), "by default a hint may show from the first fight");

                Set(hint, "_afterBattles", 1);
                Assert.IsFalse(hint.IsDue(run));
                Assert.IsFalse(hint.IsDue(null), "a battle outside a run has no count to read");

                run.RecordBattleDefeat(finalOpinion: 0, winLine: 60, elite: false);
                Assert.AreEqual(1, run.RunCounters[ProfileCounters.BattlesFought]);
                Assert.IsTrue(hint.IsDue(run), "a lost battle was still a battle");
            }
            finally
            {
                RunState.Clear();
                Object.DestroyImmediate(hint);
            }
        }

        private static void FiresOnlyOn<TOther, TMoment>(HintTrigger trigger, TOther other, TMoment moment)
            where TOther : struct, IGameEvent
            where TMoment : struct, IGameEvent
        {
            int fired = 0;
            trigger.Arm(() => fired++);
            try
            {
                EventBus.Publish(other);
                Assert.AreEqual(0, fired);
                EventBus.Publish(moment);
                Assert.AreEqual(1, fired);
            }
            finally
            {
                trigger.Disarm();
            }
            EventBus.Publish(moment);
            Assert.AreEqual(1, fired, "a disarmed trigger stays quiet");
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
