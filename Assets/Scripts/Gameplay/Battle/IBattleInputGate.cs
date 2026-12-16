using Crookedile.Data.Cards;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Narrows what the player may do, for a guided lesson (forced input). <see cref="BattleManager"/> asks it before
    /// a card counts as playable, before a play goes through and before the turn ends; null = no restriction.
    /// </summary>
    public interface IBattleInputGate
    {
        /// <summary>
        /// Whether <paramref name="card"/> may be played on enemy <paramref name="targetIndex"/>; -1 asks whether
        /// the card may be played at all (the hand's playable look).
        /// </summary>
        bool AllowsPlay(CardData card, int targetIndex);

        bool AllowsEndTurn();
    }
}
