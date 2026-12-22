namespace KickOff.Core
{
    /// <summary>
    /// The ball passing to an adjacent opponent because the carrier was surrounded when its
    /// team finished its turn (RULES.md 7.3). Cells are where the two pieces stood.
    /// </summary>
    public readonly struct Turnover
    {
        public Turnover(Team from, int fromSlot, Cell fromCell, int toSlot, Cell toCell)
        {
            From = from;
            FromSlot = fromSlot;
            FromCell = fromCell;
            ToSlot = toSlot;
            ToCell = toCell;
        }

        /// <summary>The team that lost the ball. The other team took it.</summary>
        public Team From { get; }

        public int FromSlot { get; }

        public Cell FromCell { get; }

        /// <summary>The slot of the opponent that took the ball, in the other team.</summary>
        public int ToSlot { get; }

        public Cell ToCell { get; }

        public Team To => From == Team.Home ? Team.Away : Team.Home;
    }
}
