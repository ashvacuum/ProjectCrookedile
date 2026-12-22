using System.Reflection;
using Crookedile.Data.Enemy;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    public class EnemyPoseTests
    {
        [TestCase(EnemyMoveType.Attack, EnemyMoveCondition.None, EnemyPose.Condemn)]
        [TestCase(EnemyMoveType.Counter, EnemyMoveCondition.None, EnemyPose.Condemn)]
        [TestCase(EnemyMoveType.Ward, EnemyMoveCondition.None, EnemyPose.Defend)]
        [TestCase(EnemyMoveType.RileOthers, EnemyMoveCondition.None, EnemyPose.Rally)]
        [TestCase(
            EnemyMoveType.RileOthers,
            EnemyMoveCondition.AnyAllyReceptive,
            EnemyPose.Persuade
        )]
        [TestCase(EnemyMoveType.SummonMinion, EnemyMoveCondition.None, EnemyPose.Recruit)]
        [TestCase(EnemyMoveType.Yield, EnemyMoveCondition.None, EnemyPose.Soothe)]
        [TestCase(EnemyMoveType.Idle, EnemyMoveCondition.None, EnemyPose.Idle)]
        public void MoveStrikesItsPose(
            EnemyMoveType type,
            EnemyMoveCondition condition,
            EnemyPose expected
        )
        {
            var move = ScriptableObject.CreateInstance<EnemyMoveData>();
            Set(move, "_moveType", type);
            Set(move, "_condition", condition);
            Assert.That(move.Pose, Is.EqualTo(expected));
            Object.DestroyImmediate(move);
        }

        [Test]
        public void MissingPoseFallsBackToStanceThenPortrait()
        {
            Sprite idle = NewSprite(),
                hostile = NewSprite(),
                soothe = NewSprite();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            Set(enemy, "_portrait", idle);
            Set(enemy, "_poses", new EnemyPoses { Hostile = hostile, Soothe = soothe });

            Assert.That(enemy.GetPose(EnemyPose.Idle), Is.SameAs(idle));
            Assert.That(
                enemy.GetPose(EnemyPose.Rally),
                Is.SameAs(hostile),
                "forceful moves stand in with Hostile"
            );
            Assert.That(enemy.GetPose(EnemyPose.Soothe), Is.SameAs(soothe));
            Assert.That(
                enemy.GetPose(EnemyPose.Persuade),
                Is.SameAs(idle),
                "no Receptive pose to stand in"
            );
            Assert.That(enemy.GetPose(EnemyPose.Defend), Is.SameAs(idle));
            Object.DestroyImmediate(enemy);
        }

        private static Sprite NewSprite() =>
            Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);

        private static void Set(object target, string field, object value) =>
            target
                .GetType()
                .GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(target, value);
    }
}
