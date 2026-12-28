using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A router popup listing every district's Poll Rating, highest first: what moved it, by how much, and where it
    /// stands. <see cref="OpenMorning"/> is the day's first news and covers yesterday and its night;
    /// <see cref="OpenToday"/> covers today so far, from the menu. Reads the run; never changes it.
    /// </summary>
    public class PollRatingView : UIView
    {
        [Tooltip("Poll Row prefab: Text/Name, Text/Reasons, Change and Now texts.")]
        [SerializeField]
        private GameObject _rowPrefab;

        [Tooltip("Layout the rows are added to (the Scroll List's Content).")]
        [SerializeField]
        private Transform _list;

        [SerializeField]
        private TMP_Text _title;

        [Tooltip("The line under the title.")]
        [SerializeField]
        private TMP_Text _note;

        [SerializeField]
        private Button _closeButton;

        [Tooltip("A district that went up.")]
        [SerializeField]
        private Color _upColour = new Color(0.55f, 0.82f, 0.42f);

        [Tooltip("A district that went down.")]
        [SerializeField]
        private Color _downColour = new Color(0.95f, 0.45f, 0.35f);

        [Tooltip("A district that didn't move.")]
        [SerializeField]
        private Color _sameColour = new Color(0.96f, 0.92f, 0.84f, 0.5f);

        private readonly List<GameObject> _rows = new List<GameObject>();
        private Action _onClosed;

        private void Awake()
        {
            _closeButton.onClick.AddListener(CloseAsPopup);
            gameObject.SetActive(false);
        }

        /// <summary>The morning report; <paramref name="onClosed"/> runs once the player has closed it.</summary>
        public void OpenMorning(Action onClosed)
        {
            var state = RunState.Current;
            if (state != null)
                Open(state, $"Day {state.Day}: Morning Polls", "What moved since yesterday morning", state.Day - 1, onClosed);
        }

        /// <summary>The same list for today so far.</summary>
        public void OpenToday()
        {
            var state = RunState.Current;
            if (state != null)
                Open(state, "Poll Ratings", "What moved so far today", state.Day, null);
        }

        private void Open(RunState state, string title, string note, int day, Action onClosed)
        {
            _onClosed = onClosed;
            _title.text = title;
            _note.text = note;
            foreach (var row in _rows)
                Destroy(row);
            _rows.Clear();
            foreach (
                var district in state
                    .PollDistricts()
                    .OrderByDescending(d => state.StandingIn(d).PollRating)
                    .ThenBy(d => d.DisplayName)
            )
                _rows.Add(Spawn(state, district, day));
            if (!IsOnStack)
                PushAsPopup();
        }

        public override void OnPushed() => EventSystem.current?.SetSelectedGameObject(_closeButton.gameObject);

        public override void OnPopped()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            var closed = _onClosed;
            _onClosed = null;
            closed?.Invoke();
        }

        private GameObject Spawn(RunState state, DistrictData district, int day)
        {
            var changes = state.PollChangesOn(day, district);
            int moved = changes.Sum(change => change.Amount);
            var row = Instantiate(_rowPrefab, _list);
            row.name = district.DisplayName;
            Text(row, "Text/Name").text = district.DisplayName;
            Text(row, "Text/Reasons").text =
                changes.Count == 0
                    ? "No change"
                    : string.Join("  \u00b7  ", changes.Select(change => $"{Reason(change.Reason)} {Signed(change.Amount)}"));
            var change = Text(row, "Change");
            change.text = Signed(moved);
            change.color =
                moved > 0 ? _upColour
                : moved < 0 ? _downColour
                : _sameColour;
            Text(row, "Now").text = $"<size=60%>now</size> {state.StandingIn(district).PollRating}";
            return row;
        }

        private static TMP_Text Text(GameObject row, string path) => row.transform.Find(path).GetComponent<TMP_Text>();

        private static string Signed(int amount) => amount > 0 ? $"+{amount}" : amount.ToString();

        private static string Reason(PollChangeReason reason) =>
            reason switch
            {
                PollChangeReason.Debate => "Debates",
                PollChangeReason.Event => "Events",
                PollChangeReason.Favor => "Refused a favor",
                PollChangeReason.NotVisited => "Not visited",
                PollChangeReason.Fade => "Bought rating fades",
                _ => reason.ToString(),
            };
    }
}
