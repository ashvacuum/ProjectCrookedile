using System.Collections.Generic;
using System.Linq;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;

namespace Crookedile.Data
{
    /// <summary>
    /// Playing dirty. It pays at once, and what it costs later is the Scandals it leaves in the deck: how many the
    /// player carries is how notorious they are, and nothing else tracks it.
    /// </summary>
    public partial class RunState
    {
        // Dirty moves done today, by name. Cleared each night.
        private readonly HashSet<string> _dirtyMovesToday = new HashSet<string>();

        /// <summary>How many Scandals the deck holds, hidden and broken.</summary>
        public int ScandalCount => Deck.Count(card => card != null && card.CardType == CardType.Scandal);

        /// <summary>How many Scandals someone could still sell: a story that has broken is worth nothing to a blackmailer.</summary>
        public int HiddenScandalCount => Deck.Count(card => card != null && card.IsHiddenScandal);

        /// <summary>The cards of the pillar the deck leans on; of every pillar that ties for it while it has no clear build.</summary>
        public HashSet<CardData> BuildCards =>
            PillarConfig.Current == null
                ? new HashSet<CardData>()
                : new HashSet<CardData>(PillarConfig.Current.LeadingIn(this).SelectMany(pillar => pillar.Cards));

        public bool PlayedDirtyToday(DirtyMove move) => move != null && _dirtyMovesToday.Contains(move.Name);

        /// <summary>Whether the player is among voters, can pay for a dirty move and hasn't done it today.</summary>
        public bool CanPlayDirty(DirtyMove move) =>
            move != null
            && PollDistricts().Contains(CurrentDistrict)
            && Funds >= move.Price
            && !PlayedDirtyToday(move);

        /// <summary>Pays for a dirty move and does it in the district the player is in. False when it can't be done.</summary>
        public bool TryPlayDirty(DirtyMove move)
        {
            if (!CanPlayDirty(move))
                return false;
            Pay(move.Price);
            _dirtyMovesToday.Add(move.Name);
            AddToRunCounter(Save.ProfileCounters.DirtyMoves);
            foreach (var outcome in move.Outcomes)
                outcome?.Apply(this);
            return true;
        }

        /// <summary>Debates the player has fixed and not skipped yet.</summary>
        public int FixedDebates { get; private set; }

        public void FixDebates(int count) => FixedDebates += count;

        /// <summary>Whether a fixed debate can stand in for this fight. A boss can't be bought.</summary>
        public bool CanSkip(BattleEncounterData debate) => debate != null && !debate.IsBoss && FixedDebates > 0;

        /// <summary>
        /// Wins a debate without holding it: the district's Poll Rating moves as for any win, and its card reward is
        /// offered at its base tier. It pays no Funds and brings no ally, and doesn't count as a battle fought or won,
        /// which the profile's unlocks read.
        /// </summary>
        public void SkipDebate(BattleEncounterData debate)
        {
            if (!CanSkip(debate))
                return;
            FixedDebates--;
            SettleDebate(debate, won: true);

            var offer = CardDatabase.Shared?.GenerateRewardOffer(
                Origin,
                rng: Rng,
                cardsSinceRare: CardsSinceRare,
                config: debate.RewardOverride != null ? debate.RewardOverride : null,
                extraChoices: ExtraCardRewardChoicesPassive.Total(Allies),
                buildFor: this
            );
            NoteRewardOffer(offer);
            RequestCardChoice("Choose a card to add", offer, CardChoiceKind.Gain);
        }

        /// <summary>Sets trolls on a district for this many more mornings, on top of any still to come.</summary>
        public void StartTrollFarm(DistrictData district, int mornings)
        {
            if (district == null || mornings <= 0)
                return;
            var standing = StandingIn(district);
            standing.TrollFarmMornings += mornings;
            _standings[district.name] = standing;
        }

        // Each running troll farm posts overnight: the last thing a night does to a rating, so none of it fades by morning.
        private void RunTrollFarms(OutreachConfig config)
        {
            foreach (var name in new List<string>(_standings.Keys))
            {
                var standing = _standings[name];
                if (standing.TrollFarmMornings <= 0)
                    continue;
                standing.TrollFarmMornings--;
                standing.BoughtPollRating += config.TrollFarmPollRating;
                SetStanding(name, standing, PollChangeReason.TrollFarm);
            }
        }
    }
}
