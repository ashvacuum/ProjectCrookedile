using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Battle
{
    /// <summary>
    /// ScriptableObject that maps each status id (<see cref="Crookedile.Gameplay.Battle.StatusBehavior.Id"/>,
    /// e.g. "guilt") to a display icon and tint color. A status's name and text come from its behavior.
    /// One asset is shared by all <see cref="Crookedile.UI.Battle.StatusEffectPanelUI"/> instances.
    ///
    /// Create via: Right-click → Crookedile / Battle / Status Effect Icon Map
    /// </summary>
    [CreateAssetMenu(
        fileName = "StatusEffectIconMap",
        menuName = "Crookedile/Battle/Status Effect Icon Map"
    )]
    public class StatusEffectIconMapSO : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip(
                "Stable status id — must match a StatusBehavior.Id (lowercase, e.g. \"guilt\")."
            )]
            public string id;

            [Tooltip("Icon sprite shown in the buff/debuff pill.")]
            [PreviewField(ObjectFieldAlignment.Right)]
            public Sprite icon;

            [Tooltip("Tint color applied to the icon image.")]
            public Color color;
        }

        [SerializeField]
        [Searchable]
        [ListDrawerSettings(ListElementLabelName = "id")]
        private List<Entry> _entries = new List<Entry>();

        private Dictionary<string, Entry> _lookup;

        private void BuildLookup()
        {
            _lookup = new Dictionary<string, Entry>(
                _entries.Count,
                StringComparer.OrdinalIgnoreCase
            );
            foreach (var entry in _entries)
                if (!string.IsNullOrEmpty(entry.id))
                    _lookup[entry.id] = entry;
        }

        /// <summary>
        /// The icon and tint for a status id. False, with no icon and white, when it has no entry.
        /// </summary>
        public bool TryGet(string id, out Sprite icon, out Color color)
        {
            if (_lookup == null)
                BuildLookup();

            bool found = _lookup.TryGetValue(id ?? string.Empty, out Entry entry);
            icon = entry.icon;
            color = found ? entry.color : Color.white;
            return found;
        }

        private void OnValidate() => _lookup = null; // invalidate cache when edited in Inspector
    }
}
