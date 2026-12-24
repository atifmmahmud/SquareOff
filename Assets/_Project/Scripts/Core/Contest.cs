using System;

namespace KickOff.Core
{
    /// <summary>The three ways a contest for the ball arises (RULES.md 7.4).</summary>
    public enum ContestKind : byte
    {
        Tackle = 0,
        Interception = 1,
        Save = 2
    }

    /// <summary>
    /// One rolled contest, for the view and UI. The taker is the piece trying to win the ball,
    /// the defender the piece that has it (or kicked it). Pieces are named by team and slot.
    /// </summary>
    public readonly struct ContestResult
    {
        internal ContestResult(
            ContestKind kind, Cell cell, Piece taker, Piece defender,
            int takerStat, int defenderStat, int roll,
            bool takerUsedSaveReach = false, bool defenderUsedSaveReach = false)
        {
            Kind = kind;
            Cell = cell;
            TakerTeam = taker.Team;
            TakerSlot = taker.Slot;
            DefenderTeam = defender.Team;
            DefenderSlot = defender.Slot;
            TakerStat = takerStat;
            DefenderStat = defenderStat;
            Roll = roll;
            TakerUsedSaveReach = takerUsedSaveReach;
            DefenderUsedSaveReach = defenderUsedSaveReach;
        }

        public ContestKind Kind { get; }

        /// <summary>The cell where it happened: the tackler's, the interceptor's or the cell where the save is made.</summary>
        public Cell Cell { get; }

        public Team TakerTeam { get; }

        public int TakerSlot { get; }

        public Team DefenderTeam { get; }

        public int DefenderSlot { get; }

        /// <summary>A in RULES.md 7.4: Strength, or Save/Reach for a keeper in its own goal zone.</summary>
        public int TakerStat { get; }

        /// <summary>B in RULES.md 7.4.</summary>
        public int DefenderStat { get; }

        /// <summary>The roll, 0 to A + B - 1.</summary>
        public int Roll { get; }

        /// <summary>True if A is Save/Reach (a keeper in its own goal zone), for display.</summary>
        public bool TakerUsedSaveReach { get; }

        /// <summary>True if B is Save/Reach (a keeper in its own goal zone), for display.</summary>
        public bool DefenderUsedSaveReach { get; }

        public bool TakerWon => Roll < TakerStat;

        /// <summary>The taker's chance, in percent, for display.</summary>
        public int TakerPercent => 100 * TakerStat / (TakerStat + DefenderStat);
    }

    /// <summary>Contest odds and the seeded roll (RULES.md 4.2 and 7.4).</summary>
    public static class Contests
    {
        /// <summary>The stat a piece contests with where it stands now (RULES.md 4.2).</summary>
        public static int StatOf(Piece piece)
        {
            if (piece == null)
                throw new ArgumentNullException(nameof(piece));

            return UsesSaveReach(piece) ? piece.Stats.SaveReach : piece.Stats.Strength;
        }

        /// <summary>True if the piece contests with Save/Reach where it stands now (RULES.md 4.2).</summary>
        public static bool UsesSaveReach(Piece piece)
        {
            if (piece == null)
                throw new ArgumentNullException(nameof(piece));

            return piece.IsGoalkeeper && Board.IsInGoalZone(piece.Team, piece.Cell);
        }

        /// <summary>
        /// The next state of the xorshift32 generator (RULES.md 7.4). Zero maps to 1 so the
        /// generator never sticks.
        /// </summary>
        public static uint Next(uint x)
        {
            if (x == 0)
                x = 1;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            return x;
        }

        /// <summary>Rolls one contest: advances the match's random state once and returns the result.</summary>
        internal static ContestResult Roll(
            MatchState state, ContestKind kind, Cell cell, Piece taker, Piece defender)
        {
            int a = StatOf(taker);
            int b = StatOf(defender);
            uint x = Next(state.RandomState);
            state.RandomState = x;
            return new ContestResult(
                kind, cell, taker, defender, a, b, (int)(x % (uint)(a + b)),
                UsesSaveReach(taker), UsesSaveReach(defender));
        }
    }
}
