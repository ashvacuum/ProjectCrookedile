using System.Collections.Generic;
using System.Reflection;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.EditorTools.Playtest;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>What the careful playtest bots think a card is worth inside an echo chamber.</summary>
    public class PlaytestBotTests
    {
        private readonly List<Object> _assets = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _assets)
                Object.DestroyImmediate(asset);
            _assets.Clear();
        }

        [TestCase(5)]
        [TestCase(10)]
        [TestCase(40)]
        public void AnAggravateThatBreaksTheChamberIsWorthTheHecklesItStops(int heckles)
        {
            var room = new List<EnemyController> { Enemy(-9), Enemy(-3) };
            Assert.AreEqual(1, BotMath.EasiestToStir(room));
            Assert.AreEqual(heckles, BotMath.StirValue(room, Card(new RaiseTargetHostilityEffect(), 20), heckles));
        }

        [Test]
        public void AnAggravateThatFallsShortIsWorthItsShareOfTheWay()
        {
            var room = new List<EnemyController> { Enemy(-20) };
            int gap = 20 - room[0].Stats.NeutralZone;
            Assert.AreEqual(40 * 4 / gap, BotMath.StirValue(room, Card(new RaiseTargetHostilityEffect(), 4), 40));
        }

        [Test]
        public void ASootheOrARoomThatIsNotReceptiveAddsNothing()
        {
            var soothe = Card(new ReduceHostilityEffect(), 4);
            Assert.AreEqual(0, BotMath.StirValue(new List<EnemyController> { Enemy(-3) }, soothe, 40));
            var stir = Card(new RaiseTargetHostilityEffect(), 4);
            Assert.AreEqual(0, BotMath.StirValue(new List<EnemyController> { Enemy(5) }, stir, 40));
        }

        private EnemyController Enemy(int hostility)
        {
            var data = Asset<EnemyData>();
            Set(data, "_minHostility", -20);
            Set(data, "_maxHostility", 20);
            Set(data, "_startingHostility", hostility);
            return new EnemyController(data);
        }

        private CardData Card(BattleEffect effect, int amount)
        {
            Set(effect, "_amount", amount);
            var card = Asset<CardData>();
            card.Effects.Add(effect);
            return card;
        }

        private T Asset<T>()
            where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            _assets.Add(asset);
            return asset;
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
