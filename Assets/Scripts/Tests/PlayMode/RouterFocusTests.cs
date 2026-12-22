using System.Collections;
using Crookedile.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Crookedile.Tests
{
    /// <summary>
    /// The router owns gamepad focus across the popup stack: closing a popup gives focus back to
    /// what had it, and focus that wanders out of the top popup is pulled back in. A popup can open
    /// again as it closes.
    /// </summary>
    public class RouterFocusTests
    {
        private sealed class TestView : UIView
        {
            public System.Action Popped;

            public override void OnPopped() => Popped?.Invoke();
        }

        private GameObject _root;
        private EventSystem _events;
        private UIRouter _router;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Router focus test", typeof(Canvas));
            // The game reads EventSystem.current (the dev console keeps a persistent one); use it if present.
            _events = EventSystem.current;
            if (_events == null)
            {
                _events = new GameObject(
                    "EventSystem",
                    typeof(EventSystem)
                ).GetComponent<EventSystem>();
                _events.transform.SetParent(_root.transform);
            }
            _router = new GameObject(
                "Router",
                typeof(RectTransform),
                typeof(UIRouter)
            ).GetComponent<UIRouter>();
            _router.transform.SetParent(_root.transform, false);
        }

        [TearDown]
        public void TearDown()
        {
            _events.SetSelectedGameObject(null);
            Object.Destroy(_root);
        }

        private Button MakeButton(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Button>();
        }

        private TestView MakePopup(string name, params string[] buttons)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(_router.transform, false);
            var view = go.AddComponent<TestView>();
            foreach (var b in buttons)
                MakeButton(go.transform, b);
            go.SetActive(false);
            return view;
        }

        private static IEnumerator Frames(int n = 3)
        {
            for (int i = 0; i < n; i++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator ClosingAPopupGivesFocusBack()
        {
            var menuButton = MakeButton(_router.transform, "Settings button");
            var settings = MakePopup("Settings", "Close");
            _events.SetSelectedGameObject(menuButton.gameObject);

            _router.PushPopup(settings);
            _events.SetSelectedGameObject(settings.transform.Find("Close").gameObject);
            yield return Frames();
            _router.ClosePopup(settings);
            _events.SetSelectedGameObject(null); // what views do in OnPopped
            yield return Frames();

            Assert.AreEqual(menuButton.gameObject, _events.currentSelectedGameObject);
        }

        [UnityTest]
        public IEnumerator FocusThatLeavesTheTopPopupIsPulledBack()
        {
            var boardButton = MakeButton(_router.transform, "Discard pile");
            var reward = MakePopup("Reward", "Claim", "Add a card");
            _router.PushPopup(reward);
            var claim = reward.transform.Find("Claim").gameObject;
            _events.SetSelectedGameObject(claim);
            yield return Frames();

            _events.SetSelectedGameObject(boardButton.gameObject); // navigation leaked past the dimmer
            yield return Frames();

            Assert.AreEqual(claim, _events.currentSelectedGameObject);
        }

        [UnityTest]
        public IEnumerator NestedPopupsRestoreInOrder()
        {
            var menuButton = MakeButton(_router.transform, "Menu button");
            var menu = MakePopup("Battle menu", "Settings", "Resume");
            var settings = MakePopup("Settings", "Close");
            _events.SetSelectedGameObject(menuButton.gameObject);

            _router.PushPopup(menu);
            var openSettings = menu.transform.Find("Settings").gameObject;
            _events.SetSelectedGameObject(openSettings);
            yield return Frames();
            _router.PushPopup(settings);
            yield return Frames();
            Assert.AreEqual(
                settings.transform.Find("Close").gameObject,
                _events.currentSelectedGameObject,
                "a popup with nothing selected gets its first button"
            );

            _router.PopPopup();
            yield return Frames();
            Assert.AreEqual(
                openSettings,
                _events.currentSelectedGameObject,
                "back to the menu's Settings"
            );
            _router.PopPopup();
            yield return Frames();
            Assert.AreEqual(
                menuButton.gameObject,
                _events.currentSelectedGameObject,
                "back to the board"
            );
        }

        [UnityTest]
        public IEnumerator APopupCanOpenAgainAsItCloses()
        {
            // The card picker does: Escape answers its choice, and the answer may ask for the next.
            var picker = MakePopup("Card picker", "Confirm");
            picker.Popped = () =>
            {
                picker.Popped = null;
                _router.PushPopup(picker);
            };
            _router.PushPopup(picker);
            yield return Frames();

            _router.PopPopup();
            yield return new WaitForSecondsRealtime(0.4f); // past the closing fade

            Assert.AreEqual(picker, _router.TopPopup);
            Assert.IsTrue(picker.gameObject.activeSelf, "An open popup is on screen.");
        }
    }
}
