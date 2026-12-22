#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Crookedile.Utilities
{
    /// <summary>
    /// Editor-only helpers for authoring assets: the "New X" buttons that spare a trip through the
    /// Project window when filling in a list, and the IDs assets are saved under.
    /// </summary>
    public static class AuthoringAssets
    {
        /// <summary>
        /// Creates a <typeparamref name="T"/> asset in the same folder as <paramref name="owner"/>
        /// and returns it. Beside the owner, not inside it, so other content can reference the
        /// result too — use <c>AddObjectToAsset</c> directly when a child asset is what you want.
        /// </summary>
        public static T CreateBeside<T>(Object owner, string baseName)
            where T : ScriptableObject
        {
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(owner));
            if (string.IsNullOrEmpty(folder))
                folder = "Assets";

            var asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(
                asset,
                AssetDatabase.GenerateUniqueAssetPath($"{folder}/{baseName}.asset")
            );
            EditorUtility.SetDirty(owner);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>
        /// Keeps <paramref name="id"/> equal to the asset's file GUID, so a duplicated asset can't keep the
        /// original's ID. Call from <c>OnValidate</c>. An instance with no file (tests, runtime copies) keeps
        /// the ID it has.
        /// </summary>
        public static void SyncId(Object asset, ref string id)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(asset));
            if (string.IsNullOrEmpty(guid) || id == guid)
                return;

            id = guid;
            EditorUtility.SetDirty(asset);
        }
    }
}
#endif
