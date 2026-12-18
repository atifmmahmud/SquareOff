using System.Collections.Generic;

namespace KickOff.Core
{
    /// <summary>What an applied <see cref="KickCommand"/> did, for the view to show.</summary>
    public readonly struct KickResult
    {
        internal KickResult(Cell from, IReadOnlyList<Cell> path)
        {
            From = from;
            Path = path;
        }

        /// <summary>The kicker's cell.</summary>
        public Cell From { get; }

        /// <summary>The cells the ball entered, in order. Never empty.</summary>
        public IReadOnlyList<Cell> Path { get; }

        /// <summary>Where the ball ended, carried or loose.</summary>
        public Cell To => Path[Path.Count - 1];
    }
}
