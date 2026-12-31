using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Player-side stacking status. Ticks after the enemy turn (BattleManager.EndTurn): pushes Opinion
    /// up by its stacks, and keeps them. Each enemy push that lowers Opinion takes some
    /// (CelebrityState.GlamourLostPerHit).
    /// </summary>
    [Serializable]
    public sealed class GlamourStatus : StatusBehavior
    {
        public override string Id => "glamour";
        public override string DisplayName => "Glamour";
        public override bool IsDebuff => false;

        public override string Describe(int stacks)
        {
            var battle = BattleManager.Current;
            int perHit =
                battle != null && battle.Celebrity != null
                    ? battle.Celebrity.GlamourLostPerHit
                    : CelebrityConfig.Current.GlamourLostPerHit;
            string tick = $"After the enemy turn, raise Opinion by {stacks}.";
            return perHit > 0 ? $"{tick} Each enemy push that lowers Opinion takes {perHit}." : tick;
        }
    }

    /// <summary>
    /// The Celebrity's rules and state for one battle: Glamour, owed Overpromise Glamour and Lines.
    /// BattleManager builds it during battle setup and calls it directly, in order:
    /// <see cref="ResetTurn"/> then <see cref="RepayOwedGlamour"/> at player turn start,
    /// <see cref="StripGlamourOnHit"/> on each enemy push that lowers Opinion, and
    /// <see cref="TickGlamour"/> as the enemy turn ends.
    /// </summary>
    [Debuggable("Celebrity", LogLevel.Info)]
    public class CelebrityState
    {
        private readonly StatusEffectManager _playerStatuses;
        private readonly OpinionLedger _opinion;

        public CelebrityState(StatusEffectManager playerStatuses, OpinionLedger opinion)
        {
            _playerStatuses = playerStatuses;
            _opinion = opinion;
        }

        #region Glamour

        public int CurrentGlamour => _playerStatuses.GetStacks<GlamourStatus>();

        /// <summary>Glamour each enemy push takes when it lowers Opinion, with this battle's changes.</summary>
        public int GlamourLostPerHit =>
            GlamourKeptOnHit || GlamourKeptThisTurn ? 0 : CelebrityConfig.Current.GlamourLostPerHit + ExtraGlamourPerHit;

        /// <summary>An enemy's push lowered Opinion: Glamour is lost every time.</summary>
        public void StripGlamourOnHit()
        {
            int amount = Mathf.Min(GlamourLostPerHit, CurrentGlamour);
            if (amount <= 0)
                return;
            _playerStatuses.RemoveStacksNotify<GlamourStatus>(amount);
            EventBus.Publish(new GlamourStrippedEvent { Amount = amount });
        }

        /// <summary>What the Glamour held now pushes when it ticks, before any echo chamber cut.</summary>
        public int GlamourTick
        {
            get
            {
                int glamour = CurrentGlamour;
                if (glamour <= 0 || GlamourNoTick)
                    return 0;
                return glamour + (TickBonus > 0 && glamour >= TickBonusThreshold ? TickBonus : 0);
            }
        }

        /// <summary>After the enemy turn: Glamour pushes Opinion up by its stacks. The pile stays.</summary>
        public void TickGlamour()
        {
            int push = GlamourTick;
            if (push <= 0)
                return;
            int before = _opinion.CurrentOpinion;
            _opinion.RaiseDirect(push);
            EventBus.Publish(new GlamourTickedEvent { Opinion = _opinion.CurrentOpinion - before });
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

        /// <summary>Household Name, Under Contract, Studio Contract: enemy pushes take no Glamour.</summary>
        public bool GlamourKeptOnHit { get; set; }

        /// <summary>Airbrushed: enemy pushes take no Glamour until the next player turn starts.</summary>
        public bool GlamourKeptThisTurn { get; set; }

        /// <summary>Under Contract: Glamour stops ticking into the meter.</summary>
        public bool GlamourNoTick { get; set; }

        /// <summary>Rehearsed: Reruns returns the line you choose instead of a random one.</summary>
        public bool RerunsChoose { get; set; }

        /// <summary>Quotable: each line deals this much more Sway and Soothes this much more.</summary>
        public int LineBonus { get; set; }

        /// <summary>Shock Value: each Signature Line deals this much more Sway and Aggravates its target this much.</summary>
        public int SignatureLineSway { get; set; }
        public int SignatureLineAggravate { get; set; }

        /// <summary>Lines played this battle / this turn (Broken Record, Stump Speech).</summary>
        public int LinesPlayedThisBattle { get; set; }
        public int LinesPlayedThisTurn { get; set; }

        /// <summary>Extra Glamour each enemy push takes (Manager's cost).</summary>
        public int ExtraGlamourPerHit { get; set; }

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
            {
                EventBus.Publish(new RepaymentKeptEvent());
                return;
            }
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

        public int NextSwayMultiplier { get; set; } = 1;

        public void ResetBattle()
        {
            SetOwed(0, 0);
            OverpromisedThisTurn = 0;
            NextShortfallFree = GlamourKeptOnHit = GlamourNoTick = false;
            ShortfallStepReduction = FirstGlamourCostDiscount = ExtraGlamourPerHit = 0;
            TickBonusThreshold = TickBonus = 0;
            RerunsChoose = false;
            LineBonus = LinesPlayedThisBattle = 0;
            SignatureLineSway = SignatureLineAggravate = 0;
            ResetTurn();
        }

        /// <summary>Per-player-turn tallies; call at the start of each player turn.</summary>
        public void ResetTurn()
        {
            OverpromisedThisTurn = 0;
            SpentThisTurn = 0;
            LinesPlayedThisTurn = 0;
            GlamourDiscountUsedThisTurn = GlamourKeptThisTurn = false;
            NextSwayMultiplier = 1;
        }
    }
}
