using System.Collections.Generic;
using Crookedile.Data.Battle;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Renders all active status effects for one combatant as a row of icons.
    /// Works on both the player slot and enemy slots — assign the same
    /// <see cref="StatusEffectIconMapSO"/> asset to both.
    ///
    /// Call <see cref="Refresh"/> every time the combatant's effects may have changed
    /// (typically inside <c>EnemySlotUI.Refresh()</c> and <c>PlayerSlotUI.Refresh()</c>).
    ///
    /// Shows at most <see cref="_maxShown"/> chips, in the order the statuses were applied, and a
    /// "+N" overflow chip for the rest; hovering the row shows them all.
    ///
    /// Setup:
    ///   1. Add this component to a child GameObject with a HorizontalLayoutGroup.
    ///   2. Assign <see cref="_iconMap"/>, <see cref="_iconPrefab"/>, and <see cref="_container"/>.
    /// </summary>
    [Debuggable("Status")]
    public class StatusEffectPanelUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Tooltip("ScriptableObject mapping status id → icon sprite and tint color.")]
        [SerializeField]
        private StatusEffectIconMapSO _iconMap;

        [Tooltip("Prefab with StatusEffectIconUI component (Image + optional TMP stack count).")]
        [SerializeField]
        private GameObject _iconPrefab;

        [Tooltip("Parent transform (HorizontalLayoutGroup) that holds the icon instances.")]
        [SerializeField]
        private Transform _container;

        [Tooltip("Chips shown before the rest fold into the overflow chip. 0 shows every status.")]
        [Min(0)]
        [SerializeField]
        private int _maxShown = 2;

        [Tooltip("Optional '+N' chip shown when statuses are folded away; kept last in the row.")]
        [SerializeField]
        private GameObject _overflowChip;

        [Tooltip("The overflow chip's number text.")]
        [SerializeField]
        private TMP_Text _overflowText;

        // Status ids in the order the manager lists them, for the shown/folded split.
        private readonly List<string> _order = new List<string>();

        // Hovering the row, or reading its figure on a gamepad, unfolds every chip.
        private bool _expanded;

        private readonly Dictionary<string, StatusEffectIconUI> _active =
            new Dictionary<string, StatusEffectIconUI>();

        // Status ids we've already warned about — one log per id, not one per refresh.
        private static readonly HashSet<string> _warnedIds = new HashSet<string>();

        /// <summary>
        /// Synchronises the displayed icons with the current state of <paramref name="effects"/>.
        /// — Adds icons for newly applied effects.
        /// — Refreshes stack counts on existing icons.
        /// — Destroys icons whose effect has expired (stacks == 0).
        /// No-op when <paramref name="effects"/> is null.
        /// </summary>
        public void Refresh(StatusEffectManager effects)
        {
            if (effects == null)
                return;
            if (_iconMap == null)
            {
                GameLogger.LogWarning<StatusEffectPanelUI>(
                    $"_iconMap is not assigned on {gameObject.name} — assign a StatusEffectIconMapSO in the Inspector.",
                    this
                );
                return;
            }

            // Track which ids are still active so we can remove expired ones afterwards.
            var seen = new HashSet<string>();
            _order.Clear();

            foreach (StatusEffect effect in effects.ActiveEffects)
            {
                int stacks = effect.Stacks;
                if (stacks <= 0)
                    continue;

                seen.Add(effect.Id);
                _order.Add(effect.Id);

                if (_active.TryGetValue(effect.Id, out StatusEffectIconUI existing))
                {
                    existing.Refresh(stacks);
                }
                else
                {
                    // New effect — create icon if we have a prefab and a map entry.
                    if (_iconPrefab == null || _container == null)
                        continue;
                    if (!_iconMap.TryGet(effect.Id, out var icon, out var color))
                    {
                        // Missing wiring must be LOUD: an active status with no map entry
                        // would otherwise be silently invisible to the player.
                        if (_warnedIds.Add(effect.Id))
                            GameLogger.LogWarning<StatusEffectPanelUI>(
                                $"Active status '{effect.Id}' has no entry in "
                                    + $"'{_iconMap.name}' — its icon will not be shown. "
                                    + "Use Crookedile → Database → Statuses → Seed missing icon-map entries, then assign a sprite.",
                                _iconMap
                            );
                        continue;
                    }
                    if (icon == null && _warnedIds.Add(effect.Id + ":icon"))
                        GameLogger.LogWarning<StatusEffectPanelUI>(
                            $"Icon-map entry '{effect.Id}' has no sprite assigned "
                                + $"in '{_iconMap.name}' — it will show no picture.",
                            _iconMap
                        );

                    var go = Instantiate(_iconPrefab, _container);
                    var ui = go.GetComponent<StatusEffectIconUI>();
                    if (ui == null)
                        continue;

                    ui.Setup(effect.Behavior, icon, color, stacks);
                    _active[effect.Id] = ui;
                }
            }

            // Remove icons for effects that are no longer active.
            var toRemove = new List<string>();
            foreach (var kvp in _active)
                if (!seen.Contains(kvp.Key))
                    toRemove.Add(kvp.Key);

            foreach (var id in toRemove)
            {
                if (_active[id] != null)
                    Destroy(_active[id].gameObject);
                _active.Remove(id);
            }

            ApplyLimit();
        }

        public void OnPointerEnter(PointerEventData eventData) => SetExpanded(true);

        public void OnPointerExit(PointerEventData eventData) => SetExpanded(false);

        /// <summary>Unfolds every chip, or folds back to the first <see cref="_maxShown"/>.</summary>
        public void SetExpanded(bool expanded)
        {
            _expanded = expanded;
            ApplyLimit();
        }

        /// <summary>Shows the first <see cref="_maxShown"/> chips (all while hovered) and counts the rest.</summary>
        private void ApplyLimit()
        {
            int shown = 0;
            int folded = 0;
            foreach (var id in _order)
            {
                if (!_active.TryGetValue(id, out var ui) || ui == null)
                    continue;
                bool show = _expanded || _maxShown <= 0 || shown < _maxShown;
                ui.gameObject.SetActive(show);
                if (show)
                    shown++;
                else
                    folded++;
            }

            if (_overflowChip == null)
                return;
            _overflowChip.SetActive(folded > 0);
            _overflowChip.transform.SetAsLastSibling();
            if (_overflowText != null)
                _overflowText.text = $"+{folded}";
        }

        /// <summary>Clears all displayed icons immediately (e.g. on battle end).</summary>
        public void Clear()
        {
            foreach (var kvp in _active)
                if (kvp.Value != null)
                    Destroy(kvp.Value.gameObject);
            _active.Clear();
            _order.Clear();
            if (_overflowChip != null)
                _overflowChip.SetActive(false);
        }
    }
}
