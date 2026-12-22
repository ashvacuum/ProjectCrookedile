using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Localization;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// A self-contained, data-driven passive ability that fires effects in response to battle events.
    ///
    /// Composed of:
    ///   • One polymorphic <see cref="PassiveTriggerBase"/> — which event fires this passive
    ///   • Zero or more <see cref="PassiveConditionBase"/> — all must pass for the passive to fire
    ///   • One "one-shot" flag — if true, the passive fires exactly once per battle
    ///   • One or more <see cref="BattleEffect"/> — executed when all checks pass
    ///
    /// Card and origin passives both use this class. Authoring is done entirely in the Unity
    /// inspector via Odin's [SerializeReference] type picker — no code changes needed.
    ///
    /// Runtime state (<see cref="Spent"/>, <see cref="_fireCount"/>) must be reset via
    /// <see cref="ResetForBattle"/> at the start of each battle.
    /// </summary>
    [Serializable]
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, null, "Assembly-CSharp", null)]
    public class BattlePassive
    {
        [Tooltip("Which battle event causes this passive to attempt to fire.")]
        [SerializeReference]
        private PassiveTriggerBase _trigger;

        [Tooltip("All conditions must pass. Leave empty to always fire when the trigger fires.")]
        [SerializeReference]
        private List<PassiveConditionBase> _conditions = new List<PassiveConditionBase>();

        [Tooltip("If true, this passive fires exactly once per battle then goes silent.")]
        [SerializeField]
        private bool _oneShot;

        [Tooltip(
            "If true, this passive fires at most once per player turn (the first time its trigger "
                + "and conditions all pass that turn)."
        )]
        [SerializeField]
        private bool _oncePerTurn;

        [Tooltip(
            "Most times this passive fires per player turn (Talk Is Cheap: 2). 0 = no cap. "
                + "Once Per Turn overrides it."
        )]
        [HideIf("_oncePerTurn")]
        [MinValue(0)]
        [SerializeField]
        private int _maxPerTurn;

        [Tooltip("Effects executed when the passive fires. Reuses the BattleEffect hierarchy.")]
        [SerializeReference]
        private List<BattleEffect> _effects = new List<BattleEffect>();

        #region Runtime state (not serialized)
        /// <summary>True after a one-shot passive has fired. Reset via <see cref="ResetForBattle"/>.</summary>
        public bool Spent { get; private set; }

        /// <summary>Total trigger fires this battle for this passive (used by NthEventCondition).</summary>
        private int _fireCount;

        /// <summary>Player turn this passive last fired on, for the per-turn caps; -1 = never.</summary>
        private int _lastFiredTurn = -1;

        /// <summary>Times it fired on <see cref="_lastFiredTurn"/>.</summary>
        private int _firedOnLastTurn;

        #endregion

        #region Properties
        /// <summary>
        /// Derived identity for logs and audit messages — the trigger label, which can never
        /// go stale (the old hand-authored _name field defaulted to "New Passive" everywhere
        /// and was removed).
        /// </summary>
        public string Name => _trigger?.TriggerLabel ?? "(no trigger)";

        public PassiveTriggerBase Trigger => _trigger;
        public IReadOnlyList<BattleEffect> Effects => _effects;

        #endregion

        #region Core Dispatch
        /// <summary>
        /// Attempts to fire this passive against the current event and runtime state.
        /// </summary>
        /// <param name="evtCtx">The event that was dispatched.</param>
        /// <param name="evalCtx">Snapshot of runtime state for condition evaluation.</param>
        /// <param name="execCtx">Execution context used by BattleEffect.Execute.</param>
        /// <param name="choiceAnswered">Awaited after each effect, so the next one comes after the
        /// card choice it asked for; null runs the effects straight through.</param>
        /// <returns>True if the passive fired; false if the trigger did not match, the
        /// one-shot guard was active, or a condition failed.</returns>
        public async UniTask<bool> TryFire(
            PassiveEventContext evtCtx,
            PassiveEvaluationContext evalCtx,
            EffectExecutionContext execCtx,
            Func<UniTask> choiceAnswered
        )
        {
            if (_trigger == null)
                return false;
            if (!_trigger.Matches(evtCtx))
                return false;
            if (_oneShot && Spent)
                return false;
            int perTurnCap = _oncePerTurn ? 1 : _maxPerTurn;
            bool sameTurn = _lastFiredTurn == evalCtx.PlayerTurnNumber;
            if (perTurnCap > 0 && sameTurn && _firedOnLastTurn >= perTurnCap)
                return false;

            // Update fire count and expose it to conditions (e.g. NthEvent)
            _fireCount++;
            evalCtx.TriggerFireCount = _fireCount;

            // All conditions must pass
            foreach (var cond in _conditions)
                if (cond != null && !cond.Evaluate(evalCtx))
                    return false;

            // Commit one-shot guard before running effects to prevent re-entry
            if (_oneShot)
                Spent = true;
            _firedOnLastTurn = sameTurn ? _firedOnLastTurn + 1 : 1;
            _lastFiredTurn = evalCtx.PlayerTurnNumber;

            foreach (var effect in _effects)
            {
                effect?.Execute(execCtx);
                if (choiceAnswered != null)
                    await choiceAnswered();
            }

            GameLogger.LogInfo<BattlePassive>(
                $"[Passive: {Name}] fired (fire #{_fireCount}{(_oneShot ? ", one-shot" : "")})"
            );

            return true;
        }

        /// <summary>
        /// Resets runtime state at the start of a battle so the passive is ready to fire.
        /// </summary>
        public void ResetForBattle()
        {
            Spent = false;
            _fireCount = 0;
            _lastFiredTurn = -1;
            _firedOnLastTurn = 0;
        }

        /// <summary>Returns a human-readable description for UI display.</summary>
        public string GetDescription()
        {
            string trigger = _trigger != null ? _trigger.TriggerLabel : "No trigger";

            var labels = new List<string>();
            if (_conditions != null)
                foreach (var condition in _conditions)
                {
                    string merged = _trigger != null ? condition?.MergedLabel(_trigger) : null;
                    if (merged != null)
                    {
                        trigger = merged;
                        continue;
                    }
                    string label = condition?.ConditionLabel ?? "?";
                    if (label.Length > 0)
                        labels.Add(label);
                }

            var parts = new List<string>();
            if (_effects != null)
                foreach (var effect in _effects)
                    parts.Add(effect?.GetDescription() ?? "?");
            string effects = parts.Count > 0 ? EffectText.Sentences(parts) : "(no effects)";

            string text =
                labels.Count > 0
                    ? Loc.Get(
                        "passive.conditional",
                        ("trigger", trigger),
                        ("condition", EffectText.And(labels)),
                        ("effects", effects)
                    )
                    : Loc.Get("passive.always", ("trigger", trigger), ("effects", effects));

            if (_oneShot)
                return Loc.Get("passive.once_per_battle", ("passive", text));
            if (_oncePerTurn)
                return Loc.Get("passive.once_per_turn", ("passive", text));
            if (_maxPerTurn > 0)
                return Loc.Get("passive.max_per_turn", ("passive", text), ("max", _maxPerTurn));
            return text;
        }
        #endregion
    }
}
