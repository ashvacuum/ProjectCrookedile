namespace Crookedile.Gameplay.Battle
{
    /// <summary>Whether a card's special effect would happen if it were played now, shown as a glow around it in hand.</summary>
    public enum CardCue
    {
        None, // it has no condition
        Met, // playing it now does its special effect
        Unmet, // it can be played, but without its special effect
    }
}
