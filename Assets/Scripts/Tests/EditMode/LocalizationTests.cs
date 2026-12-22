using System.Linq;
using Crookedile.Data.Campaign;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>The rules every string table and every translatable asset must keep (docs/localization.md).</summary>
    public class LocalizationTests
    {
        #region Event choices

        [Test]
        public void EveryEventChoiceHasItsOwnId()
        {
            foreach (var evt in Load<EventEncounterData>())
            {
                CollectionAssert.DoesNotContain(evt.Options.Select(o => o.ID), string.Empty, evt.name);
                CollectionAssert.AllItemsAreUnique(evt.Options.Select(o => o.ID), evt.name);
            }
        }

        [Test]
        public void ADuplicatedChoiceGetsANewIdAndTheOriginalKeepsIts()
        {
            var evt = ScriptableObject.CreateInstance<EventEncounterData>();
            var serialized = new SerializedObject(evt);
            var options = serialized.FindProperty("_options");
            options.arraySize = 1;
            serialized.ApplyModifiedProperties();
            string original = evt.Options[0].ID;
            Assert.IsNotEmpty(original);

            serialized.Update();
            options.InsertArrayElementAtIndex(0); // the inspector's duplicate: a copy, ID and all
            serialized.ApplyModifiedProperties();
            Assert.AreEqual(2, evt.Options.Count);
            Assert.AreEqual(original, evt.Options[0].ID);
            Assert.AreNotEqual(original, evt.Options[1].ID);

            string second = evt.Options[1].ID;
            serialized.Update();
            options.MoveArrayElement(1, 0);
            serialized.ApplyModifiedProperties();
            Assert.AreEqual(second, evt.Options[0].ID, "Reordering must not change IDs");
            Object.DestroyImmediate(evt);
        }

        #endregion

        private static T[] Load<T>()
            where T : Object =>
            AssetDatabase
                .FindAssets($"t:{typeof(T).Name}", new[] { "Assets/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .ToArray();
    }
}
