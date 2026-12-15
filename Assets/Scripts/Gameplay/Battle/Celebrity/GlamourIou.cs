using System;
using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Cards;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Celebrity (Glamour / IOU build) engine tunables. Card numbers live on the card assets; only
    /// the rules every card shares are here. Sway = an Opinion push.
    /// </summary>
    public static class CelebrityRules
    {
        /// <summary>Glamour removed after each tick.</summary>
        public const int GlamourDecayPerTick = 1;
    }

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

    /// <summary>The Celebrity's per-battle state: Glamour rules, owed Overpromise Glamour, Lines and Media Training.</summary>
    public class CelebrityState
    {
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

        /// <summary>Glamour spent so far this player turn (Last Impressions, Afterglow); BattleManager.SpendGlamour adds to it.</summary>
        public int SpentThisTurn { get; private set; }

        public void NoteSpent(int amount) => SpentThisTurn += Mathf.Max(0, amount);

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
        /// Takes the repayment due now and advances the later one. Returns the amount due.
        /// </summary>
        public int TakeRepaymentDue()
        {
            int due = GlamourOwed;
            SetOwed(GlamourOwedLater, 0);
            return due;
        }

        #endregion

        public int MediaTrainingCost { get; set; }
        public int MediaTrainingDraw { get; set; }
        public bool MediaTrainingAvailable { get; set; }
        public int NextSwayMultiplier { get; set; } = 1;

        /// <summary>A successful hand play closes the Media Training draw window.</summary>
        public void OnCardPlayed() => MediaTrainingAvailable = false;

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
