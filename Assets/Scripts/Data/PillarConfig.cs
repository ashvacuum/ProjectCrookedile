using System;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Cards;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>One of a class's three pillars (docs/core-design.md §7): its cards, and what makes a deck built on it work.</summary>
    [Serializable]
    public class Pillar
    {
        [Tooltip("The pillar's name, as the class docs have it.")]
        [SerializeField]
        private string _name;

        [Tooltip("The class it belongs to.")]
        [SerializeField]
        private OriginType _origin;

        [Tooltip("The cards that define it. Offered before its other cards.")]
        [SerializeField]
        private List<CardData> _keyCards = new List<CardData>();

        [Tooltip("The allies that pay it off.")]
        [SerializeField]
        private List<AllyData> _keyAllies = new List<AllyData>();

        [Tooltip("Every card in the pillar, key cards and bridges included. They count toward which pillar a deck leans on.")]
        [SerializeField]
        private List<CardData> _cards = new List<CardData>();

        public string Name => _name;
        public OriginType Origin => _origin;
        public IReadOnlyList<CardData> KeyCards => _keyCards;
        public IReadOnlyList<AllyData> KeyAllies => _keyAllies;
        public IReadOnlyList<CardData> Cards => _cards;

        /// <summary>How far a run leans on this pillar: its drafted cards by rarity, and its allies.</summary>
        public int WeightIn(RunState run)
        {
            // By ID: an upgraded card is an instance of its own.
            var ids = new HashSet<string>(_cards.Where(card => card != null).Select(card => card.ID));
            return run.Deck.Where(card => card != null && !card.IsStarterCard && ids.Contains(card.ID))
                    .Sum(card => 1 + (int)card.Rarity)
                + run.Allies.Count(_keyAllies.Contains) * ALLY_WEIGHT;
        }

        private const int ALLY_WEIGHT = 3;
    }

    /// <summary>
    /// The pillars of every class. Rewards that should fit the player's build ask <see cref="LeadingIn"/>. Loaded from
    /// Resources/PillarConfig; null when the asset is missing.
    /// </summary>
    [CreateAssetMenu(menuName = "Crookedile/Campaign/Pillar Config", fileName = "PillarConfig")]
    public class PillarConfig : ScriptableObject
    {
        [ListDrawerSettings(ListElementLabelName = "Name")]
        [SerializeField]
        private List<Pillar> _pillars = new List<Pillar>();

        public IReadOnlyList<Pillar> Pillars => _pillars;

        /// <summary>
        /// The pillars of its class a run leans on most: one for a deck with a build, several while they tie, and all
        /// of them for a deck with no build yet, so what is offered lets the player pick one.
        /// </summary>
        public List<Pillar> LeadingIn(RunState run)
        {
            if (run == null)
                return new List<Pillar>();
            var own = _pillars.Where(pillar => pillar.Origin == run.Origin).ToList();
            int most = own.Count > 0 ? own.Max(pillar => pillar.WeightIn(run)) : 0;
            return own.Where(pillar => pillar.WeightIn(run) == most).ToList();
        }

        private const string ResourcePath = "PillarConfig";
        private static PillarConfig _cached;

        public static PillarConfig Current
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<PillarConfig>(ResourcePath);
                return _cached;
            }
        }
    }
}
