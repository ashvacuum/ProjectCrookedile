using System;
using Crookedile.Data.Cards;
using Cysharp.Threading.Tasks;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// How a card play waits for its animation: a direct call, because game flow must never block on an EventBus message.
    /// <c>BattleFeedbackController</c> registers itself on <see cref="BattleManager.CardPlayFeedback"/>; with none
    /// registered, effects land at once.
    /// </summary>
    public interface ICardPlayFeedback
    {
        /// <summary>
        /// Plays the card's VFX animation. The implementation MUST invoke
        /// <paramref name="onApplyEffects"/> exactly once at the hit frame and complete the
        /// returned task exactly once when the animation finishes — including on any failure
        /// path (failing to spawn VFX must fire the callback and complete immediately, or
        /// the battle stalls).
        /// </summary>
        UniTask PlayCardVFX(CardData card, Action onApplyEffects);
    }
}
