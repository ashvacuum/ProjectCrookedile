using System.Collections.Generic;
using Crookedile.Gameplay.Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The diamond pips beside End Turn: one per point of max energy (more while bonus energy
    /// is up), lit for each point still unspent, plus an optional "current/max" readout.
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

        [Tooltip("Seconds a pip takes to fade between lit and spent.")]
        [SerializeField]
        private float _pipFadeDuration = 0.2f;

        [Tooltip("Optional: reads \"current/max\" energy beside the bolt.")]
        [SerializeField]
        private TMP_Text _readout;

        private readonly List<Image> _pips = new List<Image>();

        // Energy on screen; -1 until the first refresh, which snaps.
        private int _shownCurrent = -1;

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
            if (_readout != null)
            {
                _readout.SetText("{0}/{1}", current, stats.MaxActionPoints);
                if (_shownCurrent >= 0 && current != _shownCurrent)
                    UITween.Punch(_readout, 0.2f, 0.25f);
            }
            int count = Mathf.Max(stats.MaxActionPoints, current);
            if (_pips.Count == 0)
                _pips.Add(_pipTemplate);
            while (_pips.Count < count)
                _pips.Add(Instantiate(_pipTemplate, _pipTemplate.transform.parent));

            bool first = _shownCurrent < 0;
            for (int i = 0; i < _pips.Count; i++)
            {
                var pip = _pips[i];
                pip.gameObject.SetActive(i < count);
                bool lit = i < current;
                bool wasLit = !first && i < _shownCurrent;
                var color = lit ? _litColor : _spentColor;
                DOTween.Kill(pip);
                if (first || lit == wasLit)
                    pip.color = color;
                else
                {
                    DOTween
                        .To(() => pip.color, c => pip.color = c, color, _pipFadeDuration)
                        .SetTarget(pip)
                        .SetLink(pip.gameObject);
                    UITween.Punch(pip, lit ? 0.35f : -0.25f, 0.25f);
                }
            }
            _shownCurrent = current;
        }
    }
}
