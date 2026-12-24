using System;
using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>
    /// Everything about a match that affects play. Read-only outside KickOff.Core.
    /// <see cref="ToBytes"/> is the canonical form and <see cref="ComputeHash"/> hashes it,
    /// so a new field belongs in both <see cref="ToBytes"/> and <see cref="FromBytes"/>.
    /// </summary>
    [Serializable]
    public sealed class MatchState
    {
        public const int PiecesPerTeam = 5;
        public const int PieceCount = 2 * PiecesPerTeam;
        public const int TurnsPerHalf = 20;
        public const int TotalTurns = 2 * TurnsPerHalf;

        private const byte FormatVersion = 1;
        private const byte None = 255;
        private const int KickoffCarrierSlot = 4;
        private const int HeaderLength = 13;
        private const int BytesPerPiece = 8;
        private const int EncodedLength = HeaderLength + PieceCount * BytesPerPiece;

        // Home's slots 0 to 4, then Away's.
        private Piece[] _pieces;
        private int _carrier;
        private int _kicker;

        // Zero while the ball is carried, so equal states have equal bytes.
        private byte _looseBall;

        private MatchState()
        {
        }

        /// <summary>1 to 40.</summary>
        public int TurnNumber { get; internal set; }

        public bool IsMatchOver { get; internal set; }

        /// <summary>True on the first turn after any kickoff (RULES.md 8.3).</summary>
        public bool IsKickoffTurn { get; internal set; }

        public int HomeScore { get; internal set; }

        public int AwayScore { get; internal set; }

        /// <summary>The xorshift state used by contests, never zero (RULES.md 7.4).</summary>
        public uint RandomState { get; internal set; }

        /// <summary>
        /// Null while the match is on. Once it is over: more goals win, equal scores are a
        /// draw (RULES.md 9.4). Derived from the score, so the hash already covers it.
        /// </summary>
        public MatchResult? Result
        {
            get
            {
                if (!IsMatchOver)
                    return null;
                if (HomeScore == AwayScore)
                    return MatchResult.Draw;
                return HomeScore > AwayScore ? MatchResult.HomeWin : MatchResult.AwayWin;
            }
        }

        /// <summary>The team with more goals once the match is over, or null while it is on or drawn.</summary>
        public Team? Winner
        {
            get
            {
                MatchResult? result = Result;
                if (result == MatchResult.HomeWin)
                    return Team.Home;
                return result == MatchResult.AwayWin ? Team.Away : (Team?)null;
            }
        }

        /// <summary>How many of its 10 turns the team to play is on in this half, 1 to 10 (RULES.md 9.1).</summary>
        public int TurnInHalf => ((TurnNumber - 1) % TurnsPerHalf) / 2 + 1;

        public int Half => TurnNumber <= TurnsPerHalf ? 1 : 2;

        /// <summary>Home takes the odd turns in the first half, Away in the second (RULES.md 9.1).</summary>
        public Team TeamToPlay => (TurnNumber % 2 == 1) == (Half == 1) ? Team.Home : Team.Away;

        public IReadOnlyList<Piece> Pieces => Array.AsReadOnly(_pieces);

        /// <summary>The piece with the ball, or null if the ball is loose.</summary>
        public Piece BallCarrier => _carrier < 0 ? null : _pieces[_carrier];

        public Cell BallCell => BallCarrier?.Cell ?? Cell.FromByte(_looseBall);

        /// <summary>The team with the ball, or null if the ball is loose.</summary>
        public Team? Possession => BallCarrier?.Team;

        /// <summary>The piece that kicked this turn, which may not move again, or null (RULES.md 3.1).</summary>
        public Piece Kicker => _kicker < 0 ? null : _pieces[_kicker];

        public bool HasKicked => _kicker >= 0;

        /// <summary>A match at its first kickoff, with the default stats of RULES.md 2.3.</summary>
        public static MatchState NewMatch(uint seed)
        {
            var state = new MatchState
            {
                _pieces = new Piece[PieceCount],
                TurnNumber = 1,
                RandomState = seed == 0 ? 1u : seed
            };

            for (int i = 0; i < PieceCount; i++)
            {
                int slot = i % PiecesPerTeam;
                PlayerStats stats = slot == 0 ? PlayerStats.DefaultGoalkeeper : PlayerStats.DefaultOutfield;
                state._pieces[i] = new Piece((Team)(i / PiecesPerTeam), slot, stats, default);
            }

            state.ResetToKickoff();
            return state;
        }

        /// <summary>The piece of this team in this slot.</summary>
        public Piece GetPiece(Team team, int slot)
        {
            if (slot < 0 || slot >= PiecesPerTeam)
                throw new ArgumentOutOfRangeException(nameof(slot), slot, "Slot must be 0 to 4.");

            return _pieces[(int)team * PiecesPerTeam + slot];
        }

        /// <summary>The piece standing on the cell, or null.</summary>
        public Piece PieceAt(Cell cell)
        {
            foreach (Piece piece in _pieces)
            {
                if (piece.Cell == cell)
                    return piece;
            }

            return null;
        }

        /// <summary>
        /// Puts every piece and the ball on their kickoff cells and clears the turn flags.
        /// Call it once TurnNumber is the kickoff turn: the team to play is the team that
        /// kicks off, both at half time and after a goal (RULES.md 8.1).
        /// </summary>
        internal void ResetToKickoff()
        {
            Team kickingOff = TeamToPlay;
            foreach (Piece piece in _pieces)
                piece.Cell = Board.KickoffCell(piece.Team, piece.Slot, kickingOff);

            ClearTurnFlags();
            GiveBall(GetPiece(kickingOff, KickoffCarrierSlot));
            IsKickoffTurn = true;
        }

        /// <summary>
        /// Finish Turn: the other turn number's team plays, with its pieces free to move.
        /// The 20th turn leads to the second half's kickoff (RULES.md 9.2) and a goal to the
        /// restart of RULES.md 8.1; after the 40th the match is over and the number stays at 40.
        /// </summary>
        /// <param name="goal">True if the turn ended on a goal, which was already added to the score.</param>
        internal void PassPlay(bool goal = false)
        {
            ClearTurnFlags();
            IsKickoffTurn = false;

            if (TurnNumber == TotalTurns)
            {
                IsMatchOver = true;
                return;
            }

            TurnNumber++;

            // The team to play after a goal is the one that did not just play, and Away takes
            // turn 21 whoever scored, so TeamToPlay is the kicking-off team either way.
            if (goal || TurnNumber == TurnsPerHalf + 1)
                ResetToKickoff();
        }

        /// <summary>
        /// RULES.md 7.3: if the carrier belongs to the team to play and 3 or more opponents are
        /// adjacent, the ball goes to the adjacent opponent with the highest stat as in 7.4
        /// (Save/Reach for a keeper in its own goal zone, else Strength), ties to the lowest cell byte. No roll and no random state used. Returns null if nothing happens.
        /// </summary>
        internal Turnover? ResolveSurroundedCarrier()
        {
            Piece carrier = BallCarrier;
            if (carrier == null || carrier.Team != TeamToPlay)
                return null;

            int adjacent = 0;
            Piece taker = null;
            int takerStat = 0;
            foreach (Piece piece in _pieces)
            {
                if (piece.Team == carrier.Team || !piece.Cell.IsAdjacentTo(carrier.Cell))
                    continue;

                adjacent++;
                int stat = Contests.StatOf(piece);
                if (taker == null
                    || stat > takerStat
                    || (stat == takerStat && piece.Cell.ToByte() < taker.Cell.ToByte()))
                {
                    taker = piece;
                    takerStat = stat;
                }
            }

            if (adjacent < 3)
                return null;

            var turnover = new Turnover(carrier.Team, carrier.Slot, carrier.Cell, taker.Slot, taker.Cell);
            GiveBall(taker);
            return turnover;
        }

        /// <summary>Adds a goal to the team's score (RULES.md 9.3).</summary>
        internal void AddGoal(Team scorer)
        {
            if (scorer == Team.Home)
                HomeScore++;
            else
                AwayScore++;
        }

        internal void ClearTurnFlags()
        {
            foreach (Piece piece in _pieces)
                piece.HasMoved = false;
            _kicker = -1;
        }

        /// <summary>Changes a piece's cell. Movement limits and picking up the ball are the caller's job.</summary>
        internal void PlacePiece(Piece piece, Cell cell)
        {
            Piece occupant = PieceAt(cell);
            if (occupant != null && occupant != piece)
                throw new InvalidOperationException($"{cell} is occupied.");

            piece.Cell = cell;
        }

        internal void GiveBall(Piece piece)
        {
            _carrier = IndexOf(piece);
            _looseBall = 0;
        }

        internal void SetLooseBall(Cell cell)
        {
            if (PieceAt(cell) != null)
                throw new InvalidOperationException($"A loose ball needs an empty cell, and {cell} is occupied.");

            _carrier = -1;
            _looseBall = cell.ToByte();
        }

        internal void SetKicker(Piece piece) => _kicker = IndexOf(piece);

        /// <summary>A deep copy that shares nothing that can change.</summary>
        public MatchState Clone()
        {
            var copy = (MatchState)MemberwiseClone();
            copy._pieces = Array.ConvertAll(_pieces, piece => piece.Clone());
            return copy;
        }

        /// <summary>32-bit FNV-1a of <see cref="ToBytes"/>: the same on every platform.</summary>
        public uint ComputeHash()
        {
            uint hash = 2166136261u;
            foreach (byte value in ToBytes())
                hash = unchecked((hash ^ value) * 16777619u);
            return hash;
        }

        public byte[] ToBytes()
        {
            var bytes = new byte[EncodedLength];
            int at = 0;
            bytes[at++] = FormatVersion;
            bytes[at++] = checked((byte)TurnNumber);
            bytes[at++] = ToByte(IsMatchOver);
            bytes[at++] = ToByte(IsKickoffTurn);
            bytes[at++] = checked((byte)HomeScore);
            bytes[at++] = checked((byte)AwayScore);
            for (int shift = 0; shift < 32; shift += 8)
                bytes[at++] = (byte)(RandomState >> shift);
            bytes[at++] = _carrier < 0 ? None : (byte)_carrier;
            bytes[at++] = _looseBall;
            bytes[at++] = _kicker < 0 ? None : (byte)_kicker;

            foreach (Piece piece in _pieces)
            {
                bytes[at++] = piece.Cell.ToByte();
                bytes[at++] = ToByte(piece.HasMoved);
                bytes[at++] = piece.Stats.MaxSideMovement;
                bytes[at++] = piece.Stats.MaxForwardMovement;
                bytes[at++] = piece.Stats.ShotPower;
                bytes[at++] = piece.Stats.KickAccuracy;
                bytes[at++] = piece.Stats.Strength;
                bytes[at++] = piece.Stats.SaveReach;
            }

            return bytes;
        }

        /// <summary>Reads what <see cref="ToBytes"/> wrote.</summary>
        /// <exception cref="FormatException">The bytes do not describe a possible state.</exception>
        public static MatchState FromBytes(byte[] bytes)
        {
            if (bytes == null)
                throw new ArgumentNullException(nameof(bytes));
            Require(bytes.Length == EncodedLength, "length");

            int at = 0;
            Require(bytes[at++] == FormatVersion, "format version");

            var state = new MatchState { _pieces = new Piece[PieceCount] };
            state.TurnNumber = bytes[at++];
            Require(state.TurnNumber >= 1 && state.TurnNumber <= TotalTurns, "turn number");
            state.IsMatchOver = ToBool(bytes[at++]);
            state.IsKickoffTurn = ToBool(bytes[at++]);
            state.HomeScore = bytes[at++];
            state.AwayScore = bytes[at++];
            for (int shift = 0; shift < 32; shift += 8)
                state.RandomState |= (uint)bytes[at++] << shift;
            Require(state.RandomState != 0, "random state");
            state._carrier = ToPieceIndex(bytes[at++]);
            state._looseBall = bytes[at++];
            state._kicker = ToPieceIndex(bytes[at++]);

            var occupied = new bool[Cell.Count];
            for (int i = 0; i < PieceCount; i++)
            {
                byte cell = bytes[at++];
                Require(cell < Cell.Count && !occupied[cell], "piece cell");
                occupied[cell] = true;
                bool hasMoved = ToBool(bytes[at++]);

                PlayerStats stats;
                try
                {
                    stats = new PlayerStats(
                        bytes[at++], bytes[at++], bytes[at++], bytes[at++], bytes[at++], bytes[at++]);
                }
                catch (ArgumentOutOfRangeException e)
                {
                    throw new FormatException("Invalid match state: stats.", e);
                }

                int slot = i % PiecesPerTeam;
                Require((slot == 0) == (stats.SaveReach > 0), "Save/Reach is for goalkeepers only");
                state._pieces[i] = new Piece((Team)(i / PiecesPerTeam), slot, stats, Cell.FromByte(cell))
                {
                    HasMoved = hasMoved
                };
            }

            bool ballIsValid = state._carrier < 0
                ? state._looseBall < Cell.Count && !occupied[state._looseBall]
                : state._looseBall == 0;
            Require(ballIsValid, "ball");

            return state;
        }

        private int IndexOf(Piece piece)
        {
            int index = Array.IndexOf(_pieces, piece);
            if (index < 0)
                throw new ArgumentException("The piece is not part of this match.", nameof(piece));
            return index;
        }

        private static byte ToByte(bool value) => value ? (byte)1 : (byte)0;

        private static bool ToBool(byte value)
        {
            Require(value <= 1, "flag");
            return value == 1;
        }

        private static int ToPieceIndex(byte value)
        {
            if (value == None)
                return -1;
            Require(value < PieceCount, "piece index");
            return value;
        }

        private static void Require(bool condition, string what)
        {
            if (!condition)
                throw new FormatException($"Invalid match state: {what}.");
        }
    }
}
