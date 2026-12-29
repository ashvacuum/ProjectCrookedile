using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>What a player reads after an event choice: consequences, never the name of a flag.</summary>
    public class EventChoiceTextTests
    {
        [Test]
        public void NoEventEverShowsAFlagName()
        {
            var options = Options();
            Assert.IsNotEmpty(options);

            foreach (var (name, option) in options)
            {
                string shown = RunOutcome.DescribeForPlayer(option.Outcomes);
                foreach (var flag in option.Outcomes.OfType<SetFlagOutcome>())
                    StringAssert.DoesNotContain(flag.Flag, shown, $"{name}: {option.Label}");
            }
        }

        [Test]
        public void TakingTheEnvelopeSaysItWillBeRemembered()
        {
            var envelope = AssetDatabase.LoadAssetAtPath<EventEncounterData>(
                "Assets/Data/Encounters/Anonymous Envelope/Anonymous Envelope.asset"
            );
            Assert.AreEqual(
                "Gain 80,000 Funds\nThey'll remember that.\nGain a Scandal: Envelope Photo\nChoose 1 of 3 upgraded key cards for your build",
                RunOutcome.DescribeForPlayer(envelope.Options[0].Outcomes)
            );
        }

        [Test]
        public void AnOpenChoiceShowsTheTimeItTakesAndNothingElse()
        {
            var options = Options();
            Assert.IsTrue(options.Any(o => o.option.Outcomes.OfType<SpendTimeOutcome>().Any()));
            foreach (var (name, option) in options)
            {
                int minutes = option.Outcomes.OfType<SpendTimeOutcome>().Sum(time => time.Minutes);
                Assert.AreEqual(
                    minutes > 0 ? SpendTimeOutcome.Describe(minutes) : null,
                    option.DescribeForChoice(null),
                    $"{name}: {option.Label}"
                );
            }
        }

        [Test]
        public void AChoiceLockedByAFlagNeverNamesIt()
        {
            var option = new EventOption();
            ((List<RunRequirement>)option.Requirements).Add(
                JsonUtility.FromJson<HasFlag>("{\"_flag\":\"took_the_money\"}")
            );
            var run = RunState.Create(OriginType.FaithLeader, null);
            try
            {
                Assert.AreEqual("Not available yet", option.DescribeForChoice(run));
                run.SetFlag("took_the_money");
                Assert.IsNull(option.DescribeForChoice(run));
            }
            finally
            {
                RunState.Clear();
            }
        }

        private static List<(string name, EventOption option)> Options() =>
            AssetDatabase
                .FindAssets("t:EventEncounterData", new[] { "Assets/Data" })
                .Select(guid =>
                    AssetDatabase.LoadAssetAtPath<EventEncounterData>(AssetDatabase.GUIDToAssetPath(guid))
                )
                .SelectMany(e => e.Options.Select(option => (e.name, option)))
                .ToList();
    }
}
