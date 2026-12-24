using System.Linq;
using KickOff.UI;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>The main menu's screens and buttons (KO-026).</summary>
    public class MenuModelTests
    {
        private MenuModel _menu;
        private int _starts;
        private int _leaves;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _menu = new MenuModel();
            _starts = _leaves = _changes = 0;
            _menu.PlayLocalRequested += () => _starts++;
            _menu.MatchLeft += () => _leaves++;
            _menu.Changed += () => _changes++;
        }

        [Test]
        public void StartsOnTheMenuAndBlocksThePitch()
        {
            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.Menu));
            Assert.That(_menu.MenuVisible, Is.True);
            Assert.That(_menu.HowToPlayVisible, Is.False);
            Assert.That(_menu.BlocksPitch, Is.True);
        }

        [Test]
        public void PlayLocalIsEnabledAndPlayOnlineIsNot()
        {
            Assert.That(_menu.PlayLocalEnabled, Is.True);
            Assert.That(_menu.PlayOnlineEnabled, Is.False);
            Assert.That(MenuModel.PlayOnlineNote, Does.Contain("v0.3"));
        }

        [Test]
        public void PlayOnlineDoesNothing()
        {
            _menu.PressPlayOnline();

            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.Menu));
            Assert.That(_starts, Is.Zero);
            Assert.That(_changes, Is.Zero);
        }

        [Test]
        public void HowToPlayOpensAndBackReturnsToTheMenu()
        {
            _menu.PressHowToPlay();
            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.HowToPlay));
            Assert.That(_menu.HowToPlayVisible, Is.True);
            Assert.That(_menu.MenuVisible, Is.False);
            Assert.That(_menu.BlocksPitch, Is.True);

            _menu.PressBack();
            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.Menu));
        }

        [Test]
        public void PlayLocalAndPlayOnlineCannotBePressedFromHowToPlay()
        {
            _menu.PressHowToPlay();

            _menu.PressPlayLocal();

            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.HowToPlay));
            Assert.That(_starts, Is.Zero);
        }

        [Test]
        public void PlayLocalEntersTheMatchOnceAndFreesThePitch()
        {
            _menu.PressPlayLocal();
            _menu.PressPlayLocal();

            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.InMatch));
            Assert.That(_menu.BlocksPitch, Is.False);
            Assert.That(_starts, Is.EqualTo(1));
        }

        [Test]
        public void MenuButtonsDoNothingInAMatch()
        {
            _menu.PressPlayLocal();
            _menu.PressHowToPlay();
            _menu.PressBack();

            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.InMatch));
        }

        [Test]
        public void LeavingAMatchReturnsToTheMenuAndAllowsAnother()
        {
            _menu.PressPlayLocal();

            _menu.LeaveMatch();
            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.Menu));
            Assert.That(_menu.BlocksPitch, Is.True);
            Assert.That(_leaves, Is.EqualTo(1));

            _menu.PressPlayLocal();
            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.InMatch));
            Assert.That(_starts, Is.EqualTo(2));
        }

        [Test]
        public void LeaveMatchOutsideAMatchDoesNothing()
        {
            _menu.LeaveMatch();

            Assert.That(_leaves, Is.Zero);
            Assert.That(_menu.Screen, Is.EqualTo(AppScreen.Menu));
        }

        [Test]
        public void HowToPlayTextCoversTheCoreRulesAndUsesOnlyFontCharacters()
        {
            // KO-028: the single HowToPlayBody became the pages of HelpModel.
            string body = string.Join("\n", HelpModel.Pages.Select(p => p.Body));
            Assert.That(body, Does.Contain("once per turn"));
            Assert.That(body, Does.Contain("final"));
            Assert.That(body, Does.Contain("20 turns"));
            foreach (char c in body)
                Assert.That(c <= '\u00ff' || c == '\u2022', Is.True, $"U+{(int)c:X4} is not in the font atlas");
        }
    }
}
