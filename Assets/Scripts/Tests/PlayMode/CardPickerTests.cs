#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.UI.Battle;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>Choosing cards in the picker, on the real card prefab.</summary>
    public class CardPickerTests
    {
        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [Test]
        public void TwoCopiesOfOneCardCanBothBePicked()
        {
            var (picker, cards, confirm, _) = Picker();
            var card = Card(_objects, "Twin", CardType.Pressure, 1);
            List<CardData> picked = null;
            picker.Open("Discard 2", new[] { card, card }, 2, 2, "Discard", chosen => picked = chosen, skippable: false);
            var twins = cards.GetComponentsInChildren<CardButton>();

            twins[0].TryPlay();
            CollectionAssert.AreEqual(new[] { true, false }, twins.Select(IsMarked), "Only the copy picked is marked.");
            Assert.IsFalse(confirm.interactable);
            twins[1].TryPlay();
            CollectionAssert.AreEqual(new[] { true, true }, twins.Select(IsMarked));
            confirm.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { card, card }, picked);
        }

        [Test]
        public void AnUpgradePickShowsTheCardBeforeAndAfterThenTakesIt()
        {
            var (picker, cards, confirm, cancel) = Picker();
            var speech = Upgradeable("Speech");
            var rumour = Upgradeable("Rumour");
            CardData picked = null;
            picker.OpenSingle(
                "Upgrade a card",
                new[] { speech, rumour },
                "Choose",
                card => picked = card,
                skippable: false,
                previewFor: CardData.UpgradePreview
            );
            Assert.IsFalse(cancel.gameObject.activeSelf, "A pick that must be answered has no Cancel.");

            Shown(cards)[1].TryPlay();
            var page = Shown(cards).Select(button => button.CardData).ToList();
            Assert.AreEqual(2, page.Count, "Only the picked card, before and after.");
            Assert.AreSame(rumour, page[0]);
            Assert.AreEqual("Rumour", page[1].CardName);
            Assert.IsTrue(page[1].IsUpgraded);
            Assert.IsNull(picked, "Looking is not choosing.");

            cancel.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { speech, rumour }, Shown(cards).Select(button => button.CardData), "Back to the offer.");
            Assert.IsFalse(cancel.gameObject.activeSelf);
            Assert.IsFalse(confirm.interactable, "Nothing is picked after going back.");

            Shown(cards)[0].TryPlay();
            Assert.IsTrue(confirm.interactable);
            confirm.onClick.Invoke();
            Assert.AreSame(speech, picked, "The deck's own card is picked, not the preview.");
        }

        [UnityTest]
        public IEnumerator ACardLostWithThePickIsShownBesideItAndLeftAlone()
        {
            var (picker, cards, confirm, _) = Picker();
            var scandal = Card(_objects, "Undeclared", CardType.Pressure, 1);
            var tied = Card(_objects, "Mansion", CardType.Pressure, 1);
            CardData picked = null;
            picker.OpenSingle(
                "Bury one",
                new[] { scandal },
                "Choose",
                card => picked = card,
                skippable: false,
                goesWith: card => card == scandal ? tied : null
            );

            Shown(cards)[0].TryPlay();
            CollectionAssert.AreEqual(new[] { scandal, tied }, Shown(cards).Select(button => button.CardData));
            confirm.onClick.Invoke();
            yield return null;

            Assert.AreSame(scandal, picked);
            Assert.IsTrue(tied != null, "The tied card is the deck's own; the picker must not destroy it.");
        }

        [Test]
        public void ASkippablePickCanNameItsWayOutWithoutChangingTheNextPick()
        {
            var (picker, _, _, cancel) = Picker();
            var label = new GameObject("Label").AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(cancel.transform);
            label.text = "Cancel";
            var cards = new[] { Card(_objects, "Gift", CardType.Pressure, 1) };
            bool skipped = false;

            picker.OpenSingle("Choose a card to add", cards, "Choose", card => skipped = card == null, cancelLabel: "Skip");
            Assert.AreEqual("Skip", label.text);
            cancel.onClick.Invoke();
            Assert.IsTrue(skipped);

            picker.OpenSingle("Shred a card", cards, "Shred", null);
            Assert.AreEqual("Cancel", label.text);
        }

        [Test]
        public void ACardThatSatInAPickerIsStillShownInTheMiddle()
        {
            Picker();
            var canvas = Host("Canvas", typeof(Canvas));
            canvas.SetActive(true);
            var animator = Host("Animator").AddComponent<CardFlyAnimator>();
            Set(animator, "_rootCanvas", canvas.GetComponent<Canvas>());
            animator.gameObject.SetActive(true);
            var card = BattlePoolManager.Instance.RentCard(CardType.Pressure, canvas.transform);
            var rect = (RectTransform)card.transform;
            rect.anchorMin = rect.anchorMax = Vector2.up; // what a GridLayoutGroup leaves on its children

            animator.AnimateCardRemoved(card, null);

            Assert.AreEqual(0f, Vector2.Distance(canvas.transform.position, rect.position), 0.01f);
        }

        [UnityTest]
        public IEnumerator AnExhaustedCardsArtBurnsWithItsFrame()
        {
            Picker();
            var canvas = Host("Canvas", typeof(Canvas));
            canvas.SetActive(true);
            var animator = Host("Animator").AddComponent<CardFlyAnimator>();
            Set(animator, "_exhaustDuration", 0.3f);
            animator.gameObject.SetActive(true);
            var card = BattlePoolManager.Instance.RentCard(CardType.Pressure, canvas.transform);
            yield return null;
            var images = card.GetComponentsInChildren<Image>().Where(image => image.isActiveAndEnabled).ToList();
            var art = images.Where(image => image.GetComponentInParent<Mask>() is { } mask && mask.gameObject != image.gameObject);
            Assume.That(art, Is.Not.Empty, "The card's art sits in a Mask.");

            bool gone = false;
            animator.AnimateDiscardOut(card, () => gone = true, toExhaust: true);
            float Burnt(Image image) => image.materialForRendering.GetFloat("_Dissolve");
            while (!gone && images.Max(Burnt) < 0.3f)
                yield return null;
            Assert.IsFalse(gone);
            foreach (var image in images)
                Assert.AreEqual(images.Max(Burnt), Burnt(image), 0.001f, $"{image.name} burns with the rest of the card");

            while (!gone)
                yield return null;
            yield return null;
            foreach (var image in images)
                Assert.IsFalse(image.materialForRendering.HasFloat("_Dissolve"), $"{image.name} is whole again for the next card");
        }

        private CardData Upgradeable(string name)
        {
            var card = Card(_objects, name, CardType.Pressure, 1);
            Set(card, "_upgradedCosts", new List<CardCost> { new(CostType.ActionPoints, 0) });
            return card;
        }

        private static List<CardButton> Shown(Transform cards) => cards.GetComponentsInChildren<CardButton>().ToList();

        private (CardPickerPanel picker, Transform cards, Button confirm, Button cancel) Picker()
        {
            var pool = Host("Pool").AddComponent<BattlePoolManager>();
            Set(
                pool,
                "_pressureCardPrefab",
                AssetDatabase.LoadAssetAtPath<CardButton>("Assets/Prefabs/Battle/CardPrefab Pressure.prefab")
            );
            pool.gameObject.SetActive(true);

            var picker = Host("Picker", typeof(Canvas)).AddComponent<CardPickerPanel>();
            var cards = new GameObject("Cards", typeof(RectTransform)).transform;
            var confirm = new GameObject("Confirm", typeof(Button)).GetComponent<Button>();
            cards.SetParent(picker.transform);
            confirm.transform.SetParent(picker.transform);
            var cancel = new GameObject("Cancel", typeof(Button)).GetComponent<Button>();
            cancel.transform.SetParent(picker.transform);
            Set(picker, "cancelButton", cancel);
            Set(picker, "cardContainer", cards);
            Set(picker, "confirmButton", confirm);
            picker.gameObject.SetActive(true);
            return (picker, cards, confirm, cancel);
        }

        // Inactive, so its fields can be set before Awake reads them.
        private GameObject Host(string name, params System.Type[] components)
        {
            var host = new GameObject(name, components);
            host.SetActive(false);
            _objects.Add(host);
            return host;
        }

        private static bool IsMarked(CardButton card) =>
            (
                (Image)
                    typeof(CardButton)
                        .GetField("_selectionOutline", BindingFlags.Instance | BindingFlags.NonPublic)
                        .GetValue(card)
            ).enabled;
    }
}
#endif
