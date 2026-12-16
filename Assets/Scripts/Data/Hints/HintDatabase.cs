using System.Collections.Generic;
using Crookedile.Data.Database;
using UnityEngine;

namespace Crookedile.Data.Hints
{
    /// <summary>
    /// Every <see cref="HintData"/> in the project. Like the other databases it collects its items itself when a
    /// hint asset is imported (<c>DatabaseAutoRefresh</c>).
    ///
    /// Create via: Assets → Create → Crookedile → Database → Hint Database
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Database/Hint Database", fileName = "HintDatabase")]
    public class HintDatabase : GameDatabase<HintData>
    {
        public IReadOnlyList<HintData> Hints => _items;

        public const string ResourcePath = "Databases/HintDatabase";
        private static HintDatabase _cached;

        /// <summary>The shipped hints, loaded from Resources.</summary>
        public static HintDatabase Shared
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<HintDatabase>(ResourcePath);
                return _cached;
            }
        }

        protected override string GetItemID(HintData item) => item.Id;
    }
}
