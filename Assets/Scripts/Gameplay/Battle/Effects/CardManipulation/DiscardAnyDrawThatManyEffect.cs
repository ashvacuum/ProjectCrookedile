using System;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Clean House: the player discards any number of cards from hand (zero included), then draws
    /// that many, plus <see cref="_extraDraw"/>. The pick goes through the battle's card choice, so
    /// a replay records it. Discards are effect discards: Owed cards among them play themselves.
    /// </summary>
    [Serializable]
    public class DiscardAnyDrawThatManyEffect : BattleEffect
    {
        [Tooltip("Cards drawn on top of one per card discarded (the upgrade's bonus).")]
        [MinValue(0)]
        [SerializeField]
        private int _extraDraw;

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
                    int draw = discarded + _extraDraw;
                    int drawn = draw > 0 ? deck.DrawCards(draw) : 0;
                    GameLogger.LogInfo<DiscardAnyDrawThatManyEffect>(
                        $"Discarded {discarded}, drew {drawn}"
                    );
                },
                allowFewer: true
            );
        }

        public override string GetDescription() =>
            _extraDraw > 0
                ? $"Discard any number of cards, draw that many plus {_extraDraw}"
                : "Discard any number of cards, draw that many";
    }
}
