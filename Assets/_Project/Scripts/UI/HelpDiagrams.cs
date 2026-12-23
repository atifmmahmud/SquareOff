using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KickOff.UI
{
    /// <summary>
    /// Draws the small picture above each help page from plain Images (squares, the HUD's circle and
    /// rounded-square sprites, TMP labels). Every position is in reference units, centred on the
    /// holder, and nothing is wider than 700 or taller than 250, so it fits a 260 high holder at any
    /// screen size. Team cues pair colour with shape (circle Home, square Away; docs/art/STYLE.md).
    /// </summary>
    public static class HelpDiagrams
    {
        private static readonly Color Ink = new Color32(0x1c, 0x1c, 0x1c, 0xff);
        private static readonly Color Paper = new Color32(0xfa, 0xfa, 0xf8, 0xff);
        private static readonly Color Home = new Color32(0xf5, 0x9e, 0x0b, 0xff);
        private static readonly Color Away = new Color32(0x38, 0xbd, 0xf8, 0xff);
        private static readonly Color Pitch = new Color32(0x0f, 0x51, 0x32, 0xff);
        private static readonly Color PitchAlt = new Color32(0x12, 0x5b, 0x39, 0xff);
        private static readonly Color GoalMouth = new Color32(0x0a, 0x37, 0x23, 0xff);
        private static readonly Color Valid = new Color32(0xbb, 0xf7, 0xd0, 0xff);

        private const int LabelSize = 44;

        /// <summary>Replaces whatever is in <paramref name="holder"/> with the picture for <paramref name="diagram"/>.</summary>
        public static void Build(RectTransform holder, HelpDiagram diagram, TMP_FontAsset font)
        {
            for (int i = holder.childCount - 1; i >= 0; i--)
                Object.Destroy(holder.GetChild(i).gameObject);

            switch (diagram)
            {
                case HelpDiagram.Move: BuildMove(holder, font); break;
                case HelpDiagram.Kick: BuildKick(holder, font); break;
                case HelpDiagram.Contest: BuildContest(holder, font); break;
                default: BuildGoals(holder, font); break;
            }
        }

        // The reach rectangle: a standard outfield piece (1 sideways, 2 forward or back), dots on its cells.
        private static void BuildMove(RectTransform holder, TMP_FontAsset font)
        {
            const float cell = 48f;
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 5; r++)
                {
                    Vector2 at = new Vector2(-180f + (c - 2) * cell, (r - 2) * cell);
                    Image tile = Box(holder, at, new Vector2(cell, cell), (c + r) % 2 == 0 ? Pitch : PitchAlt);
                    tile.name = "Cell";
                    bool inReach = Mathf.Abs(c - 2) <= 1 && Mathf.Abs(r - 2) <= 2 && !(c == 2 && r == 2);
                    if (inReach)
                        Shape(holder, true, at, 16f, Valid);
                }
            }

            Piece(holder, true, new Vector2(-180f, 0f), 40f);
            Label(holder, font, "Dots show where this piece can move.", new Vector2(150f, 0f), new Vector2(330f, 220f),
                TextAlignmentOptions.Left);
        }

        // Aim and power: the carrier, the cells the ball crosses, and a power bar with its ceiling.
        private static void BuildKick(RectTransform holder, TMP_FontAsset font)
        {
            const float cell = 72f;
            const float left = -216f;
            for (int c = 0; c < 6; c++)
            {
                Vector2 at = new Vector2(left + c * cell, 70f);
                Box(holder, at, new Vector2(cell, cell), c % 2 == 0 ? Pitch : PitchAlt);
                if (c >= 1 && c <= 3)
                    Shape(holder, true, at, 20f, Paper);
            }

            Piece(holder, true, new Vector2(left, 70f), 56f);
            Shape(holder, true, new Vector2(left + 22f, 48f), 22f, Paper);
            // The arrow: a shaft and a tip, pointing along the kick.
            Box(holder, new Vector2(left + 46f, 70f), new Vector2(34f, 8f), Paper);
            Shape(holder, false, new Vector2(left + 66f, 70f), 18f, Paper);

            // The power bar: filled part, then the ceiling tick at the end of the bar.
            Box(holder, new Vector2(-18f, -22f), new Vector2(396f, 40f), Ink);
            Box(holder, new Vector2(-18f - 396f * 0.2f, -22f), new Vector2(396f * 0.6f, 28f), Paper);
            Box(holder, new Vector2(-18f + 198f, -22f), new Vector2(8f, 52f), Home);
            Label(holder, font, "Hold to charge, let go to kick", new Vector2(0f, -88f), new Vector2(680f, 60f),
                TextAlignmentOptions.Center);
        }

        // A tackle: Home next to Away's carrier, and the 5 against 5 odds as a split bar.
        private static void BuildContest(RectTransform holder, TMP_FontAsset font)
        {
            Piece(holder, true, new Vector2(-100f, 75f), 84f);
            Piece(holder, false, new Vector2(100f, 75f), 84f);
            Shape(holder, true, new Vector2(128f, 49f), 26f, Paper);
            Label(holder, font, "Strength 5", new Vector2(-100f, 15f), new Vector2(200f, 50f), TextAlignmentOptions.Center)
                .textWrappingMode = TextWrappingModes.NoWrap;
            Label(holder, font, "Strength 5", new Vector2(100f, 15f), new Vector2(200f, 50f), TextAlignmentOptions.Center)
                .textWrappingMode = TextWrappingModes.NoWrap;

            Box(holder, new Vector2(-135f, -45f), new Vector2(270f, 44f), Home);
            Box(holder, new Vector2(135f, -45f), new Vector2(270f, 44f), Away);
            Shape(holder, true, new Vector2(-300f, -45f), 44f, Home);
            Shape(holder, false, new Vector2(300f, -45f), 44f, Away);
            Label(holder, font, "50% each", new Vector2(0f, -105f), new Vector2(500f, 60f), TextAlignmentOptions.Center);
        }

        // A kick up the pitch into the goal cells.
        private static void BuildGoals(RectTransform holder, TMP_FontAsset font)
        {
            const float cell = 52f;
            for (int c = 0; c < 4; c++)
            {
                for (int r = 0; r < 4; r++)
                {
                    Vector2 at = new Vector2(-200f + (c - 1.5f) * cell, (r - 1.5f) * cell);
                    bool goalRow = r == 3;
                    bool goal = goalRow && (c == 1 || c == 2);
                    Box(holder, at, new Vector2(cell, cell), goal ? GoalMouth : (c + r) % 2 == 0 ? Pitch : PitchAlt);
                    if (goal)
                        Box(holder, at + new Vector2(0f, cell * 0.5f - 4f), new Vector2(cell, 8f), Home);
                }
            }

            const float x = -200f + 0.5f * cell;
            Piece(holder, true, new Vector2(x, -1.5f * cell), 40f);
            Shape(holder, true, new Vector2(x, -0.5f * cell), 14f, Paper);
            Shape(holder, true, new Vector2(x, 0.5f * cell), 14f, Paper);
            Shape(holder, true, new Vector2(x, 1.5f * cell), 24f, Paper);
            Label(holder, font, "Ball in a goal cell is a goal. Then the other team kicks off.", new Vector2(150f, 0f),
                new Vector2(380f, 230f), TextAlignmentOptions.Left);
        }

        private static Image Box(RectTransform parent, Vector2 centre, Vector2 size, Color colour)
        {
            var image = new GameObject("Box", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, centre, size);
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static void Shape(RectTransform parent, bool circle, Vector2 centre, float size, Color colour)
        {
            var image = new GameObject("Shape", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, centre, new Vector2(size, size));
            image.sprite = HudView.ShapeSprite(circle);
            image.color = colour;
            image.raycastTarget = false;
        }

        // A team token: the team shape with a paper edge, circle for Home and rounded square for Away.
        private static void Piece(RectTransform parent, bool home, Vector2 centre, float size)
        {
            Shape(parent, home, centre, size, Paper);
            Shape(parent, home, centre, size * 0.76f, home ? Home : Away);
        }

        private static TMP_Text Label(
            RectTransform parent, TMP_FontAsset font, string text, Vector2 centre, Vector2 size, TextAlignmentOptions align)
        {
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            Place(label.rectTransform, parent, centre, size);
            label.font = font;
            label.fontSize = LabelSize;
            label.color = Paper;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private static void Place(RectTransform rect, RectTransform parent, Vector2 centre, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = centre;
            rect.sizeDelta = size;
        }
    }
}
