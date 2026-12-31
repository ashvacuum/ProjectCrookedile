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
            Set(card, "_cardName", name);
            Set(card, "_cardType", type);
            return card;
        }

        private AllyData Ally(string name)
        {
            var ally = Make<AllyData>(name);
            Set(ally, "_allyName", name);
            return ally;
        }

        // A Scandal and the card it becomes when its story breaks.
        private (CardData hidden, CardData breaking) Story(string name)
        {
            var hidden = Card(name, CardType.Scandal);
            var breaking = Card($"Breaking {name}", CardType.Scandal);
            Set(hidden, "_breaksInto", breaking);
            Set(breaking, "_brokeFrom", hidden);
            return (hidden, breaking);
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
        public void ABrokenStorySwapsTheScandalForItsCardAndNamesIt()
        {
            var (hidden, breaking) = Story("Ghost Project");
            _run.Deck.Clear();
            _run.Deck.Add(hidden);
            Assert.IsNotNull(_run.RollShakedown(_debate));
            Assert.AreEqual(hidden, _run.StoryHeld);

            var outcome = new BreakStoryOutcome();
            outcome.Apply(_run);

            CollectionAssert.AreEqual(new[] { breaking }, _run.Deck);
            StringAssert.Contains(hidden.LocalizedName, outcome.GetPlayerText());
            StringAssert.Contains(hidden.LocalizedName, _run.NameTheStory("a folder marked {scandal}"));
            Assert.IsNull(_run.BreakStory(), "a story breaks once");
        }

        [Test]
        public void ABrokenStoryDrawsNoBlackmailButStillCountsAsAScandal()
        {
            var (_, breaking) = Story("Ghost Project");
            _run.Deck.Clear();
            _run.Deck.Add(breaking);
            Assert.IsNull(_run.RollShakedown(_debate), "nothing left to sell");
            Assert.AreEqual(1, _run.ScandalCount, "it still steers debate rewards");
        }

        [Test]
        public void ABrokenStoryCannotLeaveTheDeck()
        {
            var (hidden, breaking) = Story("Ghost Project");
            _run.Deck.Clear();
            _run.Deck.Add(breaking);
            _run.RemoveCardFromDeck(breaking);
            CollectionAssert.AreEqual(new[] { breaking }, _run.Deck);
            CollectionAssert.IsEmpty(_run.GetRemovableCards(CardType.Scandal));

            var bury = new RemoveChosenCardOutcome();
            Set(bury, "_restrictType", true);
            Assert.IsFalse(bury.CanApply(_run), "nothing to bury");
            _run.Deck.Add(hidden);
            Assert.IsTrue(bury.CanApply(_run));
            bury.Apply(_run);
            CollectionAssert.AreEqual(new[] { hidden }, _run.PendingCardChoice.Candidates);
        }

        [Test]
        public void AStoryDiesOnTheThirdMorningAndTakesOnlyItsOwnCard()
        {
            var (hidden, breaking) = Story("Ghost Project");
            _run.Deck.Clear();
            _run.Deck.Add(hidden);
            _run.Deck.Add(hidden);
            int day = _run.Day;
            _run.BreakScandal(hidden);
            Assert.AreEqual(3, _run.StoryDaysLeft(breaking));
            StringAssert.Contains("3 days left", breaking.Description);

            _run.AdvanceDay();
            _run.BreakScandal(hidden);
            _run.AdvanceDay();
            CollectionAssert.AreEqual(new[] { breaking, breaking }, _run.Deck);
            Assert.AreEqual(1, _run.StoryDaysLeft(breaking), "the first to go counts");
            CollectionAssert.IsEmpty(_run.StoriesDeadToday);

            _run.AdvanceDay();
            Assert.AreEqual(day + 3, _run.Day);
            CollectionAssert.AreEqual(new[] { breaking }, _run.Deck, "the later story is still news");
            CollectionAssert.AreEqual(new[] { breaking }, _run.StoriesDeadToday);

            _run.AdvanceDay();
            CollectionAssert.IsEmpty(_run.Deck);
            _run.AdvanceDay();
            CollectionAssert.IsEmpty(_run.StoriesDeadToday, "told once");
        }

        [Test]
        public void AStoryNeverDiesWhenTheConfigSaysSo()
        {
            var (hidden, breaking) = Story("Ghost Project");
            Set(OutreachConfig.Current, "_storyDays", 0);
            _run.Deck.Clear();
            _run.Deck.Add(hidden);
            _run.BreakScandal(hidden);
            for (int i = 0; i < 5; i++)
                _run.AdvanceDay();
            CollectionAssert.AreEqual(new[] { breaking }, _run.Deck);
            Assert.AreEqual(0, _run.StoryDaysLeft(breaking));
        }

        [Test]
        public void ABrokenStoryLetsGoOfTheCardItWasTiedTo()
        {
            var (hidden, breaking) = Story("Invalid SALN");
            var rare = Card("Rare", CardType.Pressure);
            _run.Deck.Clear();
            _run.Deck.Add(rare);
            _run.AddTiedScandal(hidden);
            Assume.That(_run.TiedTo(hidden), Is.EqualTo(rare));

            Assert.AreEqual(breaking, _run.BreakScandal(hidden));

            CollectionAssert.AreEquivalent(new[] { rare, breaking }, _run.Deck);
            Assert.IsNull(_run.TiedTo(rare));
        }

        [Test]
        public void EveryScandalARunCanHoldBreaksIntoACardWithNoPriceOfItsOwn()
        {
            var hidden = CardDatabase
                .Shared.GetAll()
                .Where(card => card != null && card.IsHiddenScandal && card.BreaksInto != null)
                .ToList();
            Assert.AreEqual(9, hidden.Count);
            foreach (var card in hidden)
            {
                var breaking = card.BreaksInto;
                Assert.AreEqual(card, breaking.BrokeFrom, card.CardName);
                Assert.AreEqual(CardType.Scandal, breaking.CardType, card.CardName);
                Assert.Greater(breaking.Latch, card.Latch, $"{card.CardName} hurts more to hold once it is out");
                CollectionAssert.IsEmpty(breaking.Passives, card.CardName);
                CollectionAssert.IsNotEmpty(breaking.Effects, card.CardName);
                Assert.AreEqual(card.Artwork, breaking.Artwork, card.CardName);
                StringAssert.Contains(card.LocalizedName, breaking.LocalizedName);
                Assert.IsFalse(CardDatabase.IsAcquirable(breaking), $"only the news makes {breaking.CardName}");
            }

            var handedOut = OutreachConfigOnDisk()
                .DirtyMoves.SelectMany(move => move.Outcomes)
                .Select(o => o is GainTiedScandalOutcome tied ? tied.Scandal : (o as GainCardOutcome)?.Card)
                .Where(card => card != null && card.CardType == CardType.Scandal);
            foreach (var card in handedOut)
                Assert.IsNotNull(card.BreaksInto, $"{card.CardName} comes from a dirty move");
        }

        [Test]
        public void ThePressAndAnAllyCanBreakAStoryAndNameItFirst()
        {
            var breaking = OutreachConfigOnDisk()
                .Shakedowns.Where(s => s.Event.Options.SelectMany(option => option.Outcomes).Any(Breaks))
                .ToList();
            Assert.AreEqual(1, breaking.Count(s => s.ByAlly), "an ally");
            Assert.AreEqual(1, breaking.Count(s => !s.ByAlly), "the press");
            foreach (var shakedown in breaking)
                StringAssert.Contains("{scandal}", shakedown.Event.LocalizedBody, shakedown.Event.name);

            static bool Breaks(RunOutcome outcome) =>
                outcome is BreakStoryOutcome || (outcome is CoinFlipOutcome flip && flip.OnFailure.Any(Breaks));
        }

        // The shipped config: SetUp puts a test one in its place.
        private static OutreachConfig OutreachConfigOnDisk() => Resources.Load<OutreachConfig>("OutreachConfig");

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
