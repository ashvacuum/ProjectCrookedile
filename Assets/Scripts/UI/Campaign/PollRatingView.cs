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
    /// A router popup listing every district's Poll Rating as a bar, highest first. The bars start where they stood
    /// before the changes, then move one reason at a time. <see cref="OpenMorning"/> is the day's first news and covers
    /// yesterday and its night; <see cref="OpenToday"/> covers today so far, from the menu. Pressing a district closes
    /// the list and raises <see cref="DistrictPressed"/>. Reads the run; never changes it.
    /// </summary>
    public class PollRatingView : UIView
    {
        /// <summary>How a reason looks in the list and its key.</summary>
        [Serializable]
        private struct ReasonLook
        {
            public PollChangeReason Reason;
            public Sprite Icon;

            [Tooltip("Its name in the key.")]
            public string Label;
        }

        [SerializeField]
        private PollRow _rowPrefab;

        [Tooltip("Layout the rows are added to (the Scroll List's Content).")]
        [SerializeField]
        private Transform _list;

        [Tooltip("One entry per reason a Poll Rating can move.")]
        [SerializeField]
        private ReasonLook[] _reasons = new ReasonLook[0];

        [SerializeField]
        private PollReasonIcon _keyPrefab;

        [Tooltip("Layout for the key: the icons this list used, with their names.")]
        [SerializeField]
        private Transform _key;

        [SerializeField]
        private TMP_Text _title;

        [Tooltip("The line under the title.")]
        [SerializeField]
        private TMP_Text _note;

        [SerializeField]
        private Button _closeButton;

        [Tooltip("Seconds before the first bar moves, so the popup has landed.")]
        [SerializeField]
        [Min(0f)]
        private float _firstDelay = 0.5f;

        [Tooltip("Seconds between one district starting to move and the next.")]
        [SerializeField]
        [Min(0f)]
        private float _rowDelay = 0.35f;

        /// <summary>A district was picked from the list, which has closed.</summary>
        public event Action<DistrictData> DistrictPressed;

        private readonly List<GameObject> _spawned = new List<GameObject>();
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
                Open(state, $"Day {state.Day}: Morning Polls", MorningNote(state), state.Day - 1, onClosed);
        }

        private static string MorningNote(RunState state)
        {
            string dead = string.Join(", ", state.StoriesDeadToday.Select(card => card.BrokeFrom.LocalizedName));
            return dead.Length > 0 ? $"Old news, out of your deck: {dead}" : "What moved since yesterday morning";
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
            foreach (var spawned in _spawned)
                Destroy(spawned);
            _spawned.Clear();

            var used = new SortedSet<PollChangeReason>();
            float delay = _firstDelay;
            foreach (
                var district in state
                    .PollDistricts()
                    .OrderByDescending(d => state.StandingIn(d).PollRating)
                    .ThenBy(d => d.DisplayName)
            )
            {
                var row = AddRow(
                    state,
                    district,
                    day,
                    _list,
                    () =>
                    {
                        CloseAsPopup();
                        DistrictPressed?.Invoke(district);
                    }
                );
                _spawned.Add(row.gameObject);
                var changes = state.PollChangesOn(day, district);
                used.UnionWith(changes.Select(change => change.Reason));
                if (changes.Count == 0)
                    continue;
                row.Play(delay);
                delay += _rowDelay;
            }

            foreach (var reason in used)
            {
                var entry = Instantiate(_keyPrefab, _key);
                entry.ShowKey(Look(reason).Icon, Look(reason).Label);
                _spawned.Add(entry.gameObject);
            }

            if (!IsOnStack)
                PushAsPopup();
        }

        /// <summary>
        /// A row for <paramref name="district"/> under <paramref name="parent"/>, standing as it did before
        /// <paramref name="day"/>'s changes; its Play brings them in. Null <paramref name="pressed"/>: it is only read.
        /// </summary>
        public PollRow AddRow(RunState state, DistrictData district, int day, Transform parent, Action pressed)
        {
            var changes = state.PollChangesOn(day, district);
            var row = Instantiate(_rowPrefab, parent);
            row.Show(district, state.StandingIn(district).PollRating - changes.Sum(change => change.Amount), pressed);
            // Gains first, so the bar never dips below both where it started and where it ends.
            foreach (var (reason, amount) in changes.OrderByDescending(change => change.Amount))
                row.AddReason(Look(reason).Icon, amount);
            return row;
        }

        public override void OnPushed() => EventSystem.current?.SetSelectedGameObject(_closeButton.gameObject);

        public override void OnPopped()
        {
            EventSystem.current?.SetSelectedGameObject(null);
            var closed = _onClosed;
            _onClosed = null;
            closed?.Invoke();
        }

        private ReasonLook Look(PollChangeReason reason) => Array.Find(_reasons, look => look.Reason == reason);
    }
}
