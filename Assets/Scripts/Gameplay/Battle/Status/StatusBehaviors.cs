using System;
using Crookedile.Data.Localization;

namespace Crookedile.Gameplay.Battle
{
    // Foundation slice — representative behaviors covering each shape (debuff, pacify-outgoing,
    // pacify-denial, hostility flags, a manager-read buff). The rest are generated in the next phase.

    /// <summary>Deals X less Opinion per stack.</summary>
    [Serializable]
    public sealed class WeakenedStatus : StatusBehavior
    {
        public override string Id => "weakened";
        public override string DisplayName => "Flustered";
        public override bool IsDebuff => true;

        public override float ModifyOutgoingOpinion(float p, int stacks) => p - stacks;

        public override string Describe(int stacks) => $"Sways {stacks} less.";
    }

    /// <summary>
    /// Pacify status — counts toward conversion, and your Soothes on its owner are multiplied
    /// (<see cref="Crookedile.Data.FaithLeaderConfig.GuiltSootheMultiplier"/>), whatever the stacks.
    /// </summary>
    [Serializable]
    public sealed class GuiltStatus : StatusBehavior
    {
        private static int Multiplier =>
            Crookedile.Data.FaithLeaderConfig.Current.GuiltSootheMultiplier;

        public override string Id => "guilt";
        public override string DisplayName => Loc.Get("status.guilt.name");
        public override bool IsDebuff => true;
        public override StatusCategory Category => StatusCategory.Pacify;
        public override bool CountsTowardPacify => true;

        public override int ModifySootheReceived(int soothe, int stacks) =>
            stacks > 0 ? soothe * Multiplier : soothe;

        public override string Describe(int stacks) =>
            Loc.Get("status.guilt.desc", ("multiplier", Multiplier));
    }

    /// <summary>Won't listen to reason — hostility reductions are no-ops (the permanent villain).</summary>
    [Serializable]
    public sealed class HardenedStatus : StatusBehavior
    {
        public override string Id => "hardened";
        public override string DisplayName => "Hardened";
        public override bool IsDebuff => true;
        public override StatusCategory Category => StatusCategory.HostilityFlag;
        public override bool BlocksHostilityReduction => true;

        public override string Describe(int stacks) => "Can't be made receptive.";
    }

    /// <summary>
    /// Your follower while it lasts: can't be riled, takes no action against you, and copies
    /// your attacks and defends (<see cref="FanaticFollowers"/>). When it runs out the follower is
    /// disillusioned: back to neutral, plus Jaded (FaithLeaderConfig.JadedOnDisillusion)
    /// unless an upgraded Gospel is in play.
    /// </summary>
    [Serializable]
    public sealed class FanaticStatus : StatusBehavior
    {
        public override string Id => "fanatic";
        public override string DisplayName => "Fanatic";
        public override bool IsDebuff => false;
        public override StatusCategory Category => StatusCategory.HostilityFlag;
        public override bool BlocksHostilityGain => true;

        public override string Describe(int stacks) =>
            "Follows your lead: Sways when you Sway, adds Support when you gain Support. Won't act against you.";

        // Every Fanatic stack puts its owner at max receptive, however it was made (Gospel, God's
        // Chosen, The World Is Against Us), so turning a Fanatic fires "turns receptive" payoffs.
        public override void OnStacksGained(BattleStats owner, StatusEffectManager statuses) =>
            owner?.SetHostility(owner.MinHostility);

        public override void OnDepleted(BattleStats owner, StatusEffectManager statuses)
        {
            owner?.SetHostility(0);
            int jaded = Crookedile.Data.FaithLeaderConfig.Current.JadedOnDisillusion;
            if (jaded > 0 && BattleManager.Current?.Fanatics?.LapseWithoutJaded != true)
                statuses?.ApplyStatus(
                    StatusRegistry.Get<JadedStatus>(),
                    jaded,
                    StatusDurationType.Permanent
                );
            if (owner != null && owner.OwnerEnemyIndex >= 0)
                Crookedile.Core.EventBus.Publish(
                    new FanaticDisillusionedEvent { EnemyIndex = owner.OwnerEnemyIndex }
                );
        }
    }

    /// <summary>Steadfast — resists hostility gains by X per stack (protects converts).</summary>
    [Serializable]
    public sealed class DevotionStatus : StatusBehavior
    {
        public override string Id => "devotion";
        public override string DisplayName => "Devotion";
        public override bool IsDebuff => false;
        public override StatusCategory Category => StatusCategory.HostilityFlag;
        public override int HostilityResistPerStack => 1;

        public override string Describe(int stacks) => $"Resists hostility gains by {stacks}.";
    }

    /// <summary>Gain X Support at the start of each turn (read by BattleManager at turn start).</summary>
    [Serializable]
    public sealed class RitualStatus : StatusBehavior
    {
        public override string Id => "ritual";
        public override string DisplayName => "Airtime";
        public override bool IsDebuff => false;
        public override StatusCategory Category => StatusCategory.Special;

        public override string Describe(int stacks) =>
            $"Gain {stacks} Support (Denial for enemies) at the start of each turn.";
    }

    /// <summary>
    /// An enemy gets the audience talking: its stacks come off the meter, past Support, as each enemy turn ends. Silent
    /// while the enemy is Receptive (read by BattleManager at turn end).
    /// </summary>
    [Serializable]
    public sealed class CrowdMurmursStatus : StatusBehavior
    {
        public override string Id => "crowd_murmurs";
        public override string DisplayName => "Crowd Murmurs";
        public override bool IsDebuff => false;
        public override StatusCategory Category => StatusCategory.Special;

        public override string Describe(int stacks) =>
            $"You lose {stacks} Opinion at the end of every turn. Support doesn't block it. Stops while this enemy is Receptive.";
    }
}
