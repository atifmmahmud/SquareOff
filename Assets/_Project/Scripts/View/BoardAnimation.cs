using System;
using System.Collections.Generic;

namespace KickOff.View
{
    /// <summary>A point in world units. Plain floats so the animation maths needs no UnityEngine.</summary>
    public readonly struct AnimPoint
    {
        public AnimPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    /// <summary>
    /// Cosmetic motion for the board. The match state is already final when a track starts, so
    /// nothing here is ever waited on: <see cref="Settle"/> drops every track at once, and the
    /// view then rests on its static layout. Pure maths, no UnityEngine.
    /// </summary>
    public sealed class BoardAnimation
    {
        /// <summary>Seconds a piece takes to cross one cell, and the most it ever takes.</summary>
        public const float PieceBaseSeconds = 0.15f;
        public const float PieceSecondsPerCell = 0.05f;
        public const float PieceMaxSeconds = 0.3f;

        /// <summary>Ball speed, with a floor and a cap so a long kick is not slow.</summary>
        public const float BallCellsPerSecond = 16f;
        public const float BallMinSeconds = 0.15f;
        public const float BallMaxSeconds = 0.4f;

        private sealed class Track
        {
            public AnimPoint[] Points;
            public float Duration;
            public float Elapsed;
        }

        private readonly Track[] _tracks;

        public BoardAnimation(int targets)
        {
            if (targets < 0)
                throw new ArgumentOutOfRangeException(nameof(targets));
            _tracks = new Track[targets];
        }

        /// <summary>When true nothing animates: every start is ignored and positions are final at once.</summary>
        public bool ReducedMotion { get; set; }

        public bool IsAnimating
        {
            get
            {
                foreach (Track track in _tracks)
                {
                    if (track != null)
                        return true;
                }

                return false;
            }
        }

        public bool IsAnimatingTarget(int target) => _tracks[target] != null;

        /// <summary>0 at t = 0 and 1 at t = 1, rising throughout. The same curve as Mathf.SmoothStep(0, 1, t).</summary>
        public static float SmoothStep(float t)
        {
            if (float.IsNaN(t) || t <= 0f)
                return 0f;
            if (t >= 1f)
                return 1f;
            return t * t * (3f - 2f * t);
        }

        public static float Distance(AnimPoint a, AnimPoint b)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float PathLength(IReadOnlyList<AnimPoint> points)
        {
            float length = 0f;
            for (int i = 1; i < points.Count; i++)
                length += Distance(points[i - 1], points[i]);
            return length;
        }

        /// <summary>Seconds for a piece to move this many cells (0 for no move).</summary>
        public static float PieceDuration(float cells) =>
            cells <= 0f ? 0f : Math.Min(PieceMaxSeconds, PieceBaseSeconds + PieceSecondsPerCell * cells);

        /// <summary>Seconds for the ball to travel this many cells (0 for no travel).</summary>
        public static float BallDuration(float cells) =>
            cells <= 0f
                ? 0f
                : Math.Min(BallMaxSeconds, Math.Max(BallMinSeconds, cells / BallCellsPerSecond));

        /// <summary>
        /// The point a fraction of the way along the path, by distance, before easing. 0 is the
        /// first point and 1 the last. A one-point path is always that point.
        /// </summary>
        public static AnimPoint Along(IReadOnlyList<AnimPoint> points, float fraction)
        {
            if (points == null || points.Count == 0)
                throw new ArgumentException("A path needs at least one point.", nameof(points));
            if (points.Count == 1 || !(fraction > 0f))
                return points[0];
            if (fraction >= 1f)
                return points[points.Count - 1];

            float length = PathLength(points);
            if (length <= 0f)
                return points[points.Count - 1];

            float remaining = fraction * length;
            for (int i = 1; i < points.Count; i++)
            {
                float leg = Distance(points[i - 1], points[i]);
                if (remaining <= leg && leg > 0f)
                {
                    float u = remaining / leg;
                    AnimPoint a = points[i - 1];
                    AnimPoint b = points[i];
                    return new AnimPoint(a.X + (b.X - a.X) * u, a.Y + (b.Y - a.Y) * u);
                }

                remaining -= leg;
            }

            return points[points.Count - 1];
        }

        /// <summary>The eased position at <paramref name="elapsed"/> seconds into a move.</summary>
        public static AnimPoint Sample(IReadOnlyList<AnimPoint> points, float duration, float elapsed)
        {
            float t = duration > 0f ? elapsed / duration : 1f;
            return Along(points, SmoothStep(t));
        }

        /// <summary>
        /// Starts moving a target along the points over <paramref name="duration"/> seconds,
        /// replacing any track it had. Does nothing, leaving the target at rest, if motion is
        /// reduced, the duration is not positive, or the path goes nowhere.
        /// </summary>
        public void Start(int target, IReadOnlyList<AnimPoint> points, float duration)
        {
            _tracks[target] = null;
            if (ReducedMotion || points == null || points.Count < 2 || !(duration > 0f)
                || !(PathLength(points) > 0f))
                return;

            var copy = new AnimPoint[points.Count];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = points[i];
            _tracks[target] = new Track { Points = copy, Duration = duration };
        }

        /// <summary>Moves every track on. A finished track is removed, which leaves its target at rest.</summary>
        public void Advance(float seconds)
        {
            if (!(seconds > 0f))
                return;

            for (int i = 0; i < _tracks.Length; i++)
            {
                Track track = _tracks[i];
                if (track == null)
                    continue;

                track.Elapsed += seconds;
                if (track.Elapsed >= track.Duration)
                    _tracks[i] = null;
            }
        }

        /// <summary>Where the target is drawn now. False if it is at rest, and the static layout applies.</summary>
        public bool TryGetPosition(int target, out AnimPoint position)
        {
            Track track = _tracks[target];
            if (track == null)
            {
                position = default;
                return false;
            }

            position = Sample(track.Points, track.Duration, track.Elapsed);
            return true;
        }

        /// <summary>Drops every track, so everything is at rest at once.</summary>
        public void Settle() => Array.Clear(_tracks, 0, _tracks.Length);
    }
}
