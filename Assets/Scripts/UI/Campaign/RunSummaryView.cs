using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.Data.Unlocks;
using Crookedile.UI.Battle;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The end of a run: the class in its Win or Lose pose, what ended the campaign, the days, battles and money as
    /// headlines, and the rest of the run's counts under them, each counting up in turn. The only ways on are the final
    /// deck and the main menu. Reads the run; never changes it.
    /// </summary>
    public class RunSummaryView : UIView
    {
        [Tooltip("The class, standing beside the panel.")]
        [SerializeField]
        private Image _figure;

        [SerializeField]
        private TMP_Text _title;

        [Tooltip("What ended it, under the title.")]
        [SerializeField]
        private TMP_Text _note;

        [Tooltip("Days, battles won and money earned, in that order.")]
        [SerializeField]
        private RunSummaryRow[] _headlines = new RunSummaryRow[0];

        [SerializeField]
        private RunSummaryRow _rowPrefab;

        [Tooltip("Layout the other counts are added to.")]
        [SerializeField]
        private Transform _rows;

        [Tooltip("Cards the run unlocked and how, beside the buttons; hidden when there are none.")]
        [SerializeField]
        private TMP_Text _unlocked;

        [SerializeField]
        private Button _deckButton;

        [SerializeField]
        private Button _menuButton;

        [Tooltip("Card viewer the final deck opens in.")]
        [SerializeField]
        private CardZonePanel _deckView;

        [Tooltip("Seconds before the first number counts, so the popup has landed.")]
        [SerializeField]
        [Min(0f)]
        private float _firstDelay = 0.5f;

        [Tooltip("Seconds between one number starting to count and the next.")]
        [SerializeField]
        [Min(0f)]
        private float _rowDelay = 0.08f;

        [Tooltip("Seconds each number takes to count up.")]
        [SerializeField]
        [Min(0f)]
        private float _countSeconds = 0.6f;

        private EndedRun _ended;
        private Action _onMenu;
        private float _delay;

        public override bool EscapeClosable => false;

        public override GameObject DefaultSelection => _menuButton.gameObject;

        private void Awake()
        {
            _deckButton.onClick.AddListener(() => _deckView.Open("Final deck", _ended.Run.Deck));
            _menuButton.onClick.AddListener(() => _onMenu?.Invoke());
            gameObject.SetActive(false);
        }

        /// <param name="days">How many days the campaign has.</param>
        /// <param name="onMenu">Runs when the player leaves for the main menu.</param>
        public void Open(EndedRun ended, int days, Action onMenu)
        {
            _ended = ended;
            _onMenu = onMenu;
            if (!IsOnStack)
                PushAsPopup();

            var run = ended.Run;
            // A won run stands on the morning after its last day.
            int day = Mathf.Min(run.Day, days);
            _title.text =
                ended.Won ? "Campaign Won"
                : ended.Ending == RunEnding.Abandoned ? "Campaign Abandoned"
                : "Campaign Lost";
            _note.text = Note(ended, day, days);
            ShowFigure(run.Origin, ended.Won);

            _delay = _firstDelay;
            int fought = ended.Count(ProfileCounters.BattlesFought);
            Count(_headlines[0], "Days", day, n => $"{n}<size=60%> / {days}</size>");
            Count(_headlines[1], "Battles won", ended.Count(ProfileCounters.BattlesWon), n => $"{n}<size=60%> / {fought}</size>");
            Count(_headlines[2], "Money earned", ended.Count(ProfileCounters.FundsEarned), NumberText.Pesos);

            foreach (Transform old in _rows)
                Destroy(old.gameObject);
            foreach (
                var (label, value, format) in new List<(string, int, Func<int, string>)>
                {
                    ("Elites beaten", ended.Count(ProfileCounters.ElitesBeaten), NumberText.Short),
                    ("Bosses beaten", ended.Count(ProfileCounters.BossesBeaten), NumberText.Short),
                    ("Landslides", ended.Count(ProfileCounters.Landslides), NumberText.Short),
                    ("Enemies converted", ended.Count(ProfileCounters.EnemiesConverted), NumberText.Short),
                    ("Cards played", ended.Count(ProfileCounters.CardsPlayed), NumberText.Short),
                    ("Cards in your deck", run.Deck.Count, NumberText.Short),
                    ("Money spent", ended.Count(ProfileCounters.FundsPaidOut), NumberText.Pesos),
                    ("Money left", run.Funds, NumberText.Pesos),
                    ("Allies recruited", ended.Count(ProfileCounters.AlliesRecruited), NumberText.Short),
                    ("Community work", ended.Count(ProfileCounters.CommunityWork), NumberText.Short),
                    ("Dirty moves", ended.Count(ProfileCounters.DirtyMoves), NumberText.Short),
                    ("Scandals in your deck", run.ScandalCount, NumberText.Short),
                }
            )
                Count(Instantiate(_rowPrefab, _rows), label, value, format);

            _unlocked.gameObject.SetActive(ended.UnlockedCards.Count > 0);
            var names = new List<string>();
            foreach (var card in ended.UnlockedCards)
                names.Add($"{card.CardName} ({UnlockRules.HowToUnlock(card)})");
            _unlocked.text = $"New next run: {string.Join(", ", names)}";
        }

        private void Count(RunSummaryRow row, string label, int value, Func<int, string> format)
        {
            row.Show(label, value, format, _countSeconds, _delay);
            _delay += _rowDelay;
        }

        private static string Note(EndedRun ended, int day, int days)
        {
            string at = ended.At != null ? ended.At.LocalizedName : null;
            return ended.Ending switch
            {
                RunEnding.Won => $"You made it through all {days} days.",
                RunEnding.Abandoned => $"You called it off on Day {day}.",
                RunEnding.LostBattle when !string.IsNullOrEmpty(at) => $"Beaten on Day {day}: {at}",
                RunEnding.LostCredibility when !string.IsNullOrEmpty(at) =>
                    $"Your Credibility ran out on Day {day}: {at}",
                _ => $"It ended on Day {day}.",
            };
        }

        private void ShowFigure(OriginType origin, bool won)
        {
            PlayerPoses poses = null;
            if (OriginDatabase.Shared != null && OriginDatabase.Shared.TryGet(origin, out var entry))
                poses = entry.Poses;
            var pose = won ? PlayerPose.Win : PlayerPose.Lose;
            _figure.sprite = poses?.Get(pose);
            _figure.enabled = _figure.sprite != null;
            // The class faces the panel, which is to its right.
            bool flipped = poses != null && poses.IsMirrored(pose);
            _figure.rectTransform.localScale = new Vector3(flipped ? -1f : 1f, 1f, 1f);
        }

        public override void OnPushed() => EventSystem.current?.SetSelectedGameObject(_menuButton.gameObject);

        public override void OnPopped() => EventSystem.current?.SetSelectedGameObject(null);
    }
}
