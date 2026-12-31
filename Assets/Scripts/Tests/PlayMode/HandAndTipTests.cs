#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Hints;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Battle;
using Crookedile.UI.Hints;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>
    /// What the battle screen shows around a play: card stacking, letting go of a target, the deal around a reshuffle,
    /// the card window's size, the Funds balance on the result screen and dismissing a hint.
    /// </summary>
    public class HandAndTipTests
    {
        private readonly List<Object> _objects = new();
        private string _saves;
        private CardHandLayout _hand;
        private List<CardButton> _cards;

        [SetUp]
        public void SetUp()
        {
            _saves = Path.Combine(Path.GetTempPath(), "crookedile-ui-" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.UseRoot(_saves);
            RunState.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                if (item != null)
                    Object.DestroyImmediate(item);
            _objects.Clear();
            RunState.Clear();
            SaveSystem.UseRoot(null);
            if (Directory.Exists(_saves))
                Directory.Delete(_saves, true);
        }

        [Test]
        public void AnAimedCardStaysInFrontWhenThePointerLeavesIt()
        {
            Deal(4);
            var first = _cards[0];
            var pointer = new PointerEventData(EventSystem.current);

            first.OnPointerEnter(pointer);
            first.TryPlay();
            Assert.AreSame(first, CardButton.ArmedCard);
            first.OnPointerExit(pointer);
            AssertOrder("the pointer on its way to an enemy", 1, 2, 3, 0);

            _cards[2].OnPointerEnter(pointer);
            _cards[2].OnPointerExit(pointer);
            AssertOrder("another card passed over while aiming", 1, 2, 3, 0);

            CardButton.DisarmCurrent();
            AssertOrder("the aim called off", 0, 1, 2, 3);
        }

        [Test]
        public void ACardBeingPlayedIgnoresThePointerAndStaysInFront()
        {
            Deal(4);
            var fly = Fly();
            var first = _cards[0];
            fly.PresentPlayed(first);
            _hand.ArrangeCards(_cards.Skip(1).ToList());

            Assert.IsFalse(first.isActiveAndEnabled, "The event system must not reach a card that left the hand.");
            Assert.IsFalse(first.GetComponent<CanvasGroup>().blocksRaycasts);
            _cards[1].Focus();
            var layer = first.transform.parent;
            Assert.AreSame(_hand.transform.parent, layer.parent);
            Assert.Greater(
                layer.GetSiblingIndex(),
                _hand.transform.GetSiblingIndex(),
                "It draws over the whole hand, a card held up by the pointer included."
            );
            _cards[1].Unfocus();
            AssertOrder("a card in play", 1, 2, 3);
        }

        [Test]
        public void ACardThatLeavesPlayLetsGoOfItsTarget()
        {
            Deal(2);
            var host = Own(new GameObject("Slot", typeof(RectTransform)));
            host.SetActive(false); // only its place as the arrow's target matters here
            var slot = host.AddComponent<EnemySlotUI>();
            _cards[0].TryPlay();
            slot.SetTargeted(true);
            Assert.IsTrue(CardButton.IsTargeting);
            Assert.AreSame(slot, EnemySlotUI.TargetedSlot);

            _cards[0].gameObject.SetActive(false);

            Assert.IsNull(CardButton.ArmedCard);
            Assert.IsFalse(CardButton.IsTargeting);
            Assert.IsNull(EnemySlotUI.TargetedSlot);
        }

        [UnityTest]
        public IEnumerator TheHostilityDrawComesFromTheEnemyAfterTheNormalDraw()
        {
            Deal(3);
            var fly = Fly();
            var slot = Own(new GameObject("Enemy")).transform;
            slot.position = new Vector3(400f, 300f, 0f);
            fly.EnemySlot = i => i == 2 ? slot : null;
            Set(fly, "_hostilityDrawDelay", 0.3f);
            var paid = new List<int>();
            int normal = -1;
            int launched = 0;
            void OnLaunch(DrawnCardLaunchedEvent _) => launched++;
            void OnPaid(HostilityCardLaunchedEvent evt)
            {
                normal = launched - 1;
                paid.Add(evt.EnemyIndex);
                Assert.Less(Vector3.Distance(slot.position, _cards[2].transform.position), 1f, "it leaves the enemy's slot");
            }
            EventBus.Subscribe<DrawnCardLaunchedEvent>(OnLaunch);
            EventBus.Subscribe<HostilityCardLaunchedEvent>(OnPaid);
            try
            {
                fly.AnimateDrawIn(_cards, _cards, _hand, new Dictionary<CardButton, int> { [_cards[2]] = 2 });
                float wait = Time.time + 0.25f;
                while (Time.time < wait)
                    yield return null;
                Assert.IsEmpty(paid, "the bonus card waits for its own beat");
                float give = Time.time + 3f;
                while (paid.Count == 0 && Time.time < give)
                    yield return null;
                CollectionAssert.AreEqual(new[] { 2 }, paid);
                Assert.AreEqual(2, normal, "both normal cards are dealt first");
            }
            finally
            {
                EventBus.Unsubscribe<DrawnCardLaunchedEvent>(OnLaunch);
                EventBus.Unsubscribe<HostilityCardLaunchedEvent>(OnPaid);
                fly.FinishDraw();
            }
        }

        [UnityTest]
        public IEnumerator TheRestOfTheDealWaitsForTheReshuffle()
        {
            Deal(5);
            var fly = Fly();
            int launched = 0;
            int launchedAtShuffle = -1;
            void OnLaunch(DrawnCardLaunchedEvent _) => launched++;
            EventBus.Subscribe<DrawnCardLaunchedEvent>(OnLaunch);
            try
            {
                // Two cards were still in the deck when it ran out.
                fly.QueueReshuffle(
                    2,
                    () =>
                    {
                        launchedAtShuffle = launched;
                        Set(fly, "_reshuffleLandsAt", Time.time + 0.5f);
                    }
                );
                fly.AnimateDrawIn(_cards, _cards, _hand);
                float give = Time.time + 3f;
                while (launchedAtShuffle < 0 && Time.time < give)
                    yield return null;
                Assert.AreEqual(2, launchedAtShuffle, "The cards left in the deck are dealt first.");

                float wait = Time.time + 0.35f;
                while (Time.time < wait)
                    yield return null;
                Assert.AreEqual(2, launched, "Nothing is dealt until the last card has landed on the deck.");

                give = Time.time + 3f;
                while (launched < 5 && Time.time < give)
                    yield return null;
                Assert.AreEqual(5, launched);
            }
            finally
            {
                EventBus.Unsubscribe<DrawnCardLaunchedEvent>(OnLaunch);
                fly.FinishDraw();
            }
        }

        [Test]
        public void TheCardWindowFitsItsCardsUpToFullSize()
        {
            var grid = Own(new GameObject("Grid", typeof(RectTransform))).AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(220f, 308f);
            grid.spacing = new Vector2(24f, 24f);
            grid.padding = new RectOffset(24, 24, 24, 24);
            var full = new Vector2(1520f, 960f);
            var around = new Vector2(60f, 200f);

            var one = CardWindow.SizeFor(1, full, around, grid);
            var three = CardWindow.SizeFor(3, full, around, grid);
            var eight = CardWindow.SizeFor(8, full, around, grid);

            Assert.AreEqual(60f + 48f + 220f, one.x, 2f);
            Assert.AreEqual(200f + 48f + 308f, one.y, 2f);
            Assert.AreEqual(60f + 48f + 3 * 220f + 2 * 24f, three.x, 2f);
            Assert.AreEqual(one.y, three.y, 0.01f);
            Assert.Greater(eight.y, three.y);
            Assert.AreEqual(full.y, CardWindow.SizeFor(60, full, around, grid).y, 0.01f);
            Assert.LessOrEqual(CardWindow.SizeFor(60, full, around, grid).x, full.x);
        }

        [UnityTest]
        public IEnumerator ClaimingFundsCountsTheBalanceUp()
        {
            var run = RunState.Create(OriginType.FaithLeader, new List<CardData>(), isCampaignRun: true, seed: 1);
            run.AdjustFunds(100 - run.Funds);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Post Battle Rewards.prefab");
            var row = prefab.GetComponentInChildren<ResultSummary>(true).gameObject;
            var canvas = Own(new GameObject("Canvas", typeof(Canvas)));
            var summary = Object.Instantiate(row, canvas.transform).GetComponent<ResultSummary>();
            var balance = summary.transform.Find("Coins/Value").GetComponent<TMP_Text>();
            var change = summary.transform.Find("Coins/Change").GetComponent<TMP_Text>();

            summary.Show(null, 0, run.Funds, 40, 0);
            Assert.AreEqual("₱100", balance.text);
            Assert.AreEqual("+₱40", change.text);
            Assert.IsTrue(change.gameObject.activeSelf);

            run.AdjustFunds(40);
            float give = Time.realtimeSinceStartup + 3f;
            while (balance.text != "₱140" && Time.realtimeSinceStartup < give)
                yield return null;
            Assert.AreEqual("₱140", balance.text);
            Assert.IsFalse(change.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator AHintIsDismissedByItsButtonAndStaysDismissed()
        {
            var panel = Own(Object.Instantiate(Resources.Load<GameObject>("UI/HintPanel"))).GetComponent<HintPanel>();
            var hint = ScriptableObject.CreateInstance<HintData>();
            _objects.Add(hint);
            Set(hint, "_id", "test-hint");
            Set(hint, "_text", "A test hint.");
            var show = typeof(HintPanel).GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic);
            show.Invoke(panel, new object[] { hint });
            yield return null;

            var card = panel.transform.Find("Card").GetComponent<CanvasGroup>();
            var button = panel.GetComponentsInChildren<Button>().Single();
            Assert.IsTrue(card.blocksRaycasts);
            button.onClick.Invoke();
            Assert.IsFalse(card.blocksRaycasts);

            SaveSystem.UseRoot(_saves); // a reload
            CollectionAssert.Contains(SaveSystem.ActiveProfile.SeenHints, "test-hint");
        }

        // A hand of cards that each need an enemy chosen, on the real card prefab.
        private void Deal(int count)
        {
            var canvas = Own(new GameObject("Hand test", typeof(Canvas)));
            _hand = new GameObject("Hand", typeof(RectTransform)).AddComponent<CardHandLayout>();
            _hand.transform.SetParent(canvas.transform, false);
            var prefab = AssetDatabase.LoadAssetAtPath<CardButton>("Assets/Prefabs/Battle/CardPrefab Pressure.prefab");
            _cards = new List<CardButton>();
            for (int i = 0; i < count; i++)
            {
                var data = Card(_objects, "Card " + i, CardType.Pressure, 1, Make<RaiseTargetHostilityEffect>());
                var button = Object.Instantiate(prefab, _hand.transform);
                button.Initialize(data, 3, 1);
                _cards.Add(button);
            }
            Assert.IsTrue(_cards[0].CardData.NeedsChosenEnemy, "These tests aim a card.");
            _hand.ArrangeCards(_cards);
        }

        private CardFlyAnimator Fly() => Own(new GameObject("Fly")).AddComponent<CardFlyAnimator>();

        private GameObject Own(GameObject go)
        {
            _objects.Add(go);
            return go;
        }

        private void AssertOrder(string when, params int[] cards) =>
            CollectionAssert.AreEqual(
                cards.Select(i => _cards[i].CardData.CardName),
                _hand.transform.Cast<Transform>().Select(t => t.GetComponent<CardButton>().CardData.CardName),
                "Back to front with " + when
            );
    }
}
#endif
