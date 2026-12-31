using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Campaign;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Owns what happens AFTER a battle: the result screen, its rewards, and leaving the scene.
    /// When the battle ends it settles the result (a win's reward tier, a loss's Credibility cost,
    /// whether the run is over) and draws the rewards, then lists them as buttons: Funds, a card
    /// pick, the encounter's ally. Each is claimed by pressing it; the last button leaves (back
    /// to the map, the next round, or the end of the campaign) and skips whatever is unclaimed.
    /// </summary>
    public class PostBattleFlow : BattlePanel
    {
        [Header("Post-battle")]
        [Tooltip("The result screen: a titled list of reward buttons and the button that leaves.")]
        [SerializeField]
        private ChoicePopup _rewards;

        [Tooltip("The big win or loss word, posted on a kit strip above the result screen.")]
        [SerializeField]
        private ResultBanner _banner;

        [Tooltip("The centred HP / coins / card row on the result screen.")]
        [SerializeField]
        private ResultSummary _summary;

        [Tooltip("CardDatabase ScriptableObject used to generate post-battle card offers.")]
        [SerializeField]
        private CardDatabase _cardDatabase;

        [Tooltip("The card picker the card reward opens. Skipping it returns to the rewards.")]
        [SerializeField]
        private CardPickerPanel _rewardScreen;

        [Tooltip("Seconds the Opinion meter has the screen before the result opens, so what ended the battle is seen.")]
        [SerializeField]
        [Min(0f)]
        private float _meterHold = 1f;

        private BattleResult _result;
        private bool _runEnds;
        private int _credibilityBefore;

        // This screen's rewards, drawn once when the battle ends so reopening shows the same ones.
        private int _funds;
        private bool _fundsClaimed;
        private List<CardData> _cardOffer;
        private bool _cardClaimed;
        private List<AllyData> _allies;
        private bool _allyPick;
        private readonly HashSet<AllyData> _alliesClaimed = new HashSet<AllyData>();

        private bool Won => _result != null && _result.isVictory;
        private bool IsCampaign => RunState.Current?.IsCampaignRun == true;

        private void OnEnable() =>
            // BattleEndState publishes the result on entering the end state, after the state-change
            // notice, so the screen opens here, with the result in hand.
            On<BattleEndedEvent>(OnBattleEnded);

        private void OnBattleEnded(BattleEndedEvent evt)
        {
            _result = evt.Result;
            _runEnds = false;
            _funds = 0;
            _fundsClaimed = _cardClaimed = false;
            _cardOffer = null;
            _allies = null;
            _alliesClaimed.Clear();

            var run = RunState.Current;
            _credibilityBefore = run?.Credibility ?? 0;
            if (Won)
                SettleVictory(run);
            else
                SettleDefeat(run);
            OpenResult(run).Forget();
        }

        private async UniTaskVoid OpenResult(RunState run)
        {
            if (_meterHold > 0f)
                await UniTask.WaitForSeconds(
                    _meterHold,
                    ignoreTimeScale: true,
                    cancellationToken: this.GetCancellationTokenOnDestroy()
                );
            if (_banner != null)
                _banner.Play(Title, Won);
            ShowRewards();

            // Played once, here: claiming a reward reopens the screen but must not replay the HP count.
            if (_summary != null)
                _summary.Show(
                    IsCampaign && run != null ? (int?)_credibilityBefore : null,
                    run?.Credibility ?? 0,
                    IsCampaign && run != null ? (int?)run.Funds : null,
                    _funds,
                    _cardOffer != null && _cardOffer.Count > 0 ? 1 : 0
                );
        }

        private void SettleVictory(RunState run)
        {
            run?.RecordBattleVictory();
            if (IsCampaign && !run.HasNextBattle)
                run.SettleDebate(run.CurrentEncounter, won: true);
            // Winning a boss debate sends you into the next week at full Credibility.
            if (Battle?.Boss != null)
                run?.RestoreCredibility();
            if (_cardDatabase == null)
                return;

            // The margin picks the tier: a strong win, a landslide and a maxed boss meter each have their own.
            int maxOpinion = Battle?.Opinion?.MaxOpinion ?? 100;
            RewardConfig tier = _cardDatabase.RewardsForWin(
                _result.finalOpinion,
                maxOpinion,
                bossFight: Battle?.Boss != null,
                encounterOverride: run?.CurrentEncounter?.RewardOverride
            );
            _funds = tier.Funds;
            // Winning well: conversions raise the rare odds (and can add a card), hostiles left lower them.
            _cardOffer = _cardDatabase.GenerateRewardOffer(
                Battle != null ? Battle.PlayerOrigin : default,
                rng: run?.Rng,
                cardsSinceRare: run?.CardsSinceRare ?? 0,
                config: tier,
                extraChoices: ExtraCardRewardChoicesPassive.Total(run?.Allies)
                    + tier.BonusChoicesForCrowd(_result.converted),
                rareBonus: tier.RareBonusForCrowd(_result.converted, _result.hostilesRemaining),
                buildFor: run
            );
            run?.NoteRewardOffer(_cardOffer);

            // The ally reward comes with the encounter's last round.
            if (IsCampaign && !run.HasNextBattle)
                _allies = run.DrawEncounterAllies(run.CurrentEncounter, out _allyPick);
        }

        private void SettleDefeat(RunState run)
        {
            bool survived =
                run?.RecordBattleDefeat(
                    _result?.finalOpinion ?? 0,
                    _result?.winLine ?? 0,
                    run.CurrentEncounter is { IsElite: true }
                ) == true;
            if (IsCampaign)
                run.SettleDebate(run.CurrentEncounter, won: false);
            // Losing a boss debate (the election) ends the run whatever Credibility is left.
            if (Battle?.Boss != null)
                survived = false;
            _runEnds = !survived;

            RewardConfig consolation = _cardDatabase?.DefeatRewards;
            if (!survived || !IsCampaign || consolation == null)
                return;
            _funds = consolation.Funds;
            // Not reported to NoteRewardOffer: a consolation offer shouldn't feed the rare pity timer.
            _cardOffer = _cardDatabase.GenerateRewardOffer(
                Battle != null ? Battle.PlayerOrigin : default,
                rng: run.Rng,
                config: consolation,
                extraChoices: ExtraCardRewardChoicesPassive.Total(run.Allies),
                buildFor: run
            );
        }

        #region Screen

        private void ShowRewards()
        {
            if (_rewards == null)
            {
                GameLogger.LogWarning("Battle", "PostBattleFlow has no reward screen; leaving the battle.", this);
                Leave();
                return;
            }

            var choices = new List<ChoicePopup.Choice>();
            int unclaimed = 0;

            if (_funds > 0)
            {
                if (!_fundsClaimed)
                    unclaimed++;
                choices.Add(
                    new ChoicePopup.Choice(
                        _fundsClaimed ? $"{NumberText.Pesos(_funds)} claimed" : $"Claim {NumberText.Pesos(_funds)}",
                        _fundsClaimed ? null : "Funds for the campaign chest.",
                        !_fundsClaimed,
                        ClaimFunds
                    )
                );
            }

            if (_cardOffer != null && _cardOffer.Count > 0 && _rewardScreen != null)
            {
                if (!_cardClaimed)
                    unclaimed++;
                choices.Add(
                    new ChoicePopup.Choice(
                        _cardClaimed ? "Card added"
                        : Won ? "Add a card to your deck"
                        : "Salvage a card",
                        _cardClaimed ? null : $"Choose 1 of {_cardOffer.Count}.",
                        !_cardClaimed,
                        OpenCardPick
                    )
                );
            }

            if (_allies != null && _allies.Count > 0)
            {
                if (_allyPick)
                {
                    bool picked = _alliesClaimed.Count > 0;
                    if (!picked)
                        unclaimed++;
                    choices.Add(
                        new ChoicePopup.Choice(
                            picked ? "Ally recruited" : "Choose an ally",
                            picked ? null : $"Recruit 1 of {_allies.Count}.",
                            !picked,
                            ShowAllyPick
                        )
                    );
                }
                else
                    foreach (var ally in _allies)
                    {
                        bool claimed = _alliesClaimed.Contains(ally);
                        if (!claimed)
                            unclaimed++;
                        choices.Add(
                            new ChoicePopup.Choice(
                                claimed ? $"{ally.AllyName} joined" : $"Recruit {ally.AllyName}",
                                claimed ? null : ally.Description,
                                !claimed,
                                () => ClaimAlly(ally)
                            )
                        );
                    }
            }

            choices.Add(
                new ChoicePopup.Choice(
                    LeaveLabel,
                    unclaimed > 0 ? "Skips the rewards you haven't claimed." : null,
                    true,
                    Leave
                )
            );
            _rewards.Open(Won ? "Rewards" : "Salvage", Body, null, null, choices);
        }

        private string Title
        {
            get
            {
                if (!Won)
                    return _runEnds && IsCampaign ? "The Campaign Is Over" : "Defeat";
                int max = Battle?.Opinion?.MaxOpinion ?? 100;
                if (_result.finalOpinion >= max)
                    return "Landslide!";
                return _result.wasJudgmentVictory ? "Won at Judgment" : "Victory";
            }
        }

        private string Body
        {
            get
            {
                int max = Battle?.Opinion?.MaxOpinion ?? 100;
                string meter = $"Opinion {_result.finalOpinion} / {max} · win line {_result.winLine}";
                if (Won)
                    return $"{meter}\nTurns taken: {_result.turnsToWin}";

                // The HP hit counts down in the summary row below; the body only explains it.
                if (IsCampaign && _runEnds)
                    return $"{meter}\n{(Battle?.Boss != null ? "You lost the election." : "Your Credibility is spent.")}";
                if (IsCampaign && RunState.Current?.CurrentEncounter is { IsElite: true })
                    return $"{meter}\nAn elite loss costs more.";
                return meter;
            }
        }

        private string LeaveLabel
        {
            get
            {
                if (!IsCampaign)
                    return "Play again";
                if (!Won)
                    return _runEnds ? "End the campaign" : "Back to the map";
                return RunState.Current.HasNextBattle ? "Next round" : "Back to the map";
            }
        }

        #endregion

        #region Claims

        private void ClaimFunds()
        {
            RunState.Current?.AdjustFunds(_funds);
            _fundsClaimed = true;
            ShowRewards();
        }

        private void OpenCardPick()
        {
            _rewards.Close();
            _rewardScreen.OpenSingle(
                Won ? "Choose a Card" : "Salvage Something",
                _cardOffer,
                "Take Card",
                picked =>
                {
                    if (picked != null)
                    {
                        RunState.Current?.AddCardToDeck(picked);
                        _cardClaimed = true;
                    }
                    ShowRewards();
                }
            );
        }

        // The boss pick lists its allies in the same screen, with a way back to the rewards.
        private void ShowAllyPick()
        {
            var choices = new List<ChoicePopup.Choice>();
            foreach (var ally in _allies)
                choices.Add(new ChoicePopup.Choice(ally.AllyName, ally.Description, true, () => ClaimAlly(ally)));
            choices.Add(new ChoicePopup.Choice("Back", "Return to the rewards.", true, ShowRewards));
            _rewards.Open("Choose an Ally", "One of them joins your campaign for good.", null, null, choices);
        }

        private void ClaimAlly(AllyData ally)
        {
            RunState.Current?.RecruitAlly(ally);
            _alliesClaimed.Add(ally);
            GameLogger.LogInfo("Battle", $"Ally recruited: '{ally.AllyName}'.", this);
            ShowRewards();
        }

        #endregion

        #region Leaving

        private void Leave()
        {
            _rewards?.Close();
            var run = RunState.Current;
            if (Won && run?.HasNextBattle == true)
            {
                // More rounds remain in THIS encounter: advance the index and reload into the next
                // fight, saved as pending so quitting before it resumes into it.
                run.AdvanceToNextBattle();
                run.SetPendingBattle(run.CurrentEncounter);
                Crookedile.Data.Save.SaveSystem.Checkpoint();
                SceneLoader.Instance?.ReloadCurrentScene();
                return;
            }
            ReturnToCampaignOrRestart(runEnded: !Won && _runEnds);
        }

        /// <summary>
        /// Sends the player back where they came from: the campaign map for a campaign run,
        /// or a fresh reload of the current (test) scene otherwise.
        /// </summary>
        /// <param name="runEnded">
        /// True only when the run is genuinely over (a defeat that took Credibility to 0, or a lost
        /// boss debate). A campaign run that merely finished an encounter, won or lost, must keep its
        /// RunState: clearing it would wipe the deck, Funds, Credibility, allies, and the day counter.
        /// </param>
        private void ReturnToCampaignOrRestart(bool runEnded)
        {
            if (!IsCampaign)
            {
                RunState.Clear();
                SceneLoader.Instance?.ReloadCurrentScene();
                return;
            }

            // Out of Credibility ends the run: the profile records it, the run save is deleted,
            // and the campaign scene sums it up.
            if (runEnded)
                Crookedile.Data.Save.SaveSystem.EndRun(RunEnding.LostBattle, RunState.Current.CurrentEncounter);
            else
                // What was claimed is on disk before the scene goes. Until here a quit replays the battle from its log
                // and offers the rewards again, so a claim is never lost or paid twice.
                Crookedile.Data.Save.SaveSystem.Checkpoint();

            SceneLoader.Instance?.LoadScene("campaign");
        }

        #endregion
    }
}
