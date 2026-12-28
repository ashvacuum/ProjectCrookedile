using Crookedile.Data;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Cards
{
    /// <summary>
    /// Tunable configuration for a battle's rewards: the Funds it pays, and the card offer's rarity
    /// weights, offer count and rare pity timer. <c>CardDatabase</c> reads the one assigned to it. The Database window's Checks tab
    /// validates the weights are usable.
    ///
    /// Create via: Assets → Create → Crookedile → Cards → Reward Config
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Cards/Reward Config", fileName = "RewardConfig")]
    public class RewardConfig : ScriptableObject
    {
        // Weights are relative, so the authored numbers say nothing on their own — 70/25/5 and
        // 700/250/50 are the same config. The share line is what you actually tune against.
        // On the field rather than the class: Odin resolves @Method() against the instance here.
        [InfoBox("@ShareSummary()", InfoMessageType.None, VisibleIf = nameof(IsValid))]
        [InfoBox(
            "Every weight is 0 — no card can be offered at all.",
            InfoMessageType.Error,
            VisibleIf = "@!IsValid"
        )]
        [Header("Rarity weights (relative)")]
        [Min(0f)]
        [SerializeField]
        private float _basicWeight = 70f;

        [Min(0f)]
        [SerializeField]
        private float _enhancedWeight = 25f;

        [Min(0f)]
        [SerializeField]
        private float _rareWeight = 5f;

        [Min(0f)]
        [Tooltip(
            "Hidden Rares, a class's run-defining cards. Neither pity nor the crowd bonus raises it. At 0.2, about "
                + "1 full run in 10 is offered one. 0 = never."
        )]
        [SerializeField]
        private float _hiddenRareWeight;

        [Header("Offer")]
        [Min(1)]
        [Tooltip("How many cards to offer per reward screen.")]
        [SerializeField]
        private int _defaultOfferCount = 3;

        [Header("Funds")]
        [Min(0)]
        [Tooltip("Funds a battle rewarded from this tier pays, claimed on the reward screen.")]
        [SerializeField]
        private int _funds;

        [Header("Rare pity")]
        [Min(0f)]
        [Tooltip(
            "Rare weight added for every non-rare card offered since the last rare appeared. Resets when a "
                + "reward offer shows a rare. 0 turns the pity timer off."
        )]
        [SerializeField]
        private float _rarePityStep = 1f;

        [Header("Winning well (crowd stats)")]
        [Min(0f)]
        [Tooltip("Rare weight added for each enemy converted in the battle.")]
        [SerializeField]
        private float _rareWeightPerConvert = 3f;

        [Min(0f)]
        [Tooltip(
            "Rare weight taken away for each enemy still Hostile when the battle ends. The rare weight "
                + "never drops below 0."
        )]
        [SerializeField]
        private float _rareWeightPerHostileLeft = 2f;

        [Min(0)]
        [Tooltip("Converting at least this many enemies adds one card to the offer. 0 = never.")]
        [SerializeField]
        private int _bonusChoiceAtConverts = 2;

        public float BasicWeight => _basicWeight;
        public float EnhancedWeight => _enhancedWeight;
        public float RareWeight => _rareWeight;
        public float HiddenRareWeight => _hiddenRareWeight;
        public int DefaultOfferCount => _defaultOfferCount;
        public int Funds => _funds;

        /// <summary>Rare weight once <paramref name="cardsSinceRare"/> non-rare offers have gone by.</summary>
        public float RareWeightWithPity(int cardsSinceRare) =>
            _rareWeight + _rarePityStep * System.Math.Max(0, cardsSinceRare);

        /// <summary>
        /// Rare weight a win's crowd adds (negative when hostiles outweigh conversions). Applied on
        /// top of <see cref="RareWeightWithPity"/>; the sum is floored at 0 where it's drawn.
        /// </summary>
        public float RareBonusForCrowd(int converted, int hostilesRemaining) =>
            _rareWeightPerConvert * System.Math.Max(0, converted)
            - _rareWeightPerHostileLeft * System.Math.Max(0, hostilesRemaining);

        /// <summary>Extra cards a win's conversions add to the offer.</summary>
        public int BonusChoicesForCrowd(int converted) =>
            _bonusChoiceAtConverts > 0 && converted >= _bonusChoiceAtConverts ? 1 : 0;

        /// <summary>Relative draw weight for a rarity bucket.</summary>
        public float WeightFor(CardRarity rarity) =>
            rarity switch
            {
                CardRarity.Basic => _basicWeight,
                CardRarity.Enhanced => _enhancedWeight,
                CardRarity.Rare => _rareWeight,
                CardRarity.HiddenRare => _hiddenRareWeight,
                _ => 0f,
            };

        /// <summary>True if the weights can produce a draw and the offer count is sane.</summary>
        public bool IsValid =>
            TotalWeight > 0f && _defaultOfferCount >= 1;

        private float TotalWeight => _basicWeight + _enhancedWeight + _rareWeight + _hiddenRareWeight;

        /// <summary>The weights as the percentages they actually resolve to.</summary>
        private string ShareSummary()
        {
            float total = TotalWeight;
            if (total <= 0f)
                return "";
            string Share(float weight) => $"{100f * weight / total:0.##}%";
            return $"Basic {Share(_basicWeight)}   "
                + $"Enhanced {Share(_enhancedWeight)}   "
                + $"Rare {Share(_rareWeight)}   "
                + $"Hidden Rare {Share(_hiddenRareWeight)}";
        }
    }
}
