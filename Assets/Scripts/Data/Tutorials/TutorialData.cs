using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Tutorials
{
    /// <summary>
    /// A guided lesson: steps shown one at a time, each with a gate that holds the battle to one action (forced
    /// input) until it is done. Runs once per profile, in the first battle while tips are on (<c>TutorialPanel</c>).
    /// See docs/ftue.md.
    ///
    /// Create via: Assets → Create → Crookedile → Tutorial
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Tutorial", fileName = "Tutorial")]
    public class TutorialData : ScriptableObject
    {
        [ReadOnly]
        [Tooltip("Unique identifier — the asset's own file GUID. Recorded as seen in the profile once done or skipped.")]
        [SerializeField]
        private string _id;

        [ListDrawerSettings(ShowIndexLabels = true)]
        [SerializeField]
        private List<TutorialStep> _steps = new List<TutorialStep>();

        public string Id => _id;
        public IReadOnlyList<TutorialStep> Steps => _steps;

#if UNITY_EDITOR
        private void OnValidate()
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(this);
            if (string.IsNullOrEmpty(path))
                return;
            string guid = UnityEditor.AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid) || _id == guid)
                return;
            _id = guid;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }

    /// <summary>One step: what it says, what it lights up, and the gate that ends it.</summary>
    [Serializable]
    public class TutorialStep
    {
        [SerializeField]
        private string _title;

        [TextArea(2, 5)]
        [SerializeField]
        private string _text;

        [Tooltip(
            "Name of a UI object to light (as on hints), on top of the card and enemy the gate points at. Empty = none."
        )]
        [SerializeField]
        private string _highlight;

        [SerializeReference]
        [Required]
        private TutorialGate _gate;

        public string Title => _title;
        public string Text => _text;
        public string Highlight => _highlight;
        public TutorialGate Gate => _gate;
    }
}
