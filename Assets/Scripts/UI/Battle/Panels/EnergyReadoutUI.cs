using Crookedile.Gameplay.Battle;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The "current/max" energy number beside the lightning bolt, punched whenever it changes.
    /// </summary>
    public class EnergyReadoutUI : BattlePanel
    {
        [Tooltip("Reads \"current/max\" energy beside the bolt.")]
        [SerializeField]
        private TMP_Text _readout;

        // Energy on screen; -1 until the first refresh, which doesn't punch.
        private int _shownCurrent = -1;

        private void OnEnable()
        {
            RefreshOnBattleChanges();
            RefreshOn<ActionPointsChangedEvent>();
        }

        protected override void Refresh()
        {
            var stats = Battle?.PlayerStats;
            if (stats == null || _readout == null)
                return;

            int current = stats.CurrentActionPoints;
            _readout.SetText("{0}/{1}", current, stats.MaxActionPoints);
            if (_shownCurrent >= 0 && current != _shownCurrent)
                UITween.Punch(_readout, 0.2f, 0.25f);
            _shownCurrent = current;
        }
    }
}
