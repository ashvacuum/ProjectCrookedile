using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Data.Boss;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using UnityEngine;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// Setup data for initializing a battle.
    /// Player brings a card deck and origin; opponents are one or more scripted enemies.
    /// </summary>
    [Serializable]
    public class BattleSetup
    {
        public OriginType playerOrigin;

        [Tooltip("Central origin database — source of the player's max AP and portrait.")]
        public OriginDatabase originDatabase;

        public List<CardData> playerDeck = new List<CardData>();

        /// <summary>All enemies present in this room (1–5). Order = display order.</summary>
        public List<EnemyData> enemies = new List<EnemyData>();

        [Tooltip("Optional rival, never included in the audience roster.")]
        public BossData boss;

        /// <summary>Maximum number of player turns before Judgment is called. 0 = no limit.</summary>
        public int? maxTurns;

        /// <summary>Starting Opinion Meter value. When null, defaults to half of maxOpinion.</summary>
        public int? startingOpinion;

        /// <summary>
        /// How much of <see cref="startingOpinion"/> the district's Poll Rating gave, or took when below 0. Already
        /// counted in; the opening shows it.
        /// </summary>
        public int communityOpinion;

        /// <summary>The district whose voters gave or took <see cref="communityOpinion"/>.</summary>
        public DistrictData district;

        /// <summary>What <see cref="communityOpinion"/> is, in words.</summary>
        public string CommunityLine =>
            $"{(district != null ? district.DisplayName : "The district")} {(communityOpinion > 0 ? "backs you" : "is against you")}: start with {communityOpinion:+0;-0} Opinion";

        /// <summary>Maximum Opinion Meter value. Defaults to 100.</summary>
        public int? maxOpinion;

        /// <summary>
        /// Seed for <see cref="BattleRandom"/>. A run passes a draw from its own stream so the
        /// battle replays from the run seed; null takes one from Unity's stream instead.
        /// </summary>
        public int? seed;

        /// <summary>Max AP per turn for the player's origin. Defaults to 3 when unconfigured.</summary>
        public int GetPlayerMaxActionPoints()
        {
            if (
                originDatabase != null
                && originDatabase.TryGet(playerOrigin, out var entry)
                && entry.MaxActionPoints > 0
            )
                return entry.MaxActionPoints;
            return 3;
        }

        /// <summary>Portrait sprite for the player's origin, or null when unconfigured.</summary>
        public Sprite GetPlayerPortrait() =>
            originDatabase != null && originDatabase.TryGet(playerOrigin, out var entry)
                ? entry.Portrait
                : null;

        /// <summary>The player origin's VN pose set, or null when unconfigured.</summary>
        public PlayerPoses GetPlayerPoses() =>
            originDatabase != null && originDatabase.TryGet(playerOrigin, out var entry) ? entry.Poses : null;

        /// <summary>Face icon for the player's origin, or null when unconfigured.</summary>
        public Sprite GetPlayerIcon() =>
            originDatabase != null && originDatabase.TryGet(playerOrigin, out var entry)
                ? entry.Icon
                : null;

        /// <summary>Display name of the player's origin ("Faith Leader"), or the enum name when unset.</summary>
        public string GetPlayerName() =>
            originDatabase != null
            && originDatabase.TryGet(playerOrigin, out var entry)
            && !string.IsNullOrEmpty(entry.DisplayName)
                ? entry.DisplayName
                : playerOrigin.ToString();
    }

    /// <summary>Result data from a completed battle.</summary>
    [Serializable]
    public class BattleResult
    {
        public bool isVictory;
        public int turnsToWin;
        public int finalOpinion;
        public bool wasJudgmentVictory;

        /// <summary>Opinion the turn limit required to win (BattleManager.JudgmentWinLine).</summary>
        public int winLine;

        /// <summary>The player's own turns, where <see cref="turnsToWin"/> counts both sides'.</summary>
        public int playerTurns;

        /// <summary>The meter's size: a win at this Opinion is a landslide.</summary>
        public int maxOpinion;

        /// <summary>Enemies converted this battle (Faith Leader conversions; silences don't count).</summary>
        public int converted;

        /// <summary>Every enemy that was in the room, summons included, was converted at least once.</summary>
        public bool wholeRoomConverted;

        /// <summary>Enemies still in the fight and Hostile when it ended.</summary>
        public int hostilesRemaining;
    }
}
