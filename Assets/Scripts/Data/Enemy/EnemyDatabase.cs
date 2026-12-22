using Crookedile.Data.Database;
using UnityEngine;

namespace Crookedile.Data.Enemy
{
    /// <summary>
    /// ScriptableObject database containing all enemy data for the game.
    /// Mirrors <see cref="Crookedile.Data.Cards.CardDatabase"/>: auto-populates from every
    /// EnemyData asset via "Refresh Database" in the inspector, keyed by <see cref="EnemyData.ID"/>.
    ///
    /// Create via: Right-click → Crookedile / Database / Enemy Database
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyDatabase", menuName = "Crookedile/Database/Enemy Database")]
    public class EnemyDatabase : GameDatabase<EnemyData>
    {
        protected override string GetItemID(EnemyData item) => item.ID;
    }
}
