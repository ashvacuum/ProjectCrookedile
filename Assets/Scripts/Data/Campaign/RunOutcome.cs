using System;
using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Data.Localization;
using Crookedile.Utilities;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>
    /// Abstract base for everything an event choice can do to the run. Mirrors the
    /// <c>BattleEffect</c> pattern one layer up: each concrete owns only the fields it needs,
    /// stored via <c>[SerializeReference]</c> on <see cref="EventOption"/> so Odin renders a
    /// type-picker dropdown for heterogeneous lists.
    ///
    /// To add a new outcome: create a <c>[Serializable]</c> class inheriting from this and
    /// implement <see cref="Apply"/> and <see cref="GetDescription"/>. No other file changes.
    /// </summary>
    [Serializable]
    // Live description above each outcome's fields, so designers see what a choice does
    // without reading code. Same affordance as BattleEffect's InfoBox.
    [InfoBox(
        "@$value == null ? \"(no outcome chosen)\" : $value.EditorSafeDescription()",
        InfoMessageType.None
    )]
    public abstract class RunOutcome
    {
        /// <summary>Mutates <paramref name="state"/>. Called once when its option is chosen.</summary>
        public abstract void Apply(RunState state);

        /// <summary>Funds this takes, which the player must hold to choose the option. 0 for none.</summary>
        public virtual int PriceIn(RunState state) => 0;

        /// <summary>What the player is told under the option before choosing it. Null for every hidden payoff.</summary>
        public virtual string GetTerms(RunState state) => null;

        /// <summary>Whether this outcome has a meaningful target in the current run.</summary>
        public virtual bool CanApply(RunState state) => state != null;

        /// <summary>Designer-facing summary, shown in the inspector and logs. May name flags and assets.</summary>
        public abstract string GetDescription();

        /// <summary>
        /// The line the player reads once the outcome has been applied. Empty when it should stay
        /// unsaid. Never shown before the choice is made.
        /// </summary>
        public virtual string GetPlayerText() => GetDescription();

        /// <summary>The player lines of <paramref name="outcomes"/> joined, repeats dropped; empty for none.</summary>
        public static string DescribeForPlayer(IEnumerable<RunOutcome> outcomes)
        {
            var parts = new List<string>();
            foreach (var outcome in outcomes)
            {
                string text = outcome?.GetPlayerText();
                if (!string.IsNullOrEmpty(text) && !parts.Contains(text))
                    parts.Add(text);
            }
            return string.Join("\n", parts);
        }

        /// <summary>
        /// Guarded wrapper for the inspector InfoBox — one outcome with a latent null-deref in its
        /// description must not break the whole event asset's inspector. Referenced by reflection
        /// from <c>[InfoBox]</c>, so it must stay public.
        /// </summary>
        public string EditorSafeDescription()
        {
            try
            {
                return GetDescription();
            }
            catch (Exception e)
            {
                return $"(description error: {e.GetType().Name})";
            }
        }
    }

    // ponytail: the outcomes share this file while they're all a dozen lines each. Split to
    // one-per-file like Gameplay/Battle/Effects/ once they need folders.

    /// <summary>Adds to (or subtracts from) the run's Funds.</summary>
    [Serializable]
    public class AdjustFundsOutcome : RunOutcome
    {
        [Tooltip("Signed. Negative charges the player; the total clamps at zero, never negative.")]
        [SerializeField]
        private int _amount = 10_000;

        public AdjustFundsOutcome() { }

        public AdjustFundsOutcome(int amount) => _amount = amount;

        public override void Apply(RunState state) => state.AdjustFunds(_amount);

        public override string GetDescription() =>
            _amount >= 0
                ? Loc.Get("outcome.gain_funds", ("amount", NumberText.Short(_amount)))
                : Loc.Get("outcome.lose_funds", ("amount", NumberText.Short(-_amount)));
    }

    /// <summary>Adds to (or subtracts from) the run's Credibility.</summary>
    [Serializable]
    public class AdjustCredibilityOutcome : RunOutcome
    {
        [Tooltip("Signed. Negative costs credibility; the total clamps at zero, never negative.")]
        [SerializeField]
        private int _amount = 5;

        public override void Apply(RunState state) => state.AdjustCredibility(_amount);

        public override string GetDescription() =>
            _amount >= 0
                ? Loc.Get("outcome.gain_credibility", ("amount", _amount))
                : Loc.Get("outcome.lose_credibility", ("amount", -_amount));
    }

    /// <summary>
    /// Raises or lowers the run's max Credibility. A raise also heals by the same amount; a cut
    /// clamps current Credibility to the new max. Max never drops below 1, so a cut alone
    /// never ends a run.
    /// </summary>
    [Serializable]
    public class AdjustMaxCredibilityOutcome : RunOutcome
    {
        [Tooltip(
            "Signed change to max Credibility. Positive also heals that much; negative lowers the cap and clamps current Credibility to it."
        )]
        [SerializeField]
        private int _amount = 10;

        public override void Apply(RunState state) => state.AdjustMaxCredibility(_amount);

        public override string GetDescription() =>
            _amount >= 0 ? $"+{_amount} max Credibility" : $"{_amount} max Credibility";
    }

    /// <summary>
    /// Heals a percentage of the run's max Credibility. An ally with
    /// <see cref="StrongerCredibilityHealPassive"/> raises the percentage to its own when that is
    /// higher; with several such allies, the largest wins.
    /// </summary>
    [Serializable]
    public class HealPercentOfMaxCredibilityOutcome : RunOutcome
    {
        [Tooltip(
            "Percent of max Credibility healed, rounded up. An ally with Stronger Credibility Heal raises it to the ally's percent when that is higher."
        )]
        [Range(0f, 100f)]
        [SerializeField]
        private float _percent = 10f;

        /// <summary>The amount this heal would restore right now, after ally passives.</summary>
        public int HealAmount(RunState state)
        {
            float percent = Mathf.Max(_percent, StrongerCredibilityHealPassive.BestPercent(state.Allies));
            // Double and /100 keep whole percents exact: 30% of 90 is 27, not a float 27.000002 rounded up to 28.
            return (int)Math.Ceiling(Math.Max(0.0, state.MaxCredibility * (double)percent / 100.0));
        }

        public override void Apply(RunState state) => state.AdjustCredibility(HealAmount(state));

        public override string GetDescription() => $"Heal {_percent:0.##}% of max Credibility";
    }

    /// <summary>
    /// Adjusts Credibility by a percentage of the origin's <em>starting</em> Credibility, so
    /// "restore a quarter of your standing" means the same thing to every archetype without
    /// authoring a per-origin number.
    ///
    /// The baseline is the origin's start rather than current Credibility on purpose: a percent
    /// of current does nothing at zero and snowballs when high, which is growth, not healing.
    /// </summary>
    [Serializable]
    public class AdjustCredibilityPercentOutcome : RunOutcome
    {
        [Tooltip(
            "Signed percent of the origin's STARTING Credibility. 25 restores a quarter of the "
                + "baseline; -25 costs that much. Rounds away from zero, so a non-zero percent "
                + "always moves at least 1."
        )]
        [SerializeField]
        private float _percent = 25f;

        /// <summary>
        /// The origin's starting Credibility — the baseline percentages are taken from. Read
        /// live from <see cref="OriginDatabase"/> rather than cached on the run, so retuning
        /// an origin retunes every percent outcome with it.
        /// </summary>
        private static int Baseline(RunState state) =>
            OriginDatabase.Shared?.GetCampaignStart(state.Origin).credibility ?? 0;

        public override void Apply(RunState state)
        {
            int baseline = Baseline(state);
            if (baseline <= 0 || Mathf.Approximately(_percent, 0f))
                return;

            // Ceil the magnitude: a 10% heal off a baseline of 5 should be 1, not rounded to 0.
            int delta = Mathf.CeilToInt(Mathf.Abs(baseline * _percent * 0.01f));
            state.AdjustCredibility(_percent >= 0f ? delta : -delta);
        }

        public override string GetDescription() =>
            _percent >= 0f
                ? $"Gain {_percent:0.##}% of starting Credibility"
                : $"Lose {-_percent:0.##}% of starting Credibility";
    }

    /// <summary>
    /// Adds a specific card to the deck. The workhorse for consequences that stick: this is how
    /// an event hands you a curse, or a boon you'll draw for the rest of the run.
    /// </summary>
    [Serializable]
    public class GainCardOutcome : RunOutcome
    {
        [SerializeField]
        private CardData _card;

        [Tooltip("How many copies to add.")]
        [Min(1)]
        [SerializeField]
        private int _count = 1;

        public GainCardOutcome() { }

        public GainCardOutcome(CardData card, int count = 1)
        {
            _card = card;
            _count = count;
        }

        public CardData Card => _card;

        public override void Apply(RunState state)
        {
            for (int i = 0; i < _count; i++)
                state.AddCardToDeck(_card);
        }

        public override string GetDescription() =>
            _card == null ? "Gain card: (NONE SET)"
            : _card.CardType == CardType.Scandal ? $"Gain {(_count > 1 ? $"{_count} Scandals" : "a Scandal")}: {_card.CardName}"
            : _count > 1 ? $"Gain {_count}× {_card.CardName}"
            : $"Gain {_card.CardName}";
    }

    /// <summary>
    /// Adds a Scandal tied to one of the deck's best cards (<see cref="RunState.AddTiedScandal"/>): getting rid of either
    /// loses both.
    /// </summary>
    [Serializable]
    public class GainTiedScandalOutcome : RunOutcome
    {
        [Tooltip("The Scandal to add.")]
        [SerializeField]
        private CardData _scandal;

        public CardData Scandal => _scandal;

        public override void Apply(RunState state) => state.AddTiedScandal(_scandal);

        public override string GetDescription() =>
            _scandal == null
                ? "Gain a tied Scandal: (NONE SET)"
                : $"Gain a Scandal tied to one of your best cards: {_scandal.CardName}";
    }

    /// <summary>
    /// Unlocks a card for the profile, for every future run — a campaign event's lasting
    /// reward ("the Fixer remembers you"). Doesn't touch this run: unlocks apply from the next
    /// run. Pair with a card whose unlock condition is <c>GrantedByEvent</c> to make the event
    /// the only way in.
    /// </summary>
    [Serializable]
    public class UnlockContentOutcome : RunOutcome
    {
        [Tooltip("The card to unlock. It should be marked Is Unlockable.")]
        [SerializeField]
        private CardData _card;

        public CardData Card => _card;

        public override void Apply(RunState state)
        {
            if (_card != null)
                Save.SaveSystem.GrantUnlock(_card.ID);
        }

        public override string GetDescription() =>
            _card == null ? "Unlock: (NONE SET)" : $"Unlock {_card.CardName} for future runs";
    }

    /// <summary>
    /// Which slice of the card pool a random draw is allowed to reach into.
    /// (Ordinals are serialized on encounter assets — do not reorder.)
    /// </summary>
    public enum CardDrawScope
    {
        AnyCard = 0,
        PlayerOrigin = 1,
        Colorless = 2,
    }

    /// <summary>
    /// Adds random cards to the deck, drawn from <see cref="CardDatabase"/>. With nothing
    /// restricted it rolls on the database's own reward weights (Basic 70 / Enhanced 25 /
    /// Rare 5). Restrict by type to aim it — "the seminary hands you a Rhetoric" — by rarity to
    /// set how good the handout is, and by scope to keep it on-class.
    /// </summary>
    [Serializable]
    public class GainRandomCardOutcome : RunOutcome
    {
        [Tooltip(
            "Any Card — the whole pool.\n"
                + "Player Origin — only what this run's archetype can draft (its tag, "
                + "\"universal\", or untagged).\n"
                + "Colorless — only cards tagged \"universal\", so the handout fits any run."
        )]
        [EnumToggleButtons]
        [SerializeField]
        private CardDrawScope _scope = CardDrawScope.AnyCard;

        [Tooltip("Restrict the draw to one card type. Untick to draw from every type.")]
        [SerializeField]
        private bool _restrictType;

        [ShowIf(nameof(_restrictType))]
        [SerializeField]
        private CardType _type = CardType.Rhetoric;

        [Tooltip("Restrict the draw to one rarity. Untick to roll on the standard reward weights.")]
        [SerializeField]
        private bool _restrictRarity;

        [ShowIf(nameof(_restrictRarity))]
        [SerializeField]
        private CardRarity _rarity = CardRarity.Basic;

        [Tooltip("How many cards to add. Each is rolled separately, so duplicates are possible.")]
        [Min(1)]
        [SerializeField]
        private int _count = 1;

        public override void Apply(RunState state)
        {
            var db = CardDatabase.Shared;
            if (db == null)
            {
                Debug.LogWarning($"[RunOutcome] No CardDatabase at Resources/{CardDatabase.ResourcePath}.");
                return;
            }

            CardType? type = _restrictType ? _type : (CardType?)null;
            CardRarity? rarity = _restrictRarity ? _rarity : (CardRarity?)null;

            for (int i = 0; i < _count; i++)
            {
                // Every branch draws from the run's stream, so a replayed seed offers the same
                // cards. ponytail: only the wide-open draw honours the reward weights — the rest
                // are uniform over what survives the filter. If a filtered draw ever needs its
                // own curve, weight inside the filtered pool rather than adding a knob here.
                CardData card = _scope switch
                {
                    CardDrawScope.PlayerOrigin => db.GetRandomForOrigin(
                        state.Origin,
                        type,
                        rarity,
                        state.Rng
                    ),
                    CardDrawScope.Colorless => db.GetRandomColorless(type, rarity, state.Rng),
                    _ when type == null && rarity == null => db.GetRandomByRarityWeight(state.Rng),
                    _ => db.GetRandomByTypeAndRarity(type, rarity, state.Rng),
                };

                if (card == null)
                {
                    // Not silent: an event that promised a card and delivered none reads as
                    // broken, and a narrow filter legitimately matches nothing.
                    Debug.LogWarning(
                        $"[GainRandomCardOutcome] Nothing matches \"{GetDescription()}\" — no-op."
                    );
                    return;
                }
                state.AddCardToDeck(card);
            }
        }

        public override string GetDescription()
        {
            string filter = Filter();
            string what = string.IsNullOrEmpty(filter) ? "card" : $"{filter} card";
            string where = _scope == CardDrawScope.PlayerOrigin ? " from your origin's pool" : "";
            return _count > 1
                ? $"Gain {_count} random {what}s{where}"
                : $"Gain a random {what}{where}";
        }

        /// <summary>The active restrictions as words, empty when the draw is wide open.</summary>
        private string Filter()
        {
            string filter = _scope == CardDrawScope.Colorless ? "colorless" : "";
            if (_restrictRarity)
                filter = string.IsNullOrEmpty(filter) ? _rarity.ToString() : $"{filter} {_rarity}";
            if (_restrictType)
                filter = string.IsNullOrEmpty(filter) ? _type.ToString() : $"{filter} {_type}";
            return filter;
        }
    }

    /// <summary>
    /// Adds a card picked at random from a hand-authored shortlist, rather than from the whole
    /// database. The difference matters: <see cref="GainRandomCardOutcome"/> is "you get
    /// something", this is "you get one of *these*" — a named event handing out its own themed
    /// spread, where a database filter would be either too wide or a tag invented for one event.
    /// </summary>
    [Serializable]
    public class GainCardFromPoolOutcome : RunOutcome
    {
        [Tooltip("The candidates. One is drawn at random per card granted.")]
        [SerializeField]
        private List<CardData> _pool = new List<CardData>();

        [Tooltip("How many cards to add. Each is rolled separately, so duplicates are possible.")]
        [Min(1)]
        [SerializeField]
        private int _count = 1;

        public override void Apply(RunState state)
        {
            // Half-authored rows are null until a card is picked, and a pool of nothing but
            // those would otherwise hand out null cards all run.
            var candidates = new List<CardData>();
            foreach (var card in _pool)
                if (card != null)
                    candidates.Add(card);

            if (candidates.Count == 0)
            {
                Debug.LogWarning("[GainCardFromPoolOutcome] Empty pool — no-op.");
                return;
            }

            for (int i = 0; i < _count; i++)
                // The run's stream, so a replayed seed offers the same card.
                state.AddCardToDeck(candidates[state.Rng.Next(candidates.Count)]);
        }

        public override string GetDescription()
        {
            int authored = 0;
            foreach (var card in _pool)
                if (card != null)
                    authored++;

            if (authored == 0)
                return "Gain a card from pool: (EMPTY)";
            // Naming the whole spread is what makes the choice legible while authoring; past a
            // handful the count reads better than the list.
            if (authored <= 3)
            {
                var names = new List<string>();
                foreach (var card in _pool)
                    if (card != null)
                        names.Add(card.CardName);
                string oneOf = string.Join(" / ", names);
                return _count > 1 ? $"Gain {_count} of: {oneOf}" : $"Gain one of: {oneOf}";
            }
            return _count > 1
                ? $"Gain {_count} cards from a pool of {authored}"
                : $"Gain a card from a pool of {authored}";
        }
    }

    /// <summary>
    /// Removes one copy of a specific card from the deck. Use for cleansing events — "confess,
    /// and lose a Scandal". No-op when the deck holds no copy.
    /// </summary>
    /// <remarks>For "remove any card" use <see cref="RemoveChosenCardOutcome"/>.</remarks>
    [Serializable]
    public class RemoveCardOutcome : RunOutcome
    {
        [SerializeField]
        private CardData _card;

        public override void Apply(RunState state) => state.RemoveCardFromDeck(_card);

        public override string GetDescription() =>
            _card != null ? $"Remove {_card.CardName}" : "Remove card: (NONE SET)";
    }

    /// <summary>
    /// Removes one random card from the deck — the cost side of a bargain, where
    /// <see cref="RemoveChosenCardOutcome"/> is a reward. Restrict by type to aim it: only a
    /// Scandal is a boon, only a Pressure is a real loss.
    /// </summary>
    [Serializable]
    public class RemoveRandomCardOutcome : RunOutcome
    {
        [Tooltip("Restrict the roll to one card type. Untick to remove any card in the deck.")]
        [SerializeField]
        private bool _restrictType;

        [ShowIf(nameof(_restrictType))]
        [SerializeField]
        private CardType _type = CardType.Scandal;

        [Tooltip("How many cards to remove. Each is rolled separately from what's left.")]
        [Min(1)]
        [SerializeField]
        private int _count = 1;

        public override void Apply(RunState state)
        {
            for (int i = 0; i < _count; i++)
            {
                var candidates = new System.Collections.Generic.List<CardData>();
                for (int j = 0; j < state.Deck.Count; j++)
                {
                    CardData card = state.Deck[j];
                    if (card == null)
                        continue;
                    if (_restrictType && card.CardType != _type)
                        continue;

                    candidates.Add(card);
                }

                if (candidates.Count == 0)
                {
                    // Not silent: an event that promised to burn a Scandal and found none reads
                    // as broken, and a restricted deck legitimately runs out.
                    Debug.LogWarning(
                        "[RemoveRandomCardOutcome] Nothing matching left in the deck — no-op."
                    );
                    return;
                }

                // The run's stream, so a replayed seed removes the same card.
                state.RemoveCardFromDeck(candidates[state.Rng.Next(candidates.Count)]);
            }
        }

        public override string GetDescription()
        {
            string what = _restrictType ? $"random {_type} card" : "random card";
            return _count > 1 ? $"Remove {_count} {what}s" : $"Remove a {what}";
        }
    }

    /// <summary>
    /// Upgrades one random upgradeable card in the deck. Restrict by type for themed events —
    /// "the seminary sharpens your sermons" upgrading a Rhetoric.
    /// </summary>
    [Serializable]
    public class UpgradeRandomCardOutcome : RunOutcome
    {
        [Tooltip("Restrict the roll to one card type. Untick to upgrade any upgradeable card.")]
        [SerializeField]
        private bool _restrictType;

        [ShowIf(nameof(_restrictType))]
        [SerializeField]
        private CardType _type = CardType.Pressure;

        public override void Apply(RunState state)
        {
            var candidates = state.GetUpgradeableCards(_restrictType ? _type : (CardType?)null);
            if (candidates.Count == 0)
            {
                // Silent no-op would read as a broken event, and the deck legitimately can run
                // out of upgradeable cards late in a run.
                Debug.LogWarning(
                    "[UpgradeRandomCardOutcome] Nothing upgradeable in the deck — no-op."
                );
                return;
            }

            // The run's stream, so a replayed seed upgrades the same card.
            state.UpgradeCardInDeck(candidates[state.Rng.Next(candidates.Count)]);
        }

        public override string GetDescription() =>
            _restrictType ? $"Upgrade a random {_type} card" : "Upgrade a random card";
    }

    /// <summary>
    /// Lets the player pick a card from the deck to upgrade. Raises a
    /// <see cref="RunState.CardChoice"/> the campaign screen draws; no-op when nothing in the deck
    /// can be upgraded, so the player is never shown a picker with no valid answer.
    /// </summary>
    [Serializable]
    public class UpgradeChosenCardOutcome : RunOutcome
    {
        [Tooltip("Restrict the choice to one card type. Untick to offer any upgradeable card.")]
        [SerializeField]
        private bool _restrictType;

        [ShowIf(nameof(_restrictType))]
        [SerializeField]
        private CardType _type = CardType.Pressure;

        [Tooltip("Prompt shown above the card list.")]
        [SerializeField]
        private string _prompt = "Choose a card to upgrade";

        public override void Apply(RunState state)
        {
            state.RequestCardChoice(
                _prompt,
                state.GetUpgradeableCards(_restrictType ? _type : (CardType?)null),
                RunState.CardChoiceKind.Upgrade
            );
        }

        public override bool CanApply(RunState state) =>
            state != null && state.GetUpgradeableCards(_restrictType ? _type : (CardType?)null).Count > 0;

        public override string GetDescription() =>
            _restrictType ? $"Upgrade a chosen {_type} card" : "Upgrade a chosen card";
    }

    /// <summary>
    /// Lets the player pick a card to remove from the deck — the classic "purge" reward. Offers
    /// the whole deck; restrict by type for events that only clean up one kind of card.
    /// </summary>
    [Serializable]
    public class RemoveChosenCardOutcome : RunOutcome
    {
        [Tooltip("Restrict the choice to one card type — e.g. only let Scandals be purged.")]
        [SerializeField]
        private bool _restrictType;

        [ShowIf(nameof(_restrictType))]
        [SerializeField]
        private CardType _type = CardType.Scandal;

        [Tooltip("Prompt shown above the card list.")]
        [SerializeField]
        private string _prompt = "Choose a card to remove";

        public override void Apply(RunState state)
        {
            var candidates = new System.Collections.Generic.List<CardData>();

            for (int i = 0; i < state.Deck.Count; i++)
            {
                CardData card = state.Deck[i];
                if (card == null)
                    continue;
                if (_restrictType && card.CardType != _type)
                    continue;

                candidates.Add(card);
            }

            state.RequestCardChoice(_prompt, candidates, RunState.CardChoiceKind.Remove);
        }

        public override bool CanApply(RunState state)
        {
            if (state == null)
                return false;
            foreach (CardData card in state.Deck)
                if (card != null && (!_restrictType || card.CardType == _type))
                    return true;
            return false;
        }

        public override string GetDescription() =>
            _restrictType ? $"Remove a chosen {_type} card" : "Remove a chosen card";
    }

    /// <summary>
    /// Sends the run into another encounter instead of back to the map — a battle, another
    /// event, whatever. This is how a choice has consequences beyond a stat change: "refuse the
    /// bribe" leads into the fight, "pay him" doesn't.
    ///
    /// Prefer this over authoring extra rounds into a <c>BattleSession</c>: it works for any
    /// encounter type, and lets events sit between fights.
    /// </summary>
    [Serializable]
    public class GoToEncounterOutcome : RunOutcome
    {
        [SerializeField]
        private EncounterData _encounter;

        /// <summary>Exposed for the Encounter Designer chain edges.</summary>
        public EncounterData Target => _encounter;

        public override void Apply(RunState state) => state.SetNextEncounter(_encounter);

        public override string GetDescription()
        {
            if (_encounter == null)
                return "Leads to: (NONE SET)";
            // DisplayName is often left blank while roughing out an encounter; fall back to the
            // asset name so the inspector row is never just "Leads to:".
            string label = string.IsNullOrEmpty(_encounter.DisplayName)
                ? _encounter.name
                : _encounter.DisplayName;
            return $"Leads to: {label}";
        }

        // The next encounter opens straight after, so it speaks for itself.
        public override string GetPlayerText() => string.Empty;
    }

    /// <summary>
    /// Records a narrative flag on the run — the memory of *this choice*, not merely of having
    /// visited the encounter. Pair with <c>HasFlag</c> on a later pool entry's Requirements
    /// (hard unlock) or BoostIf (raised chance), or on a later event option.
    /// </summary>
    [Serializable]
    public class SetFlagOutcome : RunOutcome
    {
        [Tooltip(
            "Flag name, e.g. \"took_bribe\". Free-form and case-sensitive — keep a convention "
                + "and check the spelling against wherever you test it; nothing validates it."
        )]
        [SerializeField]
        private string _flag;

        [Tooltip("Clear the flag instead of setting it.")]
        [SerializeField]
        private bool _clear;

        /// <summary>Exposed so the Encounter Designer can index who writes this flag.</summary>
        public string Flag => _flag;

        /// <summary>True when this outcome clears the flag rather than setting it.</summary>
        public bool Clears => _clear;

        public override void Apply(RunState state)
        {
            if (_clear)
                state.ClearFlag(_flag);
            else
                state.SetFlag(_flag);
        }

        public override string GetDescription() =>
            string.IsNullOrWhiteSpace(_flag) ? "Set flag: (NONE SET)"
            : _clear ? $"Clear flag \"{_flag}\""
            : $"Set flag \"{_flag}\"";

        public override string GetPlayerText() => _clear ? string.Empty : Loc.Get("outcome.remembered");
    }

    /// <summary>Grants an ally. Duplicates are ignored by <see cref="RunState.RecruitAlly"/>.</summary>
    [Serializable]
    public class RecruitAllyOutcome : RunOutcome
    {
        [Tooltip(
            "Ally recruited by this choice. Expand to edit battle and overworld passives here."
        )]
        [InlineEditor]
        [SerializeField]
        private AllyData _ally;

        public override void Apply(RunState state) => state.RecruitAlly(_ally);

        // An unset ally silently no-ops at runtime; surfacing it in the description is what
        // makes that visible while authoring, since there is no health-check consumer up here yet.
        public override string GetDescription() =>
            _ally != null ? $"Gain ally: {_ally.AllyName}" : "Gain ally: (NONE SET)";
    }

    /// <summary>
    /// Offers new cards of one rarity from the player's class; they add one to the deck, or none. No-op when the class
    /// has none.
    /// </summary>
    [Serializable]
    public class OfferCardsOutcome : RunOutcome
    {
        [Tooltip("How good the offered cards are.")]
        [SerializeField]
        private CardRarity _rarity = CardRarity.Enhanced;

        [Tooltip("How many different cards to choose from.")]
        [Min(1)]
        [SerializeField]
        private int _choices = 3;

        [Tooltip("Prompt shown above the cards.")]
        [SerializeField]
        private string _prompt = "Choose a card to add";

        public OfferCardsOutcome() { }

        public OfferCardsOutcome(CardRarity rarity, int choices)
        {
            _rarity = rarity;
            _choices = choices;
        }

        public override void Apply(RunState state) =>
            state.RequestCardChoice(
                _prompt,
                CardDatabase.Shared?.DrawForOrigin(state.Origin, _choices, _rarity, state.Rng),
                RunState.CardChoiceKind.Gain
            );

        public override string GetDescription() => $"Choose 1 of {_choices} {_rarity} cards";
    }

    /// <summary>Offers allies the class can recruit; the player picks one. No-op when none are left.</summary>
    [Serializable]
    public class OfferAlliesOutcome : RunOutcome
    {
        [Tooltip("Which allies can be offered.")]
        [SerializeField]
        private AllyPool _pool = AllyPool.Elite;

        [Tooltip("How many allies to choose from.")]
        [Min(1)]
        [SerializeField]
        private int _choices = 3;

        public OfferAlliesOutcome() { }

        public OfferAlliesOutcome(AllyPool pool, int choices)
        {
            _pool = pool;
            _choices = choices;
        }

        public override void Apply(RunState state) =>
            state.OfferAllies(AllyDatabase.Shared?.Draw(state.Origin, _choices, state.Allies, state.Rng, _pool));

        public override string GetDescription() => $"Choose 1 of {_choices} allies";
    }

    /// <summary>Fixes debates: the player can skip that many later ones and still win them (<see cref="RunState.SkipDebate"/>).</summary>
    [Serializable]
    public class FixDebateOutcome : RunOutcome
    {
        [Tooltip("How many debates can be skipped.")]
        [Min(1)]
        [SerializeField]
        private int _count = 1;

        public override void Apply(RunState state) => state.FixDebates(_count);

        public override string GetDescription() =>
            _count == 1
                ? "Skip one debate, win it and pick its reward card (not a boss)"
                : $"Skip {_count} debates, win them and pick their reward cards (not a boss)";
    }

    /// <summary>
    /// Offers cards from the pillar the deck leans on most, its key card first; the player adds one, or none. What a
    /// Scandal is worth taking for.
    /// </summary>
    [Serializable]
    public class OfferKeyCardsOutcome : RunOutcome
    {
        [Tooltip("How many different cards to choose from.")]
        [Min(1)]
        [SerializeField]
        private int _choices = 3;

        [Tooltip("The card arrives already upgraded, if it has an upgrade.")]
        [SerializeField]
        private bool _upgraded;

        public override void Apply(RunState state)
        {
            var builds = PillarConfig.Current != null ? PillarConfig.Current.LeadingIn(state) : null;
            if (builds == null || builds.Count == 0)
                return;
            var offer = CardDatabase.Shared?.DrawForPillars(builds, _choices, state.Deck, state.Rng);
            if (_upgraded && offer != null)
                offer = offer.ConvertAll(card => card.CanUpgrade ? card.CreateUpgradedInstance() : card);
            state.RequestCardChoice(
                builds.Count == 1 ? $"Choose a key card for your build: {builds[0].Name}" : "Choose a key card to build on",
                offer,
                RunState.CardChoiceKind.Gain
            );
        }

        public override string GetDescription() => $"Choose 1 of {_choices} {(_upgraded ? "upgraded " : "")}key cards for your build";
    }

    /// <summary>
    /// Offers the allies of the pillar the deck leans on most, one from each while several tie, filled up from the class's
    /// elite pool; the player picks one.
    /// </summary>
    [Serializable]
    public class OfferKeyAlliesOutcome : RunOutcome
    {
        [Tooltip("How many allies to choose from.")]
        [Min(1)]
        [SerializeField]
        private int _choices = 3;

        public override void Apply(RunState state)
        {
            var offer = new System.Collections.Generic.List<AllyData>();
            var builds =
                PillarConfig.Current != null
                    ? PillarConfig.Current.LeadingIn(state)
                    : new System.Collections.Generic.List<Pillar>();
            for (int i = 0; builds.Exists(build => i < build.KeyAllies.Count); i++)
                foreach (var build in builds)
                {
                    var ally = i < build.KeyAllies.Count ? build.KeyAllies[i] : null;
                    if (ally != null && offer.Count < _choices && !offer.Contains(ally) && !state.Allies.Contains(ally))
                        offer.Add(ally);
                }
            if (offer.Count < _choices && AllyDatabase.Shared != null)
            {
                var taken = new System.Collections.Generic.List<AllyData>(state.Allies);
                taken.AddRange(offer);
                offer.AddRange(
                    AllyDatabase.Shared.Draw(state.Origin, _choices - offer.Count, taken, state.Rng, AllyPool.Elite)
                );
            }
            state.OfferAllies(offer);
        }

        public override string GetDescription() => $"Choose 1 of {_choices} key allies for your build";
    }

    /// <summary>
    /// Takes an ally away (docs/allies.md §3): a named one, or one picked at random from those the
    /// run holds. A lost ally rejoins its pool, so the run can meet them again. No-op when the
    /// run doesn't hold the named ally, or holds none.
    /// </summary>
    [Serializable]
    public class LoseAllyOutcome : RunOutcome
    {
        [Tooltip("On: lose a random ally the run holds. Off: lose the ally named below.")]
        [SerializeField]
        private bool _random;

        [Tooltip("The ally who walks. Nothing happens if the run doesn't have them.")]
        [HideIf(nameof(_random))]
        [SerializeField]
        private AllyData _ally;

        public override void Apply(RunState state)
        {
            if (!_random)
                state.RemoveAlly(_ally);
            else if (state.Allies.Count > 0)
                state.RemoveAlly(state.Allies[state.Rng.Next(state.Allies.Count)]);
        }

        public override string GetDescription() =>
            _random ? "Lose a random ally"
            : _ally != null ? $"Lose ally: {_ally.AllyName}"
            : "Lose ally: (NONE SET)";
    }

    /// <summary>
    /// Ends the day: advances the day counter and refills Hours, exactly as returning to HQ
    /// does. This is the cost for an event that eats the rest of your evening.
    ///
    /// The map redraws on its own — closing the event refreshes locations, and the new day
    /// makes that refresh a real re-draw rather than a no-op. Pairs badly with
    /// <see cref="GoToEncounterOutcome"/> on the same option: the chain runs first and the new
    /// day's map only appears once it resolves.
    /// </summary>
    [Serializable]
    public class AdvanceDayOutcome : RunOutcome
    {
        public override void Apply(RunState state) => state.AdvanceDay();

        public override string GetDescription() => "End the day";
    }

    /// <summary>
    /// Rolls the run's seeded RNG and applies one of two outcome lists: a gamble inside a
    /// single option. Use it only where the uncertainty is the point ("improvise",
    /// "deny everything"); a consequence the player should choose belongs on its own option.
    ///
    /// Chains (<see cref="GoToEncounterOutcome"/>) nested here still run, but the Encounter
    /// Designer only draws chain edges from an option's top-level outcomes.
    /// </summary>
    [Serializable]
    public class CoinFlipOutcome : RunOutcome
    {
        [Tooltip("Chance (0–1) the success list applies. 0.5 is a fair coin.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _successChance = 0.5f;

        [Tooltip("Applied, in order, when the roll succeeds.")]
        [SerializeReference]
        private List<RunOutcome> _onSuccess = new();

        [Tooltip("Applied, in order, when the roll fails. Leave empty for 'nothing happens'.")]
        [SerializeReference]
        private List<RunOutcome> _onFailure = new();

        /// <summary>Outcomes applied on success.</summary>
        public IReadOnlyList<RunOutcome> OnSuccess => _onSuccess;

        public float SuccessChance => _successChance;

        /// <summary>Outcomes applied on failure.</summary>
        public IReadOnlyList<RunOutcome> OnFailure => _onFailure;

        public override void Apply(RunState state)
        {
            // The run's stream, so a replayed seed lands the same side.
            bool success = state.Rng.NextDouble() < _successChance;
            _rolled = success ? _onSuccess : _onFailure;
            foreach (var outcome in _rolled)
                outcome?.Apply(state);
        }

        // The side the last roll landed on, so the player reads what happened rather than the odds.
        [NonSerialized]
        private List<RunOutcome> _rolled;

        public override string GetPlayerText() =>
            _rolled == null ? string.Empty : DescribeForPlayer(_rolled);

        public override string GetDescription() =>
            $"{Mathf.RoundToInt(_successChance * 100f)}%: {Describe(_onSuccess)}. "
            + $"Otherwise: {Describe(_onFailure)}";

        private static string Describe(List<RunOutcome> outcomes)
        {
            var parts = new List<string>();
            foreach (var outcome in outcomes)
                if (outcome != null)
                    parts.Add(outcome.GetDescription());
            return parts.Count > 0 ? string.Join(", ", parts) : "nothing";
        }
    }

    /// <summary>
    /// Every enemy in the next battle starts this much more hostile (negative = more
    /// receptive). Banked on the run and spent by whichever battle comes next.
    /// </summary>
    [Serializable]
    public class NextBattleHostilityOutcome : RunOutcome
    {
        [Tooltip("Added to each enemy's starting Hostility in the next battle. Negative calms the room.")]
        [SerializeField]
        private int _amount = 1;

        public override void Apply(RunState state) => state.AddNextBattleHostility(_amount);

        public override string GetDescription() =>
            _amount >= 0
                ? $"Next battle: enemies start {_amount} more hostile"
                : $"Next battle: enemies start {-_amount} more receptive";
    }

    /// <summary>
    /// Burns time off today's budget on top of the encounter's own duration: "let them rest"
    /// costs you the afternoon. Spends whatever is left when the cost exceeds it.
    /// </summary>
    [Serializable]
    public class SpendTimeOutcome : RunOutcome
    {
        [Tooltip("Minutes taken from today's remaining time.")]
        [Min(0)]
        [SerializeField]
        private int _minutes = 60;

        public int Minutes => _minutes;

        public override void Apply(RunState state)
        {
            if (!state.TrySpendMinutes(_minutes))
                state.TrySpendMinutes(state.MinutesRemaining);
        }

        public override string GetDescription() => Describe(_minutes);

        /// <summary>The line for losing <paramref name="minutes"/>, in hours when they come out even.</summary>
        public static string Describe(int minutes) =>
            minutes % 60 == 0
                ? Loc.Get("outcome.lose_hours", ("hours", minutes / 60))
                : Loc.Get("outcome.lose_minutes", ("minutes", minutes));
    }

    /// <summary>Clean outreach: earned Poll Rating in the district the player is in. It never decays on its own.</summary>
    [Serializable]
    public class GainEarnedPollRatingOutcome : RunOutcome
    {
        [Min(1)]
        [SerializeField]
        private int _amount = 2;

        public override void Apply(RunState state) =>
            state.AdjustEarnedPollRating(state.CurrentDistrict, _amount);

        public override string GetDescription() => $"Gain {_amount} Poll Rating here";
    }

    /// <summary>Dirty outreach: bought Poll Rating in the district the player is in. It decays every night.</summary>
    [Serializable]
    public class GainBoughtPollRatingOutcome : RunOutcome
    {
        [Min(1)]
        [SerializeField]
        private int _amount = 6;

        [Tooltip("What the morning report says moved the rating.")]
        [SerializeField]
        private PollChangeReason _reason = PollChangeReason.Event;

        public GainBoughtPollRatingOutcome() { }

        public GainBoughtPollRatingOutcome(int amount, PollChangeReason reason = PollChangeReason.Event)
        {
            _amount = amount;
            _reason = reason;
        }

        public override void Apply(RunState state) =>
            state.AdjustBoughtPollRating(state.CurrentDistrict, _amount, _reason);

        public override string GetDescription() => $"Buy {_amount} Poll Rating here (fades each night)";
    }

    /// <summary>Sets trolls on the district the player is in: bought Poll Rating there every morning for a while.</summary>
    [Serializable]
    public class StartTrollFarmOutcome : RunOutcome
    {
        [Tooltip("Mornings it runs. A second one adds its mornings to the first's.")]
        [Min(1)]
        [SerializeField]
        private int _mornings = 3;

        public StartTrollFarmOutcome() { }

        public StartTrollFarmOutcome(int mornings) => _mornings = mornings;

        public override void Apply(RunState state) => state.StartTrollFarm(state.CurrentDistrict, _mornings);

        public override string GetDescription() =>
            $"+{OutreachConfig.Current.TrollFarmPollRating} Poll Rating here every morning for {_mornings} days";
    }

    /// <summary>Raises Familiarity with the district the player is in by whole tiers, up to Trusted.</summary>
    [Serializable]
    public class RaiseFamiliarityOutcome : RunOutcome
    {
        [Tooltip("Tiers gained. 2 is the dirty shortcut that skips a tier.")]
        [Range(1, 3)]
        [SerializeField]
        private int _tiers = 1;

        public override void Apply(RunState state) => state.RaiseFamiliarity(state.CurrentDistrict, _tiers);

        public override string GetDescription() =>
            _tiers == 1 ? "Familiarity here +1 tier" : $"Familiarity here +{_tiers} tiers";
    }

    /// <summary>Puts a Favor in the Utang na Loob ledger, owed to a patron of the district the player is in.</summary>
    [Serializable]
    public class AddFavorOutcome : RunOutcome
    {
        [Tooltip("Who is owed: a trope, never a real person (Padrino, Ninang, Barangay Lider).")]
        [SerializeField]
        private string _patron = "Padrino";

        [SerializeField]
        private FavorWeight _weight = FavorWeight.Small;

        [Tooltip("The event the patron opens when calling the Favor in: pay or refuse. Empty: this patron never collects.")]
        [SerializeField]
        private EventEncounterData _callIn;

        public EventEncounterData CallIn => _callIn;

        public override void Apply(RunState state) =>
            state.AddFavor(
                new Favor(
                    _patron,
                    state.CurrentDistrict != null ? state.CurrentDistrict.name : null,
                    _weight,
                    _callIn
                )
            );

        public override string GetDescription() => $"Owe {_patron} a {_weight.ToString().ToLowerInvariant()} favor";
    }

    /// <summary>On a call-in event: the patron gets what they asked for, and the Favor leaves the ledger.</summary>
    [Serializable]
    public class PayCalledFavorOutcome : RunOutcome
    {
        public override void Apply(RunState state) => state.PayCalledFavor();

        public override string GetDescription() => "The favor is paid";
    }

    /// <summary>On a call-in event: the patron goes balimbing and takes their district's Poll Rating with them.</summary>
    [Serializable]
    public class RefuseCalledFavorOutcome : RunOutcome
    {
        public override void Apply(RunState state) => state.RefuseCalledFavor();

        public override string GetDescription() => "The patron defects, taking Poll Rating from their district";
    }

    /// <summary>Takes Poll Rating from the district the player is in, bought first: a snub that offends.</summary>
    [Serializable]
    public class LosePollRatingOutcome : RunOutcome
    {
        [Min(1)]
        [SerializeField]
        private int _amount = 2;

        public int Amount => _amount;

        public override void Apply(RunState state) => state.LosePollRating(state.CurrentDistrict, _amount);

        public override string GetDescription() => $"Lose {_amount} Poll Rating here";
    }

    /// <summary>Takes Poll Rating from every district: a story that runs everywhere.</summary>
    [Serializable]
    public class LosePollRatingEverywhereOutcome : RunOutcome
    {
        [Min(1)]
        [SerializeField]
        private int _amount = 3;

        public int Amount => _amount;

        public override void Apply(RunState state) => state.LosePollRatingEverywhere(_amount);

        public override string GetDescription() => $"Lose {_amount} Poll Rating in every district";
    }

    /// <summary>
    /// Pays someone to keep quiet. The price is shown before choosing, and the option is locked without the Funds.
    /// </summary>
    [Serializable]
    public class PayHushMoneyOutcome : RunOutcome
    {
        [Tooltip("Funds the first payment costs.")]
        [Min(0)]
        [SerializeField]
        private int _price = 40_000;

        [Tooltip("Added to the price for each time the player has paid hush money this run, to anyone. 0 keeps it flat.")]
        [Min(0)]
        [SerializeField]
        private int _raisePerPayment = 20_000;

        // What was charged, so the result panel states the price paid and not the next one.
        [NonSerialized]
        private int _paid;

        public override int PriceIn(RunState state) =>
            _price + _raisePerPayment * (state != null ? state.HushMoneyPaid : 0);

        public override string GetTerms(RunState state) => state != null ? NumberText.Pesos(PriceIn(state)) : null;

        public override void Apply(RunState state)
        {
            _paid = PriceIn(state);
            state.PayHushMoney(_paid);
        }

        public override string GetPlayerText() =>
            Loc.Get("outcome.lose_funds", ("amount", NumberText.Short(_paid)));

        public override string GetDescription() =>
            _raisePerPayment > 0
                ? $"Pay {NumberText.Pesos(_price)} in hush money, {NumberText.Pesos(_raisePerPayment)} more for each earlier payment"
                : $"Pay {NumberText.Pesos(_price)} in hush money";
    }

    /// <summary>On a shakedown by one of the player's own allies: they walk out. Their name is shown before choosing.</summary>
    [Serializable]
    public class LoseBlackmailingAllyOutcome : RunOutcome
    {
        [NonSerialized]
        private string _left;

        public override string GetTerms(RunState state) =>
            state?.BlackmailingAlly != null ? $"{state.BlackmailingAlly.AllyName} leaves" : null;

        public override void Apply(RunState state)
        {
            _left = GetTerms(state);
            state.LoseBlackmailingAlly();
        }

        public override string GetPlayerText() => _left;

        public override string GetDescription() => "The blackmailing ally leaves";
    }

    /// <summary>The next battle opens with this card already in hand, for that battle only.</summary>
    [Serializable]
    public class NextBattleCardOutcome : RunOutcome
    {
        [Tooltip("Usually a Heckle.")]
        [SerializeField]
        private CardData _card;

        public override void Apply(RunState state) => state.AddNextBattleCard(_card);

        public override string GetDescription() =>
            _card != null ? $"Next battle: start with {_card.CardName} in hand" : "Next battle: start with (NONE SET)";
    }
}
