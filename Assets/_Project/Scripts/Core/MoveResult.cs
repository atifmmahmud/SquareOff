namespace KickOff.Core
{
    /// <summary>What an applied <see cref="MoveCommand"/> did, for the view to show.</summary>
    public readonly struct MoveResult
    {
        internal MoveResult(Cell from, Cell to, bool pickedUpBall, ContestResult? tackle)
        {
            From = from;
            To = to;
            PickedUpBall = pickedUpBall;
            Tackle = tackle;
        }

        public Cell From { get; }

        public Cell To { get; }

        /// <summary>True if the piece took the loose ball. False for a piece that already had it.</summary>
        public bool PickedUpBall { get; }

        /// <summary>The tackle the move triggered (RULES.md 7.1), or null if it ended next to no opposing carrier.</summary>
        public ContestResult? Tackle { get; }

        /// <summary>True if the move won the ball by tackling.</summary>
        public bool WonBallByTackle => Tackle.HasValue && Tackle.Value.TakerWon;
    }
}
