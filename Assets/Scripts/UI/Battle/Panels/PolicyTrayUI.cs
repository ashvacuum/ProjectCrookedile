using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Policies in play, shown as permanent buffs in the player's status row: one Chip per Policy
    /// played this battle (a resolved Policy card stays active until the battle ends), ahead of the
    /// statuses in the order played, with the count for repeats and the card's text on hover.
    /// </summary>
    public class PolicyTrayUI : BattlePanel
    {
        [Tooltip("Chip prefab (Icon image + Value text) instantiated once per Policy.")]
        [SerializeField]
        private GameObject _chipPrefab;

        [Tooltip("The player's status row; Policy chips go first in it.")]
        [SerializeField]
        private Transform _container;

        private readonly Dictionary<string, (GameObject chip, CardData card, int count)> _inPlay =
            new Dictionary<string, (GameObject, CardData, int)>();

        /// <summary>Every Policy in play as a tooltip entry, in the order played.</summary>
        public IEnumerable<(string title, string description)> ReadOut()
        {
            foreach (var (_, card, count) in _inPlay.Values)
                yield return (count > 1 ? $"{card.LocalizedName} {count}" : card.LocalizedName, card.GetDescription());
        }

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Clear());
            On<CardPlayResolvedEvent>(OnResolved);
        }

        private void OnResolved(CardPlayResolvedEvent evt)
        {
            var card = evt.Card;
            if (
                card == null
                || !card.IsActivatedPassive
                || _chipPrefab == null
                || _container == null
            )
                return;

            if (!_inPlay.TryGetValue(card.CardName, out var entry))
            {
                entry = (Spawn(card), card, 0);
                entry.chip.transform.SetSiblingIndex(_inPlay.Count); // after earlier Policies, before statuses
            }
            entry.count++;
            _inPlay[card.CardName] = entry;
            if (entry.count == 1)
                UITween.PopIn(entry.chip.transform);
            else
                UITween.Punch(entry.chip.transform, 0.3f);
            // A repeat shows its count like a status stack; without card art the chip names the
            // Policy by its initials, then the count.
            var value = entry.chip.transform.Find("Value")?.GetComponent<TMP_Text>();
            if (value != null)
            {
                string count = entry.count > 1 ? entry.count.ToString() : string.Empty;
                value.text =
                    card.Artwork != null ? count
                    : string.IsNullOrEmpty(count) ? CarriedAlliesPanel.Initials(card.LocalizedName)
                    : $"{CarriedAlliesPanel.Initials(card.LocalizedName)} {count}";
            }
        }

        private GameObject Spawn(CardData card)
        {
            var chip = Instantiate(_chipPrefab, _container);
            chip.name = card.CardName;
            var icon = chip.transform.Find("Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = card.Artwork;
                icon.preserveAspect = true;
                icon.gameObject.SetActive(card.Artwork != null);
            }
            if (card.Artwork == null)
                CarriedAlliesPanel.CentreLabel(chip);

            var trigger = chip.AddComponent<EventTrigger>();
            var rect = (RectTransform)chip.transform;
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
                BattleTooltipUI.Instance?.ShowBeside(
                    rect,
                    new[] { (card.LocalizedName, card.GetDescription()) }
                )
            );
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => BattleTooltipUI.Instance?.Hide());
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);
            return chip;
        }

        private void Clear()
        {
            foreach (var entry in _inPlay.Values)
                if (entry.chip != null)
                    Destroy(entry.chip);
            _inPlay.Clear();
        }
    }
}
