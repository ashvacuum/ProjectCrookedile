namespace Crookedile.Gameplay.Battle
{
    using System;
    using System.Collections.Generic;
    using Crookedile.Core;
    using Crookedile.Data;
    using Crookedile.Data.Cards;
    using Crookedile.Data.Localization;
    using Crookedile.Utilities;
    using Cysharp.Threading.Tasks;
    using Sirenix.OdinInspector;
    using UnityEngine;

    public enum DamagePreviewType
    {
        Fixed,
        Random,
        EqualToSupport,
    }

    public struct DamagePreview
    {
        public DamagePreviewType Type;
        public int Amount;
        public int MinAmount;
        public int MaxAmount;
    }

    /// <summary>
    /// Abstract base class for all battle effects in the Crookedile effect system.
    ///
    /// Each concrete subclass owns only the serialized fields it actually needs — no
    /// ShowIf conditionals, no shared field pollution. To add a new effect type: create a
    /// new <c>[Serializable]</c> class inheriting from this, implement
    /// <see cref="Execute"/> and <see cref="GetDescription"/>. No other file changes required.
    ///
    /// Stored via <c>[SerializeReference]</c> on <see cref="Data.Cards.CardData"/> and
    /// <see cref="Data.Enemy.EnemyMoveData"/> — Odin Inspector renders a type-picker
    /// dropdown for heterogeneous lists.
    /// </summary>
    [Serializable]
    // Live description shown above each effect's fields in the inspector (card/enemy authoring),
    // so designers see what an effect does without reading code. Inherited by every concrete effect.
    [InfoBox(
        "@$value == null ? \"(no effect chosen)\" : $value.EditorSafeDescription()",
        InfoMessageType.None
    )]
    // Every concrete effect inherits this, so they all log under one "Effects" category
    // instead of one category per effect class.
    [Debuggable("Effects", LogLevel.Info)]
    public abstract class BattleEffect
    {
        /// <summary>
        /// The target type of this effect. Defaults to <see cref="TargetType.Self"/> for effects
        /// that have no explicit target (buffs, deck manipulation, etc.).
        /// Override in subclasses that expose a <c>_target</c> field.
        /// Used by <c>BattleManager</c> to determine whether a card raises hostility on a single enemy.
        /// </summary>
        public virtual TargetType Target => TargetType.Self;

        /// <summary>
        /// Who the strip on the card names for this effect. An effect that finds its own targets names them, and one that
        /// holds other effects answers for them. For display only; <see cref="Target"/> is what the rules read.
        /// </summary>
        public virtual TargetType Reach => Target;

        /// <summary>
        /// The first group the effects reach; with none, Opponent when one of them lands on an opponent, or else Self.
        /// </summary>
        public static TargetType ReachOf(params IReadOnlyList<BattleEffect>[] lists)
        {
            var reach = TargetType.Self;
            foreach (var list in lists)
            foreach (BattleEffect effect in list ?? Array.Empty<BattleEffect>())
            {
                TargetType next = effect?.Reach ?? TargetType.Self;
                if (next is not (TargetType.Self or TargetType.Opponent))
                    return next;
                if (next == TargetType.Opponent)
                    reach = next;
            }
            return reach;
        }

        /// <summary>
        /// True when the player must pick the enemy this lands on, so its card is aimed with the arrow. Sway moves the
        /// shared meter, so on its own it never needs one. An effect that holds other effects answers for them too.
        /// </summary>
        public virtual bool NeedsChosenEnemy =>
            Target is TargetType.Opponent or TargetType.Adjacent or TargetType.Neighbours;

        /// <summary>True when any effect in the list needs a chosen enemy.</summary>
        public static bool AnyNeedsChosenEnemy(List<BattleEffect> effects) =>
            effects != null && effects.Exists(e => e != null && e.NeedsChosenEnemy);

        /// <summary>True for the values that are read off the chosen enemy.</summary>
        protected static bool ReadsChosenEnemy(EffectContextValue value) =>
            value
                is EffectContextValue.CurrentHostility
                    or EffectContextValue.TargetIsHostile
                    or EffectContextValue.TargetIsReceptive
                    or EffectContextValue.TargetGuilt
                    or EffectContextValue.TargetTurnedReceptiveThisTurn;

        /// <summary>Filters boss audience selection without changing execution guards or player targeting.</summary>
        public virtual bool CanSelectBossTarget(BattleStats target) => true;

        /// <summary>
        /// Returns damage preview data for intent display. Non-damage effects return null.
        /// Override in damage subclasses to expose their amounts without executing.
        /// </summary>
        public virtual DamagePreview? GetDamagePreview() => null;

        /// <summary>
        /// Whether this effect's condition holds in <paramref name="ctx"/> right now, so the card can show it in hand,
        /// or null for an effect with no condition. Must not change state.
        /// </summary>
        public virtual bool? IsConditionMet(EffectExecutionContext ctx) => null;

        /// <summary>
        /// Notes in <paramref name="ctx"/>, a throwaway context, what this effect would do, so a condition printed
        /// after it on the same card ("If it turns Receptive") can be read before the card is played. Must not change
        /// battle state or roll dice.
        /// </summary>
        // ponytail: only a Soothe or Aggravate on the chosen enemy foresees anything, which is all today's cards ask
        // about. A condition on another running total ("if this drew a Scandal") needs its effect to override this.
        public virtual void Foresee(EffectExecutionContext ctx) { }

#if UNITY_EDITOR
        /// <summary>
        /// Editor-only health check: yields human-readable configuration problems with this effect
        /// (e.g. an unset required reference that would make it silently no-op). Empty when correctly
        /// configured. Override in subclasses that have required fields. Consumed by the Card Database
        /// health view so the database is provably consistent. Stripped from player builds.
        /// </summary>
        public virtual IEnumerable<string> GetConfigurationIssues()
        {
            yield break;
        }
#endif

        /// <summary>
        /// Executes this effect using the provided execution context.
        /// The context carries all dependencies (caster, target, deck, status managers)
        /// and accumulates results (Opinion shifted, Support gained) for
        /// triggered effects to read.
        /// </summary>
        /// <param name="ctx">Shared context for this card/move resolution.</param>
        /// <param name="amountOverride">
        /// Optional per-effect amount override — set by the Confused status effect to
        /// randomise card values 0–3. Effects that have a "main amount" should use
        /// <c>amountOverride ?? _amount</c>. Effects without a discrete amount ignore it.
        /// </param>
        public abstract void Execute(EffectExecutionContext ctx, int? amountOverride = null);

        /// <summary>
        /// Executes this effect and completes once the effects nested in it have run too. An effect
        /// that is only a list of others overrides this, and its <see cref="Execute"/> calls it.
        /// </summary>
        public virtual UniTask ExecuteAsync(EffectExecutionContext ctx, int? amountOverride = null)
        {
            Execute(ctx, amountOverride);
            return UniTask.CompletedTask;
        }

        /// <summary>
        /// Returns a human-readable description of what this effect does.
        /// Used for card tooltips, enemy move descriptions, and the card-design editor.
        /// May carry keyword markers: <see cref="KeywordGlossary.Strip"/> it before showing it as plain text.
        /// </summary>
        public abstract string GetDescription();

        /// <summary><see cref="GetDescription"/> for an effect on an enemy move, where the enemy is the one acting.</summary>
        public virtual string GetEnemyDescription() => GetDescription();

        /// <summary>
        /// Guarded wrapper around <see cref="GetDescription"/> used by the inspector InfoBox. A single
        /// effect with a latent null-deref in its description must not throw and break the entire
        /// CardData / EnemyMoveData inspector — it shows an error marker on that one row instead.
        /// Referenced by reflection from the <c>[InfoBox]</c> attribute, so it must stay public.
        /// </summary>
        public string EditorSafeDescription() => KeywordGlossary.Strip(SafeDescription());

        private string SafeDescription()
        {
            try
            {
                return GetDescription();
            }
            catch (Exception e)
            {
                return $"(description error: {e.GetType().Name})";
            }
        }

        #region Amount resolution
        /// <summary>
        /// Resolves an effect's runtime amount: a Confused override wins; otherwise the authored
        /// fixed value (when <paramref name="source"/> is FixedAmount) or the context-sourced value.
        /// Shared by amount-based effects so the resolution rule lives in one place.
        /// </summary>
        protected static int ResolveAmount(
            EffectExecutionContext ctx,
            int? amountOverride,
            int fixedAmount,
            EffectContextValue source
        ) =>
            amountOverride
            ?? (source == EffectContextValue.FixedAmount ? fixedAmount : ctx.GetValue(source));

        /// <summary>Amount for descriptions: the fixed value, or what the value reads ("your Glamour").</summary>
        protected static string DescribeAmount(int fixedAmount, EffectContextValue source) =>
            source == EffectContextValue.FixedAmount
                ? fixedAmount.ToString()
                : EffectText.Amount(source);

        /// <summary>
        /// Resolves a scaled effect amount:
        ///   base (fixed or context-sourced; Confused override wins)
        ///   × per-X context value (e.g. HostileEnemyCount = "per hostile enemy")
        ///   × flat multiplier.
        /// Sentinels for backward compatibility with assets authored before scaling existed:
        /// a per-X of None or FixedAmount means "no scaling" (missing enum fields deserialize
        /// to FixedAmount), and a multiplier ≤ 0 is treated as 1 (missing floats deserialize to 0).
        /// </summary>
        protected static int ResolveScaledAmount(
            EffectExecutionContext ctx,
            int? amountOverride,
            int fixedAmount,
            EffectContextValue source,
            EffectContextValue perXSource,
            float multiplier
        )
        {
            int baseAmount = ResolveAmount(ctx, amountOverride, fixedAmount, source);
            int scale = IsScaling(perXSource) ? ctx.GetValue(perXSource) : 1;
            float mult = multiplier <= 0f ? 1f : multiplier;
            return Mathf.RoundToInt(baseAmount * scale * mult);
        }

        private static EffectExecutionContext _previewCtx;
        private static List<int?> _previewAmounts;

        /// <summary>
        /// <see cref="GetDescription"/> with scaled amounts as they stand for a card about to be played. Each one is
        /// added to <paramref name="amounts"/> in order, null where it can't be known yet.
        /// ponytail: reads the state before the card's first effect. A card that changes a value and then scales
        /// with it needs an override that keeps the formula, as Backhanded Thanks does.
        /// </summary>
        public string DescribeNow(EffectExecutionContext ctx, List<int?> amounts)
        {
            _previewCtx = ctx;
            _previewAmounts = amounts;
            try
            {
                return GetDescription();
            }
            finally
            {
                _previewCtx = null;
                _previewAmounts = null;
            }
        }

        private static bool TryPreview(
            int fixedAmount,
            EffectContextValue source,
            EffectContextValue perXSource,
            float multiplier,
            out int amount
        )
        {
            amount = 0;
            bool fixedBase = source == EffectContextValue.FixedAmount;
            if (_previewCtx == null || (fixedBase && !IsScaling(perXSource)))
                return false;
            int? value = fixedBase ? fixedAmount : _previewCtx.PreviewValue(source);
            int? scale = IsScaling(perXSource) ? _previewCtx.PreviewValue(perXSource) : 1;
            int? now =
                value == null || scale == null
                    ? null
                    : Mathf.RoundToInt(value.Value * scale.Value * (multiplier <= 0f ? 1f : multiplier));
            _previewAmounts.Add(now);
            amount = now ?? 0;
            return now != null;
        }

        /// <summary>Scaled amount for descriptions, e.g. "5 per Hostile enemy ×2".</summary>
        protected static string DescribeScaledAmount(
            int fixedAmount,
            EffectContextValue source,
            EffectContextValue perXSource,
            float multiplier
        ) =>
            TryPreview(fixedAmount, source, perXSource, multiplier, out int now)
                ? now.ToString()
                : DescribeScaling(DescribeAmount(fixedAmount, source), perXSource, multiplier);

        private static string DescribeScaling(string amount, EffectContextValue perXSource, float multiplier)
        {
            if (IsScaling(perXSource))
                amount = Loc.Get("value.per", ("amount", amount), ("unit", EffectText.PerUnit(perXSource)));
            if (multiplier > 0f && !Mathf.Approximately(multiplier, 1f))
                amount = Loc.Get("value.times", ("amount", amount), ("multiplier", multiplier));
            return amount;
        }

        /// <summary>
        /// A scaled amount of the keyword <paramref name="unitId"/> with the unit where it reads: "3 Support per
        /// Energy paid", or "Support equal to your Glamour" when the amount comes from a value.
        /// </summary>
        protected static string DescribeQuantity(
            int fixedAmount,
            EffectContextValue source,
            EffectContextValue perXSource,
            float multiplier,
            string unitId
        )
        {
            string unit = KeywordGlossary.Mark(unitId);
            if (TryPreview(fixedAmount, source, perXSource, multiplier, out int now))
                return Loc.Get("quantity.fixed", ("amount", now), ("unit", unit));
            string text =
                source == EffectContextValue.FixedAmount
                    ? Loc.Get("quantity.fixed", ("amount", fixedAmount), ("unit", unit))
                    : Loc.Get("quantity.from_value", ("unit", unit), ("value", EffectText.Amount(source)));
            return DescribeScaling(text, perXSource, multiplier);
        }

        private static bool IsScaling(EffectContextValue perXSource) =>
            perXSource != EffectContextValue.None && perXSource != EffectContextValue.FixedAmount;

        #endregion

        #region Shared opinion helpers
        /// <summary>
        /// Shifts Opinion from <paramref name="attacker"/> toward <paramref name="target"/>.
        /// Routes through <see cref="OpinionLedger.ApplyOpinionShift"/> which absorbs through the
        /// session shield, moves the meter, and publishes <see cref="DamageDealtEvent"/> as a
        /// notification. Hostile-enemy multiplier still applies when enemies attack. Thorns on
        /// the target reflects the shift back through the same ledger.
        /// </summary>
        /// <returns>The Opinion shift that reached the meter, pre session-shield absorption.</returns>
        protected internal static int ApplyOpinion(
            BattleStats target,
            BattleStats attacker,
            int baseAmount,
            EffectExecutionContext ctx
        )
        {
            if (ctx.IsPlayerCard && target != ctx.PlayerStats)
                baseAmount *= ctx.SwayMultiplier;
            else if (!ctx.IsPlayerCard && target == ctx.PlayerStats)
                baseAmount = WithLatch(baseAmount, ctx);

            StatusEffectManager attackerMgr = ctx.GetStatusEffectManager(attacker);
            StatusEffectManager targetMgr = ctx.GetStatusEffectManager(target);

            // The player's class modifier scales the Sway its cards push, before statuses.
            if (ctx.IsPlayerCard && target != ctx.PlayerStats && ctx.BattleManager != null)
                baseAmount = ctx.BattleManager.PlayerClassModifiers.ModifySway(baseAmount);

            int mod = attackerMgr?.ModifyDamageDealt(baseAmount) ?? baseAmount;
            int thornsReflected = 0;
            if (targetMgr != null)
                mod = targetMgr.ModifyDamageTaken(
                    mod,
                    attacker,
                    isAttackerPlayer: ctx.IsPlayerCard,
                    thornsReflected: out thornsReflected
                );

            // Hostility never scales the number: it picks which moves an enemy uses (its stance's
            // move list), and a hostile enemy hits harder only through a harder authored move.

            // Thorns reflects back at the attacker's side first (preserving prior ordering).
            if (thornsReflected > 0)
                RouteOpinion(
                    ctx,
                    thornsReflected,
                    toPlayer: ctx.IsPlayerCard,
                    attackerName: targetMgr?.OwnerName ?? "Thorns",
                    sourceEnemyIndex: -1,
                    targetEnemyIndex: -1
                );

            RouteOpinion(
                ctx,
                mod,
                toPlayer: target == ctx.PlayerStats,
                attackerName: ctx.AttackerName,
                sourceEnemyIndex: ctx.IsPlayerCard ? -1 : ctx.AttackerEnemyIndex,
                targetEnemyIndex: ctx.IsPlayerCard ? ctx.AttackerEnemyIndex : -1
            );

            ctx.LastDamageDealt += mod;
            return mod;
        }

        /// <summary>An enemy hit with what the Scandals the player holds add to it. A hit of 0 stays 0.</summary>
        protected static int WithLatch(int hit, EffectExecutionContext ctx) =>
            hit > 0 && ctx.BattleManager != null ? hit + ctx.BattleManager.EnemyLatch : hit;

        /// <summary>
        /// Sends an Opinion shift through the battle's <see cref="OpinionLedger"/> (the command path).
        /// When no BattleManager is present (e.g. the unit-test harness), falls back to publishing
        /// the notification only — there is no meter to move.
        /// </summary>
        private static void RouteOpinion(
            EffectExecutionContext ctx,
            int amount,
            bool toPlayer,
            string attackerName,
            int sourceEnemyIndex,
            int targetEnemyIndex
        )
        {
            if (amount <= 0)
                return;

            OpinionLedger ledger = ctx.BattleManager?.Opinion;
            if (ledger != null)
            {
                ledger.ApplyOpinionShift(
                    amount,
                    toPlayer,
                    attackerName,
                    sourceEnemyIndex,
                    targetEnemyIndex,
                    isBossSource: ctx.IsBossMove
                );
            }
            else
            {
                // Test-harness fallback (no ledger): nothing absorbs, so the full amount applies.
                EventBus.Publish(
                    new DamageDealtEvent
                    {
                        Amount = amount,
                        Absorbed = 0,
                        Applied = amount,
                        IsToPlayer = toPlayer,
                        AttackerName = attackerName,
                        SourceEnemyIndex = sourceEnemyIndex,
                        IsBossSource = ctx.IsBossMove,
                        TargetEnemyIndex = targetEnemyIndex,
                    }
                );
            }
        }

        #endregion

        #region Session Support/Denial helpers

        protected static void ApplyGainSupport(int amount, EffectExecutionContext ctx)
        {
            if (ctx.BattleManager == null)
                return;
            // The player's class modifier scales the Support its cards grant, before statuses.
            if (ctx.IsPlayerCard)
                amount = ctx.BattleManager.PlayerClassModifiers.ModifyComposure(amount);
            int modified = ctx.PlayerStatusEffects?.ModifySupportGained(amount) ?? amount;
            ctx.BattleManager.GainSupport(modified);
            ctx.LastSupportGained += modified;
        }

        protected static void ApplyGainDenial(int amount, EffectExecutionContext ctx)
        {
            if (ctx.BattleManager == null)
                return;
            // The caster's own statuses fold the Denial it gains (ModifyDenialGained).
            if (ctx.CasterStatusEffects != null)
                amount = ctx.CasterStatusEffects.ModifyDenialGained(amount);
            ctx.BattleManager.GainDenial(amount);
        }

        #endregion

        #region Nested effect lists
        /// <summary>
        /// Runs an effect list in order against one context. An effect after one that asked for a card
        /// choice waits for the answer, so it finds the cards as that answer left them; a list that asks
        /// for nothing before its last effect runs straight through.
        /// </summary>
        /// <param name="amounts">Overrides per effect, by index; <paramref name="amountOverride"/> covers the rest.</param>
        internal static async UniTask ExecuteAll(
            IReadOnlyList<BattleEffect> effects,
            EffectExecutionContext ctx,
            int? amountOverride = null,
            int[] amounts = null
        )
        {
            if (effects == null)
                return;
            var battle = ctx.BattleManager;
            bool asked = false;
            for (int i = 0; i < effects.Count; i++)
            {
                if (effects[i] == null)
                    continue;
                if (asked)
                    await battle.CardChoiceAnswered();
                int askedBefore = battle != null ? battle.CardChoicesAsked : 0;
                await effects[i].ExecuteAsync(
                    ctx,
                    amounts != null && i < amounts.Length ? amounts[i] : amountOverride
                );
                asked = battle != null && battle.CardChoicesAsked != askedBefore;
            }
        }

        /// <summary>A nested effect list's descriptions joined into one sentence; empty for none.</summary>
        protected static string DescribeAll(IReadOnlyList<BattleEffect> effects)
        {
            if (effects == null || effects.Count == 0)
                return "";
            var parts = new List<string>();
            foreach (var effect in effects)
                if (effect != null)
                    parts.Add(effect.SafeDescription());
            return EffectText.Then(parts);
        }
        #endregion

        #region Shared card-selection helper
        /// <summary>
        /// Central card-selection resolver — routes to player-choice UI or random auto-pick.
        /// <list type="bullet">
        ///   <item><see cref="CardSelectionMode.PlayerChoice"/> — asks <see cref="BattleManager.RequestCardChoice"/></item>
        ///   <item><see cref="CardSelectionMode.RandomAny"/> — picks randomly from full pool</item>
        ///   <item><see cref="CardSelectionMode.RandomByType"/> — filters by <paramref name="filterType"/>, then picks randomly</item>
        ///   <item><see cref="CardSelectionMode.ThisCard"/> — resolves to <paramref name="thisCard"/> (ctx.OwnerCard), ignoring the pool</item>
        /// </list>
        /// </summary>
        protected static void ResolveCardSelection(
            IReadOnlyList<CardData> pool,
            CardSelectionMode mode,
            CardType filterType,
            string choiceTitle,
            int count,
            Action<List<CardData>> onResolved,
            bool allowFewer = false,
            CardData thisCard = null,
            Func<CardData, CardData> preview = null
        )
        {
            // ThisCard: the card the effect is printed on — bypasses the pool entirely (the
            // played card sits in the discard, not the hand, at resolve time).
            if (mode == CardSelectionMode.ThisCard)
            {
                var self = new List<CardData>();
                if (thisCard != null)
                    self.Add(thisCard);
                onResolved?.Invoke(self);
                return;
            }

            var candidates = new List<CardData>();
            foreach (var c in pool)
            {
                if (c == null)
                    continue;
                if (mode == CardSelectionMode.RandomByType && c.CardType != filterType)
                    continue;
                candidates.Add(c);
            }

            if (candidates.Count == 0)
            {
                onResolved?.Invoke(new List<CardData>());
                return;
            }

            if (mode == CardSelectionMode.PlayerChoice)
            {
                BattleManager.Current?.RequestCardChoice(
                    new CardChoiceRequest
                    {
                        Title = choiceTitle,
                        Choices = candidates,
                        RequiredCount = Mathf.Min(count, candidates.Count),
                        AllowFewer = allowFewer,
                        OnConfirmed = onResolved,
                        Preview = preview,
                    }
                );
            }
            else
            {
                int pickCount = Mathf.Min(count, candidates.Count);
                var chosen = new List<CardData>();
                var remaining = new List<CardData>(candidates);
                for (int i = 0; i < pickCount; i++)
                {
                    int idx = BattleRandom.Range(0, remaining.Count);
                    chosen.Add(remaining[idx]);
                    remaining.RemoveAt(idx);
                }
                onResolved?.Invoke(chosen);
            }
        }
        #endregion
    }
}
