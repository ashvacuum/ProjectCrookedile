using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Data.Unlocks;
using UnityEditor;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Checks-tab provider: one row per unlockable card, flagging cards that can never unlock once
    /// locks are on. A card with no condition, or a <see cref="GrantedByEvent"/> condition, only
    /// unlocks through an event's <see cref="UnlockContentOutcome"/>, so it needs one. A
    /// <see cref="CounterAtLeast"/> on a key outside <see cref="ProfileCounters.All"/> is read but
    /// never bumped.
    /// </summary>
    public class UnlocksAuditProvider : ContentChecks.IContentProvider
    {
        public string Category => "Unlocks";

        public IEnumerable<ContentChecks.Row> Rows()
        {
            var granters = GrantingEncounters();
            var knownCounters = new HashSet<string>(ProfileCounters.All());

            foreach (var card in ContentChecks.LoadAll<CardData>().Where(c => c.IsUnlockable).OrderBy(c => c.name))
            {
                var issues = new List<ContentChecks.AuditIssue>();
                granters.TryGetValue(card, out var grantedBy);
                var condition = card.UnlockCondition;

                bool grantOnly = condition == null || condition is GrantedByEvent;
                if (grantOnly && grantedBy == null)
                    issues.Add(
                        new ContentChecks.AuditIssue(
                            ContentChecks.Severity.Error,
                            condition == null
                                ? "No unlock condition and no event grants it: unreachable."
                                : "Granted By Event, but no event grants it: unreachable."
                        )
                    );
                if (condition is CounterAtLeast counter && !knownCounters.Contains(counter.Counter))
                    issues.Add(
                        new ContentChecks.AuditIssue(
                            ContentChecks.Severity.Warning,
                            $"Counter '{counter.Counter}' is not one the game bumps."
                        )
                    );

                string how = UnlockRules.HowToUnlock(card);
                string detail = grantedBy == null ? how : $"{how} (granted by {string.Join(", ", grantedBy)})";
                yield return new ContentChecks.Row(card.CardName, detail, card, issues);
            }
        }

        /// <summary>Card -> names of the encounters whose outcomes grant it.</summary>
        private static Dictionary<CardData, List<string>> GrantingEncounters()
        {
            var result = new Dictionary<CardData, List<string>>();
            foreach (var encounter in ContentChecks.LoadAll<EncounterData>())
            {
                var prop = new SerializedObject(encounter).GetIterator();
                while (prop.Next(true))
                {
                    if (
                        prop.propertyType != SerializedPropertyType.ManagedReference
                        || !(prop.managedReferenceValue is UnlockContentOutcome grant)
                        || grant.Card == null
                    )
                        continue;
                    if (!result.TryGetValue(grant.Card, out var list))
                        result[grant.Card] = list = new List<string>();
                    if (!list.Contains(encounter.name))
                        list.Add(encounter.name);
                }
            }
            return result;
        }
    }
}
