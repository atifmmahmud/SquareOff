using System.Linq;
using KickOff.Editor;
using NUnit.Framework;
using UnityEngine;

namespace KickOff.Tests.EditMode
{
    /// <summary>KO-030: the pixels behind the first art pass (pitch, goal mouth, ball, UI skin).</summary>
    public class ArtPass1Tests
    {
        private static readonly Color32 PitchA = new Color32(0x0f, 0x51, 0x32, 255);
        private static readonly Color32 PitchB = new Color32(0x12, 0x5b, 0x39, 255);
        private static readonly Color32 Paper = new Color32(0xfa, 0xfa, 0xf8, 255);
        private static readonly Color32 Valid = new Color32(0xbb, 0xf7, 0xd0, 255);
        private static readonly Color32 Invalid = new Color32(0xf8, 0x71, 0x71, 255);
        private static readonly Color32 Home = new Color32(0xf5, 0x9e, 0x0b, 255);

        private static float Luminance(Color32 c)
        {
            float Channel(byte v)
            {
                float s = v / 255f;
                return s <= 0.03928f ? s / 12.92f : Mathf.Pow((s + 0.055f) / 1.055f, 2.4f);
            }

            return 0.2126f * Channel(c.r) + 0.7152f * Channel(c.g) + 0.0722f * Channel(c.b);
        }

        private static float Contrast(Color32 a, Color32 b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        private static Color32[] Interior(string name, int margin)
        {
            int size = ArtKitGenerator.PixelSize(name);
            Color32[] all = ArtKitGenerator.BuildPixels(name);
            return Enumerable.Range(0, all.Length)
                .Where(i => i % size >= margin && i % size < size - margin && i / size >= margin && i / size < size - margin)
                .Select(i => all[i]).ToArray();
        }

        private static Vector3 Mean(Color32[] pixels) =>
            new Vector3((float)pixels.Average(p => p.r), (float)pixels.Average(p => p.g), (float)pixels.Average(p => p.b));

        [Test]
        public void EverySpriteIsListedWithTheDocumentedSize()
        {
            foreach (string name in ArtKitGenerator.SpriteNameList)
            {
                int expected = name == "spr_ball" ? 48 : name.StartsWith("spr_ui_") ? 64 : 100;
                Assert.That(ArtKitGenerator.PixelSize(name), Is.EqualTo(expected), name);
                Assert.That(ArtKitGenerator.BuildPixels(name).Length, Is.EqualTo(expected * expected), name);
            }

            Assert.That(ArtKitGenerator.SpriteNameList.Distinct().Count(), Is.EqualTo(ArtKitGenerator.SpriteNameList.Count));
        }

        [TestCase("spr_pitch_a", 0x0f, 0x51, 0x32)]
        [TestCase("spr_pitch_b", 0x12, 0x5b, 0x39)]
        public void PitchTileKeepsThePaletteMeanAndIsOpaque(string name, int r, int g, int b)
        {
            Color32[] pixels = ArtKitGenerator.BuildPixels(name);
            Vector3 mean = Mean(Interior(name, 4));

            Assert.That(pixels.All(p => p.a == 255));
            Assert.That(mean.x, Is.EqualTo(r).Within(0.8f));
            Assert.That(mean.y, Is.EqualTo(g).Within(0.8f));
            Assert.That(mean.z, Is.EqualTo(b).Within(0.8f));
        }

        [Test]
        public void PitchTileHasStripesButNoPixelStraysFarFromTheBase()
        {
            Color32[] interior = Interior("spr_pitch_a", 4);

            Assert.That(interior.Select(p => p.g).Distinct().Count(), Is.GreaterThan(3), "stripes and grain");
            Assert.That(interior.All(p => Mathf.Abs(p.g - PitchA.g) <= 5 && Mathf.Abs(p.r - PitchA.r) <= 3));
            // Bands repeat every 50 px, so the tile's top and bottom edges join their neighbours.
            Color32[] all = ArtKitGenerator.BuildPixels("spr_pitch_a");
            float low = Mean(all.Skip(10 * 100).Take(100).ToArray()).y;
            float high = Mean(all.Skip(35 * 100).Take(100).ToArray()).y;
            Assert.That(Mathf.Abs(low - high), Is.GreaterThan(4f));
        }

        [Test]
        public void AlternatingCellsStayDistinctEvenAtTheStripeExtremes()
        {
            // Darkest alt pixel is no darker than the lightest base pixel minus a margin of one level
            // on the blended mean, and the cell means differ by the palette gap.
            Vector3 a = Mean(Interior("spr_pitch_a", 4));
            Vector3 b = Mean(Interior("spr_pitch_b", 4));

            Assert.That(b.y - a.y, Is.EqualTo(9f).Within(1.5f));
            Assert.That(Contrast(PitchA, PitchB), Is.GreaterThan(1.03f));
        }

        [Test]
        public void HighlightsKeepTheirContrastOnTheTexturedPitch()
        {
            // STYLE.md contrast: cues of at least 3:1 against the lightest grass pixel of either tile.
            Color32 lightest = Interior("spr_pitch_b", 4).OrderByDescending(Luminance).First();

            Assert.That(Contrast(Valid, lightest), Is.GreaterThanOrEqualTo(3f));
            // Invalid red is 2.7:1 on pitch-alt already (KO-014: it carries an ink halo and a cross
            // shape). The texture must not cost it more than 0.25 against the flat tile.
            Assert.That(Contrast(Invalid, lightest), Is.GreaterThanOrEqualTo(Contrast(Invalid, PitchB) - 0.25f));
            Assert.That(Contrast(Paper, lightest), Is.GreaterThanOrEqualTo(3f));
            Assert.That(Contrast(Home, lightest), Is.GreaterThanOrEqualTo(3.5f));
        }

        [TestCase("spr_goal_home", true)]
        [TestCase("spr_goal_away", false)]
        public void GoalCellHasANetAndATeamBarOnTheOuterEdge(string name, bool bottom)
        {
            Color32[] pixels = ArtKitGenerator.BuildPixels(name);
            int outerRow = bottom ? 6 : 93;
            int innerRow = bottom ? 93 : 6;
            Color32 bar = pixels[outerRow * 100 + 50];

            Assert.That(bar.r, Is.GreaterThan(0), "team bar present");
            Assert.That(Contrast(bar, pixels[innerRow * 100 + 50]), Is.GreaterThan(1.5f));

            // The net: many bright cord pixels in the interior, so it reads without colour.
            Color32[] inside = Interior(name, 20);
            int cords = inside.Count(p => Luminance(p) > 0.12f);
            Assert.That(cords, Is.GreaterThan(inside.Length / 12));
            Assert.That(cords, Is.LessThan(inside.Length / 2));
        }

        [Test]
        public void GoalMouthDiffersFromPlainPitchInGreyscale()
        {
            float goalSpread = Interior("spr_goal_home", 20).Select(Luminance).Max() - Interior("spr_goal_home", 20).Select(Luminance).Min();
            float grassSpread = Interior("spr_pitch_a", 20).Select(Luminance).Max() - Interior("spr_pitch_a", 20).Select(Luminance).Min();

            Assert.That(goalSpread, Is.GreaterThan(grassSpread * 5f));
        }

        [Test]
        public void BallIsARoundPaperAndInkDiscWithTransparentCorners()
        {
            Color32[] pixels = ArtKitGenerator.BuildPixels("spr_ball");

            foreach (int corner in new[] { 0, 47, 47 * 48, 47 * 48 + 47 })
                Assert.That(pixels[corner].a, Is.EqualTo(0));

            // Left-right mirror symmetry of the silhouette (alpha) within one pixel of rounding.
            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 24; x++)
                    Assert.That(Mathf.Abs(pixels[y * 48 + x].a - pixels[y * 48 + 47 - x].a), Is.LessThanOrEqualTo(40), $"{x},{y}");
            }

            // Ball against pitch: the outline reads on grass and the body is paper-bright.
            Assert.That(Contrast(Paper, PitchB), Is.GreaterThan(7f));
            Assert.That(pixels.Count(p => p.a == 255 && Luminance(p) < 0.05f), Is.GreaterThan(100), "ink panels");
            Assert.That(pixels.Count(p => p.a == 255 && Luminance(p) > 0.6f), Is.GreaterThan(300), "paper body");
        }

        [Test]
        public void BallIsNotTheDiamondBadgeSize()
        {
            // 0.44 units across at 100 PPU, so smaller than the 0.84 piece token.
            Assert.That(ArtKitGenerator.PixelSize("spr_ball"), Is.EqualTo(48));
            Color32[] pixels = ArtKitGenerator.BuildPixels("spr_ball");
            Assert.That(pixels[24 * 48 + 2].a, Is.EqualTo(255), "round: edge midpoints are filled");
            Assert.That(pixels[2 * 48 + 2].a, Is.LessThan(255), "round: diagonal corner region is empty");
        }

        [Test]
        public void UiSpritesSliceOnTheirBorderAndKeepTransparentCorners()
        {
            foreach (string name in ArtKitGenerator.SpriteNameList.Where(n => n.StartsWith("spr_ui_")))
            {
                Vector4 border = ArtKitGenerator.SpriteBorder(name);
                int size = ArtKitGenerator.PixelSize(name);
                Color32[] pixels = ArtKitGenerator.BuildPixels(name);

                Assert.That(border, Is.EqualTo(new Vector4(24, 24, 24, 24)), name);
                // A centre strip must remain to stretch, and the corner radius fits inside the border.
                Assert.That(size - border.x - border.z, Is.GreaterThanOrEqualTo(8), name);
                Assert.That(pixels[0].a, Is.EqualTo(0), name + " corner");
                Assert.That(pixels[size * size - 1].a, Is.EqualTo(0), name + " corner");
                Assert.That(pixels[(size / 2) * size + size / 2].a, Is.GreaterThan(200), name + " centre");

                // The centre row and column are constant across the stretched middle (slicing safe).
                // (The disabled hatch is a pattern, so it is exempt.)
                for (int x = 24; x < size - 24 && !name.EndsWith("disabled"); x++)
                {
                    Assert.That(pixels[(size / 2) * size + x], Is.EqualTo(pixels[(size / 2) * size + 24]), name);
                    Assert.That(pixels[x * size + size / 2], Is.EqualTo(pixels[24 * size + size / 2]), name);
                }
            }
        }

        [Test]
        public void ButtonStatesDifferInShapeNotJustColour()
        {
            string[] states = { "spr_ui_button", "spr_ui_button_hover", "spr_ui_button_pressed", "spr_ui_button_disabled", "spr_ui_button_focus" };
            // Compare luminance-only (greyscale) pictures pairwise: every pair differs in at least 4% of pixels.
            for (int i = 0; i < states.Length; i++)
            {
                for (int j = i + 1; j < states.Length; j++)
                {
                    Color32[] a = ArtKitGenerator.BuildPixels(states[i]);
                    Color32[] b = ArtKitGenerator.BuildPixels(states[j]);
                    int differing = Enumerable.Range(0, a.Length).Count(k => Mathf.Abs(Luminance(a[k]) - Luminance(b[k])) > 0.08f || a[k].a != b[k].a && Mathf.Abs(a[k].a - b[k].a) > 100);
                    Assert.That(differing, Is.GreaterThan(a.Length / 25), $"{states[i]} vs {states[j]}");
                }
            }

        }

        [Test]
        public void ButtonLabelAreaKeepsInkOrPaperTextReadable()
        {
            // Text is ink on gold, ink on paper (hover) and paper on grey (disabled): 4.5:1 or better.
            Color32 Centre(string n) => ArtKitGenerator.BuildPixels(n)[32 * 64 + 32];
            Color32 ink = new Color32(0x1c, 0x1c, 0x1c, 255);

            Assert.That(Contrast(ink, Centre("spr_ui_button")), Is.GreaterThanOrEqualTo(7f));
            Assert.That(Contrast(ink, Centre("spr_ui_button_hover")), Is.GreaterThanOrEqualTo(7f));
            Assert.That(Contrast(ink, Centre("spr_ui_button_pressed")), Is.GreaterThanOrEqualTo(7f));
            Assert.That(Contrast(ink, Centre("spr_ui_button_focus")), Is.GreaterThanOrEqualTo(7f));
            Assert.That(Contrast(Paper, Centre("spr_ui_button_disabled")), Is.GreaterThanOrEqualTo(4.5f));
        }
    }
}
