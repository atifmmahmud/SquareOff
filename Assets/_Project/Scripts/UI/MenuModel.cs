using System;

namespace KickOff.UI
{
    /// <summary>Which full screen the app is showing.</summary>
    public enum AppScreen
    {
        Menu,
        HowToPlay,
        InMatch
    }

    /// <summary>
    /// What the main menu says, which buttons work and which screen is up. Plain C# so it is tested
    /// without a scene: <see cref="MenuView"/> only draws it. It starts no match itself; it raises
    /// <see cref="PlayLocalRequested"/> and <see cref="MatchLeft"/> for the app to act on.
    /// </summary>
    public sealed class MenuModel
    {
        public const string Title = "KickOff";
        public const string Tagline = "5-a-side grid soccer";
        public const string PlayLocalLabel = "Play local";
        public const string PlayOnlineLabel = "Play online";
        public const string PlayOnlineNote = "Coming in v0.3";
        public const string HowToPlayLabel = "How to play";
        public const string BackLabel = "Back";
        public const string HowToPlayTitle = "How to play";

        /// <summary>Short and accurate to docs/design/RULES.md. KO-028 replaces this with the full overlay.</summary>
        public const string HowToPlayBody =
            "\u2022 Two teams of five take turns. Home is a circle, Away is a square.\n\n" +
            "\u2022 On your turn, move each piece at most once. Tap a piece, then a dotted cell. " +
            "Every move is final: there is no undo.\n\n" +
            "\u2022 Your team may kick once per turn. Tap the ball carrier twice to start the spinning arrow. " +
            "Press anywhere to lock it, keep holding to charge the power bar and let go to kick. A quick tap is a short pass.\n\n" +
            "\u2022 The carrier can move then kick, or kick and leave the others to move. " +
            "A piece that has kicked cannot move later in that turn.\n\n" +
            "\u2022 Move next to the other team's carrier to tackle for the ball. " +
            "A goalkeeper tries to save shots near its goal.\n\n" +
            "\u2022 If three opponents stand next to your carrier when you finish, they take the ball.\n\n" +
            "\u2022 Press Finish Turn when you are done. Then it is the other team's turn.\n\n" +
            "\u2022 A match is two halves of 20 turns, 10 for each team. Most goals at full time wins.";

        public AppScreen Screen { get; private set; } = AppScreen.Menu;

        /// <summary>The menu or How to play is up, so the pitch must ignore input.</summary>
        public bool BlocksPitch => Screen != AppScreen.InMatch;

        public bool MenuVisible => Screen == AppScreen.Menu;

        public bool HowToPlayVisible => Screen == AppScreen.HowToPlay;

        public bool PlayLocalEnabled => true;

        /// <summary>Online play arrives in v0.3 (docs/plan/ROADMAP.md), so the button is shown but off.</summary>
        public bool PlayOnlineEnabled => false;

        /// <summary>Raised when a local match should be composed. The screen is already InMatch.</summary>
        public event Action PlayLocalRequested;

        /// <summary>Raised when the match should be torn down. The screen is already Menu.</summary>
        public event Action MatchLeft;

        public event Action Changed;

        public void PressPlayLocal()
        {
            if (Screen != AppScreen.Menu)
                return;

            Screen = AppScreen.InMatch;
            Changed?.Invoke();
            PlayLocalRequested?.Invoke();
        }

        /// <summary>Does nothing: the button is disabled.</summary>
        public void PressPlayOnline()
        {
        }

        public void PressHowToPlay()
        {
            if (Screen != AppScreen.Menu)
                return;

            Screen = AppScreen.HowToPlay;
            Changed?.Invoke();
        }

        /// <summary>The Back button on How to play.</summary>
        public void PressBack()
        {
            if (Screen != AppScreen.HowToPlay)
                return;

            Screen = AppScreen.Menu;
            Changed?.Invoke();
        }

        /// <summary>"Back to menu" at full time. Does nothing outside a match.</summary>
        public void LeaveMatch()
        {
            if (Screen != AppScreen.InMatch)
                return;

            Screen = AppScreen.Menu;
            Changed?.Invoke();
            MatchLeft?.Invoke();
        }
    }
}
