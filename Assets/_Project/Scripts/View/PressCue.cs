using System;
using KickOff.Core;

namespace KickOff.View
{
    /// <summary>
    /// The short cue for a press that did nothing: a flash on the cell, a shake of the piece
    /// there and a one-line reason. Cosmetic and non-blocking: it changes no state and gates
    /// nothing. There is only ever one, so a new <see cref="Start"/> replaces the old. Time is
    /// fed in with <see cref="Tick"/>. Plain C#, no UnityEngine.
    /// </summary>
    public sealed class PressCue
    {
        /// <summary>How long the cell flash and the shake last.</summary>
        public const float CellSeconds = 0.45f;

        /// <summary>How long the reason stays in the message area.</summary>
        public const float TextSeconds = 2.5f;

        /// <summary>The widest the shake swings, in cells, and how many swings it makes.</summary>
        public const float ShakeAmplitude = 0.08f;
        public const float ShakeSwings = 3f;

        private float _elapsed;

        public bool Active { get; private set; }

        public Cell Cell { get; private set; }

        /// <summary>The reason, or empty when there is no clear one.</summary>
        public string Text { get; private set; } = string.Empty;

        /// <summary>True if a piece stands on the cell, so it can shake.</summary>
        public bool HasPiece { get; private set; }

        /// <summary>With reduced motion there is no shake and no fade: the flash just stays, steady, for its time.</summary>
        public bool ReducedMotion { get; private set; }

        public bool CellVisible => Active && _elapsed < CellSeconds;

        public bool TextVisible => Active && Text.Length > 0 && _elapsed < TextSeconds;

        /// <summary>1 while the flash is at full strength, falling to 0 as it ends. Always 1 with reduced motion.</summary>
        public float Alpha => !CellVisible ? 0f : ReducedMotion ? 1f : 1f - _elapsed / CellSeconds;

        /// <summary>Sideways offset of the piece, in cells. Zero when still, with reduced motion, or with no piece.</summary>
        public float ShakeOffset
        {
            get
            {
                if (!CellVisible || ReducedMotion || !HasPiece)
                    return 0f;

                float t = _elapsed / CellSeconds;
                return (float)Math.Sin(2.0 * Math.PI * ShakeSwings * t) * ShakeAmplitude * (1f - t);
            }
        }

        /// <summary>Starts a cue, replacing any running one.</summary>
        public void Start(Cell cell, string text, bool hasPiece, bool reducedMotion)
        {
            Active = true;
            Cell = cell;
            Text = text ?? string.Empty;
            HasPiece = hasPiece;
            ReducedMotion = reducedMotion;
            _elapsed = 0f;
        }

        /// <summary>Ends the cue at once.</summary>
        public void Clear()
        {
            Active = false;
            Text = string.Empty;
            HasPiece = false;
            _elapsed = 0f;
        }

        /// <summary>Moves time on. Returns true if the reason has just stopped showing.</summary>
        public bool Tick(float seconds)
        {
            if (!Active || !(seconds > 0f))
                return false;

            bool wasText = TextVisible;
            _elapsed += seconds;
            if (!CellVisible && !TextVisible)
                Active = false;

            return wasText && !TextVisible;
        }
    }
}
