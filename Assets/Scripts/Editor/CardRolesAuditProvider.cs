using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;

namespace Crookedile.EditorTools
{
    /// <summary>
    /// Checks-tab provider for the card-type rule (core-design.md §8): a card that pushes the meter
    /// is Pressure, and Rhetoric never pushes. One row per Pressure or Rhetoric card that breaks it.
    /// </summary>
    public class CardRolesAuditProvider : ContentChecks.IContentProvider
    {
        // ponytail: a hand-kept list of meter-pushing effect types, nested effects found by reflection.
        // Move to a virtual on BattleEffect if this list drifts.
        private static readonly HashSet<string> PushEffects = new HashSet<string>
        {
            "ApplyOpinionEffect",
            "ApplyRandomOpinionEffect",
            "ApplyOpinionBasedOnHostility",
            "RaiseOpinionEffect",
            "RaiseOpinionEqualToSupportEffect",
            "ConsumeStatusAndRaiseOpinion",
            "ConsumeGlamourForOpinionEffect",
            "CharmOffensiveEffect",
            "FanaticsPushEffect",
        };

        public string Category => "Card roles";

        public IEnumerable<ContentChecks.Row> Rows()
        {
            foreach (var card in ContentChecks.LoadAll<CardData>().OrderBy(c => c.name))
            {
                bool pushes = PushesMeter(card);
                string problem =
                    card.CardType == CardType.Pressure && !pushes ? "Pressure, but never pushes the meter: Rhetoric?"
                    : card.CardType == CardType.Rhetoric && pushes ? "Rhetoric, but pushes the meter: Pressure?"
                    : null;
                if (problem == null)
                    continue;
                yield return new ContentChecks.Row(
                    card.CardName,
                    card.CardType.ToString(),
                    card,
                    new List<ContentChecks.AuditIssue>
                    {
                        new ContentChecks.AuditIssue(ContentChecks.Severity.Warning, problem),
                    }
                );
            }
        }

        /// <summary>True when any effect on the card, nested ones included (wrappers, granted passives), pushes.</summary>
        public static bool PushesMeter(CardData card) =>
            card.Effects != null && card.Effects.Any(e => Walk(e, new HashSet<object>()));

        private static bool Walk(object node, HashSet<object> seen)
        {
            if (node == null || node is UnityEngine.Object || node is string || node.GetType().IsPrimitive)
                return false;
            if (!seen.Add(node))
                return false;
            if (node is BattleEffect effect && Pushes(effect))
                return true;
            if (node is System.Collections.IEnumerable list)
                return list.Cast<object>().Any(n => Walk(n, seen));
            if (!node.GetType().IsClass)
                return false;
            for (var t = node.GetType(); t != null && t != typeof(object); t = t.BaseType)
                foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!f.FieldType.IsPrimitive && !f.FieldType.IsEnum && Walk(f.GetValue(node), seen))
                        return true;
            return false;
        }

        private static bool Pushes(BattleEffect effect) =>
            PushEffects.Contains(effect.GetType().Name)
            // Signed: a fixed negative amount is a self-cost, anything else wins the crowd.
            || effect is ChangeOpinionEffect
                && ((int)FieldOf(effect, "_amount") > 0 || (int)FieldOf(effect, "_amountSource") != 0);

        private static object FieldOf(object target, string name) =>
            target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);
    }
}
