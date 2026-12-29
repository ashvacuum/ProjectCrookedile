using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Campaign;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>
    /// People who take advantage of a candidate with Scandals: who gets stopped, that the visit still happens after,
    /// and what each way out costs. The chance is certain here, so nothing rides on the roll.
    /// </summary>
    public class ShakedownTests : EncounterPoolTestBase
    {
        private CampaignController _campaign;
        private RunState _run;
        private EventEncounterData _blackmail;
        private BattleEncounterData _debate;
        private Shakedown _shakedown;

        [SetUp]
        public void SetUp()
        {
            _blackmail = Stop<EventEncounterData>("blackmail");
            _debate = Stop<BattleEncounterData>("debate");
            _shakedown = new Shakedown();
            Set(_shakedown, "_event", _blackmail);
            Set(_shakedown, "_stops", new List<EncounterData> { _debate });
            var config = Make<OutreachConfig>("config");
            Set(config, "_shakedowns", new List<Shakedown> { _shakedown });
            Set(config, "_shakedownChances", new List<float> { 1f });
            UseConfig(config);
            _run = Run(out _campaign, Pool());
        }

        [TearDown]
        public void TearDown() => UseConfig(null);

        private static void UseConfig(OutreachConfig config) =>
            typeof(OutreachConfig)
                .GetField("_cached", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, config);

        private CardData Card(string name, CardType type)
        {
            var card = Make<CardData>(name);
            Set(card, "_id", name);
            Set(card, "_cardType", type);
            return card;
        }

        private AllyData Ally(string name)
        {
            var ally = Make<AllyData>(name);
            Set(ally, "_allyName", name);
            return ally;
        }

        private void CarryAScandal() => _run.Deck.Add(Card("Scandal", CardType.Scandal));

        [Test]
        public void OnlyACandidateWithAScandalIsStoppedAndTheRunRollsNothingOtherwise()
        {
            Assert.IsNull(_run.RollShakedown(_debate));
            var untouched = RunState.Create(OriginType.FaithLeader, null, isCampaignRun: true, seed: 1);
            Assert.AreEqual(untouched.Rng.Next(), _run.Rng.Next(), "a clean run's rolls are the same as ever");

            _run = Run(out _campaign, Pool());
            CarryAScandal();
            Assert.AreEqual(_blackmail, _run.RollShakedown(_debate));
        }

        [Test]
        public void OneStopADayNeverABossAndNeverSomewhereNobodyWaits()
        {
            CarryAScandal();
            var boss = Stop<BattleEncounterData>("boss");
            Set(boss, "_isBoss", true);
            Set(_shakedown, "_stops", new List<EncounterData> { _debate, boss });
            Assert.IsNull(_run.RollShakedown(boss));
            Assert.IsNull(_run.RollShakedown(Stop<EventEncounterData>("quiet place")));
            Assert.IsNotNull(_run.RollShakedown(_debate));
            Assert.IsNull(_run.RollShakedown(_debate), "once a day");
        }

        [Test]
        public void TheVisitWaitsForTheBlackmailerAndSurvivesASave()
        {
            CarryAScandal();
            _run.HoldUp(_debate, skips: true);
            _run.PayHushMoney(0);
            var saved = RunSaveData.FromBytes(_run.ToSaveData(_blackmail.ID, null).ToBytes());
            Assert.AreEqual(_debate.ID, saved.HeldUpVisitId);
            Assert.IsTrue(saved.HeldUpVisitSkips);
            Assert.AreEqual(1, saved.HushMoneyPaid);

            Assert.AreEqual(_debate, _run.ReleaseHeldUpVisit(out bool skips));
            Assert.IsTrue(skips);
            Assert.IsNull(_run.HeldUpVisit);
            Assert.IsFalse(_campaign.BeginHeldUpVisit(), "it goes ahead once");
        }

        [Test]
        public void AShakedownOpensFirstThenTheVisitThePlayerCameFor()
        {
            CarryAScandal();
            var visit = Stop<EventEncounterData>("visit");
            Set(_shakedown, "_stops", new List<EncounterData> { visit });
            _run.AddTodaysLocation(visit);
            Assert.IsTrue(_campaign.Enter(visit, chargeHours: false));
            Assert.AreEqual(_blackmail, _campaign.OpenEvent);

            _campaign.CloseEvent();
            _campaign.Advance();
            Assert.AreEqual(visit, _campaign.OpenEvent);
            Assert.AreEqual(1, _run.EventsVisitedToday, "the blackmailer doesn't use up a visit");
        }

        [Test]
        public void HushMoneyShowsItsPriceRisesEachTimeAndLocksWithoutTheFunds()
        {
            var pay = new PayHushMoneyOutcome();
            Set(pay, "_price", 40_000);
            Set(pay, "_raisePerPayment", 20_000);
            var option = new EventOption();
            Set(option, "_outcomes", new List<RunOutcome> { pay });

            _run.AdjustFunds(50_000 - _run.Funds);
            StringAssert.Contains("40,000", option.DescribeForChoice(_run));
            Assert.IsTrue(option.IsAvailable(_run));
            option.Apply(_run);
            Assert.AreEqual(10_000, _run.Funds);
            Assert.AreEqual(60_000, pay.PriceIn(_run));

            Assert.IsFalse(option.IsAvailable(_run));
            StringAssert.Contains("Needs", option.DescribeForChoice(_run));
            StringAssert.Contains("60,000", option.DescribeForChoice(_run));
        }

        [Test]
        public void AnAllyWhoAsksForMoneyIsNamedAndLeavesIfRefused()
        {
            CarryAScandal();
            Set(_shakedown, "_byAlly", true);
            _run.Allies.Clear();
            Assert.IsNull(_run.RollShakedown(_debate), "nobody to turn on you");

            var ally = Ally("Bodyguard");
            _run.Allies.Add(ally);
            Assert.AreEqual(_blackmail, _run.RollShakedown(_debate));
            var leave = new LoseBlackmailingAllyOutcome();
            StringAssert.Contains("Bodyguard", leave.GetTerms(_run));
            leave.Apply(_run);
            CollectionAssert.DoesNotContain(_run.Allies, ally);
        }

        [Test]
        public void EveryShippedShakedownCanBeAnsweredWithNoFundsAtAll()
        {
            UseConfig(null);
            CollectionAssert.IsNotEmpty(OutreachConfig.Current.Shakedowns);
            Assert.AreEqual(0f, OutreachConfig.Current.ShakedownChance(0));
            Assert.Greater(OutreachConfig.Current.ShakedownChance(3), OutreachConfig.Current.ShakedownChance(1));
            Assert.AreEqual(OutreachConfig.Current.ShakedownChance(3), OutreachConfig.Current.ShakedownChance(9));

            _run.AdjustFunds(-_run.Funds);
            _run.Deck.Clear();
            foreach (var shakedown in OutreachConfig.Current.Shakedowns)
                Assert.IsTrue(
                    shakedown.Event.Options.Any(option => option.IsAvailable(_run)),
                    $"{shakedown.Event.name} would trap a broke player"
                );
        }
    }
}
