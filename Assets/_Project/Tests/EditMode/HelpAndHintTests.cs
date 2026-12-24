using System.Linq;
using KickOff.App;
using KickOff.Core;
using KickOff.UI;
using KickOff.View;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KickOff.Tests.EditMode
{
    /// <summary>KO-028: the How to play guide, the first-turn hints and the two KO-027 review fixes.</summary>
    public class HelpAndHintTests
    {
        // The IBM Plex SDF assets hold printable ASCII, Latin-1 and these (docs/art/STYLE.md, ArtKitGenerator.CharacterSet).
        private const string ExtraAtlasCharacters = "\u2013\u2014\u2018\u2019\u201c\u201d\u2022\u2026\u2190\u2191\u2192\u2193\u2212";

        private static bool InAtlas(char c) => c <= '\u00ff' || ExtraAtlasCharacters.IndexOf(c) >= 0;

        private static void AssertAtlasSafe(string text, string what)
        {
            foreach (char c in text)
                Assert.That(InAtlas(c), Is.True, $"{what}: U+{(int)c:X4} is not in the font atlas");
        }

        // ----- The guide -----

        [Test]
        public void TheGuideHasTheFourSectionsInOrder()
        {
            Assert.That(HelpModel.Pages.Select(p => p.Title), Is.EqualTo(new[] { "Move", "Kick", "Contests", "Goals and turns" }));
            Assert.That(HelpModel.Pages.Select(p => p.Diagram).Distinct().Count(), Is.EqualTo(4), "a picture each");
        }

        [Test]
        public void ItOpensOnTheFirstPageAndNavigationStopsAtBothEnds()
        {
            var help = new HelpModel();
            Assert.That(help.IsOpen, Is.False);

            help.Open();
            Assert.That(help.PageIndex, Is.Zero);
            Assert.That(help.CanBack, Is.False);
            help.Back();
            Assert.That(help.PageIndex, Is.Zero);

            for (int i = 0; i < 10; i++)
                help.Next();
            Assert.That(help.PageIndex, Is.EqualTo(help.PageCount - 1));
            Assert.That(help.CanNext, Is.False);
            Assert.That(help.PageCounter, Is.EqualTo($"Page {help.PageCount} of {help.PageCount}"));

            help.Back();
            Assert.That(help.PageIndex, Is.EqualTo(help.PageCount - 2));
        }

        [Test]
        public void ReopeningStartsAgainAndNavigationDoesNothingWhileClosed()
        {
            var help = new HelpModel();
            help.Next();
            Assert.That(help.PageIndex, Is.Zero);

            help.Open();
            help.Next();
            help.Close();
            Assert.That(help.IsOpen, Is.False);
            help.Next();
            Assert.That(help.PageIndex, Is.EqualTo(1));

            help.Open();
            Assert.That(help.PageIndex, Is.Zero);
        }

        [Test]
        public void OpeningAnOpenGuideDoesNotJumpBackToPageOne()
        {
            var help = new HelpModel();
            help.Open();
            help.Next();

            help.Open();

            Assert.That(help.PageIndex, Is.EqualTo(1));
        }

        [Test]
        public void ChangedIsRaisedOnlyWhenSomethingChanged()
        {
            var help = new HelpModel();
            int changes = 0;
            help.Changed += () => changes++;

            help.Close();
            help.Back();
            Assert.That(changes, Is.Zero);

            help.Open();
            help.Next();
            help.Back();
            help.Close();
            Assert.That(changes, Is.EqualTo(4));
        }

        [Test]
        public void EveryPageHasPlainTextInTheFontAtlasAndStatesItsRule()
        {
            foreach (HelpPage page in HelpModel.Pages)
            {
                Assert.That(page.Title, Is.Not.Empty);
                Assert.That(page.Body.Length, Is.InRange(150, 900), page.Title);
                AssertAtlasSafe(page.Title + page.Body, page.Title);
            }

            string all = string.Join("\n", HelpModel.Pages.Select(p => p.Body));
            Assert.That(all, Does.Contain("final"), "RULES.md 3.1: no undo");
            Assert.That(all, Does.Contain("once per turn"), "RULES.md 3.1");
            Assert.That(all, Does.Contain("cannot move later in that turn"), "RULES.md 3.1");
            Assert.That(all, Does.Contain("tap it again"), "RULES.md 5.1: two taps to aim");
            Assert.That(all, Does.Contain("short pass of 2 cells"), "RULES.md 5.2: a tap is distance 2");
            Assert.That(all, Does.Contain("1 column sideways and 2 rows"), "RULES.md 2.3 and 3.2: outfield reach");
            Assert.That(all, Does.Contain("3 or more opponents"), "RULES.md 7.3");
            Assert.That(all, Does.Contain("20 turns, 10 for each team"), "RULES.md 9.1");
            Assert.That(all, Does.Contain("Start turn"), "RULES.md 9.3");
            Assert.That(all, Does.Contain("draw"), "RULES.md 9.4");
        }

        [Test]
        public void HelpAndHintLabelsAndHintsAreAtlasSafe()
        {
            AssertAtlasSafe(HelpModel.Title + HelpModel.BackLabel + HelpModel.NextLabel + HelpModel.CloseLabel, "help labels");
            AssertAtlasSafe(HudModel.HelpLabel + HudModel.HintDismissLabel, "hud labels");
            foreach (HintId id in System.Enum.GetValues(typeof(HintId)))
            {
                string text = HintModel.TextFor(id);
                Assert.That(text, Is.Not.Empty, id.ToString());
                Assert.That(text.Length, Is.LessThanOrEqualTo(100), $"{id} must fit three lines at 360 px");
                AssertAtlasSafe(text, id.ToString());
            }
        }

        // ----- Menu and in-match navigation -----

        [Test]
        public void TheGuideOpensFromTheMenuAndCloseReturnsToTheMenu()
        {
            var menu = new MenuModel();

            menu.PressHowToPlay();
            Assert.That(menu.Screen, Is.EqualTo(AppScreen.HowToPlay));
            Assert.That(menu.HowToPlayVisible, Is.True);
            Assert.That(menu.Help.IsOpen, Is.True);
            menu.Help.Next();
            Assert.That(menu.Help.PageIndex, Is.EqualTo(1));

            menu.PressBack();

            Assert.That(menu.Screen, Is.EqualTo(AppScreen.Menu));
            Assert.That(menu.HowToPlayVisible, Is.False);
            Assert.That(menu.Help.IsOpen, Is.False);
        }

        [Test]
        public void TheGuideOpensInAMatchBlocksThePitchAndCloseReturnsToTheMatch()
        {
            var menu = new MenuModel();
            menu.PressPlayLocal();
            Assert.That(menu.BlocksPitch, Is.False);

            menu.OpenHelpInMatch();
            Assert.That(menu.Screen, Is.EqualTo(AppScreen.InMatch), "still the match underneath");
            Assert.That(menu.HowToPlayVisible, Is.True);
            Assert.That(menu.MenuVisible, Is.False);
            Assert.That(menu.BlocksPitch, Is.True);

            menu.PressBack();

            Assert.That(menu.Screen, Is.EqualTo(AppScreen.InMatch));
            Assert.That(menu.HowToPlayVisible, Is.False);
            Assert.That(menu.BlocksPitch, Is.False);
        }

        [Test]
        public void OpeningHelpInAMatchNeverStartsOrEndsOne()
        {
            var menu = new MenuModel();
            int starts = 0, leaves = 0;
            menu.PlayLocalRequested += () => starts++;
            menu.MatchLeft += () => leaves++;

            menu.OpenHelpInMatch();
            Assert.That(menu.Help.IsOpen, Is.False, "not in a match: nothing to open over");

            menu.PressPlayLocal();
            menu.OpenHelpInMatch();
            menu.PressBack();

            Assert.That(starts, Is.EqualTo(1));
            Assert.That(leaves, Is.Zero);
        }

        [Test]
        public void LeavingAMatchClosesTheGuide()
        {
            var menu = new MenuModel();
            menu.PressPlayLocal();
            menu.OpenHelpInMatch();

            menu.LeaveMatch();

            Assert.That(menu.Help.IsOpen, Is.False);
            Assert.That(menu.Screen, Is.EqualTo(AppScreen.Menu));
        }

        [Test]
        public void TheHelpButtonOnTheHudOnlyAsksForTheGuide()
        {
            var hud = new HudModel();
            int requests = 0;
            hud.HelpRequested += () => requests++;
            MatchState state = MatchState.NewMatch(1);
            hud.Refresh(state, null, null, true);
            string message = hud.MessageText;
            bool finishEnabled = hud.FinishEnabled;

            hud.PressHelp();

            Assert.That(hud.HelpVisible, Is.True);
            Assert.That(requests, Is.EqualTo(1));
            Assert.That(hud.MessageText, Is.EqualTo(message));
            Assert.That(hud.FinishEnabled, Is.EqualTo(finishEnabled));
            Assert.That(hud.IsConfirming, Is.False);
        }

        [Test]
        public void HelpOpenedMidTurnLeavesTheMatchAndTheControllerExactlyAsTheyWere()
        {
            var view = new GameObject("Board").AddComponent<BoardView>();
            try
            {
                view.ReducedMotion = true;
                var match = new Match(1);
                var controller = new MatchController(match, view);
                var menu = new MenuModel();
                menu.PressPlayLocal();
                controller.Press(Cell.Parse("c4"));
                controller.Press(Cell.Parse("c4"));
                Piece selected = controller.SelectedPiece;
                byte? aim = controller.AimDirection;
                uint hash = match.State.ComputeHash();
                int turn = match.State.TurnNumber;
                Assert.That(controller.IsAiming, Is.True);

                menu.OpenHelpInMatch();
                menu.Help.Next();
                menu.Help.Next();
                menu.PressBack();

                Assert.That(match.State.ComputeHash(), Is.EqualTo(hash));
                Assert.That(match.State.TurnNumber, Is.EqualTo(turn));
                Assert.That(controller.SelectedPiece, Is.SameAs(selected));
                Assert.That(controller.IsAiming, Is.True);
                Assert.That(controller.AimDirection, Is.EqualTo(aim));
                Assert.That(menu.BlocksPitch, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        // ----- First-turn hints -----

        private static HintObservation Turn1(
            bool selected = false, bool hasBall = false, bool aiming = false, bool moved = false, bool kicked = false) =>
            new HintObservation
            {
                TurnNumber = 1, Selected = selected, SelectedHasBall = hasBall, Aiming = aiming, Moved = moved, Kicked = kicked
            };

        [Test]
        public void HintsAreOnByDefaultAndStartWithSelectingAPiece()
        {
            var hints = new HintModel();

            hints.Observe(Turn1());

            Assert.That(hints.HintsEnabled, Is.True);
            Assert.That(hints.Current, Is.EqualTo(HintId.Select));
            Assert.That(hints.Text, Is.EqualTo(HintModel.TextFor(HintId.Select)));
        }

        [Test]
        public void HintsFollowSelectMoveFinish()
        {
            var hints = new HintModel();
            hints.Observe(Turn1());
            hints.Observe(Turn1(selected: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.Move));

            hints.Observe(Turn1(moved: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.Finish));
        }

        [Test]
        public void ACarrierGetsTheAimAndKickHints()
        {
            var hints = new HintModel();
            hints.Observe(Turn1());

            hints.Observe(Turn1(selected: true, hasBall: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.CarrierMove));
            Assert.That(hints.Text, Does.Contain("aim a kick"));

            hints.Observe(Turn1(selected: true, hasBall: true, aiming: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.Aim));

            hints.Observe(Turn1(kicked: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.Finish));
        }

        [Test]
        public void EachHintShowsOnceEvenIfThePlayerBacksUp()
        {
            var hints = new HintModel();
            hints.Observe(Turn1());
            hints.Observe(Turn1(selected: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.Move));

            // Deselect: Select was shown already, so nothing shows.
            hints.Observe(Turn1());
            Assert.That(hints.Current, Is.Null);

            // Select again: Move was shown already.
            hints.Observe(Turn1(selected: true));
            Assert.That(hints.Current, Is.Null);
            Assert.That(hints.Text, Is.Null);
        }

        [Test]
        public void ADismissedHintStaysGoneAndTheNextOneStillComes()
        {
            var hints = new HintModel();
            hints.Observe(Turn1());
            hints.Dismiss();
            Assert.That(hints.Current, Is.Null);

            hints.Observe(Turn1());
            Assert.That(hints.Current, Is.Null, "dismissed, not shown again");

            hints.Observe(Turn1(selected: true));
            Assert.That(hints.Current, Is.EqualTo(HintId.Move));
        }

        [Test]
        public void DismissingWithNothingShownDoesNothing()
        {
            var hints = new HintModel();

            Assert.DoesNotThrow(hints.Dismiss);
            hints.Observe(Turn1());
            Assert.That(hints.Current, Is.EqualTo(HintId.Select));
        }

        [Test]
        public void AfterTheFirstTurnNoHintEverComesBackEvenInANewMatch()
        {
            var hints = new HintModel();
            hints.Observe(Turn1());
            hints.Observe(new HintObservation { TurnNumber = 2 });
            Assert.That(hints.Completed, Is.True);
            Assert.That(hints.Current, Is.Null);

            // A second match starts on turn 1 again.
            hints.Observe(Turn1());
            hints.Observe(Turn1(selected: true));

            Assert.That(hints.Current, Is.Null);
            Assert.That(hints.Text, Is.Null);
        }

        [Test]
        public void TurningHintsOffHidesThemWithoutUsingThemUp()
        {
            var hints = new HintModel { HintsEnabled = false };

            hints.Observe(Turn1());
            Assert.That(hints.Text, Is.Null);
            Assert.That(hints.Current, Is.Null);

            hints.HintsEnabled = true;
            hints.Observe(Turn1());
            Assert.That(hints.Current, Is.EqualTo(HintId.Select));
        }

        [Test]
        public void TurningHintsOffHidesTheOneOnShow()
        {
            var hints = new HintModel();
            hints.Observe(Turn1());
            hints.HintsEnabled = false;

            Assert.That(hints.Text, Is.Null);
        }

        // ----- Hints on the message line -----

        private static MatchState KickoffState() => MatchState.NewMatch(1);

        private static Turnover SomeTurnover() => new Turnover(Team.Home, 4, Cell.Parse("c5"), 2, Cell.Parse("d4"));

        [Test]
        public void AHintFillsAnEmptyMessageLineAndCanBeDismissed()
        {
            var hud = new HudModel();
            int dismissed = 0;
            hud.HintDismissed += () => dismissed++;

            hud.Refresh(KickoffState(), null, null, true, false, null, "A hint");
            Assert.That(hud.MessageText, Is.EqualTo("A hint"));
            Assert.That(hud.HintVisible, Is.True);

            hud.DismissHint();
            Assert.That(dismissed, Is.EqualTo(1));

            hud.Refresh(KickoffState(), null, null, true, false, null, null);
            Assert.That(hud.HintVisible, Is.False);
            Assert.That(hud.MessageText, Is.Empty);
            hud.DismissHint();
            Assert.That(dismissed, Is.EqualTo(1), "nothing to dismiss");
        }

        [Test]
        public void AHintNeverOverridesAGoalANoticeATurnoverOrStartTurn()
        {
            var hud = new HudModel();
            MatchState state = KickoffState();

            hud.Refresh(state, Team.Away, null, true, true, null, "A hint");
            Assert.That(hud.MessageText, Does.StartWith("Goal for Away"));
            Assert.That(hud.HintVisible, Is.False);

            hud.Refresh(state, null, null, true, false, "Too far for that piece", "A hint");
            Assert.That(hud.MessageText, Is.EqualTo("Too far for that piece"));
            Assert.That(hud.HintVisible, Is.False);

            hud.Refresh(state, null, SomeTurnover(), true, false, null, "A hint");
            Assert.That(hud.MessageText, Does.Contain("surrounded"));
            Assert.That(hud.HintVisible, Is.False);

            hud.Refresh(state, null, null, true, true, null, "A hint");
            Assert.That(hud.StartVisible, Is.True);
            Assert.That(hud.HintVisible, Is.False, "Start turn prompt wins");
            Assert.That(hud.MessageText, Is.Empty);
        }

        [Test]
        public void AHintIsNotShownAtFullTimeOrWhileTheFinishQuestionIsUp()
        {
            var hud = new HudModel();
            MatchState state = KickoffState();
            hud.Refresh(state, null, null, true, false, null, "A hint");
            hud.PressFinish();
            Assert.That(hud.IsConfirming, Is.True);

            hud.Refresh(state, null, null, true, false, null, "A hint");
            Assert.That(hud.HintVisible, Is.False);

            state.IsMatchOver = true;
            hud.Refresh(state, null, null, false, false, null, "A hint");
            Assert.That(hud.HintVisible, Is.False);
            Assert.That(hud.MessageText, Is.Empty);
        }

        // ----- KO-027 review fix (a): a fresh notice beats the stale turnover message -----

        [Test]
        public void ARefusalNoticeIsShownEvenWhenTheTurnoverMessageIsStillSet()
        {
            var hud = new HudModel();
            MatchState state = KickoffState();

            hud.Refresh(state, null, SomeTurnover(), true, false, null);
            Assert.That(hud.MessageText, Does.Contain("surrounded"));

            hud.Refresh(state, null, SomeTurnover(), true, false, "Not your piece");
            Assert.That(hud.MessageText, Is.EqualTo("Not your piece"));

            // The notice has timed out: the turnover reason is back.
            hud.Refresh(state, null, SomeTurnover(), true, false, null);
            Assert.That(hud.MessageText, Does.Contain("surrounded"));
        }

        [Test]
        public void AGoalStillBeatsANoticeAndATurnover()
        {
            var hud = new HudModel();

            hud.Refresh(KickoffState(), Team.Home, SomeTurnover(), true, true, "Not your piece");

            Assert.That(hud.MessageText, Does.StartWith("Goal for Home"));
        }
    }
}
