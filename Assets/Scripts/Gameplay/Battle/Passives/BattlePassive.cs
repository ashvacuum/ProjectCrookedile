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
    /// One passive ability as authored on a card, ally or enemy: when its trigger's event happens and every condition
    /// holds, its effects run. It also counts its own fires, so call <see cref="ResetForBattle"/> before each battle.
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

        /// <summary>Times its trigger matched this battle (NthEventCondition).</summary>
        private int _fireCount;

        /// <summary>Player turn this passive last fired on, for the per-turn caps; -1 = never.</summary>
        private int _lastFiredTurn = -1;

        /// <summary>Times it fired on <see cref="_lastFiredTurn"/>.</summary>
        private int _firedOnLastTurn;

        #endregion

        #region Properties
        /// <summary>The trigger's label, for logs and audits.</summary>
        public string Name => _trigger?.TriggerLabel ?? "(no trigger)";

        public PassiveTriggerBase Trigger => _trigger;
        public IReadOnlyList<BattleEffect> Effects => _effects;

        #endregion

        #region Core Dispatch
        /// <summary>
        /// Fires the passive if its trigger matches the event, it has fires left and its conditions hold. Returns whether
        /// it did.
        /// </summary>
        public async UniTask<bool> TryFire(
            PassiveEventContext evtCtx,
            PassiveEvaluationContext evalCtx,
            EffectExecutionContext execCtx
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

            // Counts matches, not fires, so "every 3rd card" keeps counting while another condition fails.
            _fireCount++;
            evalCtx.TriggerFireCount = _fireCount;

            foreach (var cond in _conditions)
                if (cond != null && !cond.Evaluate(evalCtx))
                    return false;

            // Before the effects, which may set off this same passive again.
            if (_oneShot)
                Spent = true;
            _firedOnLastTurn = sameTurn ? _firedOnLastTurn + 1 : 1;
            _lastFiredTurn = evalCtx.PlayerTurnNumber;

            await BattleEffect.ExecuteAll(_effects, execCtx);

            GameLogger.LogInfo<BattlePassive>(
                $"[Passive: {Name}] fired (fire #{_fireCount}{(_oneShot ? ", one-shot" : "")})"
            );

            return true;
        }

        public void ResetForBattle()
        {
            Spent = false;
            _fireCount = 0;
            _lastFiredTurn = -1;
            _firedOnLastTurn = 0;
        }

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
