using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Battle;
using Crookedile.UI.Campaign;
using Crookedile.Utilities;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>The real battle scene's opening, its last turn and its end: what is on screen, and when.</summary>
    public class BattleScreenTests : CampaignSceneTests
    {
        private CardChoiceRequest _asked;

        [TearDown]
        public void StopAsking() => EventBus.Unsubscribe<BattleStateChangedEvent>(AskAsTheBattleStarts);

        private void AskAsTheBattleStarts(BattleStateChangedEvent evt)
        {
            if (evt.Current != BattleState.Initialize)
                return;
            _asked = new CardChoiceRequest
            {
                Title = "Skim",
                Choices = RunState.Current.Deck.Take(1).ToList(),
                RequiredCount = 1,
                AllowFewer = true,
            };
            BattleManager.Current.RequestCardChoice(_asked).Forget();
        }

        [UnityTest]
        public IEnumerator ACardChoiceAskedAsTheBattleStartsOpensOverTheHand()
        {
            EventBus.Subscribe<BattleStateChangedEvent>(AskAsTheBattleStarts);
            yield return LoadBattle();
            yield return Until(IsOpen<CardPickerPanel>);
            var battle = BattleManager.Current;
            var hand = Object.FindFirstObjectByType<HandPanel>().Cards.ToList();

            Assert.IsTrue(IsOpen<CardPickerPanel>(), "the choice opened");
            Assert.IsFalse(SceneLoader.Instance.IsCovered, "the loading screen is gone");
            Assert.AreEqual(battle.PlayerDeck.Hand.Count, hand.Count, "the hand is dealt");
            Assert.IsTrue(hand.All(card => card.gameObject.activeInHierarchy && OnScreen(card.transform)), "every card is up");

            _asked.OnConfirmed(new List<CardData>());
            yield return Until(() => battle.CurrentState == BattleState.PlayerTurn);
            yield return null;
            CollectionAssert.AreEqual(hand, Object.FindFirstObjectByType<HandPanel>().Cards, "turn 1 keeps that hand");
        }

        [UnityTest]
        public IEnumerator TheTurnReadoutStaysClearOfTheMetersTitle()
        {
            yield return LoadBattle();
            var battle = BattleManager.Current;
            yield return Until(() => battle.CurrentState == BattleState.PlayerTurn);
            var meter = Object.FindFirstObjectByType<OpinionMeterUI>().transform;
            var title = (RectTransform)meter.Find("Title Banner");
            var pill = (RectTransform)meter.Find("Turn Pill");
            const int turns = 12;
            Set(battle, "_maxTurns", turns);
            for (int elapsed = 0; elapsed < turns; elapsed++)
            {
                Set(battle, "_playerTurnsElapsed", elapsed);
                EventBus.Publish(new TurnLimitUpdatedEvent());
                yield return null;
                yield return null;
                Assert.Greater(Edges(pill).min, Edges(title).max, $"turn {elapsed + 1} of {turns}");
            }
        }

        [UnityTest]
        public IEnumerator TheMeterStaysOnScreenWhenTheBattleEnds()
        {
            yield return LoadBattle();
            var battle = BattleManager.Current;
            yield return Until(() => battle.CurrentState == BattleState.PlayerTurn);
            var meter = Object.FindFirstObjectByType<OpinionMeterUI>().transform;

            battle.Opinion.RaiseDirect(battle.MaxOpinion);
            battle.RequestEndTurn();
            yield return Until(() => battle.CurrentState == BattleState.BattleEnd);
            yield return null;
            Assert.IsFalse(IsOpen<ChoicePopup>(), "the meter has a moment before the result");

            yield return Until(IsOpen<ChoicePopup>);
            Assert.IsTrue(IsOpen<ChoicePopup>(), "the result opened");
            Assert.IsTrue(meter.gameObject.activeInHierarchy && OnScreen(meter), "the meter is still up");
            var canvas = meter.GetComponent<Canvas>();
            Assert.Greater(canvas.sortingOrder, canvas.rootCanvas.sortingOrder, "drawn over the dimmer");
        }

        // With no run going, the scene fights its own test session.
        private static IEnumerator LoadBattle()
        {
            SceneLoader.Instance.LoadScene("main");
            yield return Until(() => SceneManager.GetActiveScene().name == "main" && BattleManager.Current != null);
        }

        private static bool IsOpen<T>()
            where T : Component => Object.FindFirstObjectByType<T>() != null;

        private static bool OnScreen(Transform piece) =>
            RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)piece.GetComponentInParent<Canvas>().rootCanvas.transform,
                RectTransformUtility.WorldToScreenPoint(null, piece.position),
                null
            );

        private static (float min, float max) Edges(RectTransform piece)
        {
            var corners = new Vector3[4];
            piece.GetWorldCorners(corners);
            return (corners[0].x, corners[2].x);
        }
    }
}
