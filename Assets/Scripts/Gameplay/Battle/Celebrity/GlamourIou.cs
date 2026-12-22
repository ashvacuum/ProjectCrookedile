using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Player-side stacking status. Ticks after the enemy turn (BattleManager.EndTurn): pushes Opinion
    /// up by its stacks, then decays. An enemy turn that gets past Support takes some first
    /// (CelebrityConfig.GlamourLostOnLeak).
    /// </summary>
    [Serializable]
    public sealed class GlamourStatus : StatusBehavior
    {
        public override string Id => "glamour";
        public override string DisplayName => "Glamour";
        public override bool IsDebuff => false;

        public override string Describe(int stacks)
        {
            var config = CelebrityConfig.Current;
            string tick =
                $"After the enemy turn, raise Opinion by {stacks}, then lose {config.GlamourDecayPerTick}.";
            return config.GlamourLostOnLeak > 0
                ? $"{tick} If an enemy gets past your Support that turn, lose {config.GlamourLostOnLeak} first."
                : tick;
        }
    }

    /// <summary>
    /// The Celebrity's rules and state for one battle: Glamour, owed Overpromise Glamour, Lines and
    /// Media Training. BattleManager builds it during battle setup and calls it directly, in order:
    /// <see cref="ResetTurn"/> then <see cref="RepayOwedGlamour"/> at player turn start, and
    /// <see cref="StripGlamourOnLeak"/> then <see cref="TickGlamour"/> as the enemy turn ends.
    /// </summary>
    [Debuggable("Celebrity", LogLevel.Info)]
    public class CelebrityState
    {
        private readonly StatusEffectManager _playerStatuses;
        private readonly OpinionLedger _opinion;
        private readonly DeckManager _deck;

        // Media Training is a player decision like a card play: taken only when the battle is ready
        // for one, and recorded so a replay makes it too.
        private readonly Func<bool> _isReadyForInput;
        private readonly Action<BattleInput> _recordInput;

        public CelebrityState(
            StatusEffectManager playerStatuses,
            OpinionLedger opinion,
            DeckManager deck,
            Func<bool> isReadyForInput,
            Action<BattleInput> recordInput
        )
        {
            _playerStatuses = playerStatuses;
            _opinion = opinion;
            _deck = deck;
            _isReadyForInput = isReadyForInput;
            _recordInput = recordInput;
        }

        #region Glamour

        public int CurrentGlamour => _playerStatuses.GetStacks<GlamourStatus>();

        /// <summary>
        /// End of the enemy turn, before the tick: if any enemy push got past Support this turn,
        /// Glamour loses the config's amount, once however many pushes leaked.
        /// </summary>
        // ponytail: applied at turn end, not on the first leaking hit; nothing reads Glamour mid
        // enemy turn, so only the read-out timing differs. Hook OpinionLedger.Lower if it must show on the hit.
        public void StripGlamourOnLeak(int opinionLostThisTurn)
        {
            int amount = Mathf.Min(CelebrityConfig.Current.GlamourLostOnLeak, CurrentGlamour);
            if (amount <= 0 || opinionLostThisTurn <= 0)
                return;
            _playerStatuses.RemoveStacksNotify<GlamourStatus>(amount);
            EventBus.Publish(new GlamourStrippedEvent { Amount = amount });
        }

        /// <summary>After the enemy turn: Glamour pushes Opinion up by its stacks, then decays.</summary>
        public void TickGlamour()
        {
            int glamour = CurrentGlamour;
            if (glamour <= 0)
                return;
            if (!GlamourNoTick)
            {
                int bonus = TickBonus > 0 && glamour >= TickBonusThreshold ? TickBonus : 0;
                int before = _opinion.CurrentOpinion;
                _opinion.RaiseDirect(glamour + bonus);
                EventBus.Publish(
                    new GlamourTickedEvent { Opinion = _opinion.CurrentOpinion - before }
                );
            }
            if (!GlamourNoDecay)
                _playerStatuses.RemoveStacks<GlamourStatus>(
                    CelebrityConfig.Current.GlamourDecayPerTick + ExtraGlamourDecay
                );
        }

        /// <summary>
        /// Spends Glamour (card costs, Pity Party, Iconic Line) and announces it, so spend
        /// payoffs (Reruns) fire. Returns the Glamour actually spent.
        /// </summary>
        public int SpendGlamour(int amount)
        {
            int spent = Mathf.Min(amount, CurrentGlamour);
            if (spent <= 0)
                return 0;
            _playerStatuses.RemoveStacksNotify<GlamourStatus>(spent);
            SpentThisTurn += spent;
            EventBus.Publish(new GlamourSpentEvent { Amount = spent });
            return spent;
        }

        #endregion

        #region Overpromise (owed Glamour)

        /// <summary>Glamour owed back at the start of the next player turn.</summary>
        public int GlamourOwed
        {
            get => _glamourOwed;
            private set => SetOwed(value, _glamourOwedLater);
        }

        /// <summary>Glamour owed the turn after next (Payment Holiday, Empty Promise).</summary>
        public int GlamourOwedLater
        {
            get => _glamourOwedLater;
            private set => SetOwed(_glamourOwed, value);
        }

        private int _glamourOwed;
        private int _glamourOwedLater;

        private void SetOwed(int now, int later)
        {
            if (now == _glamourOwed && later == _glamourOwedLater)
                return;
            _glamourOwed = now;
            _glamourOwedLater = later;
            EventBus.Publish(new OwedGlamourChangedEvent { Owed = now, OwedLater = later });
        }

        public int GlamourOwedTotal => GlamourOwed + GlamourOwedLater;

        /// <summary>Glamour Overpromised so far this player turn (Hype Machine).</summary>
        public int OverpromisedThisTurn { get; private set; }

        /// <summary>Glamour spent so far this player turn (Last Impressions, Afterglow); SpendGlamour adds to it.</summary>
        public int SpentThisTurn { get; private set; }

        /// <summary>Too Big to Fail: the next shortfall costs no Opinion.</summary>
        public bool NextShortfallFree { get; set; }

        /// <summary>Loan Officer: missed repayments read this many steps lower on the curve.</summary>
        public int ShortfallStepReduction { get; set; }

        /// <summary>Talent Agent: the first Glamour-cost card each turn costs this much less Glamour.</summary>
        public int FirstGlamourCostDiscount { get; set; }
        public bool GlamourDiscountUsedThisTurn { get; set; }

        /// <summary>Household Name / Under Contract: Glamour stops decaying.</summary>
        public bool GlamourNoDecay { get; set; }

        /// <summary>Under Contract: Glamour stops ticking into the meter.</summary>
        public bool GlamourNoTick { get; set; }

        /// <summary>Rehearsed: Reruns returns the line you choose instead of a random one.</summary>
        public bool RerunsChoose { get; set; }

        /// <summary>Quotable: each line deals this much more Sway and Soothes this much more.</summary>
        public int LineBonus { get; set; }

        /// <summary>Lines played this battle / this turn (Broken Record, Stump Speech).</summary>
        public int LinesPlayedThisBattle { get; set; }
        public int LinesPlayedThisTurn { get; set; }

        /// <summary>Extra decay per tick (Manager's cost).</summary>
        public int ExtraGlamourDecay { get; set; }

        /// <summary>Entourage: at or above the threshold, Glamour ticks this much more.</summary>
        public int TickBonusThreshold { get; set; }
        public int TickBonus { get; set; }

        /// <summary>Overpromise X: X Glamour now, owed back next turn.</summary>
        public void Overpromise(int amount)
        {
            if (amount <= 0)
                return;
            GlamourOwed += amount;
            OverpromisedThisTurn += amount;
        }

        /// <summary>Owe Glamour without gaining any (NDA's cost).</summary>
        public void Owe(int amount)
        {
            if (amount > 0)
                GlamourOwed += amount;
        }

        /// <summary>Cancels up to <paramref name="max"/> owed Glamour (0 = all), nearest due first.</summary>
        public int CancelOwed(int max)
        {
            int want = max <= 0 ? GlamourOwedTotal : Mathf.Min(max, GlamourOwedTotal);
            int fromNow = Mathf.Min(want, GlamourOwed);
            SetOwed(GlamourOwed - fromNow, GlamourOwedLater - (want - fromNow));
            return want;
        }

        /// <summary>This turn's repayment waits a turn (Payment Holiday).</summary>
        public void DelayRepayment()
        {
            SetOwed(0, GlamourOwedLater + GlamourOwed);
        }

        /// <summary>
        /// Overpromise repayment at the start of the player turn: owed Glamour comes out of the
        /// pile, and what was put off comes due next; each Glamour short costs Opinion on the
        /// Celebrity config's curve.
        /// </summary>
        public void RepayOwedGlamour()
        {
            int due = GlamourOwed;
            SetOwed(GlamourOwedLater, 0);
            if (due <= 0)
                return;
            int paid = Mathf.Min(due, CurrentGlamour);
            if (paid > 0)
                _playerStatuses.RemoveStacksNotify<GlamourStatus>(paid);
            int missed = due - paid;
            if (missed <= 0)
                return;
            int cost = 0;
            if (NextShortfallFree)
                NextShortfallFree = false;
            else
            {
                cost = CelebrityConfig.Current.ShortfallCost(
                    Mathf.Max(0, missed - ShortfallStepReduction)
                );
                _opinion.DecayOpinion(cost);
            }
            EventBus.Publish(new RepaymentMissedEvent { Missed = missed, OpinionLost = cost });
            GameLogger.LogInfo<CelebrityState>(
                $"Repayment short by {missed} Glamour: -{cost} Opinion"
            );
        }

        #endregion

        public int MediaTrainingCost { get; set; }
        public int MediaTrainingDraw { get; set; }
        public bool MediaTrainingAvailable { get; private set; }
        public int NextSwayMultiplier { get; set; } = 1;

        public bool CanUseMediaTraining =>
            MediaTrainingCost > 0
            && MediaTrainingDraw > 0
            && MediaTrainingAvailable
            && _isReadyForInput()
            && CurrentGlamour >= MediaTrainingCost
            && !_deck.IsHandFull
            && _deck.DeckCount + _deck.DiscardCount > 0;

        /// <summary>The draw window closes on the first card play or when the turn ends.</summary>
        public bool TryUseMediaTraining()
        {
            if (!CanUseMediaTraining)
                return false;

            _recordInput(new BattleInput { Kind = BattleInputKind.MediaTraining });
            MediaTrainingAvailable = false;
            SpendGlamour(MediaTrainingCost);
            _deck.DrawCards(MediaTrainingDraw);
            return true;
        }

        /// <summary>A successful hand play closes the Media Training draw window.</summary>
        public void OnCardPlayed() => MediaTrainingAvailable = false;

        /// <summary>The end of the player's turn closes it too.</summary>
        public void OnPlayerTurnEnd() => MediaTrainingAvailable = false;

        public void ResetBattle()
        {
            SetOwed(0, 0);
            OverpromisedThisTurn = 0;
            NextShortfallFree = GlamourNoDecay = GlamourNoTick = false;
            ShortfallStepReduction = FirstGlamourCostDiscount = ExtraGlamourDecay = 0;
            TickBonusThreshold = TickBonus = 0;
            RerunsChoose = false;
            LineBonus = LinesPlayedThisBattle = 0;
            MediaTrainingCost = MediaTrainingDraw = 0;
            ResetTurn();
        }

        /// <summary>Per-player-turn tallies; call at the start of each player turn.</summary>
        public void ResetTurn()
        {
            OverpromisedThisTurn = 0;
            SpentThisTurn = 0;
            LinesPlayedThisTurn = 0;
            GlamourDiscountUsedThisTurn = false;
            NextSwayMultiplier = 1;
            MediaTrainingAvailable = MediaTrainingCost > 0;
        }
    }
}
