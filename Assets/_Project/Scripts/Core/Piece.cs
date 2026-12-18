using System;

namespace KickOff.Core
{
    /// <summary>One of the ten pieces. Read-only outside KickOff.Core.</summary>
    [Serializable]
    public sealed class Piece
    {
        private byte _cell;

        internal Piece(Team team, int slot, PlayerStats stats, Cell cell)
        {
            Team = team;
            Slot = slot;
            Stats = stats;
            Cell = cell;
        }

        public Team Team { get; }

        /// <summary>0 for the goalkeeper, 1 to 4 for the outfield kickoff slots.</summary>
        public int Slot { get; }

        public bool IsGoalkeeper => Slot == 0;

        public Cell Cell
        {
            get => Cell.FromByte(_cell);
            internal set => _cell = value.ToByte();
        }

        public PlayerStats Stats { get; internal set; }

        /// <summary>True once the piece has used its move this turn (RULES.md 3.1).</summary>
        public bool HasMoved { get; internal set; }

        internal Piece Clone() => (Piece)MemberwiseClone();
    }
}
