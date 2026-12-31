using System;
using System.Collections.Generic;

namespace Crookedile.EditorTools.Playtest
{
    /// <summary>The room at the start of one player turn (and once more when the battle ends).</summary>
    [Serializable]
    public struct TurnSnapshot
    {
        public int Turn;
        public int Opinion;
        public int MaxOpinion;
        public int Glamour; // the player's pile (Celebrity)
        public float AvgHostility; // living enemies
        public int Hostile;
        public int Neutral;
        public int Receptive;
        public int Support;
        public int Denial;
        public bool EchoChamber;
    }

    /// <summary>Target mood at the moment a card was played — the bucket card scores are split by.</summary>
    public enum Mood
    {
        Hostile,
        Neutral,
        Receptive,
    }

    /// <summary>One card play and what it did to the meter and the room.</summary>
    [Serializable]
    public struct CardPlaySample
    {
        public string Card;
        public int Cost;
        public Mood TargetMood; // the focused enemy's stance before the play
        public int TargetHostility;
        public float RoomHostility; // average over living enemies, before the play
        public int OpinionDelta;
        public int RoomHostilityDelta; // summed over living enemies: negative = calmed the room
        public int Turn;
        public int Fanatics; // following Fanatics in the room before the play
        public int Glamour; // the pile before the play
        public int GlamourDelta; // net change this play made: gains minus costs and spends

        // Opinion later pushed by Fanatics this play helped make: its share of every follow from an
        // enemy it put Guilt on or converted. Lands after the play, so OpinionDelta misses it.
        public int SetupOpinion;

        /// <summary>Everything this play is worth: its own Opinion plus the Fanatic follows it set up.</summary>
        public int TotalOpinion => OpinionDelta + SetupOpinion;
    }

    /// <summary>What one bot-played battle did. One row of battles.csv.</summary>
    [Serializable]
    public class BattleRecord
    {
        public string Context = "battle"; // "battle", or "campaign:<run id>" for fights inside a run
        public string Bot;
        public string Origin;
        public string Encounter;
        public string Enemies;
        public int Seed;
        public int DeckSize;

        public bool Win;
        public bool Judgment; // ended on the turn limit rather than a full/empty meter
        public int WinLine; // Opinion the turn limit required (BattleManager.JudgmentWinLine)
        public int MaxOpinion = 100; // the meter's size, for win-margin tiers
        public int Day; // campaign day the fight happened on; 0 for standalone battles
        public string Boss; // the rival's name in a boss debate; null in a standard fight
        public bool TimedOut; // hit the frame budget
        public bool Softlock; // stopped advancing outside the player's turn
        public int Turns;
        public int StartOpinion;
        public int FinalOpinion;
        public int Converted; // BattleResult.converted, for the reward's crowd bonus
        public int HostilesRemaining; // BattleResult.hostilesRemaining
        public int CardsPlayed;
        public int MaxCardsOneTurn;
        public int RejectedPlays; // CanPlayCard said yes, RequestPlayCard refused
        public int DamageToPlayer;
        public int GlamourTickOpinion; // Opinion the Glamour tick raised over the battle
        public int ShortfallOpinion; // Opinion lost to short Overpromise repayments
        public int GlamourStarved; // cards left in hand at turn end only for want of Glamour
        public int EnemyTurns; // enemy turns followed by a player turn (the ones the leak count can see)
        public int LeakTurns; // of those, turns where an enemy push got past Support
        public int GlamourStripped; // Glamour enemy hits took (CelebrityConfig.GlamourLostPerHit)
        public int RelicFires; // times the origin's starting ally's passives fired
        public int OwedPlays; // Owed cards that played themselves when discarded

        public readonly Dictionary<string, int> CardPlays = new();
        public readonly Dictionary<string, int> CardOpinionDelta = new();
        public readonly Dictionary<string, int> CardBestPlay = new();
        public readonly HashSet<string> DeckCards = new();
        public readonly Dictionary<string, int> EnemyMoves = new();
        public readonly Dictionary<string, int> BossBundles = new(); // bundle the boss committed to, per turn

        // Utility per card, credited to the card played or the card whose passive fired.
        public readonly Dictionary<string, int> SupportGained = new();
        public readonly Dictionary<string, int> DamagePrevented = new(); // its Support that absorbed an enemy hit
        public readonly Dictionary<string, int> EnergyGained = new(); // mid-turn energy, not the turn refill
        public readonly Dictionary<string, int> CardsEnabled = new(); // later plays that spent that energy
        public readonly Dictionary<string, int> PassiveOpinion = new(); // Opinion its passives raised later
        public readonly List<TurnSnapshot> Snapshots = new();
        public readonly List<CardPlaySample> Plays = new();
        public readonly List<string> Errors = new();
        public readonly List<string> Warnings = new();
    }

    /// <summary>What one bot-played campaign run did. One row of campaigns.csv.</summary>
    [Serializable]
    public class CampaignRecord
    {
        public string Id;
        public string Bot;
        public string Origin;
        public int Seed;

        public string EndReason; // Completed, Defeated, Stuck, Error
        public int DayReached;
        public string DefeatedBy;
        public int Funds;
        public int Credibility;
        public int DeckSize;
        public List<string> FinalDeck = new(); // every card held when the run ended
        public int Allies;
        public int Battles;
        public int BattlesWon;
        public int Events;
        public int DaysWithNothingToDo;
        public int DaysEndedWithoutHq;

        public readonly List<string> Visited = new();
        public readonly HashSet<string> Offered = new();
        public readonly Dictionary<string, int> OptionsChosen = new();
        public readonly HashSet<string> OptionsSeenLocked = new();
        public readonly List<string> Errors = new();

        // Credibility is the run's HP. Lost is keyed by encounter, gained by "event / option".
        public readonly Dictionary<string, (int total, int times)> CredibilityLost = new();
        public readonly Dictionary<string, (int total, int times)> CredibilityGained = new();
        public readonly List<int> CredibilityByDay = new(); // at the start of each day reached, day 1 first
        public readonly List<int> DeckByDay = new(); // deck size at the start of each day reached
        public readonly List<int> RaresByDay = new(); // Rare cards in the deck at the start of each day reached
        public int StrongOffers; // win rewards drawn from the strong-win pool (80%+)
        public int LandslideOffers; // win rewards drawn from the landslide pool (maxed meter)
        public int RaresTaken; // Rare cards the bot picked from any reward

        // Time on the map, over paid visits (chains are free and HQ ends the day).
        public int PaidVisits;
        public int TravelMinutes; // includes TrafficMinutes
        public int TrafficMinutes; // travel beyond the clear-road time
        public int WaitMinutes; // arrived before the encounter opened
        public int LateStopsAppeared; // stops that joined the map partway through a day
        public int LateStopsEntered;
        public int EncounterMinutes;
        public int DaysEnded;
        public int MinutesLeftAtDayEnd; // summed over DaysEnded

        // Offered locations still unvisited when the day ended, by why they weren't entered.
        public readonly Dictionary<string, int> LeftUnvisited = new();
        public int BlockedByTraffic; // blocked, but the same visit fits on clear roads

        // Shop visits in order, with the Funds the bot walked in and out with, whether it left still wanting
        // something it couldn't pay for, and what it bought.
        public readonly List<(string shop, int day, int fundsIn, int fundsOut, bool leftShort)> ShopVisits = new();
        public readonly List<(string shop, int day, string item, int price)> Bought = new();

        // Ways it raised Poll Ratings from the map, in order.
        public readonly List<(string district, int day, int price)> Ads = new();
        public readonly List<(string district, int day)> CommunityWork = new();

        // Dirty moves from the map, in order, and the Scandals in the deck when the run ended.
        public readonly List<(string move, int day)> DirtyMoves = new();
        public int SkippedDebates;

        // Times someone held it up over its Scandals, and what it paid them.
        public int Shakedowns;
        public int HushMoneyPaid;
        public int StoriesBroken;
        public int Scandals;

        // Cards and allies districts offered for investing in them.
        public int CommunityRewards;

        // By stock item, over all visits: times in stock on entry, times the bot could pay for it then, and the
        // lowest and highest price seen.
        public readonly Dictionary<string, (int stocked, int affordable, int low, int high)> ShopStock = new();

        // Allies the run gained, in order, with the day each joined (0 = the starting ally) and
        // the event option, fight or shop that brought it.
        public readonly List<(string ally, int day, string source)> AlliesGained = new();
    }
}
