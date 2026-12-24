using System;
using System.Collections.Generic;

namespace KickOff.UI
{
    /// <summary>The small picture drawn above a help page (<see cref="HelpDiagrams"/>).</summary>
    public enum HelpDiagram
    {
        Move,
        Kick,
        Contest,
        Goals
    }

    /// <summary>One page of the guide: a title, a picture and a few plain sentences.</summary>
    public sealed class HelpPage
    {
        public HelpPage(string title, HelpDiagram diagram, string body)
        {
            Title = title;
            Diagram = diagram;
            Body = body;
        }

        public string Title { get; }

        public HelpDiagram Diagram { get; }

        public string Body { get; }
    }

    /// <summary>
    /// The How to play guide: which page is up and whether the overlay is open. Plain C# so it is
    /// tested without a scene; <see cref="MenuView"/> only draws it. It never touches a match, so
    /// opening it from inside a match and closing it again leaves everything as it was.
    /// </summary>
    public sealed class HelpModel
    {
        public const string Title = "How to play";
        public const string BackLabel = "Back";
        public const string NextLabel = "Next";
        public const string CloseLabel = "Close";

        // Every sentence follows docs/design/RULES.md: 3.1 and 3.2 (turns, moves), 5 (aim and power),
        // 6.3 and 7 (contests), 8.3 (kickoff turn), 9 (goals, halves, result).
        private static readonly HelpPage[] AllPages =
        {
            new HelpPage(
                "Move",
                HelpDiagram.Move,
                "Tap one of your pieces, then tap a dotted cell to move it there. " +
                "A move is final: there is no undo.\n\n" +
                "Each piece moves once per turn. It jumps over anything in between, " +
                "but the cell it lands on must be empty.\n\n" +
                "A standard outfield piece reaches 1 column sideways and 2 rows forward or back. " +
                "A goalkeeper reaches 2 sideways and 1 forward or back, and stays in its own two end rows. " +
                "Outfield pieces cannot enter goal cells.\n\n" +
                "Move onto the loose ball to pick it up."),
            new HelpPage(
                "Kick",
                HelpDiagram.Kick,
                "Only the ball carrier can kick, and each team kicks once per turn. " +
                "Tap the carrier once to select it, then tap it again: an arrow starts spinning round it.\n\n" +
                "Press anywhere to lock the arrow's direction. Keep holding and the power bar rises, " +
                "falls and rises again. Let go to kick that far. A quick tap is a short pass of 2 cells.\n\n" +
                "The carrier may move then kick, or kick and leave the others to move. " +
                "A piece that has kicked cannot move later in that turn.\n\n" +
                "On the first turn after a kickoff, a kick cannot reach the other team's goal cells."),
            new HelpPage(
                "Contests",
                HelpDiagram.Contest,
                "When a piece ends its move next to the other team's ball carrier, it tackles for the ball at once. " +
                "A kick can also be intercepted by an opposing piece on its path, " +
                "or saved by a goalkeeper near its goal.\n\n" +
                "Each contest is a weighted dice roll on Strength. Strength 5 against 5 wins half the time. " +
                "A higher number wins more often, but never every time. " +
                "A goalkeeper uses Save/Reach inside its own goal zone.\n\n" +
                "If 3 or more opponents stand next to your carrier when you finish your turn, " +
                "they take the ball with no roll."),
            new HelpPage(
                "Goals and turns",
                HelpDiagram.Goals,
                "Kick the ball into the other team's goal cells to score. " +
                "A ball kicked into your own goal counts for the other team. " +
                "Carrying the ball in never scores.\n\n" +
                "A goal ends the turn at once. The team that did not just play then kicks off, after pressing Start turn (after turn 20 it is always Away).\n\n" +
                "Do as much or as little as you like on your turn, then press Finish Turn. " +
                "It asks you to confirm, because a turn is final.\n\n" +
                "A match is two halves of 20 turns, 10 for each team. " +
                "The most goals at full time wins, and equal goals is a draw.")
        };

        private int _index;

        public static IReadOnlyList<HelpPage> Pages => AllPages;

        public bool IsOpen { get; private set; }

        public int PageCount => AllPages.Length;

        /// <summary>0 to <see cref="PageCount"/> - 1.</summary>
        public int PageIndex => _index;

        public HelpPage Page => AllPages[_index];

        public bool CanBack => _index > 0;

        public bool CanNext => _index < AllPages.Length - 1;

        /// <summary>"Page 2 of 4".</summary>
        public string PageCounter => $"Page {_index + 1} of {AllPages.Length}";

        /// <summary>Raised whenever the page or the open state changes.</summary>
        public event Action Changed;

        /// <summary>Opens the guide at its first page. Does nothing if it is already open.</summary>
        public void Open()
        {
            if (IsOpen)
                return;

            IsOpen = true;
            _index = 0;
            Changed?.Invoke();
        }

        /// <summary>Does nothing unless the guide is open.</summary>
        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            Changed?.Invoke();
        }

        /// <summary>Does nothing on the last page, or while closed.</summary>
        public void Next()
        {
            if (!IsOpen || !CanNext)
                return;

            _index++;
            Changed?.Invoke();
        }

        /// <summary>Does nothing on the first page, or while closed.</summary>
        public void Back()
        {
            if (!IsOpen || !CanBack)
                return;

            _index--;
            Changed?.Invoke();
        }
    }
}
