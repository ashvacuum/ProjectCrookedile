using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Hints
{
    /// <summary>
    /// One first-time hint: the line it shows and the moment that shows it (<see cref="HintTrigger"/>). Each hint
    /// shows once per profile (<c>ProfileData.SeenHints</c>), the first time its moment comes. See docs/ftue.md §5.
    ///
    /// Create via: Assets → Create → Crookedile → Hint
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Hint", fileName = "Hint")]
    public class HintData : ScriptableObject
    {
        [ReadOnly]
        [Tooltip("Unique identifier — the asset's own file GUID. Never edit by hand.")]
        [SerializeField]
        private string _id;

        [Tooltip("Short heading over the hint, e.g. \"Opinion\".")]
        [SerializeField]
        private string _title;

        [Tooltip("What the hint says. Name what just happened; one or two sentences.")]
        [TextArea(2, 5)]
        [SerializeField]
        private string _text;

        [Tooltip("The moment that shows this hint.")]
        [SerializeReference]
        [Required]
        private HintTrigger _trigger;

        [Tooltip(
            "Name of the UI object this hint is about. While the hint shows, the screen darkens around every "
                + "active object with this name and a frame lights it up. Empty = no spotlight."
        )]
        [SerializeField]
        private string _highlight;

        public string Id => _id;
        public string Title => _title;
        public string Text => _text;
        public HintTrigger Trigger => _trigger;
        public string Highlight => _highlight;

#if UNITY_EDITOR
        /// <summary>Keeps <see cref="_id"/> equal to the asset's file GUID, as EncounterData does.</summary>
        private void OnValidate()
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(path))
                return;
            string assetGuid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(assetGuid) || _id == assetGuid)
                return;
            _id = assetGuid;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
