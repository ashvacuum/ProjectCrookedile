using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.UI.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A router popup listing the run's allies (<see cref="RunState.Allies"/>): icon or initials, name and what the
    /// ally does. Starts hidden; <see cref="Open"/> fills and shows it. B on a gamepad closes it.
    /// </summary>
    public class AlliesView : UIView
    {
        [Tooltip("Ally Row prefab: Chip (Icon, Value), Name and Description children.")]
        [SerializeField]
        private GameObject _rowPrefab;

        [Tooltip("Layout the rows are added to (the Scroll List's Content).")]
        [SerializeField]
        private Transform _list;

        [Tooltip("Shown instead of rows when the run has no allies.")]
        [SerializeField]
        private GameObject _emptyLabel;

        [SerializeField]
        private Button _closeButton;

        private readonly List<GameObject> _rows = new List<GameObject>();

        private void Awake()
        {
            _closeButton.onClick.AddListener(CloseAsPopup);
            gameObject.SetActive(false);
        }

        /// <summary>Lists the run's allies and shows the popup.</summary>
        public void Open()
        {
            foreach (var row in _rows)
                Destroy(row);
            _rows.Clear();

            var allies = RunState.Current?.Allies;
            int count = 0;
            if (allies != null)
                foreach (var ally in allies)
                    if (ally != null)
                    {
                        _rows.Add(Spawn(ally));
                        count++;
                    }
            _emptyLabel.SetActive(count == 0);
            PushAsPopup();
        }

        public override void OnPushed() => EventSystem.current?.SetSelectedGameObject(_closeButton.gameObject);

        public override void OnPopped() => EventSystem.current?.SetSelectedGameObject(null);

        private void Update()
        {
            if (IsOnStack && Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                CloseAsPopup();
        }

        private GameObject Spawn(AllyData ally)
        {
            var row = Instantiate(_rowPrefab, _list);
            row.name = ally.AllyName;
            var icon = row.transform.Find("Chip/Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                icon.sprite = ally.Icon;
                icon.gameObject.SetActive(ally.Icon != null);
            }
            var initials = row.transform.Find("Chip/Value")?.GetComponent<TMP_Text>();
            if (initials != null)
                initials.text = ally.Icon != null ? string.Empty : CarriedAlliesPanel.Initials(ally.AllyName);
            if (ally.Icon == null)
                CarriedAlliesPanel.CentreLabel(row.transform.Find("Chip").gameObject);
            row.transform.Find("Text/Name").GetComponent<TMP_Text>().text = ally.AllyName;
            row.transform.Find("Text/Description").GetComponent<TMP_Text>().text = ally.Description;
            return row;
        }
    }
}
