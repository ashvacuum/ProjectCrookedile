using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Cards;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>A purchasable item in a campaign shop. Its outcomes run after the price is paid.</summary>
    [Serializable]
    [InlineProperty]
    public class ShopOffer
    {
        [Tooltip("Stable key within this shop, used to remember that the offer was bought.")]
        [SerializeField]
        private string _id;

        [Tooltip("Offer name shown on the shop button.")]
        [SerializeField]
        private string _displayName;

        [Tooltip("Funds required to buy this offer.")]
        [Min(1)]
        [SerializeField]
        private int _price = 25_000;

        [Tooltip("Short explanation shown under the offer name.")]
        [TextArea(1, 3)]
        [SerializeField]
        private string _description;

        [Tooltip("Effects granted after the price is paid. A purchase may open the campaign card picker.")]
        [SerializeReference]
        [SerializeField]
        private List<RunOutcome> _outcomes = new List<RunOutcome>();

        public string Id => _id;
        public string DisplayName => _displayName;
        public int Price => _price;
        public string Description => _description;
        public IReadOnlyList<RunOutcome> Outcomes => _outcomes;

        public bool CanApply(RunState state)
        {
            if (state == null || _outcomes == null || _outcomes.Count == 0)
                return false;
            foreach (RunOutcome outcome in _outcomes)
                if (outcome == null || !outcome.CanApply(state))
                    return false;
            return true;
        }

        public void Apply(RunState state)
        {
            if (state == null || _outcomes == null)
                return;
            foreach (RunOutcome outcome in _outcomes)
                outcome?.Apply(state);
        }
    }

    /// <summary>A price for each rarity, so a shop's stock is priced by what it rolled.</summary>
    [Serializable]
    [InlineProperty]
    public class RarityPrices
    {
        [Tooltip("Funds for a Basic item.")]
        [Min(1)]
        [SerializeField]
        private int _basic = 30_000;

        [Tooltip("Funds for an Enhanced item.")]
        [Min(1)]
        [SerializeField]
        private int _enhanced = 50_000;

        [Tooltip("Funds for a Rare item.")]
        [Min(1)]
        [SerializeField]
        private int _rare = 70_000;

        [Tooltip("Funds for a Hidden Rare item.")]
        [Min(1)]
        [SerializeField]
        private int _hiddenRare = 120_000;

        public RarityPrices() { }

        public RarityPrices(int basic, int enhanced, int rare, int hiddenRare)
        {
            _basic = basic;
            _enhanced = enhanced;
            _rare = rare;
            _hiddenRare = hiddenRare;
        }

        public int For(CardRarity rarity) =>
            rarity switch
            {
                CardRarity.HiddenRare => _hiddenRare,
                CardRarity.Rare => _rare,
                CardRarity.Enhanced => _enhanced,
                _ => _basic,
            };
    }

    /// <summary>
    /// The card ukay-ukay: a stock of random cards rolled when the shop is entered, each priced by
    /// rarity and sold once. A shop with only this section is a standalone card shop.
    /// </summary>
    [Serializable]
    public class CardStall
    {
        [Tooltip("Cards rolled into the stall on entry. Drawn like a battle reward, for this run's origin, without duplicates.")]
        [Min(1)]
        [SerializeField]
        private int _stock = 6;

        [Tooltip("What each card costs, by its rarity.")]
        [SerializeField]
        private RarityPrices _prices = new RarityPrices(30_000, 50_000, 70_000, 120_000);

        [Tooltip("Unsellable starter cards shuffled in among the stock, so the player rifles through the crate to find what's for sale.")]
        [Min(0)]
        [SerializeField]
        private int _filler = 34;

        [Tooltip("Bins the crate is split across, left to right. The player sees one at a time and rifles from bin to bin.")]
        [Min(1)]
        [SerializeField]
        private int _bins = 8;

        public int Bins => _bins;

        /// <summary>
        /// The crate as shown: the stall's slots and its filler shuffled together, left to right
        /// across its bins. Slot is the index into <see cref="RunState.ShopCards"/>, or -1 for filler.
        /// A sold slot keeps its place with a null card, so the bins keep their contents. The filler and order are
        /// cosmetic, from a stream seeded by the run and shop rather than the run's RNG: they never
        /// shift later draws, and a resumed shop shows the same crate without saving it.
        /// </summary>
        public List<(CardData card, int slot)> Crate(RunState state, string shopId)
        {
            var rng = new System.Random(unchecked(state.Seed * 31 + StableHash(shopId)));
            var crate = new List<(CardData card, int slot)>();
            for (int i = 0; i < state.ShopCards.Count; i++)
                crate.Add((state.ShopCards[i], i));

            var starters =
                CardDatabase.Shared?.GetAll().Where(c => c != null && c.IsStarterCard && !c.IsUpgraded).ToList()
                ?? new List<CardData>();
            for (int i = 0; i < _filler && starters.Count > 0; i++)
                crate.Add((starters[rng.Next(starters.Count)], -1));

            for (int i = crate.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (crate[i], crate[j]) = (crate[j], crate[i]);
            }
            return crate;
        }

        // string.GetHashCode isn't guaranteed stable across runtimes; this is (FNV-1a).
        private static int StableHash(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in text ?? string.Empty)
                    hash = (hash ^ c) * 16777619;
                return (int)hash;
            }
        }

        public int PriceOf(CardData card) => card != null ? _prices.For(card.Rarity) : 0;

        /// <summary>Rolls the stall's stock from the run's stream, so a replayed seed stocks the same cards.</summary>
        public List<CardData> Roll(RunState state) =>
            CardDatabase.Shared?.GenerateRewardOffer(state.Origin, _stock, rng: state.Rng)
            ?? new List<CardData>();
    }

    /// <summary>
    /// The ally hiring board: allies from the Shop pool rolled on entry, each priced by rarity.
    /// The player hires one, which closes the board. A shop with only this section is a
    /// standalone hiring location.
    /// </summary>
    [Serializable]
    public class AllyCounter
    {
        // ponytail: too few allies are authored for shops to fill a board, so generic elite allies stand in. Drop Elite
        // once the Shop pool can.
        private static readonly AllyPool[] Pools = { AllyPool.Shop, AllyPool.Elite };

        [Tooltip("Allies offered on entry: generic ones (no class) from the Shop and Elite pools, minus allies the run already has.")]
        [Min(1)]
        [SerializeField]
        private int _choices = 3;

        [Tooltip("What each ally costs, by its rarity.")]
        [SerializeField]
        private RarityPrices _prices = new RarityPrices(120_000, 150_000, 190_000, 250_000);

        public int PriceOf(AllyData ally) => ally != null ? _prices.For(ally.Rarity) : 0;

        /// <summary>True for an ally a shop can offer: generic (no class) and in one of its pools.</summary>
        public static bool CanOffer(AllyData ally) =>
            ally != null && !ally.Origin.HasValue && System.Array.IndexOf(Pools, ally.Pool) >= 0;

        /// <summary>Rolls the board from the run's stream. Fewer than asked when the pools run short.</summary>
        public List<AllyData> Roll(RunState state) =>
            AllyDatabase.Shared?.Draw(null, _choices, state.Allies, state.Rng, Pools) ?? new List<AllyData>();
    }

    /// <summary>The shredder: removes one chosen deck card for a flat price, once per visit.</summary>
    [Serializable]
    public class Shredder
    {
        [Tooltip("Funds to remove one card.")]
        [Min(1)]
        [SerializeField]
        private int _price = 80_000;

        public int Price => _price;
    }

    /// <summary>
    /// A campaign map location with limited stock. Each section (card stall, ally counter,
    /// shredder) is optional, so one asset can be a full market or a single-purpose shop.
    /// Authored offers are one-off services. Funds, rolled stock and sold items survive saves; each new visit
    /// restocks everything.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Campaign/Shop Encounter", fileName = "New Shop")]
    public class ShopEncounterData : EncounterData
    {
        [Tooltip("The vendor or cooperative's introduction shown above its stock.")]
        [TextArea(3, 6)]
        [SerializeField]
        private string _body;

        [Tooltip("Random cards for sale. Leave empty for a shop that sells no cards.")]
        [SerializeReference]
        [SerializeField]
        private CardStall _cardStall;

        [Tooltip("Allies for hire. Leave empty for a shop that hires no allies.")]
        [SerializeReference]
        [SerializeField]
        private AllyCounter _allyCounter;

        [Tooltip("Paid card removal. Leave empty for a shop that removes no cards.")]
        [SerializeReference]
        [SerializeField]
        private Shredder _shredder;

        [Tooltip("One-off services with authored effects. Each can be purchased once per visit.")]
        [ListDrawerSettings(ShowFoldout = true, ListElementLabelName = nameof(ShopOffer.DisplayName))]
        [SerializeField]
        private List<ShopOffer> _offers = new List<ShopOffer>();

        public string Body => _body;
        public CardStall CardStall => _cardStall;
        public AllyCounter AllyCounter => _allyCounter;
        public Shredder Shredder => _shredder;
        public IReadOnlyList<ShopOffer> Offers => _offers;

        /// <summary>True when the shop has something to sell at all.</summary>
        public bool HasStock =>
            _cardStall != null || _allyCounter != null || _shredder != null || _offers.Count > 0;

        public string SoldFlag(ShopOffer offer) => $"shop.sold.{ID}.{offer?.Id}";

        /// <summary>Set once the shredder has been used on this visit.</summary>
        public string ShreddedFlag => $"shop.shredded.{ID}";
    }
}
