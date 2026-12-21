using System;

namespace KickOff.Core
{
    /// <summary>
    /// One piece's move. It names the piece by team and slot, not by reference,
    /// so the same command applies to any copy of the match.
    /// </summary>
    public readonly struct MoveCommand
    {
        public MoveCommand(Team team, int slot, Cell destination)
        {
            if (team != Team.Home && team != Team.Away)
                throw new ArgumentOutOfRangeException(nameof(team), team, "Unknown team.");
            if (slot < 0 || slot >= MatchState.PiecesPerTeam)
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot must be 0 to 4.");

            Team = team;
            Slot = (byte)slot;
            Destination = destination;
        }

        public Team Team { get; }

        /// <summary>0 for the goalkeeper, 1 to 4 for the outfield kickoff slots.</summary>
        public byte Slot { get; }

        public Cell Destination { get; }

        public bool CanApply(MatchState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));

            return Movement.IsLegalMove(state, state.GetPiece(Team, Slot), Destination);
        }

        /// <summary>
        /// Moves the piece for good. A carrier keeps the ball, and a piece that lands on
        /// the loose ball takes it (RULES.md 3.3).
        /// </summary>
        /// <exception cref="InvalidOperationException">The move is illegal. The state is unchanged.</exception>
        internal MoveResult Apply(MatchState state)
        {
            if (!CanApply(state))
                throw new InvalidOperationException($"{Team} slot {Slot} may not move to {Destination}.");

            Piece piece = state.GetPiece(Team, Slot);
            Cell from = piece.Cell;
            bool picksUpBall = state.BallCarrier == null && state.BallCell == Destination;

            state.PlacePiece(piece, Destination);
            piece.HasMoved = true;
            if (picksUpBall)
                state.GiveBall(piece);

            // Tackle (RULES.md 7.1): ending next to the opposing carrier contests at once.
            // A carrier moving next to opponents, or a piece that just took a loose ball, does not.
            ContestResult? tackle = null;
            Piece carrier = state.BallCarrier;
            if (carrier != null && carrier.Team != piece.Team && carrier.Cell.IsAdjacentTo(Destination))
            {
                ContestResult contest = Contests.Roll(state, ContestKind.Tackle, Destination, piece, carrier);
                tackle = contest;
                if (contest.TakerWon)
                    state.GiveBall(piece);
            }

            return new MoveResult(from, Destination, picksUpBall, tackle);
        }
    }
}
