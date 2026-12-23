#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.UI.Battle;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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
            Set(picker, "cardContainer", cards);
            Set(picker, "confirmButton", confirm);
            picker.gameObject.SetActive(true);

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
