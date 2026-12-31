using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Cards;
using Crookedile.Gameplay.Battle;
using Crookedile.Gameplay.Campaign;
using Crookedile.Utilities;

namespace Crookedile.EditorTools.Playtest
{
    /// <summary>
    /// Plays one whole campaign run with a bot. Drawing the day, entering encounters and event
    /// choices and shop purchases go through the same <see cref="CampaignController"/> the map uses, with saving off;
    /// battles mirror PostBattleFlow (victory → reward, extra rounds, defeat ends the run).
    /// </summary>
    // ponytail: still a copy of the parts the controller doesn't own: which location the map
    // offers (HQ as End Day, the boss replacing it), chains taken at the loop top so they're
    // recorded, the day ended with AdvanceDay, and PostBattleFlow's rewards and ally grants.
    // Move those into the controller when the shipping map and post-battle UI settle.
    public static class CampaignHarness
    {
        /// <summary>Visits in one day before the run is declared stuck (an event loop, a free chain).</summary>
        private const int MaxVisitsPerDay = 30;

        /// <param name="shopFor">What the bot may buy at a shop; null buys anything, empty buys nothing.</param>
        /// <param name="pollSpends">How the bot may raise Poll Ratings from the map; null any way, empty not at all.</param>
        public static IEnumerator Run(
            EncounterPoolData pool,
            CardDatabase cards,
            OriginType origin,
            ICampaignBot bot,
            int seed,
            int locationsPerDay,
            CampaignRecord rec,
            List<BattleRecord> battleRecords,
            bool scriptedDayOne = false,
            ICollection<ShopBuyKind> shopFor = null,
            ICollection<PollSpend> pollSpends = null
        )
        {
            var rng = new System.Random(seed);
            RunState.Clear();
            RunState.Create(
                origin,
                cards.GetStarterDeck(origin),
                null,
                isCampaignRun: true,
                seed: seed
            );
            var state = RunState.Current;
            // A bot has no profile, so its counters read as a first run: skip the scripted Day 1 unless asked for.
            if (!scriptedDayOne)
                state.SetFlag(RunState.INTRO_SKIPPED_FLAG);
            state.ConfigureTravel(pool.Travel);
            NoteNewAllies(state, rec, 0, "starting ally");
            // The battle scene clears the pending battle as it starts; FightEncounter plays it here.
            var campaign = new CampaignController(
                pool,
                locationsPerDay,
                _ => state.ClearPendingBattle(),
                saves: false
            );

            var lateRows = new HashSet<EncounterData>(
                pool.Entries.Where(e => e is { Late: true } && e.Encounter != null).Select(e => e.Encounter)
            );
            var lateToday = new HashSet<EncounterData>();
            int visitsToday = 0,
                dayOfVisits = state.Day;
            while (rec.EndReason == null)
            {
                while (rec.CredibilityByDay.Count < Math.Min(state.Day, pool.Days))
                {
                    rec.CredibilityByDay.Add(state.Credibility);
                    rec.DeckByDay.Add(state.Deck.Count);
                    rec.RaresByDay.Add(
                        state.Deck.Count(c => c != null && c.Rarity >= CardRarity.Rare)
                    );
                }
                if (state.Day > pool.Days)
                {
                    rec.EndReason = "Completed";
                    break;
                }
                if (state.Day != dayOfVisits)
                {
                    dayOfVisits = state.Day;
                    visitsToday = 0;
                    lateToday.Clear();
                }
                if (++visitsToday > MaxVisitsPerDay)
                {
                    rec.EndReason = "Stuck";
                    break;
                }

                // A chain is a consequence, not a choice: free, but still a visit.
                EncounterData next;
                bool charge;
                if (state.NextEncounter != null)
                {
                    next = state.NextEncounter;
                    state.ClearNextEncounter();
                    charge = false;
                }
                else
                {
                    while (campaign.OfferReward())
                        TakeReward(state, bot, rng, rec);
                    campaign.DrawToday();
                    foreach (var loc in state.TodaysLocations)
                    {
                        rec.Offered.Add(loc.name);
                        if (lateRows.Contains(loc) && lateToday.Add(loc))
                            rec.LateStopsAppeared++;
                    }

                    foreach (var loc in state.TodaysLocations.Where(l => !Playable(l)))
                        Note(
                            rec,
                            $"'{loc.name}' has no battle session — the map refuses to enter it."
                        );
                    // Mirrors the map: HQ is End Day, offered free once nothing else fits
                    // (RunState.DayCanEnd), wherever the bot is. A bot that declines everything earlier
                    // is a player waiting out the clock, which ends the day the same way.
                    bool dayCanEnd = state.DayCanEnd();
                    var enterable = state
                        .TodaysLocations.Where(l =>
                            Playable(l) && (IsDayEnder(l) ? dayCanEnd : state.PlanVisit(l).CanEnter)
                        )
                        .ToList();
                    var boss = state.TodaysLocations.FirstOrDefault(l =>
                        l is BattleEncounterData b && b.IsBoss
                    );
                    if (boss != null && !Playable(boss))
                    {
                        // The map turns End Day into "Face the boss" while one is on offer; an
                        // unenterable boss leaves a real player with no way forward.
                        rec.EndReason = "Stuck";
                        Note(rec, $"Boss '{boss.name}' can't be fought — the run can't finish.");
                        break;
                    }
                    next = bot.ChooseLocation(state, enterable, rng);
                    // Mirrors the map: while a boss is on offer, "End Day" becomes "Face the boss".
                    if (next == null && boss != null && enterable.Contains(boss))
                        next = boss;
                    // Ending the day at HQ is free and strictly better than the bare End Day
                    // button, so every bot stops there when it can and lets its strategy pick.
                    if (next == null)
                        next = enterable.FirstOrDefault(IsDayEnder);
                    PlayDirty(campaign, state, bot, rng, rec);
                    // Community work takes hours, which can bring a late stop in: look at the map again.
                    if (SpendOnPolls(campaign, state, bot, next, pollSpends, rng, rec))
                        continue;
                    if (next == null || IsDayEnder(next))
                        NoteDayEnd(state, rec);
                    if (next == null)
                    {
                        if (enterable.Count == 0)
                            rec.DaysWithNothingToDo++;
                        rec.DaysEndedWithoutHq++;
                        state.AdvanceDay();
                        continue;
                    }
                    // Going home to HQ is free, as on the map.
                    charge = !IsDayEnder(next);
                }

                if (!Playable(next))
                {
                    Note(rec, $"Chain into '{next.name}' skipped — it has no battle session.");
                    continue;
                }
                var plan = charge ? state.PlanVisit(next) : default;
                bool skips = next is BattleEncounterData fixable && state.CanSkip(fixable) && bot.SkipsDebate(state, fixable);
                if (!campaign.Enter(next, charge, skips))
                {
                    rec.Errors.Add($"Could not enter '{next.name}' on day {state.Day}.");
                    state.AdvanceDay();
                    continue;
                }
                if (charge && !IsDayEnder(next))
                {
                    rec.PaidVisits++;
                    if (lateToday.Contains(next))
                        rec.LateStopsEntered++;
                    rec.TravelMinutes += plan.TravelMinutes;
                    rec.TrafficMinutes += TrafficMinutes(plan);
                    rec.WaitMinutes += plan.WaitMinutes;
                    rec.EncounterMinutes += plan.EncounterMinutes;
                }
                rec.Visited.Add($"D{state.Day}:{next.name}");

                if (state.HeldUpVisit != null)
                {
                    rec.Shakedowns++;
                    AnswerEvent(campaign, state, campaign.OpenEvent, bot, rng, rec);
                    campaign.BeginHeldUpVisit();
                }

                if (skips)
                {
                    rec.SkippedDebates++;
                    AnswerCardChoice(state, bot, rng);
                    campaign.Advance();
                    continue;
                }
                if (next is BattleEncounterData battle)
                {
                    rec.Battles++;
                    bool won = false;
                    int credBefore = state.Credibility;
                    yield return FightEncounter(battle, bot, rng, rec, battleRecords, w => won = w);
                    TallyCredibility(rec, credBefore, state.Credibility, battle.name);
                    if (!won)
                    {
                        // FightEncounter already charged the Credibility; the run goes on while any
                        // is left, with the consolation pick PostBattleFlow offers. A boss loss ends it.
                        if (state.Credibility > 0 && !battle.IsBoss)
                        {
                            if (cards.DefeatRewards != null)
                            {
                                state.AdjustFunds(cards.DefeatRewards.Funds);
                                var consolation = bot.ChooseReward(
                                    cards.GenerateRewardOffer(
                                        origin,
                                        rng: state.Rng,
                                        config: cards.DefeatRewards,
                                        extraChoices: ExtraCardRewardChoicesPassive.Total(
                                            state.Allies
                                        ),
                                        buildFor: state
                                    ),
                                    rng
                                );
                                if (consolation != null)
                                    state.AddCardToDeck(consolation);
                            }
                            continue;
                        }
                        rec.EndReason = "Defeated";
                        rec.DefeatedBy = battle.name;
                        break;
                    }
                    rec.BattlesWon++;
                    if (battle.IsBoss)
                        state.RestoreCredibility(); // mirrors PostBattleFlow
                    // Mirrors PostBattleFlow: the reward tier follows the encounter's last round.
                    var last = battleRecords[battleRecords.Count - 1];
                    var tier = cards.RewardsForWin(
                        last.FinalOpinion,
                        last.MaxOpinion,
                        bossFight: battle.IsBoss,
                        encounterOverride: battle.RewardOverride
                    );
                    state.AdjustFunds(tier.Funds); // mirrors PostBattleFlow's Claim Funds
                    if (
                        tier
                        != (battle.RewardOverride != null ? battle.RewardOverride : cards.Rewards)
                    )
                        rec.StrongOffers++;
                    if (last.FinalOpinion >= last.MaxOpinion)
                        rec.LandslideOffers++;
                    var offers = cards.GenerateRewardOffer(
                        origin,
                        rng: state.Rng,
                        cardsSinceRare: state.CardsSinceRare,
                        config: tier,
                        extraChoices: ExtraCardRewardChoicesPassive.Total(state.Allies)
                            + tier.BonusChoicesForCrowd(last.Converted),
                        rareBonus: tier.RareBonusForCrowd(last.Converted, last.HostilesRemaining),
                        buildFor: state
                    );
                    state.NoteRewardOffer(offers);
                    state.GrantEncounterAllies(battle); // mirrors PostBattleFlow
                    if (state.PendingAllyOffer.Count > 0)
                        state.ResolveAllyOffer(
                            state.PendingAllyOffer[rng.Next(state.PendingAllyOffer.Count)]
                        );
                    NoteNewAllies(state, rec, state.Day, $"{battle.name} / won");
                    var reward = bot.ChooseReward(offers, rng);
                    if (reward != null)
                    {
                        state.AddCardToDeck(reward);
                        if (reward.Rarity >= CardRarity.Rare)
                            rec.RaresTaken++;
                    }
                }
                else if (next is EventEncounterData evt)
                {
                    if (!AnswerEvent(campaign, state, evt, bot, rng, rec))
                    {
                        rec.EndReason = "Defeated";
                        rec.DefeatedBy = evt.name;
                        break;
                    }
                }
                else if (next is ShopEncounterData shop)
                {
                    int credBefore = state.Credibility;
                    Shop(campaign, state, shop, bot, shopFor, rng, rec);
                    campaign.CloseShop();
                    TallyCredibility(rec, credBefore, state.Credibility, $"{shop.name} / bought");
                }

                yield return null;
            }

            rec.DayReached = Math.Min(state.Day, pool.Days);
            rec.Funds = state.Funds;
            rec.Scandals = state.ScandalCount;
            rec.Credibility = state.Credibility;
            rec.DeckSize = state.Deck.Count;
            rec.FinalDeck.AddRange(state.Deck.Where(c => c != null).Select(c => c.CardName + (c.IsUpgraded ? "+" : "")));
            rec.Allies = state.Allies.Count;
            RunState.Clear();
        }

        /// <summary>
        /// The bot answers the open event and takes what it offers. A chain it set up is left for the caller. False when
        /// it cost the last Credibility.
        /// </summary>
        private static bool AnswerEvent(
            CampaignController campaign,
            RunState state,
            EventEncounterData evt,
            ICampaignBot bot,
            System.Random rng,
            CampaignRecord rec
        )
        {
            rec.Events++;
            var available = new List<EventOption>();
            foreach (var option in evt.Options)
            {
                if (option.IsAvailable(state))
                    available.Add(option);
                else
                    rec.OptionsSeenLocked.Add($"{evt.name} / {option.Label}");
            }
            if (available.Count == 0)
            {
                rec.Errors.Add($"'{evt.name}' had no available option (player trapped in the panel).");
                campaign.CloseEvent();
                return true;
            }
            bool shakedown = state.HeldUpVisit != null;
            var chosen =
                shakedown
                    ? bot.AnswerShakedown(state, available, rng)
                    : bot.ChooseOption(state, available, rng);
            string label = $"{evt.name} / {chosen.Label}";
            Bump(rec.OptionsChosen, label);
            int credBefore = state.Credibility;
            int storiesBefore = state.Deck.Count(card => card.IsBreaking);
            if (shakedown)
                rec.HushMoneyPaid += chosen.Outcomes.Sum(o => o?.PriceIn(state) ?? 0);
            try
            {
                campaign.ChooseOption(chosen);
                NoteNewAllies(state, rec, state.Day, label);
                rec.StoriesBroken += Math.Max(0, state.Deck.Count(card => card.IsBreaking) - storiesBefore);
            }
            catch (Exception ex)
            {
                rec.Errors.Add($"'{label}' threw {ex.GetType().Name}: {ex.Message}");
            }
            AnswerCardChoice(state, bot, rng);
            if (state.PendingAllyOffer.Count > 0)
            {
                state.ResolveAllyOffer(state.PendingAllyOffer[rng.Next(state.PendingAllyOffer.Count)]);
                NoteNewAllies(state, rec, state.Day, label);
            }
            campaign.CloseEvent();
            TallyCredibility(rec, credBefore, state.Credibility, label);
            return state.Credibility > 0;
        }

        /// <summary>
        /// The bot raises Poll Ratings until it wants, or can, no more. True as soon as that took time, so the next stop
        /// has to be chosen again.
        /// </summary>
        private static bool SpendOnPolls(
            CampaignController campaign,
            RunState state,
            ICampaignBot bot,
            EncounterData next,
            ICollection<PollSpend> allowed,
            System.Random rng,
            CampaignRecord rec
        )
        {
            var target = next is BattleEncounterData fight ? state.DistrictOf(fight) : null;
            while (true)
            {
                var open = new List<PollSpend>();
                if (state.CanRunAd(target))
                    open.Add(PollSpend.Ads);
                if (state.CanDoCommunityWork)
                    open.Add(PollSpend.CommunityWork);
                open.RemoveAll(way => allowed != null && !allowed.Contains(way));
                var chosen = open.Count > 0 ? bot.ChoosePollSpend(state, next, open, rng) : null;
                if (chosen == null)
                    return false;
                if (chosen == PollSpend.CommunityWork)
                {
                    campaign.DoCommunityWork();
                    rec.CommunityWork.Add((state.CurrentDistrict.name, state.Day));
                    return true;
                }
                int price = state.AdPrice(target);
                campaign.RunAd(target);
                rec.Ads.Add((target.name, state.Day, price));
            }
        }

        /// <summary>The bot plays dirty where it stands until it wants, or can, no more. It takes no time.</summary>
        private static void PlayDirty(
            CampaignController campaign,
            RunState state,
            ICampaignBot bot,
            System.Random rng,
            CampaignRecord rec
        )
        {
            while (true)
            {
                var open = OutreachConfig.Current.DirtyMoves.Where(state.CanPlayDirty).ToList();
                var move = open.Count > 0 ? bot.ChooseDirtyMove(state, open, rng) : null;
                if (move == null)
                    return;
                campaign.PlayDirty(move);
                rec.DirtyMoves.Add((move.Name, state.Day));
                AnswerCardChoice(state, bot, rng);
                if (state.PendingAllyOffer.Count > 0)
                    state.ResolveAllyOffer(state.PendingAllyOffer[rng.Next(state.PendingAllyOffer.Count)]);
                NoteNewAllies(state, rec, state.Day, "Dirty");
            }
        }

        /// <summary>One shop visit: the bot buys until it wants, or can pay for, nothing more.</summary>
        private static void Shop(
            CampaignController campaign,
            RunState state,
            ShopEncounterData shop,
            ICampaignBot bot,
            ICollection<ShopBuyKind> shopFor,
            System.Random rng,
            CampaignRecord rec
        )
        {
            int fundsIn = state.Funds;
            foreach (var item in Stock(campaign, state, shop).GroupBy(b => b.Name))
            {
                int low = item.Min(b => b.Price),
                    high = item.Max(b => b.Price);
                bool known = rec.ShopStock.TryGetValue(item.Key, out var seen);
                rec.ShopStock[item.Key] = (
                    seen.stocked + 1,
                    seen.affordable + (low <= fundsIn ? 1 : 0),
                    known ? Math.Min(seen.low, low) : low,
                    Math.Max(seen.high, high)
                );
            }

            while (true)
            {
                var affordable = Stock(campaign, state, shop)
                    .Where(b => b.Price <= state.Funds && (shopFor == null || shopFor.Contains(b.Kind)))
                    .ToList();
                var buy = bot.ChooseBuy(state, affordable, rng);
                if (buy == null)
                    break;
                bool bought = buy.Kind switch
                {
                    ShopBuyKind.Card => campaign.BuyCard(buy.Slot),
                    ShopBuyKind.Ally => campaign.HireAlly(buy.Ally),
                    ShopBuyKind.Removal => campaign.Shred(
                        bot.ChooseFromDeck(
                            state.GetRemovableCards(),
                            RunState.CardChoiceKind.Remove,
                            rng
                        )
                    ),
                    _ => campaign.Purchase(buy.Offer),
                };
                if (!bought)
                {
                    Note(rec, $"'{shop.name}' would not sell '{buy.Name}' for {NumberText.Pesos(buy.Price)}.");
                    break;
                }
                AnswerCardChoice(state, bot, rng);
                rec.Bought.Add((shop.name, state.Day, buy.Name, buy.Price));
                NoteNewAllies(state, rec, state.Day, $"{shop.name} / hired");
            }
            // Asked with its own random stream, so the question never changes how the run plays on.
            var wanted = bot.ChooseBuy(
                state,
                Stock(campaign, state, shop).Where(b => shopFor == null || shopFor.Contains(b.Kind)).ToList(),
                new System.Random(rec.Seed + state.Day)
            );
            rec.ShopVisits.Add((shop.name, state.Day, fundsIn, state.Funds, wanted != null));
        }

        /// <summary>Everything the open shop still has for sale, whatever it costs.</summary>
        private static List<ShopBuy> Stock(
            CampaignController campaign,
            RunState state,
            ShopEncounterData shop
        )
        {
            var stock = new List<ShopBuy>();
            for (int i = 0; i < state.ShopCards.Count; i++)
                if (state.ShopCards[i] is { } card)
                    stock.Add(
                        new ShopBuy
                        {
                            Kind = ShopBuyKind.Card,
                            Name = $"Card ({card.Rarity})",
                            Price = shop.CardStall.PriceOf(card),
                            Card = card,
                            Slot = i,
                        }
                    );
            foreach (var ally in state.ShopAllies.Where(a => a != null))
                stock.Add(
                    new ShopBuy
                    {
                        Kind = ShopBuyKind.Ally,
                        Name = "Ally for hire",
                        Price = shop.AllyCounter.PriceOf(ally),
                        Ally = ally,
                    }
                );
            if (campaign.CanShred && state.GetRemovableCards().Count > 0)
                stock.Add(
                    new ShopBuy
                    {
                        Kind = ShopBuyKind.Removal,
                        Name = "Shredder",
                        Price = shop.Shredder.Price,
                    }
                );
            foreach (var offer in shop.Offers)
                if (offer != null && offer.Price > 0 && !campaign.OfferSold(offer) && offer.CanApply(state))
                    stock.Add(
                        new ShopBuy
                        {
                            Kind = ShopBuyKind.Service,
                            Name = offer.DisplayName,
                            Price = offer.Price,
                            Offer = offer,
                        }
                    );
            return stock;
        }

        /// <summary>Answers the card picker an outcome opened, if it opened one.</summary>
        private static void AnswerCardChoice(RunState state, ICampaignBot bot, System.Random rng)
        {
            if (state.PendingCardChoice is { } choice)
                state.ResolveCardChoice(
                    choice.Kind == RunState.CardChoiceKind.Gain
                        ? bot.ChooseReward(choice.Candidates, rng)
                        : bot.ChooseFromDeck(choice.Candidates, choice.Kind, rng)
                );
        }

        /// <summary>Answers a community reward's pick.</summary>
        private static void TakeReward(RunState state, ICampaignBot bot, System.Random rng, CampaignRecord rec)
        {
            rec.CommunityRewards++;
            AnswerCardChoice(state, bot, rng);
            if (state.PendingAllyOffer.Count > 0)
                state.ResolveAllyOffer(state.PendingAllyOffer[rng.Next(state.PendingAllyOffer.Count)]);
            NoteNewAllies(state, rec, state.Day, "Community");
        }

        /// <summary>Books one visit's Credibility change against its source, as a loss or a gain.</summary>
        private static void TallyCredibility(
            CampaignRecord rec,
            int before,
            int after,
            string source
        )
        {
            if (after == before)
                return;
            var book = after < before ? rec.CredibilityLost : rec.CredibilityGained;
            var (total, times) = book.TryGetValue(source, out var t) ? t : (0, 0);
            book[source] = (total + Math.Abs(after - before), times + 1);
        }

        /// <summary>A battle the map can start: it has a session with at least one round.</summary>
        private static bool Playable(EncounterData encounter) =>
            encounter is not BattleEncounterData battle
            || (battle.Session != null && battle.Session.RoundCount > 0);

        /// <summary>Travel minutes beyond the clear-road time (ally reductions are already in the plan).</summary>
        private static int TrafficMinutes(CampaignVisitPlan plan) =>
            plan.TrafficMultiplier > 1f
                ? plan.TravelMinutes
                    - UnityEngine.Mathf.RoundToInt(plan.TravelMinutes / plan.TrafficMultiplier)
                : 0;

        /// <summary>
        /// The day is about to end: tally the minutes left and why each offered location went
        /// unvisited, flagging blocks that the same visit would have cleared on empty roads.
        /// </summary>
        private static void NoteDayEnd(RunState state, CampaignRecord rec)
        {
            rec.DaysEnded++;
            rec.MinutesLeftAtDayEnd += state.MinutesRemaining;
            foreach (var loc in state.TodaysLocations)
            {
                if (IsDayEnder(loc) || (loc is BattleEncounterData b && b.IsBoss))
                    continue;
                var plan = state.PlanVisit(loc);
                string reason =
                    !Playable(loc) ? "No battle session"
                    : plan.CanEnter ? "Enterable, bot ended the day"
                    : plan.BlockedReason;
                Bump(rec.LeftUnvisited, reason);
                // ponytail: "clear roads" removes traffic from this one trip only; earlier trips'
                // traffic that ate into the day isn't credited. Log per-day traffic if that matters.
                int clearFinish = plan.FinishMinute - TrafficMinutes(plan);
                int clearStart = plan.StartMinute - TrafficMinutes(plan);
                bool fitsClear =
                    UnityEngine.Mathf.Max(clearStart, loc.OpeningMinute) < loc.ClosingMinute
                    && clearFinish - state.ClockMinute <= state.MinutesRemaining;
                if (!plan.CanEnter && Playable(loc) && TrafficMinutes(plan) > 0 && fitsClear)
                    rec.BlockedByTraffic++;
            }
        }

        /// <summary>Appends any ally the run holds that isn't recorded yet.</summary>
        private static void NoteNewAllies(
            RunState state,
            CampaignRecord rec,
            int day,
            string source
        )
        {
            foreach (var ally in state.Allies)
            {
                if (ally == null)
                    continue;
                string name = string.IsNullOrEmpty(ally.AllyName) ? ally.name : ally.AllyName;
                if (!rec.AlliesGained.Any(g => g.ally == name))
                    rec.AlliesGained.Add((name, day, source));
            }
        }

        /// <summary>Records a problem once per run, however many days it recurs.</summary>
        private static void Note(CampaignRecord rec, string message)
        {
            if (!rec.Errors.Contains(message))
                rec.Errors.Add(message);
        }

        /// <summary>An HQ-like stop: an event whose every option ends the day.</summary>
        public static bool IsDayEnder(EncounterData encounter) =>
            encounter is EventEncounterData { EndsDay: true };

        /// <summary>Every round of a battle encounter, as PostBattleFlow runs them.</summary>
        private static IEnumerator FightEncounter(
            BattleEncounterData battle,
            ICampaignBot bot,
            System.Random rng,
            CampaignRecord run,
            List<BattleRecord> battleRecords,
            Action<bool> onDone
        )
        {
            var state = RunState.Current;
            state.StartEncounter(battle.Session.BuildBattleQueue());
            while (true)
            {
                var round = battle.Session.GetRound(state.CurrentBattleIndex);
                int maxOpinion = round != null && round.maxOpinion > 0 ? round.maxOpinion : 100;
                var setup = new BattleSetup
                {
                    playerOrigin = state.Origin,
                    originDatabase = OriginDatabase.Shared,
                    playerDeck = state.Deck,
                    enemies = state.CurrentBattleEnemies.Where(e => e != null).ToList(),
                    boss = round?.boss,
                    maxTurns = round != null && round.maxTurns > 0 ? round.maxTurns : (int?)null,
                    startingOpinion = state.StartingOpinion(battle, round?.startingOpinion ?? 50, maxOpinion),
                    maxOpinion = maxOpinion,
                };
                var rec = new BattleRecord
                {
                    Context = $"campaign:{run.Id}",
                    Bot = bot.BattleBot.Name,
                    Origin = state.Origin.ToString(),
                    Encounter = battle.name,
                    Seed = rng.Next(),
                    Day = state.Day,
                };
                battleRecords.Add(rec);
                yield return BattleHarness.Run(setup, bot.BattleBot, rec.Seed, rec);

                if (!rec.Win)
                {
                    state.RecordBattleDefeat(rec.FinalOpinion, rec.WinLine, battle.IsElite);
                    state.SettleDebate(battle, won: false);
                    onDone(false);
                    yield break;
                }
                state.RecordBattleVictory();
                if (!state.HasNextBattle)
                {
                    state.SettleDebate(battle, won: true);
                    onDone(true);
                    yield break;
                }
                state.AdvanceToNextBattle();
            }
        }

        private static void Bump(Dictionary<string, int> map, string key) =>
            map[key] = (map.TryGetValue(key, out int n) ? n : 0) + 1;
    }
}
