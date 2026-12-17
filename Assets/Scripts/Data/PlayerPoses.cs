using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>A battle moment the player's VN figure reacts to with its own pose.</summary>
    public enum PlayerPose
    {
        Idle,
        Talk,
        Attack,
        Persuade,
        Smug,
        Hit,
        Worried,
        Win,
        Lose,
    }

    /// <summary>
    /// An origin's VN pose set: one sprite per <see cref="PlayerPose"/>, every one on the same canvas with the feet on
    /// the same spot (cut by tools/pose_cut.py), so swapping them never moves the figure. A missing pose falls back to Idle.
    /// </summary>
    [Serializable]
    public class PlayerPoses
    {
        [Tooltip("Battle poses whose source art needs horizontal mirroring to face the crowd.")]
        public List<PlayerPose> MirroredPoses = new List<PlayerPose>();

        [Tooltip("The resting pose; also the fallback for any pose left empty.")]
        public Sprite Idle;

        [Tooltip("Mid-sentence: a Rhetoric card is played.")]
        public Sprite Talk;

        [Tooltip("A Pressure or Heckle card is played.")]
        public Sprite Attack;

        [Tooltip("A Policy card is played.")]
        public Sprite Persuade;

        [Tooltip("An enemy turns receptive or is converted.")]
        public Sprite Smug;

        [Tooltip("A push lands on the Opinion Meter.")]
        public Sprite Hit;

        [Tooltip("The resting pose while Opinion is low.")]
        public Sprite Worried;

        [Tooltip("Held after a victory.")]
        public Sprite Win;

        [Tooltip("Held after a defeat.")]
        public Sprite Lose;

        public Sprite Get(PlayerPose pose)
        {
            Sprite sprite = pose switch
            {
                PlayerPose.Talk => Talk,
                PlayerPose.Attack => Attack,
                PlayerPose.Persuade => Persuade,
                PlayerPose.Smug => Smug,
                PlayerPose.Hit => Hit,
                PlayerPose.Worried => Worried,
                PlayerPose.Win => Win,
                PlayerPose.Lose => Lose,
                _ => Idle,
            };
            return sprite != null ? sprite : Idle;
        }

        public bool IsMirrored(PlayerPose pose) => MirroredPoses != null && MirroredPoses.Contains(pose);
    }
}
