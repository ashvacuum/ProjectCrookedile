using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>
    /// Regional outreach tuning: what happens to Poll Rating and Funds each night. A district's own Machine
    /// Presence lives on its <c>DistrictData</c>.
    ///
    /// Loaded from Resources/OutreachConfig. When the asset is missing, <see cref="Current"/> returns an in-memory
    /// instance with these defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Campaign/Outreach Config", fileName = "OutreachConfig")]
    public class OutreachConfig : ScriptableObject
    {
        [Title("Nightly")]
        [Tooltip(
            "Bought Poll Rating each district loses every night. Earned Poll Rating never decays on its own."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _boughtPollRatingDecayPerNight = 2;

        [Tooltip(
            "Funds paid every night for staff, tarps and transport. Funds never go below 0, so a broke campaign pays what it has."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _dailyUpkeep;

        public int BoughtPollRatingDecayPerNight => _boughtPollRatingDecayPerNight;
        public int DailyUpkeep => _dailyUpkeep;

        private const string ResourcePath = "OutreachConfig";
        private static OutreachConfig _cached;
        private static OutreachConfig _defaults;

        /// <summary>The project's config asset, or a defaults-only instance when none exists.</summary>
        public static OutreachConfig Current
        {
            get
            {
                // Re-resolves on null rather than caching the miss — a domain reload clears this.
                if (_cached == null)
                    _cached = Resources.Load<OutreachConfig>(ResourcePath);
                if (_cached != null)
                    return _cached;
                if (_defaults == null)
                    _defaults = CreateInstance<OutreachConfig>();
                return _defaults;
            }
        }
    }
}
