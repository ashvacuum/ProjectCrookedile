using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Database;
using Crookedile.Utilities;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// Every CardData asset, plus the run's card rules: what can be acquired, random draws,
    /// starter decks and reward offers. Kept current by <c>DatabaseAutoRefresh</c>; load it
    /// through <see cref="Shared"/>.
    /// </summary>
    [CreateAssetMenu(fileName = "CardDatabase", menuName = "Crookedile/Database/Card Database")]
    public class CardDatabase : GameDatabase<CardData>
    {
        #region Constants
        /// <summary>
        /// Tag applied to cards that are eligible for any origin's reward pool.
        /// Use this constant wherever tag comparisons are needed to avoid magic strings.
        /// </summary>
        public const string UniversalTag = "universal";

        #endregion

        [Tooltip(
            "Rarity weights, offer count and rare pity for every card reward and random card."
        )]
        [SerializeField]
        private RewardConfig _rewardConfig;

        [Tooltip(
            "The consolation offer after a campaign battle the run survives losing: fewer cards and a "
                + "worse rarity spread than a win. Unassigned = no offer after a loss."
        )]
        [SerializeField]
        private RewardConfig _defeatRewardConfig;

        /// <summary>The consolation reward config after a survived loss, or null when there is none.</summary>
        public RewardConfig DefeatRewards => _defeatRewardConfig;

        [Tooltip(
            "The better offer for a dominant win: Opinion at or above Strong Win Percent of the meter. "
                + "Unassigned = dominant wins use the normal config."
        )]
        [SerializeField]
        private RewardConfig _strongWinRewardConfig;

        [Tooltip(
            "Share of the meter a win must reach for the strong-win offer. A maxed meter also guarantees a Rare."
        )]
        [Range(1, 100)]
        [SerializeField]
        private int _strongWinPercent = 80;

        [Tooltip(
            "The offer for maxing the meter in a boss fight (4 Rares, pick 1). Unassigned = the strong-win tier."
        )]
        [SerializeField]
        private RewardConfig _bossMaxedRewardConfig;

        /// <summary>
        /// The reward config a win earns: the boss config for a maxed meter in a boss fight, the
        /// strong-win config at <c>_strongWinPercent</c> of the meter or above, otherwise the base
        /// tier: <paramref name="encounterOverride"/> when the encounter sets one, else <see cref="Rewards"/>.
        /// Tiers apply only when their config is assigned.
        /// </summary>
        public RewardConfig RewardsForWin(
            int finalOpinion,
            int maxOpinion,
            bool bossFight = false,
            RewardConfig encounterOverride = null
        )
        {
            if (bossFight && _bossMaxedRewardConfig != null && finalOpinion >= maxOpinion)
                return _bossMaxedRewardConfig;
            return
                _strongWinRewardConfig != null
                && finalOpinion * 100 >= _strongWinPercent * Mathf.Max(1, maxOpinion)
                ? _strongWinRewardConfig
                : encounterOverride != null ? encounterOverride
                : Rewards;
        }

        private RewardConfig _fallbackRewardConfig;

        /// <summary>
        /// The assigned reward config, or one at <see cref="RewardConfig"/>'s field defaults when
        /// none is assigned, so the numbers live in one place either way.
        /// </summary>
        public RewardConfig Rewards =>
            _rewardConfig != null ? _rewardConfig
            : _fallbackRewardConfig != null ? _fallbackRewardConfig
            : _fallbackRewardConfig = CreateInstance<RewardConfig>();

        /// <summary>
        /// Gets the unique ID from a CardData item.
        /// Used internally by the database system.
        /// </summary>
        protected override string GetItemID(CardData item)
        {
            return item.ID;
        }

        /// <summary>Path under Resources.</summary>
        public const string ResourcePath = "Databases/CardDatabase";

        private static CardDatabase _cached;

        /// <summary>
        /// The project's card database. Re-resolves on null rather than caching the miss: a
        /// domain reload clears it, and an editor-time call can precede the asset existing.
        /// </summary>
        public static CardDatabase Shared
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<CardDatabase>(ResourcePath);
                return _cached;
            }
        }

        #region Simple Queries

        /// <summary>
        /// Gets all cards of a specific type.
        /// </summary>
        /// <param name="cardType">Type to filter by (Pressure, Rhetoric, Policy)</param>
        /// <returns>List of cards matching the type</returns>
        public List<CardData> GetByType(CardType cardType)
        {
            return FindAll(card => card.CardType == cardType);
        }

        /// <summary>
        /// Gets all cards of a specific rarity.
        /// </summary>
        /// <param name="rarity">Rarity to filter by (Basic, Enhanced, Rare)</param>
        /// <returns>List of cards matching the rarity</returns>
        public List<CardData> GetByRarity(CardRarity rarity)
        {
            return FindAll(card => card.Rarity == rarity);
        }

        /// <summary>
        /// Gets all cards that must be unlocked through progression.
        /// </summary>
        /// <returns>List of unlockable cards</returns>
        public List<CardData> GetUnlockableCards()
        {
            return FindAll(card => card.IsUnlockable);
        }

        #endregion

        #region Random Selection

        /// <summary>
        /// Gets a random acquirable card weighted by <see cref="Rewards"/>' rarity weights (no pity).
        /// </summary>
        /// <returns>Randomly selected card based on rarity weights</returns>
        /// <param name="rng">
        /// Stream to draw from — pass <c>RunState.Current.Rng</c> for a seed-reproducible draw.
        /// Null falls back to <c>RandomHelper</c> / <c>UnityEngine.Random</c>.
        /// </param>
        public CardData GetRandomByRarityWeight(System.Random rng = null)
        {
            List<CardData> allCards = GetAcquirable();
            List<float> weights = new List<float>();

            float total = 0f;
            foreach (var card in allCards)
            {
                float weight = Rewards.WeightFor(card.Rarity);
                weights.Add(weight);
                total += weight;
            }

            if (rng == null)
                return RandomHelper.WeightedRandom(allCards, weights);

            if (allCards.Count == 0 || total <= 0f)
                return null;

            double roll = rng.NextDouble() * total;
            float cursor = 0f;
            for (int i = 0; i < allCards.Count; i++)
            {
                cursor += weights[i];
                if (roll <= cursor)
                    return allCards[i];
            }
            return allCards[allCards.Count - 1]; // float drift guard
        }

        /// <summary>
        /// Cards a run can actually be handed. Collects <see cref="GenerateRewardOffer"/>'s
        /// exclusions in one place so a random-gain outcome can't slip the player a starter
        /// card, an upgraded duplicate, a battle-only token or Heckle (Heckles exist only inside a battle), a card
        /// with no upgrade authored (unfinished; Scandals are exempt), or a card still locked behind progression.
        /// </summary>
        public static bool IsAcquirable(CardData card) =>
            card != null
            && !card.IsStarterCard
            && !card.IsUpgraded
            && !card.IsGeneratedOnly
            && card.CardType != CardType.Heckle
            && (card.CanUpgrade || card.CardType == CardType.Scandal)
            && Unlocks.UnlockRules.IsAvailableThisRun(card);

        /// <summary>
        /// True if <paramref name="card"/> carries the tag of an origin other than
        /// <paramref name="origin"/> — a class card that belongs in someone else's pool.
        /// </summary>
        private static bool IsOtherOriginsCard(CardData card, OriginType origin)
        {
            foreach (OriginType other in System.Enum.GetValues(typeof(OriginType)))
                if (other != origin && card.HasTag(other.ToString().ToLower()))
                    return true;
            return false;
        }

        /// <summary>
        /// Every acquirable card, optionally narrowed by type and/or rarity. Scandals are in it only when
        /// <paramref name="type"/> asks for them: a random card gain is never a Scandal by accident.
        /// </summary>
        public List<CardData> GetAcquirable(CardType? type = null, CardRarity? rarity = null)
        {
            var results = new List<CardData>();
            foreach (CardData card in GetAll())
            {
                if (!IsAcquirable(card))
                    continue;
                if (card.CardType == CardType.Scandal && type != CardType.Scandal)
                    continue;
                if (type.HasValue && card.CardType != type.Value)
                    continue;
                if (rarity.HasValue && card.Rarity != rarity.Value)
                    continue;
                results.Add(card);
            }
            return results;
        }

        /// <summary>
        /// One random acquirable card matching both filters; null when nothing does. Pass null
        /// for either filter to leave it open.
        ///
        /// Uniform over the survivors — narrowing to a rarity already picks the tier, and
        /// weighting a type-filtered pool would silently re-skew it. For the reward curve use
        /// <see cref="GetRandomByRarityWeight"/> or <see cref="GenerateRewardOffer"/>.
        /// </summary>
        public CardData GetRandomByTypeAndRarity(
            CardType? type,
            CardRarity? rarity,
            System.Random rng = null
        ) => PickOne(GetAcquirable(type, rarity), rng);

        /// <summary>
        /// One random card this origin is allowed to draft — carrying its tag, the universal
        /// tag, or no tags at all. The untagged-belongs-to-everyone rule matches
        /// <see cref="GetStarterDeck"/>; note <see cref="GenerateRewardOffer"/> is stricter,
        /// treating Policy as universal by type and demanding a tag on Pressure/Rhetoric.
        /// </summary>
        public CardData GetRandomForOrigin(
            OriginType origin,
            CardType? type = null,
            CardRarity? rarity = null,
            System.Random rng = null
        )
        {
            string originTag = origin.ToString().ToLower();
            var pool = GetAcquirable(type, rarity)
                .Where(c => c.Tags.Count == 0 || c.HasTag(originTag) || c.HasTag(UniversalTag))
                .ToList();
            return PickOne(pool, rng);
        }

        /// <summary>
        /// One random colourless card — explicitly tagged <see cref="UniversalTag"/>, so it
        /// belongs in any run. Stricter than <see cref="GetRandomForOrigin"/>, which also
        /// accepts untagged cards: a card nobody has classified yet is not the same promise as
        /// one authored to fit everyone.
        /// </summary>
        public CardData GetRandomColorless(
            CardType? type = null,
            CardRarity? rarity = null,
            System.Random rng = null
        ) => PickOne(GetAcquirable(type, rarity).Where(c => c.HasTag(UniversalTag)).ToList(), rng);

        private static CardData PickOne(List<CardData> pool, System.Random rng) =>
            pool.Count == 0 ? null : pool[NextIndex(rng, pool.Count)];

        #endregion

        #region Deck Building

        /// <summary>
        /// Gets the starter deck for a specific origin.
        /// The origin's authored starter deck from OriginDatabase, or — when it has none — one
        /// copy of every starter card tagged for the origin.
        /// </summary>
        /// <param name="origin">Origin type to build starter deck for</param>
        /// <returns>List of cards for the starter deck</returns>
        public List<CardData> GetStarterDeck(OriginType origin)
        {
            // The origin's authored deck (with copies) wins; tag-collected starters are the
            // fallback for origins that don't have one yet.
            var authored = OriginDatabase.Shared?.BuildStarterDeck(origin);
            if (authored != null && authored.Count > 0)
                return authored;

            // Get all starter cards tagged with the origin name
            string originTag = origin.ToString().ToLower();
            return FindAll(card =>
                card.IsStarterCard
                && (card.Tags.Count == 0 || card.HasTag(originTag) || card.HasTag(UniversalTag))
            );
        }

        #endregion

        #region Reward Offers

        /// <summary>
        /// Generates a randomised reward card offer for the post-battle card pick screen.
        ///
        /// Rules:
        ///   - Policy cards are universal unless tagged with another origin (class Policies
        ///     anchor that class's build, so they stay in its pool).
        ///   - Pressure / Rhetoric cards must have the origin's tag or "universal".
        ///   - Starter cards (<see cref="CardData.IsStarterCard"/>) are always excluded.
        ///   - Upgraded cards are excluded so players receive base versions only.
        ///   - <paramref name="typeFilter"/> restricts all picks to one <see cref="CardType"/>;
        ///     pass <c>null</c> to draw from the full eligible pool.
        ///   - The same card is never returned twice in one offer.
        ///   - Weighted rarity draw from <see cref="Rewards"/>, with the rare weight raised by its
        ///     pity step per card in <paramref name="cardsSinceRare"/>.
        ///     If the chosen rarity bucket is empty the method falls back to any non-empty bucket.
        /// </summary>
        /// <param name="origin">Player's current run origin (used to filter Pressure/Rhetoric cards).</param>
        /// <param name="count">Number of cards to offer; null = the config's offer count.</param>
        /// <param name="typeFilter">Restrict to a single <see cref="CardType"/>; <c>null</c> = any type.</param>
        /// <returns>
        /// List of unique <see cref="CardData"/> offers. May be shorter than <paramref name="count"/>
        /// if the eligible pool is exhausted.
        /// </returns>
        /// <param name="rng">
        /// Stream to draw from — pass <c>RunState.Current.Rng</c> so the same seed produces the
        /// same offers. Null falls back to <c>UnityEngine.Random</c>, which keeps editor tools
        /// and any non-run caller working unchanged.
        /// </param>
        /// <param name="cardsSinceRare">
        /// Non-rare cards offered since the last rare — pass <c>RunState.Current.CardsSinceRare</c>
        /// and report the result back with <c>RunState.NoteRewardOffer</c>.
        /// </param>
        /// <param name="config">Weights and count to draw with; null = <see cref="Rewards"/>.</param>
        /// <param name="guaranteeRare">Swap the last pick for a Rare when the draw found none (a maxed-meter win).</param>
        /// <param name="extraChoices">Cards added on top of the count, e.g. from <c>ExtraCardRewardChoicesPassive</c> allies.</param>
        /// <param name="rareBonus">Rare weight added on top of the pity weight, e.g. <see cref="RewardConfig.RareBonusForCrowd"/>; the sum never drops below 0.</param>
        public List<CardData> GenerateRewardOffer(
            OriginType origin,
            int? count = null,
            CardType? typeFilter = null,
            System.Random rng = null,
            int cardsSinceRare = 0,
            RewardConfig config = null,
            bool guaranteeRare = false,
            int extraChoices = 0,
            float rareBonus = 0f
        )
        {
            config ??= Rewards;
            int offerCount = (count ?? config.DefaultOfferCount) + Mathf.Max(0, extraChoices);
            string originTag = origin.ToString().ToLower();

            // Build the candidate pool ─────────────────────────────────────────────────
            List<CardData> candidates = new List<CardData>();

            bool includePolicy = typeFilter == null || typeFilter == CardType.Policy;
            bool includePressure = typeFilter == null || typeFilter == CardType.Pressure;
            bool includeRhetoric = typeFilter == null || typeFilter == CardType.Rhetoric;

            foreach (CardData card in GetAll())
            {
                if (card == null)
                    continue;
                if (card.IsStarterCard)
                    continue;
                if (card.IsUpgraded)
                    continue; // offer base version only
                if (card.IsGeneratedOnly)
                    continue; // battle-generated token — never in acquisition pools
                if (!card.CanUpgrade && !card.IsJunk)
                    continue; // no upgrade authored — not finished, so not offered
                if (!Unlocks.UnlockRules.IsAvailableThisRun(card))
                    continue; // locked: not unlocked when this run started

                switch (card.CardType)
                {
                    case CardType.Policy:
                        if (includePolicy && !IsOtherOriginsCard(card, origin))
                            candidates.Add(card);
                        break;

                    case CardType.Pressure:
                        if (
                            includePressure && (card.HasTag(originTag) || card.HasTag(UniversalTag))
                        )
                            candidates.Add(card);
                        break;

                    case CardType.Rhetoric:
                        if (
                            includeRhetoric && (card.HasTag(originTag) || card.HasTag(UniversalTag))
                        )
                            candidates.Add(card);
                        break;
                }
            }

            if (candidates.Count == 0)
                return new List<CardData>();

            // Split into rarity buckets ────────────────────────────────────────────────
            var basicBucket = candidates.Where(c => c.Rarity == CardRarity.Basic).ToList();
            var enhancedBucket = candidates.Where(c => c.Rarity == CardRarity.Enhanced).ToList();
            var rareBucket = candidates.Where(c => c.Rarity == CardRarity.Rare).ToList();

            var result = new List<CardData>(offerCount);

            for (int i = 0; i < offerCount; i++)
            {
                if (basicBucket.Count == 0 && enhancedBucket.Count == 0 && rareBucket.Count == 0)
                    break; // pool exhausted

                // Weighted pick among non-empty buckets
                List<CardData> bucket = PickWeightedBucket(
                    basicBucket,
                    config.BasicWeight,
                    enhancedBucket,
                    config.EnhancedWeight,
                    rareBucket,
                    Mathf.Max(0f, config.RareWeightWithPity(cardsSinceRare) + rareBonus),
                    rng
                );

                if (bucket == null || bucket.Count == 0)
                    break;

                int idx = NextIndex(rng, bucket.Count);
                var pick = bucket[idx];
                bucket.RemoveAt(idx); // prevent duplicates

                result.Add(pick);
            }

            if (
                guaranteeRare
                && rareBucket.Count > 0
                && !result.Exists(c => c.Rarity == CardRarity.Rare)
            )
            {
                var rare = rareBucket[NextIndex(rng, rareBucket.Count)];
                if (result.Count == 0)
                    result.Add(rare);
                else
                    result[result.Count - 1] = rare;
            }

            return result;
        }

        /// <summary>
        /// Returns one of the three rarity buckets using weighted random selection.
        /// Buckets with zero remaining cards are excluded from selection.
        /// Returns <c>null</c> if all buckets are empty.
        /// </summary>
        /// <summary>Index in [0, count) from <paramref name="rng"/>, or Unity's stream when null.</summary>
        private static int NextIndex(System.Random rng, int count) =>
            rng?.Next(count) ?? UnityEngine.Random.Range(0, count);

        /// <summary>Float in [0, max) from <paramref name="rng"/>, or Unity's stream when null.</summary>
        private static float NextFloat(System.Random rng, float max) =>
            rng != null ? (float)(rng.NextDouble() * max) : UnityEngine.Random.Range(0f, max);

        private static List<CardData> PickWeightedBucket(
            List<CardData> basic,
            float wBasic,
            List<CardData> enhanced,
            float wEnhanced,
            List<CardData> rare,
            float wRare,
            System.Random rng = null
        )
        {
            float total = 0f;
            if (basic.Count > 0)
                total += wBasic;
            if (enhanced.Count > 0)
                total += wEnhanced;
            if (rare.Count > 0)
                total += wRare;
            if (total <= 0f)
                return null;

            float roll = NextFloat(rng, total);
            float cursor = 0f;

            if (basic.Count > 0)
            {
                cursor += wBasic;
                if (roll < cursor)
                    return basic;
            }
            if (enhanced.Count > 0)
            {
                cursor += wEnhanced;
                if (roll < cursor)
                    return enhanced;
            }
            return rare.Count > 0 ? rare : null;
        }

        #endregion
    }
}
