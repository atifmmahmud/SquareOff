using System;
using System.Linq;
using KickOff.Core;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    public class MatchStateTests
    {
        private static readonly Action<MatchState>[] Changes =
        {
            s => s.TurnNumber = 2,
            s => s.IsMatchOver = true,
            s => s.IsKickoffTurn = false,
            s => s.HomeScore = 1,
            s => s.AwayScore = 1,
            s => s.RandomState = 0x01000001u,
            s => s.GiveBall(s.GetPiece(Team.Home, 1)),
            s => s.SetLooseBall(Cell.Parse("a1")),
            s => s.SetKicker(s.GetPiece(Team.Home, 4)),
            s => s.PlacePiece(s.GetPiece(Team.Home, 1), Cell.Parse("a3")),
            s => s.GetPiece(Team.Away, 3).HasMoved = true,
            s => s.GetPiece(Team.Home, 1).Stats = new PlayerStats(2, 2, 5, 5, 5, 0),
            s => s.GetPiece(Team.Home, 1).Stats = new PlayerStats(1, 3, 5, 5, 5, 0),
            s => s.GetPiece(Team.Home, 1).Stats = new PlayerStats(1, 2, 6, 5, 5, 0),
            s => s.GetPiece(Team.Home, 1).Stats = new PlayerStats(1, 2, 5, 6, 5, 0),
            s => s.GetPiece(Team.Home, 1).Stats = new PlayerStats(1, 2, 5, 5, 6, 0),
            s => s.GetPiece(Team.Home, 0).Stats = new PlayerStats(2, 1, 7, 3, 5, 8)
        };

        private static string[] Positions(MatchState state, Team team) =>
            Enumerable.Range(0, 5).Select(slot => state.GetPiece(team, slot).Cell.ToString()).ToArray();

        private static Cell At(string name) => Cell.Parse(name);

        [Test]
        public void NewMatch_IsHomesKickoff()
        {
            MatchState state = MatchState.NewMatch(1);

            CollectionAssert.AreEqual(new[] { "c1", "b3", "e3", "d3", "c4" }, Positions(state, Team.Home));
            CollectionAssert.AreEqual(new[] { "d8", "e6", "b6", "d7", "c7" }, Positions(state, Team.Away));
            Assert.AreSame(state.GetPiece(Team.Home, 4), state.BallCarrier);
            Assert.AreEqual(At("c4"), state.BallCell);
            Assert.AreEqual(Team.Home, state.Possession);
            Assert.AreEqual(Team.Home, state.TeamToPlay);
            Assert.AreEqual(1, state.TurnNumber);
            Assert.AreEqual(1, state.Half);
            Assert.IsTrue(state.IsKickoffTurn);
            Assert.IsFalse(state.IsMatchOver);
            Assert.IsFalse(state.HasKicked);
            Assert.IsNull(state.Kicker);
            Assert.AreEqual(0, state.HomeScore);
            Assert.AreEqual(0, state.AwayScore);
        }

        [Test]
        public void ResetToKickoff_ForAway_UsesAwaysCellsAndClearsTheTurn()
        {
            MatchState state = MatchState.NewMatch(1);
            state.GetPiece(Team.Home, 1).HasMoved = true;
            state.SetKicker(state.GetPiece(Team.Home, 4));
            state.SetLooseBall(At("a5"));
            state.TurnNumber = 21;

            state.ResetToKickoff();

            CollectionAssert.AreEqual(new[] { "c1", "b3", "e3", "c2", "d2" }, Positions(state, Team.Home));
            CollectionAssert.AreEqual(new[] { "d8", "e6", "b6", "c6", "d5" }, Positions(state, Team.Away));
            Assert.AreSame(state.GetPiece(Team.Away, 4), state.BallCarrier);
            Assert.IsTrue(state.Pieces.All(p => !p.HasMoved));
            Assert.IsNull(state.Kicker);
            Assert.IsTrue(state.IsKickoffTurn);
        }

        [Test]
        public void KickoffCells_AwayIsHomeRotatedHalfATurn()
        {
            foreach (Team kickingOff in new[] { Team.Home, Team.Away })
            {
                Team other = kickingOff == Team.Home ? Team.Away : Team.Home;
                for (int slot = 0; slot < 5; slot++)
                {
                    Cell home = Board.KickoffCell(Team.Home, slot, kickingOff);
                    Cell away = Board.KickoffCell(Team.Away, slot, other);
                    Assert.AreEqual(new Cell(5 - home.Column, 9 - home.Row), away);
                }
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Kickoff_NoDefenderIsAdjacentToTheCarrier(int turn)
        {
            MatchState state = MatchState.NewMatch(1);
            state.TurnNumber = turn;
            state.ResetToKickoff();

            Assert.IsFalse(state.Pieces.Any(
                p => p.Team != state.TeamToPlay && p.Cell.IsAdjacentTo(state.BallCell)));
            Assert.AreEqual(10, state.Pieces.Select(p => p.Cell).Distinct().Count());
        }

        [Test]
        public void EveryPiece_HasTheDefaultStatsForItsRole()
        {
            MatchState state = MatchState.NewMatch(1);

            Assert.AreEqual(10, state.Pieces.Count);
            Assert.AreEqual(2, state.Pieces.Count(p => p.IsGoalkeeper));
            foreach (Piece piece in state.Pieces)
            {
                Assert.AreEqual(
                    piece.IsGoalkeeper ? PlayerStats.DefaultGoalkeeper : PlayerStats.DefaultOutfield,
                    piece.Stats);
            }
        }

        [TestCase(1, 1, Team.Home)]
        [TestCase(2, 1, Team.Away)]
        [TestCase(19, 1, Team.Home)]
        [TestCase(20, 1, Team.Away)]
        [TestCase(21, 2, Team.Away)]
        [TestCase(22, 2, Team.Home)]
        [TestCase(40, 2, Team.Home)]
        public void HalfAndTeamToPlay_FollowTheTurnNumber(int turn, int half, Team team)
        {
            MatchState state = MatchState.NewMatch(1);
            state.TurnNumber = turn;

            Assert.AreEqual(half, state.Half);
            Assert.AreEqual(team, state.TeamToPlay);
        }

        [TestCase(0u, 1u)]
        [TestCase(1u, 1u)]
        [TestCase(uint.MaxValue, uint.MaxValue)]
        public void Seed_ZeroIsReplacedByOne(uint seed, uint expected)
        {
            Assert.AreEqual(expected, MatchState.NewMatch(seed).RandomState);
        }

        [Test]
        public void PieceAt_FindsThePieceOrNull()
        {
            MatchState state = MatchState.NewMatch(1);

            Assert.AreSame(state.GetPiece(Team.Away, 0), state.PieceAt(At("d8")));
            Assert.IsNull(state.PieceAt(At("a1")));
        }

        [TestCase(-1)]
        [TestCase(5)]
        public void GetPiece_InvalidSlot_Throws(int slot)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MatchState.NewMatch(1).GetPiece(Team.Home, slot));
        }

        [Test]
        public void Ball_FollowsItsCarrierAndCanBeLoose()
        {
            MatchState state = MatchState.NewMatch(1);
            state.PlacePiece(state.BallCarrier, At("c5"));
            Assert.AreEqual(At("c5"), state.BallCell);

            state.SetLooseBall(At("f8"));
            Assert.IsNull(state.BallCarrier);
            Assert.IsNull(state.Possession);
            Assert.AreEqual(At("f8"), state.BallCell);
        }

        [Test]
        public void Occupancy_IsEnforced()
        {
            MatchState state = MatchState.NewMatch(1);
            Piece piece = state.GetPiece(Team.Home, 1);
            Piece stranger = MatchState.NewMatch(1).GetPiece(Team.Home, 1);

            Assert.Throws<InvalidOperationException>(() => state.PlacePiece(piece, At("e3")));
            Assert.Throws<InvalidOperationException>(() => state.SetLooseBall(At("e3")));
            Assert.DoesNotThrow(() => state.PlacePiece(piece, piece.Cell));
            Assert.Throws<ArgumentException>(() => state.GiveBall(stranger));
        }

        [Test]
        public void Clone_IsEqualAndSharesNothing()
        {
            MatchState original = MatchState.NewMatch(7);
            byte[] before = original.ToBytes();
            MatchState copy = original.Clone();

            CollectionAssert.AreEqual(before, copy.ToBytes());
            for (int i = 0; i < MatchState.PieceCount; i++)
                Assert.AreNotSame(original.Pieces[i], copy.Pieces[i]);

            copy.PlacePiece(copy.GetPiece(Team.Home, 1), At("a5"));
            copy.GetPiece(Team.Away, 2).HasMoved = true;
            copy.GiveBall(copy.GetPiece(Team.Away, 2));
            copy.HomeScore = 3;

            CollectionAssert.AreEqual(before, original.ToBytes());
        }

        [Test]
        public void ComputeHash_IsPinned()
        {
            // FNV-1a of the opening state, worked out separately from RULES.md. If this changes,
            // clients on different builds would report a desync.
            Assert.AreEqual(576835327u, MatchState.NewMatch(1).ComputeHash());
        }

        [Test]
        public void EveryPartOfTheState_ChangesTheHashAndSurvivesCopying()
        {
            uint untouched = MatchState.NewMatch(1).ComputeHash();
            for (int i = 0; i < Changes.Length; i++)
            {
                MatchState state = MatchState.NewMatch(1);
                Changes[i](state);
                byte[] bytes = state.ToBytes();

                Assert.AreNotEqual(untouched, state.ComputeHash(), $"change {i}");
                CollectionAssert.AreEqual(bytes, MatchState.FromBytes(bytes).ToBytes(), $"change {i}");
                CollectionAssert.AreEqual(bytes, state.Clone().ToBytes(), $"change {i}");
            }
        }

        [Test]
        public void FromBytes_RestoresTheState()
        {
            MatchState state = MatchState.NewMatch(0xDEADBEEF);
            state.SetKicker(state.BallCarrier);
            state.SetLooseBall(At("f8"));

            MatchState restored = MatchState.FromBytes(state.ToBytes());

            Assert.AreEqual(0xDEADBEEF, restored.RandomState);
            Assert.AreEqual(At("f8"), restored.BallCell);
            Assert.IsNull(restored.BallCarrier);
            Assert.AreSame(restored.GetPiece(Team.Home, 4), restored.Kicker);
            Assert.AreEqual(state.ComputeHash(), restored.ComputeHash());
        }

        // A 13 byte header, then 8 bytes per piece.
        [TestCase(0, 2)] // version
        [TestCase(1, 0)] // turn too low
        [TestCase(1, 41)] // turn too high
        [TestCase(2, 2)] // flag
        [TestCase(10, 10)] // carrier index
        [TestCase(11, 5)] // loose cell set while the ball is carried
        [TestCase(12, 10)] // kicker index
        [TestCase(13, 48)] // cell off the pitch
        [TestCase(21, 2)] // two pieces on c1
        [TestCase(15, 4)] // stat out of range
        [TestCase(28, 1)] // outfield Save/Reach
        public void FromBytes_InvalidByte_Throws(int offset, int value)
        {
            byte[] bytes = MatchState.NewMatch(1).ToBytes();
            bytes[offset] = (byte)value;

            Assert.Throws<FormatException>(() => MatchState.FromBytes(bytes));
        }

        [Test]
        public void FromBytes_WrongLength_Throws()
        {
            byte[] bytes = MatchState.NewMatch(1).ToBytes();

            Assert.Throws<ArgumentNullException>(() => MatchState.FromBytes(null));
            Assert.Throws<FormatException>(() => MatchState.FromBytes(bytes.Take(bytes.Length - 1).ToArray()));
        }

        [Test]
        public void FromBytes_ZeroRandomState_Throws()
        {
            byte[] bytes = MatchState.NewMatch(1).ToBytes();
            bytes[6] = 0;

            Assert.Throws<FormatException>(() => MatchState.FromBytes(bytes));
        }

        [Test]
        public void FromBytes_LooseBallUnderAPiece_Throws()
        {
            byte[] bytes = MatchState.NewMatch(1).ToBytes();
            bytes[10] = 255; // loose
            bytes[11] = 2; // c1, where the Home keeper stands

            Assert.Throws<FormatException>(() => MatchState.FromBytes(bytes));
        }
    }
}
