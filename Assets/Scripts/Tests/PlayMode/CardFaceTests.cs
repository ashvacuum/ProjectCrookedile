#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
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
    /// <summary>The front of the real card prefabs: which parts a card wears, and how it tilts.</summary>
    public class CardFaceTests
    {
        private readonly List<Object> _objects = new();
        private CardVisualSettings _settings;

        [SetUp]
        public void SetUp() =>
            _settings = AssetDatabase.LoadAssetAtPath<CardVisualSettings>("Assets/Data/CardVisualSettings.asset");

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [Test]
        public void EveryPartHasASprite() => CollectionAssert.IsEmpty(_settings.MissingParts());

        [TestCase("Pressure", CardType.Pressure)]
        [TestCase("Rhetoric Variant", CardType.Rhetoric)]
        [TestCase("Policy Variant", CardType.Policy)]
        [TestCase("Heckle Variant", CardType.Heckle)]
        [TestCase("Scandal Variant", CardType.Scandal)]
        public void ACardWearsItsClassRarityAndTypeAndAReusedOneChangesThemAll(string prefab, CardType type)
        {
            var button = Button(prefab);
            foreach (string tag in new[] { "faithleader", "nepobaby", "actor", null })
            foreach (CardRarity rarity in System.Enum.GetValues(typeof(CardRarity)))
            {
                var card = Typed(type, rarity, tag);
                button.Initialize(card, 3, 1);

                Assert.AreSame(_settings.GetClassLook(card).Frame, Part(button, "Frame").sprite);
                Assert.AreSame(_settings.GetClassLook(card).Badge, Part(button, "Cost Badge").sprite);
                Assert.AreSame(_settings.GetTypeLook(type).InnerFrame(rarity), Part(button, "Inner Frame").sprite);
                Assert.AreSame(_settings.GetTypeLook(type).Burst, Part(button, "Backdrop").sprite);
                Assert.AreSame(_settings.GetRarityLook(card).Ribbon, Part(button, "Name Ribbon").sprite);
                Assert.AreSame(_settings.GetRarityLook(card).Gem, Part(button, "Gem").sprite);
                Assert.AreEqual(!card.IsJunk, Part(button, "Gem").enabled, "a Heckle or Scandal has no rarity");
                bool shines = rarity != CardRarity.Basic && !card.IsJunk;
                Assert.AreEqual(shines, Part(button, "Glow").enabled, $"{rarity} {type} glow");
                Assert.AreEqual(shines && rarity == CardRarity.Rare, Part(button, "Foil").enabled);
                Assert.IsFalse(Part(button, "Condition Rim").enabled);
            }
        }

        [Test]
        public void TheClassesHecklesAndScandalsDoNotShareAFrame()
        {
            Sprite Frame(CardType type, string tag) =>
                _settings.GetClassLook(Typed(type, CardRarity.Basic, tag)).Frame;
            var tags = new[] { "faithleader", "nepobaby", "actor", null };
            foreach (CardType own in new[] { CardType.Heckle, CardType.Scandal })
                Assert.AreEqual(1, tags.Select(tag => Frame(own, tag)).Distinct().Count(), $"{own} ignores the class");
            CollectionAssert.AllItemsAreUnique(
                tags.Select(tag => Frame(CardType.Pressure, tag))
                    .Append(Frame(CardType.Heckle, null))
                    .Append(Frame(CardType.Scandal, null))
                    .ToList()
            );
        }

        [Test]
        public void OnlyAnUnplayableCardHidesItsCostAndItsNameTakesTheRoom()
        {
            var button = Button("Pressure");
            var name = button.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "Card Name");
            float LeftOut(CardType type, params CardCost[] costs)
            {
                var card = Typed(type, CardRarity.Basic, null);
                Set(card, "_costs", costs.ToList());
                button.Initialize(card, 3, costs.Length == 0 ? 0 : costs[0].BaseAmount);
                Assert.AreEqual(!card.IsUnplayable, Badge().activeSelf, $"{type} badge");
                return name.margin.x;
            }
            GameObject Badge() => button.GetComponentsInChildren<Image>(true).Single(i => i.name == "Cost Badge").gameObject;
            CardCost Energy(int amount) => new(CostType.ActionPoints, amount);

            Assert.Greater(LeftOut(CardType.Pressure, Energy(0)), 0f, "a free card shows its 0");
            Assert.Greater(LeftOut(CardType.Heckle, Energy(1)), 0f);
            Assert.AreEqual(0f, LeftOut(CardType.Heckle));
            Assert.AreEqual(0f, LeftOut(CardType.Heckle, Energy(0)));
            Assert.AreEqual(0f, LeftOut(CardType.Scandal));
        }

        [Test]
        public void TheStripSaysWhoTheCardAimsAt()
        {
            var button = Button("Pressure");
            var words = button.GetComponentsInChildren<TMP_Text>(true).Single(text => text.name == "Target Text");
            string Label(params BattleEffect[] effects)
            {
                button.Initialize(Card(_objects, "Test card", CardType.Pressure, 1, effects), 3, 1);
                return words.text;
            }
            Assert.AreEqual("Self", Label(Make<DrawCardsEffect>()));
            Assert.AreEqual("Opinion", Label(Make<ApplyOpinionEffect>()), "Sway moves the shared meter");
            var hostile = Make<ApplyOpinionEffect>(("_target", TargetType.AllHostile));
            Assert.AreEqual("All Hostile", Label(Make<ApplyOpinionEffect>(), hostile), "a group beats the meter");
            Assert.AreEqual("All", Label(Make<ForEachEnemyWithStatusEffect>()));
            var delayed = Make<DelayedEffect>(("_effects", new List<BattleEffect> { hostile }));
            Assert.AreEqual("All Hostile", Label(delayed), "an effect answers for the ones it holds");
            var later = Make<DelayedEffect>(("_effects", new List<BattleEffect> { Make<ReduceHostilityEffect>() }));
            Assert.AreEqual("Self", Label(later), "nobody is picked until it fires");
        }

        [Test]
        public void ThePictureCoversTheWindowHoweverFarItSlides()
        {
            var button = Button("Pressure");
            foreach (var size in new[] { new Vector2Int(64, 64), new Vector2Int(96, 64), new Vector2Int(40, 64) })
            {
                var card = Typed(CardType.Pressure, CardRarity.Basic, null);
                var texture = new Texture2D(size.x, size.y);
                var picture = Sprite.Create(texture, new Rect(0, 0, size.x, size.y), Vector2.one * 0.5f);
                _objects.Add(texture);
                _objects.Add(picture);
                Set(card, "_artwork", picture);
                button.Initialize(card, 3, 1);

                Rect window = Part(button, "Art Window").rectTransform.rect;
                var art = Part(button, "Artwork").rectTransform;
                float slide = 33f * Mathf.Sin(16f * Mathf.Deg2Rad) - 0.01f;
                Assert.AreEqual((float)size.x / size.y, art.rect.width / art.rect.height, 0.001f, "keeps its shape");
                Vector2 low = art.anchoredPosition + art.rect.min,
                    high = art.anchoredPosition + art.rect.max;
                Assert.LessOrEqual(low.x, -window.width / 2f - slide);
                Assert.LessOrEqual(low.y, -window.height / 2f - slide);
                Assert.GreaterOrEqual(high.x, window.width / 2f + slide);
                Assert.GreaterOrEqual(high.y, window.height / 2f + slide);
            }
        }

        [UnityTest]
        public IEnumerator AHighlightedCardTiltsWithItsPartsAtTheirOwnDepthsAndSettlesFlat()
        {
            var button = Button("Pressure");
            button.Initialize(Typed(CardType.Pressure, CardRarity.Rare, "actor"), 3, 1);
            button.SetPickerMode(true);
            var face = button.GetComponentInChildren<CardFace>().transform;
            RectTransform ribbon = Part(button, "Name Ribbon").rectTransform,
                badge = Part(button, "Cost Badge").rectTransform,
                art = Part(button, "Artwork").rectTransform;
            Vector2 ribbonAt = ribbon.anchoredPosition,
                badgeAt = badge.anchoredPosition,
                artAt = art.anchoredPosition;

            button.Focus(); // as the gamepad does: with no pointer on it, the card sways
            Assert.AreEqual(CardTilt.Sway, button.Tilt);
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, face.localRotation), 1f);
            float ribbonSlide = ribbon.anchoredPosition.x - ribbonAt.x,
                badgeSlide = badge.anchoredPosition.x - badgeAt.x,
                artSlide = art.anchoredPosition.x - artAt.x;
            Assert.Greater(ribbonSlide, 0.5f);
            Assert.Greater(badgeSlide, ribbonSlide, "The badge floats higher than the ribbon.");
            Assert.Less(artSlide, 0f, "The picture sinks behind the frame.");

            button.Unfocus();
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, face.localRotation), 0.01f);
            Assert.AreEqual(ribbonAt, ribbon.anchoredPosition);
            Assert.AreEqual(artAt, art.anchoredPosition);
        }

        [Test]
        public void EveryCardsNameAndRulesFit()
        {
            var button = Button("Pressure");
            var texts = button
                .GetComponentsInChildren<TMP_Text>(true)
                .Where(text => text.name is "Card Name" or "Card Desc")
                .ToArray();
            Assert.AreEqual(2, texts.Length);
            var tooLong = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:CardData"))
            {
                var card = AssetDatabase.LoadAssetAtPath<CardData>(AssetDatabase.GUIDToAssetPath(guid));
                button.Initialize(card, 3, 1);
                foreach (var text in texts)
                {
                    text.ForceMeshUpdate();
                    if (text.isTextOverflowing)
                        tooLong.Add($"{card.name}: {text.name}");
                }
            }
            CollectionAssert.IsEmpty(tooLong);
        }

        [Test]
        public void ACueRecoloursTheGlowUntilItEnds()
        {
            var button = Button("Pressure");
            button.Initialize(Typed(CardType.Pressure, CardRarity.Basic, "actor"), 3, 1);
            Image glow = Part(button, "Glow"),
                rim = Part(button, "Condition Rim");
            Assert.IsFalse(glow.enabled || rim.enabled);

            button.SetCue(CardCue.Met);
            Assert.IsTrue(glow.enabled && rim.enabled);
            Assert.Greater(glow.color.g, glow.color.r, "green");
            button.SetCue(CardCue.Unmet);
            Assert.Greater(glow.color.r, glow.color.g, "red");
            button.SetCue(CardCue.None);
            Assert.IsFalse(glow.enabled || rim.enabled);

            button.Initialize(Typed(CardType.Pressure, CardRarity.Rare, "actor"), 3, 1);
            Color rare = glow.color;
            button.SetCue(CardCue.Met);
            Assert.AreNotEqual(rare, glow.color);
            button.SetCue(CardCue.None);
            Assert.AreEqual(rare, glow.color, "back to its rarity's glow");

            button.SetCue(CardCue.Unmet);
            button.Initialize(Typed(CardType.Pressure, CardRarity.Basic, "actor"), 3, 1);
            Assert.IsFalse(glow.enabled || rim.enabled, "a reused card carries no cue");
        }

        [UnityTest]
        public IEnumerator ACueSendsRipplesOutThatFadeAsTheyGo()
        {
            var button = Button("Pressure");
            button.Initialize(Typed(CardType.Pressure, CardRarity.Basic, "actor"), 3, 1);
            var ripples = button.GetComponentsInChildren<Image>(true).Where(i => i.name.StartsWith("Cue Ripple")).ToArray();
            Assert.IsNotEmpty(ripples);
            Assert.IsFalse(ripples.Any(ripple => ripple.enabled));

            button.SetCue(CardCue.Met);
            yield return null;
            Assert.IsTrue(ripples.All(ripple => ripple.enabled));
            var outward = ripples.OrderBy(ripple => ripple.transform.localScale.x).ToArray();
            Assert.Greater(outward[^1].transform.localScale.x, outward[0].transform.localScale.x);
            Assert.Less(outward[^1].canvasRenderer.GetAlpha(), outward[0].canvasRenderer.GetAlpha());

            button.SetCue(CardCue.None);
            Assert.IsFalse(ripples.Any(ripple => ripple.enabled));
        }

        [Test]
        public void AFaceDownCardShowsNothingOfItsFront()
        {
            var button = Button("Pressure");
            button.Initialize(Typed(CardType.Pressure, CardRarity.Rare, "actor"), 3, 1);
            var face = button.GetComponentInChildren<CardFace>().GetComponent<CanvasGroup>();
            button.SetFaceDown(true);
            Assert.AreEqual(0f, face.alpha);
            button.SetFaceDown(false);
            Assert.AreEqual(1f, face.alpha);
        }

        private CardButton Button(string prefab)
        {
            var canvas = new GameObject("Canvas", typeof(Canvas));
            _objects.Add(canvas);
            return Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<CardButton>($"Assets/Prefabs/Battle/CardPrefab {prefab}.prefab"),
                canvas.transform
            );
        }

        private CardData Typed(CardType type, CardRarity rarity, string tag)
        {
            var card = Card(_objects, "Test card", type, 1);
            Set(card, "_rarity", rarity);
            Set(card, "_tags", tag == null ? new List<string>() : new List<string> { tag });
            return card;
        }

        private static Image Part(CardButton button, string name) =>
            button.GetComponentsInChildren<Image>(true).Single(image => image.name == name);
    }
}
#endif
