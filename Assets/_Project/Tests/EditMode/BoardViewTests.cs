using System;
using System.Linq;
using KickOff.Core;
using KickOff.View;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KickOff.Tests.EditMode
{
    public class BoardViewTests
    {
        private BoardView _view;

        [SetUp]
        public void SetUp() => _view = new GameObject("Board").AddComponent<BoardView>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_view.gameObject);

        private SpriteRenderer[] Sprites(string spriteName) => _view
            .GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.sprite.name == spriteName)
            .ToArray();

        [Test]
        public void DrawsPitchGoalCellsTenPiecesAndTheBall()
        {
            _view.Show(MatchState.NewMatch(1));

            Assert.That(Sprites("spr_pitch_a").Length + Sprites("spr_pitch_b").Length, Is.EqualTo(40));
            Assert.That(Sprites("spr_goal_home").Length, Is.EqualTo(4));
            Assert.That(Sprites("spr_goal_away").Length, Is.EqualTo(4));
            Assert.That(Sprites("spr_piece_home").Length, Is.EqualTo(4));
            Assert.That(Sprites("spr_piece_away").Length, Is.EqualTo(4));
            Assert.That(Sprites("spr_piece_home_keeper").Length, Is.EqualTo(1));
            Assert.That(Sprites("spr_piece_away_keeper").Length, Is.EqualTo(1));
            Assert.That(Sprites("spr_ball").Length, Is.EqualTo(1));
        }

        [Test]
        public void PiecesStandOnTheirStateCellsAndShowingAgainAddsNothing()
        {
            MatchState state = MatchState.NewMatch(1);
            _view.Show(state);
            int objects = _view.transform.childCount;

            _view.Show(state);

            Assert.That(_view.transform.childCount, Is.EqualTo(objects));
            Vector2 keeper = Sprites("spr_piece_home_keeper").Single().transform.localPosition;
            Assert.That(keeper, Is.EqualTo(BoardLayout.CellToWorld(state.GetPiece(Team.Home, 0).Cell)));
        }

        [Test]
        public void HasNoPhysicsComponents()
        {
            _view.Show(MatchState.NewMatch(1));

            Type[] types = _view.GetComponentsInChildren<Component>()
                .Select(component => component.GetType())
                .Distinct()
                .ToArray();

            Assert.That(types, Is.EquivalentTo(new[] { typeof(Transform), typeof(BoardView), typeof(SpriteRenderer) }));
        }

        [Test]
        public void ShowingNoStateThrows()
        {
            Assert.Throws<ArgumentNullException>(() => _view.Show(null));
        }

        [Test]
        public void MarksTheSelectedCellAndItsDestinationsAndClearsThem()
        {
            _view.Show(MatchState.NewMatch(1));

            _view.ShowSelection(Cell.Parse("c4"), new[] { Cell.Parse("c5"), Cell.Parse("c6") });

            Assert.That((Vector2)Sprites("spr_highlight_selected").Single().transform.localPosition,
                Is.EqualTo(BoardLayout.CellToWorld(Cell.Parse("c4"))));
            Assert.That(Sprites("spr_highlight_valid").Length, Is.EqualTo(2));

            _view.ShowSelection(null, Array.Empty<Cell>());

            Assert.That(Sprites("spr_highlight_selected"), Is.Empty);
            Assert.That(Sprites("spr_highlight_valid"), Is.Empty);
        }

        [Test]
        public void GreysOnlyAPieceThatHasMoved()
        {
            MatchState state = MatchState.NewMatch(1);
            new MoveCommand(Team.Home, 1, Cell.Parse("b4")).Apply(state);

            _view.Show(state);

            SpriteRenderer[] home = Sprites("spr_piece_home");
            Assert.That(home.Single(r => r.name == "Home 1").color, Is.Not.EqualTo(Color.white));
            Assert.That(home.Where(r => r.name != "Home 1").Select(r => r.color), Is.All.EqualTo(Color.white));
        }

        [Test]
        public void SelectionBeforeAStateOrWithoutCellsThrows()
        {
            Assert.Throws<InvalidOperationException>(() => _view.ShowSelection(null, Array.Empty<Cell>()));
            _view.Show(MatchState.NewMatch(1));
            Assert.Throws<ArgumentNullException>(() => _view.ShowSelection(null, null));
        }

        [Test]
        public void TheMatchSceneIsTheOneThatGetsBuilt()
        {
            string[] built = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

            Assert.That(built, Is.EqualTo(new[] { "Assets/_Project/Scenes/Match.unity" }));
            Assert.That(AssetDatabase.GetDependencies(built[0]),
                Has.Member("Assets/_Project/Scripts/App/MatchBootstrapper.cs"));
        }
    }
}
