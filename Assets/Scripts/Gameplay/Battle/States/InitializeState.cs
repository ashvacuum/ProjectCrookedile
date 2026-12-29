using Crookedile.Data;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>Initialize State — resets per-battle session state and draws the opening hand.</summary>
    internal class InitializeState : BattleStateBase
    {
        public InitializeState(BattleManager manager)
            : base(manager) { }

        public override void OnEnter()
        {
            GameLogger.LogInfo<BattleManager>("Initializing battle...");

            // Banked pools and the card-play pipeline reset per battle, not per turn.
            _manager.ResetBattleSessionState();

            // Draw the opening hand. The first player turn deliberately draws nothing
            // (TurnStartState), so this IS turn 1's hand — a 0 here means an empty turn 1.
            // Guard against a misconfigured Starting Hand Size by falling back to the
            // per-turn draw, then to 5, so a battle can never open handless.
            int openingHand = _manager.StartingHandSize;
            if (openingHand <= 0)
            {
                int fallback = _manager.CardsPerTurn > 0 ? _manager.CardsPerTurn : 5;
                GameLogger.LogWarning<BattleManager>(
                    $"Starting Hand Size is {openingHand} on BattleManager — set it in the "
                        + $"Inspector. Using {fallback} for the opening hand this battle."
                );
                openingHand = fallback;
            }
            _manager.PlayerDeck.StartBattle(openingHand);

            // A story that broke on the map follows the player in (NextBattleCardOutcome).
            if (RunState.Current != null)
                foreach (var card in RunState.Current.ConsumeNextBattleCards())
                    _manager.PlayerDeck.AddCardToHand(card);

            // Fire battle-start passive AFTER the opening hand is dealt
            // (e.g. Faith Leader's Opening Prayer draws 1 extra card on top of the base hand)
            _manager.Passives?.FireBattleStart(_manager.PlayerDeck);
            BeginFirstTurn().Forget();
        }

        /// <summary>
        /// Starts turn 1 once the player has answered any card choice a battle-start passive asked for:
        /// the passives after it wait for that answer, and act before the turn begins.
        /// </summary>
        private async UniTaskVoid BeginFirstTurn()
        {
            await _manager.CardChoiceAnswered();
            if (_manager.CurrentState != BattleState.BattleEnd)
                _manager.TransitionToState(BattleState.TurnStart);
        }
    }
}
