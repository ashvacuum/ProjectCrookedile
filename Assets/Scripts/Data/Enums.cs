namespace Crookedile.Data
{
    /// <summary>
    /// Card types for political negotiation.
    /// Pressure = persuasion / de-escalation, Rhetoric = aggressive framing,
    /// Policy = policy positions that shift crowd hostility (authored per card).
    /// </summary>
    /// <summary>
    /// Build fantasy a card supports. Informational only: it never restricts what a player can
    /// draft or play, and a card can serve several (or none). Used by the Card Database to see
    /// how well each fantasy is covered.
    /// </summary>
    [System.Flags]
    public enum CardFantasy
    {
        None = 0,
        Convert = 1, // stack statuses, convert enemies into followers
        Agreeable = 2, // receptive room, cheap spend, big damage past the echo chamber rule
        Underdog = 4, // thrive while hostile enemies outnumber receptive ones
    }

    public enum CardType
    {
        Pressure, // Attack: pushes the meter, whatever else it does (core-design.md §8)
        Rhetoric, // Skill: defend, statuses, calming, draw, tricks; never pushes. Silenced blocks these
        Policy, // Persistent: stays in play; hostility shifts authored as explicit effects
        Heckle, // Purple - Temporary effect cards; some are unplayable
        Scandal, // Dark  - Curse from bad overworld choices: unplayable, stays in the deck; no class builds around it
    }

    /// <summary>
    /// How a card-manipulation effect picks which card(s) it acts on.
    /// (Ordinals are serialized on effect assets — do not reorder.)
    /// </summary>
    public enum CardSelectionMode
    {
        PlayerChoice, // 0 — prompt the player via BattleManager.RequestCardChoice
        RandomAny, // 1 — pick randomly from the whole pool
        RandomByType, // 2 — filter by a CardType, then pick randomly
        ThisCard, // 3 — the card this effect is printed on (self; ignores the pool)
    }

    /// <summary>
    /// Card rarity determines acquisition chance, power level, and visual frame.
    /// </summary>
    public enum CardRarity
    {
        Basic, // Basic cards from shops and starter decks
        Enhanced, // Enhanced effects, moderate acquisition difficulty
        Rare, // Powerful effects, harder to acquire
    }

    /// <summary>
    /// Player origin types. Each has unique starting deck and passive abilities.
    /// Simplified to 3 distinct archetypes.
    /// </summary>
    public enum OriginType
    {
        FaithLeader, // Religious leader - defensive, Confidence-focused
        NepoBaby, // Nepo baby - resource manipulation, Influence-focused
        Actor, // Celebrity/Actor - charismatic, versatile
    }

    /// <summary>
    /// Campaign/Overworld resources that persist across battles.
    /// Simplified to 3 core resources for cleaner gameplay.
    /// </summary>
    public enum CampaignResourceType
    {
        Funds, // ₱ - Campaign funds for buying cards, upgrades, etc.
        Heat, // H - Scandal meter (0-100), lose if too high
        Influence, // Political influence/power, win condition
    }

    public enum TargetType
    {
        Self,
        Opponent, // Single focused enemy (player) or the player (enemy)
        All, // Player + ALL living enemies
        Random, // Random single opponent
        AllOpponents, // Player card → all living enemies | Enemy card → the player
        AllAllies, // Enemy card → all living enemies  | Player card → self
        Adjacent, // Focused enemy + immediate row neighbours (player); the player (enemy)
        AllHostile, // Every living enemy past its NeutralZone into Hostile (the dissenters)
        AllReceptive, // Every living enemy past its NeutralZone into Receptive (the supporters)
        RandomReceptive, // One random living receptive enemy (e.g. Sway: convert a supporter)
        AdjacentAllies, // Enemy card → caster's immediate living neighbours, EXCLUDING caster (Protector wards allies, never itself) | Player card → self
        TriggeringEnemy, // Passive effects only: the enemy the triggering event happened to (falls back to the focused enemy outside passive dispatch)
        RandomHostile, // One random living hostile enemy (e.g. per Fanatic, Silence a random heckler)
        Neighbours, // Player card → the focused enemy's immediate living neighbours, EXCLUDING it (Soothe splash) | Enemy card → the caster's neighbours
        MostHostile, // The living hostile enemy with the most Hostility; ties broken at random (Church Mother)
    }

    /// <summary>
    /// Cost types for playing cards.
    /// NOTE: In battle, cards ONLY cost Action Points (or are free).
    /// Funds/Influence are meta resources used outside battle (shops, events, etc.)
    /// </summary>
    public enum CostType
    {
        None, // Free to play
        ActionPoints, // Battle resource - energy to play cards
        Glamour, // Celebrity: Glamour spent next to the energy cost (the card's badge shows it)
    }

    public enum GamePhase
    {
        MainMenu,
        CharacterSelect,
        Campaign,
        Battle,
        Event,
        Shop,
        GameOver,
        Victory,
    }

    public enum BattlePhase
    {
        Setup,
        PlayerTurn,
        OpponentTurn,
        Victory,
        Defeat,
    }

    /// <summary>
    /// Determines where a BattleEffect reads its numeric amount at runtime.
    /// Used by passive and card effects to mirror values accumulated during resolution
    /// (e.g. heal for the damage you just dealt = LastDamageDealt).
    /// </summary>
    public enum EffectContextValue
    {
        FixedAmount, // 0 — use the inspector-authored value (shows fixed amount fields)
        LastDamageDealt, // 1 — ctx.LastDamageDealt  — e.g. lifesteal
        LastHealAmount, // 2 — ctx.LastHealAmount
        LastSupportGained, // 3 — ctx.LastSupportGained
        LastSupportLost, // 4 — ctx.LastSupportLost — e.g. bonus Opinion equal to Support spent
        CurrentSupport, // 5 — session CurrentSupport at time of trigger
        CurrentHostility, // 6 — focused target.CurrentHostility at time of trigger
        None, // 7 — return 0; hides fixed amount fields (use when amount is irrelevant)
        HostileEnemyCount, // 8 — number of living enemies past their NeutralZone into Hostile
        ReceptiveEnemyCount, // 9 — number of living enemies past their NeutralZone into Receptive
        ConversionsThisTurn, // 10 — Faith Leader pacify conversions made this player turn (Sermon harvest)

        // 11 is retired (was CurrentPatronage); never reuse it — ordinals are serialized.
        ScandalsInHand = 12, // 12 — Scandal cards currently clogging the player's hand
        ScandalsDrawnThisTurn, // 13 — Scandal cards drawn so far this turn

        // 14 is retired (was CurrentAttention); never reuse it — ordinals are serialized.
        LastHostilityGained = 15, // 15 — hostility actually ADDED by this card's effects (post Fanatic/Devotion/Ward)
        LastHostilityLost, // 16 — hostility actually REMOVED by this card's effects (post Hardened/Ward)
        CardsPlayedThisTurn, // 17 — total cards played this turn (includes the card resolving now)
        PressurePlayedThisTurn, // 18 — Pressure cards played this turn
        RhetoricPlayedThisTurn, // 19 — Rhetoric cards played this turn
        PolicyPlayedThisTurn, // 20 — Policy cards played this turn
        HostilityGainedThisTurn, // 21 — total enemy hostility gained this turn, any source (Blessed are the Persecuted)
        HostilityLostThisTurn, // 22 — total enemy hostility lost this turn, any source
        CurrentGlamour, // 23 — Celebrity's Glamour stacks
        // 24, 25, 29 and 33 are retired (Debt and Burn) and read 0; their slots stay so the
        // values after them keep their numbers in serialized assets.
        CurrentDebt, // 24 — retired
        DebtGainedThisTurn, // 25 — retired
        CardsExhaustedThisBattle, // 26 — cards in the player's exhaust pile (Born Into It, Burn the Receipts)
        CardsPulledThisTurn, // 27 — cards pulled from the draw pile into hand this turn (Fast Track)
        CardsDiscardedThisTurn, // 28 — cards discarded from hand this turn, end-of-turn sweep excluded
        CardsBurnedByThisCard, // 29 — retired
        TurnedReceptiveByThisCard, // 30 — enemies this card's effects pushed into Receptive
        LastDamageTaken, // 31 — Opinion the triggering enemy push took off the meter past Support
        EnergyPaidForCard, // 32 — Energy actually paid for the card resolving now: X on an X-cost card
        LastBurnedPrintedCost, // 33 — retired
        RoomFullyReceptive, // 34 — 1 while every living enemy is Receptive (the echo chamber), else 0
        OpinionLostThisBattle, // 35 — Opinion taken off the meter this battle, any source (Failing Upward)
        OpinionLostLastEnemyTurn, // 36 — Opinion the last enemy turn took off the meter
        PlayerBehind, // 37 — 1 while the player is Behind (meter below the Nepo config's line), else 0
        TurnedHostileByThisCard, // 38 — enemies this card's effects pushed into Hostile
        TargetIsHostile, // 39 — 1 while the focused enemy is Hostile, else 0 (Common Ground's splash)
        ThisCardAllowance, // 40 — Allowance left on the card resolving now (read before its play uses a point)
        AllowanceInHand, // 41 — Allowance left on every card in hand (Silver Platter)
        SpentAllowanceCardsInHand, // 42 — Allowance cards in hand at 0 (Broke Again)
        GlamourOwed, // 43 — Celebrity's Overpromised Glamour still owed (Living Large, Box Office Smash)
        GlamourOverpromisedThisTurn, // 44 — Glamour Overpromised so far this player turn (Hype Machine)
        OpinionLostPer5, // 45 — Opinion lost this battle, divided by 5 (Last Season, Fail Upward)
        ThisCardAllowanceFull, // 46 — 1 while the card resolving (or being priced) has full Allowance
        LinesPlayedThisTurn, // 47 — lines (Signature Lines, Movie Quotes) played this player turn
        LinesPlayedThisBattle, // 48 — lines played this battle
        LineBonus, // 49 — Quotable's extra Sway / Soothe on every line
        TargetGuilt, // 50 — Guilt stacks on the focused enemy (Interrogation, Sow Discord)
        TargetIsReceptive, // 51 — 1 while the focused enemy is Receptive, else 0 (Parable, Confessional)
        TargetTurnedReceptiveThisTurn, // 52 — 1 if the focused enemy turned Receptive this player turn (Welcome Home)
        TurnedReceptiveThisBattle, // 53 — times an enemy turned Receptive this battle (Psalm)
        FanaticCount, // 54 — living Fanatics following you (Holy War)
        GlamourSpentThisTurn, // 55 — Glamour spent so far this player turn, not strips or repayments (Last Impressions)
        GlamourSpentThisTurnPer2, // 56 — Glamour spent this player turn, halved and rounded down (Afterglow)
    }
}
