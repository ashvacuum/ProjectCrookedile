using System.Linq;
using Crookedile.Data.Campaign;
using NUnit.Framework;
using UnityEditor;

namespace Crookedile.Tests
{
    /// <summary>What a player reads after an event choice: consequences, never the name of a flag.</summary>
    public class EventChoiceTextTests
    {
        [Test]
        public void NoEventEverShowsAFlagName()
        {
            var options = AssetDatabase
                .FindAssets("t:EventEncounterData", new[] { "Assets/Data" })
                .Select(guid =>
                    AssetDatabase.LoadAssetAtPath<EventEncounterData>(AssetDatabase.GUIDToAssetPath(guid))
                )
                .SelectMany(e => e.Options.Select(option => (e.name, option)))
                .ToList();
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
                "Gain 50 Funds\nThey'll remember that.",
                RunOutcome.DescribeForPlayer(envelope.Options[0].Outcomes)
            );
        }
    }
}
