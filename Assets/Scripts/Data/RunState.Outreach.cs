using System.Collections.Generic;
using Crookedile.Data.Campaign;
using UnityEngine;

namespace Crookedile.Data
{
    /// <summary>How well the player understands a district, lowest first.</summary>
    public enum Familiarity
    {
        Unknown,
        Acquainted,
        Established,
        Trusted,
    }

    /// <summary>How much a Favor is worth to the patron who calls it in.</summary>
    public enum FavorWeight
    {
        Small,
        Big,
        Family,
    }

    /// <summary>One district's standing with the player. A district never touched reads as all zero.</summary>
    public struct DistrictStanding
    {
        /// <summary>Poll Rating from clean outreach and debate wins. Never decays on its own.</summary>
        public int EarnedPollRating;

        /// <summary>Poll Rating paid for by dirty outreach. Decays once the payments stop.</summary>
        public int BoughtPollRating;

        public Familiarity Familiarity;

        /// <summary>The district's Poll Rating, the main input to starting Opinion there.</summary>
        public int PollRating => EarnedPollRating + BoughtPollRating;
    }

    /// <summary>One debt in the Utang na Loob ledger, owed until paid or refused.</summary>
    public sealed class Favor
    {
        public readonly string Patron;

        /// <summary>The district whose Poll Rating the patron takes if the Favor is refused, by asset name.</summary>
        public readonly string DistrictName;

        public readonly FavorWeight Weight;

        /// <summary>The event the patron opens when calling the Favor in. Null: this patron never collects.</summary>
        public readonly EventEncounterData CallIn;

        public Favor(string patron, string districtName, FavorWeight weight, EventEncounterData callIn = null)
        {
            Patron = patron;
            DistrictName = districtName;
            Weight = weight;
            CallIn = callIn;
        }
    }

    /// <summary>Regional outreach: each district's Poll Rating and Familiarity, and the Favor ledger.</summary>
    public partial class RunState
    {
        // Keyed by district asset name, as the save stores districts; a missing key is an untouched district.
        private readonly Dictionary<string, DistrictStanding> _standings =
            new Dictionary<string, DistrictStanding>();

        private readonly List<Favor> _favors = new List<Favor>();

        // Districts an encounter took the player to today, by asset name. Cleared each night.
        private readonly HashSet<string> _districtsVisitedToday = new HashSet<string>();

        /// <summary>The Favor ledger, oldest first.</summary>
        public IReadOnlyList<Favor> Favors => _favors;

        /// <summary>The Favor whose call-in event is open, waiting to be paid or refused. Null otherwise.</summary>
        public Favor CalledFavor { get; private set; }

        public DistrictStanding StandingIn(DistrictData district) =>
            district != null && _standings.TryGetValue(district.name, out var standing)
                ? standing
                : default;

        /// <summary>Changes a district's earned Poll Rating, which never drops below 0.</summary>
        public void AdjustEarnedPollRating(DistrictData district, int delta)
        {
            if (district == null)
                return;
            var standing = StandingIn(district);
            standing.EarnedPollRating = Mathf.Max(0, standing.EarnedPollRating + delta);
            _standings[district.name] = standing;
        }

        /// <summary>Changes a district's bought Poll Rating, which never drops below 0.</summary>
        public void AdjustBoughtPollRating(DistrictData district, int delta)
        {
            if (district == null)
                return;
            var standing = StandingIn(district);
            standing.BoughtPollRating = Mathf.Max(0, standing.BoughtPollRating + delta);
            _standings[district.name] = standing;
        }

        /// <summary>Raises a district's Familiarity by whole tiers, stopping at Trusted. It never falls.</summary>
        public void RaiseFamiliarity(DistrictData district, int tiers = 1)
        {
            if (district == null || tiers <= 0)
                return;
            var standing = StandingIn(district);
            standing.Familiarity = (Familiarity)
                Mathf.Min((int)standing.Familiarity + tiers, (int)Familiarity.Trusted);
            _standings[district.name] = standing;
        }

        public void AddFavor(Favor favor)
        {
            if (favor != null)
                _favors.Add(favor);
        }

        /// <summary>Clears a Favor from the ledger, paid or refused. False when it was not there.</summary>
        public bool RemoveFavor(Favor favor) => _favors.Remove(favor);

        /// <summary>
        /// A morning roll: with the configured chance, the weightiest Favor that has a call-in (oldest first among
        /// equals) comes due, and its event becomes the next encounter. Draws from the run's stream only while
        /// such a Favor is owed.
        /// </summary>
        private void CallInAFavor(OutreachConfig config)
        {
            if (CalledFavor != null || Rng == null || NextEncounter != null)
                return;
            Favor due = null;
            foreach (var favor in _favors)
                if (favor.CallIn != null && (due == null || favor.Weight > due.Weight))
                    due = favor;
            if (due == null || Rng.NextDouble() >= config.FavorCallInChance)
                return;
            CalledFavor = due;
            SetNextEncounter(due.CallIn);
        }

        /// <summary>The patron got what they asked for: the called Favor leaves the ledger.</summary>
        public void PayCalledFavor()
        {
            RemoveFavor(CalledFavor);
            CalledFavor = null;
        }

        /// <summary>The patron goes balimbing: the called Favor leaves the ledger, and the patron's district Poll Rating with it.</summary>
        public void RefuseCalledFavor()
        {
            if (CalledFavor == null)
                return;
            LosePollRating(
                CalledFavor.DistrictName,
                OutreachConfig.Current.PollRatingLostOnRefusal.For(CalledFavor.Weight)
            );
            PayCalledFavor();
        }

        // A battle with no district of its own is fought where the player stands.
        private DistrictData DistrictOf(BattleEncounterData encounter) => encounter?.District ?? CurrentDistrict;

        /// <summary>
        /// A campaign battle's starting Opinion: the authored start plus what the district's Poll Rating adds, capped
        /// per tier, and always short of the win line.
        /// </summary>
        // ponytail: Poll Rating adds linearly up to the cap. If the spec's diminishing returns matter below the cap,
        // shape the bonus here.
        public int StartingOpinion(BattleEncounterData encounter, int authored, int maxOpinion)
        {
            var config = OutreachConfig.Current;
            int bonus = Mathf.Min(
                Mathf.FloorToInt(StandingIn(DistrictOf(encounter)).PollRating * config.OpinionPerPollRating),
                config.StartingOpinionCap.For(encounter)
            );
            return Mathf.Clamp(authored + bonus, 0, Mathf.Max(0, maxOpinion - 1));
        }

        /// <summary>A finished campaign debate moves its district's Poll Rating: up for a win, down for a loss.</summary>
        public void SettleDebate(BattleEncounterData encounter, bool won)
        {
            var config = OutreachConfig.Current;
            var district = DistrictOf(encounter);
            if (won)
                AdjustEarnedPollRating(district, config.PollRatingForWin.For(encounter));
            else
                LosePollRating(district, config.PollRatingForLoss.For(encounter));
        }

        public bool VisitedToday(DistrictData district) =>
            district != null && _districtsVisitedToday.Contains(district.name);

        private void NoteDistrictVisit(DistrictData district)
        {
            if (district != null)
                _districtsVisitedToday.Add(district.name);
        }

        /// <summary>
        /// The night between two days: each district's machine takes Poll Rating back where the player stayed away,
        /// bought Poll Rating decays everywhere, and the day's upkeep comes out of Funds.
        /// </summary>
        private void RunNight(OutreachConfig config)
        {
            if (Travel != null)
                foreach (var district in Travel.Districts())
                    if (!VisitedToday(district))
                        LosePollRating(district, district.MachinePresence);

            foreach (var name in new List<string>(_standings.Keys))
            {
                var standing = _standings[name];
                standing.BoughtPollRating = Mathf.Max(
                    0,
                    standing.BoughtPollRating - config.BoughtPollRatingDecayPerNight
                );
                _standings[name] = standing;
            }

            AdjustFunds(-config.DailyUpkeep);
            _districtsVisitedToday.Clear();
        }

        // ponytail: the machine takes bought Poll Rating before earned. If neglect should only ever cost earned
        // Poll Rating, swap the order here.
        /// <summary>Takes Poll Rating from the district the player is in, bought first: a snub, a scandal, neglect.</summary>
        public void LosePollRating(DistrictData district, int amount) => LosePollRating(district?.name, amount);

        private void LosePollRating(string districtName, int amount)
        {
            if (
                string.IsNullOrEmpty(districtName)
                || amount <= 0
                || !_standings.TryGetValue(districtName, out var standing)
            )
                return;
            int fromBought = Mathf.Min(amount, standing.BoughtPollRating);
            standing.BoughtPollRating -= fromBought;
            standing.EarnedPollRating = Mathf.Max(0, standing.EarnedPollRating - (amount - fromBought));
            _standings[districtName] = standing;
        }

        private void WriteOutreach(Save.RunSaveData data)
        {
            foreach (var pair in _standings)
                data.Districts.Add(
                    new Save.RunSaveData.DistrictEntry
                    {
                        Name = pair.Key,
                        EarnedPollRating = pair.Value.EarnedPollRating,
                        BoughtPollRating = pair.Value.BoughtPollRating,
                        Familiarity = (int)pair.Value.Familiarity,
                    }
                );
            foreach (var favor in _favors)
                data.Favors.Add(
                    new Save.RunSaveData.FavorEntry
                    {
                        Patron = favor.Patron,
                        DistrictName = favor.DistrictName,
                        Weight = (int)favor.Weight,
                        CallInId = favor.CallIn != null ? favor.CallIn.ID : null,
                    }
                );
            data.CalledFavorIndex = CalledFavor != null ? _favors.IndexOf(CalledFavor) : -1;
            data.DistrictsVisitedToday.AddRange(_districtsVisitedToday);
        }

        private void ReadOutreach(Save.RunSaveData data, Save.SaveContent content)
        {
            foreach (var entry in data.Districts)
                if (!string.IsNullOrEmpty(entry.Name))
                    _standings[entry.Name] = new DistrictStanding
                    {
                        EarnedPollRating = entry.EarnedPollRating,
                        BoughtPollRating = entry.BoughtPollRating,
                        Familiarity = (Familiarity)entry.Familiarity,
                    };
            foreach (var entry in data.Favors)
                _favors.Add(
                    new Favor(
                        entry.Patron,
                        entry.DistrictName,
                        (FavorWeight)entry.Weight,
                        content.Encounter(entry.CallInId) as EventEncounterData
                    )
                );
            if (data.CalledFavorIndex >= 0 && data.CalledFavorIndex < _favors.Count)
                CalledFavor = _favors[data.CalledFavorIndex];
            _districtsVisitedToday.UnionWith(data.DistrictsVisitedToday);
        }
    }
}
