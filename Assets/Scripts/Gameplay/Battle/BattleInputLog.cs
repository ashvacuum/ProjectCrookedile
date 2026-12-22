using System;
using System.Collections.Generic;
using Crookedile.Data.Cards;
using Crookedile.Data.Save;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;

namespace Crookedile.Gameplay.Battle
{
    /// <summary>
    /// The player's decisions in a battle, and their replay. A battle is deterministic from its
    /// seed (<see cref="BattleRandom"/>), so the decisions alone rebuild it: the campaign saves
    /// them, and a resume replays them at full speed.
    ///
    /// BattleManager records each decision here as it accepts it. A replay feeds saved decisions
    /// back through the same BattleManager requests the UI makes.
    /// </summary>
    [Debuggable("InputLog", LogLevel.Info)]
    public class BattleInputLog
    {
        private readonly BattleManager _battle;

        // Tunable, passed from BattleManager's serialized field.
        private readonly int _replayStallFrames;

        private readonly List<BattleInput> _inputs = new List<BattleInput>();
        private IReadOnlyList<BattleInput> _replay;
        private int _replayCursor;
        private bool _fastForward;

        // The open card choice the next saved decision answers.
        private CardChoiceRequest _replayedChoice;

        public BattleInputLog(BattleManager battle, int replayStallFrames)
        {
            _battle = battle;
            _replayStallFrames = replayStallFrames;
        }

        /// <summary>The player's decisions this battle, in order.</summary>
        public IReadOnlyList<BattleInput> Inputs => _inputs;

        /// <summary>Called after each decision is recorded (the campaign saves the log here).</summary>
        public Action InputRecorded { get; set; }

        /// <summary>True while saved decisions are being replayed.</summary>
        public bool IsReplaying => _replay != null;

        /// <summary>
        /// Drops every pacing delay and skips card VFX, so a replay runs in a few frames. The
        /// outcome is the same; only the waiting goes.
        /// </summary>
        public bool FastForward => _fastForward;

        /// <summary>Empties the log for a battle that is starting. A replay armed for it stays armed.</summary>
        internal void Clear() => _inputs.Clear();

        /// <summary>
        /// Adds a decision. A replayed one is added again, without calling <see cref="InputRecorded"/>.
        /// </summary>
        internal void Record(BattleInput input)
        {
            _inputs.Add(input);
            if (!IsReplaying)
                InputRecorded?.Invoke();
        }

        /// <summary>Adds the answer to a card choice, as indices into the offered cards.</summary>
        internal void RecordChoice(IReadOnlyList<CardData> choices, List<CardData> picked) =>
            Record(
                new BattleInput
                {
                    Kind = BattleInputKind.CardChoice,
                    Picks = PickIndices(choices, picked),
                }
            );

        private static List<int> PickIndices(IReadOnlyList<CardData> choices, List<CardData> picked)
        {
            var indices = new List<int>();
            if (choices == null || picked == null)
                return indices;
            foreach (var card in picked)
                for (int i = 0; i < choices.Count; i++)
                    if (ReferenceEquals(choices[i], card) && !indices.Contains(i))
                    {
                        indices.Add(i);
                        break;
                    }
            return indices;
        }

        /// <summary>
        /// Leaves a card choice for the replay, which answers it on its next step. By then the card or
        /// passive that asked has done the rest of what it does, as it has when a player answers. False
        /// when no saved choice comes next, so the player is asked as usual.
        /// </summary>
        internal bool TryReplayChoice(CardChoiceRequest request)
        {
            if (
                !IsReplaying
                || _replayCursor >= _replay.Count
                || _replay[_replayCursor].Kind != BattleInputKind.CardChoice
            )
                return false;

            _replayedChoice = request;
            return true;
        }

        private bool IsReadyFor(BattleInput input) =>
            input.Kind == BattleInputKind.CardChoice
                ? _replayedChoice != null
                : _battle.CurrentState == BattleState.PlayerTurn
                    && _battle.IsPlayerTurn
                    && !_battle.IsCardResolving;

        /// <summary>
        /// Starts the battle and replays <paramref name="inputs"/> into it, which must be the
        /// decisions recorded for this same setup and seed. Armed before the battle starts so a
        /// choice asked during setup (a mulligan) is answered too. Stops early, leaving the
        /// battle playable as it stands, if it ends or stops accepting the next decision
        /// (content changed since the save).
        /// </summary>
        public async UniTask StartBattleWithReplay(
            BattleSetup setup,
            IReadOnlyList<BattleInput> inputs
        )
        {
            if (inputs == null || inputs.Count == 0)
            {
                _battle.StartBattle(setup);
                return;
            }
            var ct = _battle.GetCancellationTokenOnDestroy();
            _replay = inputs;
            _replayCursor = 0;
            _fastForward = true;
            try
            {
                _battle.StartBattle(setup);
                int stalled = 0;
                while (
                    _replayCursor < _replay.Count
                    && _battle.CurrentState != BattleState.BattleEnd
                )
                {
                    var input = _replay[_replayCursor];
                    if (IsReadyFor(input))
                    {
                        _replayCursor++;
                        stalled = 0;
                        ApplyReplayInput(input);
                    }
                    else if (++stalled > _replayStallFrames)
                    {
                        GameLogger.LogWarning<BattleInputLog>(
                            $"Replay stalled at decision {_replayCursor + 1}/{_replay.Count} ({input.Kind}); "
                                + "resuming from here."
                        );
                        break;
                    }
                    await UniTask.Yield(ct);
                }
                GameLogger.LogInfo<BattleInputLog>(
                    $"Replayed {_replayCursor}/{inputs.Count} saved decisions."
                );
            }
            finally
            {
                _replay = null;
                _replayedChoice = null;
                _fastForward = false;
            }
        }

        private void ApplyReplayInput(BattleInput input)
        {
            switch (input.Kind)
            {
                case BattleInputKind.PlayCard:
                    var hand = _battle.PlayerDeck?.Hand;
                    if (hand == null || input.HandIndex < 0 || input.HandIndex >= hand.Count)
                        return;
                    if (
                        input.TargetIndex != _battle.FocusedEnemyIndex
                        && input.TargetIndex >= 0
                        && input.TargetIndex < _battle.Enemies.Count
                    )
                        _battle.SetFocusedEnemy(input.TargetIndex);
                    _battle.RequestPlayCard(hand[input.HandIndex], input.HandIndex);
                    break;
                case BattleInputKind.EndTurn:
                    _battle.RequestEndTurn();
                    break;
                case BattleInputKind.CardChoice:
                    var choice = _replayedChoice;
                    _replayedChoice = null;
                    var cards = new List<CardData>();
                    if (input.Picks != null && choice.Choices != null)
                        foreach (int i in input.Picks)
                            if (i >= 0 && i < choice.Choices.Count)
                                cards.Add(choice.Choices[i]);
                    choice.OnConfirmed?.Invoke(cards);
                    break;
            }
        }
    }
}
