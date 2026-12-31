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

    /// <summary>Why a district's Poll Rating moved. Saved by number, so new reasons go at the end.</summary>
    public enum PollChangeReason
    {
        Debate,
        Event,
        Favor,

        /// <summary>The local machine took it back on a night the player hadn't visited that day.</summary>
        NotVisited,

        /// <summary>Bought Poll Rating wearing off overnight.</summary>
        Fade,

        Ads,
        CommunityWork,
        TrollFarm,
        VoteBuying,
    }

    /// <summary>One move of a district's Poll Rating, on the day it happened (a night belongs to the day it ends).</summary>
    public readonly struct PollChange
    {
        public readonly int Day;
        public readonly string DistrictName;
        public readonly PollChangeReason Reason;
        public readonly int Amount;

        public PollChange(int day, string districtName, PollChangeReason reason, int amount)
        {
            Day = day;
            DistrictName = districtName;
            Reason = reason;
            Amount = amount;
        }
    }

    /// <summary>One district's standing with the player. A district never touched reads as all zero.</summary>
    public struct DistrictStanding
    {
        /// <summary>
        /// Poll Rating from clean outreach and debate wins. Never decays on its own. Below 0 the district is against the
        /// player.
        /// </summary>
        public int EarnedPollRating;

        /// <summary>Poll Rating paid for by dirty outreach. Decays once the payments stop.</summary>
        public int BoughtPollRating;

        public Familiarity Familiarity;

        /// <summary>Days the player invested here, by community work or a won debate. Each earns the next community reward.</summary>
        public int Investments;

        /// <summary>Community rewards given so far. Behind <see cref="Investments"/>: one is due.</summary>
        public int RewardsPaid;

        /// <summary>Mornings a troll farm will still raise the bought Poll Rating here. 0 = none running.</summary>
        public int TrollFarmMornings;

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

        // Every Poll Rating move of today and yesterday, oldest first. Yesterday's are the morning report.
        private readonly List<PollChange> _pollChanges = new List<PollChange>();

        // The last day the player invested in a district: one investment a day over the whole map.
        private int _lastInvestedDay;

        // The last day whose morning report was read.
        private int _pollReportReadDay;

        /// <summary>The Favor ledger, oldest first.</summary>
        public IReadOnlyList<Favor> Favors => _favors;

        /// <summary>The Favor whose call-in event is open, waiting to be paid or refused. Null otherwise.</summary>
        public Favor CalledFavor { get; private set; }

        public DistrictStanding StandingIn(DistrictData district) => StandingIn(district?.name);

        private DistrictStanding StandingIn(string districtName) =>
            !string.IsNullOrEmpty(districtName) && _standings.TryGetValue(districtName, out var standing)
                ? standing
                : default;

        /// <summary>Every district with voters to win: the travel network's districts except HQ, in network order.</summary>
        public List<DistrictData> PollDistricts() =>
            Travel != null
                ? Travel.Districts().FindAll(district => district != Travel.Headquarters)
                : new List<DistrictData>();

        /// <summary>
        /// What moved a district's Poll Rating on <paramref name="day"/>, its night included, summed by reason. Only
        /// today and yesterday are kept.
        /// </summary>
        public List<(PollChangeReason Reason, int Amount)> PollChangesOn(int day, DistrictData district)
        {
            var sums = new SortedDictionary<PollChangeReason, int>();
            foreach (var change in _pollChanges)
                if (change.Day == day && district != null && change.DistrictName == district.name)
                    sums[change.Reason] = (sums.TryGetValue(change.Reason, out int sum) ? sum : 0) + change.Amount;

            var changes = new List<(PollChangeReason, int)>();
            foreach (var pair in sums)
                if (pair.Value != 0)
                    changes.Add((pair.Key, pair.Value));
            return changes;
        }

        /// <summary>True from the second morning on, until <see cref="MarkPollReportRead"/> is called that day.</summary>
        public bool PollReportDue => Day > 1 && _pollReportReadDay < Day && Travel != null;

        public void MarkPollReportRead() => _pollReportReadDay = Day;

        /// <summary>What tonight takes from a district's Poll Rating if nothing else changes today.</summary>
        public (int NotVisited, int Fade) PollLossTonight(DistrictData district)
        {
            var standing = StandingIn(district);
            int notVisited =
                district == null || VisitedToday(district)
                    ? 0
                    : Mathf.Clamp(standing.PollRating, 0, district.MachinePresence);
            int boughtLeft = Mathf.Max(0, standing.BoughtPollRating - notVisited);
            return (notVisited, Mathf.Min(OutreachConfig.Current.BoughtPollRatingDecayPerNight, boughtLeft));
        }

        // The one place a standing's Poll Rating is written, so every move of it is recorded with its reason.
        private void SetStanding(string districtName, DistrictStanding standing, PollChangeReason reason)
        {
            int moved = standing.PollRating - StandingIn(districtName).PollRating;
            _standings[districtName] = standing;
            if (moved != 0)
                _pollChanges.Add(new PollChange(Day, districtName, reason, moved));
        }

        /// <summary>Changes a district's earned Poll Rating, down to the lowest a district can go.</summary>
        public void AdjustEarnedPollRating(
            DistrictData district,
            int delta,
            PollChangeReason reason = PollChangeReason.Event
        )
        {
            if (district == null)
                return;
            var standing = StandingIn(district);
            standing.EarnedPollRating = Mathf.Max(
                OutreachConfig.Current.LowestPollRating,
                standing.EarnedPollRating + delta
            );
            SetStanding(district.name, standing, reason);
        }

        /// <summary>Changes a district's bought Poll Rating, which never drops below 0.</summary>
        public void AdjustBoughtPollRating(
            DistrictData district,
            int delta,
            PollChangeReason reason = PollChangeReason.Event
        )
        {
            if (district == null)
                return;
            var standing = StandingIn(district);
            standing.BoughtPollRating = Mathf.Max(0, standing.BoughtPollRating + delta);
            SetStanding(district.name, standing, reason);
        }

        /// <summary>What the next ad in a district costs: dearer for each one already bought there today.</summary>
        public int AdPrice(DistrictData district)
        {
            // Every ad moves the rating, so each one bought today is among today's changes.
            int today = _pollChanges.FindAll(change =>
                change.Day == Day && change.Reason == PollChangeReason.Ads && change.DistrictName == district?.name
            ).Count;
            return OutreachConfig.Current.AdPrice + (today * OutreachConfig.Current.AdPriceStep);
        }

        /// <summary>Whether the player can buy an ad in a district now. It works from anywhere on the map.</summary>
        public bool CanRunAd(DistrictData district) =>
            PollDistricts().Contains(district) && Funds >= AdPrice(district);

        /// <summary>Buys an ad: bought Poll Rating at once, for Funds. False when it can't be bought.</summary>
        public bool TryRunAd(DistrictData district)
        {
            if (!CanRunAd(district))
                return false;
            Pay(AdPrice(district));
            AdjustBoughtPollRating(district, OutreachConfig.Current.AdPollRating, PollChangeReason.Ads);
            return true;
        }

        /// <summary>Whether the player is among voters with enough of the day left for community work.</summary>
        public bool CanDoCommunityWork =>
            PollDistricts().Contains(CurrentDistrict)
            && CanSpendMinutes(OutreachConfig.Current.CommunityWorkMinutes);

        /// <summary>Whether the player already invested in a district today, wherever it was.</summary>
        public bool InvestedToday => _lastInvestedDay >= Day;

        /// <summary>
        /// Whether community work or a won debate in a district would count as the day's investment. A district with
        /// nothing left to gain never takes the day's one.
        /// </summary>
        public bool CanInvestIn(DistrictData district)
        {
            if (InvestedToday || !PollDistricts().Contains(district))
                return false;
            var standing = StandingIn(district);
            return standing.Familiarity < Familiarity.Trusted
                || standing.Investments < OutreachConfig.Current.CommunityRewards.Count;
        }

        // The day's one investment: a level of Familiarity and the district's next reward.
        private void InvestIn(DistrictData district)
        {
            if (!CanInvestIn(district))
                return;
            _lastInvestedDay = Day;
            RaiseFamiliarity(district);
            var standing = StandingIn(district);
            standing.Investments++;
            _standings[district.name] = standing;
        }

        /// <summary>
        /// Spends hours on the district the player is in, for earned Poll Rating and, if it's the day's first, an
        /// investment there. False when there's no time.
        /// </summary>
        public bool TryCommunityWork()
        {
            if (!CanDoCommunityWork || !TrySpendMinutes(OutreachConfig.Current.CommunityWorkMinutes))
                return false;
            AddToRunCounter(Save.ProfileCounters.CommunityWork);
            InvestIn(CurrentDistrict);
            AdjustEarnedPollRating(
                CurrentDistrict,
                OutreachConfig.Current.CommunityWorkPollRating,
                PollChangeReason.CommunityWork
            );
            return true;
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

        /// <summary>
        /// The community reward whose pick was last opened, and which of its district's it is, from 1: what the
        /// level-up screen shows ahead of the pick. Not saved, as a reloaded run goes straight back to the pick.
        /// </summary>
        public (DistrictData District, int Number) OfferedReward { get; private set; }

        /// <summary>
        /// Pays the community rewards due, one at a time: stops at the first that asks the player something. True while
        /// a pick is open.
        /// </summary>
        public bool OfferCommunityReward()
        {
            var rewards = OutreachConfig.Current.CommunityRewards;
            foreach (var district in PollDistricts())
                while (PendingCardChoice == null && PendingAllyOffer.Count == 0)
                {
                    var standing = StandingIn(district);
                    if (standing.RewardsPaid >= Mathf.Min(standing.Investments, rewards.Count))
                        break;
                    var reward = rewards[standing.RewardsPaid++];
                    _standings[district.name] = standing;

                    reward?.Apply(this);
                    OfferedReward = (district, standing.RewardsPaid);
                    if (PendingCardChoice != null)
                        PendingCardChoice.Prompt = $"{district.DisplayName}: {PendingCardChoice.Prompt}";
                    if (PendingAllyOffer.Count > 0)
                        PendingAllyOfferReason = $"{district.DisplayName}, reward {standing.RewardsPaid} of {rewards.Count}";
                }
            return PendingCardChoice != null || PendingAllyOffer.Count > 0;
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
                OutreachConfig.Current.PollRatingLostOnRefusal.For(CalledFavor.Weight),
                PollChangeReason.Favor
            );
            PayCalledFavor();
        }

        // A battle with no district of its own is fought where the player stands.
        public DistrictData DistrictOf(BattleEncounterData encounter) => encounter?.District ?? CurrentDistrict;

        /// <summary>
        /// The starting Opinion a district's Poll Rating adds to a battle there, or takes when it is below 0, capped per
        /// tier either way.
        /// </summary>
        public OutreachConfig.ByTier OpinionFromPollRating(DistrictData district)
        {
            var config = OutreachConfig.Current;
            // Rounds toward 0, so a rating helps exactly as much as its opposite hurts.
            int opinion = (int)(StandingIn(district).PollRating * config.OpinionPerPollRating);
            var cap = config.StartingOpinionCap;
            return new OutreachConfig.ByTier
            {
                Standard = Mathf.Clamp(opinion, -cap.Standard, cap.Standard),
                Elite = Mathf.Clamp(opinion, -cap.Elite, cap.Elite),
                Boss = Mathf.Clamp(opinion, -cap.Boss, cap.Boss),
            };
        }

        /// <summary>The starting Opinion a battle gains or loses from its own district's Poll Rating.</summary>
        public int OpinionFromPollRating(BattleEncounterData encounter) =>
            OpinionFromPollRating(DistrictOf(encounter)).For(encounter);

        /// <summary>
        /// A campaign battle's starting Opinion: the authored start moved by its district's Poll Rating, always short
        /// of the win line.
        /// </summary>
        // ponytail: Poll Rating adds linearly up to the cap. If the spec's diminishing returns matter below the cap,
        // shape OpinionFromPollRating.
        public int StartingOpinion(BattleEncounterData encounter, int authored, int maxOpinion) =>
            Mathf.Clamp(authored + OpinionFromPollRating(encounter), 0, Mathf.Max(0, maxOpinion - 1));

        /// <summary>
        /// A finished campaign debate moves its district's Poll Rating: up for a win, down for a loss. A win can also be
        /// the day's investment there.
        /// </summary>
        public void SettleDebate(BattleEncounterData encounter, bool won)
        {
            var config = OutreachConfig.Current;
            var district = DistrictOf(encounter);
            if (won)
            {
                if (config.DebateWinsInvest)
                    InvestIn(district);
                AdjustEarnedPollRating(district, config.PollRatingForWin.For(encounter), PollChangeReason.Debate);
            }
            else
                LosePollRating(district?.name, config.PollRatingForLoss.For(encounter), PollChangeReason.Debate);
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
        /// bought Poll Rating decays everywhere, troll farms post, and the day's upkeep comes out of Funds. What it takes
        /// is what <see cref="PollLossTonight"/> said it would.
        /// </summary>
        private void RunNight(OutreachConfig config)
        {
            _pollChanges.RemoveAll(change => change.Day < Day);
            if (Travel != null)
                foreach (var district in Travel.Districts())
                    LosePollRating(district.name, PollLossTonight(district).NotVisited, PollChangeReason.NotVisited);

            foreach (var name in new List<string>(_standings.Keys))
            {
                var standing = _standings[name];
                standing.BoughtPollRating = Mathf.Max(
                    0,
                    standing.BoughtPollRating - config.BoughtPollRatingDecayPerNight
                );
                SetStanding(name, standing, PollChangeReason.Fade);
            }
            RunTrollFarms(config);

            AdjustFunds(-config.DailyUpkeep);
            _districtsVisitedToday.Clear();
            _dirtyMovesToday.Clear();
        }

        // ponytail: the machine takes bought Poll Rating before earned. If neglect should only ever cost earned
        // Poll Rating, swap the order here.
        /// <summary>Takes Poll Rating from the district the player is in, bought first: a snub or a scandal.</summary>
        public void LosePollRating(DistrictData district, int amount) =>
            LosePollRating(district?.name, amount, PollChangeReason.Event);

        private void LosePollRating(string districtName, int amount, PollChangeReason reason)
        {
            if (string.IsNullOrEmpty(districtName) || amount <= 0)
                return;
            var standing = StandingIn(districtName);
            int fromBought = Mathf.Min(amount, standing.BoughtPollRating);
            standing.BoughtPollRating -= fromBought;
            standing.EarnedPollRating = Mathf.Max(
                OutreachConfig.Current.LowestPollRating,
                standing.EarnedPollRating - (amount - fromBought)
            );
            SetStanding(districtName, standing, reason);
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
                        RewardsPaid = pair.Value.RewardsPaid,
                        Investments = pair.Value.Investments,
                        TrollFarmMornings = pair.Value.TrollFarmMornings,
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
            foreach (var change in _pollChanges)
                data.PollChanges.Add(
                    new Save.RunSaveData.PollChangeEntry
                    {
                        Day = change.Day,
                        DistrictName = change.DistrictName,
                        Reason = (int)change.Reason,
                        Amount = change.Amount,
                    }
                );
            data.PollReportReadDay = _pollReportReadDay;
            data.LastInvestedDay = _lastInvestedDay;
            data.DirtyMovesToday.AddRange(_dirtyMovesToday);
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
                        RewardsPaid = entry.RewardsPaid,
                        Investments = entry.Investments,
                        TrollFarmMornings = entry.TrollFarmMornings,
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
            foreach (var entry in data.PollChanges)
                _pollChanges.Add(
                    new PollChange(entry.Day, entry.DistrictName, (PollChangeReason)entry.Reason, entry.Amount)
                );
            _pollReportReadDay = data.PollReportReadDay;
            _lastInvestedDay = data.LastInvestedDay;
            _dirtyMovesToday.UnionWith(data.DirtyMovesToday);
        }
    }
}
