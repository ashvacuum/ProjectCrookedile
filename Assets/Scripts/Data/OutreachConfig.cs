using System;
using System.Collections.Generic;
using Crookedile.Data.Campaign;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>
    /// Regional outreach tuning: what Poll Rating is worth, what moves it, what it costs to raise, and what each night
    /// takes. A district's own Machine Presence lives on its <c>DistrictData</c>.
    ///
    /// Loaded from Resources/OutreachConfig. When the asset is missing, <see cref="Current"/> returns an in-memory
    /// instance with these defaults.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Campaign/Outreach Config", fileName = "OutreachConfig")]
    public class OutreachConfig : ScriptableObject
    {
        /// <summary>One number per battle tier: a standard fight, an elite, a boss.</summary>
        [Serializable]
        public struct ByTier
        {
            [MinValue(0)]
            public int Standard;

            [MinValue(0)]
            public int Elite;

            [MinValue(0)]
            public int Boss;

            public int For(BattleEncounterData encounter) =>
                encounter == null ? Standard
                : encounter.IsBoss ? Boss
                : encounter.IsElite ? Elite
                : Standard;
        }

        /// <summary>One number per Favor weight.</summary>
        [Serializable]
        public struct ByWeight
        {
            [MinValue(0)]
            public int Small;

            [MinValue(0)]
            public int Big;

            [MinValue(0)]
            public int Family;

            public int For(FavorWeight weight) =>
                weight == FavorWeight.Family ? Family
                : weight == FavorWeight.Big ? Big
                : Small;
        }

        [Title("Starting Opinion")]
        [Tooltip(
            "Starting Opinion each point of the district's Poll Rating adds on top of the battle's authored start."
        )]
        [MinValue(0)]
        [SerializeField]
        private float _opinionPerPollRating = 1.5f;

        [Tooltip(
            "Most starting Opinion Poll Rating can add or take, per tier."
        )]
        [SerializeField]
        private ByTier _startingOpinionCap = new ByTier { Standard = 15, Elite = 15, Boss = 15 };

        [Tooltip(
            "How far lost debates, refused Favors and snubs can push a district below 0. Its fights then start that much behind, up to the same caps. Staying away never takes a district below 0."
        )]
        [MaxValue(0)]
        [SerializeField]
        private int _lowestPollRating = -10;

        [Title("Debate results")]
        [Tooltip("Earned Poll Rating a won debate adds in its district, per tier.")]
        [SerializeField]
        private ByTier _pollRatingForWin = new ByTier { Standard = 3, Elite = 5, Boss = 8 };

        [Tooltip("Poll Rating a lost debate costs in its district, per tier, bought Poll Rating first.")]
        [SerializeField]
        private ByTier _pollRatingForLoss = new ByTier { Standard = 3, Elite = 5, Boss = 8 };

        [Title("Spending")]
        [Tooltip("Funds the day's first ad in a district costs. Ads run from anywhere and take no time.")]
        [MinValue(0)]
        [SerializeField]
        private int _adPrice = 20000;

        [Tooltip("Funds each further ad in the same district adds to the price, until the next day.")]
        [MinValue(0)]
        [SerializeField]
        private int _adPriceStep = 10000;

        [Tooltip("Bought Poll Rating an ad adds. It fades every night like any other.")]
        [MinValue(1)]
        [SerializeField]
        private int _adPollRating = 4;

        [Tooltip("Minutes of community work take, in the district the player is in.")]
        [MinValue(1)]
        [SerializeField]
        private int _communityWorkMinutes = 120;

        [Tooltip("Earned Poll Rating community work adds.")]
        [MinValue(1)]
        [SerializeField]
        private int _communityWorkPollRating = 3;

        [Title("Investing in a district")]
        [InfoBox(
            "The day's first community work or won debate, wherever it is, invests in that district: Familiarity up a level, and its next reward. Events raise Familiarity but earn no reward."
        )]
        [Tooltip("Whether winning a debate can be the day's investment. Off: only community work can.")]
        [SerializeField]
        private bool _debateWinsInvest = true;

        [Tooltip("What each district gives for the 1st, 2nd, 3rd... investment there. An empty entry gives nothing.")]
        [SerializeReference]
        [SerializeField]
        private List<RunOutcome> _communityRewards = new List<RunOutcome>
        {
            new OfferCardsOutcome(CardRarity.Enhanced, 3),
            new OfferCardsOutcome(CardRarity.Rare, 3),
            new OfferAlliesOutcome(AllyPool.Elite, 3),
        };

        [Title("Playing dirty")]
        [Tooltip(
            "What the player can do from the map in the district they are in, each once a day. They pay at once and leave a Scandal in the deck."
        )]
        [SerializeField]
        private List<DirtyMove> _dirtyMoves = new List<DirtyMove>();

        [Tooltip("Bought Poll Rating a running troll farm adds in its district every morning. It fades like any other.")]
        [MinValue(1)]
        [SerializeField]
        private int _trollFarmPollRating = 3;

        [Title("Shakedowns")]
        [Tooltip("Who takes advantage of a candidate with Scandals, and where they wait. At most one stops the player a day.")]
        [SerializeField]
        private List<Shakedown> _shakedowns = new List<Shakedown>();

        [Tooltip(
            "Chance that someone is waiting at a place that has a shakedown, by Scandals carried: the first entry is for one Scandal, the last for that many or more."
        )]
        [SerializeField]
        private List<float> _shakedownChances = new List<float> { 0.2f, 0.4f, 0.6f };

        [Tooltip(
            "Days a story that breaks stays in the news. A Breaking News card is in the deck from the day it breaks and leaves on the morning this many days later. 0 = for the rest of the run."
        )]
        [MinValue(0)]
        [SerializeField]
        private int _storyDays = 3;

        [Title("Favors")]
        [Tooltip(
            "Chance each morning that a patron calls in a Favor, when one with a call-in is owed. The weightiest Favor comes due first."
        )]
        [Range(0f, 1f)]
        [SerializeField]
        private float _favorCallInChance = 0.35f;

        [Tooltip("Poll Rating a refused patron takes from their district when they go balimbing, per Favor weight.")]
        [SerializeField]
        private ByWeight _pollRatingLostOnRefusal = new ByWeight { Small = 4, Big = 8, Family = 15 };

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

        public float OpinionPerPollRating => _opinionPerPollRating;
        public ByTier StartingOpinionCap => _startingOpinionCap;
        public int LowestPollRating => _lowestPollRating;
        public ByTier PollRatingForWin => _pollRatingForWin;
        public ByTier PollRatingForLoss => _pollRatingForLoss;
        public int AdPrice => _adPrice;
        public int AdPriceStep => _adPriceStep;
        public int AdPollRating => _adPollRating;
        public int CommunityWorkMinutes => _communityWorkMinutes;
        public int CommunityWorkPollRating => _communityWorkPollRating;

        public bool DebateWinsInvest => _debateWinsInvest;

        /// <summary>What each district gives for its 1st, 2nd, 3rd... investment. A null entry gives nothing.</summary>
        public IReadOnlyList<RunOutcome> CommunityRewards => _communityRewards;

        public IReadOnlyList<DirtyMove> DirtyMoves => _dirtyMoves;
        public int TrollFarmPollRating => _trollFarmPollRating;

        public IReadOnlyList<Shakedown> Shakedowns => _shakedowns;

        /// <summary>Chance of being held up at a place that has a shakedown. 0 without a Scandal.</summary>
        public float ShakedownChance(int scandals) =>
            scandals <= 0 || _shakedownChances.Count == 0
                ? 0f
                : _shakedownChances[Mathf.Min(scandals, _shakedownChances.Count) - 1];

        /// <summary>Days a Breaking News card stays in the deck; 0 = for the rest of the run.</summary>
        public int StoryDays => _storyDays;

        public float FavorCallInChance => _favorCallInChance;
        public ByWeight PollRatingLostOnRefusal => _pollRatingLostOnRefusal;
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
