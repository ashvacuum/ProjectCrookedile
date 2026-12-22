using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Returns lines played this battle (exhausted cards tagged "line": Signature Lines, Movie
    /// Quotes) to hand, overflowing into the draw pile (Reruns, Greatest Hits).
    /// </summary>
    [Serializable]
    public class ReturnPlayedLinesEffect : BattleEffect
    {
        public const string LineTag = "line";

        [Tooltip("Lines returned.")]
        [MinValue(1)]
        [SerializeField]
        private int _count = 1;

        [Tooltip(
            "Player choice (Greatest Hits), or random unless Rehearsed is in play (Reruns)."
        )]
        [SerializeField]
        private bool _playerChooses = false;

        public override void Execute(EffectExecutionContext ctx, int? amountOverride = null)
        {
            if (ctx.Deck == null)
                return;
            var lines = new List<CardData>();
            foreach (var card in ctx.Deck.ExhaustPile)
                if (card != null && card.HasTag(LineTag))
                    lines.Add(card);
            if (lines.Count == 0)
                return;

            bool choose = _playerChooses || (ctx.BattleManager?.Celebrity.RerunsChoose ?? false);
            ResolveCardSelection(
                lines,
                choose ? CardSelectionMode.PlayerChoice : CardSelectionMode.RandomAny,
                CardType.Pressure, // ignored by these modes
                _count == 1 ? "Return a line" : $"Return {_count} lines",
                _count,
                chosen =>
                {
                    foreach (var card in chosen)
                        if (!ctx.Deck.MoveFromExhaustToHand(card))
                            ctx.Deck.MoveFromExhaustToDrawPile(card);
                    GameLogger.LogInfo<ReturnPlayedLinesEffect>($"Returned {chosen.Count} line(s)");
                }
            );
        }

        public override string GetDescription() =>
            (_count == 1 ? "Return a" : $"Return {_count}")
            + (_playerChooses ? " played line" : " random played line")
            + (_count == 1 ? "" : "s")
            + (_playerChooses ? " of your choice to hand" : " to hand");
    }
}
