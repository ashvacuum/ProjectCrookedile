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
    }
}
