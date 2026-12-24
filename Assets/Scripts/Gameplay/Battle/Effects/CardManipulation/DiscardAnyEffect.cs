using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// The player discards any number of cards from hand (zero included), then
    /// <see cref="_perCardDiscarded"/> runs once per card discarded (Clean House: draw 1; Daddy's
    /// Money: 5 Sway and a random enemy gains 1 Hostility). The pick goes through the battle's
    /// card choice, so a replay records it. These are effect discards: Owed cards play themselves.
    /// </summary>
    [Serializable]
    public class DiscardAnyEffect : BattleEffect
    {
        [Tooltip("Run once for every card discarded.")]
        [SerializeReference]
        private List<BattleEffect> _perCardDiscarded = new List<BattleEffect>();

        /// <summary>Single-target when a per-card effect is, so the card asks for a target.</summary>
        public override TargetType Target
        {
            get
            {
                foreach (var effect in _perCardDiscarded)
                    if (effect != null && effect.Target == TargetType.Opponent)
                        return TargetType.Opponent;
                return TargetType.Self;
            }
        }

        public override bool NeedsChosenEnemy => AnyNeedsChosenEnemy(_perCardDiscarded);

        public override TargetType Reach => ReachOf(_perCardDiscarded);

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            var deck = ctx.Deck;
            if (deck == null)
                return;
            ResolveCardSelection(
                deck.Hand,
                CardSelectionMode.PlayerChoice,
                CardType.Pressure, // ignored by player choice
                "Discard any number of cards",
                deck.HandCount,
                chosen =>
                {
                    int discarded = 0;
                    foreach (var card in chosen)
                        if (deck.DiscardCard(card))
                            discarded++;
                    for (int i = 0; i < discarded; i++)
                        ExecuteAll(_perCardDiscarded, ctx).Forget();
                    GameLogger.LogInfo<DiscardAnyEffect>($"Discarded {discarded}");
                },
                allowFewer: true
            );
        }

        public override string GetDescription() =>
            $"Discard any number. For each: {DescribeAll(_perCardDiscarded)}";
    }
}
