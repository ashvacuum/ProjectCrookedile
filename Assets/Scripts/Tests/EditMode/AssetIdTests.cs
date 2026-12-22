using System;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Data.Hints;
using Crookedile.Data.Tutorials;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Crookedile.Tests
{
    /// <summary>
    /// Saves and lookups find content by ID, so an asset's ID is its file GUID: a duplicated asset, which starts
    /// with the original's ID, gets its own. An instance with no file keeps the ID it was given.
    /// </summary>
    public class AssetIdTests
    {
        private static readonly Type[] ContentTypes =
        {
            typeof(AllyData),
            typeof(CardData),
            typeof(HintData),
            typeof(EnemyData),
            typeof(EnemyMoveData),
            typeof(BattleEncounterData),
            typeof(EventEncounterData),
            typeof(TutorialData),
        };

        [TestCaseSource(nameof(ContentTypes))]
        public void AssetHoldingAnotherAssetsId_TakesItsOwnGuid(Type type)
        {
            string guid = AssetDatabase.FindAssets($"t:{type.Name}").First();
            Object asset = AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guid), type);
            bool wasDirty = EditorUtility.IsDirty(asset);
            try
            {
                Assert.AreEqual(guid, IdAfterEdit(asset, "another asset's ID"));
            }
            finally
            {
                IdAfterEdit(asset, guid);
                if (!wasDirty)
                    EditorUtility.ClearDirty(asset);
            }
        }

        [TestCaseSource(nameof(ContentTypes))]
        public void InstanceWithNoFile_KeepsItsId(Type type)
        {
            var instance = ScriptableObject.CreateInstance(type);
            try
            {
                Assert.AreEqual("given", IdAfterEdit(instance, "given"));
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>Edits the ID as the inspector does, which makes Unity validate the object, and reads it back.</summary>
        private static string IdAfterEdit(Object target, string id)
        {
            using var serialized = new SerializedObject(target);
            serialized.FindProperty("_id").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            serialized.Update();
            return serialized.FindProperty("_id").stringValue;
        }
    }
}
