using System.Collections.Generic;
using Crookedile.Gameplay.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The diamond pips beside End Turn: one per point of max energy (more while bonus energy
    /// is up), lit for each point still unspent.
    /// </summary>
    public class EnergyPipsUI : BattlePanel
    {
        [Tooltip("A pip authored in the row; cloned for each point of energy.")]
        [SerializeField]
        private Image _pipTemplate;

        [Tooltip("An unspent point.")]
        [SerializeField]
        private Color _litColor = new Color(0.88f, 0.66f, 0.20f, 1f);

        [Tooltip("A spent point.")]
        [SerializeField]
        private Color _spentColor = new Color(0.16f, 0.12f, 0.09f, 0.95f);

        private readonly List<Image> _pips = new List<Image>();

        private void OnEnable()
        {
            RefreshOnBattleChanges();
            RefreshOn<ActionPointsChangedEvent>();
        }

        protected override void Refresh()
        {
            var stats = Battle?.PlayerStats;
            if (stats == null || _pipTemplate == null)
                return;

            int current = stats.CurrentActionPoints;
            int count = Mathf.Max(stats.MaxActionPoints, current);
            if (_pips.Count == 0)
                _pips.Add(_pipTemplate);
            while (_pips.Count < count)
                _pips.Add(Instantiate(_pipTemplate, _pipTemplate.transform.parent));

            for (int i = 0; i < _pips.Count; i++)
            {
                _pips[i].gameObject.SetActive(i < count);
                _pips[i].color = i < current ? _litColor : _spentColor;
            }
        }
    }
}
