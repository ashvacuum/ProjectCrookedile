using System;
using Crookedile.Core;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Sole owner of the Opinion Meter and both shields: Support absorbs drops, Denial absorbs rises. Every change goes
    /// through here; the events it publishes only report what happened.
    /// </summary>
    public class OpinionLedger
    {
        private int _opinion;
        private readonly int _maxOpinion;

        // Both decay to 0 at turn start, before Ritual refills them.
        private int _support; // absorbs opinion drops (enemy attacks)
        private int _denial; // absorbs opinion rises (player cards)

        // Win condition — lets BattleManager end the battle.
        private readonly Action _onOpinionMaxed;

        // Loss condition, symmetric with _onOpinionMaxed.
        private readonly Action _onOpinionZeroed;

        // An enemy's push took Opinion off the meter: the class rules that answer a hit.
        private readonly Action _onEnemyHit;

        // Live-evaluated so the gain cut always reflects current room state, not a stale snapshot.
        private readonly Func<bool> _isEchoChamber;

        // Percent of a gain an echo chamber takes.
        private readonly int _echoChamberGainCut;

        public OpinionLedger(
            int maxOpinion,
            int startingOpinion,
            Action onOpinionMaxed,
            Func<bool> isEchoChamber = null,
            Action onOpinionZeroed = null,
            Action onEnemyHit = null,
            int echoChamberGainCut = 0
        )
        {
            _maxOpinion = Mathf.Max(1, maxOpinion);
            _opinion = Mathf.Clamp(startingOpinion, 0, _maxOpinion);
            _onOpinionMaxed = onOpinionMaxed;
            _onOpinionZeroed = onOpinionZeroed;
            _onEnemyHit = onEnemyHit;
            _isEchoChamber = isEchoChamber ?? (() => false);
            _echoChamberGainCut = Mathf.Clamp(echoChamberGainCut, 0, 100);
        }

        #region Properties

        public int CurrentOpinion => _opinion;

        /// <summary>
        /// Golden Parachute: the next time the meter would hit 0, it stops at 1 instead. Each
        /// charge saves once.
        /// </summary>
        public int LossGuards { get; set; }

        /// <summary>Bailout: loss guards that end as the next player turn starts. Used before <see cref="LossGuards"/>.</summary>
        public int LossGuardsThisTurn { get; set; }

        /// <summary>Opinion taken off the meter this battle, from any source (Failing Upward scaling).</summary>
        public int OpinionLostThisBattle { get; private set; }
        public int MaxOpinion => _maxOpinion;
        public float OpinionPercentage => (float)_opinion / _maxOpinion;
        public int CurrentSupport => _support;
        public int CurrentDenial => _denial;

        /// <summary>
        /// When set (Friends in High Places), the player's Support no longer expires at the start
        /// of their turn, so it carries over and stacks. Lasts the battle: the ledger is per battle.
        /// </summary>
        public bool SupportPersists { get; set; }

        #endregion

        #region Opinion pipeline (command)

        /// <summary>
        /// Routes a shift through the matching shield (toPlayer through Support, else Denial) and
        /// publishes <see cref="DamageDealtEvent"/> only after resolving, so the event can carry the
        /// honest raw/absorbed/applied split rather than the requested amount.
        /// </summary>
        public void ApplyOpinionShift(
            int amount,
            bool toPlayer,
            string attackerName,
            int sourceEnemyIndex,
            int targetEnemyIndex,
            bool isBossSource = false
        )
        {
            if (amount <= 0)
                return;

            int remaining = toPlayer ? AbsorbThroughSupport(amount) : AbsorbThroughDenial(amount);
            int applied = toPlayer ? Lower(remaining) : Raise(remaining);
            // The player's own costs and statuses name no enemy, so only a real push counts as a hit.
            if (toPlayer && applied > 0 && (sourceEnemyIndex >= 0 || isBossSource))
                _onEnemyHit?.Invoke();

            EventBus.Publish(
                new DamageDealtEvent
                {
                    Amount = amount,
                    Absorbed = amount - remaining,
                    Applied = applied,
                    IsToPlayer = toPlayer,
                    AttackerName = attackerName,
                    SourceEnemyIndex = sourceEnemyIndex,
                    IsBossSource = isBossSource,
                    TargetEnemyIndex = targetEnemyIndex,
                }
            );
        }

        /// <summary>An enemy push that ignores Support: straight off the meter, and still a hit.</summary>
        public void ApplyHitPastSupport(int amount)
        {
            if (Lower(amount) > 0)
                _onEnemyHit?.Invoke();
        }

        /// <summary>
        /// Raises opinion past the Denial shield (rally/Regeneration) — note "direct"
        /// deliberately still takes the echo-chamber cut, which is a room penalty, not a shield.
        /// </summary>
        public void RaiseDirect(int amount) => Raise(amount);

        /// <summary>
        /// Bleeds opinion toward 0 while the room is an echo chamber, bypassing shields because
        /// it is ambient sentiment loss rather than an attack.
        /// </summary>
        public void DecayOpinion(int amount) => Lower(amount);

        #endregion

        #region Opinion mutation

        /// <summary>
        /// What a raise of this size comes to in this room: converting an already-converted one is inefficient, so an echo
        /// chamber shrinks it, to the nearest whole point.
        /// </summary>
        public int GainAfterCut(int amount) =>
            _isEchoChamber() ? (amount * (100 - _echoChamberGainCut) + 50) / 100 : amount;

        /// <summary>Raises opinion; returns the delta actually applied (post echo-chamber cut/clamp).</summary>
        private int Raise(int amount)
        {
            if (amount <= 0)
                return 0;
            amount = GainAfterCut(amount);
            if (amount <= 0)
                return 0;
            int old = _opinion;
            _opinion = Mathf.Min(_opinion + amount, _maxOpinion);
            if (_opinion == old)
                return 0;
            EventBus.Publish(
                new OpinionChangedEvent
                {
                    OldValue = old,
                    NewValue = _opinion,
                    MaxValue = _maxOpinion,
                }
            );
            if (_opinion >= _maxOpinion)
                _onOpinionMaxed?.Invoke();
            return _opinion - old;
        }

        /// <summary>Lowers opinion; returns the delta actually applied (post clamp at 0).</summary>
        private int Lower(int amount)
        {
            if (amount <= 0)
                return 0;
            int old = _opinion;
            _opinion = Mathf.Max(_opinion - amount, 0);
            if (_opinion == 0 && LossGuards + LossGuardsThisTurn > 0 && old > 0)
            {
                if (LossGuardsThisTurn > 0)
                    LossGuardsThisTurn--;
                else
                    LossGuards--;
                _opinion = 1;
            }
            if (_opinion == old)
                return 0;
            int lost = old - _opinion;
            OpinionLostThisBattle += lost;
            EventBus.Publish(
                new OpinionChangedEvent
                {
                    OldValue = old,
                    NewValue = _opinion,
                    MaxValue = _maxOpinion,
                }
            );
            // Passives answer before the loss is checked, so one that raises Opinion here saves the battle.
            EventBus.Publish(new OpinionLostEvent());
            if (_opinion <= 0)
                _onOpinionZeroed?.Invoke();
            return lost;
        }

        #endregion

        #region Support / Denial

        public void GainSupport(int amount)
        {
            if (amount <= 0)
                return;
            int old = _support;
            _support += amount;
            EventBus.Publish(new SupportChangedEvent { OldValue = old, NewValue = _support });
        }

        public void GainDenial(int amount)
        {
            if (amount <= 0)
                return;
            int old = _denial;
            _denial += amount;
            EventBus.Publish(new DenialChangedEvent { OldValue = old, NewValue = _denial });
        }

        /// <summary>Drains up to <paramref name="amount"/> Support without touching the meter, returning what was actually removed.</summary>
        public int SpendSupport(int amount)
        {
            if (amount <= 0 || _support <= 0)
                return 0;
            int spent = Mathf.Min(amount, _support);
            int old = _support;
            _support -= spent;
            EventBus.Publish(new SupportChangedEvent { OldValue = old, NewValue = _support });
            return spent;
        }

        /// <summary>
        /// Expires a shield at its OWNER'S turn start, not every half-turn, so each one survives
        /// the opponent's full turn and actually gets a chance to absorb something.
        /// </summary>
        public void DecaySupportAndDenial(bool isPlayerTurn)
        {
            if (isPlayerTurn)
            {
                if (!SupportPersists)
                    ConsumeAllSupport();
            }
            else
                ConsumeAllDenial();
        }

        private int AbsorbThroughSupport(int amount)
        {
            if (amount <= 0 || _support <= 0)
                return amount;
            int absorbed = Mathf.Min(amount, _support);
            int old = _support;
            _support -= absorbed;
            EventBus.Publish(new SupportChangedEvent { OldValue = old, NewValue = _support });
            return amount - absorbed;
        }

        private int AbsorbThroughDenial(int amount)
        {
            if (amount <= 0 || _denial <= 0)
                return amount;
            int absorbed = Mathf.Min(amount, _denial);
            int old = _denial;
            _denial -= absorbed;
            EventBus.Publish(new DenialChangedEvent { OldValue = old, NewValue = _denial });
            return amount - absorbed;
        }

        private void ConsumeAllSupport()
        {
            if (_support <= 0)
                return;
            int old = _support;
            _support = 0;
            // IsDecay marks this as turn-start expiry so feedback skips the "Support lost" sting.
            EventBus.Publish(
                new SupportChangedEvent
                {
                    OldValue = old,
                    NewValue = 0,
                    IsDecay = true,
                }
            );
        }

        private void ConsumeAllDenial()
        {
            if (_denial <= 0)
                return;
            int old = _denial;
            _denial = 0;
            EventBus.Publish(
                new DenialChangedEvent
                {
                    OldValue = old,
                    NewValue = 0,
                    IsDecay = true,
                }
            );
        }

        #endregion
    }
}
