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
        public const string HowToPlayTitle = HelpModel.Title;

        /// <summary>The guide's pages and open state. Shared by the menu and the in-match Help button.</summary>
        public HelpModel Help { get; } = new HelpModel();

        public MenuModel()
        {
            Help.Changed += () => Changed?.Invoke();
        }

        public AppScreen Screen { get; private set; } = AppScreen.Menu;

        /// <summary>The menu, or the guide (from the menu or opened in a match), is up: the pitch must ignore input.</summary>
        public bool BlocksPitch => Screen != AppScreen.InMatch || Help.IsOpen;

        public bool MenuVisible => Screen == AppScreen.Menu;

        public bool HowToPlayVisible => Help.IsOpen;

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
            Help.Open();
        }

        /// <summary>The Help button inside a match. The screen stays InMatch, so closing returns exactly there.</summary>
        public void OpenHelpInMatch()
        {
            if (Screen == AppScreen.InMatch)
                Help.Open();
        }

        /// <summary>Close on the guide: back to the menu, or back to the match it was opened from.</summary>
        public void PressBack()
        {
            if (!Help.IsOpen)
                return;

            if (Screen == AppScreen.HowToPlay)
                Screen = AppScreen.Menu;
            Help.Close();
        }

        /// <summary>"Back to menu" at full time. Does nothing outside a match.</summary>
        public void LeaveMatch()
        {
            if (Screen != AppScreen.InMatch)
                return;

            Help.Close();
            Screen = AppScreen.Menu;
            Changed?.Invoke();
            MatchLeft?.Invoke();
        }
    }
}
