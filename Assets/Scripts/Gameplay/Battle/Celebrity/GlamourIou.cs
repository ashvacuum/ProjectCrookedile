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

        /// <summary>Unpaid Debt to Opinion damage.</summary>
        public const int DebtToOpinionRate = 1;

        /// <summary>Whether Support absorbs unpaid-Debt damage. Default: unblockable.</summary>
        public static readonly bool UnpaidDebtBlockable = false;

        /// <summary>Max Debt gained per turn; 0 = uncapped.</summary>
        public static readonly int MaxDebtPerTurn = 0;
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

    /// <summary>Normal Debt settles at next turn start; promised Debt waits for its commitment's deadline.</summary>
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

        public int Debt { get; private set; }
        public int DebtGainedThisTurn { get; private set; }
        public int TotalDebt => Debt + PromisedDebt;

        // Policy counts accumulate across copies and upgrades within the battle.

        /// <summary>Line of Credit: relief armed for the next Debt gain this turn.</summary>
        public int LineOfCreditReduction { get; set; }

        /// <summary>Payment Holiday: upcoming settlements skipped.</summary>
        public int SettlementsDelayed { get; set; }

        /// <summary>Too Big to Fail: upcoming unpaid-Debt damage instances negated.</summary>
        public int DebtWaivers { get; set; }

        /// <summary>Collateral: Support pays the Debt energy cannot, before the meter does.</summary>
        public bool SupportPaysDebt { get; set; }

        private int _heldSupport;

        /// <summary>Bailout: Soundbite added per unpaid-Debt damage, up to the per-turn cap.</summary>
        public CardData BailoutCard { get; set; }
        public int BailoutCapPerTurn { get; set; }

        private bool _lineOfCreditUsedThisTurn;
        private int _bailoutTokensThisTurn;

        public int MediaTrainingCost { get; set; }
        public int MediaTrainingDraw { get; set; }
        public bool MediaTrainingAvailable { get; set; }
        public int NextSwayMultiplier { get; set; } = 1;
        private int _creditDiscount;
        private int _playerTurn;
        private readonly List<(int debt, int dueTurn, int minimumCost)> _promises = new();

        public int PromisedDebt
        {
            get
            {
                int total = 0;
                foreach (var promise in _promises)
                    total += promise.debt;
                return total;
            }
        }

        /// <summary>Arms only the next positive Debt gain; it expires at the next player turn.</summary>
        public void ArmCredit(int reduction, int discount)
        {
            LineOfCreditReduction = reduction;
            _creditDiscount = discount;
            _lineOfCreditUsedThisTurn = false;
        }

        /// <summary>Reserved Debt cannot settle before the player has a turn to fulfil the promise.</summary>
        public void MakePromise(int amount, int minimumCost)
        {
            int held = Mathf.Min(amount, Debt);
            if (held <= 0)
                return;

            Debt -= held;
            _promises.Add((held, _playerTurn + 1, minimumCost));
        }

        /// <summary>A successful hand play closes the draw window and can fulfil due commitments.</summary>
        public void OnCardPlayed(CardData card, int energyPaid = 0)
        {
            MediaTrainingAvailable = false;
            bool isX = card.GetCosts().Exists(cost => cost.IsXCost);
            for (int i = _promises.Count - 1; i >= 0; i--)
                if (
                    _promises[i].dueTurn == _playerTurn
                    && (
                        card.PrintedCost >= _promises[i].minimumCost
                        || isX && energyPaid >= _promises[i].minimumCost
                    )
                )
                    _promises.RemoveAt(i);
        }

        /// <summary>Only missed commitments come due at turn end; fresh Debt keeps its normal deadline.</summary>
        public void SettlePromises(
            OpinionLedger ledger,
            BattleStats player,
            Func<CardData, int, int> addToHand
        )
        {
            int owed = 0;
            for (int i = _promises.Count - 1; i >= 0; i--)
            {
                if (_promises[i].dueTurn > _playerTurn)
                    continue;

                owed += _promises[i].debt;
                _promises.RemoveAt(i);
            }
            Collect(owed, ledger, player, addToHand);
        }

        public void ResetBattle()
        {
            SetOwed(0, 0);
            OverpromisedThisTurn = 0;
            NextShortfallFree = GlamourNoDecay = GlamourNoTick = false;
            ShortfallStepReduction = FirstGlamourCostDiscount = ExtraGlamourDecay = 0;
            TickBonusThreshold = TickBonus = 0;
            RerunsChoose = false;
            LineBonus = LinesPlayedThisBattle = 0;
            Debt = 0;
            LineOfCreditReduction = SettlementsDelayed = DebtWaivers = 0;
            SupportPaysDebt = false;
            _heldSupport = 0;
            BailoutCard = null;
            BailoutCapPerTurn = 0;
            MediaTrainingCost = MediaTrainingDraw = 0;
            _playerTurn = -1;
            _promises.Clear();
            ResetTurn();
        }

        /// <summary>Per-player-turn tallies; call at the start of each player turn.</summary>
        public void ResetTurn()
        {
            OverpromisedThisTurn = 0;
            SpentThisTurn = 0;
            LinesPlayedThisTurn = 0;
            GlamourDiscountUsedThisTurn = false;
            DebtGainedThisTurn = 0;
            _lineOfCreditUsedThisTurn = false;
            _bailoutTokensThisTurn = 0;
            _playerTurn++;
            LineOfCreditReduction = _creditDiscount = 0;
            NextSwayMultiplier = 1;
            MediaTrainingAvailable = MediaTrainingCost > 0;
        }

        /// <summary>Adds Debt after Line of Credit and the per-turn cap. Returns the Debt actually added.</summary>
        public int GainDebt(int amount, DeckManager deck = null)
        {
            if (LineOfCreditReduction > 0 && !_lineOfCreditUsedThisTurn && amount > 0)
            {
                _lineOfCreditUsedThisTurn = true;
                amount -= LineOfCreditReduction;
                if (deck != null && deck.HandCount > 0 && _creditDiscount > 0)
                {
                    int index = BattleRandom.Range(0, deck.HandCount);
                    deck.ReduceCostThisTurn(deck.Hand[index], _creditDiscount);
                }
                LineOfCreditReduction = 0;
            }

            if (CelebrityRules.MaxDebtPerTurn > 0)
                amount = Mathf.Min(amount, CelebrityRules.MaxDebtPerTurn - DebtGainedThisTurn);

            if (amount <= 0)
                return 0;
            Debt += amount;
            DebtGainedThisTurn += amount;
            return amount;
        }

        /// <summary>Cancels up to <paramref name="max"/> Debt (0 = all). Returns the amount cancelled.</summary>
        public int Forgive(int max)
        {
            int limit = max <= 0 ? Debt + PromisedDebt : max;
            int forgiven = Mathf.Min(limit, Debt);
            Debt -= forgiven;
            int left = limit - forgiven;
            for (int i = _promises.Count - 1; i >= 0 && left > 0; i--)
            {
                var p = _promises[i];
                int n = Mathf.Min(left, p.debt);
                left -= n;
                forgiven += n;
                if (n == p.debt)
                    _promises.RemoveAt(i);
                else
                    _promises[i] = (p.debt - n, p.dueTurn, p.minimumCost);
            }
            return forgiven;
        }

        /// <summary>
        /// Sets aside last turn's Support (up to the Debt) before it expires, for the coming
        /// settlement to use after energy. A delayed settlement holds nothing.
        /// </summary>
        public void HoldSupportForDebt(OpinionLedger ledger)
        {
            // ponytail: the Support bar drops before energy pays; settle before Support expiry if that reads wrong.
            if (SupportPaysDebt && SettlementsDelayed == 0)
                _heldSupport = ledger.SpendSupport(Debt);
        }

        /// <summary>
        /// Start-of-player-turn settlement: Debt eats starting energy (floor 0), the rest becomes
        /// Opinion damage that bypasses Support.
        /// </summary>
        public void Settle(
            OpinionLedger ledger,
            BattleStats player,
            Func<CardData, int, int> addToHand
        )
        {
            if (SettlementsDelayed > 0)
            {
                SettlementsDelayed--; // Payment Holiday: Debt stays on the books one more turn
                return;
            }
            int owed = Debt;
            if (owed <= 0)
                return;
            Debt = 0;

            Collect(owed, ledger, player, addToHand);
            _heldSupport = 0; // unused held Support would have expired anyway
        }

        private void Collect(
            int owed,
            OpinionLedger ledger,
            BattleStats player,
            Func<CardData, int, int> addToHand
        )
        {
            if (owed <= 0)
                return;

            var paid = Mathf.Min(owed, player.CurrentActionPoints);
            player.GainActionPoints(-paid);
            owed -= paid;

            if (SupportPaysDebt)
            {
                int held = Mathf.Min(owed, _heldSupport);
                _heldSupport -= held;
                owed -= held + ledger.SpendSupport(owed - held);
            }

            var damage = owed * CelebrityRules.DebtToOpinionRate;
            if (damage > 0 && DebtWaivers > 0)
            {
                DebtWaivers--; // Too Big to Fail
                damage = 0;
            }

            if (damage <= 0)
                return;

            if (CelebrityRules.UnpaidDebtBlockable)
                ledger.ApplyOpinionShift(damage, true, "Debt", -1, -1);
            else
                ledger.DecayOpinion(damage);
            EventBus.Publish(new DebtUnpaidEvent { OpinionLost = damage });

            if (BailoutCard == null)
                return;

            var tokens = Mathf.Min(damage, BailoutCapPerTurn - _bailoutTokensThisTurn);

            if (tokens <= 0)
                return;
            _bailoutTokensThisTurn += tokens;
            addToHand(BailoutCard, tokens);
        }
    }
}
