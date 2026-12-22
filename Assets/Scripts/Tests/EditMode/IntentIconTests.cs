using System.Linq;
using Crookedile.Data.Enemy;
using NUnit.Framework;
using UnityEditor;

namespace Crookedile.Tests
{
    public class IntentIconTests
    {
        [Test]
        public void EveryMoveTypeHasAnIcon([Values] EnemyMoveType type)
        {
            // The badge above an enemy has no words, so a type without an icon would show an empty tag.
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyIntentTheme", new[] { "Assets/Data" }))
            {
                var theme = AssetDatabase.LoadAssetAtPath<EnemyIntentTheme>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.IsNotNull(theme.GetVisual(type).icon, $"{theme.name} has no icon for {type}");
            }
        }

        [Test]
        public void AttackIconsAreOnMovesThatPush()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyMoveData", new[] { "Assets/Data" }))
            {
                var move = AssetDatabase.LoadAssetAtPath<EnemyMoveData>(AssetDatabase.GUIDToAssetPath(guid));
                if (move.MoveType == EnemyMoveType.Counter)
                    continue;
                bool attackIcon =
                    move.MoveType
                        is EnemyMoveType.Attack
                            or EnemyMoveType.OffensiveBuff
                            or EnemyMoveType.DebuffAttack;
                bool pushes = move.Effects.Any(e => e?.GetDamagePreview() != null);
                Assert.AreEqual(pushes, attackIcon, $"{move.name} is {move.MoveType}: {move.Description}");
            }
        }
    }
}
