using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using Crookedile.UI.Campaign;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>The map warns of an elite before the player goes, unless an event's choice is what leads there.</summary>
    public class EliteMarkerTests : CampaignSceneTests
    {
        [UnityTest]
        public IEnumerator AnEliteIsMarked_ButAnEventThatLeadsToOneIsNot()
        {
            SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 7, skipIntro: true);
            yield return SceneManager.LoadSceneAsync("campaign");
            var pins = Object.FindFirstObjectByType<LocationPinsView>();
            yield return Until(() => pins.HasPins);

            var elite = Location<BattleEncounterData>("Elite fight", ("_isElite", true));
            var fight = Location<BattleEncounterData>("Normal fight");
            var leadsToElite = Make<EventOption>(
                ("_outcomes", new List<RunOutcome> { Make<GoToEncounterOutcome>(("_encounter", elite)) })
            );
            var trap = Location<EventEncounterData>("Trap", ("_options", new List<EventOption> { leadsToElite }));

            pins.Show(new EncounterData[] { elite, fight, trap });
            Assert.IsTrue(HasCrown(pins, elite));
            Assert.IsFalse(HasCrown(pins, fight));
            Assert.IsFalse(HasCrown(pins, trap));

            var card = Object.FindFirstObjectByType<LocationCard>(FindObjectsInactive.Include);
            var (narrow, crushing) = OriginDatabase.Shared.EliteLossCredibility;
            string stakes = $"Losing costs {narrow} to {crushing} Credibility";
            card.Show(elite);
            Assert.AreEqual("Elite", Text(card, "_kind"));
            StringAssert.Contains(stakes, Text(card, "_notes"));
            card.Show(fight);
            Assert.AreEqual("Battle", Text(card, "_kind"));
            StringAssert.DoesNotContain(stakes, Text(card, "_notes"));
            card.Show(trap);
            Assert.AreEqual("Event", Text(card, "_kind"));
            StringAssert.DoesNotContain(stakes, Text(card, "_notes"));

            pins.Show(null);
            card.Show(null);
            foreach (var location in new EncounterData[] { elite, fight, trap })
                Object.Destroy(location);
        }

        private static T Location<T>(string name, params (string field, object value)[] fields)
            where T : EncounterData
        {
            var location = ScriptableObject.CreateInstance<T>();
            Set(location, "_id", name);
            Set(location, "_displayName", name);
            foreach (var (field, value) in fields)
                Set(location, field, value);
            return location;
        }

        private static bool HasCrown(LocationPinsView pins, EncounterData location) =>
            pins.transform.Cast<Transform>().Last(pin => pin.name == location.LocalizedName).Find("Circle/Elite Crown").gameObject.activeSelf;

        private static string Text(LocationCard card, string field) =>
            (
                (TMP_Text)
                    typeof(LocationCard).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(card)
            ).text;
    }
}
