using Crookedile.Gameplay.Battle;
using System.Text.RegularExpressions;

namespace Crookedile.Data
{
    /// <summary>
    /// Player-facing wording for the enums that card descriptions are built from, so card text never shows an
    /// internal name. A value with no phrase here falls back to its name split into lowercase words.
    /// </summary>
    public static class EffectText
    {
        /// <summary>What one unit of the value is, for "per X" and "costs 1 less per X".</summary>
        public static string PerUnit(EffectContextValue v) =>
            v switch
            {
                EffectContextValue.LastDamageDealt => "Opinion dealt",
                EffectContextValue.LastSupportGained => "Support gained",
                EffectContextValue.LastSupportLost => "Support lost",
                EffectContextValue.CurrentSupport => "Support you have",
                EffectContextValue.CurrentHostility => "Hostility on the target",
                EffectContextValue.HostileEnemyCount => "Hostile enemy",
                EffectContextValue.ReceptiveEnemyCount => "Receptive enemy",
                EffectContextValue.ConversionsThisTurn => "conversion this turn",
                EffectContextValue.ScandalsInHand => "Scandal in your hand",
                EffectContextValue.ScandalsDrawnThisTurn => "Scandal drawn this turn",
                EffectContextValue.LastHostilityGained => "Hostility gained",
                EffectContextValue.LastHostilityLost => "Hostility lost",
                EffectContextValue.CardsPlayedThisTurn => "card played this turn",
                EffectContextValue.PressurePlayedThisTurn => "Pressure played this turn",
                EffectContextValue.RhetoricPlayedThisTurn => "Rhetoric played this turn",
                EffectContextValue.PolicyPlayedThisTurn => "Policy played this turn",
                EffectContextValue.HostilityGainedThisTurn => "Hostility enemies gained this turn",
                EffectContextValue.HostilityLostThisTurn => "Hostility enemies lost this turn",
                EffectContextValue.CurrentGlamour => "Glamour you have",
                EffectContextValue.CurrentDebt => "Debt you owe",
                EffectContextValue.DebtGainedThisTurn => "Debt gained this turn",
                EffectContextValue.CardsExhaustedThisBattle => "exhausted card",
                EffectContextValue.CardsPulledThisTurn => "card pulled this turn",
                EffectContextValue.CardsDiscardedThisTurn => "card discarded this turn",
                EffectContextValue.CardsBurnedByThisCard => "card burned",
                EffectContextValue.TurnedReceptiveByThisCard => "enemy this turns Receptive",
                EffectContextValue.LastDamageTaken => "Opinion that got through",
                EffectContextValue.EnergyPaidForCard => "Energy paid",
                EffectContextValue.LastBurnedPrintedCost => "Energy the burned card cost",
                EffectContextValue.OpinionLostThisBattle => "Opinion lost this battle",
                EffectContextValue.OpinionLostLastEnemyTurn => "Opinion lost last enemy turn",
                EffectContextValue.TurnedHostileByThisCard => "enemy this turns Hostile",
                EffectContextValue.ThisCardAllowance => "Allowance left on this card",
                EffectContextValue.AllowanceInHand => "Allowance left in your hand",
                EffectContextValue.SpentAllowanceCardsInHand => "spent Allowance card in your hand",
                EffectContextValue.GlamourOwed => "Glamour owed",
                EffectContextValue.GlamourOverpromisedThisTurn => "Glamour Overpromised this turn",
                EffectContextValue.OpinionLostPer5 => "5 Opinion lost this battle",
                EffectContextValue.LinesPlayedThisTurn => "line played this turn",
                EffectContextValue.LinesPlayedThisBattle => "line played this battle",
                EffectContextValue.LineBonus => "Quotable",
                EffectContextValue.TargetGuilt => "Guilt on the target",
                EffectContextValue.TurnedReceptiveThisBattle => "enemy turned Receptive this battle",
                EffectContextValue.FanaticCount => "Fanatic",
                EffectContextValue.GlamourSpentThisTurn => "Glamour spent this turn",
                EffectContextValue.GlamourSpentThisTurnPer2 => "2 Glamour spent this turn",
                _ => Words(v),
            };

        /// <summary>The value as an amount: "Shift Opinion by your Glamour", "Support equal to your Glamour".</summary>
        public static string Amount(EffectContextValue v) =>
            v switch
            {
                EffectContextValue.LastDamageDealt => "the Opinion dealt",
                EffectContextValue.LastSupportGained => "the Support gained",
                EffectContextValue.LastSupportLost => "the Support lost",
                EffectContextValue.CurrentSupport => "your Support",
                EffectContextValue.CurrentHostility => "the target's Hostility",
                EffectContextValue.LastHostilityGained => "the Hostility gained",
                EffectContextValue.LastHostilityLost => "the Hostility lost",
                EffectContextValue.CurrentGlamour => "your Glamour",
                EffectContextValue.CurrentDebt => "your Debt",
                EffectContextValue.LastDamageTaken => "the Opinion that got through",
                EffectContextValue.EnergyPaidForCard => "the Energy paid",
                EffectContextValue.LastBurnedPrintedCost => "the burned card's cost",
                EffectContextValue.OpinionLostThisBattle => "the Opinion you've lost this battle",
                EffectContextValue.OpinionLostLastEnemyTurn => "the Opinion you lost last enemy turn",
                EffectContextValue.ThisCardAllowance => "this card's Allowance",
                EffectContextValue.GlamourOwed => "the Glamour you owe",
                EffectContextValue.GlamourOverpromisedThisTurn => "the Glamour you Overpromised this turn",
                EffectContextValue.GlamourSpentThisTurn => "the Glamour you spent this turn",
                EffectContextValue.GlamourSpentThisTurnPer2 => "half the Glamour you spent this turn",
                EffectContextValue.TargetGuilt => "the target's Guilt",
                EffectContextValue.HostileEnemyCount => "the number of Hostile enemies",
                EffectContextValue.ReceptiveEnemyCount => "the number of Receptive enemies",
                EffectContextValue.ConversionsThisTurn => "your conversions this turn",
                EffectContextValue.ScandalsInHand => "the Scandals in your hand",
                EffectContextValue.ScandalsDrawnThisTurn => "the Scandals drawn this turn",
                EffectContextValue.CardsPlayedThisTurn => "the cards played this turn",
                EffectContextValue.PressurePlayedThisTurn => "the Pressure cards played this turn",
                EffectContextValue.RhetoricPlayedThisTurn => "the Rhetoric cards played this turn",
                EffectContextValue.PolicyPlayedThisTurn => "the Policy cards played this turn",
                EffectContextValue.HostilityGainedThisTurn => "the Hostility enemies gained this turn",
                EffectContextValue.HostilityLostThisTurn => "the Hostility enemies lost this turn",
                EffectContextValue.DebtGainedThisTurn => "the Debt gained this turn",
                EffectContextValue.CardsExhaustedThisBattle => "your exhausted cards",
                EffectContextValue.CardsPulledThisTurn => "the cards pulled this turn",
                EffectContextValue.CardsDiscardedThisTurn => "the cards discarded this turn",
                EffectContextValue.CardsBurnedByThisCard => "the cards this burned",
                EffectContextValue.TurnedReceptiveByThisCard => "the enemies this turns Receptive",
                EffectContextValue.TurnedHostileByThisCard => "the enemies this turns Hostile",
                EffectContextValue.AllowanceInHand => "the Allowance left in your hand",
                EffectContextValue.SpentAllowanceCardsInHand => "the spent Allowance cards in your hand",
                EffectContextValue.OpinionLostPer5 => "a fifth of the Opinion you've lost this battle",
                EffectContextValue.LinesPlayedThisTurn => "the lines played this turn",
                EffectContextValue.LinesPlayedThisBattle => "the lines played this battle",
                EffectContextValue.LineBonus => "your Quotable",
                EffectContextValue.TurnedReceptiveThisBattle => "the times an enemy turned Receptive this battle",
                EffectContextValue.FanaticCount => "your Fanatics",
                _ => "the " + Words(v),
            };

        /// <summary>A test of the value: "you are Behind", "you have 5+ Glamour", "the target is Hostile".</summary>
        public static string Condition(EffectContextValue v, ComparisonType c, int threshold)
        {
            // Flags read 1 while true: a "1+" or "= 1" test is the flag; "0 or less" or "= 0" is its negation.
            bool? flag =
                (c == ComparisonType.AtLeast && threshold == 1) || (c == ComparisonType.Equals && threshold == 1)
                    ? true
                : (c == ComparisonType.AtMost && threshold == 0) || (c == ComparisonType.Equals && threshold == 0)
                    ? false
                : null;
            string named = (v, flag) switch
            {
                (EffectContextValue.PlayerBehind, true) => "you are Behind",
                (EffectContextValue.PlayerBehind, false) => "you are not Behind",
                (EffectContextValue.TargetIsHostile, true) => "the target is Hostile",
                (EffectContextValue.TargetIsHostile, false) => "the target is not Hostile",
                (EffectContextValue.TargetIsReceptive, true) => "the target is Receptive",
                (EffectContextValue.TargetIsReceptive, false) => "the target is not Receptive",
                (EffectContextValue.TargetTurnedReceptiveThisTurn, true) => "the target turned Receptive this turn",
                (EffectContextValue.RoomFullyReceptive, true) => "every enemy is Receptive",
                (EffectContextValue.ThisCardAllowanceFull, true) => "this card's Allowance is full",
                (EffectContextValue.CardsPulledThisTurn, true) => "you pulled a card this turn",
                (EffectContextValue.TurnedReceptiveByThisCard, true) => "this turns an enemy Receptive",
                (EffectContextValue.TurnedHostileByThisCard, true) => "this turns an enemy Hostile",
                (EffectContextValue.GlamourOwed, true) => "you owe Glamour",
                _ => null,
            };
            if (named != null)
                return named;
            string amount = Amount(v);
            return c switch
            {
                ComparisonType.AtLeast => $"{amount} is {threshold}+",
                ComparisonType.AtMost => $"{amount} is {threshold} or less",
                _ => $"{amount} is {threshold}",
            };
        }

        /// <summary>Who an effect reaches, for "Soothe 2 (all enemies)" and "Apply 1 Fanatic to that enemy".</summary>
        public static string Target(TargetType t) =>
            t switch
            {
                TargetType.Self => "yourself",
                TargetType.Opponent => "the target",
                TargetType.All => "everyone",
                TargetType.Random => "a random enemy",
                TargetType.AllOpponents => "all enemies",
                TargetType.AllAllies => "yourself",
                TargetType.Adjacent => "the target and its neighbours",
                TargetType.AllHostile => "all Hostile enemies",
                TargetType.AllReceptive => "all Receptive enemies",
                TargetType.RandomReceptive => "a random Receptive enemy",
                TargetType.AdjacentAllies => "its neighbours",
                TargetType.TriggeringEnemy => "that enemy",
                TargetType.RandomHostile => "a random Hostile enemy",
                TargetType.Neighbours => "the target's neighbours",
                _ => Words(t.ToString()),
            };

        private static string Words(EffectContextValue v) => Words(v.ToString());

        private static string Words(string name) => Regex.Replace(name, "(?<!^)([A-Z])", " $1").ToLowerInvariant();
    }
}
