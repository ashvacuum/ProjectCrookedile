using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Crookedile.Core;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using NUnit.Framework;

namespace Crookedile.Tests
{
    /// <summary>
    /// A passive fires only if the game publishes its trigger's event and PassiveResolver passes that event on.
    /// A trigger missing either one never fires, and nothing reports it.
    /// </summary>
    public class PassiveTriggerTests
    {
        [Test]
        public void TheGamePublishesEveryTriggersEvent()
        {
            var published = Directory
                .GetFiles("Assets/Scripts", "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains("Tests"))
                .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"EventBus\.Publish\(\s*new (\w+)"))
                .Select(m => m.Groups[1].Value)
                .ToHashSet();

            CollectionAssert.IsEmpty(TriggersWhere(eventType => !published.Contains(eventType.Name)));
        }

        [Test]
        public void PassivesHearEveryTriggersEvent() =>
            CollectionAssert.IsEmpty(TriggersWhere(eventType => !IsHeard(eventType)));

        private static List<string> TriggersWhere(Func<Type, bool> eventIs) =>
            typeof(PassiveTriggerBase)
                .Assembly.GetTypes()
                .Where(type => type.IsSubclassOf(typeof(PassiveTriggerBase)) && !type.IsAbstract)
                .Where(type => eventIs(((PassiveTriggerBase)Activator.CreateInstance(type)).EventType))
                .Select(type => type.Name)
                .ToList();

        private static bool IsHeard(Type eventType)
        {
            var probe = new Probe { Event = eventType };
            var passive = new BattlePassive();
            typeof(BattlePassive)
                .GetField("_trigger", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(passive, probe);
            var player = new BattleStats(3);
            using var resolver = new PassiveResolver(
                player,
                new EffectResolver(player, null, null),
                runPassives: new[] { passive }
            );

            // Registers the passive, and is how passives hear BattleStartedEvent.
            resolver.FireBattleStart(null);
            typeof(EventBus)
                .GetMethod(nameof(EventBus.Publish))
                .MakeGenericMethod(eventType)
                .Invoke(null, new[] { Activator.CreateInstance(eventType) });
            return probe.Heard;
        }

        /// <summary>Notes that its event arrived, and never fires.</summary>
        private class Probe : PassiveTriggerBase
        {
            public Type Event;
            public bool Heard;

            public override Type EventType => Event;
            public override string TriggerLabel => "";

            public override bool Matches(PassiveEventContext ctx)
            {
                Heard = true;
                return false;
            }
        }
    }
}
