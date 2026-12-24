using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>
    /// A match in play: the turn state machine and the log of finished turns. It is the only
    /// way to change a <see cref="MatchState"/> from outside Core. The team at this screen
    /// acts one command at a time with <see cref="Move"/>, <see cref="Kick"/> and <see cref="FinishTurn"/>; a
    /// turn made elsewhere arrives whole through <see cref="Apply"/>. Both run the same
    /// commands, so the seed and the log reproduce the match.
    /// </summary>
    public sealed class Match
    {
        private readonly List<TurnBatch> _log = new List<TurnBatch>();

        // The moves of the turn in progress.
        private readonly List<MoveCommand> _moves = new List<MoveCommand>();

        // The kick of the turn in progress, and how many of its moves came before it.
        private KickCommand? _kick;
        private int _movesBeforeKick;

        /// <summary>A match at its first kickoff.</summary>
        public Match(uint seed)
            : this(MatchState.NewMatch(seed))
        {
        }

        internal Match(MatchState state)
        {
            State = state ?? throw new ArgumentNullException(nameof(state));
            Log = _log.AsReadOnly();
        }

        /// <summary>The match as it is now, including the turn in progress. Always the same object.</summary>
        public MatchState State { get; }

        /// <summary>The finished turns, oldest first.</summary>
        public IReadOnlyList<TurnBatch> Log { get; }

        /// <summary>
        /// The surrounded-carrier turnover (RULES.md 7.3) that ended the last finished turn, or
        /// null if that turn had none. Set by <see cref="FinishTurn"/>, so it is the same for a
        /// turn played here and a turn received through <see cref="Apply"/>.
        /// </summary>
        public Turnover? LastTurnover { get; private set; }

        /// <summary>The kick of the turn in progress, or null.</summary>
        public KickCommand? TurnKick => _kick;

        /// <summary>A new match with these turns applied in order.</summary>
        /// <exception cref="InvalidOperationException">A turn is illegal where it comes.</exception>
        public static Match Replay(uint seed, IEnumerable<TurnBatch> turns)
        {
            if (turns == null)
                throw new ArgumentNullException(nameof(turns));

            var match = new Match(seed);
            foreach (TurnBatch turn in turns)
                match.Apply(turn);
            return match;
        }

        /// <summary>Moves a piece for good and adds the move to the turn in progress.</summary>
        /// <exception cref="InvalidOperationException">The move is illegal. Nothing changes.</exception>
        public MoveResult Move(MoveCommand move)
        {
            MoveResult result = move.Apply(State);
            _moves.Add(move);
            return result;
        }

        /// <summary>
        /// Kicks the ball for good and adds the kick to the turn in progress. A goal ends the
        /// turn at once (RULES.md 9.3): the score is updated, the turn is logged, and the next
        /// kickoff or the end of the match is already in place when this returns. The caller
        /// must not call <see cref="FinishTurn"/> after a goal (check <see cref="KickResult.IsGoal"/>).
        /// </summary>
        /// <exception cref="InvalidOperationException">The kick is illegal. Nothing changes.</exception>
        public KickResult Kick(KickCommand kick)
        {
            KickResult result = kick.Apply(State);
            _kick = kick;
            _movesBeforeKick = _moves.Count;
            if (result.IsGoal)
                Complete(goal: true);
            return result;
        }

        /// <summary>Ends the turn, adds it to the log and passes play.</summary>
        /// <returns>The finished turn, which is what online play sends.</returns>
        /// <exception cref="InvalidOperationException">The match is over.</exception>
        public TurnBatch FinishTurn()
        {
            if (State.IsMatchOver)
                throw new InvalidOperationException("The match is over.");

            // The surrounded carrier turnover (RULES.md 7.3) is resolved here, while TeamToPlay
            // is still the team finishing. A goal turn never reaches this method.
            Turnover? turnover = State.ResolveSurroundedCarrier();
            TurnBatch turn = Complete(goal: false);
            LastTurnover = turnover;
            return turn;
        }

        private TurnBatch Complete(bool goal)
        {
            TurnBatch turn = _kick.HasValue
                ? new TurnBatch(_moves, _kick.Value, _movesBeforeKick)
                : new TurnBatch(_moves);

            State.PassPlay(goal);
            LastTurnover = null;

            _moves.Clear();
            _kick = null;
            _log.Add(turn);
            return turn;
        }

        /// <summary>Applies a whole turn and finishes it. All of it applies or none of it does.</summary>
        /// <exception cref="InvalidOperationException">
        /// The turn is illegal here, the match is over, a turn is already in progress, or moves
        /// follow a goal kick (they are forfeited, RULES.md 9.3). Nothing changes.
        /// </exception>
        public void Apply(TurnBatch turn)
        {
            if (turn == null)
                throw new ArgumentNullException(nameof(turn));
            if (_moves.Count > 0 || _kick.HasValue)
                throw new InvalidOperationException("A turn is already in progress.");

            // A copy has the same random state, so it succeeds or fails exactly as this match would.
            new Match(State.Clone()).Run(turn);
            Run(turn);
        }

        private void Run(TurnBatch turn)
        {
            if (State.IsMatchOver)
                throw new InvalidOperationException("The match is over.");

            for (int i = 0; i <= turn.Moves.Count; i++)
            {
                if (turn.Kick.HasValue && turn.MovesBeforeKick == i)
                {
                    // A goal has already ended and logged the turn.
                    if (Kick(turn.Kick.Value).IsGoal)
                    {
                        if (i < turn.Moves.Count)
                            throw new InvalidOperationException("Moves after a goal are forfeited.");
                        return;
                    }
                }

                if (i < turn.Moves.Count)
                    Move(turn.Moves[i]);
            }

            FinishTurn();
        }
    }
}
