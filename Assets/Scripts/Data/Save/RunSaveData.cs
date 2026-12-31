using System.Collections.Generic;
using System.IO;

namespace Crookedile.Data.Save
{
    /// <summary>
    /// A run in progress, as plain data: every <see cref="RunState"/> field a resume needs,
    /// with content held by ID. Written at campaign checkpoints, never mid-battle: a battle in
    /// progress is its round-start state here plus the decisions in <see cref="BattleLogData"/>.
    /// </summary>
    public class RunSaveData
    {
        public const ushort SchemaVersion = 23; // v23: the day each broken story dies

        public struct CardEntry
        {
            public string Id;
            public bool Upgraded;
        }

        /// <summary>One district's outreach standing, by district asset name.</summary>
        public struct DistrictEntry
        {
            public string Name;
            public int EarnedPollRating;
            public int BoughtPollRating;

            /// <summary>A <c>Familiarity</c> tier.</summary>
            public int Familiarity;

            /// <summary>Community rewards given so far (v16+).</summary>
            public int RewardsPaid;

            /// <summary>Days invested in the district (v17+; older saves load as the rewards already given).</summary>
            public int Investments;

            /// <summary>Mornings a troll farm still runs there (v18+).</summary>
            public int TrollFarmMornings;
        }

        /// <summary>One Favor ledger entry.</summary>
        public struct FavorEntry
        {
            public string Patron;
            public string DistrictName;

            /// <summary>A <c>FavorWeight</c>.</summary>
            public int Weight;

            /// <summary>The call-in event's ID (v11+), or null.</summary>
            public string CallInId;
        }

        /// <summary>One move of a district's Poll Rating (v15+).</summary>
        public struct PollChangeEntry
        {
            public int Day;
            public string DistrictName;

            /// <summary>A <c>PollChangeReason</c>.</summary>
            public int Reason;
            public int Amount;
        }

        public long SavedUtcTicks;
        public int Origin;
        public bool IsCampaignRun;
        public int Seed;
        public uint[] RngState = new uint[4];

        public int Funds;
        public int Credibility;
        public int MaxHours;
        public int Day;
        public int MinutesRemaining;
        public int ElapsedMinutes;
        public int EventsVisitedToday;
        public string DistrictName;

        public List<CardEntry> Deck = new List<CardEntry>();

        /// <summary>Scandals and the cards tied to them, as indices into <see cref="Deck"/> (v19+).</summary>
        public List<(int Scandal, int Card)> Ties = new List<(int, int)>();

        /// <summary>Each broken story's card and the day it leaves the deck.</summary>
        public List<(string CardId, int DiesOn)> Stories = new List<(string, int)>();

        /// <summary>Debates the player has fixed and not skipped yet (v19+).</summary>
        public int FixedDebates;

        /// <summary>The visit a blackmailer is holding up, null for none (v20+).</summary>
        public string HeldUpVisitId;
        public bool HeldUpVisitSkips;
        public string BlackmailingAllyId;

        /// <summary>The Scandal the open blackmailer has the story on, or null.</summary>
        public string StoryHeldId;
        public int HushMoneyPaid;
        public int LastShakedownDay;

        /// <summary>Cards that join the next battle's opening hand (v20+).</summary>
        public List<string> NextBattleCardIds = new List<string>();

        public List<string> AllyIds = new List<string>();
        public List<string> VisitedLocationIds = new List<string>();
        public List<string> Flags = new List<string>();

        public int TodaysLocationsDay = -1;
        public List<string> TodaysLocationIds = new List<string>();
        public string PendingBattleId;
        public string NextEncounterId;
        public string OpenEventId;

        /// <summary>The shop panel open on screen (v6+), if any.</summary>
        public string OpenShopId;
        public int NextBattleHostility;

        public List<List<string>> BattleQueue;
        public int CurrentBattleIndex;

        /// <summary>The profile's unlocked content when the run started; the run reads only this.</summary>
        public List<string> UnlockedContent = new List<string>();

        /// <summary>This run's counters, folded into the profile when the run ends.</summary>
        public Dictionary<string, int> RunCounters = new Dictionary<string, int>();

        /// <summary>Rare pity timer (v2+; v1 saves load as 0).</summary>
        public int CardsSinceRare;

        /// <summary>Signed change to the origin's Credibility cap (v3+; older saves load as 0).</summary>
        public int MaxCredibilityBonus;

        /// <summary>Boss allies offered but not yet picked (v4+; older saves load empty).</summary>
        public List<string> PendingAllyOfferIds = new List<string>();

        /// <summary>What earned the ally offer, or null (v16+).</summary>
        public string PendingAllyOfferReason;

        /// <summary>The open card pick, as a <c>RunState.CardChoiceKind</c>, or -1 for none (v5+).</summary>
        public int PendingCardChoiceKind = -1;
        public string PendingCardChoicePrompt;

        /// <summary>The pick's candidates, as indices into <see cref="Deck"/>.</summary>
        public List<int> PendingCardChoiceDeckIndices = new List<int>();

        /// <summary>A <c>Gain</c> pick's candidates, by card ID (v16+).</summary>
        public List<string> PendingCardChoiceCardIds = new List<string>();

        /// <summary>Whether a <c>Gain</c> pick's cards arrive upgraded, where they can (v21+).</summary>
        public bool PendingCardChoiceUpgraded;

        /// <summary>The open shop's card stall by card ID, null for a sold slot (v7+).</summary>
        public List<string> ShopCardIds = new List<string>();

        /// <summary>The open shop's hireable allies by ID (v7+).</summary>
        public List<string> ShopAllyIds = new List<string>();

        /// <summary>Districts the player has outreach standing in (v9+; older saves load empty).</summary>
        public List<DistrictEntry> Districts = new List<DistrictEntry>();

        /// <summary>The Favor ledger, oldest first (v9+).</summary>
        public List<FavorEntry> Favors = new List<FavorEntry>();

        /// <summary>Districts an encounter took the player to today, by asset name (v10+; older saves load empty).</summary>
        public List<string> DistrictsVisitedToday = new List<string>();

        /// <summary>The Favor being called in, as an index into <see cref="Favors"/>, or -1 (v11+).</summary>
        public int CalledFavorIndex = -1;

        /// <summary>The profile's lifetime counters when the run started (v12+; older saves load empty).</summary>
        public Dictionary<string, int> CountersAtStart = new Dictionary<string, int>();

        /// <summary>Stops drawn for today that aren't on the map yet (v13+; older saves load empty).</summary>
        public List<string> LateStopIds = new List<string>();

        /// <summary>Today's and yesterday's Poll Rating changes, oldest first (v15+).</summary>
        public List<PollChangeEntry> PollChanges = new List<PollChangeEntry>();

        /// <summary>The last day whose morning report was read (v15+).</summary>
        public int PollReportReadDay;

        /// <summary>The last day the player invested in a district (v17+).</summary>
        public int LastInvestedDay;

        /// <summary>Dirty moves done today, by name (v18+; older saves load empty).</summary>
        public List<string> DirtyMovesToday = new List<string>();

        /// <summary>
        /// Schema the data was read from. A save older than v4 predates losable allies, so a
        /// missing starting ally there is a gap from before starting allies existed, never a loss.
        /// </summary>
        public ushort Version = SchemaVersion;

        public byte[] ToBytes() =>
            SaveEnvelope.Wrap(SaveKind.Run, SchemaVersion, SaveBinary.ToBytes(Write));

        public static RunSaveData FromBytes(byte[] file)
        {
            byte[] payload = SaveEnvelope.Unwrap(file, SaveKind.Run, out ushort version);
            if (version > SchemaVersion)
                throw new SaveCorruptException($"Run save written by a newer game (v{version}).");
            return SaveBinary.FromBytes(payload, r => Read(r, version));
        }

        private void Write(BinaryWriter w)
        {
            w.Write(SavedUtcTicks);
            w.Write(Origin);
            w.Write(IsCampaignRun);
            w.Write(Seed);
            for (int i = 0; i < 4; i++)
                w.Write(RngState != null && RngState.Length == 4 ? RngState[i] : 0u);

            w.Write(Funds);
            w.Write(Credibility);
            w.Write(MaxHours);
            w.Write(Day);
            w.Write(MinutesRemaining);
            w.Write(ElapsedMinutes);
            w.WriteNullableString(DistrictName);

            w.Write(Deck.Count);
            foreach (var card in Deck)
            {
                w.WriteNullableString(card.Id);
                w.Write(card.Upgraded);
            }
            w.WriteStrings(AllyIds);
            w.WriteStrings(VisitedLocationIds);
            w.WriteStrings(Flags);

            w.Write(TodaysLocationsDay);
            w.WriteStrings(TodaysLocationIds);
            w.WriteNullableString(PendingBattleId);
            w.WriteNullableString(NextEncounterId);
            w.WriteNullableString(OpenEventId);
            w.Write(NextBattleHostility);

            w.Write(BattleQueue != null);
            if (BattleQueue != null)
            {
                w.Write(BattleQueue.Count);
                foreach (var round in BattleQueue)
                    w.WriteStrings(round);
            }
            w.Write(CurrentBattleIndex);

            w.WriteStrings(UnlockedContent);
            w.WriteCounters(RunCounters);
            w.Write(CardsSinceRare);
            w.Write(MaxCredibilityBonus);
            w.WriteStrings(PendingAllyOfferIds);
            w.Write(PendingCardChoiceKind);
            w.WriteNullableString(PendingCardChoicePrompt);
            w.Write(PendingCardChoiceDeckIndices.Count);
            foreach (int i in PendingCardChoiceDeckIndices)
                w.Write(i);
            w.WriteNullableString(OpenShopId);
            w.WriteStrings(ShopCardIds);
            w.WriteStrings(ShopAllyIds);
            w.Write(EventsVisitedToday);

            w.Write(Districts.Count);
            foreach (var district in Districts)
            {
                w.WriteNullableString(district.Name);
                w.Write(district.EarnedPollRating);
                w.Write(district.BoughtPollRating);
                w.Write(district.Familiarity);
            }
            w.Write(Favors.Count);
            foreach (var favor in Favors)
            {
                w.WriteNullableString(favor.Patron);
                w.WriteNullableString(favor.DistrictName);
                w.Write(favor.Weight);
            }
            w.WriteStrings(DistrictsVisitedToday);
            foreach (var favor in Favors)
                w.WriteNullableString(favor.CallInId);
            w.Write(CalledFavorIndex);
            w.WriteCounters(CountersAtStart);
            w.WriteStrings(LateStopIds);
            w.Write(PollChanges.Count);
            foreach (var change in PollChanges)
            {
                w.Write(change.Day);
                w.WriteNullableString(change.DistrictName);
                w.Write(change.Reason);
                w.Write(change.Amount);
            }
            w.Write(PollReportReadDay);
            foreach (var district in Districts)
                w.Write(district.RewardsPaid);
            w.WriteNullableString(PendingAllyOfferReason);
            w.WriteStrings(PendingCardChoiceCardIds);
            foreach (var district in Districts)
                w.Write(district.Investments);
            w.Write(LastInvestedDay);
            foreach (var district in Districts)
                w.Write(district.TrollFarmMornings);
            w.WriteStrings(DirtyMovesToday);
            w.Write(Ties.Count);
            foreach (var (scandal, card) in Ties)
            {
                w.Write(scandal);
                w.Write(card);
            }
            w.Write(FixedDebates);
            w.WriteNullableString(HeldUpVisitId);
            w.Write(HeldUpVisitSkips);
            w.WriteNullableString(BlackmailingAllyId);
            w.Write(HushMoneyPaid);
            w.Write(LastShakedownDay);
            w.WriteStrings(NextBattleCardIds);
            w.Write(PendingCardChoiceUpgraded);
            w.WriteNullableString(StoryHeldId);
            w.Write(Stories.Count);
            foreach (var (cardId, diesOn) in Stories)
            {
                w.Write(cardId);
                w.Write(diesOn);
            }
        }

        private static RunSaveData Read(BinaryReader r, ushort version)
        {
            // Each version only appends fields; older saves stop reading where they end.
            var data = new RunSaveData
            {
                SavedUtcTicks = r.ReadInt64(),
                Origin = r.ReadInt32(),
                IsCampaignRun = r.ReadBoolean(),
                Seed = r.ReadInt32(),
                RngState = new[] { r.ReadUInt32(), r.ReadUInt32(), r.ReadUInt32(), r.ReadUInt32() },
                Funds = r.ReadInt32(),
                Credibility = r.ReadInt32(),
                MaxHours = r.ReadInt32(),
                Day = r.ReadInt32(),
                MinutesRemaining = r.ReadInt32(),
                ElapsedMinutes = r.ReadInt32(),
                DistrictName = r.ReadNullableString(),
            };

            int deckCount = r.ReadCount();
            for (int i = 0; i < deckCount; i++)
                data.Deck.Add(
                    new CardEntry { Id = r.ReadNullableString(), Upgraded = r.ReadBoolean() }
                );
            data.AllyIds = r.ReadStringList();
            data.VisitedLocationIds = r.ReadStringList();
            data.Flags = r.ReadStringList();

            data.TodaysLocationsDay = r.ReadInt32();
            data.TodaysLocationIds = r.ReadStringList();
            data.PendingBattleId = r.ReadNullableString();
            data.NextEncounterId = r.ReadNullableString();
            data.OpenEventId = r.ReadNullableString();
            data.NextBattleHostility = r.ReadInt32();

            if (r.ReadBoolean())
            {
                int rounds = r.ReadCount();
                data.BattleQueue = new List<List<string>>(rounds);
                for (int i = 0; i < rounds; i++)
                    data.BattleQueue.Add(r.ReadStringList());
            }
            data.CurrentBattleIndex = r.ReadInt32();

            data.UnlockedContent = r.ReadStringList();
            data.RunCounters = r.ReadCounters();
            if (version >= 2)
                data.CardsSinceRare = r.ReadInt32();
            if (version >= 3)
                data.MaxCredibilityBonus = r.ReadInt32();
            if (version >= 4)
                data.PendingAllyOfferIds = r.ReadStringList();
            if (version >= 5)
            {
                data.PendingCardChoiceKind = r.ReadInt32();
                data.PendingCardChoicePrompt = r.ReadNullableString();
                int count = r.ReadCount();
                for (int i = 0; i < count; i++)
                    data.PendingCardChoiceDeckIndices.Add(r.ReadInt32());
            }
            if (version >= 6)
                data.OpenShopId = r.ReadNullableString();
            if (version >= 7)
            {
                data.ShopCardIds = r.ReadStringList();
                data.ShopAllyIds = r.ReadStringList();
            }
            if (version >= 8)
            {
                data.EventsVisitedToday = r.ReadInt32();
            }
            if (version >= 9)
            {
                int districts = r.ReadCount();
                for (int i = 0; i < districts; i++)
                    data.Districts.Add(
                        new DistrictEntry
                        {
                            Name = r.ReadNullableString(),
                            EarnedPollRating = r.ReadInt32(),
                            BoughtPollRating = r.ReadInt32(),
                            Familiarity = r.ReadInt32(),
                        }
                    );
                int favors = r.ReadCount();
                for (int i = 0; i < favors; i++)
                    data.Favors.Add(
                        new FavorEntry
                        {
                            Patron = r.ReadNullableString(),
                            DistrictName = r.ReadNullableString(),
                            Weight = r.ReadInt32(),
                        }
                    );
            }
            if (version >= 10)
                data.DistrictsVisitedToday = r.ReadStringList();
            if (version >= 11)
            {
                for (int i = 0; i < data.Favors.Count; i++)
                {
                    var favor = data.Favors[i];
                    favor.CallInId = r.ReadNullableString();
                    data.Favors[i] = favor;
                }
                data.CalledFavorIndex = r.ReadInt32();
            }
            if (version >= 12)
                data.CountersAtStart = r.ReadCounters();
            if (version >= 13)
                data.LateStopIds = r.ReadStringList();
            if (version >= 15)
            {
                int changes = r.ReadCount();
                for (int i = 0; i < changes; i++)
                    data.PollChanges.Add(
                        new PollChangeEntry
                        {
                            Day = r.ReadInt32(),
                            DistrictName = r.ReadNullableString(),
                            Reason = r.ReadInt32(),
                            Amount = r.ReadInt32(),
                        }
                    );
                data.PollReportReadDay = r.ReadInt32();
            }
            else
                // An older save recorded no changes, so this morning has nothing to report.
                data.PollReportReadDay = data.Day;
            if (version >= 16)
            {
                for (int i = 0; i < data.Districts.Count; i++)
                {
                    var district = data.Districts[i];
                    district.RewardsPaid = r.ReadInt32();
                    district.Investments = district.RewardsPaid;
                    data.Districts[i] = district;
                }
                data.PendingAllyOfferReason = r.ReadNullableString();
                data.PendingCardChoiceCardIds = r.ReadStringList();
            }
            if (version >= 17)
            {
                for (int i = 0; i < data.Districts.Count; i++)
                {
                    var district = data.Districts[i];
                    district.Investments = r.ReadInt32();
                    data.Districts[i] = district;
                }
                data.LastInvestedDay = r.ReadInt32();
            }
            if (version >= 18)
            {
                for (int i = 0; i < data.Districts.Count; i++)
                {
                    var district = data.Districts[i];
                    district.TrollFarmMornings = r.ReadInt32();
                    data.Districts[i] = district;
                }
                data.DirtyMovesToday = r.ReadStringList();
            }
            if (version >= 19)
            {
                int ties = r.ReadCount();
                for (int i = 0; i < ties; i++)
                    data.Ties.Add((r.ReadInt32(), r.ReadInt32()));
                data.FixedDebates = r.ReadInt32();
            }
            if (version >= 20)
            {
                data.HeldUpVisitId = r.ReadNullableString();
                data.HeldUpVisitSkips = r.ReadBoolean();
                data.BlackmailingAllyId = r.ReadNullableString();
                data.HushMoneyPaid = r.ReadInt32();
                data.LastShakedownDay = r.ReadInt32();
                data.NextBattleCardIds = r.ReadStringList();
            }
            if (version >= 21)
                data.PendingCardChoiceUpgraded = r.ReadBoolean();
            if (version >= 22)
                data.StoryHeldId = r.ReadNullableString();
            if (version >= 23)
                for (int n = r.ReadInt32(); n > 0; n--)
                    data.Stories.Add((r.ReadString(), r.ReadInt32()));
            if (version < 14)
            {
                data.Funds = ProfileCounters.ToPesos(data.Funds);
                ProfileCounters.FundsToPesos(data.RunCounters);
                ProfileCounters.FundsToPesos(data.CountersAtStart);
            }
            data.Version = version;
            return data;
        }
    }
}
