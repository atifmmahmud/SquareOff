using KickOff.UI;
using NUnit.Framework;

namespace KickOff.Tests.EditMode
{
    /// <summary>The pure numbers behind the smaller, top-anchored prompts (HudLayout).</summary>
    public sealed class PromptLayoutTests
    {
        private static readonly (float w, float h)[] Screens =
        {
            (360, 640), (390, 844), (768, 1024), (1280, 720), (1280, 800), (1920, 1080), (2560, 1440)
        };

        [Test]
        public void BodyAndDetailTextKeepSixteenPixelsOnEveryScreen()
        {
            foreach ((float w, float h) in Screens)
            {
                float s = HudLayout.ScaleFactor(w, h);
                Assert.That(HudLayout.BodySize(w, h) * s, Is.GreaterThanOrEqualTo(15.99f), $"body {w}x{h}");
                Assert.That(HudLayout.DetailSize(w, h) * s, Is.GreaterThanOrEqualTo(15.99f), $"detail {w}x{h}");
                Assert.That(HudLayout.ScoreSize(w, h) * s, Is.GreaterThanOrEqualTo(23.99f), $"score {w}x{h}");
            }
        }

        [Test]
        public void ButtonsAreAtLeast44PixelsTall()
        {
            foreach ((float w, float h) in Screens)
                Assert.That(HudLayout.ButtonHeight(w, h) * HudLayout.ScaleFactor(w, h), Is.GreaterThanOrEqualTo(43.99f), $"{w}x{h}");
        }

        [Test]
        public void DesktopTypeIsSmallerThanTheOldCartoonSizes()
        {
            // Before: body 48, score 72, button 120 reference units, at every size.
            Assert.That(HudLayout.BodySize(1920, 1080), Is.EqualTo(26f));
            Assert.That(HudLayout.DetailSize(1920, 1080), Is.EqualTo(22f));
            Assert.That(HudLayout.ScoreSize(1920, 1080), Is.EqualTo(40f));
            Assert.That(HudLayout.ButtonHeight(1920, 1080), Is.EqualTo(56f));
            Assert.That(HudLayout.Padding(1920, 1080), Is.EqualTo(12f));
        }

        [Test]
        public void PhoneTypeStaysAtTheSixteenPixelFloor()
        {
            // At 360 x 640 the scale is a third, so 16 px is 48 reference units and 44 px is 132.
            Assert.That(HudLayout.BodySize(360, 640), Is.EqualTo(48f).Within(0.5f));
            Assert.That(HudLayout.ButtonHeight(360, 640), Is.EqualTo(132f).Within(1f));
        }

        [Test]
        public void CornersAreSquarerThanBefore()
        {
            // The old skin used 0.5 (48 reference units a corner). A 5 px panel corner needs a larger multiplier.
            Assert.That(HudLayout.CornerMultiplier(1920, 1080, HudLayout.PanelCornerPixels), Is.EqualTo(24f / 5f).Within(1e-3f));
            Assert.That(HudLayout.CornerMultiplier(360, 640, HudLayout.PanelCornerPixels), Is.GreaterThan(0.5f));
            Assert.That(HudLayout.CornerMultiplier(1920, 1080, 1000f), Is.EqualTo(0.5f), "never rounder than before");
        }

        [Test]
        public void LandscapeStartsAtAspectOnePointSix()
        {
            Assert.That(HudLayout.IsLandscape(1920, 1080), Is.True);
            Assert.That(HudLayout.IsLandscape(1280, 800), Is.True, "exactly 1.6");
            Assert.That(HudLayout.IsLandscape(1000, 800), Is.False);
            Assert.That(HudLayout.IsLandscape(360, 640), Is.False);
            Assert.That(HudLayout.IsLandscape(100, 0), Is.False);
        }

        [Test]
        public void NoticeStaysInsideTheScreenAndLandscapeStaysInTheSideStrip()
        {
            foreach ((float w, float h) in Screens)
            {
                float s = HudLayout.ScaleFactor(w, h);
                float width = HudLayout.NoticeWidth(w, h);
                Assert.That(width, Is.GreaterThan(0f), $"{w}x{h}");
                Assert.That(width * s, Is.LessThan(w), $"{w}x{h}");
                if (HudLayout.IsLandscape(w, h))
                    Assert.That(width, Is.LessThan(HudLayout.SideWidth(w, h)), $"strip {w}x{h}");
            }

            Assert.That(HudLayout.NoticeWidth(360, 640), Is.EqualTo(1080f - 2f * 24f).Within(1f), "phone: full width less a margin each side");
            Assert.That(HudLayout.NoticeWidth(1000, 1000), Is.LessThanOrEqualTo(1100f));
        }

        [Test]
        public void TopInsetIsTheGapAboveTheSafeArea()
        {
            Assert.That(HudLayout.TopInset(1920, 1080, 1080), Is.EqualTo(0f));
            Assert.That(HudLayout.TopInset(1920, 1080, 1040), Is.EqualTo(40f).Within(1e-3f));
            Assert.That(HudLayout.TopInset(390, 844, 800), Is.GreaterThan(0f));
            Assert.That(HudLayout.TopInset(390, 844, 900), Is.EqualTo(0f), "never negative");
        }
    }
}
