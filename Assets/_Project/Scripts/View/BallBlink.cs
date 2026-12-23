using System;

namespace KickOff.View
{
    /// <summary>
    /// The gentle pulse of the ball while a kick is available. Cosmetic: it gates nothing. With
    /// reduced motion the ball does not pulse and stays steady. Plain C#, time fed in with <see cref="Tick"/>.
    /// </summary>
    public sealed class BallBlink
    {
        /// <summary>Seconds for one full pulse.</summary>
        public const float PeriodSeconds = 1.2f;

        public const float MinAlpha = 0.45f;
        public const float MaxScale = 1.15f;

        private float _elapsed;

        public bool Active { get; private set; }

        public bool ReducedMotion { get; set; }

        /// <summary>Turns the pulse on or off. Turning it off, or on again, restarts it from full strength.</summary>
        public void SetActive(bool active)
        {
            if (active == Active)
                return;

            Active = active;
            _elapsed = 0f;
        }

        public void Tick(float seconds)
        {
            if (Active && seconds > 0f)
                _elapsed = (_elapsed + seconds) % PeriodSeconds;
        }

        /// <summary>0 at the start and end of a pulse, 1 at its peak. Always 0 when idle or with reduced motion.</summary>
        public float Phase => !Active || ReducedMotion
            ? 0f
            : 0.5f - 0.5f * (float)Math.Cos(2.0 * Math.PI * _elapsed / PeriodSeconds);

        /// <summary>1 at rest, dipping to <see cref="MinAlpha"/> mid-pulse.</summary>
        public float Alpha => 1f - (1f - MinAlpha) * Phase;

        /// <summary>1 at rest, growing to <see cref="MaxScale"/> mid-pulse.</summary>
        public float Scale => 1f + (MaxScale - 1f) * Phase;
    }
}
