using UnityEngine;

namespace KickOff.UI
{
    /// <summary>
    /// Sizes for the HUD that depend on the screen. Worked out from the screen itself, the way the
    /// Canvas Scaler does, so they are right before the scaler has run for the first time.
    /// </summary>
    public static class HudLayout
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float MatchWidthOrHeight = 0.5f;
        public const float SidePanelWidth = 560f;
        public const float MinSidePanelWidth = 420f;

        /// <summary>The pitch is 6.4 of 8.4 cells wide at full height (6 by 8 plus a margin).</summary>
        private const float PitchAspect = 6.4f / 8.4f;

        /// <summary>The Canvas Scaler's Scale With Screen Size factor for this screen, reference 1920 x 1080, match 0.5.</summary>
        public static float ScaleFactor(float screenWidth, float screenHeight)
        {
            if (!(screenWidth > 0f) || !(screenHeight > 0f))
                return 1f;

            float log = Mathf.Lerp(
                Mathf.Log(screenWidth / ReferenceWidth, 2f),
                Mathf.Log(screenHeight / ReferenceHeight, 2f),
                MatchWidthOrHeight);
            return Mathf.Pow(2f, log);
        }

        /// <summary>The width of a side panel in reference units: the room beside the pitch, kept between the limits.</summary>
        public static float SideWidth(float screenWidth, float screenHeight)
        {
            float beside = (screenWidth - screenHeight * PitchAspect) / 2f / ScaleFactor(screenWidth, screenHeight);
            return Mathf.Clamp(beside, MinSidePanelWidth, SidePanelWidth);
        }
    }
}
