using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>What a Scandal buys: cards and allies that fit the build, skipped debates, and the SALN's tie.</summary>
    public class DirtyRewardTests
    {
        private readonly List<Object> _created = new List<Object>();
        private RunState _run;

        [SetUp]
        public void SetUp() => _run = RunState.Create(OriginType.FaithLeader, null);

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in _created)
                Object.DestroyImmediate(asset);
            _created.Clear();
            RunState.Clear();
        }

        private CardData Card(string name, CardType type, CardRarity rarity)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            _created.Add(card);
            card.name = name;
            foreach (var (field, value) in new (string, object)[] { ("_id", name), ("_cardType", type), ("_rarity", rarity) })
                typeof(CardData).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(card, value);
            return card;
        }

        [Test]
        public void ATiedScandalTakesTheBestCardDownWithItEitherWayRound()
        {
            var basic = Card("Basic", CardType.Pressure, CardRarity.Basic);
            var rare = Card("Rare", CardType.Pressure, CardRarity.Rare);
            var saln = Card("SALN", CardType.Scandal, CardRarity.Basic);
            foreach (var first in new[] { saln, rare })
            {
                _run.Deck.Clear();
                _run.AddCardToDeck(basic);
                _run.AddCardToDeck(rare);
                _run.AddTiedScandal(saln);
                Assert.AreEqual(rare, _run.TiedTo(saln), "the best rarity is what goes undeclared");

                _run.RemoveCardFromDeck(first);

                CollectionAssert.AreEqual(new[] { basic }, _run.Deck, $"losing {first.name} loses both");
                Assert.IsNull(_run.TiedTo(saln));
            }
        }

        [Test]
        public void ATiedScandalWithNothingToTieIsAnOrdinaryOne()
        {
            var saln = Card("SALN", CardType.Scandal, CardRarity.Basic);
            _run.Deck.Clear();
            _run.AddTiedScandal(saln);
            Assert.IsNull(_run.TiedTo(saln));
            _run.RemoveCardFromDeck(saln);
            Assert.IsEmpty(_run.Deck);
        }

        [Test]
        public void EveryScandalADirtyMoveHandsOutCanBePlayed()
        {
            var scandals = OutreachConfig
                .Current.DirtyMoves.SelectMany(move => move.Outcomes)
                .Select(outcome =>
                    outcome is GainCardOutcome gain ? gain.Card : (outcome as GainTiedScandalOutcome)?.Scandal
                )
                .Where(card => card != null && card.CardType == CardType.Scandal)
                .ToList();
            CollectionAssert.IsNotEmpty(scandals);
            foreach (var scandal in scandals)
            {
                Assert.IsFalse(scandal.IsUnplayable, scandal.CardName);
                Assert.Greater(scandal.EnergyCost.BaseAmount, 0, scandal.CardName);
            }
        }

        [Test]
        public void NoEnemyHandsOutAScandal()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyMoveData", new[] { "Assets/Data" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (string used in AssetDatabase.GetDependencies(path, recursive: false))
                    if (AssetDatabase.LoadAssetAtPath<CardData>(used) is { } card)
                        Assert.AreNotEqual(CardType.Scandal, card.CardType, $"{path} gives {card.CardName}");
            }
        }

        [Test]
        public void AFixedDebateIsSkippedOnceAndNeverABoss()
        {
            var debate = ScriptableObject.CreateInstance<BattleEncounterData>();
            _created.Add(debate);
            Assert.IsFalse(_run.CanSkip(debate), "nothing fixed yet");
            _run.FixDebates(1);
            Assert.IsTrue(_run.CanSkip(debate));
            int funds = _run.Funds;
            _run.SkipDebate(debate);
            Assert.IsFalse(_run.CanSkip(debate), "the fix is spent");
            Assert.AreEqual(RunState.CardChoiceKind.Gain, _run.PendingCardChoice.Kind, "its reward card is still offered");
            Assert.AreEqual(CardDatabase.Shared.Rewards.DefaultOfferCount, _run.PendingCardChoice.Candidates.Count);
            Assert.AreEqual(funds, _run.Funds, "no Funds");
            CollectionAssert.IsEmpty(_run.PendingAllyOffer, "no ally");
        }

        [Test]
        public void EveryPillarHasAKeyCardAndAllyItsClassCanGet()
        {
            var pillars = Resources.Load<PillarConfig>("PillarConfig").Pillars;
            foreach (var origin in new[] { OriginType.FaithLeader, OriginType.NepoBaby, OriginType.Actor })
                Assert.AreEqual(3, pillars.Count(pillar => pillar.Origin == origin), origin.ToString());
            foreach (var pillar in pillars)
            {
                CollectionAssert.IsNotEmpty(pillar.KeyCards, pillar.Name);
                CollectionAssert.IsNotEmpty(pillar.KeyAllies, pillar.Name);
                CollectionAssert.AllItemsAreNotNull(pillar.Cards, pillar.Name);
                CollectionAssert.IsSubsetOf(pillar.KeyCards, pillar.Cards, pillar.Name);
                var offer = CardDatabase.Shared.DrawForPillars(new[] { pillar }, 3, new List<CardData>(), new System.Random(1));
                Assert.AreEqual(3, offer.Count, pillar.Name);
                CollectionAssert.Contains(offer, pillar.KeyCards[0], pillar.Name);
                CollectionAssert.IsSubsetOf(offer, pillar.Cards, pillar.Name);
            }
        }

        [Test]
        public void KeyCardsFollowTheDeck()
        {
            foreach (var pillar in PillarConfig.Current.Pillars.Where(pillar => pillar.Origin == OriginType.FaithLeader))
            {
                _run.Deck.Clear();
                _run.Deck.AddRange(pillar.Cards);
                CollectionAssert.AreEqual(new[] { pillar }, PillarConfig.Current.LeadingIn(_run));
            }
        }

        [Test]
        public void ADeckWithNoBuildYetIsOfferedAKeyCardOfEach()
        {
            _run.Deck.Clear();
            var builds = PillarConfig.Current.LeadingIn(_run);
            Assert.AreEqual(3, builds.Count);
            var offer = CardDatabase.Shared.DrawForPillars(builds, 3, _run.Deck, new System.Random(1));
            Assert.AreEqual(3, offer.Count);
            foreach (var build in builds)
                Assert.IsTrue(offer.Any(build.KeyCards.Contains), build.Name);
        }

        [Test]
        public void AScandalsKeyCardArrivesUpgradedAndStaysSoAcrossASave()
        {
            var outcome = OutreachConfig.Current.DirtyMoves.SelectMany(move => move.Outcomes).OfType<OfferKeyCardsOutcome>().First();
            outcome.Apply(_run);
            var offered = _run.PendingCardChoice.Candidates;
            Assert.IsTrue(offered.TrueForAll(card => card.IsUpgraded || !card.CanUpgrade));

            var back = RunState.Restore(RunSaveData.FromBytes(_run.ToSaveData().ToBytes()), SaveContent.Load(null), out _, out _);
            CollectionAssert.AreEqual(offered.Select(card => card.ID), back.PendingCardChoice.Candidates.Select(card => card.ID));
            CollectionAssert.AreEqual(
                offered.Select(card => card.IsUpgraded),
                back.PendingCardChoice.Candidates.Select(card => card.IsUpgraded)
            );

            var picked = back.PendingCardChoice.Candidates[0];
            back.ResolveCardChoice(picked);
            Assert.IsTrue(back.Deck.Contains(picked));
        }

        [Test]
        public void EachScandalMakesOneMoreRewardCardFitTheBuild()
        {
            var cards = CardDatabase.Shared;
            List<CardData> Offer(int seed, RunState run) =>
                cards.GenerateRewardOffer(OriginType.FaithLeader, 3, rng: new System.Random(seed), buildFor: run);
            var everything = cards.GenerateRewardOffer(OriginType.FaithLeader, 999, rng: new System.Random(1));
            foreach (var pillar in PillarConfig.Current.Pillars.Where(pillar => pillar.Origin == OriginType.FaithLeader))
                for (int scandals = 0; scandals <= 3; scandals++)
                    for (int seed = 0; seed < 15; seed++)
                    {
                        _run.Deck.Clear();
                        _run.Deck.AddRange(pillar.Cards);
                        for (int i = 0; i < scandals; i++)
                            _run.Deck.Add(Card($"Scandal {i}", CardType.Scandal, CardRarity.Basic));
                        var offer = Offer(seed, _run);
                        CollectionAssert.AllItemsAreUnique(offer);
                        if (scandals == 0)
                            CollectionAssert.AreEqual(Offer(seed, null), offer, "a clean run's offer is the ordinary one");
                        for (int i = 0; i < scandals; i++)
                            Assert.IsTrue(
                                pillar.Cards.Contains(offer[i])
                                    || !everything
                                        .Except(offer.Take(i))
                                        .Any(card => card.Rarity == offer[i].Rarity && pillar.Cards.Contains(card)),
                                $"{pillar.Name}, {scandals} Scandals, seed {seed}: {offer[i].CardName}"
                            );
                    }
        }
    }
}
