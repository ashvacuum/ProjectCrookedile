using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>
    /// Celebrity's class rules (docs/celebrity-glamour-iou.md): Glamour decay and the Overpromise
    /// shortfall curve. Card numbers live on the card assets.
    ///
    /// Loaded from Resources/CelebrityConfig. When the asset is missing, <see cref="Current"/>
    /// returns an in-memory instance with these defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Class Config/Celebrity", fileName = "CelebrityConfig")]
    public class CelebrityConfig : ScriptableObject
    {
        private const string ResourcePath = "CelebrityConfig";

        [Title("Glamour")]
        [Tooltip("Glamour lost after each tick (the poison-style decay).")]
        [MinValue(0)]
        [SerializeField]
        private int _glamourDecayPerTick = 1;

        [Tooltip(
            "Glamour lost, once per enemy turn, when any enemy push gets past Support. "
                + "Taken before the tick. 0 turns the rule off."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _glamourLostOnLeak = 1;

        [Title("Overpromise")]
        [Tooltip(
            "Opinion lost for missing N Glamour of a repayment: entry N-1. Past the end the curve "
                + "continues as Fibonacci (each step is the sum of the two before)."
        )]
        [SerializeField]
        private List<int> _shortfallCurve = new List<int> { 1, 2, 3, 5, 8 };

        public int GlamourDecayPerTick => _glamourDecayPerTick;
        public int GlamourLostOnLeak => _glamourLostOnLeak;

        /// <summary>Opinion lost for a shortfall of <paramref name="missed"/> Glamour.</summary>
        public int ShortfallCost(int missed)
        {
            if (missed <= 0 || _shortfallCurve == null || _shortfallCurve.Count == 0)
                return 0;
            if (missed <= _shortfallCurve.Count)
                return _shortfallCurve[missed - 1];
            int a = _shortfallCurve.Count > 1 ? _shortfallCurve[^2] : 0;
            int b = _shortfallCurve[^1];
            for (int i = _shortfallCurve.Count; i < missed; i++)
                (a, b) = (b, a + b);
            return b;
        }

        private static CelebrityConfig _cached;
        private static CelebrityConfig _defaults;

        /// <summary>The project's config asset, or a defaults-only instance when none exists.</summary>
        public static CelebrityConfig Current
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<CelebrityConfig>(ResourcePath);
                if (_cached != null)
                    return _cached;
                if (_defaults == null)
                    _defaults = CreateInstance<CelebrityConfig>();
                return _defaults;
            }
        }
    }
}
