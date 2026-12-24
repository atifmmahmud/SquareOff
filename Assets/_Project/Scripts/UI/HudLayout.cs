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

        // Prompt sizing. Where a floor matters it is chosen in on-screen pixels (docs/art/STYLE.md
        // "UI skin"), then returned in reference units for the Canvas Scaler. On a desktop the
        // reference size wins and the type is small; on a phone the pixel floor wins and stays readable.

        /// <summary>Smallest body text, in screen pixels.</summary>
        public const float MinBodyPixels = 16f;

        /// <summary>Smallest tap target, in screen pixels.</summary>
        public const float MinTapPixels = 44f;

        /// <summary>Corner radius of a prompt box on screen, in pixels.</summary>
        public const float PanelCornerPixels = 5f;

        /// <summary>Corner radius of a button on screen, in pixels.</summary>
        public const float ButtonCornerPixels = 8f;

        /// <summary>Body text of a prompt, in reference units: 26 on a desktop, never under 16 px.</summary>
        public static float BodySize(float screenWidth, float screenHeight) =>
            Mathf.Max(26f, MinBodyPixels / ScaleFactor(screenWidth, screenHeight));

        /// <summary>Secondary text (stats, counters), in reference units: 22 on a desktop, never under 16 px.</summary>
        public static float DetailSize(float screenWidth, float screenHeight) =>
            Mathf.Max(22f, MinBodyPixels / ScaleFactor(screenWidth, screenHeight));

        /// <summary>The score digits, in reference units: 40 on a desktop, never under 24 px.</summary>
        public static float ScoreSize(float screenWidth, float screenHeight) =>
            Mathf.Max(40f, 24f / ScaleFactor(screenWidth, screenHeight));

        /// <summary>Height of a button, in reference units: 56 on a desktop, never under 44 px.</summary>
        public static float ButtonHeight(float screenWidth, float screenHeight) =>
            Mathf.Max(56f, MinTapPixels / ScaleFactor(screenWidth, screenHeight));

        /// <summary>Padding inside a prompt box and the gap to the screen edge, in reference units: 12 on a desktop, 8 px at least.</summary>
        public static float Padding(float screenWidth, float screenHeight) =>
            Mathf.Max(12f, 8f / ScaleFactor(screenWidth, screenHeight));

        /// <summary>
        /// The Image pixelsPerUnitMultiplier that turns the 24 px source corner into
        /// <paramref name="cornerPixels"/> on screen. Never under 0.5 (the old, rounder look).
        /// </summary>
        public static float CornerMultiplier(float screenWidth, float screenHeight, float cornerPixels) =>
            Mathf.Max(0.5f, 24f * ScaleFactor(screenWidth, screenHeight) / cornerPixels);

        /// <summary>True when the HUD sits in side panels beside the pitch (aspect 1.6 or wider).</summary>
        public static bool IsLandscape(float screenWidth, float screenHeight) =>
            screenHeight > 0f && screenWidth / screenHeight >= 1.6f - 1e-4f;

        /// <summary>
        /// Reference units to keep clear at the top for a notch or status bar: the gap between the top of
        /// the screen and the top of the safe area (<paramref name="safeAreaTopPixels"/> is its y max, from the bottom).
        /// </summary>
        public static float TopInset(float screenWidth, float screenHeight, float safeAreaTopPixels) =>
            Mathf.Max(0f, screenHeight - safeAreaTopPixels) / ScaleFactor(screenWidth, screenHeight);

        /// <summary>
        /// Width of a prompt box in reference units. Landscape: the side strip beside the pitch, so the
        /// box never covers the pitch. Portrait: the screen width less a margin each side, capped at 1100.
        /// </summary>
        public static float NoticeWidth(float screenWidth, float screenHeight)
        {
            float margin = Padding(screenWidth, screenHeight);
            if (IsLandscape(screenWidth, screenHeight))
                return SideWidth(screenWidth, screenHeight) - 2f * margin;

            float full = screenWidth / ScaleFactor(screenWidth, screenHeight);
            return Mathf.Min(1100f, full - 2f * margin);
        }
    }
}
