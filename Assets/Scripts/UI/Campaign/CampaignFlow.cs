using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using Crookedile.Gameplay.Campaign;
using Crookedile.Utilities;
using UnityEngine;
using UnityEngine.UIElements;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// The campaign map's playtest view: draws <see cref="RunState.Current"/> and forwards clicks to a
    /// <see cref="CampaignController"/>, which owns every rule, the checkpoint and the end of the run.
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

        #endregion

        #region Runtime state
        private CampaignController _controller;

        // ponytail: runtime-built UIDocument/PanelSettings — no scene/asset wiring needed, temporary
        // playtest UI. Replace with an authored PanelSettings + UXML when the production UI lands.
        private UIDocument _uiDocument;
        private VisualElement _root;
        private StyleSheet _styleSheet;

        #endregion

        #region Lifecycle
        private void Awake()
        {
            _controller = new CampaignController(
                _pool,
                _locationsPerDay,
                _ => SceneLoader.Instance?.LoadScene("main")
            );
            _uiDocument = GetComponent<UIDocument>();
            if (_uiDocument == null)
                _uiDocument = gameObject.AddComponent<UIDocument>();
            if (_uiDocument.panelSettings == null)
                _uiDocument.panelSettings = CreateRuntimePanelSettings();
            _styleSheet = Resources.Load<StyleSheet>("UI/CampaignMap");
            if (_styleSheet == null)
                GameLogger.LogWarning(
                    "Campaign",
                    "Resources/UI/CampaignMap.uss failed to load — panel will render unstyled.",
                    this
                );
        }

        // Allies recruited since the map was last drawn, so a silent elite grant shows up.
        // ponytail: one line on the temporary map; the shared-kit HUD replaces it.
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

        private static PanelSettings CreateRuntimePanelSettings()
        {
            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 0.5f;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DefaultRuntimeTheme");
            return settings;
        }

        #endregion

        #region Debug HUD (IMGUI)
        // ponytail: thin IMGUI strip for at-a-glance run stats; the interactive view below is UI Toolkit.
        private void OnGUI()
        {
            var state = RunState.Current;
            GUILayout.BeginArea(new Rect(20f, 4f, Screen.width - 40f, 24f));
            GUILayout.Label(
                state == null
                    ? "Run ended."
                    : $"Day {state.Day}   {CampaignTravelData.FormatTime(state.ClockMinute)}   "
                        + $"Time left {state.MinutesRemaining / 60}h {state.MinutesRemaining % 60}m   "
                        + $"District: {(state.CurrentDistrict != null ? state.CurrentDistrict.DisplayName : "Local")}   "
                        + $"Funds {state.Funds}   Credibility {state.Credibility}/{state.MaxCredibility}   "
                        + $"Deck {state.Deck.Count}   Allies {state.Allies.Count}   Seed {state.Seed}",
                GUI.skin.box
            );
            GUILayout.EndArea();
        }

        #endregion

        #region Interactive view (UI Toolkit)
        // ponytail: temporary playtest UI. Replace with isometric map hotspots when the production UI is ready.
        private VisualElement _content;
        private VisualElement _tooltip;
        private Label _tooltipLabel;

        private void EnsureUIRoot()
        {
            if (_root != null)
                return;

            _root = _uiDocument.rootVisualElement;
            if (_styleSheet != null)
                _root.styleSheets.Add(_styleSheet);

            _content = new VisualElement();
            _content.AddToClassList("campaign-root");
            _root.Add(_content);

            _tooltipLabel = new Label();
            _tooltip = new VisualElement();
            _tooltip.AddToClassList("tooltip");
            _tooltip.style.display = DisplayStyle.None;
            _tooltip.pickingMode = PickingMode.Ignore;
            _tooltip.Add(_tooltipLabel);
            _root.Add(_tooltip);
        }

        private void ShowTooltip(VisualElement target, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            _tooltipLabel.text = text;
            _tooltip.style.display = DisplayStyle.Flex;
            Rect bound = target.worldBound;
            _tooltip.style.left = bound.xMax + 8f;
            _tooltip.style.top = bound.yMin;
        }

        private void HideTooltip()
        {
            _tooltip.style.display = DisplayStyle.None;
        }

        /// <summary>Shows <paramref name="text"/> next to <paramref name="target"/> on hover.</summary>
        private void AttachTooltip(VisualElement target, string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            target.RegisterCallback<PointerEnterEvent>(_ => ShowTooltip(target, text));
            target.RegisterCallback<PointerLeaveEvent>(_ => HideTooltip());
        }

        private void RefreshView()
        {
            // Every rebuild follows a settled change, so it's the checkpoint. An event that's
            // open but unanswered is saved to reopen; once answered it isn't, or a resume could
            // choose again.
            _controller.Checkpoint();

            EnsureUIRoot();
            _content.Clear();
            HideTooltip();

            var state = RunState.Current;
            if (state == null)
            {
                _content.Add(BuildRunEndedPanel());
                return;
            }

            if (state.PendingCardChoice != null)
                _content.Add(BuildCardChoicePanel(state.PendingCardChoice));
            else if (state.PendingAllyOffer.Count > 0)
                _content.Add(BuildAllyOfferPanel(state.PendingAllyOffer));
            else if (_controller.OpenEvent != null)
                _content.Add(BuildEventPanel());
            else
                _content.Add(BuildMapPanel(state));
        }

        private VisualElement BuildRunEndedPanel()
        {
            var panel = new VisualElement();
            panel.AddToClassList("panel");
            panel.Add(new Label("Run ended.") { });
            var button = new Button(() =>
            {
                StartOrContinueRun();
                RefreshView();
            })
            {
                text = "Start a new run",
            };
            button.AddToClassList("action-button");
            panel.Add(button);
            return panel;
        }

        private VisualElement BuildMapPanel(RunState state)
        {
            var panel = new VisualElement();
            panel.AddToClassList("panel");

            if (_pool == null)
            {
                panel.Add(new Label("No EncounterPool assigned on CampaignFlow."));
                return panel;
            }

            // The campaign runs to the pool's last day; past it the run is over. Without this
            // the player rolls into day 8 with nothing eligible and loops forever.
            if (state.Day > _pool.Days)
            {
                _controller.FinishIfComplete(); // surviving every day wins the run

                panel.Add(new Label($"Campaign complete — survived all {_pool.Days} days.") { });
                var summary = new Label(
                    $"Funds {state.Funds}   Credibility {state.Credibility}   "
                        + $"Deck {state.Deck.Count}   Allies {state.Allies.Count}"
                );
                summary.AddToClassList("meta-line");
                panel.Add(summary);

                var restartButton = new Button(() =>
                {
                    RunState.Clear();
                    StartOrContinueRun();
                    RefreshView();
                })
                {
                    text = "Start a new run",
                };
                restartButton.AddToClassList("action-button");
                panel.Add(restartButton);
                return panel;
            }

            if (_newAllies.Count > 0)
            {
                var joined = new Label($"Joined your campaign: {string.Join(", ", _newAllies)}");
                joined.AddToClassList("meta-line");
                panel.Add(joined);
                _newAllies.Clear();
            }

            var scroll = new ScrollView();
            scroll.AddToClassList("scroll-view");
            panel.Add(scroll);

            // HQ is not a place on the list: going home is End Day (below), offered at the end of the day.
            var hq = state.TodaysLocations.Find(loc => loc is EventEncounterData { EndsDay: true });
            if (!state.TodaysLocations.Exists(loc => loc != null && loc != hq))
                scroll.Add(new Label("Nothing on offer today — end the day to move on."));

            foreach (var loc in state.TodaysLocations)
            {
                if (loc == null || loc == hq)
                    continue;
                scroll.Add(BuildLocationListItem(state, loc));
            }

            var waitButton = new Button(() =>
            {
                _controller.Wait(15);
                RefreshView();
            })
            {
                text = "Wait 15 minutes",
            };
            waitButton.AddToClassList("secondary-button");
            waitButton.SetEnabled(state.MinutesRemaining >= 15);
            panel.Add(waitButton);

            // On a boss day there is no ending the day — ending it IS facing the boss. Without
            // this the finale is skippable: End Day rolls you to the next day and, on the last
            // one, straight to "campaign complete" without the fight ever happening.
            var boss = state.UnresolvedBoss;
            if (boss != null)
            {
                string bossName = string.IsNullOrEmpty(boss.DisplayName)
                    ? boss.name
                    : boss.DisplayName;
                var bossButton = new Button(() =>
                {
                    _controller.Enter(boss, chargeHours: false);
                    RefreshView();
                })
                {
                    text = $"Face {bossName} (mandatory finale, no travel or time cost)",
                };
                bossButton.AddToClassList("action-button");
                panel.Add(bossButton);
                return panel;
            }

            // The day ends when its time runs out (RunState.DayCanEnd): until nothing else fits, End Day is
            // not offered, so the day can't be cut short for free; Wait burns the clock down when the
            // player wants to. Once offered it costs nothing, so the day can always end, even at 0 Hours.
            if (!state.DayCanEnd())
            {
                var hint = new Label(
                    "The day ends at HQ once nothing else fits in your remaining time."
                );
                hint.AddToClassList("meta-line");
                panel.Add(hint);
                return panel;
            }

            // End Day is going home to HQ: free (the overnight return costs nothing), it opens today's HQ
            // event, whose options each end the day. With no HQ event today it just ends the day.
            var endDayButton = new Button(() =>
            {
                if (hq != null)
                    _controller.Enter(hq, chargeHours: false);
                else
                    _controller.EndDay();
                RefreshView();
            })
            {
                text = "End the day (HQ)",
            };
            endDayButton.AddToClassList("action-button");
            panel.Add(endDayButton);

            // The map saves on every change; launching the game continues this run.
            var saveQuitButton = new Button(() =>
            {
                _controller.Checkpoint();
                AppQuit.Quit();
            })
            {
                text = "Save & Quit",
            };
            saveQuitButton.AddToClassList("action-button");
            panel.Add(saveQuitButton);

            return panel;
        }

        /// <summary>
        /// One row: name, kind, and Hours cost only. The travel/wait/traffic breakdown that used
        /// to sit inline now lives in a hover tooltip (see <see cref="BuildLocationTooltip"/>) so
        /// the list itself stays scannable.
        /// </summary>
        private VisualElement BuildLocationListItem(RunState state, EncounterData loc)
        {
            var plan = state.PlanVisit(loc);
            string label = string.IsNullOrEmpty(loc.DisplayName) ? loc.name : loc.DisplayName;
            string kind = loc is BattleEncounterData ? "Battle" : "Event";

            var button = new Button(() =>
            {
                _controller.Enter(loc);
                RefreshView();
            })
            {
                text = $"[{kind}] {label}   ({loc.HourCost}h)",
            };
            button.AddToClassList("action-button");
            button.SetEnabled(plan.CanEnter);
            AttachTooltip(button, BuildLocationTooltip(loc, plan));

            return button;
        }

        private static string BuildLocationTooltip(EncounterData loc, CampaignVisitPlan plan)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(loc.Blurb))
                lines.Add(loc.Blurb);

            lines.Add(
                $"Opens {CampaignTravelData.FormatTime(loc.OpeningMinute)} | "
                    + $"Enter before {CampaignTravelData.FormatTime(loc.ClosingMinute)}"
            );

            if (!plan.CanEnter)
            {
                lines.Add(plan.BlockedReason);
                return string.Join("\n", lines);
            }

            lines.Add(
                $"Travel {plan.TravelMinutes}m + wait {plan.WaitMinutes}m + event {plan.EncounterMinutes}m"
            );

            if (plan.ArrivalMinute > 0)
            {
                string traffic =
                    plan.TrafficMultiplier >= 2f ? "Heavy"
                    : plan.TrafficMultiplier > 1f ? "Moderate"
                    : "Clear";
                lines.Add(
                    $"Traffic: {traffic} ({plan.TrafficMultiplier:0.##}x) | "
                        + $"Arrive {CampaignTravelData.FormatTime(plan.ArrivalMinute)} | "
                        + $"Start {CampaignTravelData.FormatTime(plan.StartMinute)} | "
                        + $"Finish {CampaignTravelData.FormatTime(plan.FinishMinute)}"
                );

                if (plan.TravelMinutesSaved > 0 || plan.EncounterMinutesSaved > 0)
                    lines.Add(
                        $"Allies save {plan.TravelMinutesSaved}m travel and {plan.EncounterMinutesSaved}m encounter time."
                    );
            }

            return string.Join("\n", lines);
        }

        /// <summary>
        /// Draws the deck picker an outcome raised (upgrade/remove a chosen card). No cancel
        /// button by design: <see cref="RunState.RequestCardChoice"/> refuses to open on an empty
        /// candidate list, so every picker shown has an answer, and choices are consequences of a
        /// pick the player already made.
        /// </summary>
        private VisualElement BuildCardChoicePanel(RunState.CardChoice choice)
        {
            var panel = new VisualElement();
            panel.AddToClassList("panel");

            var title = new Label(choice.Prompt);
            title.AddToClassList("title");
            panel.Add(title);

            foreach (var card in choice.Candidates)
            {
                if (card == null)
                    continue;

                var button = new Button(() =>
                {
                    RunState.Current.ResolveCardChoice(card);
                    GameLogger.LogInfo("Campaign", $"Card choice: '{card.CardName}'.", this);
                    RefreshView();
                })
                {
                    text = $"{card.CardName}   ({card.CardType})",
                };
                button.AddToClassList("action-button");
                panel.Add(button);

                if (!string.IsNullOrEmpty(card.Description))
                {
                    var desc = new Label(card.Description);
                    desc.AddToClassList("blurb");
                    panel.Add(desc);
                }
            }

            return panel;
        }

        /// <summary>
        /// Draws the boss win's ally pick. No skip: <see cref="AllyDatabase.Draw"/> never offers
        /// an empty list, and an ally is always worth taking.
        /// </summary>
        private VisualElement BuildAllyOfferPanel(List<AllyData> offer)
        {
            var panel = new VisualElement();
            panel.AddToClassList("panel");

            var title = new Label("Choose an ally");
            title.AddToClassList("title");
            panel.Add(title);

            foreach (var ally in offer.ToArray())
            {
                if (ally == null)
                    continue;

                var button = new Button(() =>
                {
                    RunState.Current.ResolveAllyOffer(ally);
                    GameLogger.LogInfo("Campaign", $"Ally chosen: '{ally.AllyName}'.", this);
                    RefreshView();
                })
                {
                    text = ally.AllyName,
                };
                button.AddToClassList("action-button");
                panel.Add(button);

                var desc = new Label(ally.Description);
                desc.AddToClassList("blurb");
                panel.Add(desc);
            }

            return panel;
        }

        private VisualElement BuildEventPanel()
        {
            var openEvent = _controller.OpenEvent;
            var panel = new VisualElement();
            panel.AddToClassList("panel");

            if (openEvent.Image != null)
            {
                var image = new VisualElement();
                image.AddToClassList("event-image");
                image.style.backgroundImage = new StyleBackground(openEvent.Image);
                panel.Add(image);
            }

            var title = new Label(openEvent.DisplayName ?? openEvent.name);
            title.AddToClassList("title");
            panel.Add(title);

            var body = new Label(openEvent.Body);
            body.AddToClassList("blurb");
            panel.Add(body);

            if (_controller.ResultText != null)
            {
                var result = new Label(_controller.ResultText);
                result.AddToClassList("meta-line");
                panel.Add(result);

                var continueButton = new Button(() =>
                {
                    _controller.CloseEvent();
                    _controller.Advance();
                    RefreshView();
                })
                {
                    text = "Continue",
                };
                continueButton.AddToClassList("action-button");
                panel.Add(continueButton);
                return panel;
            }

            if (openEvent.Options.Count == 0)
            {
                panel.Add(new Label("(no options authored)"));
                var leaveButton = new Button(() =>
                {
                    _controller.CloseEvent();
                    _controller.Advance();
                    RefreshView();
                })
                {
                    text = "Leave",
                };
                leaveButton.AddToClassList("action-button");
                panel.Add(leaveButton);
                return panel;
            }

            var state = RunState.Current;
            foreach (var option in openEvent.Options)
            {
                if (option == null)
                    continue;

                // Locked options stay visible and disabled, with the reason in the tooltip.
                // Hiding them would make a gated event read as a shorter event.
                bool available = option.IsAvailable(state);
                string outcomes = option.DescribeOutcomes();

                var optionButton = new Button(() =>
                {
                    _controller.ChooseOption(option);
                    RefreshView();
                })
                {
                    text = option.Label,
                };
                optionButton.AddToClassList("action-button");
                optionButton.SetEnabled(available);
                AttachTooltip(
                    optionButton,
                    available ? outcomes : $"Needs {option.DescribeRequirements()}"
                );
                panel.Add(optionButton);
            }

            return panel;
        }

        #endregion
    }
}
