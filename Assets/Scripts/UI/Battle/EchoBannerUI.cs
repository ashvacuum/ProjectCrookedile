using Crookedile.Gameplay.Battle;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Announces the echo chamber across the screen: when the room becomes one, and at the start of every player turn it
    /// still is.
    /// </summary>
    public class EchoBannerUI : BattleBannerUI
    {
        [Tooltip("What the lettering says.")]
        [SerializeField]
        private string _words = "ECHO CHAMBER!";

        [SerializeField]
        private Color _titleColor = new Color(1f, 0.85f, 0.3f);

        [Tooltip("Seconds it waits when the chamber forms, so the enemies' stance callouts clear first.")]
        [SerializeField]
        [Min(0f)]
        private float _formDelay = 0.8f;

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Hide());
            On<BattleEndedEvent>(_ => Hide());
            On<EchoChamberChangedEvent>(evt =>
            {
                if (evt.Active)
                    Announce(_formDelay);
                else
                    Hide();
            });
            On<TurnStartedEvent>(evt =>
            {
                if (evt.IsPlayerTurn && Battle != null && Battle.IsEchoChamber)
                    Announce(0f);
            });
        }

        private void Announce(float delay)
        {
            if (Battle != null)
                Announce(
                    _words,
                    _titleColor,
                    $"Gains -{Battle.EchoChamberGainCut}%, and the crowd takes {Battle.HeckleDamage} when your turn ends",
                    delay
                );
        }
    }
}
