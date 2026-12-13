using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Campaign;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign scene's composition root: shows <see cref="RunState.Current"/> through the HUD (pins, day actions,
    /// the choice popup) and forwards every press to a <see cref="CampaignController"/>, which owns every rule, the
    /// checkpoint and the end of the run.
    /// </summary>
    [Debuggable("Campaign", LogLevel.Info)]
    public class CampaignFlow : MonoBehaviour
    {
        #region Inspector
        [Header("Content")]
        [Tooltip("Pool the day's locations are drawn from.")]
        [SerializeField]
        private EncounterPoolData _pool;

        [Header("New run (used when entering this scene with no run in memory or on disk)")]
        [SerializeField]
        private OriginType _debugOrigin = OriginType.FaithLeader;

        [Tooltip("Locations offered per day.")]
        [Min(1)]
        [SerializeField]
        private int _locationsPerDay = 3;

        [Tooltip("Hours available each day.")]
        [Min(1)]
        [SerializeField]
        private int _maxHours = RunState.DEFAULT_MAX_HOURS;

        [Tooltip("Campaign seed. 0 = random each run.")]
        [SerializeField]
        private int _debugSeed;

        [Header("Map")]
        [Tooltip("Pins for today's locations on the city; selecting one opens its card.")]
        [SerializeField]
        private LocationPinsView _pins;

        [Tooltip("The selected location's card, whose Go enters it.")]
        [SerializeField]
        private LocationCard _card;

        [Tooltip("The burger menu; its Save & Quit saves the run here and quits.")]
        [SerializeField]
        private CampaignMenu _menu;

        [Tooltip("Wait and End Day in the map's corner.")]
        [SerializeField]
        private DayActionsPanel _dayActions;

        [Tooltip("The popup for events, their results, ally picks and the end of a run.")]
        [SerializeField]
        private ChoicePopup _choice;

        [Tooltip("Card picker for the card choices outcomes raise: the same rendered cards as the deck view.")]
        [SerializeField]
        private Battle.CardPickerPanel _cardPicker;

        #endregion

        #region Runtime state
        private CampaignController _controller;

        #endregion

        #region Lifecycle
        private void Awake()
        {
            _controller = new CampaignController(
                _pool,
                _locationsPerDay,
                _ => SceneLoader.Instance?.LoadScene("main")
            );
            // Selecting a pin (click or gamepad lock) opens its card; the card's Go enters.
            if (_pins != null && _card != null)
            {
                _pins.Selected += _card.Show;
                _card.Closed += () => _pins.Select(null);
                _card.GoPressed += loc =>
                {
                    _controller.Enter(loc);
                    RefreshView();
                };
            }
            if (_menu != null)
                // The map saves on every change; launching the game continues this run.
                _menu.SaveQuitRequested += () =>
                {
                    _controller.Checkpoint();
                    AppQuit.Quit();
                };
            if (_dayActions != null)
            {
                _dayActions.WaitPressed += () =>
                {
                    _controller.Wait(15);
                    RefreshView();
                };
                _dayActions.EndPressed += EndDay;
            }
        }

        // Allies recruited since the map was last drawn, so a silent elite grant shows up in the day panel's note.
        private readonly List<string> _newAllies = new List<string>();

        private void OnEnable() => Core.EventBus.Subscribe<AllyRecruitedEvent>(OnAllyRecruited);

        private void OnDisable() => Core.EventBus.Unsubscribe<AllyRecruitedEvent>(OnAllyRecruited);

        private void OnAllyRecruited(AllyRecruitedEvent e) =>
            _newAllies.Add(string.IsNullOrEmpty(e.Ally.AllyName) ? e.Ally.name : e.Ally.AllyName);

        private void Start()
        {
            StartOrContinueRun();
            if (RunState.Current?.PendingBattle == null) // else the battle scene is loading
                RefreshView();
        }

        /// <summary>The run in memory, else the saved one, else a new run with the inspector's origin and seed.</summary>
        private void StartOrContinueRun()
        {
            _controller.EnsureRun(_debugOrigin, _debugSeed, _maxHours);
            _controller.Arrive();
        }

        #endregion

        #region View

        private void RefreshView()
        {
            // Every rebuild follows a settled change, so it's the checkpoint. An event that's
            // open but unanswered is saved to reopen; once answered it isn't, or a resume could
            // choose again.
            _controller.Checkpoint();
            _pins?.Show(null);
            _dayActions?.Hide();

            var state = RunState.Current;
            if (state == null)
                ShowChoice(
                    "Run ended.",
                    null,
                    null,
                    null,
                    new ChoicePopup.Choice(
                        "Start a new run",
                        null,
                        true,
                        () =>
                        {
                            StartOrContinueRun();
                            RefreshView();
                        }
                    )
                );
            else if (state.PendingCardChoice != null)
                ShowCardChoice(state.PendingCardChoice);
            else if (state.PendingAllyOffer.Count > 0)
                ShowAllyOffer(state.PendingAllyOffer);
            else if (_controller.OpenEvent != null)
                ShowEvent();
            else
                ShowMap(state);
        }

        private void ShowChoice(string title, string body, Sprite image, string result, params ChoicePopup.Choice[] choices) =>
            _choice.Open(title, body, image, result, choices);

        private void NewRun()
        {
            RunState.Clear();
            StartOrContinueRun();
            RefreshView();
        }

        private void ShowMap(RunState state)
        {
            if (_pool == null)
            {
                GameLogger.LogWarning("Campaign", "No EncounterPool assigned on CampaignFlow.", this);
                _choice.Close();
                return;
            }

            // The campaign runs to the pool's last day; past it the run is over. Without this
            // the player rolls into day 8 with nothing eligible and loops forever.
            if (state.Day > _pool.Days)
            {
                _controller.FinishIfComplete(); // surviving every day wins the run
                ShowChoice(
                    "Campaign complete",
                    $"You survived all {_pool.Days} days.",
                    null,
                    $"Funds {state.Funds}   Credibility {state.Credibility}   Deck {state.Deck.Count}   Allies {state.Allies.Count}",
                    new ChoicePopup.Choice("Start a new run", null, true, NewRun)
                );
                return;
            }

            _choice.Close();

            // Today's locations are pins on the map. HQ isn't one: going home is End Day, offered at the end of the day.
            var pinned = state.TodaysLocations.FindAll(loc => loc != null && loc != Hq(state));
            _pins?.Show(pinned);

            var notes = new List<string>();
            if (_newAllies.Count > 0)
            {
                notes.Add($"Joined your campaign: {string.Join(", ", _newAllies)}");
                _newAllies.Clear();
            }
            if (pinned.Count == 0)
                notes.Add("Nothing on offer today. End the day to move on.");

            // On a boss day there is no ending the day: ending it IS facing the boss. Without this the finale is
            // skippable. Otherwise the day ends when its time runs out (RunState.DayCanEnd): until nothing else fits,
            // End Day is not offered, so the day can't be cut short for free; Wait burns the clock down.
            string end = null;
            var boss = state.UnresolvedBoss;
            if (boss != null)
            {
                end = $"Face {(string.IsNullOrEmpty(boss.DisplayName) ? boss.name : boss.DisplayName)}";
                notes.Add("The finale: no travel or time cost, and the campaign can't end without it.");
            }
            else if (state.DayCanEnd())
                end = "End the day (HQ)";
            else
                notes.Add("The day ends at HQ once nothing else fits in your remaining time.");

            _dayActions.Show(state.MinutesRemaining >= 15, end, string.Join("\n", notes));
        }

        // End Day is going home to HQ: free (the overnight return costs nothing), it opens today's HQ event, whose
        // options each end the day. With no HQ event today it just ends the day. On a boss day it faces the boss.
        private void EndDay()
        {
            var state = RunState.Current;
            if (state == null)
                return;
            var boss = state.UnresolvedBoss;
            var hq = Hq(state);
            if (boss != null)
                _controller.Enter(boss, chargeHours: false);
            else if (hq != null)
                _controller.Enter(hq, chargeHours: false);
            else
                _controller.EndDay();
            RefreshView();
        }

        private static EncounterData Hq(RunState state) =>
            state.TodaysLocations.Find(loc => loc is EventEncounterData { EndsDay: true });

        /// <summary>
        /// The deck picker an outcome raised (upgrade/remove a chosen card). No cancel: <see cref="RunState.RequestCardChoice"/>
        /// refuses to open on an empty candidate list, so every picker shown has an answer, and choices are
        /// consequences of a pick the player already made.
        /// </summary>
        private void ShowCardChoice(RunState.CardChoice choice)
        {
            _choice.Close();
            var candidates = choice.Candidates.FindAll(card => card != null);
            _cardPicker.OpenSingle(
                choice.Prompt,
                candidates,
                "Choose",
                card =>
                {
                    if (card != null)
                    {
                        RunState.Current.ResolveCardChoice(card);
                        GameLogger.LogInfo("Campaign", $"Card choice: '{card.CardName}'.", this);
                    }
                    RefreshView();
                },
                skippable: false
            );
        }

        /// <summary>The boss win's ally pick. No skip: <see cref="AllyDatabase.Draw"/> never offers an empty list.</summary>
        private void ShowAllyOffer(List<AllyData> offer)
        {
            var choices = new List<ChoicePopup.Choice>();
            foreach (var ally in offer.ToArray())
            {
                if (ally == null)
                    continue;
                choices.Add(
                    new ChoicePopup.Choice(
                        ally.AllyName,
                        ally.Description,
                        true,
                        () =>
                        {
                            RunState.Current.ResolveAllyOffer(ally);
                            GameLogger.LogInfo("Campaign", $"Ally chosen: '{ally.AllyName}'.", this);
                            RefreshView();
                        }
                    )
                );
            }
            _choice.Open("Choose an ally", null, null, null, choices);
        }

        private void ShowEvent()
        {
            var openEvent = _controller.OpenEvent;
            string title = string.IsNullOrEmpty(openEvent.DisplayName) ? openEvent.name : openEvent.DisplayName;
            void Leave()
            {
                _controller.CloseEvent();
                _controller.Advance();
                RefreshView();
            }

            if (_controller.ResultText != null)
            {
                ShowChoice(title, openEvent.Body, openEvent.Image, _controller.ResultText, new ChoicePopup.Choice("Continue", null, true, Leave));
                return;
            }

            if (openEvent.Options.Count == 0)
            {
                ShowChoice(title, openEvent.Body, openEvent.Image, "(no options authored)", new ChoicePopup.Choice("Leave", null, true, Leave));
                return;
            }

            // Locked options stay listed and unpressable, with the reason under them. Hiding them would make a gated
            // event read as a shorter event.
            var state = RunState.Current;
            var choices = new List<ChoicePopup.Choice>();
            foreach (var option in openEvent.Options)
            {
                if (option == null)
                    continue;
                bool available = option.IsAvailable(state);
                choices.Add(
                    new ChoicePopup.Choice(
                        option.Label,
                        available ? option.DescribeOutcomes() : $"Needs {option.DescribeRequirements()}",
                        available,
                        () =>
                        {
                            _controller.ChooseOption(option);
                            RefreshView();
                        }
                    )
                );
            }
            _choice.Open(title, openEvent.Body, openEvent.Image, null, choices);
        }

        #endregion
    }
}
