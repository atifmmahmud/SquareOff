using System;
using UnityEngine;

namespace KickOff.View
{
    /// <summary>The orthographic camera size that keeps the whole pitch on screen.</summary>
    public static class CameraFit
    {
        /// <summary>Empty space around the pitch, in cells.</summary>
        public const float Margin = 0.2f;

        /// <summary>
        /// Half the height of the view in world units, for a camera centred on the pitch.
        /// </summary>
        /// <param name="aspect">Width divided by height, above zero.</param>
        public static float OrthographicSize(float aspect)
        {
            if (!(aspect > 0f) || float.IsInfinity(aspect))
                throw new ArgumentOutOfRangeException(nameof(aspect), aspect, "Aspect must be a positive number.");

            float toFitHeight = BoardLayout.Height / 2f + Margin;
            float toFitWidth = (BoardLayout.Width / 2f + Margin) / aspect;
            return Mathf.Max(toFitHeight, toFitWidth);
        }
    }
}
