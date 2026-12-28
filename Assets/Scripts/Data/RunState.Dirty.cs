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

        /// <summary>How many Scandals the deck holds.</summary>
        public int ScandalCount => Deck.Count(card => card != null && card.CardType == CardType.Scandal);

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
