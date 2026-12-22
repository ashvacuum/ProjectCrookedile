using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Gameplay.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The Top Bar's "Carrying" row: one Chip per ally in the run (<see cref="RunState.Allies"/>),
    /// showing the ally's icon or, without one, its initials. Hovering a chip shows the ally's
    /// name and description. Hidden when the run carries no allies.
    /// </summary>
    public class CarriedAlliesPanel : BattlePanel
    {
        [Tooltip("Chip prefab (Icon image + Value text) instantiated once per ally.")]
        [SerializeField]
        private GameObject _chipPrefab;

        [Tooltip("Layout row the chips are added to, after its label.")]
        [SerializeField]
        private Transform _container;

        [Tooltip("Shown and hidden with the chips (the 'Carrying' label and the row).")]
        [SerializeField]
        private GameObject _root;

        private readonly List<GameObject> _chips = new List<GameObject>();

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Rebuild());
            On<AllyLostEvent>(_ => Rebuild());
        }

        private void Start() => Rebuild();

        private void Rebuild()
        {
            foreach (var chip in _chips)
                if (chip != null)
                    Destroy(chip);
            _chips.Clear();

            var allies = RunState.Current?.Allies;
            bool any = allies != null && allies.Count > 0;
            if (_root != null)
                _root.SetActive(any);
            if (!any || _chipPrefab == null || _container == null)
                return;

            foreach (var ally in allies)
                if (ally != null)
                    _chips.Add(Spawn(ally));
        }

        private GameObject Spawn(AllyData ally)
        {
            var chip = Instantiate(_chipPrefab, _container);
            chip.name = ally.AllyName;
            var icon = chip.transform.Find("Icon")?.GetComponent<Image>();
            var value = chip.transform.Find("Value")?.GetComponent<TMP_Text>();
            if (icon != null)
            {
                icon.sprite = ally.Icon;
                icon.gameObject.SetActive(ally.Icon != null);
            }
            if (value != null)
                value.text = ally.Icon != null ? string.Empty : Initials(ally.AllyName);
            if (ally.Icon == null)
                CentreLabel(chip);

            var trigger = chip.AddComponent<EventTrigger>();
            var rect = (RectTransform)chip.transform;
            AddTrigger(
                trigger,
                EventTriggerType.PointerEnter,
                () =>
                    BattleTooltipUI.Instance?.ShowBeside(
                        rect,
                        KeywordGlossary
                            .Definitions(ally.MarkedDescription)
                            .Prepend((ally.AllyName, ally.Description))
                            .ToList()
                    )
            );
            AddTrigger(trigger, EventTriggerType.PointerExit, () => BattleTooltipUI.Instance?.Hide());
            return chip;
        }

        private static void AddTrigger(EventTrigger trigger, EventTriggerType type, System.Action action)
        {
            var entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }

        /// <summary>
        /// A chip with no icon names its subject in the middle instead of the corner badge
        /// (ally or Policy initials).
        /// </summary>
        internal static void CentreLabel(GameObject chip)
        {
            var value = chip.transform.Find("Value")?.GetComponent<TMP_Text>();
            if (value == null)
                return;
            var rt = value.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            value.textStyle = TMP_Settings.defaultStyleSheet?.GetStyle("UI Number") ?? value.textStyle;
            value.alignment = TextAlignmentOptions.Center;
            value.enableAutoSizing = true;
            value.fontSizeMin = 8f;
            value.fontSizeMax = 13f;
        }

        /// <summary>"Publicist" → "PU", "Bible Study Group" → "BS".</summary>
        internal static string Initials(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "?";
            var words = name.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            return words.Length >= 2
                ? $"{char.ToUpperInvariant(words[0][0])}{char.ToUpperInvariant(words[1][0])}"
                : name.Substring(0, Mathf.Min(2, name.Length)).ToUpperInvariant();
        }
    }
}
