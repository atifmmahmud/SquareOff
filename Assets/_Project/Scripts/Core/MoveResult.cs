namespace KickOff.Core
{
    /// <summary>What an applied <see cref="MoveCommand"/> did, for the view to show.</summary>
    public readonly struct MoveResult
    {
        internal MoveResult(Cell from, Cell to, bool pickedUpBall)
        {
            From = from;
            To = to;
            PickedUpBall = pickedUpBall;
        }

        public Cell From { get; }

        public Cell To { get; }

        /// <summary>True if the piece took the loose ball. False for a piece that already had it.</summary>
        public bool PickedUpBall { get; }
    }
}
