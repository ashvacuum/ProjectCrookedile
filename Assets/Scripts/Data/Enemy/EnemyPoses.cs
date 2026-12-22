using System;
using UnityEngine;

namespace Crookedile.Data.Enemy
{
    /// <summary>What an enemy at the panel is seen doing: a resting stance (the first three) or the move it is making.</summary>
    public enum EnemyPose
    {
        Idle,
        Hostile,
        Receptive,
        Condemn,
        Defend,
        Persuade,
        Rally,
        Recruit,
        Soothe,
    }

    /// <summary>
    /// An enemy's pose set beyond its portrait, which is the Idle pose. Every pose of one enemy is on the same canvas,
    /// facing left, with the body in the same place (cut by tools/enemy_cut.py), so swapping them never moves the figure.
    /// </summary>
    [Serializable]
    public class EnemyPoses
    {
        [Tooltip("Resting while Hostile. Also stands in for a missing Condemn or Rally.")]
        public Sprite Hostile;

        [Tooltip("Resting while Receptive. Also stands in for a missing Persuade or Soothe.")]
        public Sprite Receptive;

        [Tooltip("Making a direct attack on Opinion.")]
        public Sprite Condemn;

        [Tooltip("Making a Rebuke or Cover, and at rest while a Counter is waiting. Empty = Idle.")]
        public Sprite Defend;

        [Tooltip("Making a Win Back or Disrupt.")]
        public Sprite Persuade;

        [Tooltip("Making a Rally.")]
        public Sprite Rally;

        [Tooltip("Making a Recruit. Empty = Idle.")]
        public Sprite Recruit;

        [Tooltip("Making a Calm or Yield.")]
        public Sprite Soothe;

        /// <summary>The sprite for a pose, or its stand-in; null means the portrait (Idle).</summary>
        public Sprite Get(EnemyPose pose) =>
            pose switch
            {
                EnemyPose.Hostile => Hostile,
                EnemyPose.Receptive => Receptive,
                EnemyPose.Condemn => Or(Condemn, Hostile),
                EnemyPose.Rally => Or(Rally, Hostile),
                EnemyPose.Persuade => Or(Persuade, Receptive),
                EnemyPose.Soothe => Or(Soothe, Receptive),
                EnemyPose.Defend => Defend,
                EnemyPose.Recruit => Recruit,
                _ => null,
            };

        private static Sprite Or(Sprite sprite, Sprite standIn) =>
            sprite != null ? sprite : standIn;
    }
}
